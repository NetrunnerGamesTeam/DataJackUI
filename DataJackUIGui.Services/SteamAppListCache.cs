using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DataJackUIGui.Models;

namespace DataJackUIGui.Services;

public class SteamAppListCache
{
	private static readonly string[] GamelistUrls = new string[7] { "https://generator.ryuu.lol/gamelist", "https://generator.ryuu.lol/api/gamelist", "https://generator.ryuu.lol/api/games", "https://depotbox.lol/api/gamelist/games", "https://depotbox.lol/gamelist", "https://depotbox.lol/api/gamelist", "https://api.steampowered.com/ISteamApps/GetAppList/v2/" };

	private static readonly string CacheFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUI", "steam-applist.json");

	private static readonly TimeSpan MaxAge = TimeSpan.FromDays(14.0);

	private readonly HttpClient _http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(30.0)
	};

	private readonly ConcurrentDictionary<long, string> _names = new ConcurrentDictionary<long, string>();

	private Task? _loadTask;

	public string? GetName(long appid)
	{
		if (!_names.TryGetValue(appid, out string? n))
		{
			return null;
		}
		return n;
	}

	public void AddOrUpdate(long appId, string name)
	{
		if (appId > 0 && !string.IsNullOrWhiteSpace(name))
		{
			_names[appId] = name;
		}
	}

	public Task EnsureLoadedAsync()
	{
		return _loadTask ?? (_loadTask = LoadAsync());
	}

	public static string NormalizeForSearch(string s)
	{
		if (string.IsNullOrWhiteSpace(s))
		{
			return "";
		}
		StringBuilder sb = new StringBuilder(s.Length);
		foreach (char c in s)
		{
			if (char.IsLetterOrDigit(c))
			{
				sb.Append(char.ToLowerInvariant(c));
			}
			else if (char.IsWhiteSpace(c))
			{
				sb.Append(' ');
			}
		}
		return Regex.Replace(sb.ToString(), "\\s+", " ").Trim();
	}

	public List<SteamSearchResult> Search(string query, int maxResults = 12)
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return new List<SteamSearchResult>();
		}
		query = query.Trim();
		long targetAppId;
		bool isNumeric = long.TryParse(query, out targetAppId);
		string normQuery = NormalizeForSearch(query);
		List<(long, string, int, int)> matches = new List<(long, string, int, int)>();
		foreach (var (appId, name) in _names)
		{
			if (string.IsNullOrWhiteSpace(name))
			{
				continue;
			}
			int rank = -1;
			if (isNumeric && appId == targetAppId)
			{
				rank = 0;
			}
			else if (name.Equals(query, StringComparison.OrdinalIgnoreCase))
			{
				rank = 0;
			}
			else
			{
				string normName = NormalizeForSearch(name);
				if (normName.Length > 0 && normName.Equals(normQuery, StringComparison.OrdinalIgnoreCase))
				{
					rank = 0;
				}
				else if (name.StartsWith(query, StringComparison.OrdinalIgnoreCase) || (normQuery.Length > 0 && normName.StartsWith(normQuery, StringComparison.OrdinalIgnoreCase)))
				{
					rank = 1;
				}
				else if (name.Contains(query, StringComparison.OrdinalIgnoreCase) || (normQuery.Length > 0 && normName.Contains(normQuery, StringComparison.OrdinalIgnoreCase)))
				{
					rank = 2;
				}
			}
			if (rank >= 0)
			{
				matches.Add((appId, name, rank, name.Length));
			}
		}
		return (from m in matches
			orderby m.Item3, m.Item4
			select m).ThenBy<(long, string, int, int), string>(((long AppId, string Name, int Rank, int Length) m) => m.Name, StringComparer.OrdinalIgnoreCase).Take(maxResults).Select<(long, string, int, int), SteamSearchResult>(delegate((long AppId, string Name, int Rank, int Length) m)
		{
			SteamSearchResult steamSearchResult = new SteamSearchResult();
			(steamSearchResult.AppId, steamSearchResult.Name, _, _) = m;
			return steamSearchResult;
		})
			.ToList();
	}

	private async Task LoadAsync()
	{
		long key;
		string value;
		try
		{
			if (File.Exists(CacheFile) && DateTime.UtcNow - File.GetLastWriteTimeUtc(CacheFile) < MaxAge)
			{
				Dictionary<long, string>? map = JsonSerializer.Deserialize<Dictionary<long, string>>(await File.ReadAllTextAsync(CacheFile));
				if (map != null && map.Count > 0)
				{
					foreach (KeyValuePair<long, string> item in map)
					{
						item.Deconstruct(out key, out value);
						long k = key;
						string v = value;
						_names[k] = v;
					}
					return;
				}
			}
		}
		catch
		{
		}
		string[] gamelistUrls = GamelistUrls;
		foreach (string url in gamelistUrls)
		{
			if (await TryDownloadAsync(url))
			{
				await SaveAsync();
				return;
			}
		}
		try
		{
			if (!_names.IsEmpty || !File.Exists(CacheFile))
			{
				return;
			}
			Dictionary<long, string>? map2 = JsonSerializer.Deserialize<Dictionary<long, string>>(await File.ReadAllTextAsync(CacheFile));
			if (map2 == null)
			{
				return;
			}
			foreach (KeyValuePair<long, string> item2 in map2)
			{
				item2.Deconstruct(out key, out value);
				long k2 = key;
				string v2 = value;
				_names[k2] = v2;
			}
		}
		catch
		{
		}
	}

	private async Task<bool> TryDownloadAsync(string url)
	{
		_ = 2;
		try
		{
			bool result;
			await using (Stream stream = await _http.GetStreamAsync(url))
			{
				using JsonDocument doc = await JsonDocument.ParseAsync(stream);
				JsonElement root = doc.RootElement;
				result = ((root.ValueKind == JsonValueKind.Object) ? ((root.TryGetProperty("applist", out var al) && al.TryGetProperty("apps", out var apps)) ? ParseArray(apps) : (root.TryGetProperty("gamelist", out var gl) ? ParseArray(gl) : ((!root.TryGetProperty("games", out var gs)) ? ParseObjectMap(root) : ParseArray(gs)))) : ((root.ValueKind != JsonValueKind.Array) ? (!_names.IsEmpty) : ParseArray(root)));
			}
			return result;
		}
		catch
		{
			return false;
		}
	}

	private bool ParseObjectMap(JsonElement root)
	{
		foreach (JsonProperty prop in root.EnumerateObject())
		{
			if (!long.TryParse(prop.Name, out var id))
			{
				continue;
			}
			if (prop.Value.ValueKind == JsonValueKind.String)
			{
				string? val = prop.Value.GetString();
				if (val != null && !string.IsNullOrWhiteSpace(val))
				{
					_names[id] = val;
				}
			}
			else if (prop.Value.ValueKind == JsonValueKind.Object)
			{
				string? n = GetNameProperty(prop.Value);
				if (n != null && !string.IsNullOrWhiteSpace(n))
				{
					_names[id] = n;
				}
			}
		}
		return !_names.IsEmpty;
	}

	private bool ParseArray(JsonElement apps)
	{
		if (apps.ValueKind != JsonValueKind.Array)
		{
			return !_names.IsEmpty;
		}
		foreach (JsonElement item in apps.EnumerateArray())
		{
			if (item.ValueKind != JsonValueKind.Object)
			{
				continue;
			}
			long id = 0L;
			JsonElement p2;
			JsonElement p3;
			JsonElement p4;
			if (item.TryGetProperty("appid", out var p1))
			{
				id = GetLong(p1);
			}
			else if (item.TryGetProperty("appId", out p2))
			{
				id = GetLong(p2);
			}
			else if (item.TryGetProperty("app_id", out p3))
			{
				id = GetLong(p3);
			}
			else if (item.TryGetProperty("id", out p4))
			{
				id = GetLong(p4);
			}
			if (id > 0)
			{
				string? name = GetNameProperty(item);
				if (name != null && !string.IsNullOrWhiteSpace(name))
				{
					_names[id] = name;
				}
			}
		}
		return !_names.IsEmpty;
	}

	private static long GetLong(JsonElement el)
	{
		if (el.ValueKind == JsonValueKind.Number)
		{
			return el.GetInt64();
		}
		if (el.ValueKind == JsonValueKind.String && long.TryParse(el.GetString(), out var id))
		{
			return id;
		}
		return 0L;
	}

	private static string? GetNameProperty(JsonElement el)
	{
		if (el.TryGetProperty("name", out var n1))
		{
			return n1.GetString();
		}
		if (el.TryGetProperty("title", out var n2))
		{
			return n2.GetString();
		}
		if (el.TryGetProperty("game_name", out var n3))
		{
			return n3.GetString();
		}
		return null;
	}

	private async Task SaveAsync()
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(CacheFile)!);
			await File.WriteAllTextAsync(CacheFile, JsonSerializer.Serialize(_names));
		}
		catch
		{
		}
	}
}
