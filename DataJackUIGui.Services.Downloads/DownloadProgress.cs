namespace DataJackUIGui.Services.Downloads;

public readonly record struct DownloadProgress(long BytesRead, long? TotalBytes)
{
	public double? Fraction
	{
		get
		{
			long? totalBytes = TotalBytes;
			if (!totalBytes.HasValue || totalBytes.GetValueOrDefault() <= 0)
			{
				return null;
			}
			return (double)BytesRead / (double)TotalBytes!.Value;
		}
	}
}
