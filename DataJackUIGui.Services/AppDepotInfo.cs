using System.Collections.Generic;

namespace DataJackUIGui.Services;

public record AppDepotInfo(long AppId, IReadOnlyList<ContentDepot> Depots, IReadOnlyList<long> DlcIds, IReadOnlyList<string> LaunchExes, string? PublicBuildId = null, string? CommunityIconUrl = null);
