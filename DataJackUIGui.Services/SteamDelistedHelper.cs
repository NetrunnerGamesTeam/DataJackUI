using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DataJackUIGui.Services;

public static class SteamDelistedHelper
{
	private static readonly string DetailsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "details");

	private static readonly string DelistedCacheFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "delisted_apps.json");

	private static readonly ConcurrentDictionary<long, bool> _memoryCache = new ConcurrentDictionary<long, bool>();

	private static readonly HttpClient _httpClient = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(10.0)
	};

	private static bool _delistedListLoaded = false;

	private static readonly object _syncLock = new object();

	public static async Task EnsureDelistedListLoadedAsync()
	{
		if (_delistedListLoaded)
		{
			return;
		}
		lock (_syncLock)
		{
			if (_delistedListLoaded)
			{
				return;
			}
			_delistedListLoaded = true;
		}
		try
		{
			if (File.Exists(DelistedCacheFile))
			{
				HashSet<long>? ids = JsonSerializer.Deserialize<HashSet<long>>(await File.ReadAllTextAsync(DelistedCacheFile));
				if (ids != null)
				{
					foreach (long id in ids)
					{
						_memoryCache[id] = true;
					}
				}
			}
		}
		catch
		{
		}
		_ = Task.Run(async delegate
		{
			_ = 3;
			try
			{
				FileInfo fileInfo = new FileInfo(DelistedCacheFile);
				if (!fileInfo.Exists || !((DateTime.UtcNow - fileInfo.LastWriteTimeUtc).TotalDays < 7.0))
				{
					using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, "https://steam-tracker.com/api?action=GetAppListV3");
					req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
					using HttpResponseMessage resp = await _httpClient.SendAsync(req);
					if (!resp.IsSuccessStatusCode)
					{
						return;
					}
					using Stream stream = await resp.Content.ReadAsStreamAsync();
					using JsonDocument doc = await JsonDocument.ParseAsync(stream);
					if (doc.RootElement.TryGetProperty("removed_apps", out var apps) && apps.ValueKind == JsonValueKind.Array)
					{
						HashSet<long> idSet = new HashSet<long>();
						foreach (JsonElement item2 in apps.EnumerateArray())
						{
							if (item2.TryGetProperty("appid", out var appidProp) && appidProp.TryGetInt64(out var aid))
							{
								idSet.Add(aid);
								_memoryCache[aid] = true;
							}
						}
						if (idSet.Count > 0)
						{
							string? dir = Path.GetDirectoryName(DelistedCacheFile);
							if (!string.IsNullOrEmpty(dir))
							{
								Directory.CreateDirectory(dir);
							}
							await File.WriteAllTextAsync(DelistedCacheFile, JsonSerializer.Serialize(idSet));
						}
					}
				}
			}
			catch
			{
			}
		});
	}

	public static bool? CheckDelistedFast(long appid)
	{
		if (_memoryCache.TryGetValue(appid, out var delisted))
		{
			return delisted;
		}
		try
		{
			string path = Path.Combine(DetailsDir, $"{appid}.json");
			if (!File.Exists(path))
			{
				return null;
			}
			string raw = File.ReadAllText(path);
			if (string.IsNullOrWhiteSpace(raw) || raw == "{}")
			{
				_memoryCache[appid] = true;
				return true;
			}
			using JsonDocument doc = JsonDocument.Parse(raw);
			JsonElement d = doc.RootElement;
			JsonElement f;
			bool num = d.TryGetProperty("is_free", out f) && f.GetBoolean();
			JsonElement value;
			bool hasPrice = d.TryGetProperty("price_overview", out value);
			JsonElement pkgs;
			int pkgCount = ((d.TryGetProperty("package_groups", out pkgs) && pkgs.ValueKind == JsonValueKind.Array) ? pkgs.GetArrayLength() : 0);
			bool isDelisted = !num && !hasPrice && pkgCount == 0;
			_memoryCache[appid] = isDelisted;
			return isDelisted;
		}
		catch
		{
			return null;
		}
	}

	public static void MarkDelisted(long appid, bool isDelisted)
	{
		_memoryCache[appid] = isDelisted;
	}

	public static async Task<bool> IsDelistedAsync(long appid, CancellationToken ct = default(CancellationToken))
	{
		bool? fast = CheckDelistedFast(appid);
		if (fast.HasValue)
		{
			return fast.Value;
		}
		try
		{
			string url = $"https://store.steampowered.com/api/appdetails?appids={appid}&filters=basic,price_overview&cc=US&l=english";
			using HttpResponseMessage res = await _httpClient.GetAsync(url, ct);
			if (!res.IsSuccessStatusCode)
			{
				return false;
			}
			using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
			JsonElement value = doc.RootElement;
			if (!value.TryGetProperty(appid.ToString(), out var entry))
			{
				return false;
			}
			if (!entry.TryGetProperty("success", out var s) || !s.GetBoolean())
			{
				_memoryCache[appid] = true;
				return true;
			}
			if (entry.TryGetProperty("data", out var data))
			{
				JsonElement f;
				bool num = data.TryGetProperty("is_free", out f) && f.GetBoolean();
				bool hasPrice = data.TryGetProperty("price_overview", out value);
				bool isDelisted = !num && !hasPrice;
				_memoryCache[appid] = isDelisted;
				return isDelisted;
			}
		}
		catch
		{
		}
		return false;
	}
}
