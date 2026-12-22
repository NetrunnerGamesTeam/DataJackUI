using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DataJackUIGui.Services;

public class CoverCache
{
	private static readonly string CoversDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "covers");

	private static readonly string HeroesDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "heroes");

	private const int MinValidBytes = 512;

	private const int PlaceholderLength = 9816;

	private const string PlaceholderSha256 = "732ec27f2af650fe079f1c83b0bb0c712a322dc175f383504176724675ad2700";

	private readonly HttpClient _http;

	private readonly SemaphoreSlim _ioGate = new SemaphoreSlim(1, 1);

	private readonly ConcurrentDictionary<long, byte> _noCover = new ConcurrentDictionary<long, byte>();

	private readonly ConcurrentDictionary<long, Task<string?>> _inFlight = new ConcurrentDictionary<long, Task<string?>>();

	private readonly SettingsService? _settings;

	private static bool IsHeaderCapsulePlaceholder(byte[] b)
	{
		if (b.Length != 9816)
		{
			return false;
		}
		return Convert.ToHexString(SHA256.HashData(b)).Equals("732ec27f2af650fe079f1c83b0bb0c712a322dc175f383504176724675ad2700", StringComparison.OrdinalIgnoreCase);
	}

	public CoverCache(SettingsService? settings = null)
	{
		_settings = settings;
		_http = new HttpClient
		{
			Timeout = TimeSpan.FromSeconds(20.0)
		};
	}

	private static string HeroPathFor(long appid)
	{
		return Path.Combine(HeroesDir, $"{appid}.jpg");
	}

	public string? GetLocalHeroPath(long appid)
	{
		string p = HeroPathFor(appid);
		if (!File.Exists(p))
		{
			return null;
		}
		return p;
	}

	public Task<string?> EnsureHeroAsync(long appid, string? remoteUrl, CancellationToken ct = default(CancellationToken))
	{
		string path = HeroPathFor(appid);
		if (File.Exists(path))
		{
			return Task.FromResult<string?>(path);
		}
		return _inFlight.GetOrAdd(-appid, async delegate
		{
			_ = 6;
			try
			{
				if (!string.IsNullOrWhiteSpace(remoteUrl))
				{
					string sanitizedUrl = SteamCdnUrl.Sanitize(remoteUrl) ?? remoteUrl;
					try
					{
						byte[] bytes = await _http.GetByteArrayAsync(sanitizedUrl, ct);
						if (bytes.Length >= 512 && IsValidImage(bytes) && !IsHeaderCapsulePlaceholder(bytes))
						{
							await _ioGate.WaitAsync(ct);
							try
							{
								Directory.CreateDirectory(HeroesDir);
								await File.WriteAllBytesAsync(path, bytes, ct);
								return path;
							}
							finally
							{
								_ioGate.Release();
							}
						}
					}
					catch
					{
					}
				}
				string? fallbackHeroUrl = await ResolveStoreBrowseHeroUrlAsync(appid, ct);
				if (!string.IsNullOrWhiteSpace(fallbackHeroUrl))
				{
					try
					{
						byte[] bytes = await _http.GetByteArrayAsync(fallbackHeroUrl, ct);
						if (bytes.Length >= 512 && IsValidImage(bytes) && !IsHeaderCapsulePlaceholder(bytes))
						{
							await _ioGate.WaitAsync(ct);
							try
							{
								Directory.CreateDirectory(HeroesDir);
								await File.WriteAllBytesAsync(path, bytes, ct);
								return path;
							}
							finally
							{
								_ioGate.Release();
							}
						}
					}
					catch
					{
					}
				}
				return (string?)null;
			}
			catch
			{
				return (string?)null;
			}
			finally
			{
				_inFlight.TryRemove(-appid, out _);
			}
		});
	}

	private async Task<string?> ResolveStoreBrowseHeroUrlAsync(long appid, CancellationToken ct)
	{
		_ = 2;
		try
		{
			string jsonStr = JsonSerializer.Serialize(new
			{
				ids = new[]
				{
					new { appid }
				},
				context = new
				{
					language = "english",
					country_code = "US"
				},
				data_request = new
				{
					include_assets = true
				}
			});
			string url = "https://api.steampowered.com/IStoreBrowseService/GetItems/v1/?input_json=" + Uri.EscapeDataString(jsonStr);
			using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, url);
			req.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
			using HttpResponseMessage resp = await _http.SendAsync(req, ct);
			if (!resp.IsSuccessStatusCode)
			{
				return null;
			}
			using Stream stream = await resp.Content.ReadAsStreamAsync(ct);
			using JsonDocument doc = await JsonDocument.ParseAsync(stream, default(JsonDocumentOptions), ct);
			string? heroRel;
			if (doc.RootElement.TryGetProperty("response", out var r) && r.TryGetProperty("store_items", out var items) && items.ValueKind == JsonValueKind.Array && items.GetArrayLength() > 0 && items[0].TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Object)
			{
				heroRel = null;
				if (assets.TryGetProperty("library_hero", out var heroProp))
				{
					string? h = heroProp.GetString();
					if (h != null && h.Length > 0)
					{
						heroRel = h;
						goto IL_0381;
					}
				}
				if (assets.TryGetProperty("library_hero_2x", out var h2x))
				{
					string? h2 = h2x.GetString();
					if (h2 != null && h2.Length > 0)
					{
						heroRel = h2;
						goto IL_0381;
					}
				}
				if (assets.TryGetProperty("hero_capsule", out var hc))
				{
					string? hcStr = hc.GetString();
					if (hcStr != null && hcStr.Length > 0)
					{
						heroRel = hcStr;
						goto IL_0381;
					}
				}
				if (assets.TryGetProperty("main_capsule_2x", out var mc2))
				{
					string? mc2Str = mc2.GetString();
					if (mc2Str != null && mc2Str.Length > 0)
					{
						heroRel = mc2Str;
						goto IL_0381;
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
				goto IL_0381;
			}
			goto end_IL_0226;
			IL_03e9:
			object obj;
			string rel = ((string)obj).Replace("${FILENAME}", heroRel).Split('?')[0];
			return "https://shared.akamai.steamstatic.com/store_item_assets/" + rel;
			IL_0381:
			if (heroRel != null)
			{
				if (assets.TryGetProperty("asset_url_format", out var fmtProp))
				{
					string? fStr = fmtProp.GetString();
					if (fStr != null && fStr.Length > 0)
					{
						obj = fStr;
						goto IL_03e9;
					}
				}
				obj = $"steam/apps/{appid}/${{FILENAME}}";
				goto IL_03e9;
			}
			end_IL_0226:;
		}
		catch
		{
		}
		return null;
	}

	private static string PathFor(long appid)
	{
		return Path.Combine(CoversDir, $"{appid}.jpg");
	}

	private static bool IsJpeg(byte[] b)
	{
		if (b.Length >= 3 && b[0] == byte.MaxValue && b[1] == 216)
		{
			return b[2] == byte.MaxValue;
		}
		return false;
	}

	public string? GetLocalPath(long appid)
	{
		string p = PathFor(appid);
		if (!File.Exists(p))
		{
			return null;
		}
		try
		{
			if (new FileInfo(p).Length == 9816 && IsHeaderCapsulePlaceholder(File.ReadAllBytes(p)))
			{
				File.Delete(p);
				return null;
			}
		}
		catch
		{
		}
		return p;
	}

	public bool IsKnownMissing(long appid)
	{
		return _noCover.ContainsKey(appid);
	}

	private static bool IsValidImage(byte[] b)
	{
		if (b.Length >= 8)
		{
			if (!IsJpeg(b) && (b[0] != 137 || b[1] != 80 || b[2] != 78 || b[3] != 71))
			{
				if (b[0] == 82 && b[1] == 73 && b[2] == 70)
				{
					return b[3] == 70;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	public void MarkMissing(long appid)
	{
		_noCover[appid] = 0;
	}

	public Task<string?> EnsureAsync(long appid, string? remoteUrl, CancellationToken ct = default(CancellationToken))
	{
		string path = PathFor(appid);
		if (File.Exists(path))
		{
			return Task.FromResult<string?>(path);
		}
		if (IsKnownMissing(appid))
		{
			return Task.FromResult<string?>(null);
		}
		return _inFlight.GetOrAdd(appid, (long _) => DownloadAsync(appid, path, remoteUrl, ct));
	}

	private async Task<string?> DownloadAsync(long appid, string path, string? remoteUrl, CancellationToken ct)
	{
		_ = 9;
		try
		{
			if (!string.IsNullOrWhiteSpace(remoteUrl))
			{
				string sanitizedUrl = SteamCdnUrl.Sanitize(remoteUrl) ?? remoteUrl;
				try
				{
					byte[] bytes = await _http.GetByteArrayAsync(sanitizedUrl, ct);
					if (bytes.Length >= 512 && IsValidImage(bytes) && !IsHeaderCapsulePlaceholder(bytes))
					{
						await _ioGate.WaitAsync(ct);
						try
						{
							Directory.CreateDirectory(CoversDir);
							await File.WriteAllBytesAsync(path, bytes, ct);
							return path;
						}
						finally
						{
							_ioGate.Release();
						}
					}
				}
				catch
				{
				}
			}
			if (appid > 0)
			{
				string capsuleUrl = $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appid}/capsule_616x353.jpg";
				try
				{
					byte[] bytes = await _http.GetByteArrayAsync(capsuleUrl, ct);
					if (bytes.Length >= 512 && IsValidImage(bytes) && !IsHeaderCapsulePlaceholder(bytes))
					{
						await _ioGate.WaitAsync(ct);
						try
						{
							Directory.CreateDirectory(CoversDir);
							await File.WriteAllBytesAsync(path, bytes, ct);
							return path;
						}
						finally
						{
							_ioGate.Release();
						}
					}
				}
				catch
				{
				}
			}
			string? fallbackUrl = await ResolveFallbackCoverUrlAsync(appid, ct);
			if (!string.IsNullOrWhiteSpace(fallbackUrl))
			{
				try
				{
					byte[] bytes = await _http.GetByteArrayAsync(fallbackUrl, ct);
					if (bytes.Length >= 512 && IsValidImage(bytes))
					{
						await _ioGate.WaitAsync(ct);
						try
						{
							Directory.CreateDirectory(CoversDir);
							await File.WriteAllBytesAsync(path, bytes, ct);
							return path;
						}
						finally
						{
							_ioGate.Release();
						}
					}
				}
				catch
				{
				}
			}
			return null;
		}
		catch
		{
			return null;
		}
		finally
		{
			_inFlight.TryRemove(appid, out _);
		}
	}

	private async Task<string?> ResolveFallbackCoverUrlAsync(long appid, CancellationToken ct)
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
			if (doc.RootElement.TryGetProperty("header_image", out var imgProp))
			{
				string? imgUrl = imgProp.GetString();
				if (imgUrl != null && imgUrl.Length > 0)
				{
					return imgUrl;
				}
			}
		}
		catch
		{
		}
		return null;
	}
}
