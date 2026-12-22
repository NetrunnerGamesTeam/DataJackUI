using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DataJackUIGui.Services;

public class CefInjectorService : IHostedService
{
	private readonly SteamService _steam;

	private readonly ILogger<CefInjectorService> _log;

	private CancellationTokenSource? _cts;

	private string _datajackuiJs = "";

	private string _polyfillJs = "";

	private readonly HttpClient _http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(30.0)
	};

	private readonly Dictionary<string, ClientWebSocket> _sockets = new Dictionary<string, ClientWebSocket>();

	private int _cdpId;

	private const string CefDebugUrl = "http://127.0.0.1:8080/json";

	private const string BaseUrl = "http://127.0.0.1:6767";

	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true
	};

	private const int TickMs = 150;

	private const int InjectEveryTicks = 7;

	public CefInjectorService(SteamService steam, ILogger<CefInjectorService> logger)
	{
		_steam = steam;
		_log = logger;
	}

	public async Task StartAsync(CancellationToken cancellationToken)
	{
		_cts?.Cancel();
		_cts?.Dispose();
		_cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		await ReloadPluginFilesAsync();
	_ = 	Task.Run(() => InjectionLoop(_cts.Token), _cts.Token);
		_log.LogInformation("CEF injector started");
	}

	public async Task ReloadPluginFilesAsync()
	{
		CancellationToken ct = _cts?.Token ?? CancellationToken.None;
		string? jsPath = FindDataJackUIJs();
		if (jsPath != null && File.Exists(jsPath))
		{
			_datajackuiJs = await File.ReadAllTextAsync(jsPath, ct);
			_log.LogInformation("Loaded datajackui.js ({Length} bytes)", _datajackuiJs.Length);
		}
		else
		{
			_datajackuiJs = "";
			_log.LogWarning("datajackui.js not found");
		}
		string? polyfillPath = FindPolyfillJs();
		if (polyfillPath != null && File.Exists(polyfillPath))
		{
			_polyfillJs = await File.ReadAllTextAsync(polyfillPath, ct);
		}
		else
		{
			_polyfillJs = BuildInlinePolyfill();
		}
	}

	public Task StopAsync(CancellationToken cancellationToken)
	{
		_cts?.Cancel();
		_cts?.Dispose();
		_cts = null;
		foreach (ClientWebSocket ws in _sockets.Values)
		{
			try
			{
				ws.Dispose();
			}
			catch
			{
			}
		}
		_sockets.Clear();
		return Task.CompletedTask;
	}

	private async Task InjectionLoop(CancellationToken ct)
	{
		int tick = 0;
		List<(string Id, string WsUrl)> storeTabs = new List<(string, string)>();
		while (!ct.IsCancellationRequested)
		{
			try
			{
				if (tick % 7 == 0)
				{
					await SyncTabsAsync(ct, storeTabs);
				}
				foreach (var (id, ws) in storeTabs)
				{
					await ProcessSingleTab(id, ws, ct);
				}
				tick++;
				await Task.Delay(150, ct);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch (Exception ex2)
			{
				_log.LogDebug("CEF cycle: {Message}", ex2.Message);
				try
				{
					await Task.Delay(1000, ct);
				}
				catch
				{
					break;
				}
			}
		}
	}

	private async Task SyncTabsAsync(CancellationToken ct, List<(string Id, string WsUrl)> storeTabs)
	{
		string tabsJson = await _http.GetStringAsync("http://127.0.0.1:8080/json", ct);
		if (string.IsNullOrWhiteSpace(tabsJson))
		{
			return;
		}
		List<CefTabInfo> tabs = JsonSerializer.Deserialize<List<CefTabInfo>>(tabsJson, JsonOpts) ?? new List<CefTabInfo>();
		string script = _polyfillJs + "\n" + _datajackuiJs;
		List<(string, string)> live = new List<(string, string)>();
		HashSet<string> seen = new HashSet<string>();
		foreach (CefTabInfo tab in tabs)
		{
			if ((tab.Url?.Contains("store.steampowered.com", StringComparison.OrdinalIgnoreCase) ?? false) && !string.IsNullOrEmpty(tab.WebSocketDebuggerUrl) && !string.IsNullOrEmpty(tab.Id))
			{
				seen.Add(tab.Id);
				if (await EvaluateReturnAsync(tab.Id, tab.WebSocketDebuggerUrl, "String(window.__DataJackUIReady === true)", ct) != "true")
				{
					await EvaluateAsync(tab.Id, tab.WebSocketDebuggerUrl, script, ct);
				}
				live.Add((tab.Id, tab.WebSocketDebuggerUrl));
			}
		}
		storeTabs.Clear();
		storeTabs.AddRange(live);
		foreach (string stale in _sockets.Keys.Where((string k) => !seen.Contains(k)).ToList())
		{
			EvictSocket(stale);
		}
	}

	private async Task ProcessSingleTab(string tabId, string wsUrl, CancellationToken ct)
	{
		_ = 2;
		try
		{
			string pendingJson = await EvaluateReturnAsync(tabId, wsUrl, "JSON.stringify(Object.values(window.Millennium._pending||{}).map(function(r){return{m:r.method,a:JSON.stringify(r.args)}}))", ct);
			if (string.IsNullOrWhiteSpace(pendingJson) || pendingJson == "[]" || pendingJson == "null")
			{
				return;
			}
			List<PendingRequest>? pending = JsonSerializer.Deserialize<List<PendingRequest>>(pendingJson, JsonOpts);
			if ((pending == null || pending.Count == 0) ? true : false)
			{
				return;
			}
			List<object> responses = new List<object>();
			foreach (PendingRequest req in pending)
			{
				try
				{
					string result = await CallBackendMethod(req.m ?? "", req.a ?? "{}");
					responses.Add(new
					{
						v = (JsonSerializer.Deserialize<object>(result) ?? result)
					});
				}
				catch (Exception ex)
				{
					responses.Add(new
					{
						e = ex.Message
					});
				}
			}
			string respArray = JsonSerializer.Serialize(responses);
			await EvaluateReturnAsync(tabId, wsUrl, "(function(r){var ks=Object.keys(window.Millennium._pending);for(var i=0;i<ks.length&&i<r.length;i++){var id=ks[i];window.Millennium._readyResponses[id]=r[i];delete window.Millennium._pending[id];}})(" + respArray + ");", ct);
		}
		catch
		{
		}
	}

	private async Task<string> CallBackendMethod(string method, string argsRaw)
	{
		if (!new Dictionary<string, (string, string)>
		{
			["HasDataJackUIForApp"] = ("GET", "/has/{appid}"),
			["CheckApisForApp"] = ("POST", "/check-sources/{appid}"),
			["StartAddViaDataJackUIFromUrl"] = ("POST", "/download/{appid}"),
			["GetAddViaDataJackUIStatus"] = ("GET", "/download-status/{appid}"),
			["CancelAddViaDataJackUI"] = ("POST", "/cancel/{appid}"),
			["DeleteDataJackUIForApp"] = ("POST", "/remove/{appid}"),
			["StartDataJackUIAdd"] = ("POST", "/add/{appid}"),
			["GetDataJackUIAddStatus"] = ("GET", "/add-status/{appid}"),
			["PickDataJackUIAddSource"] = ("POST", "/add-source/{appid}"),
			["OpenSettings"] = ("POST", "/open/settings"),
			["OpenFix"] = ("POST", "/open/fix/{appid}"),
			["RestartSteam"] = ("POST", "/restart-steam"),
			["OpenExternalUrl"] = ("POST", "/open-url"),
			["CheckForUpdatesNow"] = ("POST", "/check-updates"),
			["ReadLoadedApps"] = ("GET", "/loaded-apps"),
			["DismissLoadedApps"] = ("POST", "/loaded-apps"),
			["GetApiList"] = ("GET", "/api-list"),
			["GetIconDataUrl"] = ("GET", "/icon"),
			["GetGamesDatabase"] = ("GET", "/games-database"),
			["Logger"] = ("POST", "/log")
		}.TryGetValue(method, out var mapping))
		{
			return "{\"success\":true}";
		}
		string path = mapping.Item2;
		if (argsRaw != null)
		{
			try
			{
				using JsonDocument doc = JsonDocument.Parse(argsRaw);
				foreach (JsonProperty prop in doc.RootElement.EnumerateObject())
				{
					path = path.Replace("{" + prop.Name + "}", Uri.EscapeDataString(prop.Value.ToString()));
				}
			}
			catch
			{
			}
		}
		string url = "http://127.0.0.1:6767" + path;
		if (mapping.Item1 == "GET")
		{
			return await _http.GetStringAsync(url);
		}
		StringContent content = new StringContent(argsRaw ?? "{}", Encoding.UTF8, "application/json");
		return await (await _http.PostAsync(url, content)).Content.ReadAsStringAsync();
	}

	private async Task<ClientWebSocket> GetSocketAsync(string tabId, string wsUrl, CancellationToken ct)
	{
		if (_sockets.TryGetValue(tabId, out ClientWebSocket? existing))
		{
			if (existing.State == WebSocketState.Open)
			{
				return existing;
			}
			EvictSocket(tabId);
		}
		ClientWebSocket ws = new ClientWebSocket();
		await ws.ConnectAsync(new Uri(wsUrl), ct);
		_sockets[tabId] = ws;
		return ws;
	}

	private void EvictSocket(string tabId)
	{
		if (_sockets.Remove(tabId, out ClientWebSocket? ws))
		{
			try
			{
				ws.Dispose();
			}
			catch
			{
			}
		}
	}

	private async Task<string> EvaluateReturnAsync(string tabId, string wsUrl, string expression, CancellationToken ct)
	{
		_ = 2;
		try
		{
			ClientWebSocket ws = await GetSocketAsync(tabId, wsUrl, ct);
			int id = ++_cdpId;
			string json = JsonSerializer.Serialize(new
			{
				id = id,
				method = "Runtime.evaluate",
				@params = new
				{
					expression = expression,
					returnByValue = true
				}
			});
			await ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(json)), WebSocketMessageType.Text, endOfMessage: true, ct);
			byte[] buffer = new byte[65536];
			using CancellationTokenSource timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
			using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);
			while (!linked.Token.IsCancellationRequested)
			{
				StringBuilder sb = new StringBuilder();
				WebSocketReceiveResult result;
				do
				{
					result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), linked.Token);
					if (result.MessageType == WebSocketMessageType.Close)
					{
						EvictSocket(tabId);
						return "";
					}
					sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
				}
				while (!result.EndOfMessage);
				string responseText = sb.ToString();
				JsonElement root;
				try
				{
					using JsonDocument doc = JsonDocument.Parse(responseText);
					root = doc.RootElement.Clone();
				}
				catch
				{
					continue;
				}
				if (root.TryGetProperty("id", out var idEl) && idEl.TryGetInt32(out var rid) && rid == id)
				{
					if (root.TryGetProperty("result", out var cdpResult) && cdpResult.TryGetProperty("result", out var evalResult) && evalResult.TryGetProperty("value", out var value) && value.ValueKind == JsonValueKind.String)
					{
						return value.GetString() ?? responseText;
					}
					return responseText;
				}
			}
			return "";
		}
		catch (Exception ex)
		{
			_log.LogDebug("EvaluateReturnAsync: CDP call failed: {Message}", ex.Message);
			EvictSocket(tabId);
			return "";
		}
	}

	private async Task EvaluateAsync(string tabId, string wsUrl, string script, CancellationToken ct)
	{
		await EvaluateReturnAsync(tabId, wsUrl, script, ct);
	}

	private string? FindDataJackUIJs()
	{
		string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
		string[] array = new string[4]
		{
			Path.Combine(appData, "DataJackUIGui", "plugin", "public", "datajackui.js"),
			Path.Combine(appData, "DataJackUIGui", "plugin", "datajackui.js"),
			Path.Combine(AppContext.BaseDirectory, "src", "DataJackUIPlugin", "public", "datajackui.js"),
			Path.Combine(AppContext.BaseDirectory, "public", "datajackui.js")
		};
		foreach (string path in array)
		{
			if (File.Exists(path))
			{
				return path;
			}
		}
		return null;
	}

	private string? FindPolyfillJs()
	{
		string[] array = new string[2]
		{
			Path.Combine(AppContext.BaseDirectory, "public", "millennium-polyfill.js"),
			Path.Combine(AppContext.BaseDirectory, "millennium-polyfill.js")
		};
		foreach (string path in array)
		{
			if (File.Exists(path))
			{
				return path;
			}
		}
		return null;
	}

	private string BuildInlinePolyfill()
	{
		return "\r\n(function(){\r\nvar real=window.Millennium;\r\nvar pending={},ready={},reqId=0;\r\nfunction ltCall(p,m,a){\r\n  var i='_ltr_'+(++reqId);\r\n  pending[i]={method:m,args:a,ts:Date.now()};\r\n  return new Promise(function(rv,rj){\r\n    var mx=100;\r\n    function ck(){\r\n      var r=ready[i];\r\n      if(r!==undefined){delete ready[i];if(r.e){rj(new Error(r.e))}else{rv(r.v)}return}\r\n      if(--mx>0){setTimeout(ck,50)}else{delete pending[i];rv({success:true})}\r\n    }\r\n    ck();\r\n  });\r\n}\r\nif(real&&typeof real.callServerMethod==='function'){\r\n  var realCall=real.callServerMethod.bind(real);\r\n  real.callServerMethod=function(p,m,a){return p==='datajackui'?ltCall(p,m,a):realCall(p,m,a)};\r\n  real._pending=pending;\r\n  real._readyResponses=ready;\r\n  window.Millennium=real;\r\n}else{\r\n  window.Millennium={_pending:pending,_readyResponses:ready,callServerMethod:function(p,m,a){return ltCall(p,m,a)}};\r\n}\r\n})();\r\n";
	}
}
