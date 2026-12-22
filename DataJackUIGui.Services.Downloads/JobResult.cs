namespace DataJackUIGui.Services.Downloads;

public sealed record JobResult(bool Ok, string? Message, string? InstalledPath = null);
