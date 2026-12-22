using System;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DataJackUIGui.Services;

public class AnalyticsService
{
	private readonly HttpClient _http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(10.0)
	};

	private static readonly string Version;

	public async Task TrackAppLaunchAsync(CancellationToken ct = default(CancellationToken))
	{
		try
		{
			var body = new
			{
				event_name = "App Launch",
				version = Version
			};
			using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, "https://analytics.netrunnergames.workers.dev/api/launch")
			{
				Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
			};
			await _http.SendAsync(req, ct);
		}
		catch
		{
		}
	}

	static AnalyticsService()
	{
		string? v = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
		object version;
		if (v != null)
		{
			int i = v.IndexOf('+');
			if (i >= 0)
			{
				version = v.Substring(0, i);
				goto IL_0055;
			}
		}
		version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "?";
		goto IL_0055;
		IL_0055:
		Version = (string)version;
	}
}
