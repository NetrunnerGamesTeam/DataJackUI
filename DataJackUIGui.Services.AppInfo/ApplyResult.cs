namespace DataJackUIGui.Services.AppInfo;

public sealed record ApplyResult(bool Ok, string? Error = null, bool SteamWasRunning = false);
