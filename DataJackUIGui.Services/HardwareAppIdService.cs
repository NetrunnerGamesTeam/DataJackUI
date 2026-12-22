using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DataJackUIGui.Services;

public class HardwareAppIdService
{
	private sealed record HardwareApp([property: JsonPropertyName("appid")] long AppId);

	private static readonly TimeSpan MaxAge = TimeSpan.FromDays(14.0);

	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true
	};

	private readonly GithubProxy _gh;

	private readonly CacheService _cache;

	private readonly HashSet<long> _ids;

	private Task? _loadTask;

	private static readonly HashSet<long> BaselineHardwareIds = new HashSet<long>
	{
		1675200L, 1059530L, 353370L, 353380L, 250820L, 613270L, 613260L, 253980L, 1059550L, 2138590L,
		228980L, 1007L, 7L, 1826330L, 1070560L, 1391110L, 1628350L
	};

	public HardwareAppIdService(GithubProxy gh, CacheService cache)
	{
		_gh = gh;
		_cache = cache;
		HashSet<long> hashSet = new HashSet<long>();
		foreach (long baselineHardwareId in BaselineHardwareIds)
		{
			hashSet.Add(baselineHardwareId);
		}
		foreach (long hardwareAppId in cache.GetHardwareAppIds())
		{
			hashSet.Add(hardwareAppId);
		}
		_ids = hashSet;
	}

	public bool IsBlacklisted(long appId)
	{
		return _ids.Contains(appId);
	}

	public Task EnsureFreshAsync()
	{
		return _loadTask ?? (_loadTask = RefreshIfStaleAsync());
	}

	private async Task RefreshIfStaleAsync()
	{
		long fetchedAt = _cache.GetHardwareAppIdsFetchedAt();
		if (fetchedAt > 0 && _ids.Count > BaselineHardwareIds.Count && DateTimeOffset.UtcNow - DateTimeOffset.FromUnixTimeMilliseconds(fetchedAt) < MaxAge)
		{
			return;
		}
		try
		{
			using HttpResponseMessage? res = await _gh.SendAsync("https://raw.githubusercontent.com/jsnli/steamappidlist/master/data/hardware_appid.json");
			if (res == null || !res.IsSuccessStatusCode)
			{
				return;
			}
			List<HardwareApp>? apps = JsonSerializer.Deserialize<List<HardwareApp>>(await res.Content.ReadAsStringAsync(), JsonOpts);
			if (apps == null || apps.Count <= 0)
			{
				return;
			}
			foreach (HardwareApp a in apps)
			{
				_ids.Add(a.AppId);
			}
			_cache.SaveHardwareAppIds(_ids.ToArray(), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
		}
		catch
		{
		}
	}
}
