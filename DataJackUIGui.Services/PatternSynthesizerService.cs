using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace DataJackUIGui.Services;

public static class PatternSynthesizerService
{
	private static readonly Dictionary<string, byte[]> s_knownTargets = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase)
	{
		["ConfigStoreGetBinary"] = ParsePattern("40 53 55 56 57 48 83 EC 38 48 63 FA 49 8B E9"),
		["CheckAppOwnership"] = ParsePattern("48 8B C4 89 50 10 48 89 48 08 55 53"),
		["GetPackageInfo"] = ParsePattern("48 89 5C 24 18 89 54 24 10 55 56 57 48 83 EC 20 44 8B 49 20"),
		["MarkLicenseAsChanged"] = ParsePattern("48 89 5C 24 20 89 54 24 10 55 56 57 48 83 EC 20"),
		["ProcessPendingLicenseUpdates"] = ParsePattern("41 56 41 57 48 83 EC 38"),
		["CUtlMemoryGrow"] = ParsePattern("48 89 5C 24 10 57 48 83 EC 30 8B FA 48 8B D9 8B 51 08 8B 49 10 8D 04 39")
	};

	public static Dictionary<string, List<string>> SynthesizeAllPatterns(string dllPath)
	{
		Dictionary<string, List<string>> results = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
		if (!File.Exists(dllPath))
		{
			return results;
		}
		byte[] bytes = File.ReadAllBytes(dllPath);
		ReadOnlySpan<byte> span = bytes;
		foreach (KeyValuePair<string, byte[]> s_knownTarget in s_knownTargets)
		{
			s_knownTarget.Deconstruct(out var key, out var value);
			string name = key;
			byte[] target = value;
			int offset = span.IndexOf(target);
			if (offset >= 0)
			{
				List<string> candidates = new List<string>();
				int len = Math.Min(Math.Max(16, target.Length), bytes.Length - offset);
				ReadOnlySpan<byte> span2 = span.Slice(offset, len);
				string exact = ToHexString(span2);
				string wildcard = ToWildcardString(span2);
				candidates.Add(exact);
				if (exact != wildcard)
				{
					candidates.Add(wildcard);
				}
				results[name] = candidates;
			}
		}
		return results;
	}

	public static bool UpdateOtaRepository(string otaRepoJsonPath, string steamClientDllPath)
	{
		try
		{
			Dictionary<string, List<string>> synthesized = SynthesizeAllPatterns(steamClientDllPath);
			if (synthesized.Count == 0)
			{
				return false;
			}
			Dictionary<string, object> rootObj = new Dictionary<string, object>();
			rootObj["version"] = 1;
			rootObj["updated_at"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
			Dictionary<string, Dictionary<string, List<string>>> patternsDict = new Dictionary<string, Dictionary<string, List<string>>>();
			Dictionary<string, List<string>> steamClientDict = new Dictionary<string, List<string>>();
			Dictionary<string, List<string>> steamuiDict = new Dictionary<string, List<string>> { ["ShouldShowAppInLibrary"] = new List<string> { "40 53 48 83 EC 20 48 8B 01 48 8B D9 FF 10 3D D6 0C 09 00" } };
			foreach (KeyValuePair<string, List<string>> kv in synthesized)
			{
				steamClientDict[kv.Key] = kv.Value;
			}
			patternsDict["steamui"] = steamuiDict;
			patternsDict["steamclient64"] = steamClientDict;
			rootObj["patterns"] = patternsDict;
			JsonSerializerOptions options = new JsonSerializerOptions
			{
				WriteIndented = true
			};
			string updatedJson = JsonSerializer.Serialize(rootObj, options);
			File.WriteAllText(otaRepoJsonPath, updatedJson);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static byte[] ParsePattern(string pat)
	{
		string[] parts = pat.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		byte[] result = new byte[parts.Length];
		for (int i = 0; i < parts.Length; i++)
		{
			result[i] = Convert.ToByte(parts[i], 16);
		}
		return result;
	}

	private static string ToHexString(ReadOnlySpan<byte> span)
	{
		StringBuilder sb = new StringBuilder(span.Length * 3);
		for (int i = 0; i < span.Length; i++)
		{
			if (i > 0)
			{
				sb.Append(' ');
			}
			sb.Append(span[i].ToString("X2"));
		}
		return sb.ToString();
	}

	private static string ToWildcardString(ReadOnlySpan<byte> span)
	{
		StringBuilder sb = new StringBuilder(span.Length * 3);
		for (int i = 0; i < span.Length; i++)
		{
			if (i > 0)
			{
				sb.Append(' ');
			}
			if (i > 0 && span[i - 1] == 236 && i >= 2 && span[i - 2] == 131)
			{
				sb.Append("??");
			}
			else if (i > 0 && span[i - 1] == 36 && i >= 2 && span[i - 2] == 92)
			{
				sb.Append("??");
			}
			else if (i > 0 && span[i - 1] == 80 && i >= 2 && span[i - 2] == 137)
			{
				sb.Append("??");
			}
			else
			{
				sb.Append(span[i].ToString("X2"));
			}
		}
		return sb.ToString();
	}
}
