using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;

namespace DataJackUIGui.Services;

public class PluginInstallerService(SteamService steam, GithubProxy gh, CefInjectorService injector, UnlockerService unlocker)
{
	private sealed record LoaderSlot(string DllAsset, string RealName, string SystemSourceName)
	{
		public string SystemSourcePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), SystemSourceName);
	}

	private sealed class Manifest
	{
		public string? Tag { get; set; }

		public Dictionary<string, string>? DllShas { get; set; }

		public string? ZipSha { get; set; }

		public Dictionary<string, List<string>>? DisabledMillenniumEntries { get; set; }
	}

	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true
	};

	private const string PluginZipAsset = "plugin.zip";

	private static readonly LoaderSlot[] Slots = Array.Empty<LoaderSlot>();

	private static readonly string[] LegacyDllNames = new string[7] { "winmm.dll", "winmm_real.dll", "bcrypt.dll", "bcrypt_real.dll", "psapi.dll", "dbghelp.dll", "dbghelp_real.dll" };

	private const string CdpMarkerName = ".cef-enable-remote-debugging";

	private const string CdpMarkerJunctionTarget = "C:\\fuckass\\folder\\that\\shall\\never\\exist\\die\\millennium";

	private const int CdpPort = 8080;

	private static readonly HttpClient PortProbeHttp = new HttpClient
	{
		Timeout = TimeSpan.FromMilliseconds(800.0)
	};

	private const string DllUpdateDisabledMarker = ".datajackui-dll-update-disabled";

	private GithubRelease? _cachedLatest;

	private const string MillenniumPluginName = "datajackui";

	private const string MillenniumDisabledName = "datajackui.disabled-by-datajackui";

	private static readonly JsonSerializerOptions ConfigWriteOpts = new JsonSerializerOptions
	{
		WriteIndented = true,
		TypeInfoResolver = new DefaultJsonTypeInfoResolver()
	};

	private string? CdpMarkerPath
	{
		get
		{
			string? s = SteamDir;
			if (s == null)
			{
				return null;
			}
			return Path.Combine(s, ".cef-enable-remote-debugging");
		}
	}

	private static string FrontendDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "plugin");

	private static string DataJackUIJsPath => Path.Combine(FrontendDir, "public", "datajackui.js");

	private static string ManifestPath => Path.Combine(FrontendDir, "installed.json");

	private string? SteamDir => steam.EffectivePath;

	private IEnumerable<string> LegacyDllPaths
	{
		get
		{
			string? s = SteamDir;
			if (s == null)
			{
				return Enumerable.Empty<string>();
			}
			return LegacyDllNames.Select((string n) => Path.Combine(s, n));
		}
	}

	private bool DllUpdateDisabled
	{
		get
		{
			string? s = SteamDir;
			if (s != null)
			{
				return File.Exists(Path.Combine(s, ".datajackui-dll-update-disabled"));
			}
			return false;
		}
	}

	public bool MillenniumPresent
	{
		get
		{
			string? s = SteamDir;
			if (s != null)
			{
				return File.Exists(Path.Combine(s, "millennium", "lib", "millennium.dll"));
			}
			return false;
		}
	}

	public string ActiveLoaderFileName
	{
		get
		{
			if (unlocker.SelectedMode != UnlockerMode.IceBreaker)
			{
				return "OpenSteamTool.dll";
			}
			return "version.dll";
		}
	}

	private static bool IsReparsePoint(string path)
	{
		try
		{
			return (Directory.Exists(path) || File.Exists(path)) && File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
		}
		catch
		{
			return false;
		}
	}

	private static void CreateCdpMarkerJunction(string path)
	{
		if (IsReparsePoint(path))
		{
			return;
		}
		try
		{
			if (Directory.Exists(path))
			{
				Directory.Delete(path, recursive: true);
			}
			else if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
		using Process? p = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /j \"{path}\" \"{"C:\\fuckass\\folder\\that\\shall\\never\\exist\\die\\millennium"}\"")
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		});
		p?.WaitForExit(5000);
	}

	private static void RemoveCdpMarkerJunction(string path)
	{
		if (!Directory.Exists(path))
		{
			return;
		}
		using Process? p = Process.Start(new ProcessStartInfo("cmd.exe", "/c rmdir \"" + path + "\"")
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		});
		p?.WaitForExit(5000);
	}

	private static async Task<bool> IsPort8080BusyAsync()
	{
		bool result = default(bool);
		int num;
		try
		{
			using TcpListener listener = new TcpListener(IPAddress.Loopback, 8080);
			listener.Start();
			listener.Stop();
			result = false;
			return result;
		}
		catch (SocketException)
		{
			num = 1;
		}
		catch
		{
			return false;
		}
		if (num == 1)
		{
			try
			{
				return !(await PortProbeHttp.GetStringAsync($"http://127.0.0.1:{8080}/json")).TrimStart().StartsWith('[');
			}
			catch
			{
				return true;
			}
		}
		return result;
	}

	private string? SlotPath(LoaderSlot slot)
	{
		string? s = SteamDir;
		if (s == null)
		{
			return null;
		}
		return Path.Combine(s, slot.DllAsset);
	}

	private string? SlotRealPath(LoaderSlot slot)
	{
		string? s = SteamDir;
		if (s == null)
		{
			return null;
		}
		return Path.Combine(s, slot.RealName);
	}

	private static Manifest? ReadManifest()
	{
		try
		{
			return File.Exists(ManifestPath) ? JsonSerializer.Deserialize<Manifest>(File.ReadAllText(ManifestPath), JsonOpts) : null;
		}
		catch
		{
			return null;
		}
	}

	private static void WriteManifest(Manifest m)
	{
		Directory.CreateDirectory(FrontendDir);
		File.WriteAllText(ManifestPath, JsonSerializer.Serialize(m));
	}

	public async Task<GithubRelease?> FetchLatestAsync(bool force, CancellationToken ct = default(CancellationToken))
	{
		if (!force && _cachedLatest != null)
		{
			return _cachedLatest;
		}
		string url = "https://api.github.com/repos/NetrunnerGamesTeam/Jack-in/releases/latest";
		try
		{
			using HttpResponseMessage? res = await gh.SendAsync(url, ct);
			if (res == null || !res.IsSuccessStatusCode)
			{
				return null;
			}
			GithubRelease? rel = JsonSerializer.Deserialize<GithubRelease>(await res.Content.ReadAsStringAsync(ct), JsonOpts);
			if (rel != null)
			{
				_cachedLatest = rel;
			}
			return rel;
		}
		catch
		{
			return null;
		}
	}

	public bool IsInstalledLocally()
	{
		if (!File.Exists(DataJackUIJsPath))
		{
			return false;
		}
		string? s = SteamDir;
		if (s == null)
		{
			return false;
		}
		if (unlocker.SelectedMode == UnlockerMode.IceBreaker)
		{
			return File.Exists(Path.Combine(s, "version.dll"));
		}
		if (!File.Exists(Path.Combine(s, "OpenSteamTool.dll")) && !File.Exists(Path.Combine(s, "dwmapi.dll")))
		{
			return File.Exists(Path.Combine(s, "xinput1_4.dll"));
		}
		return true;
	}

	public async Task<PluginStatus> GetStatusAsync(bool force = false, CancellationToken ct = default(CancellationToken))
	{
		bool frontend = File.Exists(DataJackUIJsPath);
		UnlockerMode? mode = unlocker.SelectedMode;
		bool dllInstalled = false;
		string? s = SteamDir;
		if (s != null)
		{
			dllInstalled = ((mode == UnlockerMode.IceBreaker) ? File.Exists(Path.Combine(s, "version.dll")) : (File.Exists(Path.Combine(s, "OpenSteamTool.dll")) || File.Exists(Path.Combine(s, "dwmapi.dll")) || File.Exists(Path.Combine(s, "xinput1_4.dll"))));
		}
		dllInstalled = dllInstalled || File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "version.dll")) || File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "version.dll"));
		if (frontend || dllInstalled)
		{
			string? liveMarkerPath = CdpMarkerPath;
			if (liveMarkerPath != null)
			{
				CreateCdpMarkerJunction(liveMarkerPath);
			}
		}
		bool port8080Busy = await IsPort8080BusyAsync();
		Manifest? manifest = ReadManifest();
		GithubRelease? latest = await FetchLatestAsync(force, ct);
		if (latest == null)
		{
			return new PluginStatus(frontend, dllInstalled, DllMatches: true, manifest?.Tag, null, UpdateAvailable: false, MillenniumPresent, Offline: true, port8080Busy);
		}
		bool dllMatches = true;
		bool updateAvailable = frontend && manifest?.Tag != latest.TagName;
		return new PluginStatus(frontend, dllInstalled, dllMatches, manifest?.Tag, latest.TagName, updateAvailable, MillenniumPresent, Offline: false, port8080Busy);
	}

	public async Task<(bool ok, string? error)> InstallAsync(IProgress<double?>? progress, CancellationToken ct = default(CancellationToken))
	{
		if (SteamDir == null)
		{
			return (ok: false, error: Strings.Plugin_Err_SteamNotFound);
		}
		GithubRelease? latest = await FetchLatestAsync(force: true, ct);
		if (latest == null)
		{
			return (ok: false, error: Strings.Plugin_Err_GithubUnreachable);
		}
		GithubAsset? zipAsset = FindAsset(latest, "plugin.zip");
		if (zipAsset == null)
		{
			return (ok: false, error: string.Format(Strings.Plugin_Err_MissingAssets, latest.TagName, "plugin.zip", "plugin.zip"));
		}
		Dictionary<LoaderSlot, GithubAsset> slotAssets = new Dictionary<LoaderSlot, GithubAsset>();
		LoaderSlot[] slots = Slots;
		foreach (LoaderSlot slot in slots)
		{
			GithubAsset? asset = FindAsset(latest, slot.DllAsset);
			if (asset == null)
			{
				return (ok: false, error: string.Format(Strings.Plugin_Err_MissingAssets, latest.TagName, "plugin.zip", slot.DllAsset));
			}
			slotAssets[slot] = asset;
		}
		bool wasRunning = SteamService.IsSteamRunning();
		string tmp = Path.Combine(Path.GetTempPath(), "datajackui-plugin-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(tmp);
		Dictionary<string, List<string>>? disabledMillenniumEntries = null;
		try
		{
			bool flag;
			string? dlErr;
			string? zipSha;
			Dictionary<LoaderSlot, string>? slotShas;
			string? zipPath;
			(flag, dlErr, zipSha, slotShas, _, zipPath) = await DownloadAndVerifyAssetsAsync(tmp, latest, zipAsset, slotAssets, progress, ct);
			if (!flag)
			{
				return (ok: false, error: dlErr);
			}
			if (Directory.Exists(FrontendDir))
			{
				Directory.Delete(FrontendDir, recursive: true);
			}
			Directory.CreateDirectory(FrontendDir);
			ZipFile.ExtractToDirectory(zipPath!, FrontendDir!);
			NormalizeFrontendLayout();
			if (!File.Exists(DataJackUIJsPath))
			{
				return (ok: false, error: Strings.Plugin_Err_NoDataJackUIJs);
			}
			await injector.ReloadPluginFilesAsync();
			if (!IsInstalledLocally())
			{
				UnlockerMode mode = unlocker.SelectedMode.GetValueOrDefault();
				await unlocker.InstallAsync(mode, progress, ct);
			}
			string? markerPath = CdpMarkerPath;
			if (markerPath != null)
			{
				CreateCdpMarkerJunction(markerPath);
			}
			WriteManifest(new Manifest
			{
				Tag = latest.TagName,
				DllShas = slotShas!.ToDictionary((KeyValuePair<LoaderSlot, string> kv) => kv.Key.DllAsset!, (KeyValuePair<LoaderSlot, string> kv) => kv.Value!),
				ZipSha = zipSha,
				DisabledMillenniumEntries = disabledMillenniumEntries
			});
			if (wasRunning)
			{
				steam.RestartSteam();
			}
			return (ok: true, error: null);
		}
		catch (Exception ex)
		{
			return (ok: false, error: ex.Message);
		}
		finally
		{
			try
			{
				Directory.Delete(tmp, recursive: true);
			}
			catch
			{
			}
		}
	}

	private async Task<(bool ok, string? error, string? zipSha, Dictionary<LoaderSlot, string>? slotShas, Dictionary<LoaderSlot, string>? slotDlPaths, string? zipPath)> DownloadAndVerifyAssetsAsync(string tmp, GithubRelease latest, GithubAsset zipAsset, Dictionary<LoaderSlot, GithubAsset> slotAssets, IProgress<double?>? progress, CancellationToken ct)
	{
		string zipPath = Path.Combine(tmp, "plugin.zip");
		await gh.DownloadAsync(zipAsset.DownloadUrl, zipPath, progress, ct);
		Dictionary<LoaderSlot, string> slotDlPaths = new Dictionary<LoaderSlot, string>();
		LoaderSlot key;
		foreach (KeyValuePair<LoaderSlot, GithubAsset> slotAsset in slotAssets)
		{
			slotAsset.Deconstruct(out key, out var value);
			LoaderSlot slot = key;
			GithubAsset asset = value;
			string p = Path.Combine(tmp, slot.DllAsset);
			await gh.DownloadAsync(asset.DownloadUrl, p, progress, ct);
			slotDlPaths[slot] = p;
		}
		string zipSha = AssetHash.OfFile(zipPath);
		string? zd = AssetDigest(latest, "plugin.zip");
		if (zd != null && zipSha != zd)
		{
			return (ok: false, error: string.Format(Strings.Plugin_Err_VerifyFailed, "plugin.zip"), zipSha: null, slotShas: null, slotDlPaths: null, zipPath: null);
		}
		Dictionary<LoaderSlot, string> slotShas = new Dictionary<LoaderSlot, string>();
		foreach (KeyValuePair<LoaderSlot, string> item in slotDlPaths)
		{
			item.Deconstruct(out key, out var value2);
			LoaderSlot slot2 = key;
			string sha = (slotShas[slot2] = AssetHash.OfFile(value2));
			string? dd = AssetDigest(latest, slot2.DllAsset);
			if (dd != null && sha != dd)
			{
				return (ok: false, error: string.Format(Strings.Plugin_Err_VerifyFailed, slot2.DllAsset), zipSha: null, slotShas: null, slotDlPaths: null, zipPath: null);
			}
		}
		return (ok: true, error: null, zipSha: zipSha, slotShas: slotShas, slotDlPaths: slotDlPaths, zipPath: zipPath);
	}

	private async Task<Dictionary<string, List<string>>?> UpdateLoaderDllsAsync(string steamDir, Dictionary<LoaderSlot, string> slotDlPaths, CancellationToken ct)
	{
		bool wasRunning = Process.GetProcessesByName("steam").Length != 0;
		steam.StopSteam();
		await Task.Delay(1200, ct);
		LoaderSlot[] slots = Slots;
		foreach (LoaderSlot slot in slots)
		{
			File.Copy(slotDlPaths[slot], Path.Combine(steamDir, slot.DllAsset), overwrite: true);
			string? real = SlotRealPath(slot);
			if (real != null && File.Exists(slot.SystemSourcePath))
			{
				File.Copy(slot.SystemSourcePath, real, overwrite: true);
			}
		}
		foreach (string legacy in LegacyDllPaths)
		{
			if (File.Exists(legacy))
			{
				try
				{
					File.Delete(legacy);
				}
				catch
				{
				}
			}
		}
		Dictionary<string, List<string>>? disabledMillenniumEntries = null;
		if (MillenniumPresent)
		{
			RestoreMillenniumPluginFolder(steamDir);
			disabledMillenniumEntries = SetMillenniumDataJackUIEnabled(enable: false);
		}
		if (wasRunning)
		{
			steam.StartSteam();
		}
		return disabledMillenniumEntries;
	}

	public async Task<bool> AutoUpdateAsync(CancellationToken ct = default(CancellationToken))
	{
		_ = 1;
		try
		{
			if (!(await GetStatusAsync(force: true, ct)).UpdateAvailable)
			{
				return false;
			}
			return (await InstallAsync(null, ct)).Item1;
		}
		catch
		{
			return false;
		}
	}

	public Task<(bool ok, string? error)> UninstallAsync(CancellationToken ct = default(CancellationToken))
	{
		return Task.Run(async delegate
		{
			_ = 1;
			try
			{
				Manifest? manifest = ReadManifest();
				bool wasRunning = Process.GetProcessesByName("steam").Length != 0;
				steam.StopSteam();
				await Task.Delay(1200, ct);
				LoaderSlot[] slots = Slots;
				foreach (LoaderSlot slot in slots)
				{
					string? bp = SlotPath(slot);
					if (bp != null && File.Exists(bp))
					{
						File.Delete(bp);
					}
					string? br = SlotRealPath(slot);
					if (br != null && File.Exists(br))
					{
						File.Delete(br);
					}
				}
				foreach (string legacy in LegacyDllPaths)
				{
					if (File.Exists(legacy))
					{
						File.Delete(legacy);
					}
				}
				string? markerPath = CdpMarkerPath;
				if (markerPath != null)
				{
					RemoveCdpMarkerJunction(markerPath);
				}
				if (Directory.Exists(FrontendDir))
				{
					Directory.Delete(FrontendDir, recursive: true);
				}
				if (MillenniumPresent)
				{
					SetMillenniumDataJackUIEnabled(enable: true, manifest?.DisabledMillenniumEntries);
				}
				await injector.ReloadPluginFilesAsync();
				if (wasRunning)
				{
					steam.StartSteam();
				}
				return ((bool, string?))(true, null);
			}
			catch (Exception ex)
			{
				return (false, ex.Message);
			}
		}, ct);
	}

	private IEnumerable<string> MillenniumConfigPaths()
	{
		string? s = SteamDir;
		if (s != null)
		{
			yield return Path.Combine(s, "millennium", "config", "config.json");
			yield return Path.Combine(s, "millennium", "config.json");
			yield return Path.Combine(s, "ext", "config.json");
			string? env = Environment.GetEnvironmentVariable("MILLENNIUM__CONFIG_PATH");
			if (!string.IsNullOrWhiteSpace(env))
			{
				yield return Path.Combine(env, "config.json");
			}
		}
	}

	private static bool IsDataJackUIEntry(string entry)
	{
		string token = entry.Split(' ', 2)[0];
		if (!token.Equals("datajackui", StringComparison.OrdinalIgnoreCase))
		{
			return token.Equals("datajackui.disabled-by-datajackui", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static JsonArray? NestedEnabled(JsonObject root)
	{
		if (!(root["plugins"] is JsonObject p))
		{
			return null;
		}
		return p["enabledPlugins"] as JsonArray;
	}

	private static JsonArray? FlatEnabled(JsonObject root)
	{
		return root["plugins.enabledPlugins"] as JsonArray;
	}

	private Dictionary<string, List<string>> SetMillenniumDataJackUIEnabled(bool enable, IReadOnlyDictionary<string, List<string>>? restore = null)
	{
		Dictionary<string, List<string>> removedMap = new Dictionary<string, List<string>>();
		foreach (string path in MillenniumConfigPaths())
		{
			try
			{
				if (!File.Exists(path) || !(JsonNode.Parse(File.ReadAllText(path)) is JsonObject root))
				{
					continue;
				}
				bool changed = false;
				if (!enable)
				{
					bool c;
					List<string> removed = RemoveDataJackUIEntries(root, out c);
					if (removed.Count > 0)
					{
						removed.Reverse();
						removedMap[path] = removed;
						changed = c;
					}
				}
				else
				{
					changed = RestoreDataJackUIEntries(root, path, restore);
				}
				if (changed)
				{
					File.WriteAllText(path, root.ToJsonString(ConfigWriteOpts));
				}
			}
			catch
			{
			}
		}
		return removedMap;
	}

	private List<string> RemoveDataJackUIEntries(JsonObject root, out bool changed)
	{
		changed = false;
		List<string> removed = new List<string>();
		JsonArray? nested = NestedEnabled(root);
		if (nested != null)
		{
			for (int i = nested.Count - 1; i >= 0; i--)
			{
				string? v = nested[i]?.GetValue<string>();
				if (v != null && IsDataJackUIEntry(v))
				{
					removed.Add(v);
					nested.RemoveAt(i);
					changed = true;
				}
			}
		}
		JsonArray? flat = FlatEnabled(root);
		if (flat != null)
		{
			for (int i2 = flat.Count - 1; i2 >= 0; i2--)
			{
				string? v2 = flat[i2]?.GetValue<string>();
				if (v2 != null && IsDataJackUIEntry(v2))
				{
					flat.RemoveAt(i2);
					changed = true;
				}
			}
		}
		return removed;
	}

	private bool RestoreDataJackUIEntries(JsonObject root, string path, IReadOnlyDictionary<string, List<string>>? restore)
	{
		JsonArray? arr = NestedEnabled(root);
		if (arr != null && !arr.Any(delegate(JsonNode? n)
		{
			string? text = n?.GetValue<string>();
			return text != null && IsDataJackUIEntry(text);
		}))
		{
			List<string>? r;
			foreach (string e in (restore != null && restore.TryGetValue(path, out r) && r.Count > 0) ? r : new List<string> { "datajackui" })
			{
				arr.Add(e);
			}
			return true;
		}
		return false;
	}

	private static void RestoreMillenniumPluginFolder(string steamDir)
	{
		try
		{
			string path = Path.Combine(steamDir, "millennium", "plugins");
			string real = Path.Combine(path, "datajackui");
			string aside = Path.Combine(path, "datajackui.disabled-by-datajackui");
			if (Directory.Exists(aside))
			{
				if (Directory.Exists(real))
				{
					Directory.Delete(aside, recursive: true);
				}
				else
				{
					Directory.Move(aside, real);
				}
			}
		}
		catch
		{
		}
	}

	private static void NormalizeFrontendLayout()
	{
		if (Directory.Exists(Path.Combine(FrontendDir, "public")))
		{
			return;
		}
		string[] directories = Directory.GetDirectories(FrontendDir);
		foreach (string sub in directories)
		{
			if (!Directory.Exists(Path.Combine(sub, "public")))
			{
				continue;
			}
			string[] fileSystemEntries = Directory.GetFileSystemEntries(sub);
			foreach (string entry in fileSystemEntries)
			{
				string dest = Path.Combine(FrontendDir, Path.GetFileName(entry));
				if (Directory.Exists(entry))
				{
					Directory.Move(entry, dest);
				}
				else
				{
					File.Move(entry, dest, overwrite: true);
				}
			}
			try
			{
				Directory.Delete(sub, recursive: true);
				break;
			}
			catch
			{
				break;
			}
		}
	}

	private static string? AssetDigest(GithubRelease r, string name)
	{
		return AssetHash.ParseDigest(r.Assets.FirstOrDefault((GithubAsset a) => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Digest);
	}

	private static GithubAsset? FindAsset(GithubRelease r, string name)
	{
		return r.Assets.FirstOrDefault((GithubAsset a) => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
	}
}
