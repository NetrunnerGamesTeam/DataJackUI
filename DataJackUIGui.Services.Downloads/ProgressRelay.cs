using System;

namespace DataJackUIGui.Services.Downloads;

public sealed class ProgressRelay<T>(Action<T> onReport) : IProgress<T>
{
	public void Report(T value)
	{
		onReport(value);
	}
}
