using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DataJackUIGui.Services;

public static class LuaEditor
{
	private const string CommentPrefix = "^(?<indent>\\s*)(?<comment>--\\s*)?";

	private static Regex PinLine(long depotId)
	{
		return new Regex("^(?<indent>\\s*)(?<comment>--\\s*)?(?<body>setManifestid\\s*\\(\\s*" + depotId + "\\s*[,)])", RegexOptions.IgnoreCase);
	}

	private static Regex AddAppIdLine(long depotId)
	{
		return new Regex("^(?<indent>\\s*)(?<comment>--\\s*)?(?<body>addappid\\s*\\(\\s*" + depotId + "\\s*[,)])", RegexOptions.IgnoreCase);
	}

	public static string SetDepotLocked(string lua, long depotId, bool locked)
	{
		return Rewrite(lua, PinLine(depotId), locked);
	}

	private static Regex ManifestLine(long depotId)
	{
		return new Regex("^(?<indent>\\s*)(?<comment>--\\s*)?setManifestid\\s*\\(\\s*" + depotId + "\\s*[,)][^)]*\\)(?<tail>.*)$", RegexOptions.IgnoreCase);
	}

	public static string SetDepotManifest(string lua, long depotId, string manifestId)
	{
		if (string.IsNullOrWhiteSpace(manifestId))
		{
			return lua;
		}
		manifestId = manifestId.Trim('"', ' ');
		string[] lines = lua.Split('\n');
		Regex pinRegex = ManifestLine(depotId);
		bool foundPin = false;
		for (int i = 0; i < lines.Length; i++)
		{
			Match m = pinRegex.Match(lines[i]);
			if (m.Success)
			{
				foundPin = true;
				string indent = m.Groups["indent"].Value;
				string tail = m.Groups["tail"].Value;
				lines[i] = $"{indent}setManifestid({depotId}, \"{manifestId}\"){tail}";
			}
		}
		if (foundPin)
		{
			return string.Join('\n', lines);
		}
		List<string> list = new List<string>(lines);
		Regex addAppIdRegex = AddAppIdLine(depotId);
		int insertIndex = -1;
		string matchedIndent = "";
		for (int j = 0; j < list.Count; j++)
		{
			Match m2 = addAppIdRegex.Match(list[j]);
			if (m2.Success)
			{
				insertIndex = j + 1;
				matchedIndent = m2.Groups["indent"].Value;
			}
		}
		string cr = (lua.Contains("\r\n") ? "\r" : "");
		if (insertIndex >= 0)
		{
			list.Insert(insertIndex, $"{matchedIndent}setManifestid({depotId}, \"{manifestId}\"){cr}");
		}
		else
		{
			if (list.Count > 0)
			{
				if (string.IsNullOrWhiteSpace(list[list.Count - 1]))
				{
					list.Insert(list.Count - 1, $"setManifestid({depotId}, \"{manifestId}\"){cr}");
					goto IL_02b8;
				}
			}
			list.Add($"setManifestid({depotId}, \"{manifestId}\"){cr}");
		}
		goto IL_02b8;
		IL_02b8:
		return string.Join('\n', list);
	}

	public static string SetDepotEnabled(string lua, long depotId, bool enabled)
	{
		return Rewrite(lua, AddAppIdLine(depotId), enabled);
	}

	private static string Rewrite(string lua, Regex line, bool active)
	{
		string[] lines = lua.Split('\n');
		for (int i = 0; i < lines.Length; i++)
		{
			Match m = line.Match(lines[i]);
			if (m.Success && m.Groups["comment"].Success != !active)
			{
				int num = i;
				string text2;
				if (!active)
				{
					string value = m.Groups["indent"].Value;
					string text = lines[i];
					int length = m.Groups["indent"].Length;
					text2 = value + "--" + text.Substring(length, text.Length - length);
				}
				else
				{
					string value2 = m.Groups["indent"].Value;
					string text = lines[i];
					int length = m.Groups["comment"].Index + m.Groups["comment"].Length;
					text2 = value2 + text.Substring(length, text.Length - length);
				}
				lines[num] = text2;
			}
		}
		return string.Join('\n', lines);
	}
}
