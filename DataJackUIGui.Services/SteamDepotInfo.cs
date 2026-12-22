using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DataJackUIGui.Services;

public class SteamDepotInfo
{
	private static readonly TimeSpan FailureTtl = TimeSpan.FromSeconds(60.0);

	private readonly HttpClient _http;

	private readonly ConcurrentDictionary<long, (AppDepotInfo? Info, DateTime At)> _cache = new ConcurrentDictionary<long, (AppDepotInfo?, DateTime)>();

	private readonly ConcurrentDictionary<long, Task<AppDepotInfo?>> _inFlight = new ConcurrentDictionary<long, Task<AppDepotInfo?>>();

	internal Func<DateTime> UtcNow { get; init; } = () => DateTime.UtcNow;

	public SteamDepotInfo()
		: this(new HttpClientHandler())
	{
	}

	internal SteamDepotInfo(HttpMessageHandler handler)
	{
		_http = new HttpClient(handler)
		{
			Timeout = TimeSpan.FromSeconds(15.0)
		};
	}

	public Task<AppDepotInfo?> GetAsync(long appId, CancellationToken ct = default(CancellationToken))
	{
		if (_cache.TryGetValue(appId, out (AppDepotInfo?, DateTime) hit) && (hit.Item1 is not null || UtcNow() - hit.Item2 < FailureTtl))
		{
			return Task.FromResult(hit.Item1);
		}
		Task<AppDepotInfo?> orAdd = _inFlight.GetOrAdd(appId, (long id) => FetchAsync(id, ct));
		if (orAdd.IsCompleted)
		{
			_inFlight.TryRemove(appId, out _);
		}
		return orAdd;
	}

	public void Invalidate(long appId)
	{
		_cache.TryRemove(appId, out (AppDepotInfo?, DateTime) _);
		_inFlight.TryRemove(appId, out _);
	}

	private async Task<AppDepotInfo?> FetchAsync(long appId, CancellationToken ct)
	{
		_ = 1;
		try
		{
			using HttpResponseMessage res = await _http.GetAsync($"https://api.steamcmd.net/v1/info/{appId}", ct);
			if (!res.IsSuccessStatusCode)
			{
				return Cache(appId, null);
			}
			using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
			if (!doc.RootElement.TryGetProperty("data", out var data) || !data.TryGetProperty(appId.ToString(), out var app))
			{
				return Cache(appId, null);
			}
			return Cache(appId, ParseDepotResponse(appId, app));
		}
		catch (OperationCanceledException)
		{
			return null;
		}
		catch
		{
			return Cache(appId, null);
		}
		finally
		{
			_inFlight.TryRemove(appId, out _);
		}
	}

	private AppDepotInfo ParseDepotResponse(long appId, JsonElement app)
	{
		List<ContentDepot> depots = new List<ContentDepot>();
		if (app.TryGetProperty("depots", out var depotMap) && depotMap.ValueKind == JsonValueKind.Object)
		{
			foreach (JsonProperty entry in depotMap.EnumerateObject())
			{
				if (!long.TryParse(entry.Name, out var depotId) || entry.Value.ValueKind != JsonValueKind.Object)
				{
					continue;
				}
				JsonElement v = entry.Value;
				JsonElement fromEl;
				bool isShared = v.TryGetProperty("depotfromapp", out fromEl);
				long fa;
				long? fromAppId = ((isShared && long.TryParse(fromEl.GetString(), out fa)) ? new long?(fa) : ((long?)null));
				JsonElement dlcEl;
				long dlc;
				long? dlcAppId = ((v.TryGetProperty("dlcappid", out dlcEl) && long.TryParse(dlcEl.GetString(), out dlc)) ? new long?(dlc) : ((long?)null));
				string? os = null;
				string? lang = null;
				if (v.TryGetProperty("config", out var cfg) && cfg.ValueKind == JsonValueKind.Object)
				{
					if (cfg.TryGetProperty("oslist", out var osEl))
					{
						os = osEl.GetString();
					}
					JsonElement l2;
					if (cfg.TryGetProperty("dlclanguage", out var lEl))
					{
						lang = lEl.GetString();
					}
					else if (cfg.TryGetProperty("language", out l2))
					{
						lang = l2.GetString();
					}
				}
				depots.Add(new ContentDepot(depotId, ReadPublicSize(v), dlcAppId, isShared, os, lang, ReadPublicManifestId(v))
				{
					FromAppId = fromAppId
				});
			}
		}
		string? publicBuildId = null;
		if (app.TryGetProperty("depots", out var dm) && dm.ValueKind == JsonValueKind.Object && dm.TryGetProperty("branches", out var branches) && branches.TryGetProperty("public", out var pubBranch) && pubBranch.TryGetProperty("buildid", out var buildEl))
		{
			publicBuildId = ((buildEl.ValueKind == JsonValueKind.String) ? buildEl.GetString() : buildEl.ToString());
		}
		List<long> dlcIds = new List<long>();
		if (app.TryGetProperty("extended", out var ext) && ext.TryGetProperty("listofdlc", out var listEl))
		{
			string? csv = listEl.GetString();
			if (csv != null)
			{
				string[] array = csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
				for (int i = 0; i < array.Length; i++)
				{
					if (long.TryParse(array[i], out var id))
					{
						dlcIds.Add(id);
					}
				}
			}
		}
		string? communityIconUrl = null;
		if (app.TryGetProperty("common", out var common) && common.ValueKind == JsonValueKind.Object && common.TryGetProperty("icon", out var iconEl))
		{
			string? iconHash = iconEl.GetString();
			if (iconHash != null && iconHash.Length > 0)
			{
				communityIconUrl = $"https://shared.fastly.steamstatic.com/community_assets/images/apps/{appId}/{iconHash}.jpg";
			}
		}
		return new AppDepotInfo(appId, depots, dlcIds, ParseLaunchExes(app), publicBuildId, communityIconUrl);
	}

	private static string? ReadPublicManifestId(JsonElement depot)
	{
		if (depot.TryGetProperty("manifests", out var m) && m.TryGetProperty("public", out var pub) && pub.TryGetProperty("gid", out var gidEl))
		{
			if (gidEl.ValueKind != JsonValueKind.String)
			{
				return gidEl.ToString();
			}
			return gidEl.GetString();
		}
		return null;
	}

	private static long ReadPublicSize(JsonElement depot)
	{
		if (depot.TryGetProperty("manifests", out var m) && m.TryGetProperty("public", out var pub) && pub.TryGetProperty("size", out var sizeEl) && long.TryParse(sizeEl.GetString(), out var size))
		{
			return size;
		}
		return 0L;
	}

	private static IReadOnlyList<string> ParseLaunchExes(JsonElement app)
	{
		if (!app.TryGetProperty("config", out var cfg) || cfg.ValueKind != JsonValueKind.Object || !cfg.TryGetProperty("launch", out var launch) || launch.ValueKind != JsonValueKind.Object)
		{
			return Array.Empty<string>();
		}
		List<string> def = new List<string>();
		List<string> other = new List<string>();
		foreach (JsonProperty item in launch.EnumerateObject())
		{
			JsonElement e = item.Value;
			if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty("executable", out var exeEl))
			{
				continue;
			}
			string? exe = exeEl.GetString();
			if (exe == null || exe.Length <= 0)
			{
				continue;
			}
			bool isWindows = true;
			bool hasBeta = false;
			bool hasOwnsDlc = false;
			if (e.TryGetProperty("config", out var lc) && lc.ValueKind == JsonValueKind.Object)
			{
				if (lc.TryGetProperty("oslist", out var osEl))
				{
					string? os = osEl.GetString();
					if (os != null)
					{
						isWindows = os.Contains("windows", StringComparison.OrdinalIgnoreCase);
					}
				}
				hasBeta = lc.TryGetProperty("betakey", out var bk) && !string.IsNullOrWhiteSpace(bk.GetString());
				hasOwnsDlc = lc.TryGetProperty("ownsdlc", out var _);
			}
			if (!(!isWindows || hasBeta || hasOwnsDlc))
			{
				string norm = exe.Replace('/', '\\');
				((e.TryGetProperty("type", out var tEl) && string.Equals(tEl.GetString(), "default", StringComparison.OrdinalIgnoreCase)) ? def : other).Add(norm);
			}
		}
		return def.Concat(other).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToList();
	}

	private AppDepotInfo? Cache(long appId, AppDepotInfo? info)
	{
		_cache[appId] = (info, UtcNow());
		return info;
	}
}
