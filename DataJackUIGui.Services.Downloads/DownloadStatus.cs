namespace DataJackUIGui.Services.Downloads;

public enum DownloadStatus
{
	Queued,
	Downloading,
	AwaitingConfirmation,
	Installing,
	Paused,
	Verifying,
	Completed,
	Failed,
	Cancelled
}
