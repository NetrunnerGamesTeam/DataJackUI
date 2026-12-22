using System;

namespace DataJackUIGui.Services;

public record GameSaveTarget(long AppId, string GameName, string SavePath, SaveLocationType LocationType, int FileCount, long TotalSizeBytes, DateTime? LastModified, int SnapshotCount, DateTime? LastBackupDate)
{
	public bool HasSnapshots => SnapshotCount > 0;

	public string FormattedSize => CloudSavesService.FormatBytes(TotalSizeBytes);

	public string LocationDisplay => LocationType switch
	{
		SaveLocationType.SteamUserData => "Steam UserData", 
		SaveLocationType.Documents => "Documents / My Games", 
		SaveLocationType.SavedGames => "Saved Games", 
		SaveLocationType.AppDataLocal => "Local AppData", 
		SaveLocationType.AppDataRoaming => "Roaming AppData", 
		SaveLocationType.InstallDir => "Game Directory", 
		SaveLocationType.Custom => "Custom Location", 
		_ => "Local Storage", 
	};
}
