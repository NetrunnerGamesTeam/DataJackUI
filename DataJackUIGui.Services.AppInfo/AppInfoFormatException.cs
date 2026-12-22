using System;

namespace DataJackUIGui.Services.AppInfo;

public class AppInfoFormatException : Exception
{
	public AppInfoFormatException(string message)
		: base(message)
	{
	}
}
