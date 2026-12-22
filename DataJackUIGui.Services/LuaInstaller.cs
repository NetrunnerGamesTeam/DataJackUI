using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using DataJackUIGui.Resources;

namespace DataJackUIGui.Services;

public class LuaInstaller(SteamService steam, SettingsService settings, CacheService cache, LuaVault vault)
{
	private bool AutoUpdate => settings.AutoUpdateApps;

	public event Action<long>? Installed;
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex BuildIdRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__BuildIdRegex_8.Instance;
	}

	public static string? BuildIdFromFileName(string path)
	{
		Match m = BuildIdRegex().Match(Path.GetFileNameWithoutExtension(path));
		if (!m.Success)
		{
			return null;
		}
		return m.Groups[1].Value;
	}

	private static bool KeepPinsFor(string? buildId, bool forceLocked)
	{
		if (!forceLocked)
		{
			return buildId != null;
		}
		return true;
	}

	private void CaptureInstalled(long appId, string installedPath, string? buildId, string? source)
	{
		try
		{
			if (!settings.IsAppUnlocked(appId))
			{
				if (buildId != null)
				{
					vault.Capture(appId, installedPath, "build", buildId, source);
				}
				else
				{
					vault.SyncDefaultFromLive(appId);
				}
			}
		}
		catch
		{
		}
	}

	private void RecordLoaded(long appId)
	{
		try
		{
			cache.SaveLoadedAppIds(cache.GetLoadedAppIds().Append(appId));
		}
		catch
		{
		}
		try
		{
			this.Installed?.Invoke(appId);
		}
		catch
		{
		}
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex SetManifestLineRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__SetManifestLineRegex_9.Instance;
	}

	private static string CommentOutManifestPins(string lua)
	{
		string[] lines = lua.Split('\n');
		for (int i = 0; i < lines.Length; i++)
		{
			if (!lines[i].TrimStart().StartsWith("--"))
			{
				lines[i] = SetManifestLineRegex().Replace(lines[i], "$1-- $2");
			}
		}
		return string.Join('\n', lines);
	}

	private void WriteLua(string sourceLuaPath, string dest, bool forceLocked = false, long? appId = null)
	{
		string lua = ((!AutoUpdate || forceLocked) ? File.ReadAllText(sourceLuaPath) : CommentOutManifestPins(File.ReadAllText(sourceLuaPath)));
		File.WriteAllText(dest, lua);
		StampNow(dest);
	}

	public string? ReadInstalledLua(long appId)
	{
		foreach (string luaSearchDir in steam.LuaSearchDirs)
		{
			string path = Path.Combine(luaSearchDir, $"{appId}.lua");
			if (File.Exists(path))
			{
				return path;
			}
		}
		return null;
	}

	public static void CleanStaleAppManifest(SteamService steam, long appId)
	{
		try
		{
			string? appsDir = steam.SteamAppsDir;
			if (appsDir == null)
			{
				return;
			}
			string acf = Path.Combine(appsDir, $"appmanifest_{appId}.acf");
			if (File.Exists(acf))
			{
				string text = File.ReadAllText(acf);
				bool num = text.Contains("\"InstalledDepots\"\r\n\t{\r\n\t}") || text.Contains("\"InstalledDepots\"\n\t{\n\t}") || text.Contains("\"InstalledDepots\"\r\n{\r\n}") || text.Contains("\"InstalledDepots\"\n{\n}");
				bool isUpdateFailed = text.Contains("\"UpdateResult\"\t\t\"6\"") || text.Contains("\"UpdateResult\" \"6\"");
				if (num || isUpdateFailed)
				{
					File.Delete(acf);
					PluginLog.Log($"LuaInstaller: deleted stale/empty appmanifest_{appId}.acf before install");
				}
			}
		}
		catch (Exception ex)
		{
			PluginLog.Log($"LuaInstaller: failed to check/clean appmanifest_{appId}.acf: {ex.Message}");
		}
	}

	public InstallResult InstallLua(string luaPath, long appId, bool forceLocked = false, string? source = null)
	{
		string? dir = steam.StPlugInDir;
		if (dir == null)
		{
			return InstallResult.Fail(Strings.Err_SteamNotFound);
		}
		try
		{
			Directory.CreateDirectory(dir);
			string dest = Path.Combine(dir, $"{appId}.lua");
			string? buildId = BuildIdFromFileName(luaPath);
			WriteLua(luaPath, dest, KeepPinsFor(buildId, forceLocked), appId);
			CaptureInstalled(appId, dest, buildId, source);
			RecordLoaded(appId);
			return new InstallResult(LuaInstalled: true, 0, Array.Empty<string>(), null);
		}
		catch (Exception ex)
		{
			return InstallResult.Fail(ex.Message);
		}
	}

	private static void StampNow(string path)
	{
		try
		{
			DateTime now = DateTime.Now;
			File.SetCreationTime(path, now);
			File.SetLastWriteTime(path, now);
		}
		catch
		{
		}
	}

	public static IEnumerable<(long AppId, string Path)> EnumerateInstalled(SteamService steam)
	{
		HashSet<long> seenAppIds = new HashSet<long>();
		foreach (string dir in steam.LuaSearchDirs)
		{
			if (!Directory.Exists(dir))
			{
				continue;
			}
			foreach (string path in Directory.EnumerateFiles(dir, "*.lua"))
			{
				if (long.TryParse(Path.GetFileNameWithoutExtension(path), out var appId) && seenAppIds.Add(appId))
				{
					yield return (AppId: appId, Path: path);
				}
			}
		}
	}

	public static IEnumerable<(long AppId, string Path)> EnumerateInstalled(string stPlugInDir)
	{
		if (!Directory.Exists(stPlugInDir))
		{
			yield break;
		}
		foreach (string path in Directory.EnumerateFiles(stPlugInDir, "*.lua"))
		{
			if (long.TryParse(Path.GetFileNameWithoutExtension(path), out var appId))
			{
				yield return (AppId: appId, Path: path);
			}
		}
	}

	public static bool IsInstallable(string path)
	{
		string ext = Path.GetExtension(path);
		if (!ext.Equals(".lua", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".manifest", StringComparison.OrdinalIgnoreCase))
		{
			return ext.Equals(".zip", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static long? AppIdFromFileName(string path)
	{
		Match m = Regex.Match(Path.GetFileNameWithoutExtension(path), "^\\s*(\\d+)");
		if (!m.Success || !long.TryParse(m.Groups[1].Value, out var id))
		{
			return null;
		}
		return id;
	}

	public static long? AppIdForZip(string zipPath)
	{
		long? num = AppIdFromFileName(zipPath);
		if (num.HasValue)
		{
			return num.GetValueOrDefault();
		}
		try
		{
			using ZipArchive archive = ZipFile.OpenRead(zipPath);
			foreach (ZipArchiveEntry entry in archive.Entries)
			{
				if (entry.Name.EndsWith(".lua", StringComparison.OrdinalIgnoreCase))
				{
					num = AppIdFromFileName(entry.Name);
					if (num.HasValue)
					{
						return num.GetValueOrDefault();
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public InstallResult InstallLuaFile(string luaPath, long appId, bool forceLocked = false, string? source = null)
	{
		return InstallLua(luaPath, appId, forceLocked, source);
	}

	public InstallResult InstallManifestFile(string manifestPath)
	{
		string? dir = steam.DepotCacheDir;
		if (dir == null)
		{
			return InstallResult.Fail(Strings.Err_SteamNotFound);
		}
		try
		{
			Directory.CreateDirectory(dir);
			string dest = Path.Combine(dir, Path.GetFileName(manifestPath));
			if (!File.Exists(dest))
			{
				File.Copy(manifestPath, dest, overwrite: false);
				try
				{
					File.SetAttributes(dest, FileAttributes.ReadOnly);
				}
				catch
				{
				}
				StampNow(dest);
			}
			return new InstallResult(LuaInstalled: false, 1, Array.Empty<string>(), null);
		}
		catch (Exception ex)
		{
			return InstallResult.Fail(ex.Message);
		}
	}

	public InstallResult InstallZip(string zipPath, long appId, bool forceLocked = false, string? source = null)
	{
		string? plugDir = steam.StPlugInDir;
		string? depotDir = steam.DepotCacheDir;
		if (plugDir == null || depotDir == null)
		{
			return InstallResult.Fail(Strings.Err_SteamNotFound);
		}
		ZipArchive archive;
		try
		{
			archive = ZipFile.OpenRead(zipPath);
		}
		catch (Exception ex)
		{
			return InstallResult.Fail(string.Format(Strings.Err_OpenDownloadFailed, ex.Message));
		}
		return InstallZipArchive(archive, plugDir, depotDir, appId, forceLocked, source);
	}

	public InstallResult InstallZipStream(Stream zipStream, long appId, bool forceLocked = false, string? source = null)
	{
		string? plugDir = steam.StPlugInDir;
		string? depotDir = steam.DepotCacheDir;
		if (plugDir == null || depotDir == null)
		{
			return InstallResult.Fail(Strings.Err_SteamNotFound);
		}
		ZipArchive archive;
		try
		{
			archive = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true);
		}
		catch (Exception ex)
		{
			return InstallResult.Fail(string.Format(Strings.Err_OpenDownloadFailed, ex.Message));
		}
		return InstallZipArchive(archive, plugDir, depotDir, appId, forceLocked, source);
	}

	private InstallResult InstallZipArchive(ZipArchive archive, string plugDir, string depotDir, long appId, bool forceLocked, string? source)
	{
		bool luaInstalled = false;
		int manifestCount = 0;
		List<string> failed = new List<string>();
		bool hasManifests = archive.Entries.Any((ZipArchiveEntry e) => e.Name.EndsWith(".manifest", StringComparison.OrdinalIgnoreCase) || e.FullName.EndsWith(".manifest", StringComparison.OrdinalIgnoreCase));
		using (archive)
		{
			CleanStaleAppManifest(steam, appId);
			try
			{
				Directory.CreateDirectory(plugDir);
			}
			catch
			{
			}
			try
			{
				Directory.CreateDirectory(depotDir);
			}
			catch
			{
			}
			foreach (ZipArchiveEntry entry in archive.Entries)
			{
				string rawName = (string.IsNullOrEmpty(entry.Name) ? Path.GetFileName(entry.FullName) : entry.Name);
				if (!string.IsNullOrEmpty(rawName))
				{
					bool isLua = rawName.EndsWith(".lua", StringComparison.OrdinalIgnoreCase);
					bool isManifest = rawName.EndsWith(".manifest", StringComparison.OrdinalIgnoreCase);
					if (isLua || isManifest)
					{
						ProcessZipEntry(entry, rawName, plugDir, depotDir, appId, forceLocked || hasManifests, source, isLua, isManifest, ref luaInstalled, ref manifestCount, failed);
					}
				}
			}
		}
		return new InstallResult(luaInstalled, manifestCount, failed, null);
	}

	private void ProcessZipEntry(ZipArchiveEntry entry, string rawName, string plugDir, string depotDir, long appId, bool forceLocked, string? source, bool isLua, bool isManifest, ref bool luaInstalled, ref int manifestCount, List<string> failed)
	{
		string dest = (isLua ? Path.Combine(plugDir, $"{appId}.lua") : Path.Combine(depotDir, rawName));
		if (isManifest && File.Exists(dest))
		{
			manifestCount++;
			return;
		}
		try
		{
			if (isLua)
			{
				using (Stream stream = entry.Open())
				{
					using StreamReader reader = new StreamReader(stream);
					string lua = reader.ReadToEnd();
					string? buildId = BuildIdFromFileName(rawName);
					if (AutoUpdate && !KeepPinsFor(buildId, forceLocked))
					{
						lua = CommentOutManifestPins(lua);
					}
					using (FileStream outStream = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
					{
						using StreamWriter writer = new StreamWriter(outStream, Encoding.UTF8);
						writer.Write(lua);
					}
					StampNow(dest);
					CaptureInstalled(appId, dest, buildId, source);
					luaInstalled = true;
					RecordLoaded(appId);
					PluginLog.Log("LuaInstaller: installed lua -> " + dest);
					return;
				}
			}
			using (Stream entryStream = entry.Open())
			{
				using FileStream outStream2 = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
				entryStream.CopyTo(outStream2);
			}
			try
			{
				File.SetAttributes(dest, FileAttributes.ReadOnly);
			}
			catch
			{
			}
			StampNow(dest);
			manifestCount++;
			PluginLog.Log($"LuaInstaller: installed manifest -> {dest} ({entry.Length} bytes)");
		}
		catch (Exception ex)
		{
			PluginLog.Log($"LuaInstaller: failed to extract {rawName} -> {dest}: {ex.Message}");
			failed.Add(rawName);
		}
	}
}
