using System;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DataJackUIGui.Services;

public class SteamCefClient
{
	public class CefPage
	{
		public string? Id { get; set; }

		public string? Title { get; set; }

		public string? Type { get; set; }

		public string? Url { get; set; }

		public string? WebSocketDebuggerUrl { get; set; }
	}

	private static readonly HttpClient s_httpClient = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(2.0)
	};

	public async Task<bool> IsCefDebuggingAvailableAsync(int port = 8080)
	{
		try
		{
			string url = $"http://127.0.0.1:{port}/json";
			using HttpResponseMessage response = await s_httpClient.GetAsync(url);
			return response.IsSuccessStatusCode;
		}
		catch
		{
			return false;
		}
	}

	public async Task<CefPage[]?> GetPagesAsync(int port = 8080)
	{
		try
		{
			string url = $"http://127.0.0.1:{port}/json";
			return JsonSerializer.Deserialize<CefPage[]>(await s_httpClient.GetStringAsync(url), new JsonSerializerOptions
			{
				PropertyNameCaseInsensitive = true
			});
		}
		catch
		{
			return null;
		}
	}

	public async Task<string?> EvaluateScriptAsync(string jsExpression, int port = 8080, int timeoutMs = 3000)
	{
		CefPage[]? pages = await GetPagesAsync(port);
		if (pages == null || pages.Length == 0)
		{
			return null;
		}
		CefPage? targetPage = null;
		CefPage[] array = pages;
		foreach (CefPage page in array)
		{
			if (!string.IsNullOrEmpty(page.WebSocketDebuggerUrl) && !(page.Url?.StartsWith("about:blank", StringComparison.OrdinalIgnoreCase) ?? false) && ((page.Title?.Equals("SharedJSContext", StringComparison.OrdinalIgnoreCase) ?? false) || (page.Url?.Contains("steamloopback.host", StringComparison.OrdinalIgnoreCase) ?? false)))
			{
				targetPage = page;
				break;
			}
		}
		if (targetPage == null)
		{
			array = pages;
			foreach (CefPage page2 in array)
			{
				if (!string.IsNullOrEmpty(page2.WebSocketDebuggerUrl) && !(page2.Url?.StartsWith("about:blank", StringComparison.OrdinalIgnoreCase) ?? false))
				{
					targetPage = page2;
					break;
				}
			}
		}
		if (targetPage == null || string.IsNullOrEmpty(targetPage.WebSocketDebuggerUrl))
		{
			return null;
		}
		try
		{
			using CancellationTokenSource cts = new CancellationTokenSource(timeoutMs);
			using ClientWebSocket ws = new ClientWebSocket();
			await ws.ConnectAsync(new Uri(targetPage.WebSocketDebuggerUrl), cts.Token);
			string requestJson = JsonSerializer.Serialize(new
			{
				id = 1,
				method = "Runtime.evaluate",
				@params = new
				{
					expression = jsExpression,
					returnByValue = true
				}
			});
			byte[] bytes = Encoding.UTF8.GetBytes(requestJson);
			await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, endOfMessage: true, cts.Token);
			byte[] buffer = new byte[8192];
			WebSocketReceiveResult result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
			if (result.MessageType == WebSocketMessageType.Text)
			{
				string responseJson = Encoding.UTF8.GetString(buffer, 0, result.Count);
				await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Done", CancellationToken.None);
				return responseJson;
			}
		}
		catch
		{
		}
		return null;
	}

	public async Task<bool> ReloadSteamUiAsync(int port = 8080)
	{
		string script = "(function() {  try {    if (window.SteamClient && window.SteamClient.Apps && typeof window.SteamClient.Apps.RegisterForAppOverviewChanges === 'function') {      window.location.hash = window.location.hash;     }    if (window.top && window.top.location && window.top.location.href.includes('steamloopback.host')) {      window.postMessage({ type: 'vgp_refresh_library' }, '*');    }  } catch(e) {}  return true;})();";
		return await EvaluateScriptAsync(script, port) != null;
	}

	public void NavigateToApp(long appId)
	{
		if (appId > 0)
		{
			SteamService.OpenUrl($"steam://nav/games/details/{appId}");
		}
	}
}
