using System;
using System.Globalization;

namespace DataJackUIGui.Services.Downloads;

public static class ByteFormat
{
	private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

	public static string Size(long bytes)
	{
		if (bytes < 0)
		{
			bytes = 0L;
		}
		double gb = (double)bytes / 1024.0 / 1024.0 / 1024.0;
		if (gb >= 1.0)
		{
			return gb.ToString("0.##", Inv) + " GB";
		}
		double mb = (double)bytes / 1024.0 / 1024.0;
		if (mb >= 1.0)
		{
			return mb.ToString("0.#", Inv) + " MB";
		}
		double kb = (double)bytes / 1024.0;
		if (kb >= 1.0)
		{
			return kb.ToString("0", Inv) + " KB";
		}
		return bytes.ToString("0", Inv) + " B";
	}

	public static string Rate(double bytesPerSecond)
	{
		if (double.IsNaN(bytesPerSecond) || bytesPerSecond <= 0.0)
		{
			return "";
		}
		return Size((long)bytesPerSecond) + "/s";
	}

	public static string Duration(TimeSpan t)
	{
		if (t <= TimeSpan.Zero || t.TotalDays >= 1.0)
		{
			return "";
		}
		if (!(t.TotalHours >= 1.0))
		{
			if (!(t.TotalMinutes >= 1.0))
			{
				return $"{Math.Max(1, (int)Math.Ceiling(t.TotalSeconds))}s";
			}
			return $"{(int)t.TotalMinutes}m {t.Seconds}s";
		}
		return $"{(int)t.TotalHours}h {t.Minutes}m";
	}
}
