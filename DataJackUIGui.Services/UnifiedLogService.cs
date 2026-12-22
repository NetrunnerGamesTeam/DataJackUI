using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

namespace DataJackUIGui.Services;

public sealed class UnifiedLogService
{
	private const int MaxEntries = 2000;

	private static readonly object _sync = new object();

	private static UnifiedLogService? _instance;

	public ObservableCollection<LogEntry> Entries { get; } = new ObservableCollection<LogEntry>();

	public event Action? EntriesChanged;

	public UnifiedLogService()
	{
		_instance = this;
		LoadTail(PluginLog.FilePath, 200);
	}

	public static void PublishFromPluginLog(string rawMessage)
	{
		_instance?.AddRaw(rawMessage);
	}

	public void Add(LogSource source, LogLevel level, string message)
	{
		LogEntry entry = new LogEntry(DateTime.Now.ToString("HH:mm:ss.fff"), source, level, message);
		AppendEntry(entry);
	}

	public void AddRaw(string rawMessage)
	{
		if (!string.IsNullOrWhiteSpace(rawMessage))
		{
			LogSource source = DetectSource(rawMessage);
			LogLevel level = DetectLevel(rawMessage);
			AppendEntry(new LogEntry(DateTime.Now.ToString("HH:mm:ss.fff"), source, level, rawMessage.Trim()));
		}
	}

	public void Clear()
	{
		Dispatcher? disp = Application.Current?.Dispatcher;
		if (disp != null && !disp.CheckAccess())
		{
			disp.BeginInvoke(new Action(DoClear));
		}
		else
		{
			DoClear();
		}
		void DoClear()
		{
			lock (_sync)
			{
				Entries.Clear();
			}
			this.EntriesChanged?.Invoke();
		}
	}

	private void AppendEntry(LogEntry entry)
	{
		Dispatcher? disp = Application.Current?.Dispatcher;
		if (disp != null && !disp.CheckAccess())
		{
			disp.BeginInvoke(new Action(DoAppend));
		}
		else
		{
			DoAppend();
		}
		void DoAppend()
		{
			lock (_sync)
			{
				Entries.Add(entry);
				while (Entries.Count > 2000)
				{
					Entries.RemoveAt(0);
				}
			}
			this.EntriesChanged?.Invoke();
		}
	}

	private void LoadTail(string path, int maxLines)
	{
		try
		{
			if (!File.Exists(path))
			{
				return;
			}
			foreach (string line in File.ReadLines(path).TakeLast(maxLines))
			{
				if (string.IsNullOrWhiteSpace(line))
				{
					continue;
				}
				string ts = DateTime.Now.ToString("HH:mm:ss.fff");
				string msg = line;
				if (line.StartsWith('['))
				{
					int close = line.IndexOf(']');
					if (close > 1 && close < 20)
					{
						ts = line.Substring(1, close - 1);
						string text = line;
						int num = close + 1;
						msg = text.Substring(num, text.Length - num).TrimStart();
					}
				}
				Entries.Add(new LogEntry(ts, DetectSource(msg), DetectLevel(msg), msg));
			}
		}
		catch
		{
		}
	}

	private static LogSource DetectSource(string msg)
	{
		if (msg.Contains("IceBreaker", StringComparison.OrdinalIgnoreCase) || msg.Contains("IPC", StringComparison.OrdinalIgnoreCase))
		{
			return LogSource.IceBreaker;
		}
		if (msg.Contains("Jack-in", StringComparison.OrdinalIgnoreCase) || msg.Contains("Millennium", StringComparison.OrdinalIgnoreCase) || msg.Contains("CEF", StringComparison.OrdinalIgnoreCase) || msg.Contains("Workshop", StringComparison.OrdinalIgnoreCase))
		{
			return LogSource.JackIn;
		}
		return LogSource.DataJackUI;
	}

	private static LogLevel DetectLevel(string msg)
	{
		if (msg.Contains("error", StringComparison.OrdinalIgnoreCase) || msg.Contains("fail", StringComparison.OrdinalIgnoreCase) || msg.Contains("exception", StringComparison.OrdinalIgnoreCase))
		{
			return LogLevel.Error;
		}
		if (msg.Contains("warn", StringComparison.OrdinalIgnoreCase) || msg.Contains("timeout", StringComparison.OrdinalIgnoreCase))
		{
			return LogLevel.Warning;
		}
		if (msg.Contains("debug", StringComparison.OrdinalIgnoreCase))
		{
			return LogLevel.Debug;
		}
		return LogLevel.Info;
	}
}
