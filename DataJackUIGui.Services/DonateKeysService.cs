using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using System.Threading;
using System.Threading.Tasks;

namespace DataJackUIGui.Services;

public class DonateKeysService(SettingsService settings, SteamService steam, CacheService cache)
{
	private const string DonationUrl = "https://bots.netrunnergames.workers.dev/api/keys/donate";

	private readonly HttpClient _http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(15.0)
	};
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex AppIdRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__AppIdRegex_1.Instance;
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex KeyRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__KeyRegex_2.Instance;
	}

	public async Task SendPendingKeysIfEnabledAsync(CancellationToken ct = default(CancellationToken))
	{
		try
		{
			if (!settings.DonateKeys)
			{
				return;
			}
			string? root = steam.EffectivePath;
			if (root == null)
			{
				return;
			}
			string configPath = Path.Combine(root, "config", "config.vdf");
			if (!File.Exists(configPath))
			{
				return;
			}
			List<(string, string)> pairs = ExtractKeys(File.ReadAllText(configPath));
			if (pairs.Count == 0)
			{
				return;
			}
			HashSet<string> donated = new HashSet<string>(cache.GetDonatedAppIds());
			List<(string appid, string key)> fresh = pairs.Where<(string, string)>(((string appid, string key) p) => !donated.Contains(p.appid)).ToList();
			if (fresh.Count == 0)
			{
				return;
			}
			string payload = string.Join(",", fresh.Select(((string appid, string key) p) => p.appid + ":" + p.key));
			using HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, "https://bots.netrunnergames.workers.dev/api/keys/donate")
			{
				Content = new StringContent(payload, Encoding.UTF8, "text/plain")
			};
			req.Headers.TryAddWithoutValidation("User-Agent", "DataJackUI/2.0");
			if (!(await _http.SendAsync(req, ct)).IsSuccessStatusCode)
			{
				return;
			}
			HashSet<string> allDonated = new HashSet<string>(donated);
			foreach (var item in fresh)
			{
				string appid = item.appid;
				allDonated.Add(appid);
			}
			cache.SaveDonatedAppIds(allDonated);
		}
		catch
		{
		}
	}

	internal static List<(string appid, string key)> ExtractKeys(string content)
	{
		Dictionary<string, object> node = ParseVdf(content);
		List<(string, string)> result = new List<(string, string)>();
		Walk(node);
		return result;
		void Walk(Dictionary<string, object> dictionary)
		{
			foreach (var (k, obj2) in dictionary)
			{
				if (obj2 is Dictionary<string, object> child)
				{
					if (child.TryGetValue("DecryptionKey", out var dk) && dk is string key)
					{
						if (IsValidPair(k, key))
						{
							result.Add((k, key));
						}
					}
					else
					{
						Walk(child);
					}
				}
			}
		}
	}

	private static bool IsValidPair(string appid, string key)
	{
		if (AppIdRegex().IsMatch(appid))
		{
			return KeyRegex().IsMatch(key);
		}
		return false;
	}

	private static Dictionary<string, object> ParseVdf(string content)
	{
		Dictionary<string, object> root = new Dictionary<string, object>();
		Stack<Dictionary<string, object>> stack = new Stack<Dictionary<string, object>>();
		stack.Push(root);
		string? pendingKey = null;
		int pos = 0;
		int len = content.Length;
		while (pos < len)
		{
			char c = content[pos];
			if (IsComment(content, pos, len))
			{
				int nl = content.IndexOf('\n', pos);
				pos = ((nl < 0) ? len : (nl + 1));
				continue;
			}
			switch (c)
			{
			case '"':
				break;
			case '{':
				ParseObjectStart(stack, ref pendingKey);
				pos++;
				continue;
			case '}':
				if (stack.Count > 1)
				{
					stack.Pop();
				}
				pos++;
				continue;
			default:
				pos++;
				continue;
			}
			pos = ParseStringToken(content, pos, stack, ref pendingKey);
			if (pos >= 0)
			{
				continue;
			}
			break;
		}
		return root;
	}

	private static bool IsComment(string content, int pos, int len)
	{
		if (content[pos] == '/' && pos + 1 < len)
		{
			return content[pos + 1] == '/';
		}
		return false;
	}

	private static int ParseStringToken(string content, int pos, Stack<Dictionary<string, object>> stack, ref string? pendingKey)
	{
		int end = content.IndexOf('"', pos + 1);
		if (end < 0)
		{
			return -1;
		}
		int num = pos + 1;
		string token = content.Substring(num, end - num);
		if (pendingKey == null)
		{
			pendingKey = token;
		}
		else
		{
			stack.Peek()[pendingKey] = token;
			pendingKey = null;
		}
		return end + 1;
	}

	private static void ParseObjectStart(Stack<Dictionary<string, object>> stack, ref string? pendingKey)
	{
		if (pendingKey != null)
		{
			Dictionary<string, object> child = new Dictionary<string, object>();
			stack.Peek()[pendingKey] = child;
			stack.Push(child);
			pendingKey = null;
		}
	}
}
