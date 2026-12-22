using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;

namespace DataJackUIGui.Services.GameData;

public static class SteamAccount
{
	private const ulong SteamId64Base = 76561197960265728uL;
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex UserBlock()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__UserBlock_3.Instance;
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex Pair()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__Pair_4.Instance;
	}

	public static uint? Current(string? steamPath)
	{
		if (steamPath == null)
		{
			return null;
		}
		try
		{
			string fullRoot = Path.GetFullPath(steamPath);
			string path = Path.GetFullPath(Path.Combine(fullRoot, "config", "loginusers.vdf"));
			if (!path.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			return File.Exists(path) ? FromLoginUsers(File.ReadAllText(path)) : ((uint?)null);
		}
		catch
		{
			return null;
		}
	}

	public static uint? FromLoginUsers(string vdf)
	{
		ulong? num = null;
		long num2 = long.MinValue;
		foreach (Match item in UserBlock().Matches(vdf))
		{
			ulong num3 = ulong.Parse(item.Groups[1].Value);
			Dictionary<string, string> dictionary = Pair().Matches(item.Groups[2].Value).ToDictionary<Match, string, string>((Match p) => p.Groups[1].Value, (Match p) => p.Groups[2].Value, StringComparer.OrdinalIgnoreCase);
			if (dictionary.GetValueOrDefault("MostRecent") == "1")
			{
				return ToAccountId(num3);
			}
			long result;
			long num4 = (long.TryParse(dictionary.GetValueOrDefault("timestamp"), out result) ? result : 0);
			if (num4 > num2)
			{
				num2 = num4;
				num = num3;
			}
		}
		if (num.HasValue)
		{
			return ToAccountId(num.Value);
		}
		return null;
	}

	private static uint? ToAccountId(ulong steamId64)
	{
		if (steamId64 <= 76561197960265728L)
		{
			return null;
		}
		return (uint)(steamId64 - 76561197960265728L);
	}
}
