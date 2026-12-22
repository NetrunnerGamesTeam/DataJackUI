using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using DataJackUIGui.Models;
using DataJackUIGui.Services.Downloads;
using DataJackUIGui.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DataJackUIGui.Services;

public class HttpServerService : IHostedService
{
	private readonly LuaInstaller _installer;

	private readonly SteamService _steam;

	private readonly CacheService _cache;

	private readonly IServiceProvider _services;

	private readonly ILogger<HttpServerService> _log;

	private HttpListener? _listener;

	private CancellationTokenSource? _appCts;

	private readonly ConcurrentDictionary<long, DownloadItem> _downloads = new ConcurrentDictionary<long, DownloadItem>();

	private List<ApiSource> _apiSources = new List<ApiSource>();

	private bool _apiSourcesLoaded;

	private static readonly string TempDir = Path.Combine(Path.GetTempPath(), "DataJackUI", "downloads");

	private const string ManifestBackendUrl = "https://generator.ryuu.lol";

	public HttpServerService(LuaInstaller installer, SteamService steam, CacheService cache, IServiceProvider services, ILogger<HttpServerService> logger)
	{
		_installer = installer;
		_steam = steam;
		_cache = cache;
		_services = services;
		_log = logger;
		Directory.CreateDirectory(TempDir);
	}

	private void LoadApiSources()
	{
		if (_apiSourcesLoaded)
		{
			return;
		}
		_apiSourcesLoaded = true;
		string appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui");
		string[] array = new string[5]
		{
			Path.Combine(appData, "api.json"),
			Path.Combine(appData, "sources.json"),
			Path.Combine(AppContext.BaseDirectory, "public", "api.json"),
			Path.Combine(AppContext.BaseDirectory, "api.json"),
			Path.Combine(AppContext.BaseDirectory, "sources.json")
		};
		foreach (string path in array)
		{
			if (File.Exists(path) && TryLoadSourcesFromFile(path))
			{
				return;
			}
		}
		_log.LogWarning("api.json not found, using fallback sources");
		_apiSources = new List<ApiSource>
		{
			new ApiSource("DepotBox", "https://depotbox.lol/api/direct-download", 200),
			new ApiSource("Ryuu", "https://generator.ryuu.lol/manifestinfo/<appid>", 200),
			new ApiSource("Ryuu Direct", "https://generator.ryuu.lol/api/download/<appid>?file_type=manifest", 200),
			new ApiSource("Sushi", "https://raw.githubusercontent.com/sushi-dev55-alt/sushitools-games-repo-alt/refs/heads/main/<appid>.zip", 200)
		};
	}

	private bool TryLoadSourcesFromFile(string path)
	{
		try
		{
			using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
			if (!doc.RootElement.TryGetProperty("api_list", out var list))
			{
				return false;
			}
			_apiSources = new List<ApiSource>();
			foreach (JsonElement entry in list.EnumerateArray())
			{
				JsonElement n;
				string name = (entry.TryGetProperty("name", out n) ? (n.GetString() ?? "") : "");
				JsonElement u;
				string url = (entry.TryGetProperty("url", out u) ? (u.GetString() ?? "") : "");
				JsonElement sc;
				int successCode = (entry.TryGetProperty("success_code", out sc) ? sc.GetInt32() : 200);
				JsonElement en;
				bool enabled = !entry.TryGetProperty("enabled", out en) || en.GetBoolean();
				if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(url) && enabled)
				{
					_apiSources.Add(new ApiSource(name, url, successCode));
				}
			}
			_log.LogInformation("Loaded {Count} API sources from api.json", _apiSources.Count);
			return true;
		}
		catch (Exception ex)
		{
			_log.LogWarning("Failed to parse api.json: {Message}", ex.Message);
			return false;
		}
	}

	public Task StartAsync(CancellationToken cancellationToken)
	{
		_appCts?.Cancel();
		_appCts?.Dispose();
		_appCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		_listener = new HttpListener();
		_listener.Prefixes.Add("http://127.0.0.1:6767/");
		try
		{
			_listener.Start();
		}
		catch (HttpListenerException)
		{
			_log.LogWarning("HttpListener could not start on 127.0.0.1:6767, attempting netsh reservation");
			try
			{
				Process.Start(new ProcessStartInfo("netsh", "http add urlacl url=http://127.0.0.1:6767/ user=Everyone")
				{
					Verb = "runas",
					UseShellExecute = true,
					CreateNoWindow = true
				})?.WaitForExit(3000);
				_listener.Start();
			}
			catch (Exception exception)
			{
				_log.LogError(exception, "Failed to start HTTP server on :6767");
				return Task.CompletedTask;
			}
		}
		_log.LogInformation("HTTP server listening on http://127.0.0.1:6767");
		Task.Run(() => ListenLoop(_appCts.Token), _appCts.Token);
		return Task.CompletedTask;
	}

	public Task StopAsync(CancellationToken cancellationToken)
	{
		_appCts?.Cancel();
		_appCts?.Dispose();
		_appCts = null;
		try
		{
			_listener?.Stop();
		}
		catch
		{
		}
		return Task.CompletedTask;
	}

	private async Task ListenLoop(CancellationToken ct)
	{
		while (!ct.IsCancellationRequested && (_listener?.IsListening ?? false))
		{
			try
			{
				HttpListenerContext ctx = await _listener.GetContextAsync().WaitAsync(ct);
			_ = 	Task.Run(() => HandleRequest(ctx), ct);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch (HttpListenerException)
			{
				break;
			}
			catch
			{
			}
		}
	}

	private async Task HandleRequest(HttpListenerContext ctx)
	{
		HttpListenerRequest req = ctx.Request;
		HttpListenerResponse resp = ctx.Response;
		SetCors(resp);
		resp.ContentType = "application/json; charset=utf-8";
		try
		{
			string? path = req.Url?.AbsolutePath.TrimEnd('/');
			if (path != null && !path.StartsWith("/add-status/") && !path.StartsWith("/has/"))
			{
				PluginLog.Log("HTTP " + req.HttpMethod + " " + path);
			}
			(int, string) obj = await RouteRequestAsync(req, path);
			int status = obj.Item1;
			string body = obj.Item2;
			resp.StatusCode = status;
			byte[] bytes = Encoding.UTF8.GetBytes(body);
			await resp.OutputStream.WriteAsync(bytes);
		}
		catch (Exception ex)
		{
			resp.StatusCode = 500;
			await resp.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(JsonErr(ex.Message)));
		}
		finally
		{
			resp.Close();
		}
	}

	private async Task<(int status, string body)> RouteRequestAsync(HttpListenerRequest req, string? path)
	{
		if (req.HttpMethod == "OPTIONS")
		{
			return (status: 204, body: "");
		}
		if (path == null)
		{
			return (status: 404, body: JsonErr("Not found"));
		}
		if (req.HttpMethod == "POST")
		{
			return await RoutePostAsync(req, path);
		}
		if (req.HttpMethod == "GET")
		{
			return await RouteGetAsync(path);
		}
		return (status: 404, body: JsonErr("Not found"));
	}

	private async Task<(int, string)> RouteGetAsync(string path)
	{
		if (MatchGet(path, "/has/{appid}", out string id1))
		{
			return await HandleHas(long.Parse(id1));
		}
		if (MatchGet(path, "/check-build-update/{appid}", out string idUpd))
		{
			return await HandleCheckBuildUpdate(long.Parse(idUpd));
		}
		if (MatchGet(path, "/add-status/{appid}", out string id2))
		{
			return HandleAddStatus(long.Parse(id2));
		}
		if (MatchGet(path, "/download-status/{appid}", out string id3))
		{
			return HandleStatus(long.Parse(id3));
		}
		return path switch
		{
			"/loaded-apps" => await HandleReadLoadedApps(), 
			"/api-list" => HandleApiList(), 
			"/icon" => HandleIcon(), 
			_ => (404, JsonErr("Not found")), 
		};
	}

	private async Task<(int, string)> RoutePostAsync(HttpListenerRequest req, string path)
	{
		if (MatchPost(path, "/add/{appid}", out string id1))
		{
			return await HandleAdd(long.Parse(id1), req);
		}
		if (MatchPost(path, "/apply-build-update/{appid}", out string idApplyUpd))
		{
			return await HandleApplyBuildUpdate(long.Parse(idApplyUpd));
		}
		if (MatchPost(path, "/add-source/{appid}", out string id2))
		{
			return await HandleAddSource(long.Parse(id2), req);
		}
		if (MatchPost(path, "/check-sources/{appid}", out string id3))
		{
			return await HandleCheckSources(long.Parse(id3));
		}
		if (MatchPost(path, "/download/{appid}", out string id4))
		{
			return await HandleDownload(long.Parse(id4), req);
		}
		if (MatchPost(path, "/workshop/{workshopId}/download", out string wId))
		{
			return await HandleWorkshopDownload(wId);
		}
		if (MatchPost(path, "/cancel/{appid}", out string id5))
		{
			return HandleCancel(long.Parse(id5));
		}
		if (MatchPost(path, "/remove/{appid}", out string id6))
		{
			return HandleRemove(long.Parse(id6));
		}
		if (MatchPost(path, "/open/fix/{appid}", out string id7))
		{
			return HandleOpenFix(long.Parse(id7));
		}
		return path switch
		{
			"/open/settings" => HandleOpenSettings(), 
			"/open-url" => await HandleOpenUrl(req), 
			"/restart-steam" => await HandleRestartSteam(), 
			"/hot-reload" => await HandleHotReload(), 
			"/check-updates" => await HandleCheckUpdates(), 
			"/loaded-apps" => HandleDismissLoadedApps(), 
			_ => (404, JsonErr("Not found")), 
		};
	}

	private async Task<(int, string)> HandleWorkshopDownload(string workshopId)
	{
		DataJackUIApiClient api = _services.GetRequiredService<DataJackUIApiClient>();
		var (info, lookupErr) = await api.LookupWorkshopItemAsync(workshopId);
		if (info is null)
		{
			return (400, JsonErr(lookupErr ?? "Workshop lookup failed."));
		}
		if (!string.Equals(info.Type, "manifest", StringComparison.OrdinalIgnoreCase))
		{
			return (400, JsonErr($"Workshop item '{info.Title}' is type '{info.Type}' (manifest not available)."));
		}
		string dir = Path.Combine(TempDir, "workshop", info.WorkshopId);
		Directory.CreateDirectory(dir);
		string destPath = Path.Combine(dir, info.Filename);
		var (ok, dlErr) = await api.DownloadWorkshopManifestAsync(info.WorkshopId, destPath);
		if (!ok)
		{
			return (502, JsonErr(dlErr ?? "Failed to download workshop manifest."));
		}
		return (200, Json(new
		{
			success = true,
			workshop_id = info.WorkshopId,
			title = info.Title,
			app_id = info.AppId,
			depot_id = info.DepotId,
			manifest_id = info.ManifestId,
			filename = info.Filename,
			path = destPath
		}));
	}

	private static bool MatchGet(string? path, string pattern, out string id)
	{
		id = "";
		if (path == null)
		{
			return false;
		}
		string[] parts = pattern.TrimEnd('/').Split('/');
		string[] pathParts = path.Split('/');
		if (parts.Length != pathParts.Length)
		{
			return false;
		}
		for (int i = 0; i < parts.Length; i++)
		{
			if (parts[i].StartsWith('{'))
			{
				id = pathParts[i];
			}
			else if (!string.Equals(parts[i], pathParts[i], StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
		}
		return !string.IsNullOrEmpty(id);
	}

	private static bool MatchPost(string? path, string pattern, out string id)
	{
		return MatchGet(path, pattern, out id);
	}

	private Task<(int, string)> HandleHas(long appId)
	{
		bool exists = _installer.ReadInstalledLua(appId) != null;
		return Task.FromResult((200, Json(new
		{
			success = true,
			exists = exists
		})));
	}

	private async Task<(int, string)> HandleAdd(long appId, HttpListenerRequest req)
	{
		string? name = null;
		try
		{
			using StreamReader reader = new StreamReader(req.InputStream, req.ContentEncoding);
			JsonElement json = JsonSerializer.Deserialize<JsonElement>(await reader.ReadToEndAsync());
			if (json.ValueKind == JsonValueKind.Object && json.TryGetProperty("name", out var n))
			{
				name = n.GetString();
			}
		}
		catch
		{
		}
		_services.GetRequiredService<PluginAddService>().Start(appId, name);
		return (200, Json(new
		{
			success = true
		}));
	}

	private (int, string) HandleAddStatus(long appId)
	{
		PluginAddService.AddState? st = _services.GetRequiredService<PluginAddService>().GetState(appId);
		bool installed = _installer.ReadInstalledLua(appId) != null;
		if (st == null)
		{
			return (200, Json(new
			{
				success = true,
				checking = false,
				sourcesLoaded = false,
				sources = Array.Empty<object>(),
				installed = installed
			}));
		}
		List<object> sources = ((IEnumerable<PluginAddService.SourceRow>)st.Sources).Select((Func<PluginAddService.SourceRow, object>)((PluginAddService.SourceRow s) => new
		{
			name = s.Name,
			displayName = s.DisplayName,
			status = s.Status,
			available = s.Available,
			canDownload = s.CanDownload,
			locked = s.Locked,
			needsKey = s.NeedsKey,
			stats = s.Stats,
			downloading = s.Downloading,
			progress = s.Progress,
			indeterminate = s.Indeterminate
		})).ToList();
		return (200, Json(new
		{
			success = true,
			appid = st.AppId,
			checking = st.Checking,
			fastFetch = st.FastFetch,
			sourcesLoaded = st.SourcesLoaded,
			sources = sources,
			installStatus = st.InstallStatus,
			installFailed = st.InstallFailed,
			error = st.Error,
			installed = installed
		}));
	}

	private async Task<(int, string)> HandleAddSource(long appId, HttpListenerRequest req)
	{
		string body;
		using (StreamReader reader = new StreamReader(req.InputStream, req.ContentEncoding))
		{
			body = await reader.ReadToEndAsync();
		}
		string source = "";
		try
		{
			JsonElement json = JsonSerializer.Deserialize<JsonElement>(body);
			if (json.ValueKind == JsonValueKind.Object && json.TryGetProperty("source", out var s))
			{
				source = s.GetString() ?? "";
			}
		}
		catch
		{
		}
		PluginLog.Log($"/add-source/{appId} body='{body}' parsed source='{source}'");
		if (string.IsNullOrWhiteSpace(source))
		{
			return (400, JsonErr("source is required"));
		}
		_services.GetRequiredService<PluginAddService>().Pick(appId, source);
		return (200, Json(new
		{
			success = true
		}));
	}

	private async Task<(int, string)> HandleCheckSources(long appId)
	{
		try
		{
			List<object> results = ((IEnumerable<KeyValuePair<string, string>>)(await _services.GetRequiredService<DataJackUIApiClient>().CheckSourcesAsync(appId.ToString())).OrderByDescending((KeyValuePair<string, string> kv) => SourceMeta.GetPriority(kv.Key))).Select((Func<KeyValuePair<string, string>, object>)((KeyValuePair<string, string> kv) => new
			{
				name = kv.Key,
				available = (kv.Value == "available"),
				url = (string?)null
			})).ToList();
			return (200, Json(new
			{
				success = true,
				results = results
			}));
		}
		catch (Exception ex)
		{
			return (200, Json(new
			{
				success = false,
				error = ex.Message,
				results = Array.Empty<object>()
			}));
		}
	}

	private async Task<(int, string)> HandleDownload(long appId, HttpListenerRequest req)
	{
		string body;
		using (StreamReader reader = new StreamReader(req.InputStream, req.ContentEncoding))
		{
			body = await reader.ReadToEndAsync();
		}
		JsonElement json = JsonSerializer.Deserialize<JsonElement>(body);
		JsonElement s;
		JsonElement a;
		string source = (json.TryGetProperty("source", out s) ? (s.GetString() ?? "") : (json.TryGetProperty("apiName", out a) ? (a.GetString() ?? "") : ""));
		if (string.IsNullOrWhiteSpace(source))
		{
			return (400, JsonErr("source is required"));
		}
		DownloadQueue queue = _services.GetRequiredService<DownloadQueue>();
		if (queue.FindActive($"manifest:{appId}") != null)
		{
			return (409, JsonErr("Download already in progress for this app"));
		}
		ManifestJobFactory jobs = _services.GetRequiredService<ManifestJobFactory>();
		_downloads[appId] = queue.Enqueue(jobs.CreateManifestJob(appId, null, source, needsKey: false));
		return (200, Json(new
		{
			success = true
		}));
	}

	private (int, string) HandleStatus(long appId)
	{
		if (!_downloads.TryGetValue(appId, out DownloadItem? item))
		{
			return (200, Json(new
			{
				success = true,
				state = (object?)null
			}));
		}
		bool done = item.Status == DownloadStatus.Completed;
		(long BytesRead, long TotalBytes) tuple = LegacyBytes(item);
		long bytesRead = tuple.BytesRead;
		long item2 = tuple.TotalBytes;
		string status = StatusWireName(item.Status);
		long bytesRead2 = bytesRead;
		long totalBytes = item2;
		string subTitle = item.SubTitle;
		DownloadStatus status2 = item.Status;
		bool flag = (uint)(status2 - 7) <= 1u;
		var payload = new
		{
			status = status,
			bytesRead = bytesRead2,
			totalBytes = totalBytes,
			currentApi = subTitle,
			apiErrors = (object?)null,
			error = (flag ? item.Message : null),
			installedPath = (string?)null,
			success = done,
			api = (done ? item.SubTitle : null)
		};
		return (200, Json(new
		{
			success = true,
			state = payload
		}));
	}

	private static string StatusWireName(DownloadStatus s)
	{
		return s switch
		{
			DownloadStatus.Queued => "queued", 
			DownloadStatus.Downloading => "downloading", 
			DownloadStatus.AwaitingConfirmation => "processing", 
			DownloadStatus.Installing => "processing", 
			DownloadStatus.Completed => "done", 
			DownloadStatus.Cancelled => "cancelled", 
			_ => "failed", 
		};
	}

	private static (long BytesRead, long TotalBytes) LegacyBytes(DownloadItem item)
	{
		long? totalBytes = item.TotalBytes;
		if (!totalBytes.HasValue || totalBytes.GetValueOrDefault() <= 0)
		{
			return (BytesRead: 0L, TotalBytes: 100L);
		}
		return (BytesRead: item.BytesRead, TotalBytes: item.TotalBytes!.Value);
	}

	private (int, string) HandleCancel(long appId)
	{
		DownloadQueue queue = _services.GetRequiredService<DownloadQueue>();
		DownloadItem? item = queue.FindActive($"manifest:{appId}");
		if (item == null)
		{
			return (200, Json(new
			{
				success = true,
				message = "Nothing to cancel"
			}));
		}
		queue.Cancel(item);
		return (200, Json(new
		{
			success = true
		}));
	}

	private (int, string) HandleRemove(long appId)
	{
		try
		{
			_cache.RemoveLoadedAppId(appId);
			string? path = _installer.ReadInstalledLua(appId);
			if (path != null)
			{
				File.Delete(path);
				string disabled = Path.Combine(Path.GetDirectoryName(path)!, $"{appId}.lua.disabled");
				if (File.Exists(disabled))
				{
					File.Delete(disabled);
				}
				IceBreakerIpcClient? ipc = _services.GetService<IceBreakerIpcClient>();
				if (ipc != null)
				{
					Task.Run(async delegate
					{
						if (await ipc.IsAvailableAsync())
						{
							await ipc.LockAppAsync((uint)appId);
							await ipc!.ReloadManifestsAsync();
						}
					});
				}
				return (200, Json(new
				{
					success = true,
					deleted = new string[1] { path },
					count = 1
				}));
			}
			return (200, Json(new
			{
				success = true,
				deleted = Array.Empty<string>(),
				count = 0
			}));
		}
		catch (Exception ex)
		{
			return (500, JsonErr(ex.Message));
		}
	}

	private (int, string) HandleOpenFix(long appId)
	{
		return OnUiThread(delegate
		{
			MainWindow requiredService = _services.GetRequiredService<MainWindow>();
			FixesViewModel requiredService2 = _services.GetRequiredService<FixesViewModel>();
			requiredService.RestoreFromTray();
			requiredService.NavigateToFixes();
			_ = requiredService2.OpenForAppIdAsync(appId);
		});
	}

	private (int, string) HandleOpenSettings()
	{
		return OnUiThread(delegate
		{
			MainWindow requiredService = _services.GetRequiredService<MainWindow>();
			requiredService.RestoreFromTray();
			requiredService.NavigateToSettings();
		});
	}

	private async Task<(int, string)> HandleRestartSteam()
	{
		IceBreakerIpcClient? ipc = _services.GetService<IceBreakerIpcClient>();
		SteamCefClient? cef = _services.GetService<SteamCefClient>();
		bool flag = ipc != null;
		if (flag)
		{
			flag = await ipc!.IsAvailableAsync();
		}
		if (flag)
		{
			await ipc!.ReloadManifestsAsync();
			flag = cef != null;
			if (flag)
			{
				flag = await cef!.IsCefDebuggingAvailableAsync();
			}
			if (flag)
			{
				await cef!.ReloadSteamUiAsync();
			}
			return (200, Json(new
			{
				success = true,
				hotReloaded = true,
				error = (string?)null
			}));
		}
		bool ok = _steam.RestartSteam();
		return (200, Json(ok ? new
		{
			success = true,
			error = (string?)null
		} : new
		{
			success = false,
			error = (string?)"Failed to restart Steam"
		}));
	}

	private async Task<(int, string)> HandleHotReload()
	{
		IceBreakerIpcClient? ipc = _services.GetService<IceBreakerIpcClient>();
		SteamCefClient? cef = _services.GetService<SteamCefClient>();
		bool reloaded = false;
		bool flag = ipc != null;
		if (flag)
		{
			flag = await ipc!.IsAvailableAsync();
		}
		if (flag)
		{
			reloaded = await ipc!.ReloadManifestsAsync();
		}
		flag = cef != null;
		if (flag)
		{
			flag = await cef!.IsCefDebuggingAvailableAsync();
		}
		if (flag)
		{
			await cef!.ReloadSteamUiAsync();
		}
		return (200, Json(new
		{
			success = true,
			hotReloaded = reloaded
		}));
	}

	private async Task<(int, string)> HandleOpenUrl(HttpListenerRequest req)
	{
		string body;
		using (StreamReader reader = new StreamReader(req.InputStream, req.ContentEncoding))
		{
			body = await reader.ReadToEndAsync();
		}
		string url = "";
		try
		{
			JsonElement json = JsonSerializer.Deserialize<JsonElement>(body);
			if (json.ValueKind == JsonValueKind.Object && json.TryGetProperty("url", out var u))
			{
				url = u.GetString() ?? "";
			}
		}
		catch
		{
		}
		if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
		{
			return (400, JsonErr("Invalid URL"));
		}
		try
		{
			Process.Start(new ProcessStartInfo(url)
			{
				UseShellExecute = true
			});
			return (200, Json(new
			{
				success = true
			}));
		}
		catch (Exception ex)
		{
			return (500, JsonErr(ex.Message));
		}
	}

	private Task<(int, string)> HandleCheckUpdates()
	{
		try
		{
			Func<Task>? flow = App.RunUpdateFlow;
			if (flow != null)
			{
				flow();
			}
			else
			{
				_ = _services.GetRequiredService<UpdateService>().CheckAndStageAsync();
				_ = _services.GetRequiredService<PluginInstallerService>().AutoUpdateAsync();
			}
			return Task.FromResult((200, Json(new
			{
				success = true
			})));
		}
		catch (Exception ex)
		{
			return Task.FromResult((200, Json(new
			{
				success = false,
				error = ex.Message
			})));
		}
	}

	private async Task<(int, string)> HandleReadLoadedApps()
	{
		IReadOnlyList<long> ids = _cache.GetLoadedAppIds();
		SteamAppListCache names = _services.GetRequiredService<SteamAppListCache>();
		try
		{
			await names.EnsureLoadedAsync();
		}
		catch
		{
		}
		var apps = ids.Select((long id) => new
		{
			appid = id,
			name = names.GetName(id)
		}).ToList();
		return (200, Json(new
		{
			success = true,
			apps = apps
		}));
	}

	private (int, string) HandleDismissLoadedApps()
	{
		_cache.ClearLoadedAppIds();
		return (200, Json(new
		{
			success = true
		}));
	}

	private (int, string) OnUiThread(Action action)
	{
		Dispatcher? dispatcher = Application.Current?.Dispatcher;
		if (dispatcher == null)
		{
			return (500, JsonErr("App not ready"));
		}
		dispatcher.InvokeAsync(delegate
		{
			try
			{
				action();
			}
			catch (Exception ex)
			{
				_log.LogWarning("UI action failed: {Message}", ex.Message);
			}
		});
		return (200, Json(new
		{
			success = true
		}));
	}

	private async Task<(int, string)> HandleCheckBuildUpdate(long appId)
	{
		_ = 1;
		try
		{
			string? steamDir = _services.GetRequiredService<SteamService>().EffectivePath;
			if (steamDir == null)
			{
				return (200, Json(new
				{
					updateAvailable = false
				}));
			}
			string luaPath = Path.Combine(steamDir, "config", "stplug-in", $"{appId}.lua");
			if (!File.Exists(luaPath))
			{
				return (200, Json(new
				{
					updateAvailable = false
				}));
			}
			LuaContents? parsed = LuaFileParser.Parse(await File.ReadAllTextAsync(luaPath), appId);
			if (parsed is null || parsed.ActivePins.Count == 0)
			{
				return (200, Json(new
				{
					updateAvailable = false
				}));
			}
			AppDepotInfo? info = await _services.GetRequiredService<SteamDepotInfo>().GetAsync(appId);
			if (info is null)
			{
				return (200, Json(new
				{
					updateAvailable = false
				}));
			}
			bool hasNewer = false;
			foreach (ContentDepot d in info.Depots)
			{
				if (!string.IsNullOrWhiteSpace(d.PublicManifestId) && parsed.ActivePins.TryGetValue(d.Id, out string? currentMid) && !string.Equals(currentMid, d.PublicManifestId, StringComparison.OrdinalIgnoreCase))
				{
					hasNewer = true;
					break;
				}
			}
			return (200, Json(new
			{
				updateAvailable = hasNewer,
				buildId = (info.PublicBuildId ?? "")
			}));
		}
		catch (Exception ex)
		{
			return (200, Json(new
			{
				updateAvailable = false,
				error = ex.Message
			}));
		}
	}

	private async Task<(int, string)> HandleApplyBuildUpdate(long appId)
	{
		_ = 2;
		try
		{
			string? steamDir = _services.GetRequiredService<SteamService>().EffectivePath;
			if (steamDir == null)
			{
				return (400, JsonErr("Steam path not configured"));
			}
			string luaPath = Path.Combine(steamDir, "config", "stplug-in", $"{appId}.lua");
			if (!File.Exists(luaPath))
			{
				return (404, JsonErr("Lua file not found"));
			}
			AppDepotInfo? info = await _services.GetRequiredService<SteamDepotInfo>().GetAsync(appId);
			if (info is null)
			{
				return (502, JsonErr("Could not fetch latest depot info"));
			}
			string luaText = await File.ReadAllTextAsync(luaPath);
			LuaContents? parsed = LuaFileParser.Parse(luaText, appId);
			if (parsed is null || parsed.ActivePins.Count == 0)
			{
				return (200, Json(new
				{
					ok = true,
					updatedCount = 0,
					buildId = (info.PublicBuildId ?? "")
				}));
			}
			int updatedCount = 0;
			foreach (ContentDepot d in info.Depots)
			{
				if (!string.IsNullOrWhiteSpace(d.PublicManifestId) && parsed.ActivePins.TryGetValue(d.Id, out string? currentMid) && !string.Equals(currentMid, d.PublicManifestId, StringComparison.OrdinalIgnoreCase))
				{
					luaText = LuaEditor.SetDepotManifest(luaText, d.Id, d.PublicManifestId);
					updatedCount++;
				}
			}
			if (updatedCount > 0)
			{
				await File.WriteAllTextAsync(luaPath, luaText);
			}
			return (200, Json(new
			{
				ok = true,
				updatedCount = updatedCount,
				buildId = (info.PublicBuildId ?? "")
			}));
		}
		catch (Exception ex)
		{
			return (500, JsonErr(ex.Message));
		}
	}

	private (int, string) HandleApiList()
	{
		LoadApiSources();
		var apis = _apiSources.Select((ApiSource s, int i) => new
		{
			name = s.Name,
			index = i
		}).ToList();
		return (200, Json(new
		{
			success = true,
			apis = apis
		}));
	}

	private (int, string) HandleIcon()
	{
		try
		{
			string iconPath = Path.Combine(AppContext.BaseDirectory, "icon.ico");
			if (!File.Exists(iconPath))
			{
				string alt = Path.Combine(AppContext.BaseDirectory, "datajackui-icon.png");
				if (!File.Exists(alt))
				{
					return (200, Json(new
					{
						success = false,
						dataUrl = ""
					}));
				}
				iconPath = alt;
			}
			string b64 = Convert.ToBase64String(File.ReadAllBytes(iconPath));
			string mime = (iconPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/x-icon");
			return (200, Json(new
			{
				success = true,
				dataUrl = "data:" + mime + ";base64," + b64
			}));
		}
		catch
		{
			return (200, Json(new
			{
				success = false,
				dataUrl = ""
			}));
		}
	}

	private static void SetCors(HttpListenerResponse resp)
	{
		resp.AddHeader("Access-Control-Allow-Origin", "*");
		resp.AddHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
		resp.AddHeader("Access-Control-Allow-Headers", "Content-Type");
	}

	private static string Json(object obj)
	{
		return JsonSerializer.Serialize(obj);
	}

	private static string JsonErr(string msg)
	{
		return JsonSerializer.Serialize(new
		{
			success = false,
			error = msg
		});
	}
}
