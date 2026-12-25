using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace DataJackUIGui.Services;

[Flags]
public enum DrmType
{
	None = 0,
	Steamworks = 1 << 0,
	Denuvo = 1 << 1,
	KernelAntiCheat = 1 << 2,
	PublisherLauncher = 1 << 3,
	AlwaysOnline = 1 << 4,
	CustomThirdParty = 1 << 5
}

public class DenuvoService
{
	private static readonly TimeSpan MaxAge = TimeSpan.FromDays(7.0);

	private readonly CacheService _cache;

	private readonly HashSet<long> _activeIds;

	private readonly HashSet<long> _removedIds;

	private readonly Dictionary<long, DrmType> _drmFlags = new Dictionary<long, DrmType>();

	private readonly Dictionary<long, HashSet<string>> _drmLabels = new Dictionary<long, HashSet<string>>();

	private Task? _syncTask;

	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(15.0)
	};

	public static readonly HashSet<long> BlockedAppIds = new HashSet<long> { 250820L };

	public static readonly HashSet<long> BaselineActiveIds = new HashSet<long>
	{
		234140L, 265300L, 285190L, 287700L, 304390L, 312650L, 312660L, 312670L, 315210L, 321960L,
		337000L, 356190L, 364360L, 368260L, 371660L, 374520L, 375910L, 391040L, 408250L, 410570L,
		420560L, 427100L, 429660L, 436780L, 438490L, 445310L, 446560L, 447040L, 456610L, 458770L,
		460870L, 460930L, 465280L, 466130L, 470220L, 482730L, 482750L, 488790L, 491540L, 493340L,
		515220L, 517630L, 526980L, 530070L, 532210L, 543460L, 546050L, 552520L, 562810L, 574050L,
		579820L, 582160L, 585080L, 592580L, 592600L, 594570L, 609150L, 621830L, 624090L, 624120L,
		626690L, 629820L, 637100L, 637650L, 641080L, 648350L, 650070L, 650510L, 678950L, 678960L,
		694280L, 700600L, 703080L, 714370L, 719950L, 737800L, 738530L, 742120L, 752480L, 770240L,
		775430L, 785260L, 790540L, 790820L, 801800L, 809890L, 812140L, 845070L, 872790L, 872820L,
		916440L, 928600L, 939960L, 950050L, 953580L, 990080L, 996470L, 1029690L, 1038250L, 1064070L,
		1088850L, 1099410L, 1100600L, 1113000L, 1134570L, 1142710L, 1222680L, 1222690L, 1222730L, 1225560L,
		1225570L, 1225580L, 1225590L, 1233570L, 1235140L, 1237320L, 1237950L, 1237980L, 1238080L, 1238810L,
		1238840L, 1238880L, 1239520L, 1244460L, 1252330L, 1259970L, 1262540L, 1262580L, 1263850L, 1263860L,
		1273400L, 1282590L, 1285190L, 1294810L, 1295660L, 1307710L, 1313860L, 1328660L, 1357840L, 1364780L,
		1382330L, 1413480L, 1451190L, 1462570L, 1487210L, 1490890L, 1506830L, 1517290L, 1519350L, 1569040L,
		1570010L, 1602010L, 1611910L, 1649080L, 1665460L, 1677350L, 1687950L, 1692250L, 1693980L, 1708520L,
		1761390L, 1777620L, 1785650L, 1794960L, 1795190L, 1805480L, 1808700L, 1809700L, 1810820L, 1811260L,
		1844380L, 1846380L, 1849250L, 1868170L, 1868180L, 1875830L, 1904540L, 1938010L, 1941540L, 1944790L,
		1963680L, 1971870L, 2022670L, 2051010L, 2055290L, 2058030L, 2058180L, 2058190L, 2072450L, 2096600L,
		2096610L, 2108330L, 2161700L, 2169200L, 2185060L, 2208920L, 2215200L, 2215260L, 2221920L, 2231380L,
		2239550L, 2244210L, 2246340L, 2252570L, 2254740L, 2287220L, 2288340L, 2288350L, 2338770L, 2358720L,
		2361770L, 2369390L, 2375550L, 2379390L, 2383760L, 2385530L, 2395210L, 2424110L, 2486820L, 2488620L,
		2495100L, 2513280L, 2556990L, 2582560L, 2591280L, 2604480L, 2624870L, 2638890L, 2649560L, 2669320L,
		2679460L, 2680010L, 2688950L, 2741360L, 2750080L, 2751000L, 2840770L, 2842040L, 2852190L, 2853730L,
		2878600L, 2878980L, 2924540L, 2928600L, 2929170L, 2958130L, 2963950L, 3010270L, 3035570L, 3059520L,
		3061810L, 3094260L, 3159330L, 3219030L, 3230400L, 3259780L, 3274580L, 3321460L, 3357650L, 3405690L,
		3472040L, 3483510L, 3489700L, 3551340L, 3558670L, 3603000L, 3621390L, 3681610L, 3717070L, 3751950L,
		3764200L, 3809850L, 3936610L, 3937550L, 4013150L, 4078430L, 4080220L, 4084710L, 4115450L, 4128400L,
		4148530L, 4260840L, 4354570L
	};

	private static readonly HashSet<long> BaselineRemovedIds = new HashSet<long>
	{
		208650L, 221680L, 223100L, 225540L, 236870L, 300060L, 304430L, 304530L, 350640L, 368070L,
		379720L, 384190L, 389730L, 391220L, 397540L, 401760L, 403640L, 412020L, 417430L, 418370L,
		435100L, 440900L, 461870L, 464340L, 480490L, 493200L, 493840L, 494670L, 501590L, 502500L,
		515180L, 524220L, 534380L, 535930L, 544750L, 548570L, 554620L, 579020L, 582010L, 584400L,
		595520L, 601150L, 614570L, 627270L, 633230L, 638970L, 668580L, 712100L, 741820L, 742300L,
		750130L, 750920L, 760060L, 779340L, 782330L, 834280L, 863550L, 883710L, 921570L, 924970L,
		924980L, 952060L, 952070L, 960910L, 960990L, 976310L, 976590L, 989690L, 997070L, 1004640L,
		1012840L, 1030840L, 1056960L, 1072420L, 1080110L, 1113560L, 1113570L, 1135300L, 1172380L, 1179580L,
		1190460L, 1196590L, 1222140L, 1222700L, 1237970L, 1238000L, 1277400L, 1286680L, 1295510L, 1324130L,
		1328670L, 1341050L, 1345890L, 1358750L, 1399080L, 1446650L, 1446780L, 1451810L, 1454970L, 1475810L,
		1485590L, 1496790L, 1544020L, 1577120L, 1588010L, 1627720L, 1677280L, 1680880L, 1715130L, 1748660L,
		1774580L, 1776380L, 1798010L, 1798020L, 1817230L, 1840080L, 1850510L, 1874000L, 1890740L, 1895810L,
		1909950L, 1937780L, 1963210L, 1967430L, 1971650L, 2009100L, 2014380L, 2050650L, 2054970L, 2078040L,
		2109370L, 2187220L, 2316580L, 2356560L, 2374190L, 2401970L, 2455640L, 2456740L, 2490990L, 2510710L,
		2527390L, 2631250L, 2701660L, 2844850L, 2893570L, 3017860L
	};

	public DenuvoService(CacheService cache)
	{
		_cache = cache;
		HashSet<long> hashSet = new HashSet<long>();
		foreach (long baselineActiveId in BaselineActiveIds)
		{
			hashSet.Add(baselineActiveId);
		}
		foreach (long denuvoActiveAppId in cache.GetDenuvoActiveAppIds())
		{
			hashSet.Add(denuvoActiveAppId);
		}
		_activeIds = hashSet;
		_activeIds.ExceptWith(BlockedAppIds);
		hashSet = new HashSet<long>();
		foreach (long baselineRemovedId in BaselineRemovedIds)
		{
			hashSet.Add(baselineRemovedId);
		}
		foreach (long denuvoRemovedAppId in cache.GetDenuvoRemovedAppIds())
		{
			hashSet.Add(denuvoRemovedAppId);
		}
		_removedIds = hashSet;
	}

	public bool IsDenuvo(long appId)
	{
		if (BlockedAppIds.Contains(appId) || _removedIds.Contains(appId))
		{
			return false;
		}
		return _activeIds.Contains(appId);
	}

	public bool IsDenuvoRemoved(long appId)
	{
		return _removedIds.Contains(appId);
	}

	public DrmType GetDrmFlags(long appId)
	{
		DrmType flags = DrmType.None;
		lock (_activeIds)
		{
			if (_drmFlags.TryGetValue(appId, out var stored))
			{
				flags |= stored;
			}
		}
		if (IsDenuvo(appId))
		{
			flags |= DrmType.Denuvo;
		}
		else if (_removedIds.Contains(appId))
		{
			flags &= ~DrmType.Denuvo;
		}
		return flags;
	}

	public IReadOnlyCollection<string> GetDrmLabels(long appId)
	{
		lock (_activeIds)
		{
			if (_drmLabels.TryGetValue(appId, out var labels))
			{
				return new List<string>(labels);
			}
		}
		return IsDenuvo(appId) ? new[] { "denuvo" } : Array.Empty<string>();
	}

	private static DrmType MapBucketToFlag(string bucket) => bucket switch
	{
		"denuvo" => DrmType.Denuvo,
		"ubisoft_connect" or "ea_app" or "rockstar_launcher" or "bethesda_net" or "kalypso_launcher" or "paradox_plaza" or "2k_accounts" or "stardock" or "maniaplanet" or "xbox_live" or "gfwl" => DrmType.PublisherLauncher,
		"ea_always_online" => DrmType.AlwaysOnline,
		"vmprotect" or "arxan" or "securom" or "starforce" or "tages_solidshield" or "gamespy" => DrmType.CustomThirdParty,
		_ => DrmType.CustomThirdParty
	};

	public Task EnsureFreshAsync()
	{
		return _syncTask ?? (_syncTask = RefreshIfStaleAsync());
	}

	private async Task RefreshIfStaleAsync()
	{
		_ = 3;
		try
		{
			long lastMs = _cache.GetDenuvoAppIdsFetchedAt();
			if (lastMs > 0 && DateTimeOffset.UtcNow - DateTimeOffset.FromUnixTimeMilliseconds(lastMs) < MaxAge)
			{
				return;
			}
			try
			{
				string edgeUrl = "https://drm.netrunnergames.workers.dev/api/denuvo/list";
				using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, edgeUrl);
				using HttpResponseMessage res = await Http.SendAsync(req);
				if (res.IsSuccessStatusCode)
				{
					using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
					JsonElement root = doc.RootElement;
					HashSet<long> newActive = new HashSet<long>();
					HashSet<long> newRemoved = new HashSet<long>();
					if (root.TryGetProperty("active", out var actEl) && actEl.ValueKind == JsonValueKind.Array)
					{
						foreach (JsonElement item in actEl.EnumerateArray())
						{
							if (item.TryGetInt64(out var id))
							{
								newActive.Add(id);
							}
						}
					}
					if (root.TryGetProperty("removed", out var remEl) && remEl.ValueKind == JsonValueKind.Array)
					{
						foreach (JsonElement item2 in remEl.EnumerateArray())
						{
							if (item2.TryGetInt64(out var id2))
							{
								newRemoved.Add(id2);
							}
						}
					}
					Dictionary<long, DrmType> newFlags = new Dictionary<long, DrmType>();
					Dictionary<long, HashSet<string>> newLabels = new Dictionary<long, HashSet<string>>();
					if (root.TryGetProperty("by_drm", out var byDrmEl) && byDrmEl.ValueKind == JsonValueKind.Object)
					{
						foreach (JsonProperty prop in byDrmEl.EnumerateObject())
						{
							if (prop.Value.ValueKind != JsonValueKind.Array)
							{
								continue;
							}
							DrmType flag = MapBucketToFlag(prop.Name);
							foreach (JsonElement item3 in prop.Value.EnumerateArray())
							{
								if (!item3.TryGetInt64(out var id3b))
								{
									continue;
								}
								newFlags[id3b] = (newFlags.TryGetValue(id3b, out var existing) ? (existing | flag) : flag);
								if (!newLabels.TryGetValue(id3b, out var labelSet))
								{
									labelSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
									newLabels[id3b] = labelSet;
								}
								labelSet.Add(prop.Name);
							}
						}
					}
					if (newActive.Count > 0 || newRemoved.Count > 0 || newFlags.Count > 0)
					{
						lock (_activeIds)
						{
							foreach (long id3 in newActive)
							{
								_activeIds.Add(id3);
							}
							foreach (long id4 in newRemoved)
							{
								_removedIds.Add(id4);
								_activeIds.Remove(id4);
							}
							_drmFlags.Clear();
							foreach (var kv in newFlags)
							{
								_drmFlags[kv.Key] = kv.Value;
							}
							_drmLabels.Clear();
							foreach (var kv in newLabels)
							{
								_drmLabels[kv.Key] = kv.Value;
							}
						}
						_cache.SaveDenuvoAppIds(_activeIds, _removedIds, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
						return;
					}
				}
			}
			catch
			{
			}
			HashSet<long> fetched = new HashSet<long>();
			for (int start = 0; start < 400; start += 50)
			{
				string url = $"https://store.steampowered.com/curator/26095454/ajaxgetfilteredrecommendations/render/?query=&start={start}&count=50";
				using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
				req.Headers.TryAddWithoutValidation("User-Agent", "DataJackUI (https://netrunner.games)");
				using HttpResponseMessage res = await Http.SendAsync(req);
				if (!res.IsSuccessStatusCode)
				{
					break;
				}
				MatchCollection matches = Regex.Matches(await res.Content.ReadAsStringAsync(), "(?s)<div[^>]*class=\"recommendation\".*?data-ds-appid=\"(\\d+)\".*?recommendation_type_ctn.*?<span class='([^']+)'");
				if (matches.Count == 0)
				{
					break;
				}
				foreach (Match m in matches)
				{
					if (long.TryParse(m.Groups[1].Value, out var id5) && m.Groups[2].Value == "color_not_recommended" && !_removedIds.Contains(id5))
					{
						fetched.Add(id5);
					}
				}
				continue;
			}
			if (fetched.Count <= 0)
			{
				return;
			}
			lock (_activeIds)
			{
				foreach (long id6 in fetched)
				{
					_activeIds.Add(id6);
				}
			}
			_cache.SaveDenuvoAppIds(_activeIds, _removedIds, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
		}
		catch
		{
		}
	}
}
