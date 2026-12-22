using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;

namespace DataJackUIGui.Services;

public class SteamLibraryService(SteamService steam)
{
	public record InstalledGame(long AppId, string Name, string InstallDir);
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex PathRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__PathRegex_10.Instance;
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex InstallDirRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__InstallDirRegex_11.Instance;
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex AppIdRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__AppIdRegex_12.Instance;
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex NameRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__NameRegex_13.Instance;
	}

	public string? GetInstallDir(long appId)
	{
		try
		{
			string? steamRoot = steam.EffectivePath;
			if (steamRoot == null)
			{
				return null;
			}
			foreach (string library in GetLibraryRoots(steamRoot))
			{
				string acf = Path.Combine(library, "steamapps", $"appmanifest_{appId}.acf");
				if (!File.Exists(acf))
				{
					continue;
				}
				Match m = InstallDirRegex().Match(File.ReadAllText(acf));
				if (m.Success)
				{
					string installDir = Unescape(m.Groups[1].Value);
					string full = Path.Combine(library, "steamapps", "common", installDir);
					if (Directory.Exists(full))
					{
						return full;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public IReadOnlyDictionary<long, string> GetInstalledDepots(long appId)
	{
		try
		{
			string? steamRoot = steam.EffectivePath;
			if (steamRoot == null)
			{
				return new Dictionary<long, string>();
			}
			foreach (string libraryRoot in GetLibraryRoots(steamRoot))
			{
				string acf = Path.Combine(libraryRoot, "steamapps", $"appmanifest_{appId}.acf");
				if (!File.Exists(acf))
				{
					continue;
				}
				Dictionary<long, string> result = new Dictionary<long, string>();
				Match match = Regex.Match(File.ReadAllText(acf), "\"InstalledDepots\"\\s*\\{([^}]+(?:\\{[^}]+\\}[^}]+)*)\\}", RegexOptions.IgnoreCase);
				if (match.Success)
				{
					foreach (Match m in Regex.Matches(match.Groups[1].Value, "\"(\\d+)\"\\s*\\{[^}]*\"manifest\"\\s*\"(\\d+)\"", RegexOptions.IgnoreCase))
					{
						if (long.TryParse(m.Groups[1].Value, out var depotId))
						{
							result[depotId] = m.Groups[2].Value;
						}
					}
				}
				return result;
			}
		}
		catch
		{
		}
		return new Dictionary<long, string>();
	}

	public IEnumerable<InstalledGame> EnumerateInstalled()
	{
		string? steamRoot = steam.EffectivePath;
		if (steamRoot == null)
		{
			yield break;
		}
		foreach (string library in GetLibraryRoots(steamRoot))
		{
			string steamapps = Path.Combine(library, "steamapps");
			string[] acfs;
			try
			{
				if (!Directory.Exists(steamapps))
				{
					continue;
				}
				acfs = Directory.GetFiles(steamapps, "appmanifest_*.acf");
				goto IL_00a2;
			}
			catch
			{
			}
			continue;
			IL_00a2:
			string[] array = acfs;
			for (int i = 0; i < array.Length; i++)
			{
				InstalledGame? game = ParseAcf(array[i], steamapps);
				if (game is not null)
				{
					yield return game;
				}
			}
		}
	}

	private static InstalledGame? ParseAcf(string acf, string steamapps)
	{
		try
		{
			string text = File.ReadAllText(acf);
			Match idm = AppIdRegex().Match(text);
			Match dirm = InstallDirRegex().Match(text);
			if (!idm.Success || !dirm.Success)
			{
				return null;
			}
			if (!long.TryParse(idm.Groups[1].Value, out var appId))
			{
				return null;
			}
			string full = Path.Combine(steamapps, "common", Unescape(dirm.Groups[1].Value));
			if (!Directory.Exists(full))
			{
				return null;
			}
			Match nm = NameRegex().Match(text);
			return new InstalledGame(appId, nm.Success ? nm.Groups[1].Value : appId.ToString(), full);
		}
		catch
		{
			return null;
		}
	}

	public IEnumerable<string> GetAllLibraryRoots()
	{
		string? steamRoot = steam.EffectivePath;
		if (steamRoot == null)
		{
			return Array.Empty<string>();
		}
		return GetLibraryRoots(steamRoot);
	}

	private static IEnumerable<string> GetLibraryRoots(string steamRoot)
	{
		yield return steamRoot;
		string vdf = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
		if (!File.Exists(vdf))
		{
			yield break;
		}
		string text;
		try
		{
			text = File.ReadAllText(vdf);
		}
		catch
		{
			yield break;
		}
		foreach (Match item in PathRegex().Matches(text))
		{
			string path = Unescape(item.Groups[1].Value);
			if (!string.Equals(path, steamRoot, StringComparison.OrdinalIgnoreCase) && Directory.Exists(path))
			{
				yield return path;
			}
		}
	}

	private static string Unescape(string s)
	{
		return s.Replace("\\\\", "\\");
	}
}
