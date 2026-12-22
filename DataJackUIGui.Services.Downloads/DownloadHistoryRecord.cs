namespace DataJackUIGui.Services.Downloads;

public sealed record DownloadHistoryRecord(string Id, string Kind, long AppId, string Title, string SubTitle, long Bytes, string Status, string? Message, long CompletedAtMs, string? RevealPath = null);
