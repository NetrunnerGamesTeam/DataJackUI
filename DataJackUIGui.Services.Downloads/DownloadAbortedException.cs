using System;

namespace DataJackUIGui.Services.Downloads;

public sealed class DownloadAbortedException(string message, bool isCancellation = false) : Exception(message)
{
	public bool IsCancellation { get; } = isCancellation;
}
