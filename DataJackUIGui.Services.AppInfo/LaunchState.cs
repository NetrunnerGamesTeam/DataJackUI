using System.Collections.Generic;

namespace DataJackUIGui.Services.AppInfo;

public sealed record LaunchState(int AppId, uint ChangeNumber, IReadOnlyList<LaunchOption> Current, string? InstallDir, bool IsModded);
