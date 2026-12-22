using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;

namespace DataJackUIGui.Services;

public static class LuaFileParser
{
	private class ParserState
	{
		public List<long> Order { get; } = new List<long>();

		public Dictionary<long, string?> KeyById { get; } = new Dictionary<long, string?>();

		public Dictionary<long, string> CommentById { get; } = new Dictionary<long, string>();

		public Dictionary<long, string> Manifests { get; } = new Dictionary<long, string>();

		public Dictionary<long, long> Sizes { get; } = new Dictionary<long, long>();

		public Dictionary<long, string> CommentedManifests { get; } = new Dictionary<long, string>();

		public List<long> DisabledOrder { get; } = new List<long>();

		public Dictionary<long, string?> DisabledKeyById { get; } = new Dictionary<long, string?>();
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex AddAppIdRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__AddAppIdRegex_5.Instance;
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex SetManifestRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__SetManifestRegex_6.Instance;
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex CommentTailRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__CommentTailRegex_7.Instance;
	}

	private static string? CleanComment(string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return null;
		}
		string s = raw.Trim();
		if (s.Contains("setManifestid", StringComparison.OrdinalIgnoreCase) || s.Contains("addappid", StringComparison.OrdinalIgnoreCase) || s.Contains("addtoken", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		s = CommentTailRegex().Replace(s, "").Trim();
		if (!string.IsNullOrWhiteSpace(s))
		{
			return s;
		}
		return null;
	}

	public static LuaContents? Parse(string filePath, long appIdFromName)
	{
		try
		{
			string text = File.ReadAllText(filePath);
			ParserState state = new ParserState();
			string[] array = text.Split('\n');
			for (int i = 0; i < array.Length; i++)
			{
				ProcessLine(array[i], state);
			}
			List<LuaEntry> entries = state.Order.Select((long id) => new LuaEntry(id, state.KeyById[id], state.Manifests.TryGetValue(id, out string? value) ? value : null, state.CommentedManifests.TryGetValue(id, out string? value2) ? value2 : null, state.CommentById.TryGetValue(id, out string? value3) ? value3 : null)
			{
				SizeOnDisk = (state.Sizes.TryGetValue(id, out var value4) ? new long?(value4) : ((long?)null))
			}).ToList();
			List<LuaEntry> disabled = (from id in state.DisabledOrder
				where !state.KeyById.ContainsKey(id)
				select new LuaEntry(id, state.DisabledKeyById[id], state.Manifests.TryGetValue(id, out string? value) ? value : null, state.CommentedManifests.TryGetValue(id, out string? value2) ? value2 : null, state.CommentById.TryGetValue(id, out string? value3) ? value3 : null)
				{
					SizeOnDisk = (state.Sizes.TryGetValue(id, out var value4) ? new long?(value4) : ((long?)null))
				}).ToList();
			return new LuaContents((entries.Count > 0) ? entries[0].Id : appIdFromName, entries, state.Manifests, state.CommentedManifests, disabled);
		}
		catch
		{
			return null;
		}
	}

	private static void ProcessLine(string rawLine, ParserState state)
	{
		string line = rawLine.Trim();
		bool commented = line.StartsWith("--");
		Match pin = SetManifestRegex().Match(line);
		if (pin.Success && long.TryParse(pin.Groups[1].Value, out var depot))
		{
			(commented ? state.CommentedManifests : state.Manifests)[depot] = pin.Groups[2].Value;
			if (pin.Groups[3].Success && long.TryParse(pin.Groups[3].Value, out var sz) && sz > 0)
			{
				state.Sizes.TryAdd(depot, sz);
			}
		}
		Match m = AddAppIdRegex().Match(commented ? line.TrimStart('-', ' ') : line);
		if (m.Success && long.TryParse(m.Groups[1].Value, out var id))
		{
			string? key = ((m.Groups[2].Success && !string.IsNullOrEmpty(m.Groups[2].Value)) ? m.Groups[2].Value : null);
			string? comment = CleanComment(m.Groups[3].Success ? m.Groups[3].Value : null);
			if (comment != null && (!state.CommentById.TryGetValue(id, out string? prev) || comment.Length > prev.Length))
			{
				state.CommentById[id] = comment;
			}
			MergeEntry(state, id, key, commented);
		}
	}

	private static void MergeEntry(ParserState state, long id, string? key, bool commented)
	{
		if (commented)
		{
			if (state.DisabledKeyById.TryGetValue(id, out string? hadKey))
			{
				state.DisabledKeyById[id] = hadKey ?? key;
				return;
			}
			state.DisabledKeyById[id] = key;
			state.DisabledOrder.Add(id);
		}
		else if (state.KeyById.TryGetValue(id, out string? existing2))
		{
			state.KeyById[id] = existing2 ?? key;
		}
		else
		{
			state.KeyById[id] = key;
			state.Order.Add(id);
		}
	}

	public static LuaDiff Diff(LuaContents? oldLua, LuaContents newLua)
	{
		HashSet<long> oldIds = oldLua?.Entries.Select((LuaEntry e) => e.Id).ToHashSet() ?? new HashSet<long>();
		HashSet<long> newIds = newLua.Entries.Select((LuaEntry e) => e.Id).ToHashSet();
		List<LuaEntry> added = newLua.Entries.Where((LuaEntry e) => !oldIds.Contains(e.Id)).ToList();
		List<LuaEntry> removed = oldLua?.Entries.Where((LuaEntry e) => !newIds.Contains(e.Id)).ToList() ?? new List<LuaEntry>();
		return new LuaDiff(added, removed);
	}
}
