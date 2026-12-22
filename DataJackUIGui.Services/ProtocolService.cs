using System;
using System.IO;
using System.Web;
using Microsoft.Win32;

namespace DataJackUIGui.Services;

public static class ProtocolService
{
	private const string ProtocolName = "datajackui";

	private static readonly string PendingFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "protocol_url.tmp");

	public static void Register()
	{
		try
		{
			string exePath = Environment.ProcessPath ?? "";
			using RegistryKey key = Registry.CurrentUser.CreateSubKey("Software\\Classes\\datajackui\\shell\\open\\command");
			key.SetValue("", "\"" + exePath + "\" \"%1\"");
			using RegistryKey protoKey = Registry.CurrentUser.CreateSubKey("Software\\Classes\\datajackui");
			protoKey.SetValue("", "URL:DataJackUI Protocol");
			protoKey.SetValue("URL Protocol", "");
		}
		catch
		{
		}
	}

	public static (string? Action, long? AppId, bool Silent, string? Code) Parse(string url)
	{
		if (string.IsNullOrWhiteSpace(url))
		{
			return (Action: null, AppId: null, Silent: false, Code: null);
		}
		Uri uri;
		try
		{
			uri = new Uri(url);
		}
		catch
		{
			return (Action: null, AppId: null, Silent: false, Code: null);
		}
		if (!uri.Scheme.Equals("datajackui", StringComparison.OrdinalIgnoreCase))
		{
			return (Action: null, AppId: null, Silent: false, Code: null);
		}
		string action = uri.Authority.ToLowerInvariant();
		if ((action == "oauth" || action == "auth") ? true : false)
		{
			string? code = HttpUtility.ParseQueryString(uri.Query).Get("code");
			return (Action: action, AppId: null, Silent: false, Code: code);
		}
		bool flag;
		switch (action)
		{
		case "game":
		case "install":
		case "manage":
		case "fix":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			return (Action: null, AppId: null, Silent: false, Code: null);
		}
		string id = uri.AbsolutePath.TrimStart('/');
		bool silent = false;
		if (action == "install" && id.StartsWith("silent/", StringComparison.OrdinalIgnoreCase))
		{
			silent = true;
			string text = id;
			int length = "silent/".Length;
			id = text.Substring(length, text.Length - length);
		}
		if (!long.TryParse(id, out var appId))
		{
			return (Action: null, AppId: null, Silent: false, Code: null);
		}
		return (Action: action, AppId: appId, Silent: silent, Code: null);
	}

	public static void WritePending(string url)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(PendingFile)!);
			File.WriteAllText(PendingFile, url);
		}
		catch
		{
		}
	}

	public static string? TryReadPending()
	{
		try
		{
			if (File.Exists(PendingFile))
			{
				string url = File.ReadAllText(PendingFile).Trim();
				File.Delete(PendingFile);
				return string.IsNullOrEmpty(url) ? null : url;
			}
		}
		catch
		{
		}
		return null;
	}
}
