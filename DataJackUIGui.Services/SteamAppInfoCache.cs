using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using DataJackUIGui.Models;

namespace DataJackUIGui.Services;

public class SteamAppInfoCache
{
	private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui");

	private static readonly string DetailsDir = Path.Combine(Dir, "details");

	private readonly HttpClient _http;

	private readonly ConcurrentDictionary<long, SteamAppInfo?> _cache = new ConcurrentDictionary<long, SteamAppInfo?>();

	private readonly CacheService _cache2;

	private readonly SteamAppListCache? _appList;

	private readonly SemaphoreSlim _rateGate = new SemaphoreSlim(1, 1);

	private readonly Queue<DateTime> _requestTimes = new Queue<DateTime>();

	private static readonly TimeSpan Window = TimeSpan.FromSeconds(200.0);

	private const int MaxPerWindow = 190;

	private DateTime _lastPersist = DateTime.MinValue;

	private readonly ConcurrentDictionary<long, AppFilterData> _filterCache = new ConcurrentDictionary<long, AppFilterData>();

	private readonly ConcurrentDictionary<long, AppOverview> _overviewCache = new ConcurrentDictionary<long, AppOverview>();

	private int _interactiveWaiting;

	public SteamAppInfoCache(CacheService cache, SteamAppListCache? appList = null)
	{
		_cache2 = cache;
		_appList = appList;
		_http = new HttpClient
		{
			Timeout = TimeSpan.FromSeconds(15.0)
		};
		DateTime now = DateTime.UtcNow;
		foreach (long steamApiRequestTime in _cache2.GetSteamApiRequestTimes())
		{
			DateTime t = DateTimeOffset.FromUnixTimeMilliseconds(steamApiRequestTime).UtcDateTime;
			if (now - t < Window)
			{
				_requestTimes.Enqueue(t);
			}
		}
	}

	public static string GuessHeaderImageUrl(long appid)
	{
		return $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appid}/header.jpg";
	}

	public SteamAppInfo? GetCached(long appid)
	{
		if (_cache.TryGetValue(appid, out SteamAppInfo? info) && info is not null)
		{
			return info;
		}
		SteamAppInfo? fromDisk = ReadInfoFromDetails(appid);
		if (fromDisk is not null)
		{
			_cache[appid] = fromDisk;
		}
		return fromDisk;
	}

	private static SteamAppInfo? ReadInfoFromDetails(long appid)
	{
		try
		{
			if (!File.Exists(DetailsPath(appid)))
			{
				return null;
			}
			using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(DetailsPath(appid)));
			JsonElement d = doc.RootElement;
			if (d.ValueKind != JsonValueKind.Object)
			{
				return null;
			}
			JsonElement n;
			string? name = (d.TryGetProperty("name", out n) ? n.GetString() : null);
			if (string.IsNullOrWhiteSpace(name))
			{
				return null;
			}
			JsonElement img;
			string? image = SteamCdnUrl.Sanitize(d.TryGetProperty("header_image", out img) ? img.GetString() : null);
			return new SteamAppInfo(name, image);
		}
		catch
		{
			return null;
		}
	}

	public async Task<SteamAppInfo?> ResolveAsync(long appid, CancellationToken ct = default(CancellationToken))
	{
		if (_cache.TryGetValue(appid, out SteamAppInfo? hit) && hit is not null)
		{
			return hit;
		}
		string url = $"https://store.steampowered.com/api/appdetails?appids={appid}&cc=us&l=english";
		for (int attempt = 0; attempt < 3; attempt++)
		{
			await ThrottleAsync(ct);
			try
			{
				using HttpResponseMessage res = await _http.GetAsync(url, ct);
				HttpStatusCode statusCode = res.StatusCode;
				if ((statusCode == HttpStatusCode.Forbidden || statusCode == HttpStatusCode.TooManyRequests) ? true : false)
				{
					if (attempt >= 2)
					{
						return null;
					}
					await Task.Delay(TimeSpan.FromSeconds(4 * (attempt + 1)), ct);
					continue;
				}
				if (!res.IsSuccessStatusCode)
				{
					return null;
				}
				using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
				return await ParseAndCacheDetailsAsync(doc, appid);
			}
			catch (OperationCanceledException)
			{
				return null;
			}
			catch
			{
				return null;
			}
		}
		return await FetchFallbackDetailsAsync(appid, ct);
	}

	private async Task<SteamAppInfo?> ParseAndCacheDetailsAsync(JsonDocument doc, long appid)
	{
		JsonElement entry = doc.RootElement.GetProperty(appid.ToString());
		if (!entry.GetProperty("success").GetBoolean())
		{
			SteamAppInfo? fallback = await FetchFallbackDetailsAsync(appid, default(CancellationToken));
			if (fallback is not null)
			{
				return fallback;
			}
			_ = SaveFullDetailsAsync(appid, "{}");
			return null;
		}
		JsonElement data = entry.GetProperty("data");
		string? name = data.GetProperty("name").GetString();
		if (string.IsNullOrWhiteSpace(name))
		{
			return null;
		}
		JsonElement img;
		string? image = SteamCdnUrl.Sanitize(data.TryGetProperty("header_image", out img) ? img.GetString() : null);
		SteamAppInfo info = new SteamAppInfo(name, image);
		_cache[appid] = info;
		_appList?.AddOrUpdate(appid, name);
		_ = SaveFullDetailsAsync(appid, data.GetRawText());
		return info;
	}

	private async Task<SteamAppInfo?> FetchFallbackDetailsAsync(long appid, CancellationToken ct)
	{
		_ = 1;
		try
		{
			string url = $"{"https://auth.netrunnergames.workers.dev"}/api/game-fallback?appid={appid}";
			using HttpResponseMessage res = await _http.GetAsync(url, ct);
			if (!res.IsSuccessStatusCode)
			{
				return null;
			}
			using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
			JsonElement root = doc.RootElement;
			if (root.TryGetProperty("success", out var s) && s.GetBoolean())
			{
				JsonElement n;
				string? name = (root.TryGetProperty("name", out n) ? n.GetString() : null);
				JsonElement h;
				string? headerImage = (root.TryGetProperty("header_image", out h) ? h.GetString() : null);
				if (!string.IsNullOrWhiteSpace(name))
				{
					SteamAppInfo info = new SteamAppInfo(name, headerImage);
					_cache[appid] = info;
					_appList?.AddOrUpdate(appid, name);
					Dictionary<string, object?> dict = new Dictionary<string, object?>
					{
						["name"] = name,
						["header_image"] = headerImage
					};
					if (root.TryGetProperty("short_description", out var desc))
					{
						string? dStr = desc.GetString();
						if (dStr != null)
						{
							dict["short_description"] = dStr;
						}
					}
					if (root.TryGetProperty("genres", out var gArr) && gArr.ValueKind == JsonValueKind.Array)
					{
						List<Dictionary<string, string>> genres = new List<Dictionary<string, string>>();
						foreach (JsonElement item in gArr.EnumerateArray())
						{
							string? gName = item.GetString();
							if (gName != null)
							{
								genres.Add(new Dictionary<string, string> { ["description"] = gName });
							}
						}
						dict["genres"] = genres;
					}
					_ = SaveFullDetailsAsync(appid, JsonSerializer.Serialize(dict));
					return info;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public bool HasFullDetails(long appid)
	{
		return File.Exists(DetailsPath(appid));
	}

	public string? GetFullDetails(long appid)
	{
		try
		{
			return HasFullDetails(appid) ? File.ReadAllText(DetailsPath(appid)) : null;
		}
		catch
		{
			return null;
		}
	}

	public AppFilterData? GetFilterData(long appid)
	{
		if (_filterCache.TryGetValue(appid, out AppFilterData? memo))
		{
			return memo;
		}
		string? raw = GetFullDetails(appid);
		if (raw == null)
		{
			return null;
		}
		try
		{
			using JsonDocument doc = JsonDocument.Parse(raw);
			JsonElement d = doc.RootElement;
			JsonElement t;
			string? type = (d.TryGetProperty("type", out t) ? t.GetString() : null);
			List<string> genres = new List<string>();
			if (d.TryGetProperty("genres", out var g) && g.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item2 in g.EnumerateArray())
				{
					if (item2.TryGetProperty("description", out var desc))
					{
						string? s = desc.GetString();
						if (s != null)
						{
							genres.Add(s);
						}
					}
				}
			}
			bool win = false;
			bool mac = false;
			bool lin = false;
			if (d.TryGetProperty("platforms", out var p) && p.ValueKind == JsonValueKind.Object)
			{
				win = p.TryGetProperty("windows", out var w) && w.ValueKind == JsonValueKind.True;
				mac = p.TryGetProperty("mac", out var m) && m.ValueKind == JsonValueKind.True;
				lin = p.TryGetProperty("linux", out var l) && l.ValueKind == JsonValueKind.True;
			}
			int? year = null;
			DateTime? releaseDate = null;
			string? releaseDateText = null;
			if (d.TryGetProperty("release_date", out var rd) && rd.TryGetProperty("date", out var dateEl))
			{
				string? ds = dateEl.GetString();
				if (ds != null)
				{
					releaseDateText = (string.IsNullOrWhiteSpace(ds) ? null : ds.Trim());
					if (DateTime.TryParse(ds, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
					{
						releaseDate = parsed;
						year = parsed.Year;
					}
					else
					{
						Match m2 = Regex.Match(ds, "\\b(19|20)\\d{2}\\b");
						if (m2.Success && int.TryParse(m2.Value, out var y))
						{
							year = y;
							releaseDate = new DateTime(y, 1, 1);
						}
					}
				}
			}
			JsonElement f;
			bool isFree = d.TryGetProperty("is_free", out f) && f.ValueKind == JsonValueKind.True;
			int? meta = null;
			if (d.TryGetProperty("metacritic", out var mc) && mc.TryGetProperty("score", out var sc) && sc.TryGetInt32(out var score))
			{
				meta = score;
			}
			long? reviews = null;
			if (d.TryGetProperty("recommendations", out var rec) && rec.TryGetProperty("total", out var tot) && tot.TryGetInt64(out var rv))
			{
				reviews = rv;
			}
			bool isAdult = false;
			if (d.TryGetProperty("content_descriptors", out var cd) && cd.TryGetProperty("ids", out var ids) && ids.ValueKind == JsonValueKind.Array)
			{
				isAdult = ids.EnumerateArray().Any(delegate(JsonElement e)
				{
					int value;
					bool flag = e.TryGetInt32(out value);
					if (flag)
					{
						bool flag2 = (uint)(value - 3) <= 1u;
						flag = flag2;
					}
					return flag;
				});
			}
			AppFilterData result = new AppFilterData(type, genres, win, mac, lin, year, releaseDate, releaseDateText, isFree, meta, reviews, isAdult);
			_filterCache[appid] = result;
			return result;
		}
		catch
		{
			return null;
		}
	}

	public AppOverview? GetOverview(long appid)
	{
		if (_overviewCache.TryGetValue(appid, out AppOverview? memo))
		{
			return memo;
		}
		string? raw = GetFullDetails(appid);
		if (string.IsNullOrWhiteSpace(raw) || raw == "{}")
		{
			return null;
		}
		try
		{
			using JsonDocument doc = JsonDocument.Parse(raw);
			JsonElement d = doc.RootElement;
			JsonElement sd;
			string? blurb = (d.TryGetProperty("short_description", out sd) ? sd.GetString() : null);
			if (!string.IsNullOrWhiteSpace(blurb))
			{
				blurb = WebUtility.HtmlDecode(blurb).Trim();
			}
			AppOverview overview = new AppOverview(string.IsNullOrWhiteSpace(blurb) ? null : blurb, ReadStringArray(d, "developers"), ReadStringArray(d, "publishers"), ReadDescriptions(d, "genres"));
			_overviewCache[appid] = overview;
			return overview;
		}
		catch
		{
			return null;
		}
	}

	private static List<string> ReadStringArray(JsonElement d, string property)
	{
		List<string> list = new List<string>();
		if (d.TryGetProperty(property, out var arr) && arr.ValueKind == JsonValueKind.Array)
		{
			foreach (JsonElement item2 in arr.EnumerateArray())
			{
				string? s = item2.GetString();
				if (s != null && !string.IsNullOrWhiteSpace(s))
				{
					list.Add(WebUtility.HtmlDecode(s).Trim());
				}
			}
		}
		return list;
	}

	private static List<string> ReadDescriptions(JsonElement d, string property)
	{
		List<string> list = new List<string>();
		if (d.TryGetProperty(property, out var arr) && arr.ValueKind == JsonValueKind.Array)
		{
			foreach (JsonElement item2 in arr.EnumerateArray())
			{
				if (item2.TryGetProperty("description", out var desc))
				{
					string? s = desc.GetString();
					if (s != null)
					{
						list.Add(WebUtility.HtmlDecode(s).Trim());
					}
				}
			}
		}
		return list;
	}

	public async Task<GameDetails?> ResolveGameDetailsAsync(long appid, CancellationToken ct = default(CancellationToken))
	{
		await EnsureFullDetailsAsync(appid, ct);
		return GetGameDetails(appid);
	}

	public GameDetails? GetGameDetails(long appid)
	{
		string? raw = GetFullDetails(appid);
		if (string.IsNullOrWhiteSpace(raw) || raw == "{}")
		{
			return null;
		}
		try
		{
			using JsonDocument doc = JsonDocument.Parse(raw);
			JsonElement d = doc.RootElement;
			JsonElement n;
			string? name = (d.TryGetProperty("name", out n) ? n.GetString() : null);
			if (string.IsNullOrWhiteSpace(name))
			{
				return null;
			}
			JsonElement sa;
			long said;
			JsonElement t;
			JsonElement hi;
			JsonElement rd;
			JsonElement dt;
			JsonElement drm;
			return new GameDetails
			{
				Name = name,
				AppId = ((d.TryGetProperty("steam_appid", out sa) && sa.TryGetInt64(out said)) ? said : appid),
				Type = (d.TryGetProperty("type", out t) ? (t.GetString() ?? "") : ""),
				BaseAppId = ExtractBaseAppId(d),
				Genres = ExtractGenres(d),
				HeaderImage = (d.TryGetProperty("header_image", out hi) ? hi.GetString() : null),
				ReleaseDate = ((d.TryGetProperty("release_date", out rd) && rd.TryGetProperty("date", out dt)) ? dt.GetString() : null),
				DrmNotice = (d.TryGetProperty("drm_notice", out drm) ? drm.GetString() : null),
				IsDelisted = (SteamDelistedHelper.CheckDelistedFast(appid) == true)
			};
		}
		catch
		{
			return null;
		}
	}

	public bool CheckHasDenuvoFromDisk(long appid)
	{
		try
		{
			if (!File.Exists(DetailsPath(appid)))
			{
				return false;
			}
			using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(DetailsPath(appid)));
			if (doc.RootElement.TryGetProperty("drm_notice", out var drm))
			{
				string? s = drm.GetString();
				if (s != null)
				{
					return s.Contains("Denuvo", StringComparison.OrdinalIgnoreCase);
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private static List<string> ExtractGenres(JsonElement d)
	{
		List<string> genres = new List<string>();
		if (d.TryGetProperty("genres", out var g) && g.ValueKind == JsonValueKind.Array)
		{
			foreach (JsonElement item in g.EnumerateArray())
			{
				if (item.TryGetProperty("description", out var de))
				{
					string? s = de.GetString();
					if (s != null)
					{
						genres.Add(s);
					}
				}
			}
		}
		return genres;
	}

	private static string? ExtractBaseAppId(JsonElement d)
	{
		if (d.TryGetProperty("fullgame", out var fg) && fg.ValueKind == JsonValueKind.Object && fg.TryGetProperty("appid", out var fa))
		{
			if (fa.ValueKind != JsonValueKind.String)
			{
				return fa.GetRawText();
			}
			return fa.GetString();
		}
		return null;
	}

	public async Task<bool> EnsureFullDetailsAsync(long appid, CancellationToken ct = default(CancellationToken), bool background = false)
	{
		if (HasFullDetails(appid))
		{
			return true;
		}
		string url = $"https://store.steampowered.com/api/appdetails?appids={appid}&cc=us&l=english";
		for (int attempt = 0; attempt < 3; attempt++)
		{
			await ThrottleAsync(ct, background);
			try
			{
				using HttpResponseMessage res = await _http.GetAsync(url, ct);
				HttpStatusCode statusCode = res.StatusCode;
				if ((statusCode == HttpStatusCode.Forbidden || statusCode == HttpStatusCode.TooManyRequests) ? true : false)
				{
					if (attempt >= 2)
					{
						return false;
					}
					await Task.Delay(TimeSpan.FromSeconds(4 * (attempt + 1)), ct);
					continue;
				}
				if (!res.IsSuccessStatusCode)
				{
					return false;
				}
				using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
				return await ParseAndCacheFullDetailsAsync(doc, appid);
			}
			catch (OperationCanceledException)
			{
				return false;
			}
			catch
			{
				return false;
			}
		}
		return (await FetchFallbackDetailsAsync(appid, ct)) is not null;
	}

	private async Task<bool> ParseAndCacheFullDetailsAsync(JsonDocument doc, long appid)
	{
		JsonElement entry = doc.RootElement.GetProperty(appid.ToString());
		if (!entry.GetProperty("success").GetBoolean())
		{
			if ((await FetchFallbackDetailsAsync(appid, default(CancellationToken))) is not null)
			{
				return true;
			}
			await SaveFullDetailsAsync(appid, "{}");
			return true;
		}
		JsonElement data = entry.GetProperty("data");
		await SaveFullDetailsAsync(appid, data.GetRawText());
		if (data.TryGetProperty("name", out var n))
		{
			string? nm = n.GetString();
			if (nm != null && nm.Length > 0)
			{
				JsonElement img;
				string? image = (data.TryGetProperty("header_image", out img) ? img.GetString() : null);
				_cache[appid] = new SteamAppInfo(nm, image);
				_appList?.AddOrUpdate(appid, nm);
			}
		}
		return true;
	}

	public async Task BackfillFullDetailsAsync(IEnumerable<long> appids, Action? onProgress = null, CancellationToken ct = default(CancellationToken))
	{
		foreach (long appid in appids)
		{
			if (ct.IsCancellationRequested)
			{
				return;
			}
			if (!HasFullDetails(appid))
			{
				await EnsureFullDetailsAsync(appid, ct, background: true);
				onProgress?.Invoke();
				try
				{
					await Task.Delay(TimeSpan.FromMilliseconds(750.0), ct);
				}
				catch (OperationCanceledException)
				{
					return;
				}
			}
		}
	}

	private static string DetailsPath(long appid)
	{
		return Path.Combine(DetailsDir, $"{appid}.json");
	}

	private async Task SaveFullDetailsAsync(long appid, string rawJson)
	{
		try
		{
			Directory.CreateDirectory(DetailsDir);
			await File.WriteAllTextAsync(DetailsPath(appid), rawJson);
		}
		catch
		{
		}
	}

	private async Task ThrottleAsync(CancellationToken ct, bool background = false)
	{
		if (!background)
		{
			Interlocked.Increment(ref _interactiveWaiting);
		}
		try
		{
			await _rateGate.WaitAsync(ct);
			bool held = true;
			try
			{
				DateTime now;
				while (true)
				{
					if (background && Volatile.Read(in _interactiveWaiting) > 0)
					{
						_rateGate.Release();
						held = false;
						await Task.Delay(50, ct);
						await _rateGate.WaitAsync(ct);
						held = true;
						continue;
					}
					now = DateTime.UtcNow;
					while (_requestTimes.Count > 0 && now - _requestTimes.Peek() > Window)
					{
						_requestTimes.Dequeue();
					}
					if (_requestTimes.Count < 190)
					{
						break;
					}
					TimeSpan wait = _requestTimes.Peek() + Window - now;
					_rateGate.Release();
					held = false;
					await Task.Delay((wait > TimeSpan.Zero) ? wait : TimeSpan.FromMilliseconds(100.0), ct);
					await _rateGate.WaitAsync(ct);
					held = true;
				}
				_requestTimes.Enqueue(now);
				PersistWindow(now);
			}
			finally
			{
				if (held)
				{
					_rateGate.Release();
				}
			}
		}
		finally
		{
			if (!background)
			{
				Interlocked.Decrement(ref _interactiveWaiting);
			}
		}
	}

	private void PersistWindow(DateTime now)
	{
		if (!(now - _lastPersist < TimeSpan.FromSeconds(5.0)))
		{
			_lastPersist = now;
			IEnumerable<long> times = _requestTimes.Select((DateTime t) => new DateTimeOffset(t, TimeSpan.Zero).ToUnixTimeMilliseconds());
			_cache2.SaveSteamApiRequestTimes(times);
		}
	}
}
