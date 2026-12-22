using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;
using DataJackUIGui.Services.Downloads;

namespace DataJackUIGui.Services;

public class DataJackUIApiClient
{
	private sealed record StoreBrowseItemMeta(string? Name, string? HeroUrl, bool IsFree, bool Visible, int Success, int Type);

	public record WorkshopItemInfo(string WorkshopId, string Title, string AppId, string Type, string DepotId, string ManifestId, string Filename, long SizeBytes, long TimeUpdated);

	public sealed record OnlineFixScrapeResult(string SearchName, string Title, string ArticleUrl, string VersionStr, string? DirectFixUrl, string? FixFileName, IReadOnlyList<string>? CandidateUrls = null, string? Notes = null);

	private readonly HttpClient _http;

	private static readonly JsonSerializerOptions JsonOpts;

	private readonly AuthService _auth;

	private readonly SteamAppInfoCache _appInfo;

	private readonly SteamAppListCache _appList;

	private readonly CoverCache _covers;

	private readonly SettingsService _settings;

	public static readonly HashSet<long> KnownFreeAppIds;

	private static readonly string PopularCacheFile;

	private static readonly TimeSpan PopularCacheMaxAge;

	private static readonly string WeeklyTopSellersCacheFile;

	private static readonly string LatestMonthHitsCacheFile;

	private static readonly TimeSpan BrowseCacheMaxAge;

	private const string OnlineFixReferer = "https://online-fix.me/";

	private const string OnlineFixUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";

	private readonly object _ofLock = new object();

	private readonly Dictionary<string, OnlineFixScrapeResult?> _ofCache = new Dictionary<string, OnlineFixScrapeResult?>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, (string HosterUrl, string? FileName)> _ofHosterCache = new Dictionary<string, (string, string?)>(StringComparer.OrdinalIgnoreCase);

	static DataJackUIApiClient()
	{
		JsonOpts = new JsonSerializerOptions
		{
			PropertyNameCaseInsensitive = true
		};
		KnownFreeAppIds = new HashSet<long>
		{
			730L, 570L, 578080L, 1172470L, 1422450L, 3393110L, 440L, 230410L, 2767030L, 2115130L,
			4126040L, 2357570L, 1085660L, 2124440L, 2429640L, 1599340L, 1675200L
		};
		PopularCacheFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "popular_games_paid_cache.json");
		PopularCacheMaxAge = TimeSpan.FromHours(4.0);
		WeeklyTopSellersCacheFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "weekly_top_sellers_paid_global_cache.json");
		LatestMonthHitsCacheFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "latest_month_hits_paid_cache.json");
		BrowseCacheMaxAge = TimeSpan.FromHours(4.0);
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
	}

	public DataJackUIApiClient(AuthService auth, SteamAppInfoCache appInfo, SteamAppListCache appList, CoverCache covers, SettingsService settings)
	{
		DataJackUIApiClient dataJackUIApiClient = this;
		_auth = auth;
		_appInfo = appInfo;
		_appList = appList;
		_covers = covers;
		_settings = settings;
		DohResolver doh = new DohResolver();
		SocketsHttpHandler handler = new SocketsHttpHandler
		{
			SslOptions = new SslClientAuthenticationOptions
			{
				RemoteCertificateValidationCallback = (object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors sslPolicyErrors) => sslPolicyErrors == SslPolicyErrors.None
			},
			ConnectCallback = async delegate(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
			{
				string mode = dataJackUIApiClient._settings!.DnsMode;
				string host = context.DnsEndPoint.Host;
				int port = context.DnsEndPoint.Port;
				if (mode == "Always" && !DohResolver.ShouldBypass(host))
				{
					IPAddress[] addrs = await doh.ResolveAsync(host, cancellationToken);
					if (addrs.Length != 0)
					{
						Socket s = new Socket(SocketType.Stream, ProtocolType.Tcp);
						await s.ConnectAsync(addrs[0], port, cancellationToken);
						return new NetworkStream(s, ownsSocket: true);
					}
				}
				try
				{
					Socket s = new Socket(SocketType.Stream, ProtocolType.Tcp);
					await s.ConnectAsync(host, port, cancellationToken);
					return new NetworkStream(s, ownsSocket: true);
				}
				catch when (mode != "Never" && !DohResolver.ShouldBypass(host))
				{
					IPAddress[] addrs2 = await doh.ResolveAsync(host, cancellationToken);
					if (addrs2.Length == 0)
					{
						throw;
					}
					Socket s = new Socket(SocketType.Stream, ProtocolType.Tcp);
					await s.ConnectAsync(addrs2[0], port, cancellationToken);
					return new NetworkStream(s, ownsSocket: true);
				}
			}
		};
		_http = new HttpClient(handler)
		{
			BaseAddress = new Uri("https://auth.netrunnergames.workers.dev"),
			Timeout = TimeSpan.FromMinutes(5.0)
		};
	}

	public async Task<List<SteamSearchResult>> SearchAsync(string query, CancellationToken ct = default(CancellationToken))
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return new List<SteamSearchResult>();
		}
		Task<List<SteamSearchResult>> localTask = Task.Run(async delegate
		{
			try
			{
				await _appList.EnsureLoadedAsync();
			}
			catch
			{
			}
			return _appList.Search(query);
		}, ct);
		Task<List<SteamSearchResult>> storeTask = Task.Run(async delegate
		{
			string url = "https://store.steampowered.com/api/storesearch/?term=" + Uri.EscapeDataString(query) + "&l=english&cc=US";
			try
			{
				HttpResponseMessage res = await _http.GetAsync(url, ct);
				if (res.IsSuccessStatusCode)
				{
					return (from i in ((await ReadJsonAsync<SteamStoreSearchResponse>(res, ct))?.Items ?? new List<SteamStoreItem>()).Take(8)
						select new SteamSearchResult
						{
							AppId = i.Id,
							Name = i.Name
						}).ToList();
				}
			}
			catch
			{
			}
			return new List<SteamSearchResult>();
		}, ct);
		await Task.WhenAll<List<SteamSearchResult>>(localTask, storeTask);
		List<SteamSearchResult> localResults = localTask.Result;
		List<SteamSearchResult> storeResults = storeTask.Result;
		HashSet<long> storeAppIds = storeResults.Select((SteamSearchResult s) => s.AppId).ToHashSet();
		foreach (SteamSearchResult item in storeResults)
		{
			item.IsDelisted = false;
			SteamDelistedHelper.MarkDelisted(item.AppId, isDelisted: false);
		}
		foreach (SteamSearchResult l in localResults)
		{
			bool? cachedStatus = SteamDelistedHelper.CheckDelistedFast(l.AppId);
			if (cachedStatus.HasValue)
			{
				l.IsDelisted = cachedStatus.Value;
			}
			else if (storeResults.Count > 0 && !storeAppIds.Contains(l.AppId))
			{
				l.IsDelisted = false;
			}
		}
		return localResults.Concat(storeResults).DistinctBy((SteamSearchResult r) => r.AppId).Take(12)
			.ToList();
	}

	public static bool IsKnownFreeOrExcluded(long appId)
	{
		if (appId != 1675200)
		{
			return KnownFreeAppIds.Contains(appId);
		}
		return true;
	}

	public async Task<List<PopularHeroGame>> GetPopularGamesAsync(CancellationToken ct = default(CancellationToken))
	{
		List<PopularHeroGame>? result = default(List<PopularHeroGame>);
		try
		{
			if (File.Exists(PopularCacheFile))
			{
				FileInfo fi = new FileInfo(PopularCacheFile);
				if (DateTime.UtcNow - fi.LastWriteTimeUtc < PopularCacheMaxAge)
				{
					List<PopularHeroGame>? cachedList = JsonSerializer.Deserialize<List<PopularHeroGame>>(await File.ReadAllTextAsync(PopularCacheFile, ct));
					if (cachedList != null && cachedList.Count > 0 && !cachedList.Any((PopularHeroGame popularHeroGame) => IsKnownFreeOrExcluded(popularHeroGame.AppId)) && !cachedList.Any(delegate(PopularHeroGame popularHeroGame)
					{
						long appId = popularHeroGame.AppId;
						bool flag = ((appId == 1867240 || appId == 3393110) ? true : false);
						return flag && popularHeroGame.HeroImage.EndsWith("/library_hero.jpg") && !popularHeroGame.HeroImage.Contains("/" + popularHeroGame.AppId + "/");
					}))
					{
						foreach (PopularHeroGame g in cachedList)
						{
							g.LocalHero = _covers.GetLocalHeroPath(g.AppId);
						}
						result = cachedList;
						return result;
					}
				}
			}
		}
		catch
		{
		}
		int num;
		try
		{
			string url = "https://api.steampowered.com/ISteamChartsService/GetMostPlayedGames/v1/";
			using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
			req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
			using HttpResponseMessage resp = await _http.SendAsync(req, ct);
			if (!resp.IsSuccessStatusCode)
			{
				result = await LoadStalePopularCacheAsync(ct);
				return result;
			}
			using Stream stream = await resp.Content.ReadAsStreamAsync(ct);
			using JsonDocument doc = await JsonDocument.ParseAsync(stream, default(JsonDocumentOptions), ct);
			if (!doc.RootElement.TryGetProperty("response", out var r) || !r.TryGetProperty("ranks", out var ranks) || ranks.ValueKind != JsonValueKind.Array)
			{
				result = await LoadStalePopularCacheAsync(ct);
				return result;
			}
			List<(long AppId, int Rank, int Peak)> candidates = new List<(long, int, int)>();
			foreach (JsonElement rankItem in ranks.EnumerateArray())
			{
				if (rankItem.TryGetProperty("appid", out var appidProp) && appidProp.TryGetInt64(out var aid) && aid > 0 && !IsKnownFreeOrExcluded(aid) && SteamDelistedHelper.CheckDelistedFast(aid) != true)
				{
					JsonElement rankProp;
					int rVal;
					int rank = ((rankItem.TryGetProperty("rank", out rankProp) && rankProp.TryGetInt32(out rVal)) ? rVal : (candidates.Count + 1));
					JsonElement peakProp;
					int pVal;
					int peak = ((rankItem.TryGetProperty("peak_in_game", out peakProp) && peakProp.TryGetInt32(out pVal)) ? pVal : 0);
					candidates.Add((aid, rank, peak));
					if (candidates.Count >= 50)
					{
						break;
					}
				}
			}
			Dictionary<long, StoreBrowseItemMeta> storeAssets = await FetchStoreBrowseMetadataAsync(candidates.Select(((long AppId, int Rank, int Peak) c) => c.AppId), ct);
			List<PopularHeroGame> list = new List<PopularHeroGame>();
			foreach (var (aid2, rank2, peak2) in candidates)
			{
				if (!IsKnownFreeOrExcluded(aid2) && SteamDelistedHelper.CheckDelistedFast(aid2) != true && storeAssets.TryGetValue(aid2, out var meta) && !meta.IsFree && meta.Visible && meta.Success == 1 && meta.Type == 0)
				{
					string? name = meta.Name;
					if (string.IsNullOrWhiteSpace(name))
					{
						name = _appList.GetName(aid2);
					}
					if (string.IsNullOrWhiteSpace(name))
					{
						name = _appInfo.GetCached(aid2)?.Name;
					}
					if (string.IsNullOrWhiteSpace(name))
					{
						name = $"App {aid2}";
					}
					string heroImg = meta.HeroUrl ?? $"https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/{aid2}/library_hero.jpg";
					PopularHeroGame game = new PopularHeroGame
					{
						AppId = aid2,
						Name = name,
						Rank = rank2,
						PeakInGame = peak2,
						HeroImage = heroImg,
						LocalHero = _covers.GetLocalHeroPath(aid2)
					};
					list.Add(game);
					if (list.Count >= 10)
					{
						break;
					}
				}
			}
			try
			{
				string? dir = Path.GetDirectoryName(PopularCacheFile);
				if (!Directory.Exists(dir))
				{
					Directory.CreateDirectory(dir!);
				}
				string json = JsonSerializer.Serialize(list);
				await File.WriteAllTextAsync(PopularCacheFile, json, ct);
			}
			catch
			{
			}
			result = list;
			return result;
		}
		catch
		{
			num = 1;
		}
		if (num != 1)
		{
			return result!;
		}
		return await LoadStalePopularCacheAsync(ct);
	}

	private async Task<Dictionary<long, StoreBrowseItemMeta>> FetchStoreBrowseMetadataAsync(IEnumerable<long> appids, CancellationToken ct)
	{
		Dictionary<long, StoreBrowseItemMeta> result = new Dictionary<long, StoreBrowseItemMeta>();
		try
		{
			var idList = appids.Select((long id) => new
			{
				appid = id
			}).ToList();
			if (idList.Count == 0)
			{
				return result;
			}
			string jsonStr = JsonSerializer.Serialize(new
			{
				ids = idList,
				context = new
				{
					language = "english",
					country_code = "US"
				},
				data_request = new
				{
					include_assets = true,
					include_basic_info = true
				}
			});
			string url = "https://api.steampowered.com/IStoreBrowseService/GetItems/v1/?input_json=" + Uri.EscapeDataString(jsonStr);
			using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
			req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
			using HttpResponseMessage resp = await _http.SendAsync(req, ct);
			if (!resp.IsSuccessStatusCode)
			{
				return result;
			}
			using Stream stream = await resp.Content.ReadAsStreamAsync(ct);
			using JsonDocument doc = await JsonDocument.ParseAsync(stream, default(JsonDocumentOptions), ct);
			if (doc.RootElement.TryGetProperty("response", out var r) && r.TryGetProperty("store_items", out var storeItems) && storeItems.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item in storeItems.EnumerateArray())
				{
					if (!item.TryGetProperty("appid", out var aidProp) || !aidProp.TryGetInt64(out var aid))
					{
						continue;
					}
					JsonElement nameProp;
					string? name = (item.TryGetProperty("name", out nameProp) ? nameProp.GetString() : null);
					JsonElement ifProp;
					bool isFree = item.TryGetProperty("is_free", out ifProp) && ifProp.ValueKind == JsonValueKind.True;
					JsonElement vProp;
					bool visible = !item.TryGetProperty("visible", out vProp) || vProp.ValueKind != JsonValueKind.False;
					JsonElement sProp;
					int sVal;
					int success = ((!item.TryGetProperty("success", out sProp) || !sProp.TryGetInt32(out sVal)) ? 1 : sVal);
					JsonElement tProp;
					int tVal;
					int type = ((item.TryGetProperty("type", out tProp) && tProp.TryGetInt32(out tVal)) ? tVal : 0);
					string? heroUrl = null;
					string? heroRel;
					if (item.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Object)
					{
						heroRel = null;
						if (assets.TryGetProperty("library_hero", out var heroProp))
						{
							string? h = heroProp.GetString();
							if (h != null && h.Length > 0)
							{
								heroRel = h;
								goto IL_0496;
							}
						}
						if (assets.TryGetProperty("library_hero_2x", out var h2x))
						{
							string? h2 = h2x.GetString();
							if (h2 != null && h2.Length > 0)
							{
								heroRel = h2;
								goto IL_0496;
							}
						}
						if (assets.TryGetProperty("hero_capsule", out var hc))
						{
							string? hcStr = hc.GetString();
							if (hcStr != null && hcStr.Length > 0)
							{
								heroRel = hcStr;
								goto IL_0496;
							}
						}
						if (assets.TryGetProperty("main_capsule_2x", out var mc2))
						{
							string? mc2Str = mc2.GetString();
							if (mc2Str != null && mc2Str.Length > 0)
							{
								heroRel = mc2Str;
								goto IL_0496;
							}
						}
						if (assets.TryGetProperty("main_capsule", out var mc3))
						{
							string? mcStr = mc3.GetString();
							if (mcStr != null && mcStr.Length > 0)
							{
								heroRel = mcStr;
							}
						}
						goto IL_0496;
					}
					goto IL_0520;
					IL_0496:
					object obj;
					if (heroRel != null)
					{
						if (assets.TryGetProperty("asset_url_format", out var fmtProp))
						{
							string? fStr = fmtProp.GetString();
							if (fStr != null && fStr.Length > 0)
							{
								obj = fStr;
								goto IL_04fa;
							}
						}
						obj = $"steam/apps/{aid}/${{FILENAME}}";
						goto IL_04fa;
					}
					goto IL_0520;
					IL_04fa:
					string rel = ((string)obj).Replace("${FILENAME}", heroRel).Split('?')[0];
					heroUrl = "https://shared.akamai.steamstatic.com/store_item_assets/" + rel;
					goto IL_0520;
					IL_0520:
					result[aid] = new StoreBrowseItemMeta(name, heroUrl, isFree, visible, success, type);
				}
			}
		}
		catch
		{
		}
		return result;
	}

	private async Task<Dictionary<long, (string? Name, string? HeroUrl)>> FetchStoreBrowseHeroAssetsAsync(IEnumerable<long> appids, CancellationToken ct)
	{
		return (await FetchStoreBrowseMetadataAsync(appids, ct)).ToDictionary((KeyValuePair<long, StoreBrowseItemMeta> kvp) => kvp.Key, (KeyValuePair<long, StoreBrowseItemMeta> kvp) => (Name: kvp.Value.Name, HeroUrl: kvp.Value.HeroUrl));
	}

	private static async Task<List<PopularHeroGame>> LoadStalePopularCacheAsync(CancellationToken ct)
	{
		try
		{
			if (File.Exists(PopularCacheFile))
			{
				List<PopularHeroGame>? cached = JsonSerializer.Deserialize<List<PopularHeroGame>>(await File.ReadAllTextAsync(PopularCacheFile, ct));
				if (cached != null && cached.Count > 0)
				{
					cached.RemoveAll((PopularHeroGame g) => IsKnownFreeOrExcluded(g.AppId));
					return cached;
				}
			}
		}
		catch
		{
		}
		return new List<PopularHeroGame>();
	}

	public async Task<List<StoreBrowseItem>> GetWeeklyTopSellersAsync(CancellationToken ct = default(CancellationToken))
	{
		List<StoreBrowseItem>? result = default(List<StoreBrowseItem>);
		try
		{
			if (File.Exists(WeeklyTopSellersCacheFile))
			{
				FileInfo fi = new FileInfo(WeeklyTopSellersCacheFile);
				if (DateTime.UtcNow - fi.LastWriteTimeUtc < BrowseCacheMaxAge)
				{
					List<StoreBrowseItem>? cachedList = JsonSerializer.Deserialize<List<StoreBrowseItem>>(await File.ReadAllTextAsync(WeeklyTopSellersCacheFile, ct));
					if (cachedList != null && cachedList.Count > 0)
					{
						cachedList.RemoveAll((StoreBrowseItem g) => IsKnownFreeOrExcluded(g.AppId));
						if (cachedList.Count > 0)
						{
							result = cachedList;
							return result;
						}
					}
				}
			}
		}
		catch
		{
		}
		int num;
		try
		{
			string jsonPayload = JsonSerializer.Serialize(new
			{
				context = new
				{
					country_code = "WW"
				},
				data_request = new
				{
					include_assets = true,
					include_basic_info = true
				},
				page_start = 0,
				page_count = 35
			});
			string url = "https://api.steampowered.com/IStoreTopSellersService/GetWeeklyTopSellers/v1/?input_json=" + Uri.EscapeDataString(jsonPayload);
			using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
			req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
			using HttpResponseMessage resp = await _http.SendAsync(req, ct);
			if (!resp.IsSuccessStatusCode)
			{
				result = await LoadStaleBrowseCacheAsync(WeeklyTopSellersCacheFile, ct);
				return result;
			}
			using Stream stream = await resp.Content.ReadAsStreamAsync(ct);
			using JsonDocument doc = await JsonDocument.ParseAsync(stream, default(JsonDocumentOptions), ct);
			if (!doc.RootElement.TryGetProperty("response", out var r) || !r.TryGetProperty("ranks", out var ranks) || ranks.ValueKind != JsonValueKind.Array)
			{
				result = await LoadStaleBrowseCacheAsync(WeeklyTopSellersCacheFile, ct);
				return result;
			}
			List<StoreBrowseItem> list = new List<StoreBrowseItem>();
			foreach (JsonElement rankItem in ranks.EnumerateArray())
			{
				if (!rankItem.TryGetProperty("appid", out var appidProp) || !appidProp.TryGetInt64(out var aid) || aid <= 0 || IsKnownFreeOrExcluded(aid))
				{
					continue;
				}
				bool isFree = false;
				bool isVisible = true;
				int itemType = 0;
				string? name = null;
				if (rankItem.TryGetProperty("item", out var itemProp))
				{
					if (itemProp.TryGetProperty("is_free", out var fProp) && fProp.ValueKind == JsonValueKind.True)
					{
						isFree = true;
					}
					if (itemProp.TryGetProperty("visible", out var vProp) && vProp.ValueKind == JsonValueKind.False)
					{
						isVisible = false;
					}
					if (itemProp.TryGetProperty("type", out var tProp) && tProp.TryGetInt32(out var tVal))
					{
						itemType = tVal;
					}
					if (itemProp.TryGetProperty("name", out var nameProp))
					{
						name = nameProp.GetString();
					}
				}
				if (!isFree && isVisible && itemType == 0 && SteamDelistedHelper.CheckDelistedFast(aid) != true)
				{
					if (string.IsNullOrWhiteSpace(name))
					{
						name = _appList.GetName(aid);
					}
					if (string.IsNullOrWhiteSpace(name))
					{
						name = _appInfo.GetCached(aid)?.Name;
					}
					if (string.IsNullOrWhiteSpace(name))
					{
						name = $"App {aid}";
					}
					string coverUrl = $"https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/{aid}/header.jpg";
					list.Add(new StoreBrowseItem
					{
						AppId = aid,
						Name = name,
						CoverUrl = coverUrl
					});
					if (list.Count >= 10)
					{
						break;
					}
				}
			}
			try
			{
				string? dir = Path.GetDirectoryName(WeeklyTopSellersCacheFile);
				if (!Directory.Exists(dir))
				{
					Directory.CreateDirectory(dir!);
				}
				string json = JsonSerializer.Serialize(list);
				await File.WriteAllTextAsync(WeeklyTopSellersCacheFile, json, ct);
			}
			catch
			{
			}
			result = list;
			return result;
		}
		catch
		{
			num = 1;
		}
		if (num != 1)
		{
			return result!;
		}
		return await LoadStaleBrowseCacheAsync(WeeklyTopSellersCacheFile, ct);
	}

	public async Task<List<StoreBrowseItem>> GetLatestMonthHitsAsync(CancellationToken ct = default(CancellationToken))
	{
		List<StoreBrowseItem>? result = default(List<StoreBrowseItem>);
		try
		{
			if (File.Exists(LatestMonthHitsCacheFile))
			{
				FileInfo fi = new FileInfo(LatestMonthHitsCacheFile);
				if (DateTime.UtcNow - fi.LastWriteTimeUtc < BrowseCacheMaxAge)
				{
					List<StoreBrowseItem>? cachedList = JsonSerializer.Deserialize<List<StoreBrowseItem>>(await File.ReadAllTextAsync(LatestMonthHitsCacheFile, ct));
					if (cachedList != null && cachedList.Count > 0)
					{
						cachedList.RemoveAll((StoreBrowseItem g) => IsKnownFreeOrExcluded(g.AppId));
						if (cachedList.Count > 0)
						{
							result = cachedList;
							return result;
						}
					}
				}
			}
		}
		catch
		{
		}
		int num;
		try
		{
			DateTime now = DateTime.UtcNow;
			DateTime currentMonthDate = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
			List<long> appIds = new List<long>();
			for (int offset = 0; offset <= 3; offset++)
			{
				long targetRtime = new DateTimeOffset(currentMonthDate.AddMonths(-offset)).ToUnixTimeSeconds();
				appIds = await FetchMonthTopAppReleasesAppIdsAsync(targetRtime, ct);
				if (appIds.Count > 0)
				{
					break;
				}
			}
			if (appIds.Count == 0)
			{
				result = await LoadStaleBrowseCacheAsync(LatestMonthHitsCacheFile, ct);
				return result;
			}
			List<long> candidateIds = appIds.Take(35).ToList();
			Dictionary<long, StoreBrowseItemMeta> storeMeta = await FetchStoreBrowseMetadataAsync(candidateIds, ct);
			List<StoreBrowseItem> list = new List<StoreBrowseItem>();
			foreach (long aid in candidateIds)
			{
				if (!IsKnownFreeOrExcluded(aid) && SteamDelistedHelper.CheckDelistedFast(aid) != true && storeMeta.TryGetValue(aid, out var meta) && !meta.IsFree && meta.Visible && meta.Success == 1 && meta.Type == 0)
				{
					string? name = meta?.Name;
					if (string.IsNullOrWhiteSpace(name))
					{
						name = _appList.GetName(aid);
					}
					if (string.IsNullOrWhiteSpace(name))
					{
						name = _appInfo.GetCached(aid)?.Name;
					}
					if (string.IsNullOrWhiteSpace(name))
					{
						name = $"App {aid}";
					}
					string coverUrl = $"https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/{aid}/header.jpg";
					list.Add(new StoreBrowseItem
					{
						AppId = aid,
						Name = name,
						CoverUrl = coverUrl
					});
					if (list.Count >= 10)
					{
						break;
					}
				}
			}
			try
			{
				string? dir = Path.GetDirectoryName(LatestMonthHitsCacheFile);
				if (!Directory.Exists(dir))
				{
					Directory.CreateDirectory(dir!);
				}
				string json = JsonSerializer.Serialize(list);
				await File.WriteAllTextAsync(LatestMonthHitsCacheFile, json, ct);
			}
			catch
			{
			}
			result = list;
			return result;
		}
		catch
		{
			num = 1;
		}
		if (num != 1)
		{
			return result!;
		}
		return await LoadStaleBrowseCacheAsync(LatestMonthHitsCacheFile, ct);
	}

	private async Task<List<long>> FetchMonthTopAppReleasesAppIdsAsync(long rtimeMonth, CancellationToken ct)
	{
		List<long> result = new List<long>();
		try
		{
			string url = $"https://api.steampowered.com/ISteamChartsService/GetMonthTopAppReleases/v1/?rtime_month={rtimeMonth}";
			using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
			req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
			using HttpResponseMessage resp = await _http.SendAsync(req, ct);
			if (!resp.IsSuccessStatusCode)
			{
				return result;
			}
			using Stream stream = await resp.Content.ReadAsStreamAsync(ct);
			using JsonDocument doc = await JsonDocument.ParseAsync(stream, default(JsonDocumentOptions), ct);
			if (doc.RootElement.TryGetProperty("response", out var r) && r.TryGetProperty("top_combined_app_and_dlc_releases", out var releases) && releases.ValueKind == JsonValueKind.Array)
			{
				foreach (JsonElement item2 in releases.EnumerateArray())
				{
					if (item2.TryGetProperty("appid", out var aidProp) && aidProp.TryGetInt64(out var aid) && aid > 0)
					{
						result.Add(aid);
					}
				}
			}
		}
		catch
		{
		}
		return result;
	}

	private static async Task<List<StoreBrowseItem>> LoadStaleBrowseCacheAsync(string cacheFile, CancellationToken ct)
	{
		try
		{
			if (File.Exists(cacheFile))
			{
				List<StoreBrowseItem>? cached = JsonSerializer.Deserialize<List<StoreBrowseItem>>(await File.ReadAllTextAsync(cacheFile, ct));
				if (cached != null && cached.Count > 0)
				{
					cached.RemoveAll((StoreBrowseItem i) => IsKnownFreeOrExcluded(i.AppId));
					return cached;
				}
			}
		}
		catch
		{
		}
		return new List<StoreBrowseItem>();
	}

	public async Task<(List<SteamFeaturedItem> TopSellers, List<SteamFeaturedItem> NewReleases)> GetFeaturedAsync(CancellationToken ct = default(CancellationToken))
	{
		Task<List<SteamFeaturedItem>> topSellersTask = FetchTopSellersGlobalAsync(ct);
		Task<List<SteamFeaturedItem>> newReleasesTask = FetchNewReleasesAsync(ct);
		await Task.WhenAll<List<SteamFeaturedItem>>(topSellersTask, newReleasesTask);
		return (TopSellers: topSellersTask.Result, NewReleases: newReleasesTask.Result);
	}

	private async Task<List<SteamFeaturedItem>> BuildFeaturedItemsFromAppIdsAsync(IEnumerable<long> appIds, CancellationToken ct)
	{
		List<SteamFeaturedItem> items = new List<SteamFeaturedItem>();
		foreach (long aid in appIds)
		{
			SteamAppInfo? steamAppInfo = _appInfo.GetCached(aid);
			if (steamAppInfo is null)
			{
				steamAppInfo = await _appInfo.ResolveAsync(aid, ct);
			}
			SteamAppInfo? info = steamAppInfo;
			string name = _appList.GetName(aid) ?? info?.Name ?? aid.ToString();
			string imgUrl = await ResolveAndCacheCoverUrlAsync(aid, null, ct);
			items.Add(new SteamFeaturedItem
			{
				Id = aid,
				Name = name,
				Type = 0,
				LargeCapsuleImage = imgUrl
			});
		}
		return items;
	}

	private async Task<List<SteamFeaturedItem>> FetchTopSellersGlobalAsync(CancellationToken ct)
	{
		try
		{
			string url = "https://store.steampowered.com/charts/topselling/global";
			HttpResponseMessage res = await _http.GetAsync(url, ct);
			if (res.IsSuccessStatusCode)
			{
				MatchCollection matchCollection = Regex.Matches(await res.Content.ReadAsStringAsync(ct), "href=\"https://store\\.steampowered\\.com/app/(\\d+)/");
				List<long> appIds = new List<long>();
				foreach (Match item in matchCollection)
				{
					if (long.TryParse(item.Groups[1].Value, out var aid) && aid > 0 && !appIds.Contains(aid))
					{
						appIds.Add(aid);
						if (appIds.Count >= 20)
						{
							break;
						}
					}
				}
				if (appIds.Count > 0)
				{
					return await BuildFeaturedItemsFromAppIdsAsync(appIds, ct);
				}
			}
		}
		catch
		{
		}
		return await FetchSearchCategoryAsync("filter=global_topsellers&category1=998", ct);
	}

	private async Task<List<SteamFeaturedItem>> FetchNewReleasesAsync(CancellationToken ct)
	{
		try
		{
			HttpResponseMessage res = await _http.GetAsync("https://store.steampowered.com/explore/new/", ct);
			if (res.IsSuccessStatusCode)
			{
				MatchCollection matchCollection = Regex.Matches(await res.Content.ReadAsStringAsync(ct), "(?i)(?:href=\"https://store\\.steampowered\\.com/app/|data-ds-appid=\")(\\d+)");
				List<long> appIds = new List<long>();
				foreach (Match item in matchCollection)
				{
					if (long.TryParse(item.Groups[1].Value, out var aid) && aid > 0 && !appIds.Contains(aid))
					{
						appIds.Add(aid);
						if (appIds.Count >= 20)
						{
							break;
						}
					}
				}
				if (appIds.Count > 0)
				{
					return await BuildFeaturedItemsFromAppIdsAsync(appIds, ct);
				}
			}
		}
		catch
		{
		}
		try
		{
			HttpResponseMessage res2 = await _http.GetAsync("https://store.steampowered.com/api/featuredcategories?cc=us&l=english", ct);
			if (res2.IsSuccessStatusCode)
			{
				List<SteamFeaturedItem>? rawNew = (await ReadJsonAsync<SteamFeaturedResponse>(res2, ct))?.NewReleases?.Items;
				if (rawNew != null && rawNew.Count > 0)
				{
					List<SteamFeaturedItem> items = new List<SteamFeaturedItem>();
					foreach (SteamFeaturedItem i in rawNew)
					{
						if (i.Type == 0 && i.Id > 0)
						{
							string imgUrl = await ResolveAndCacheCoverUrlAsync(i.Id, i.LargeCapsuleImage, ct);
							items.Add(new SteamFeaturedItem
							{
								Id = i.Id,
								Name = i.Name,
								Type = i.Type,
								LargeCapsuleImage = imgUrl
							});
						}
					}
					List<SteamFeaturedItem> distinct = items.DistinctBy((SteamFeaturedItem x) => x.Id).Take(20).ToList();
					if (distinct.Count > 0)
					{
						return distinct;
					}
				}
			}
		}
		catch
		{
		}
		return await FetchSearchCategoryAsync("filter=popularnew&sort_by=Released_DESC", ct);
	}

	private async Task<string> ResolveAndCacheCoverUrlAsync(long appId, string? fallbackUrl, CancellationToken ct)
	{
		_ = 1;
		try
		{
			SteamAppInfo? steamAppInfo = _appInfo.GetCached(appId);
			if (steamAppInfo is null)
			{
				steamAppInfo = await _appInfo.ResolveAsync(appId, ct);
			}
			string rawUrl = steamAppInfo?.HeaderImage ?? fallbackUrl ?? SteamAppInfoCache.GuessHeaderImageUrl(appId);
			string sanitizedUrl = SteamCdnUrl.Sanitize(rawUrl) ?? rawUrl;
			return (await _covers.EnsureAsync(appId, sanitizedUrl, ct)) ?? sanitizedUrl;
		}
		catch
		{
			string fallback = SteamAppInfoCache.GuessHeaderImageUrl(appId);
			return SteamCdnUrl.Sanitize(fallback) ?? fallback;
		}
	}

	private async Task<List<SteamFeaturedItem>> FetchSearchCategoryAsync(string queryParams, CancellationToken ct)
	{
		_ = 2;
		try
		{
			string url = "https://store.steampowered.com/search/results/?query=&start=0&count=20&" + queryParams + "&infinite=1";
			HttpResponseMessage res = await _http.GetAsync(url, ct);
			if (!res.IsSuccessStatusCode)
			{
				return new List<SteamFeaturedItem>();
			}
			using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
			if (!doc.RootElement.TryGetProperty("results_html", out var htmlProp))
			{
				return new List<SteamFeaturedItem>();
			}
			string? html = htmlProp.GetString();
			if (string.IsNullOrEmpty(html))
			{
				return new List<SteamFeaturedItem>();
			}
			MatchCollection matches = Regex.Matches(html, "(?s)<a [^>]*data-ds-appid=\"(\\d+)\"[^>]*>.*?<span class=\"title\">(.*?)</span>");
			List<SteamFeaturedItem> items = new List<SteamFeaturedItem>();
			foreach (Match m in matches)
			{
				if (long.TryParse(m.Groups[1].Value, out var appId))
				{
					string name = WebUtility.HtmlDecode(m.Groups[2].Value).Trim();
					string imgUrl = await ResolveAndCacheCoverUrlAsync(appId, null, ct);
					items.Add(new SteamFeaturedItem
					{
						Id = appId,
						Name = name,
						Type = 0,
						LargeCapsuleImage = imgUrl
					});
				}
			}
			return items.DistinctBy((SteamFeaturedItem i) => i.Id).Take(20).ToList();
		}
		catch
		{
			return new List<SteamFeaturedItem>();
		}
	}

	public async Task<GameDetails?> GetDetailsAsync(string appid, CancellationToken ct = default(CancellationToken))
	{
		if (!long.TryParse(appid, out var id))
		{
			return null;
		}
		GameDetails? details = await _appInfo.ResolveGameDetailsAsync(id, ct);
		if (details != null)
		{
			string? img = details.HeaderImage;
			if (img != null && img.Length > 0)
			{
				_ = _covers.EnsureAsync(id, img, CancellationToken.None);
			}
		}
		return details;
	}

	public async Task<RyuuManifestInfo?> GetRyuuManifestInfoAsync(string appid, CancellationToken ct = default(CancellationToken))
	{
		string[] endpoints = new string[2]
		{
			"https://auth.netrunnergames.workers.dev/api/ryuu/manifestinfo/" + appid,
			"https://generator.ryuu.lol/manifestinfo/" + appid
		};
		string[] array = endpoints;
		foreach (string endpoint in array)
		{
			try
			{
				HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, endpoint);
				req.Headers.TryAddWithoutValidation("User-Agent", "DataJackUI/2.0");
				using HttpResponseMessage res = await _http.SendAsync(req, ct);
				if (res.IsSuccessStatusCode)
				{
					RyuuManifestInfo? parsed = await ReadJsonAsync<RyuuManifestInfo>(res, ct);
					if (parsed != null)
					{
						return parsed;
					}
				}
			}
			catch
			{
			}
		}
		return null;
	}

	public async Task<bool> CheckRyuuAvailabilityHeadAsync(string appid, CancellationToken ct = default(CancellationToken))
	{
		string[] endpoints = new string[2]
		{
			"https://auth.netrunnergames.workers.dev/api/ryuu/manifestinfo/" + appid,
			"https://generator.ryuu.lol/manifestinfo/" + appid
		};
		string[] array = endpoints;
		foreach (string endpoint in array)
		{
			try
			{
				using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
				timeoutCts.CancelAfter(TimeSpan.FromSeconds(2.5));
				HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Head, endpoint);
				req.Headers.TryAddWithoutValidation("User-Agent", "DataJackUI/2.0");
				using HttpResponseMessage res = await _http.SendAsync(req, timeoutCts.Token);
				if (res.StatusCode == HttpStatusCode.OK)
				{
					return true;
				}
			}
			catch
			{
			}
		}
		return false;
	}

	public async Task<bool> RequestRyuuUpdateAsync(string appid, string branch = "public", CancellationToken ct = default(CancellationToken))
	{
		string[] endpoints = new string[2]
		{
			$"{"https://auth.netrunnergames.workers.dev"}/api/ryuu/requestupdate?appid={Uri.EscapeDataString(appid)}&branch={Uri.EscapeDataString(branch)}",
			$"{"https://generator.ryuu.lol"}/requestupdate?appid={Uri.EscapeDataString(appid)}&branch={Uri.EscapeDataString(branch)}"
		};
		string[] array = endpoints;
		foreach (string endpoint in array)
		{
			try
			{
				HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, endpoint);
				req.Headers.TryAddWithoutValidation("User-Agent", "DataJackUI/2.0");
				using HttpResponseMessage res = await _http.SendAsync(req, ct);
				if (res.IsSuccessStatusCode)
				{
					return true;
				}
			}
			catch
			{
			}
		}
		return false;
	}

	public async Task<Dictionary<string, string>> CheckSourcesAsync(string appid, CancellationToken ct = default(CancellationToken))
	{
		Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		cts.CancelAfter(TimeSpan.FromSeconds(3.5));
		Task<bool> ryuuTask = CheckRyuuAvailabilityHeadAsync(appid, cts.Token);
		Task<bool> depotBoxTask = CheckDepotBoxManifestAvailabilityAsync(appid, cts.Token);
		Task<bool> sushiTask = CheckSushiAvailabilityHeadAsync(appid, cts.Token);
		await Task.WhenAll(ryuuTask.ContinueWith(delegate
		{
		}), depotBoxTask.ContinueWith(delegate
		{
		}), sushiTask.ContinueWith(delegate
		{
		}));
		bool ryuuAvailable = ryuuTask.IsCompletedSuccessfully && ryuuTask.Result;
		bool num = depotBoxTask.IsCompletedSuccessfully && depotBoxTask.Result;
		bool sushiAvailable = sushiTask.IsCompletedSuccessfully && sushiTask.Result;
		result["Ryuu"] = (ryuuAvailable ? "available" : "unavailable");
		if (num || ryuuAvailable || (long.TryParse(appid, out var aid) && aid > 0 && _appList.GetName(aid) != null))
		{
			result["DepotBox"] = "available";
		}
		else
		{
			result["DepotBox"] = "unavailable";
		}
		result["Sushi"] = (sushiAvailable ? "available" : "unavailable");
		return result;
	}

	public async Task<bool> CheckSushiAvailabilityHeadAsync(string appid, CancellationToken ct = default(CancellationToken))
	{
		try
		{
			using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
			timeoutCts.CancelAfter(TimeSpan.FromSeconds(2.5));
			HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Head, "https://proxy.netrunnergames.workers.dev/gh/https://raw.githubusercontent.com/sushi-dev55-alt/sushitools-games-repo-alt/refs/heads/main/" + appid + ".zip");
			req.Headers.UserAgent.ParseAdd("DataJackUI/2.0");
			using HttpResponseMessage res = await _http.SendAsync(req, timeoutCts.Token);
			return res.IsSuccessStatusCode;
		}
		catch
		{
			return false;
		}
	}

	public async Task<GameUpdateCheckResult> CheckGameUpdateAsync(long appId, IReadOnlyDictionary<long, string> installedDepots, CancellationToken ct = default(CancellationToken))
	{
		RyuuManifestInfo? info = await GetRyuuManifestInfoAsync(appId.ToString(), ct);
		if (info == null || !info.IsAvailable)
		{
			return new GameUpdateCheckResult(HasUpdate: false, RyuuHasNewManifests: false, new Dictionary<long, string>(), new Dictionary<string, string>(), Array.Empty<string>(), Array.Empty<RyuuDlcInfo>());
		}
		IReadOnlyDictionary<string, string> steamDepots = info.LatestSteamDepots;
		IReadOnlyList<string> ryuuFiles = info.DatabaseFiles;
		Dictionary<long, string> outdated = new Dictionary<long, string>();
		bool ryuuHasAnyNew = false;
		if (installedDepots != null && installedDepots.Count > 0)
		{
			foreach (var (depotId, installedManifest) in installedDepots)
			{
				if (steamDepots.TryGetValue(depotId.ToString(), out var latestSteamManifest) && !string.Equals(installedManifest, latestSteamManifest, StringComparison.OrdinalIgnoreCase))
				{
					outdated[depotId] = latestSteamManifest;
					string manifestFilename = $"{depotId}_{latestSteamManifest}.manifest";
					if (ryuuFiles.Any((string f) => string.Equals(f, manifestFilename, StringComparison.OrdinalIgnoreCase)))
					{
						ryuuHasAnyNew = true;
					}
				}
			}
		}
		List<RyuuDlcInfo> dlcInLua = info.Dlc?.Where((RyuuDlcInfo d) => d.InLua).ToList() ?? new List<RyuuDlcInfo>();
		return new GameUpdateCheckResult(outdated.Count > 0, ryuuHasAnyNew, outdated, steamDepots, ryuuFiles, dlcInLua);
	}

	public async Task<StandardUsage?> GetStandardUsageAsync(CancellationToken ct = default(CancellationToken))
	{
		_ = 1;
		try
		{
			string todayUtc = DateTime.UtcNow.Date.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'");
			string url = "https://auth.netrunnergames.workers.dev/rest/v1/user_downloads?select=appid&downloaded_at=gte." + Uri.EscapeDataString(todayUtc);
			HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Head, url);
			if (!string.IsNullOrEmpty(""))
			{
				req.Headers.TryAddWithoutValidation("apikey", "");
			}
			HttpRequestHeaders headers = req.Headers;
			headers.Authorization = new AuthenticationHeaderValue("Bearer", await _auth.GetValidAccessTokenAsync());
			req.Headers.TryAddWithoutValidation("Prefer", "count=exact");
			using HttpResponseMessage res = await _http.SendAsync(req, ct);
			if (!res.IsSuccessStatusCode)
			{
				return null;
			}
			IEnumerable<string>? v;
			IEnumerable<string>? hv;
			string? range = (res.Content.Headers.TryGetValues("Content-Range", out v) ? v.FirstOrDefault() : (res.Headers.TryGetValues("Content-Range", out hv) ? hv.FirstOrDefault() : null));
			int used = 0;
			if (range != null)
			{
				string[] array = range.Split('/');
				if (array != null && array.Length == 2)
				{
					string countStr = array[1];
					if (int.TryParse(countStr, out var c))
					{
						used = c;
					}
				}
			}
			return new StandardUsage(used, 25);
		}
		catch
		{
			return null;
		}
	}

	public async Task<SupporterStatus?> GetSupporterStatusAsync(CancellationToken ct = default(CancellationToken))
	{
		_ = 1;
		try
		{
			return await ReadJsonAsync<SupporterStatus>(await SendAsync(HttpMethod.Get, "/api/me/supporter-status", ct), ct);
		}
		catch
		{
			return null;
		}
	}

	public async Task<DlcInfo?> GetDlcInfoAsync(string appid, string baseAppId, CancellationToken ct = default(CancellationToken))
	{
		return await ReadJsonAsync<DlcInfo>(await SendAsync(HttpMethod.Get, "/api/dlc/info?appid=" + appid + "&base=" + baseAppId, ct), ct);
	}

	public Task<DownloadedFile> DownloadManifestAsync(string appid, string source, string? gameName, IProgress<DownloadProgress>? progress, CancellationToken ct = default(CancellationToken))
	{
		string url = "/api/manifest/download?appid=" + appid + "&source=" + Uri.EscapeDataString(source);
		if (!string.IsNullOrEmpty(gameName))
		{
			url = url + "&game_name=" + Uri.EscapeDataString(gameName);
		}
		return DownloadFileAsync(url, appid + ".zip", progress, ct);
	}

	public static string? ExtractWorkshopId(string? input)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			return null;
		}
		string trimmed = input.Trim();
		if (long.TryParse(trimmed, out var _))
		{
			return trimmed;
		}
		Match m = Regex.Match(trimmed, "[?&]id=(\\d+)");
		if (!m.Success)
		{
			return null;
		}
		return m.Groups[1].Value;
	}

	public async Task<(WorkshopItemInfo? Item, string? Error)> LookupWorkshopItemAsync(string workshopIdOrUrl, CancellationToken ct = default(CancellationToken))
	{
		string? id = ExtractWorkshopId(workshopIdOrUrl);
		if (string.IsNullOrEmpty(id))
		{
			return (Item: null, Error: "Please enter a valid Workshop ID or Steam Workshop URL.");
		}
		try
		{
			using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, "https://depotbox.lol/api/tools/v1/public/workshop/" + Uri.EscapeDataString(id));
			using HttpResponseMessage res = await _http.SendAsync(req, ct);
			using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
			JsonElement root = doc.RootElement;
			if (!res.IsSuccessStatusCode)
			{
				JsonElement ep;
				string err = (root.TryGetProperty("error", out ep) ? (ep.GetString() ?? $"HTTP {(int)res.StatusCode}") : $"HTTP {(int)res.StatusCode}");
				return (Item: null, Error: err);
			}
			if (!root.TryGetProperty("workshop", out var w) || w.ValueKind != JsonValueKind.Object)
			{
				return (Item: null, Error: "Invalid workshop response.");
			}
			JsonElement p1;
			string wId = (w.TryGetProperty("workshop_id", out p1) ? p1.ToString() : id);
			JsonElement p2;
			string title = (w.TryGetProperty("title", out p2) ? (p2.GetString() ?? ("Workshop " + wId)) : ("Workshop " + wId));
			JsonElement p3;
			string appId = (w.TryGetProperty("app_id", out p3) ? p3.ToString() : "");
			JsonElement p4;
			string type = (w.TryGetProperty("type", out p4) ? (p4.GetString() ?? "file") : "file");
			JsonElement p5;
			string depotId = (w.TryGetProperty("depot_id", out p5) ? p5.ToString() : "");
			JsonElement p6;
			string manifestId = (w.TryGetProperty("manifest_id", out p6) ? p6.ToString() : "");
			JsonElement p7;
			string filename = (w.TryGetProperty("filename", out p7) ? (p7.GetString() ?? (depotId + "_" + manifestId + ".manifest")) : (depotId + "_" + manifestId + ".manifest"));
			JsonElement p8;
			long sz;
			long sizeBytes = ((w.TryGetProperty("size", out p8) && long.TryParse(p8.ToString(), out sz)) ? sz : 0);
			JsonElement p9;
			long tu;
			long timeUpdated = ((w.TryGetProperty("time_updated", out p9) && long.TryParse(p9.ToString(), out tu)) ? tu : 0);
			return (Item: new WorkshopItemInfo(wId, title, appId, type, depotId, manifestId, filename, sizeBytes, timeUpdated), Error: null);
		}
		catch (Exception ex)
		{
			return (Item: null, Error: "Workshop lookup failed: " + ex.Message);
		}
	}

	public async Task<(bool Ok, string? Error)> DownloadWorkshopManifestAsync(string workshopId, string destPath, CancellationToken ct = default(CancellationToken))
	{
		_ = 3;
		try
		{
			using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, "https://depotbox.lol/api/tools/v1/public/workshop/" + Uri.EscapeDataString(workshopId) + "/manifest");
			using HttpResponseMessage res = await _http.SendAsync(req, ct);
			if (!res.IsSuccessStatusCode)
			{
				string errBody = await res.Content.ReadAsStringAsync(ct);
				try
				{
					using JsonDocument doc = JsonDocument.Parse(errBody);
					if (doc.RootElement.TryGetProperty("error", out var ep))
					{
						return (Ok: false, Error: ep.GetString() ?? $"HTTP {(int)res.StatusCode}");
					}
				}
				catch
				{
				}
				return (Ok: false, Error: $"HTTP {(int)res.StatusCode}");
			}
			byte[] bytes = await res.Content.ReadAsByteArrayAsync(ct);
			Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
			await File.WriteAllBytesAsync(destPath, bytes, ct);
			return (Ok: true, Error: null);
		}
		catch (Exception ex)
		{
			return (Ok: false, Error: "Download failed: " + ex.Message);
		}
	}

	public async Task<Dictionary<long, string>> GetBuildManifestsFromDepotBoxAsync(string buildId, CancellationToken ct = default(CancellationToken))
	{
		Dictionary<long, string> result = new Dictionary<long, string>();
		if (string.IsNullOrWhiteSpace(buildId))
		{
			return result;
		}
		string[] endpoints = new string[2]
		{
			"https://auth.netrunnergames.workers.dev/api/depotbox/api/v1/builds/" + Uri.EscapeDataString(buildId.Trim()),
			"https://auth.netrunnergames.workers.dev/api/depotbox/api/depotboxtool/v1/build-details?build_id=" + Uri.EscapeDataString(buildId.Trim())
		};
		string[] array = endpoints;
		foreach (string url in array)
		{
			try
			{
				using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
				if (_auth.IsSignedIn)
				{
					try
					{
						string token = await _auth.GetValidAccessTokenAsync();
						req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
					}
					catch
					{
					}
				}
				using (HttpResponseMessage res = await _http.SendAsync(req, ct))
				{
					if (!res.IsSuccessStatusCode)
					{
						goto end_IL_01de;
					}
					using (JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct)))
					{
						JsonElement root = doc.RootElement;
						JsonElement depotsEl = root;
						if (root.ValueKind == JsonValueKind.Object)
						{
							JsonElement m;
							JsonElement data;
							JsonElement dd;
							if (root.TryGetProperty("depots", out var d))
							{
								depotsEl = d;
							}
							else if (root.TryGetProperty("manifests", out m))
							{
								depotsEl = m;
							}
							else if (root.TryGetProperty("data", out data) && data.ValueKind == JsonValueKind.Object && data.TryGetProperty("depots", out dd))
							{
								depotsEl = dd;
							}
						}
						long result2;
						if (depotsEl.ValueKind == JsonValueKind.Object)
						{
							foreach (JsonProperty prop in depotsEl.EnumerateObject())
							{
								if (!long.TryParse(prop.Name, out var depotId))
								{
									continue;
								}
								string? text;
								switch (prop.Value.ValueKind)
								{
								case JsonValueKind.String:
									text = prop.Value.GetString();
									break;
								case JsonValueKind.Number:
									text = prop.Value.GetRawText();
									break;
								case JsonValueKind.Object:
								{
									if (prop.Value.TryGetProperty("manifest_id", out var m2))
									{
										text = m2.ToString();
										break;
									}
									if (prop.Value.TryGetProperty("manifestId", out var m3))
									{
										text = m3.ToString();
										break;
									}
									if (prop.Value.TryGetProperty("gid", out var m4))
									{
										text = m4.ToString();
										break;
									}
									goto default;
								}
								default:
									text = null;
									break;
								}
								string? manifestId = text;
								if (!string.IsNullOrWhiteSpace(manifestId) && long.TryParse(manifestId, out result2))
								{
									result[depotId] = manifestId;
								}
							}
						}
						else if (depotsEl.ValueKind == JsonValueKind.Array)
						{
							foreach (JsonElement item in depotsEl.EnumerateArray())
							{
								if (item.ValueKind == JsonValueKind.Object)
								{
									JsonElement d2;
									JsonElement d3;
									JsonElement d4;
									string? s = (item.TryGetProperty("depot_id", out d2) ? d2.ToString() : (item.TryGetProperty("depotId", out d3) ? d3.ToString() : (item.TryGetProperty("id", out d4) ? d4.ToString() : null)));
									JsonElement m5;
									JsonElement m6;
									JsonElement m7;
									string? mStr = (item.TryGetProperty("manifest_id", out m5) ? m5.ToString() : (item.TryGetProperty("manifestId", out m6) ? m6.ToString() : (item.TryGetProperty("gid", out m7) ? m7.ToString() : null)));
									if (long.TryParse(s, out var depotId2) && !string.IsNullOrWhiteSpace(mStr) && long.TryParse(mStr, out result2))
									{
										result[depotId2] = mStr;
									}
								}
							}
						}
						if (result.Count > 0)
						{
							return result;
						}
					}
					goto end_IL_00c6;
					end_IL_01de:;
				}
				end_IL_00c6:;
			}
			catch
			{
			}
		}
		return result;
	}

	public async Task<bool> CheckDepotBoxManifestAvailabilityAsync(string appid, CancellationToken ct = default(CancellationToken))
	{
		_ = 3;
		try
		{
			using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
			timeoutCts.CancelAfter(TimeSpan.FromSeconds(2.5));
			HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, "/api/depotbox/api/games/" + appid + "/availability");
			if (_auth.IsSignedIn)
			{
				try
				{
					string token = await _auth.GetValidAccessTokenAsync();
					if (!string.IsNullOrEmpty(token))
					{
						req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
					}
				}
				catch
				{
				}
			}
			HttpResponseMessage res = await _http.SendAsync(req, timeoutCts.Token);
			if (res.IsSuccessStatusCode)
			{
				Stream utf8Json = await res.Content.ReadAsStreamAsync(timeoutCts.Token);
				CancellationToken token2 = timeoutCts.Token;
				using JsonDocument doc = await JsonDocument.ParseAsync(utf8Json, default(JsonDocumentOptions), token2);
				if (doc.RootElement.TryGetProperty("available", out var avail) && avail.GetBoolean())
				{
					return true;
				}
				if (doc.RootElement.TryGetProperty("success", out var succ) && succ.GetBoolean() && doc.RootElement.TryGetProperty("data", out var data) && data.TryGetProperty("availability", out var _))
				{
					return true;
				}
			}
		}
		catch
		{
		}
		if (long.TryParse(appid, out var parsedAppId) && parsedAppId > 0 && (_appList.GetName(parsedAppId) != null || _appInfo.GetCached(parsedAppId) != null))
		{
			return true;
		}
		return false;
	}

	public async Task<DownloadedFile> DownloadDepotBoxManifestAsync(string appid, string? gameName, IProgress<DownloadProgress>? progress, CancellationToken ct = default(CancellationToken))
	{
		DownloadedFile? result = default(DownloadedFile);
		object obj;
		int num;
		try
		{
			StringContent content = new StringContent(JsonSerializer.Serialize(new { appid }), Encoding.UTF8, "application/json");
			result = await DownloadPostFileAsync("/api/depotbox/api/direct-download", content, appid + ".zip", progress, ct);
			return result;
		}
		catch (Exception ex)
		{
			obj = ex;
			num = 1;
		}
		if (num != 1)
		{
			return result!;
		}
		Exception ex2 = (Exception)obj;
		PluginLog.Log($"DownloadDepotBoxManifestAsync appid={appid} direct-download failed: {ex2.Message}. Falling back to /api/manifest/download");
		return await DownloadManifestAsync(appid, "DepotBox", gameName, progress, ct);
	}

	public Task<DownloadedFile> DownloadRyuuManifestAsync(string appid, string? gameName, IProgress<DownloadProgress>? progress, CancellationToken ct = default(CancellationToken))
	{
		string url = "/api/ryuu/secure_download?appid=" + Uri.EscapeDataString(appid);
		return DownloadFileAsync(url, appid + ".zip", progress, ct);
	}

	public Task<DownloadedFile> DownloadPublicSushiManifestAsync(string appid, IProgress<DownloadProgress>? progress, CancellationToken ct = default(CancellationToken))
	{
		string url = "https://proxy.netrunnergames.workers.dev/gh/https://raw.githubusercontent.com/sushi-dev55-alt/sushitools-games-repo-alt/refs/heads/main/" + appid + ".zip";
		return DownloadFromUrlAsync(url, appid + ".zip", progress, ct);
	}

	public Task<DownloadedFile> DownloadDepotManifestAsync(long depotId, string manifestId, IProgress<DownloadProgress>? progress, CancellationToken ct = default(CancellationToken))
	{
		return DownloadFileAsync($"/api/givemethemanifestpunk/{depotId}/{manifestId}", $"{depotId}_{manifestId}.manifest", progress, ct);
	}

	public Task<DownloadedFile> GenerateDlcAsync(string appid, string baseAppId, string? gameName, IProgress<DownloadProgress>? progress, CancellationToken ct = default(CancellationToken))
	{
		string url = "/api/dlc/generate?appid=" + appid + "&base=" + baseAppId;
		if (!string.IsNullOrEmpty(gameName))
		{
			url = url + "&game_name=" + Uri.EscapeDataString(gameName);
		}
		return DownloadFileAsync(url, appid + ".lua", progress, ct);
	}

	private async Task<string> GetDepotBoxApiKeyAsync()
	{
		try
		{
			string token = await _auth.GetValidAccessTokenAsync();
			if (!string.IsNullOrWhiteSpace(token))
			{
				return token;
			}
		}
		catch
		{
		}
		return "DataJackUI/2.0";
	}

	public async Task<DenuvoListingsResponse?> GetOnlineFixListingsAsync(CancellationToken ct = default(CancellationToken))
	{
		_ = Task.Run(async delegate
		{
			try
			{
				await _appList.EnsureLoadedAsync();
			}
			catch
			{
			}
		}, ct);
		try
		{
			using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
			timeoutCts.CancelAfter(TimeSpan.FromSeconds(8.0));
			HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, "https://auth.netrunnergames.workers.dev/api/online-fix/list");
			using HttpResponseMessage res = await _http.SendAsync(req, timeoutCts.Token);
			if (res.IsSuccessStatusCode)
			{
				DenuvoListingsResponse? data = ParseDenuvoListings(await res.Content.ReadAsStringAsync(timeoutCts.Token), _appList);
				if (data != null)
				{
					data.Games = data.Games.Where((DenuvoGameListing g) => (!string.IsNullOrEmpty(g.OnlineUrl) && g.OnlineUrl.Contains("online-fix.me")) || (!string.IsNullOrEmpty(g.AppId) && g.AppId.StartsWith("of_", StringComparison.OrdinalIgnoreCase))).ToList();
					return data;
				}
			}
		}
		catch
		{
		}
		DenuvoListingsResponse? fallback = await GetDenuvoListingsAsync("online", ct);
		if (fallback != null)
		{
			fallback.Games = fallback.Games.Where((DenuvoGameListing g) => (!string.IsNullOrEmpty(g.OnlineUrl) && g.OnlineUrl.Contains("online-fix.me")) || (!string.IsNullOrEmpty(g.AppId) && g.AppId.StartsWith("of_", StringComparison.OrdinalIgnoreCase))).ToList();
		}
		return fallback;
	}

	public async Task<DenuvoListingsResponse?> GetDenuvoListingsAsync(string? tag = "bypass", CancellationToken ct = default(CancellationToken))
	{
		_ = Task.Run(async delegate
		{
			try
			{
				await _appList.EnsureLoadedAsync();
			}
			catch
			{
			}
		}, ct);
		List<DenuvoGameListing> allGames = new List<DenuvoGameListing>();
		List<DenuvoTag> tags = new List<DenuvoTag>
		{
			new DenuvoTag
			{
				Id = "bypass",
				Name = "Bypass",
				Slug = "bypass"
			},
			new DenuvoTag
			{
				Id = "online",
				Name = "Online Fix",
				Slug = "online"
			}
		};
		string query = ((!string.IsNullOrEmpty(tag)) ? ("?tag=" + Uri.EscapeDataString(tag)) : "");
		string[] endpoints = new string[2]
		{
			"https://auth.netrunnergames.workers.dev/api/fixes/list" + query,
			"https://auth.netrunnergames.workers.dev/api/game-fixes" + query
		};
		CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		try
		{
			timeoutCts.CancelAfter(TimeSpan.FromSeconds(8.0));
			DenuvoListingsResponse?[] array = await Task.WhenAll(endpoints.Select(async delegate(string endpoint)
			{
				_ = 1;
				try
				{
					HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, endpoint);
					using HttpResponseMessage res = await _http.SendAsync(req, timeoutCts.Token);
					if (res.IsSuccessStatusCode)
					{
						string json = await res.Content.ReadAsStringAsync(timeoutCts.Token);
						return ParseDenuvoListings(json, _appList);
					}
				}
				catch
				{
				}
				return (DenuvoListingsResponse?)null;
			}).ToList());
			foreach (DenuvoListingsResponse? data in array)
			{
				List<DenuvoGameListing>? list = data?.Games;
				if (list == null || list.Count <= 0)
				{
					continue;
				}
				allGames.AddRange(data!.Games);
				if (data.Tags.Count <= 0)
				{
					continue;
				}
				foreach (DenuvoTag t in data.Tags)
				{
					if (!tags.Any((DenuvoTag x) => string.Equals(x.Id, t.Id, StringComparison.OrdinalIgnoreCase)))
					{
						tags.Add(t);
					}
				}
			}
			List<DenuvoGameListing> mergedGames = allGames.Where((DenuvoGameListing g) => !long.TryParse(g.AppId, out var result) || !DenuvoService.BlockedAppIds.Contains(result)).DistinctBy((DenuvoGameListing g) => g.AppId).ToList();
			return new DenuvoListingsResponse
			{
				Games = mergedGames,
				Tags = tags
			};
		}
		finally
		{
			if (timeoutCts != null)
			{
				((IDisposable)timeoutCts).Dispose();
			}
		}
	}

	private DenuvoListingsResponse? ParseDenuvoListings(string json, SteamAppListCache appList)
	{
		try
		{
			using JsonDocument doc = JsonDocument.Parse(json);
			JsonElement root = doc.RootElement;
			JsonElement arrayElem = default(JsonElement);
			if (root.ValueKind == JsonValueKind.Array)
			{
				arrayElem = root;
			}
			else if (root.ValueKind == JsonValueKind.Object)
			{
				JsonElement g;
				JsonElement f;
				JsonElement d;
				JsonElement r;
				if (root.TryGetProperty("items", out var itm) && itm.ValueKind == JsonValueKind.Array)
				{
					arrayElem = itm;
				}
				else if (root.TryGetProperty("games", out g) && g.ValueKind == JsonValueKind.Array)
				{
					arrayElem = g;
				}
				else if (root.TryGetProperty("fixes", out f) && f.ValueKind == JsonValueKind.Array)
				{
					arrayElem = f;
				}
				else if (root.TryGetProperty("data", out d) && d.ValueKind == JsonValueKind.Array)
				{
					arrayElem = d;
				}
				else if (root.TryGetProperty("results", out r) && r.ValueKind == JsonValueKind.Array)
				{
					arrayElem = r;
				}
			}
			if (arrayElem.ValueKind != JsonValueKind.Array || arrayElem.GetArrayLength() == 0)
			{
				return null;
			}
			Dictionary<string, DenuvoGameListing> dict = new Dictionary<string, DenuvoGameListing>(StringComparer.OrdinalIgnoreCase);
			foreach (JsonElement item in arrayElem.EnumerateArray())
			{
				if (item.ValueKind != JsonValueKind.Object)
				{
					continue;
				}
				string? appid = null;
				JsonElement ap2;
				JsonElement ap3;
				JsonElement idProp;
				if (item.TryGetProperty("appid", out var ap))
				{
					appid = ap.ToString();
				}
				else if (item.TryGetProperty("appId", out ap2))
				{
					appid = ap2.ToString();
				}
				else if (item.TryGetProperty("app_id", out ap3))
				{
					appid = ap3.ToString();
				}
				else if (item.TryGetProperty("id", out idProp))
				{
					appid = idProp.ToString();
				}
				if (string.IsNullOrWhiteSpace(appid))
				{
					continue;
				}
				string? name = null;
				JsonElement gn;
				JsonElement gn2;
				JsonElement t;
				if (item.TryGetProperty("name", out var n))
				{
					name = n.GetString();
				}
				else if (item.TryGetProperty("gameName", out gn))
				{
					name = gn.GetString();
				}
				else if (item.TryGetProperty("game_name", out gn2))
				{
					name = gn2.GetString();
				}
				else if (item.TryGetProperty("title", out t))
				{
					name = t.GetString();
				}
				if (!string.IsNullOrWhiteSpace(name) && (name.StartsWith("App ", StringComparison.OrdinalIgnoreCase) || long.TryParse(name.Trim(), out var _)))
				{
					name = null;
				}
				if (long.TryParse(appid, out var aid))
				{
					string? cacheName = appList.GetName(aid) ?? _appInfo.GetCached(aid)?.Name;
					if (!string.IsNullOrWhiteSpace(cacheName))
					{
						name = cacheName;
					}
				}
				if (name == null)
				{
					name = "App " + appid;
				}
				string? headerImage = null;
				JsonElement hi2;
				JsonElement img;
				if (item.TryGetProperty("header_image", out var hi))
				{
					headerImage = hi.GetString();
				}
				else if (item.TryGetProperty("headerImage", out hi2))
				{
					headerImage = hi2.GetString();
				}
				else if (item.TryGetProperty("image", out img))
				{
					headerImage = img.GetString();
				}
				if (string.IsNullOrWhiteSpace(headerImage) && long.TryParse(appid, out var aidForImg))
				{
					headerImage = SteamAppInfoCache.GuessHeaderImageUrl(aidForImg);
				}
				List<DenuvoTag> itemTags = new List<DenuvoTag>();
				if (item.TryGetProperty("tags", out var tagsProp))
				{
					if (tagsProp.ValueKind == JsonValueKind.Array)
					{
						foreach (JsonElement tagElem in tagsProp.EnumerateArray())
						{
							if (tagElem.ValueKind == JsonValueKind.String)
							{
								string tStr = tagElem.GetString() ?? "";
								if (!string.IsNullOrWhiteSpace(tStr) && !tStr.Contains("hypervisor", StringComparison.OrdinalIgnoreCase))
								{
									itemTags.Add(new DenuvoTag
									{
										Id = tStr.ToLower(),
										Name = (tStr.Equals("online", StringComparison.OrdinalIgnoreCase) ? "Online Fix" : tStr),
										Slug = tStr.ToLower()
									});
								}
							}
							else
							{
								if (tagElem.ValueKind != JsonValueKind.Object)
								{
									continue;
								}
								DenuvoTag? tagObj = JsonSerializer.Deserialize<DenuvoTag>(tagElem.GetRawText(), JsonOpts);
								if (tagObj != null && !tagObj.Id.Contains("hypervisor", StringComparison.OrdinalIgnoreCase))
								{
									if (tagObj.Id.Equals("online", StringComparison.OrdinalIgnoreCase))
									{
										tagObj.Name = "Online Fix";
									}
									itemTags.Add(tagObj);
								}
							}
						}
					}
					else if (tagsProp.ValueKind == JsonValueKind.String)
					{
						string[] array = (tagsProp.GetString() ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
						foreach (string part in array)
						{
							if (!part.Contains("hypervisor", StringComparison.OrdinalIgnoreCase))
							{
								itemTags.Add(new DenuvoTag
								{
									Id = part.ToLower(),
									Name = (part.Equals("online", StringComparison.OrdinalIgnoreCase) ? "Online Fix" : part),
									Slug = part.ToLower()
								});
							}
						}
					}
				}
				if (item.TryGetProperty("tag", out var singleTag) && singleTag.ValueKind == JsonValueKind.String)
				{
					string tStr2 = singleTag.GetString() ?? "";
					if (!string.IsNullOrWhiteSpace(tStr2) && !tStr2.Contains("hypervisor", StringComparison.OrdinalIgnoreCase) && !itemTags.Any((DenuvoTag denuvoTag) => string.Equals(denuvoTag.Id, tStr2, StringComparison.OrdinalIgnoreCase)))
					{
						itemTags.Add(new DenuvoTag
						{
							Id = tStr2.ToLower(),
							Name = (tStr2.Equals("online", StringComparison.OrdinalIgnoreCase) ? "Online Fix" : tStr2),
							Slug = tStr2.ToLower()
						});
					}
				}
				if (itemTags.Count == 0)
				{
					itemTags.Add(new DenuvoTag
					{
						Id = "bypass",
						Name = "Bypass",
						Slug = "bypass"
					});
				}
				string? onlineUrl = null;
				JsonElement ou2;
				if (item.TryGetProperty("online_url", out var ou))
				{
					onlineUrl = ou.GetString();
				}
				else if (item.TryGetProperty("onlineUrl", out ou2))
				{
					onlineUrl = ou2.GetString();
				}
				string? sizeStr = null;
				JsonElement sz2;
				JsonElement sz3;
				if (item.TryGetProperty("size_str", out var sz))
				{
					sizeStr = sz.GetString();
				}
				else if (item.TryGetProperty("sizeStr", out sz2))
				{
					sizeStr = sz2.GetString();
				}
				else if (item.TryGetProperty("size", out sz3))
				{
					sizeStr = sz3.GetString();
				}
				string? fixId = null;
				JsonElement fi2;
				if (item.TryGetProperty("fix_id", out var fi))
				{
					fixId = fi.GetString();
				}
				else if (item.TryGetProperty("fixId", out fi2))
				{
					fixId = fi2.GetString();
				}
				if (!dict.TryGetValue(appid, out var listing))
				{
					listing = (dict[appid] = new DenuvoGameListing
					{
						AppId = appid,
						Name = name,
						HeaderImage = headerImage,
						FixCount = 1,
						Tags = itemTags,
						OnlineUrl = onlineUrl,
						SizeStr = sizeStr,
						FixId = fixId
					});
					continue;
				}
				listing.FixCount++;
				if (string.IsNullOrWhiteSpace(listing.OnlineUrl) && !string.IsNullOrWhiteSpace(onlineUrl))
				{
					listing.OnlineUrl = onlineUrl;
				}
				foreach (DenuvoTag t2 in itemTags)
				{
					if (!listing.Tags.Any((DenuvoTag x) => string.Equals(x.Id, t2.Id, StringComparison.OrdinalIgnoreCase)))
					{
						listing.Tags.Add(t2);
					}
				}
			}
			if (dict.Count > 0)
			{
				List<DenuvoTag> responseTags = new List<DenuvoTag>
				{
					new DenuvoTag
					{
						Id = "bypass",
						Name = "Bypass",
						Slug = "bypass"
					},
					new DenuvoTag
					{
						Id = "online",
						Name = "Online Fix",
						Slug = "online"
					}
				};
				return new DenuvoListingsResponse
				{
					Games = dict.Values.ToList(),
					Tags = responseTags
				};
			}
		}
		catch
		{
		}
		return null;
	}

	public async Task<DenuvoFixesResponse?> GetDenuvoFixesAsync(string appid, CancellationToken ct = default(CancellationToken))
	{
		long aid;
		string? name = _appList.GetName(long.TryParse(appid, out aid) ? aid : 0);
		string? headerImage = null;
		List<DenuvoFix> allFixes = new List<DenuvoFix>();
		CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
		try
		{
			timeoutCts.CancelAfter(TimeSpan.FromSeconds(6.0));
			DenuvoFixesResponse?[] array = await Task.WhenAll(new string[2]
			{
				"https://auth.netrunnergames.workers.dev/api/game-fixes?q=" + Uri.EscapeDataString(appid),
				"https://auth.netrunnergames.workers.dev/api/depotbox/api/game-fixes?q=" + Uri.EscapeDataString(appid)
			}.Select(async delegate(string endpoint)
			{
				_ = 1;
				try
				{
					HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, endpoint);
					using HttpResponseMessage res = await _http.SendAsync(req, timeoutCts.Token);
					if (res.IsSuccessStatusCode)
					{
						return ParseDenuvoFixes(await res.Content.ReadAsStringAsync(timeoutCts.Token), appid);
					}
				}
				catch
				{
				}
				return (DenuvoFixesResponse?)null;
			}).ToList());
			foreach (DenuvoFixesResponse? data in array)
			{
				if (data != null)
				{
					if (!string.IsNullOrEmpty(data.Name) && data.Name != appid && name == null)
					{
						name = data.Name;
					}
					if (!string.IsNullOrEmpty(data.HeaderImage) && headerImage == null)
					{
						headerImage = data.HeaderImage;
					}
					List<DenuvoFix> fixes = data.Fixes;
					if (fixes != null && fixes.Count > 0)
					{
						allFixes.AddRange(data.Fixes);
					}
				}
			}
			List<DenuvoFix> mergedFixes = allFixes.DistinctBy((DenuvoFix f) => f.Id).ToList();
			if (mergedFixes.Count == 0)
			{
				return null;
			}
			long parsedId;
			return new DenuvoFixesResponse
			{
				AppId = appid,
				Name = (name ?? appid),
				HeaderImage = (headerImage ?? (long.TryParse(appid, out parsedId) ? SteamAppInfoCache.GuessHeaderImageUrl(parsedId) : null)),
				Fixes = mergedFixes
			};
		}
		finally
		{
			if (timeoutCts != null)
			{
				((IDisposable)timeoutCts).Dispose();
			}
		}
	}

	public static DenuvoFixesResponse CreateFallbackFixesResponse(string appid, string? gameName)
	{
		long.TryParse(appid, out var aid);
		string name = gameName ?? ((aid > 0) ? $"App {aid}" : appid);
		string headerImage = ((aid > 0) ? SteamAppInfoCache.GuessHeaderImageUrl(aid) : "");
		string cleanName = name.Replace(' ', '_');
		return new DenuvoFixesResponse
		{
			AppId = appid,
			Name = name,
			HeaderImage = headerImage,
			Fixes = new List<DenuvoFix>
			{
				new DenuvoFix
				{
					Id = appid + "_bypass",
					Title = name + " Bypass Fix",
					Description = "Bypass game fix release for this title.",
					HasManifest = true,
					HasFix = true,
					ManifestFilename = appid + ".zip",
					FixFilename = cleanName + "_bypass.zip",
					Tags = new List<DenuvoTag>
					{
						new DenuvoTag
						{
							Id = "bypass",
							Name = "Bypass",
							Slug = "bypass"
						}
					}
				}
			}
		};
	}

	public static DenuvoFixesResponse? ParseDenuvoFixes(string json, string appid)
	{
		try
		{
			using JsonDocument doc = JsonDocument.Parse(json);
			JsonElement root = doc.RootElement;
			if (root.ValueKind == JsonValueKind.Object)
			{
				if (root.TryGetProperty("fixes", out var fixesProp) && fixesProp.ValueKind == JsonValueKind.Array)
				{
					List<DenuvoFix> fixes = JsonSerializer.Deserialize<List<DenuvoFix>>(fixesProp.GetRawText(), JsonOpts) ?? new List<DenuvoFix>();
					JsonElement n;
					string? name = (root.TryGetProperty("name", out n) ? n.GetString() : null);
					JsonElement hi;
					string? img = (root.TryGetProperty("header_image", out hi) ? hi.GetString() : null);
					return new DenuvoFixesResponse
					{
						AppId = appid,
						Name = (name ?? appid),
						HeaderImage = img,
						Fixes = fixes
					};
				}
				if (root.TryGetProperty("games", out var gamesProp) && gamesProp.ValueKind == JsonValueKind.Array)
				{
					foreach (JsonElement gameElem in gamesProp.EnumerateArray())
					{
						JsonElement ap;
						string? gAppId = (gameElem.TryGetProperty("appid", out ap) ? ap.ToString() : null);
						if (gAppId != null && !string.Equals(gAppId, appid, StringComparison.OrdinalIgnoreCase))
						{
							continue;
						}
						JsonElement n2;
						string? name2 = (gameElem.TryGetProperty("name", out n2) ? n2.GetString() : null);
						JsonElement hi2;
						JsonElement hi3;
						string? img2 = (gameElem.TryGetProperty("headerImage", out hi2) ? hi2.GetString() : (gameElem.TryGetProperty("header_image", out hi3) ? hi3.GetString() : null));
						List<DenuvoFix> fixes2 = new List<DenuvoFix>();
						if (gameElem.TryGetProperty("fixes", out var gfProp) && gfProp.ValueKind == JsonValueKind.Array)
						{
							foreach (JsonElement fixElem in gfProp.EnumerateArray())
							{
								JsonElement idProp;
								string? id = (fixElem.TryGetProperty("id", out idProp) ? idProp.GetString() : null);
								if (string.IsNullOrEmpty(id))
								{
									continue;
								}
								JsonElement fn;
								JsonElement dn;
								string? filename = (fixElem.TryGetProperty("filename", out fn) ? fn.GetString() : (fixElem.TryGetProperty("downloadName", out dn) ? dn.GetString() : (id + ".zip")));
								JsonElement s;
								string? sizeStr = (fixElem.TryGetProperty("size", out s) ? s.GetString() : null);
								List<DenuvoTag> tags = new List<DenuvoTag>();
								if (fixElem.TryGetProperty("tags", out var tProp) && tProp.ValueKind == JsonValueKind.Array)
								{
									foreach (JsonElement item in tProp.EnumerateArray())
									{
										string tStr = item.GetString() ?? "";
										if (!string.IsNullOrWhiteSpace(tStr) && !tStr.Contains("hypervisor", StringComparison.OrdinalIgnoreCase))
										{
											tags.Add(new DenuvoTag
											{
												Id = tStr.ToLower(),
												Name = (tStr.Equals("online", StringComparison.OrdinalIgnoreCase) ? "Online Fix" : tStr),
												Slug = tStr.ToLower()
											});
										}
									}
								}
								if (!tags.Any((DenuvoTag t) => t.Id == "online" || t.Id == "onlinefix"))
								{
									if (tags.Count == 0)
									{
										tags.Add(new DenuvoTag
										{
											Id = "bypass",
											Name = "Bypass",
											Slug = "bypass"
										});
									}
									fixes2.Add(new DenuvoFix
									{
										Id = id,
										Title = (name2 ?? appid) + " " + string.Join(" ", tags.Select((DenuvoTag t) => t.Name)) + " Fix",
										Description = ((sizeStr != null) ? ("Fix release (" + sizeStr + ")") : "Game fix release for this title."),
										HasFix = true,
										FixFilename = filename,
										SizeStr = sizeStr,
										Tags = tags
									});
								}
							}
						}
						if (fixes2.Count > 0)
						{
							return new DenuvoFixesResponse
							{
								AppId = appid,
								Name = (name2 ?? appid),
								HeaderImage = img2,
								Fixes = fixes2
							};
						}
					}
				}
			}
			else if (root.ValueKind == JsonValueKind.Array)
			{
				List<DenuvoFix>? fixes3 = JsonSerializer.Deserialize<List<DenuvoFix>>(json, JsonOpts);
				if (fixes3 != null && fixes3.Count > 0)
				{
					return new DenuvoFixesResponse
					{
						AppId = appid,
						Name = appid,
						HeaderImage = null,
						Fixes = fixes3
					};
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public async Task<(bool HasBypass, bool HasOnlineFix)> CheckGameFixBadgesAsync(string appid, string? gameName = null, CancellationToken ct = default(CancellationToken))
	{
		bool hasBypass = false;
		bool hasOnline = false;
		if (string.IsNullOrWhiteSpace(appid))
		{
			return (HasBypass: false, HasOnlineFix: false);
		}
		string[] endpoints = new string[2]
		{
			"https://auth.netrunnergames.workers.dev/api/game-fixes?tag=bypass&q=" + Uri.EscapeDataString(appid),
			"https://auth.netrunnergames.workers.dev/api/depotbox/api/game-fixes?tag=bypass&q=" + Uri.EscapeDataString(appid)
		};
		string[] array = endpoints;
		foreach (string endpoint in array)
		{
			try
			{
				using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, endpoint))
				{
					if (_auth.IsSignedIn)
					{
						try
						{
							string token = await _auth.GetValidAccessTokenAsync();
							if (!string.IsNullOrEmpty(token))
							{
								req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
							}
						}
						catch
						{
						}
					}
					using HttpResponseMessage res = await _http.SendAsync(req, ct);
					if (!res.IsSuccessStatusCode)
					{
						continue;
					}
					using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
					JsonElement root = doc.RootElement;
					if (root.ValueKind == JsonValueKind.Object)
					{
						CheckElementTags(root);
						if (root.TryGetProperty("fixes", out var fixesProp) && fixesProp.ValueKind == JsonValueKind.Array)
						{
							foreach (JsonElement item in fixesProp.EnumerateArray())
							{
								CheckElementTags(item);
							}
						}
						if (root.TryGetProperty("games", out var gamesProp) && gamesProp.ValueKind == JsonValueKind.Array)
						{
							foreach (JsonElement item2 in gamesProp.EnumerateArray())
							{
								CheckElementTags(item2);
							}
						}
					}
					else if (root.ValueKind == JsonValueKind.Array)
					{
						foreach (JsonElement item3 in root.EnumerateArray())
						{
							CheckElementTags(item3);
						}
					}
					if (hasBypass)
					{
						break;
					}
				}
				continue;
			}
			catch
			{
				continue;
			}
		}
		if (!string.IsNullOrWhiteSpace(gameName))
		{
			try
			{
				OnlineFixScrapeResult? of = await ScrapeOnlineFixForGameAsync(appid, gameName, ct);
				if (of?.DirectFixUrl != null)
				{
					goto IL_04f1;
				}
				IReadOnlyList<string>? readOnlyList = of?.CandidateUrls;
				if (readOnlyList != null && readOnlyList.Count > 0)
				{
					goto IL_04f1;
				}
				goto end_IL_04ba;
				IL_04f1:
				hasOnline = true;
				end_IL_04ba:;
			}
			catch
			{
			}
		}
		return (HasBypass: hasBypass, HasOnlineFix: hasOnline);
		void CheckElementTags(JsonElement elem)
		{
			if (elem.TryGetProperty("tags", out var tagsProp))
			{
				if (tagsProp.ValueKind == JsonValueKind.Array)
				{
					foreach (JsonElement t in tagsProp.EnumerateArray())
					{
						string? id = null;
						if (t.ValueKind == JsonValueKind.String)
						{
							id = t.GetString();
						}
						else if (t.ValueKind == JsonValueKind.Object)
						{
							JsonElement sProp;
							JsonElement nProp;
							if (t.TryGetProperty("id", out var idProp))
							{
								id = idProp.GetString();
							}
							else if (t.TryGetProperty("slug", out sProp))
							{
								id = sProp.GetString();
							}
							else if (t.TryGetProperty("name", out nProp))
							{
								id = nProp.GetString();
							}
						}
						if (string.Equals(id, "bypass", StringComparison.OrdinalIgnoreCase))
						{
							hasBypass = true;
						}
					}
					return;
				}
				if (tagsProp.ValueKind == JsonValueKind.String && (tagsProp.GetString() ?? "").Contains("bypass", StringComparison.OrdinalIgnoreCase))
				{
					hasBypass = true;
				}
			}
		}
	}

	public async Task<DownloadedFile> DownloadDenuvoAsync(string fixId, string slot, string fallbackName, IProgress<DownloadProgress>? progress, CancellationToken ct = default(CancellationToken))
	{
		long.TryParse(fixId.Split('_')[0], out var parsedAppId);
		string effectiveAppId = ((parsedAppId > 0) ? parsedAppId.ToString() : fixId);
		if (slot == "manifest")
		{
			string manifestUrl = "https://auth.netrunnergames.workers.dev/api/manifest/download?appid=" + Uri.EscapeDataString(effectiveAppId);
			return await DownloadFileAsync(manifestUrl, effectiveAppId + ".zip", progress, ct);
		}
		if (fixId.Contains("_ofme_", StringComparison.Ordinal) || fixId.StartsWith("of_", StringComparison.OrdinalIgnoreCase))
		{
			return await DownloadOnlineFixAsync(fixId, fallbackName, progress, ct);
		}
		string proxyUrl = $"{"https://auth.netrunnergames.workers.dev"}/api/depotbox/api/game-fixes/download?id={Uri.EscapeDataString(fixId)}&file={Uri.EscapeDataString(fallbackName)}&appid={parsedAppId}";
		try
		{
			HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, proxyUrl);
			string token = await _auth.GetValidAccessTokenAsync();
			if (!string.IsNullOrEmpty(token))
			{
				req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
			}
			string? uid = _auth.DiscordId ?? _auth.UserId;
			if (!string.IsNullOrEmpty(uid))
			{
				req.Headers.TryAddWithoutValidation("X-Discord-Id", uid);
			}
			HttpResponseMessage res = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
			if (res.IsSuccessStatusCode)
			{
				return await HttpFileDownloader.SaveResponseAsync(res, fallbackName, progress, ct);
			}
		}
		catch
		{
		}
		string directUrl = "https://depotbox.lol/api/game-fixes/download?id=" + Uri.EscapeDataString(fixId) + "&file=" + Uri.EscapeDataString(fallbackName);
		return await DownloadFromUrlAsync(directUrl, fallbackName, progress, ct);
	}

	public void CacheOnlineFixHosterUrl(string key, string hosterUrl, string? fileName = null)
	{
		if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(hosterUrl))
		{
			return;
		}
		lock (_ofLock)
		{
			_ofHosterCache[key] = (hosterUrl, fileName);
		}
	}

	public void CacheOnlineFixScrape(string key, OnlineFixScrapeResult result)
	{
		if (string.IsNullOrWhiteSpace(key) || (object)result == null)
		{
			return;
		}
		lock (_ofLock)
		{
			_ofCache[key] = result;
		}
	}

	public async Task<OnlineFixScrapeResult?> ScrapeOnlineFixArticleUrlAsync(string key, string articleUrl, string gameName, CancellationToken ct = default(CancellationToken))
	{
		if (string.IsNullOrWhiteSpace(articleUrl))
		{
			return null;
		}
		lock (_ofLock)
		{
			if (_ofCache.TryGetValue(key, out OnlineFixScrapeResult? hit) && hit is not null)
			{
				return hit;
			}
			if (_ofCache.TryGetValue(articleUrl, out OnlineFixScrapeResult? hitUrl) && hitUrl is not null)
			{
				return hitUrl;
			}
		}
		OnlineFixScrapeResult? result = null;
		try
		{
			result = await ResolveOnlineFixViaWorkerAsync(key, gameName, articleUrl, ct);
			if (result is null)
			{
				result = await ScrapeOnlineFixArticleAsync(articleUrl, gameName, ct);
			}
		}
		catch
		{
		}
		lock (_ofLock)
		{
			_ofCache[key] = result;
			_ofCache[articleUrl] = result;
			if (result is not null)
			{
				if (!string.IsNullOrWhiteSpace(result.Title))
				{
					_ofCache[result.Title] = result;
				}
				if (!string.IsNullOrWhiteSpace(gameName))
				{
					_ofCache[gameName] = result;
				}
			}
		}
		return result;
	}

	public Task<OnlineFixScrapeResult?> ScrapeOnlineFixForGameAsync(long appId, string gameName, CancellationToken ct = default(CancellationToken))
	{
		return ScrapeOnlineFixForGameAsync((appId > 0) ? appId.ToString() : "", gameName, ct);
	}

	public async Task<OnlineFixScrapeResult?> ScrapeOnlineFixForGameAsync(string key, string gameName, CancellationToken ct = default(CancellationToken))
	{
		if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(gameName) || gameName.StartsWith("App ", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		lock (_ofLock)
		{
			if (_ofCache.TryGetValue(key, out OnlineFixScrapeResult? hit))
			{
				return hit;
			}
			if (_ofCache.TryGetValue(gameName, out OnlineFixScrapeResult? hitName))
			{
				return hitName;
			}
		}
		OnlineFixScrapeResult? result = null;
		try
		{
			result = await ResolveOnlineFixViaWorkerAsync(key, gameName, null, ct);
			if (result is null)
			{
				string? articleUrl = await SearchOnlineFixArticleAsync(gameName, ct);
				if (articleUrl != null)
				{
					result = await ScrapeOnlineFixArticleAsync(articleUrl, gameName, ct);
				}
			}
		}
		catch
		{
		}
		lock (_ofLock)
		{
			_ofCache[key] = result;
			if (!string.IsNullOrWhiteSpace(gameName))
			{
				_ofCache[gameName] = result;
			}
			if (result is not null && !string.IsNullOrWhiteSpace(result.Title))
			{
				_ofCache[result.Title] = result;
			}
		}
		return result;
	}

	private async Task<string?> SearchOnlineFixArticleAsync(string gameName, CancellationToken ct)
	{
		string encodedName = EscapeWindows1251(gameName);
		string url = "https://online-fix.me/index.php?do=search&subaction=search&story=" + encodedName;
		string html = await GetOnlineFixHtmlAsync(url, ct);
		if (html.Length == 0)
		{
			return null;
		}
		if (html.Contains("По вашему запросу ничего не найдено", StringComparison.OrdinalIgnoreCase) || html.Contains("К сожалению, поиск по сайту не дал никаких результатов", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		MatchCollection matches = Regex.Matches(html, "<div class=\"news news-search\">([\\s\\S]*?)(?=<div class=\"news news-search\"|<!--/dle-content-->|<div class=\"search-page\"|<footer|<div class=\"bottom-nav\"|$)", RegexOptions.IgnoreCase);
		if (matches.Count == 0)
		{
			return null;
		}
		List<(string, string)> candidates = new List<(string, string)>();
		foreach (Match item in matches)
		{
			string value = item.Groups[1].Value;
			Match tm = Regex.Match(value, "<h2[^>]*class=[\"']title[\"'][^>]*>(.*?)</h2>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
			Match lm = Regex.Match(value, "href=[\"'](https?://online-fix\\.me/games/[^\"'#]+\\.html)[\"']", RegexOptions.IgnoreCase);
			if (tm.Success && lm.Success)
			{
				string titleRaw = Regex.Replace(tm.Groups[1].Value, "<[^>]+>", "").Trim();
				candidates.Add((lm.Groups[1].Value, titleRaw));
			}
		}
		if (candidates.Count == 0)
		{
			return null;
		}
		List<string> targetWords = CleanWordsForMatch(gameName);
		if (targetWords.Count == 0)
		{
			return null;
		}
		List<string> sigTarget = targetWords.Where((string w) => w.Length > 2 || char.IsDigit(w[0])).ToList();
		if (sigTarget.Count == 0)
		{
			sigTarget = targetWords;
		}
		(string, string)? bestMatch = null;
		double bestScore = 0.0;
		foreach (var cand in candidates)
		{
			List<string> candWords = CleanWordsForMatch(cand.Item2);
			HashSet<string> candSet = new HashSet<string>(candWords);
			double score = ((!IsWordSublist(targetWords, candWords)) ? ((double)sigTarget.Count((string w) => candSet.Contains(w)) / (double)sigTarget.Count) : 1.0);
			if (score > bestScore)
			{
				bestScore = score;
				bestMatch = cand;
			}
		}
		double minScore = ((sigTarget.Count == 1) ? 1.0 : 0.75);
		if (bestMatch.HasValue && bestScore >= minScore)
		{
			return bestMatch.Value.Item1;
		}
		return null;
	}

	private static string EscapeWindows1251(string text)
	{
		try
		{
			byte[] bytes = Encoding.GetEncoding(1251).GetBytes(text);
			StringBuilder sb = new StringBuilder();
			byte[] array = bytes;
			foreach (byte b in array)
			{
				if ((b >= 97 && b <= 122) || (b >= 65 && b <= 90) || (b >= 48 && b <= 57) || b == 45 || b == 95 || b == 46 || b == 126)
				{
					sb.Append((char)b);
					continue;
				}
				StringBuilder stringBuilder = sb;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder);
				handler.AppendLiteral("%");
				handler.AppendFormatted(b, "X2");
				stringBuilder.Append(ref handler);
			}
			return sb.ToString();
		}
		catch
		{
			return Uri.EscapeDataString(text);
		}
	}

	private static List<string> CleanWordsForMatch(string text)
	{
		text = Regex.Replace(text, "по\\s+сети|online|steam", "", RegexOptions.IgnoreCase);
		MatchCollection matchCollection = Regex.Matches(text.ToLowerInvariant(), "[a-z0-9]+");
		List<string> list = new List<string>();
		foreach (Match m in matchCollection)
		{
			if (m.Length > 0)
			{
				list.Add(m.Value);
			}
		}
		return list;
	}

	private static bool IsWordSublist(List<string> sub, List<string> full)
	{
		if (sub.Count == 0 || full.Count == 0 || sub.Count > full.Count)
		{
			return false;
		}
		for (int i = 0; i <= full.Count - sub.Count; i++)
		{
			bool match = true;
			for (int j = 0; j < sub.Count; j++)
			{
				if (full[i + j] != sub[j])
				{
					match = false;
					break;
				}
			}
			if (match)
			{
				return true;
			}
		}
		return false;
	}

	public async Task<string?> TranslateRuToEnAsync(string text, CancellationToken ct = default(CancellationToken))
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		try
		{
			Dictionary<string, string> linkMap = new Dictionary<string, string>();
			int linkIdx = 0;
			string protectedText = Regex.Replace(text, "\\[([^\\]]+)\\]\\(([^)]+)\\)", delegate(Match m)
			{
				string value = m.Groups[1].Value;
				string value2 = m.Groups[2].Value;
				string value3 = value.ToLowerInvariant() switch
				{
					"дискорд" => "Discord", 
					"сайт" => "Website", 
					"инструкция" => "Guide", 
					"скачать" => "Download", 
					_ => value, 
				};
				string text2 = $"PHLNK{linkIdx++}PH";
				linkMap[text2] = $"[{value3}]({value2})";
				return text2;
			});
			string[] rpcClients = new string[2] { "dict-chrome-ex", "gtx" };
			string translated = "";
			string[] array = rpcClients;
			foreach (string clientName in array)
			{
				try
				{
					using (CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
					{
						timeoutCts.CancelAfter(TimeSpan.FromSeconds(5.0));
						string url = "https://translate.googleapis.com/translate_a/single?client=" + clientName + "&sl=ru&tl=en&dt=t&q=" + Uri.EscapeDataString(protectedText.Trim());
						using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
						req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
						using HttpResponseMessage res = await _http.SendAsync(req, timeoutCts.Token);
						if (!res.IsSuccessStatusCode)
						{
							continue;
						}
						using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(timeoutCts.Token));
						JsonElement rootArray = doc.RootElement[0];
						StringBuilder sb = new StringBuilder();
						foreach (JsonElement element in rootArray.EnumerateArray())
						{
							if (element.ValueKind == JsonValueKind.Array && element.GetArrayLength() > 0 && element[0].ValueKind == JsonValueKind.String)
							{
								sb.Append(element[0].GetString());
							}
						}
						string candidate = sb.ToString().Trim();
						if (!string.IsNullOrWhiteSpace(candidate))
						{
							translated = candidate;
							break;
						}
					}
					continue;
				}
				catch
				{
					continue;
				}
			}
			if (string.IsNullOrWhiteSpace(translated))
			{
				translated = text;
			}
			foreach (KeyValuePair<string, string> kvp in linkMap)
			{
				translated = translated.Replace(kvp.Key, kvp.Value);
			}
			translated = Regex.Replace(translated, "^(?:Примечания|Remarks):?", "Notes:", RegexOptions.IgnoreCase | RegexOptions.Multiline);
			translated = Regex.Replace(translated, "^(?:Как запускать|How to run):?", "How to Launch:", RegexOptions.IgnoreCase | RegexOptions.Multiline);
			translated = Regex.Replace(translated, "^Подключение:?", "Connecting:", RegexOptions.IgnoreCase | RegexOptions.Multiline);
			translated = Regex.Replace(translated, "^Создание сервера:?", "Hosting:", RegexOptions.IgnoreCase | RegexOptions.Multiline);
			return Regex.Replace(translated, ":::\\s*spoiler", ":::spoiler", RegexOptions.IgnoreCase);
		}
		catch
		{
			return text;
		}
	}

	private async Task<OnlineFixScrapeResult?> ResolveOnlineFixViaWorkerAsync(string key, string gameName, string? articleUrl, CancellationToken ct)
	{
		_ = 4;
		try
		{
			List<string> query = new List<string>();
			if (!string.IsNullOrWhiteSpace(articleUrl))
			{
				query.Add("url=" + Uri.EscapeDataString(articleUrl));
			}
			if (!string.IsNullOrWhiteSpace(gameName))
			{
				query.Add("name=" + Uri.EscapeDataString(gameName));
			}
			if (query.Count == 0)
			{
				return null;
			}
			string endpoint = "https://bots.netrunnergames.workers.dev/api/onlinefix/resolve?" + string.Join("&", query);
			using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
			timeoutCts.CancelAfter(TimeSpan.FromSeconds(12.0));
			using HttpResponseMessage res = await _http.GetAsync(endpoint, timeoutCts.Token);
			if (!res.IsSuccessStatusCode)
			{
				return null;
			}
			Stream utf8Json = await res.Content.ReadAsStreamAsync(timeoutCts.Token);
			CancellationToken token = timeoutCts.Token;
			using JsonDocument doc = await JsonDocument.ParseAsync(utf8Json, default(JsonDocumentOptions), token);
			JsonElement root = doc.RootElement;
			if (!root.TryGetProperty("success", out var okElem) || !okElem.GetBoolean())
			{
				return null;
			}
			JsonElement dElem;
			JsonElement dataElem = ((root.TryGetProperty("data", out dElem) && dElem.ValueKind == JsonValueKind.Object) ? dElem : root);
			JsonElement tProp;
			string title = (dataElem.TryGetProperty("title", out tProp) ? (tProp.GetString() ?? gameName) : gameName);
			JsonElement aProp;
			string foundArticleUrl = (dataElem.TryGetProperty("article_url", out aProp) ? (aProp.GetString() ?? articleUrl ?? "") : (articleUrl ?? ""));
			JsonElement vProp;
			string version = (dataElem.TryGetProperty("version", out vProp) ? (vProp.GetString() ?? "Game version: Latest") : "Game version: Latest");
			JsonElement nProp;
			string? notes = (dataElem.TryGetProperty("notes", out nProp) ? nProp.GetString() : null);
			if (string.IsNullOrWhiteSpace(notes) && dataElem.TryGetProperty("raw_notes", out var rnProp) && rnProp.ValueKind == JsonValueKind.Array)
			{
				List<string> rnList = new List<string>();
				foreach (JsonElement item2 in rnProp.EnumerateArray())
				{
					string? s = item2.GetString();
					if (!string.IsNullOrWhiteSpace(s))
					{
						rnList.Add(s);
					}
				}
				if (rnList.Count > 0)
				{
					notes = string.Join("\n", rnList);
				}
			}
			if (!string.IsNullOrWhiteSpace(notes) && Regex.IsMatch(notes, "[\\u0400-\\u04FF]"))
			{
				notes = await TranslateRuToEnAsync(notes, ct);
			}
			JsonElement dProp;
			string? directUrl = (dataElem.TryGetProperty("direct_fix_url", out dProp) ? dProp.GetString() : null);
			JsonElement hProp;
			string? hosterUrl = (dataElem.TryGetProperty("hoster_url", out hProp) ? hProp.GetString() : null);
			JsonElement fProp;
			string? fileName = (dataElem.TryGetProperty("file_name", out fProp) ? fProp.GetString() : null);
			List<string> candidateUrls = new List<string>();
			if (!string.IsNullOrWhiteSpace(directUrl))
			{
				candidateUrls.Add(directUrl);
			}
			if (!string.IsNullOrWhiteSpace(hosterUrl))
			{
				CacheOnlineFixHosterUrl(key, hosterUrl, fileName);
				if (!string.IsNullOrWhiteSpace(foundArticleUrl))
				{
					CacheOnlineFixHosterUrl(foundArticleUrl, hosterUrl, fileName);
				}
				if (string.IsNullOrWhiteSpace(directUrl))
				{
					List<(string, string)> links = await ResolveCandidateDirectLinksFromHosterAsync(hosterUrl, ct);
					if (links.Count > 0)
					{
						directUrl = links[0].Item1;
						if (fileName == null)
						{
							fileName = links[0].Item2;
						}
						candidateUrls = links.Select<(string, string), string>(((string DirectUrl, string FileName) l) => l.DirectUrl).ToList();
					}
				}
			}
			return new OnlineFixScrapeResult(gameName, title, foundArticleUrl, version, directUrl, fileName, candidateUrls, notes);
		}
		catch
		{
			return null;
		}
	}

	private static string CleanGuideText(string raw)
	{
		string text = Regex.Replace(Regex.Replace(Regex.Replace(Regex.Replace(Regex.Replace(Regex.Replace(raw, "<!--dle_spoiler\\s*([^>]*?)-->[\\s\\S]*?<!--spoiler_title-->([\\s\\S]*?)<!--spoiler_title_end-->[\\s\\S]*?<!--spoiler_text-->([\\s\\S]*?)<!--spoiler_text_end-->[\\s\\S]*?<!--/dle_spoiler-->", delegate(Match m)
		{
			string value = m.Groups[2].Value.Trim();
			if (string.IsNullOrWhiteSpace(value))
			{
				value = m.Groups[1].Value.Trim();
			}
			string value2 = m.Groups[3].Value.Trim();
			return $"\n\n:::spoiler {value}\n{value2}\n:::\n\n";
		}, RegexOptions.IgnoreCase), "<span class=['\"]fa fa-arrow-right['\"]></span>", " -> ", RegexOptions.IgnoreCase), "<br\\s*/?>", "\n", RegexOptions.IgnoreCase), "<p[^>]*>", "\n", RegexOptions.IgnoreCase), "<a\\s+[^>]*href=[\"']([^\"']+)[\"'][^>]*>([\\s\\S]*?)</a>", delegate(Match m)
		{
			string value = m.Groups[1].Value;
			return (!value.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase)) ? $"[{m.Groups[2].Value}]({value})" : m.Groups[2].Value;
		}, RegexOptions.IgnoreCase), "<[^>]+>", "").Replace("&quot;", "\"").Replace("&amp;", "&")
			.Replace("&nbsp;", " ");
		List<string> items = new List<string>();
		string[] array = text.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		for (int num = 0; num < array.Length; num++)
		{
			string t = array[num].Trim();
			if (t.Length > 0 && !Regex.IsMatch(t, "Информация о сетевых режимах|КООПЕРАТИВ:|МУЛЬТИПЛЕЕР:", RegexOptions.IgnoreCase))
			{
				items.Add(t);
			}
		}
		return string.Join("\n\n", items);
	}

	public static List<string> ExtractNotesFromArticleHtml(string html)
	{
		List<string> rawNotes = new List<string>();
		if (string.IsNullOrWhiteSpace(html))
		{
			return rawNotes;
		}
		Match launchMatch = Regex.Match(html, "(?:<b>|<u>)?\\s*Как запускать:?\\s*(?:</b>|</u>)?([\\s\\S]*?)(?:(?:<b>|<u>)?\\s*(?:Информация о сетевых режимах|Подключение|Создание сервера|Примечания)|<!--dle_list-->|$)", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(2.0));
		if (launchMatch.Success)
		{
			string clean = CleanGuideText(launchMatch.Groups[1].Value);
			if (clean.Length > 10)
			{
				rawNotes.Add("Как запускать:\n\n" + clean);
			}
		}
		Match connMatch = Regex.Match(html, "<u>\\s*Подключение:?\\s*</u>([\\s\\S]*?)(?:<u>|<!--colorstart|<!--sizestart|<hr|<div class=['\"]quote['\"]|Примечания|$)", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(2.0));
		if (connMatch.Success)
		{
			string clean2 = CleanGuideText(connMatch.Groups[1].Value);
			if (clean2.Length > 3)
			{
				rawNotes.Add("Подключение:\n\n" + clean2);
			}
		}
		Match hostMatch = Regex.Match(html, "<u>\\s*Создание сервера:?\\s*</u>([\\s\\S]*?)(?:<u>|<!--colorstart|<!--sizestart|<hr|<div class=['\"]quote['\"]|Примечания|$)", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(2.0));
		if (hostMatch.Success)
		{
			string clean3 = CleanGuideText(hostMatch.Groups[1].Value);
			if (clean3.Length > 3)
			{
				rawNotes.Add("Создание сервера:\n\n" + clean3);
			}
		}
		int notesIdx = html.IndexOf("Примечания", StringComparison.OrdinalIgnoreCase);
		if (notesIdx >= 0)
		{
			string searchScope = html.Substring(notesIdx, Math.Min(3500, html.Length - notesIdx));
			List<string> specialNotes = new List<string>();
			bool hasUlList = Regex.IsMatch(searchScope, "<ul>[\\s\\S]*?</ul>", RegexOptions.IgnoreCase);
			foreach (Match item in Regex.Matches(searchScope, "<ul>([\\s\\S]*?)</ul>", RegexOptions.IgnoreCase))
			{
				foreach (Match item2 in Regex.Matches(item.Groups[1].Value, "<li>([\\s\\S]*?)</li>", RegexOptions.IgnoreCase))
				{
					string textLi = item2.Groups[1].Value;
					if (!Regex.IsMatch(textLi, "kak-zastavit-kontroller-rabotat|How to make your controller work|reshenie-oshibok|необходимые для запуска игр|Скачайте и распакуйте|Download the game.*and unzip|распаковать архивы", RegexOptions.IgnoreCase))
					{
						string clean4 = Regex.Replace(Regex.Replace(textLi, "<a\\s+[^>]*href=[\"']([^\"']+)[\"'][^>]*>([\\s\\S]*?)</a>", "[$2]($1)", RegexOptions.IgnoreCase), "<[^>]+>", "").Replace("&quot;", "\"").Replace("&amp;", "&")
							.Replace("&nbsp;", " ")
							.Trim();
						if (clean4.Length > 5)
						{
							specialNotes.Add("• " + clean4);
						}
					}
				}
			}
			if (specialNotes.Count == 0 && !hasUlList)
			{
				int colonIdx = searchScope.IndexOf(':');
				if (colonIdx >= 0 && colonIdx + 1 < searchScope.Length)
				{
					string after = searchScope.Substring(colonIdx + 1);
					int endCut = after.IndexOf("<div", StringComparison.OrdinalIgnoreCase);
					if (endCut >= 0)
					{
						after = after.Substring(0, endCut);
					}
					if (!Regex.IsMatch(after, "kak-zastavit-kontroller-rabotat|reshenie-oshibok|необходимые для запуска игр", RegexOptions.IgnoreCase))
					{
						string clean5 = Regex.Replace(Regex.Replace(after, "<a\\s+[^>]*href=[\"']([^\"']+)[\"'][^>]*>([\\s\\S]*?)</a>", "[$2]($1)", RegexOptions.IgnoreCase), "<[^>]+>", "").Replace("&quot;", "\"").Replace("&amp;", "&")
							.Replace("&nbsp;", " ")
							.Trim();
						clean5 = Regex.Replace(clean5, "\\s+", " ");
						if (clean5.Length > 5)
						{
							specialNotes.Add(clean5);
						}
					}
				}
			}
			if (specialNotes.Count > 0)
			{
				rawNotes.Add("Примечания:\n\n" + string.Join("\n\n", specialNotes));
			}
		}
		return rawNotes;
	}

	public async Task<string?> GetOnlineFixNotesAsync(string articleUrl, CancellationToken ct = default(CancellationToken))
	{
		if (string.IsNullOrWhiteSpace(articleUrl))
		{
			return null;
		}
		lock (_ofLock)
		{
			if (_ofCache.TryGetValue(articleUrl, out OnlineFixScrapeResult? hit) && !string.IsNullOrWhiteSpace(hit?.Notes))
			{
				return hit.Notes;
			}
		}
		try
		{
			string html = await GetOnlineFixHtmlAsync(articleUrl, ct);
			if (!string.IsNullOrWhiteSpace(html))
			{
				List<string> rawNotes = ExtractNotesFromArticleHtml(html);
				if (rawNotes.Count > 0)
				{
					string joined = string.Join("\n\n", rawNotes);
					string? translated = await TranslateRuToEnAsync(joined, ct);
					string finalNotes = ((!string.IsNullOrWhiteSpace(translated)) ? translated : joined);
					lock (_ofLock)
					{
						if (_ofCache.TryGetValue(articleUrl, out OnlineFixScrapeResult? existing) && existing is not null)
						{
							_ofCache[articleUrl] = existing with
							{
								Notes = finalNotes
							};
						}
					}
					return finalNotes;
				}
			}
			OnlineFixScrapeResult? workerResult = await ResolveOnlineFixViaWorkerAsync("", "", articleUrl, ct);
			if (!string.IsNullOrWhiteSpace(workerResult?.Notes))
			{
				lock (_ofLock)
				{
					if (_ofCache.TryGetValue(articleUrl, out OnlineFixScrapeResult? existing2) && existing2 is not null)
					{
						_ofCache[articleUrl] = existing2 with
						{
							Notes = workerResult.Notes
						};
					}
					else
					{
						_ofCache[articleUrl] = workerResult;
					}
				}
				return workerResult.Notes;
			}
			return null;
		}
		catch
		{
			return null;
		}
	}

	private async Task<OnlineFixScrapeResult?> ScrapeOnlineFixArticleAsync(string articleUrl, string searchName, CancellationToken ct)
	{
		string html = await GetOnlineFixHtmlAsync(articleUrl, ct);
		if (html.Length == 0)
		{
			return null;
		}
		if (html.Contains("Руководство закрыто, бесплатная игра по сети более невозможна, покупайте игру."))
		{
			return null;
		}
		string? title = null;
		Match tm = Regex.Match(html, "<h1[^>]*id=[\"']news-title[\"'][^>]*>(.*?)</h1>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
		if (!tm.Success)
		{
			tm = Regex.Match(html, "<h1[^>]*>(.*?)</h1>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
		}
		if (tm.Success)
		{
			title = Regex.Replace(tm.Groups[1].Value, "<[^>]+>", "").Trim();
			title = Regex.Replace(title, "\\s*по\\s+сети\\s*", " ", RegexOptions.IgnoreCase).Trim();
		}
		string versionStr = "Game version: Latest";
		Match m = Regex.Match(html, "(?:Версия игры|Game version|Версия):?\\s*(?:<[^>]+>)*\\s*([0-9a-zA-Z\\._\\-]+)", RegexOptions.IgnoreCase);
		if (!m.Success)
		{
			m = Regex.Match(html, "Версия игры:\\s*([0-9a-zA-Z\\._\\-]+)", RegexOptions.IgnoreCase);
		}
		if (m.Success)
		{
			string raw = m.Groups[1].Value.Trim();
			versionStr = (Regex.IsMatch(raw, "^(?:Game version|Версия игры|Версия):", RegexOptions.IgnoreCase) ? Regex.Replace(raw, "^(?:Версия игры|Версия):", "Game version:", RegexOptions.IgnoreCase).Trim() : ("Game version: " + raw));
		}
		string? direct = null;
		string? fileName = null;
		List<string> candidateUrls = new List<string>();
		Match hosterMatch = Regex.Match(html, "href=\"(https://hosters\\.online-fix\\.me:2053/[^\"]+)\"", RegexOptions.IgnoreCase);
		if (hosterMatch.Success)
		{
			List<(string, string)> links = await ResolveCandidateDirectLinksFromHosterAsync(hosterMatch.Groups[1].Value, ct);
			if (links.Count > 0)
			{
				direct = links[0].Item1;
				fileName = links[0].Item2;
				candidateUrls = links.Select<(string, string), string>(((string DirectUrl, string FileName) l) => l.DirectUrl).ToList();
			}
		}
		string? notes = null;
		List<string> rawNotes = ExtractNotesFromArticleHtml(html);
		if (rawNotes.Count > 0)
		{
			notes = await TranslateRuToEnAsync(string.Join("\n\n", rawNotes), ct);
		}
		if (string.IsNullOrEmpty(title))
		{
			title = Uri.UnescapeDataString(articleUrl.Split('/').LastOrDefault() ?? "Online Fix");
			title = Regex.Replace(title, "^\\d+-", "").Replace(".html", "").Replace('-', ' ')
				.Trim();
		}
		return new OnlineFixScrapeResult(searchName, title, articleUrl, versionStr, direct, fileName, candidateUrls, notes);
	}

	private async Task<string> GetOnlineFixHtmlAsync(string url, CancellationToken ct)
	{
		_ = 1;
		try
		{
			using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
			timeoutCts.CancelAfter(TimeSpan.FromSeconds(10.0));
			using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
			req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
			req.Headers.Referrer = new Uri("https://online-fix.me/");
			using HttpResponseMessage res = await _http.SendAsync(req, timeoutCts.Token);
			if (!res.IsSuccessStatusCode)
			{
				return "";
			}
			byte[] bytes = await res.Content.ReadAsByteArrayAsync(timeoutCts.Token);
			try
			{
				return Encoding.GetEncoding(1251).GetString(bytes);
			}
			catch
			{
				return Encoding.UTF8.GetString(bytes);
			}
		}
		catch
		{
			return "";
		}
	}

	private static int GetHosterScore(string url)
	{
		if (url.Contains("pixeldrain.com", StringComparison.OrdinalIgnoreCase))
		{
			return 100;
		}
		if (url.Contains("fileditch", StringComparison.OrdinalIgnoreCase))
		{
			return 40;
		}
		if (url.Contains("vikingfile.com", StringComparison.OrdinalIgnoreCase))
		{
			return 20;
		}
		if (url.Contains("gofile.io", StringComparison.OrdinalIgnoreCase))
		{
			return 10;
		}
		if (url.Contains("filekeeper.net", StringComparison.OrdinalIgnoreCase))
		{
			return 5;
		}
		return 1;
	}

	private static string NormalizeDirectLink(string dl)
	{
		if (string.IsNullOrWhiteSpace(dl))
		{
			return dl;
		}
		if (dl.Contains("pixeldrain.com/u/", StringComparison.OrdinalIgnoreCase))
		{
			return Regex.Replace(dl, "pixeldrain\\.com/u/", "pixeldrain.com/api/file/", RegexOptions.IgnoreCase);
		}
		if (!dl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
		{
			return "https://hosters.online-fix.me:2053/" + dl.TrimStart('/');
		}
		return dl;
	}

	public async Task<(string? DirectUrl, string? FileName)> ResolveDirectLinkFromHosterAsync(string hosterUrl, CancellationToken ct = default(CancellationToken))
	{
		List<(string, string)> list = await ResolveCandidateDirectLinksFromHosterAsync(hosterUrl, ct);
		return (list.Count > 0) ? (DirectUrl: list[0].Item1, FileName: list[0].Item2) : (DirectUrl: null, FileName: null);
	}

	public async Task<List<(string DirectUrl, string FileName)>> ResolveCandidateDirectLinksFromHosterAsync(string hosterUrl, CancellationToken ct = default(CancellationToken))
	{
		try
		{
			hosterUrl = hosterUrl.Replace("&amp;", "&");
			string input = (await GetOnlineFixHtmlAsync(hosterUrl, ct)).Replace("&quot;", "\"").Replace("&amp;", "&");
			List<(string, string)> rawCandidates = new List<(string, string)>();
			foreach (Match lm in Regex.Matches(input, "data-links=['\"](\\[\\{[\\s\\S]*?\\}\\])['\"]", RegexOptions.IgnoreCase))
			{
				try
				{
					using JsonDocument doc = JsonDocument.Parse(lm.Groups[1].Value);
					foreach (JsonElement item in doc.RootElement.EnumerateArray())
					{
						JsonElement f;
						string? fn = ((item.TryGetProperty("file_name", out f) && f.ValueKind == JsonValueKind.String) ? f.GetString() : null);
						JsonElement d;
						string? dl = ((item.TryGetProperty("direct_link", out d) && d.ValueKind == JsonValueKind.String) ? d.GetString() : null);
						if (!string.IsNullOrEmpty(fn) && !string.IsNullOrEmpty(dl) && !fn.ToLowerInvariant().Contains("gdkhelper"))
						{
							rawCandidates.Add((fn, dl));
						}
					}
				}
				catch
				{
				}
			}
			if (rawCandidates.Count == 0)
			{
				return new List<(string, string)>();
			}
			List<IGrouping<string, (string, string)>> fileGroups = rawCandidates.GroupBy<(string, string), string>(((string FileName, string DirectLink) c) => c.FileName, StringComparer.OrdinalIgnoreCase).ToList();
			IGrouping<string, (string, string)>? chosenGroup = fileGroups.FirstOrDefault((IGrouping<string, (string FileName, string DirectLink)> g) => g.Key.ToLowerInvariant().Contains("fix_repair")) ?? fileGroups.FirstOrDefault(delegate(IGrouping<string, (string FileName, string DirectLink)> g)
			{
				string text = g.Key.ToLowerInvariant();
				return text.Contains("fix") && !text.Contains("ofme");
			}) ?? fileGroups.FirstOrDefault((IGrouping<string, (string FileName, string DirectLink)> g) => g.Key.ToLowerInvariant().Contains("ofme")) ?? fileGroups.FirstOrDefault();
			if (chosenGroup == null)
			{
				return new List<(string, string)>();
			}
			List<(string, string)> results = new List<(string, string)>();
			foreach (var item2 in chosenGroup.OrderByDescending<(string, string), int>(((string FileName, string DirectLink) c) => GetHosterScore(c.DirectLink)))
			{
				string normUrl = NormalizeDirectLink(item2.Item2);
				if (!string.IsNullOrEmpty(normUrl) && !results.Any<(string, string)>(((string DirectUrl, string FileName) r) => r.DirectUrl.Equals(normUrl, StringComparison.OrdinalIgnoreCase)))
				{
					results.Add((normUrl, chosenGroup.Key));
				}
			}
			return results;
		}
		catch
		{
		}
		return new List<(string, string)>();
	}

	public Task<DownloadedFile> DownloadOnlineFixAsync(long appId, string fallbackName, IProgress<DownloadProgress>? progress, CancellationToken ct)
	{
		return DownloadOnlineFixAsync((appId > 0) ? appId.ToString() : "", fallbackName, progress, ct);
	}

	public async Task<DownloadedFile> DownloadOnlineFixAsync(string key, string fallbackName, IProgress<DownloadProgress>? progress, CancellationToken ct)
	{
		OnlineFixScrapeResult? scrape = null;
		string? hosterUrl = null;
		string? hosterFileName = null;
		string baseKey = (key.Contains("_ofme_", StringComparison.Ordinal) ? key.Substring(0, key.IndexOf("_ofme_", StringComparison.Ordinal)) : key);
		lock (_ofLock)
		{
			if (!_ofCache.TryGetValue(key, out scrape) && baseKey != key)
			{
				_ofCache.TryGetValue(baseKey, out scrape);
			}
			if (_ofHosterCache.TryGetValue(key, out (string, string?) h) || (baseKey != key && _ofHosterCache.TryGetValue(baseKey, out h)))
			{
				(hosterUrl, hosterFileName) = h;
			}
		}
		for (int attempt = 0; attempt < 2; attempt++)
		{
			List<string> candidateUrls = new List<string>();
			IReadOnlyList<string>? list = scrape?.CandidateUrls;
			if (list != null && list.Count > 0)
			{
				candidateUrls.AddRange(list);
			}
			else if (!string.IsNullOrWhiteSpace(scrape?.DirectFixUrl))
			{
				candidateUrls.Add(scrape.DirectFixUrl);
			}
			string fileName = scrape?.FixFileName ?? hosterFileName ?? fallbackName;
			if (candidateUrls.Count == 0 && !string.IsNullOrWhiteSpace(hosterUrl))
			{
				List<(string, string)> resolvedCandidates = await ResolveCandidateDirectLinksFromHosterAsync(hosterUrl, ct);
				if (resolvedCandidates.Count > 0)
				{
					candidateUrls.AddRange(resolvedCandidates.Select<(string, string), string>(((string DirectUrl, string FileName) c) => c.DirectUrl));
					if (resolvedCandidates[0].Item2 != null)
					{
						fileName = resolvedCandidates[0].Item2;
					}
				}
			}
			if (candidateUrls.Count == 0)
			{
				string searchName = scrape?.SearchName ?? fallbackName;
				scrape = await ScrapeOnlineFixForGameAsync(baseKey, searchName, ct);
				IReadOnlyList<string>? slist = scrape?.CandidateUrls;
				if (slist != null && slist.Count > 0)
				{
					candidateUrls.AddRange(slist);
				}
				else if (!string.IsNullOrWhiteSpace(scrape?.DirectFixUrl))
				{
					candidateUrls.Add(scrape.DirectFixUrl);
				}
				if (!string.IsNullOrWhiteSpace(scrape?.FixFileName))
				{
					fileName = scrape.FixFileName;
				}
			}
			foreach (string url in candidateUrls)
			{
				try
				{
					using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
					req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
					req.Headers.Referrer = new Uri("https://online-fix.me/");
					using HttpResponseMessage res = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
					if (res.IsSuccessStatusCode)
					{
						string? mediaType = res.Content.Headers.ContentType?.MediaType;
						if (mediaType == null || (!mediaType.Contains("text/html", StringComparison.OrdinalIgnoreCase) && !mediaType.Contains("text/plain", StringComparison.OrdinalIgnoreCase)))
						{
							return await HttpFileDownloader.SaveResponseAsync(res, fileName, progress, ct);
						}
						continue;
					}
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch
				{
				}
			}
			lock (_ofLock)
			{
				_ofCache.Remove(key);
				if (baseKey != key)
				{
					_ofCache.Remove(baseKey);
				}
			}
			scrape = null;
		}
		throw new InvalidOperationException("No online-fix.me download link found for '" + key + "'");
	}

	private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, CancellationToken ct, HttpCompletionOption completion = HttpCompletionOption.ResponseContentRead)
	{
		HttpRequestMessage req = new HttpRequestMessage(method, url);
		HttpRequestHeaders headers = req.Headers;
		headers.Authorization = new AuthenticationHeaderValue("Bearer", await _auth.GetValidAccessTokenAsync());
		HttpResponseMessage res = await _http.SendAsync(req, completion, ct);
		if (res.IsSuccessStatusCode)
		{
			return res;
		}
		string message = string.Format(Strings.Api_Err_RequestFailed, (int)res.StatusCode);
		try
		{
			ApiError? err = JsonSerializer.Deserialize<ApiError>(await res.Content.ReadAsStringAsync(ct), JsonOpts);
			if (!string.IsNullOrWhiteSpace(err?.Error))
			{
				message = err.Error;
			}
		}
		catch
		{
		}
		if (res.StatusCode == HttpStatusCode.Unauthorized)
		{
			message = Strings.Api_Err_SessionExpired;
		}
		throw new ApiException(message, res.StatusCode);
	}

	private static async Task<T?> ReadJsonAsync<T>(HttpResponseMessage res, CancellationToken ct)
	{
		return JsonSerializer.Deserialize<T>(await res.Content.ReadAsStringAsync(ct), JsonOpts);
	}

	private async Task<DownloadedFile> DownloadFileAsync(string url, string fallbackName, IProgress<DownloadProgress>? progress, CancellationToken ct)
	{
		return await HttpFileDownloader.SaveResponseAsync(await SendAsync(HttpMethod.Get, url, ct, HttpCompletionOption.ResponseHeadersRead), fallbackName, progress, ct);
	}

	private async Task<DownloadedFile> DownloadPostFileAsync(string url, HttpContent content, string fallbackName, IProgress<DownloadProgress>? progress, CancellationToken ct)
	{
		HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, url)
		{
			Content = content
		};
		string token = await _auth.GetValidAccessTokenAsync();
		if (!string.IsNullOrEmpty(token))
		{
			req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
		}
		HttpResponseMessage res = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
		if (!res.IsSuccessStatusCode)
		{
			string message = string.Format(Strings.Api_Err_RequestFailed, (int)res.StatusCode);
			try
			{
				ApiError? err = JsonSerializer.Deserialize<ApiError>(await res.Content.ReadAsStringAsync(ct), JsonOpts);
				if (!string.IsNullOrWhiteSpace(err?.Error))
				{
					message = err.Error;
				}
			}
			catch
			{
			}
			throw new ApiException(message, res.StatusCode);
		}
		return await HttpFileDownloader.SaveResponseAsync(res, fallbackName, progress, ct);
	}

	private async Task<DownloadedFile> DownloadFromUrlAsync(string url, string fallbackName, IProgress<DownloadProgress>? progress, CancellationToken ct)
	{
		HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
		HttpResponseMessage res = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
		if (!res.IsSuccessStatusCode)
		{
			throw new ApiException(string.Format(Strings.Api_Err_DownloadFailed, (int)res.StatusCode), res.StatusCode);
		}
		return await HttpFileDownloader.SaveResponseAsync(res, fallbackName, progress, ct);
	}
}
