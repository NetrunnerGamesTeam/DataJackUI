using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using DataJackUIGui.Services;
using DataJackUIGui.Services.GameData;

namespace DataJackUIGui;

public static class Program
{
	private const string ShowWindowEventName = "DataJackUIGui.ShowWindow";

	internal static EventWaitHandle? ShowWindowSignal;

	private const string EnableTrayLockEventName = "DataJackUIGui.EnableTrayLock";

	internal static EventWaitHandle? EnableTrayLockSignal;

	private const string RecheckUpdatesEventName = "DataJackUIGui.RecheckUpdates";

	internal static EventWaitHandle? RecheckUpdatesSignal;

	internal static string? StartupUrl;

	internal static bool StartMinimized;

	internal static bool SessionTrayLock;

	private static readonly string[] SupportedLanguages = new string[1] { "en" };

	private static void SignalEvent(string name)
	{
		try
		{
			if (EventWaitHandle.TryOpenExisting(name, out EventWaitHandle? evt))
			{
				evt.Set();
				evt.Dispose();
			}
		}
		catch
		{
		}
	}

	[STAThread]
	public static void Main(string[] args)
	{
		if (args != null && args.Length != 0 && args[0].Equals("--stats-helper", StringComparison.OrdinalIgnoreCase))
		{
			if (args.Length == 2 && long.TryParse(args[1], out var appId))
			{
				Environment.ExitCode = StatsHelper.Run(appId);
				return;
			}
			Console.Out.WriteLine(JsonSerializer.Serialize(new StatsHelperResponse(Ok: false, "Invalid --stats-helper arguments.")));
			Environment.ExitCode = 1;
			return;
		}
		ApplyUiCulture();
		ProtocolService.Register();
		string? protocolUrl = null;
		bool startMinimized = false;
		bool trayLocked = false;
		bool force = false;
		bool isRestarted = false;
		if (args != null && args.Length > 0)
		{
			foreach (string arg in args)
			{
				if (arg.StartsWith("datajackui://", StringComparison.OrdinalIgnoreCase))
				{
					protocolUrl = arg;
					continue;
				}
				if (arg.Equals("--minimized", StringComparison.OrdinalIgnoreCase))
				{
					startMinimized = true;
					continue;
				}
				if (arg.Equals("--tray-locked", StringComparison.OrdinalIgnoreCase))
				{
					trayLocked = true;
					continue;
				}
				if (arg.Equals("--synthesize-patterns", StringComparison.OrdinalIgnoreCase))
				{
					HandleSynthesizePatterns();
					return;
				}
				if (arg.Equals("--force", StringComparison.OrdinalIgnoreCase) || arg.Equals("-f", StringComparison.OrdinalIgnoreCase))
				{
					force = true;
				}
				else if (arg.Equals("--restarted", StringComparison.OrdinalIgnoreCase) || arg.StartsWith("--veloapp", StringComparison.OrdinalIgnoreCase))
				{
					isRestarted = true;
				}
			}
		}
		if (force)
		{
			try
			{
				int currentPid = Environment.ProcessId;
				Process[] processesByName = Process.GetProcessesByName("DataJackUI");
				foreach (Process proc in processesByName)
				{
					if (proc.Id != currentPid)
					{
						proc.Kill();
						proc.WaitForExit(2000);
					}
				}
			}
			catch
			{
			}
		}
		Mutex? single = null;
		bool isFirst = false;
		try
		{
			single = new Mutex(initiallyOwned: true, "DataJackUIGui.SingleInstance", out isFirst);
			if (!isFirst && isRestarted)
			{
				isFirst = single.WaitOne(TimeSpan.FromSeconds(5.0));
			}
		}
		catch (AbandonedMutexException)
		{
			isFirst = true;
		}
		using (single)
		{
			if (!isFirst)
			{
				if (protocolUrl != null)
				{
					ProtocolService.WritePending(protocolUrl);
				}
				if (!startMinimized)
				{
					SignalEvent("DataJackUIGui.ShowWindow");
				}
				if (trayLocked)
				{
					SignalEvent("DataJackUIGui.EnableTrayLock");
					SignalEvent("DataJackUIGui.RecheckUpdates");
				}
			}
			else
			{
				StartupUrl = protocolUrl;
				StartMinimized = startMinimized;
				SessionTrayLock = trayLocked;
				ShowWindowSignal = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, "DataJackUIGui.ShowWindow");
				EnableTrayLockSignal = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, "DataJackUIGui.EnableTrayLock");
				RecheckUpdatesSignal = new EventWaitHandle(initialState: false, EventResetMode.AutoReset, "DataJackUIGui.RecheckUpdates");
				App app = new App();
				app.InitializeComponent();
				app.Run();
				ShowWindowSignal.Dispose();
				EnableTrayLockSignal.Dispose();
				RecheckUpdatesSignal.Dispose();
			}
		}
	}

	private static void ApplyUiCulture()
	{
		try
		{
			CultureInfo culture = (CultureInfo.DefaultThreadCurrentCulture = (CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo(ResolveLanguageTag())));
			Thread.CurrentThread.CurrentUICulture = culture;
			Thread.CurrentThread.CurrentCulture = culture;
			FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));
		}
		catch
		{
		}
	}

	private static string ResolveLanguageTag()
	{
		string? saved = ReadSavedLanguage();
		if (saved != null && IsSupported(saved))
		{
			return saved;
		}
		return MatchOsLanguage(CultureInfo.InstalledUICulture);
	}

	internal static string MatchOsLanguage(CultureInfo os)
	{
		if (IsSupported(os.Name))
		{
			return os.Name;
		}
		string two = os.TwoLetterISOLanguageName;
		bool flag;
		if (two == "zh")
		{
			string text;
			if (os.Name.IndexOf("Hant", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				text = "zh-Hant";
			}
			else
			{
				string text2;
				if (os.Name.IndexOf("Hans", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					text2 = "zh-Hans";
				}
				else
				{
					switch (os.Name)
					{
					case "zh-TW":
					case "zh-HK":
					case "zh-MO":
						flag = true;
						break;
					default:
						flag = false;
						break;
					}
					text2 = (flag ? "zh-Hant" : "zh-Hans");
				}
				text = text2;
			}
			string candidate = text;
			if (IsSupported(candidate))
			{
				return candidate;
			}
		}
		if (two == "pt" && IsSupported("pt-PT"))
		{
			return "pt-PT";
		}
		if (two == "es")
		{
			string candidate2 = (IsLatinAmericanSpanish(os.Name) ? "es-419" : "es");
			if (IsSupported(candidate2))
			{
				return candidate2;
			}
		}
		switch (two)
		{
		case "nb":
		case "nn":
		case "no":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag && IsSupported("nb"))
		{
			return "nb";
		}
		if (IsSupported(two))
		{
			return two;
		}
		return "en";
	}

	private static bool IsLatinAmericanSpanish(string name)
	{
		if (name.StartsWith("es-", StringComparison.OrdinalIgnoreCase))
		{
			return !name.Equals("es-ES", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	private static bool IsSupported(string tag)
	{
		return SupportedLanguages.Contains<string>(tag, StringComparer.OrdinalIgnoreCase);
	}

	private static string? ReadSavedLanguage()
	{
		try
		{
			string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "settings.json");
			if (!File.Exists(path))
			{
				return null;
			}
			using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
			if (doc.RootElement.TryGetProperty("Language", out var el) && el.ValueKind == JsonValueKind.String)
			{
				string? v = el.GetString();
				return string.IsNullOrWhiteSpace(v) ? null : v;
			}
		}
		catch
		{
		}
		return null;
	}

	private static void HandleSynthesizePatterns()
	{
		string steamClientDll = "C:\\Program Files (x86)\\Steam\\steamclient64.dll";
		string otaJson = "C:\\Users\\Flynn\\Projects\\OTA\\icebreaker_patterns.json";
		Console.WriteLine("[PatternSynthesizer] Inspecting: " + steamClientDll);
		if (!File.Exists(steamClientDll))
		{
			Console.WriteLine("[PatternSynthesizer] Error: steamclient64.dll not found.");
			return;
		}
		foreach (KeyValuePair<string, List<string>> kv in PatternSynthesizerService.SynthesizeAllPatterns(steamClientDll))
		{
			Console.WriteLine("  * " + kv.Key + ":");
			foreach (string pat in kv.Value)
			{
				Console.WriteLine("      \"" + pat + "\"");
			}
		}
		if (File.Exists(otaJson))
		{
			Console.WriteLine(PatternSynthesizerService.UpdateOtaRepository(otaJson, steamClientDll) ? ("[PatternSynthesizer] Successfully updated " + otaJson) : "[PatternSynthesizer] Failed to update OTA json.");
		}
	}
}
