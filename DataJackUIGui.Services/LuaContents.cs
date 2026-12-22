using System.Collections.Generic;
using System.Linq;

namespace DataJackUIGui.Services;

public record LuaContents(long BaseAppId, IReadOnlyList<LuaEntry> Entries, IReadOnlyDictionary<long, string> ActivePins, IReadOnlyDictionary<long, string> CommentedPins, IReadOnlyList<LuaEntry> DisabledEntries)
{
	public int DepotCount => Entries.Count((LuaEntry e) => e.HasKey);

	public int DlcCount => Entries.Count((LuaEntry e) => !e.HasKey && e.Id != BaseAppId);

	public bool HasActivePins => ActivePins.Count > 0;
}
