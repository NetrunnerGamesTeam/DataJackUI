using System.Collections.Generic;

namespace DataJackUIGui.Models;

public record GameUpdateCheckResult(bool HasUpdate, bool RyuuHasNewManifests, IReadOnlyDictionary<long, string> OutdatedDepots, IReadOnlyDictionary<string, string> LatestSteamDepots, IReadOnlyList<string> RyuuDatabaseFiles, IReadOnlyList<RyuuDlcInfo> DlcInLua);
