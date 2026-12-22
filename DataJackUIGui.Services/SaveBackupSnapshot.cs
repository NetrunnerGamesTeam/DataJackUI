using System;

namespace DataJackUIGui.Services;

public record SaveBackupSnapshot(string SnapshotId, long AppId, string GameName, DateTime Timestamp, string DirectoryPath, string SourcePath, int FileCount, long TotalSizeBytes, string? Note, bool IsSafetyBackup)
{
	public string FormattedSize => CloudSavesService.FormatBytes(TotalSizeBytes);

	public string FormattedDate => Timestamp.ToLocalTime().ToString("g");
}
