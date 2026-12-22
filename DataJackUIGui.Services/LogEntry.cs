namespace DataJackUIGui.Services;

public sealed record LogEntry(string Timestamp, LogSource Source, LogLevel Level, string Message)
{
	public string SourceLabel => Source switch
	{
		LogSource.IceBreaker => "IceBreaker", 
		LogSource.JackIn => "Jack-in", 
		_ => "DataJackUI", 
	};

	public string SourceColor => Source switch
	{
		LogSource.IceBreaker => "#38bdf8", 
		LogSource.JackIn => "#34d399", 
		_ => "#a78bfa", 
	};

	public string LevelLabel => Level switch
	{
		LogLevel.Error => "ERR", 
		LogLevel.Warning => "WRN", 
		LogLevel.Debug => "DBG", 
		_ => "INF", 
	};

	public string LevelColor => Level switch
	{
		LogLevel.Error => "#f87171", 
		LogLevel.Warning => "#fbbf24", 
		LogLevel.Debug => "#94a3b8", 
		_ => "#e2e8f0", 
	};
}
