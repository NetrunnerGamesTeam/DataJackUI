namespace DataJackUIGui.Services;

public record CloudSyncResult(bool Success, string Message, int FilesTransferred = 0, string? Output = null);
