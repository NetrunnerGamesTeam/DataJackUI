using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using System.Threading;
using System.Threading.Tasks;
using DataJackUIGui.Models;
using DataJackUIGui.Services.Downloads;
using Microsoft.Extensions.Logging;

namespace DataJackUIGui.Services;

public class DepotDownloaderService(AuthService auth, GithubProxy gh, SteamService steam, CacheService cache, ILogger<DepotDownloaderService> log, SettingsService? settings = null)
{
	private static readonly string ToolDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "depotdownloader");

	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true
	};

	private static readonly TimeSpan SilenceTimeout = TimeSpan.FromMinutes(10.0);

	private const int MaxChunkDownloads = 32;

	private readonly SemaphoreSlim _toolGate = new SemaphoreSlim(1, 1);

	private readonly SemaphoreSlim _runGate = new SemaphoreSlim(1, 1);

	private const string PreAllocatingPrefix = "Pre-allocating ";

	private static readonly TimeSpan ToolCheckInterval = TimeSpan.FromHours(6.0);

	private const string DownloaderMarkerDir = ".DepotDownloader";

	public bool CanFetchManifests => !auth.IsGuest;

	private string ExePath
	{
		get
		{
			if (!string.IsNullOrEmpty(settings?.ToolsPath) && Directory.Exists(settings.ToolsPath))
			{
				string custom = Path.Combine(settings.ToolsPath, "DepotDownloaderMod.exe");
				if (File.Exists(custom))
				{
					return custom;
				}
				string custom2 = Path.Combine(settings.ToolsPath, "DepotDownloader.exe");
				if (File.Exists(custom2))
				{
					return custom2;
				}
				string customSub = Path.Combine(settings.ToolsPath, "DepotDownloader", "DepotDownloaderMod.exe");
				if (File.Exists(customSub))
				{
					return customSub;
				}
			}
			string localAppTools = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools", "DepotDownloaderMod.exe");
			if (File.Exists(localAppTools))
			{
				return localAppTools;
			}
			string localAppTools2 = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools", "DepotDownloader.exe");
			if (File.Exists(localAppTools2))
			{
				return localAppTools2;
			}
			string localAppToolsSub = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools", "DepotDownloader", "DepotDownloaderMod.exe");
			if (File.Exists(localAppToolsSub))
			{
				return localAppToolsSub;
			}
			return Path.Combine(ToolDir, "DepotDownloaderMod.exe");
		}
	}

	private static DepotPhase? PhaseOf(string line)
	{
		if (line.StartsWith("Pre-allocating ", StringComparison.Ordinal))
		{
			return DepotPhase.PreAllocating;
		}
		if (line.StartsWith("Validating ", StringComparison.Ordinal))
		{
			return DepotPhase.Validating;
		}
		if (line.StartsWith("Downloading depot ", StringComparison.Ordinal) && line.EndsWith(" manifest", StringComparison.Ordinal))
		{
			return DepotPhase.Manifest;
		}
		if (line.StartsWith("Downloading depot ", StringComparison.Ordinal))
		{
			return DepotPhase.Downloading;
		}
		return null;
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex ProgressRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__ProgressRegex_0.Instance;
	}

	private static bool CheckedRecently(long lastMs)
	{
		if (lastMs > 0)
		{
			return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - lastMs < (long)ToolCheckInterval.TotalMilliseconds;
		}
		return false;
	}

	public async Task<string?> EnsureToolAsync(IProgress<DownloadProgress>? progress, CancellationToken ct = default(CancellationToken))
	{
		if (File.Exists(ExePath) && CheckedRecently(cache.DepotDownloaderCheckedAtMs))
		{
			return ExePath;
		}
		await _toolGate.WaitAsync(ct);
		bool have = false;
		try
		{
			have = File.Exists(ExePath);
			if (have && CheckedRecently(cache.DepotDownloaderCheckedAtMs))
			{
				return ExePath;
			}
			var (release, asset) = await FetchLatestReleaseAsync(ct);
			if (asset == null)
			{
				if (have)
				{
					RecordAttempt();
				}
				return have ? ExePath : null;
			}
			if (have && !string.IsNullOrEmpty(release!.TagName) && string.Equals(release.TagName, cache.DepotDownloaderVersion, StringComparison.Ordinal))
			{
				RecordAttempt();
				return ExePath;
			}
			if (!(await DownloadAndExtractToolAsync(asset, progress, ct)))
			{
				if (have)
				{
					RecordAttempt();
				}
				return have ? ExePath : null;
			}
			cache.DepotDownloaderVersion = release!.TagName;
			RecordAttempt();
			return ExePath;
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception exception)
		{
			log.LogDebug(exception, "Obtaining DepotDownloader failed");
			if (have)
			{
				RecordAttempt();
			}
			return have ? ExePath : null;
		}
		finally
		{
			_toolGate.Release();
		}
	}

	private void RecordAttempt()
	{
		cache.DepotDownloaderCheckedAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
	}

	private async Task<(GithubRelease? release, GithubAsset? asset)> FetchLatestReleaseAsync(CancellationToken ct)
	{
		string url = "https://api.github.com/repos/SteamAutoCracks/DepotDownloaderMod/releases/latest";
		using HttpResponseMessage? res = await gh.SendAsync(url, ct);
		if (res == null || !res.IsSuccessStatusCode)
		{
			log.LogDebug("DepotDownloader release lookup failed: {Status}", res?.StatusCode);
			return (release: null, asset: null);
		}
		GithubRelease? release = JsonSerializer.Deserialize<GithubRelease>(await res.Content.ReadAsStringAsync(ct), JsonOpts);
		GithubAsset? asset = release?.Assets.FirstOrDefault((GithubAsset a) => a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
		if (asset == null)
		{
			log.LogDebug("DepotDownloader release has no .zip asset");
		}
		return (release: release, asset: asset);
	}

	private async Task<bool> DownloadAndExtractToolAsync(GithubAsset asset, IProgress<DownloadProgress>? progress, CancellationToken ct)
	{
		Directory.CreateDirectory(ToolDir);
		string zipPath = Path.Combine(ToolDir, "depotdownloader.zip");
		ProgressRelay<double?>? sink = ((progress == null) ? null : new ProgressRelay<double?>(delegate(double? f)
		{
			progress.Report(new DownloadProgress((long)(f.GetValueOrDefault() * (double)asset.Size), (asset.Size > 0) ? new long?(asset.Size) : ((long?)null)));
		}));
		await gh.DownloadAsync(asset.DownloadUrl, zipPath, sink, ct);
		if (!AssetHash.Matches(zipPath, asset.Digest))
		{
			log.LogDebug("DepotDownloader asset digest mismatch; keeping the existing tool");
			try
			{
				File.Delete(zipPath);
			}
			catch
			{
			}
			return false;
		}
		ZipFile.ExtractToDirectory(zipPath, ToolDir, overwriteFiles: true);
		try
		{
			File.Delete(zipPath);
		}
		catch
		{
		}
		return File.Exists(ExePath);
	}

	public IReadOnlyDictionary<long, string> ResolveKeys(long appId)
	{
		Dictionary<long, string> keys = new Dictionary<long, string>();
		LoadKeysFromLua(appId, keys);
		LoadKeysFromVdf(keys);
		return keys;
	}

	private void LoadKeysFromLua(long appId, Dictionary<long, string> keys)
	{
		try
		{
			string? dir = steam.StPlugInDir;
			if (dir == null)
			{
				return;
			}
			string lua = Path.Combine(dir, $"{appId}.lua");
			if (!File.Exists(lua))
			{
				return;
			}
			LuaContents? parsed = LuaFileParser.Parse(lua, appId);
			if (parsed is null)
			{
				return;
			}
			foreach (LuaEntry e in parsed.Entries.Concat(parsed.DisabledEntries))
			{
				string? key = e.Key;
				if (key != null && key.Length > 0)
				{
					keys[e.Id] = key;
				}
			}
		}
		catch (Exception exception)
		{
			log.LogDebug(exception, "Reading depot keys from lua failed for {AppId}", appId);
		}
	}

	private void LoadKeysFromVdf(Dictionary<long, string> keys)
	{
		try
		{
			string? root = steam.EffectivePath;
			if (root == null)
			{
				return;
			}
			string vdf = Path.Combine(root, "config", "config.vdf");
			if (!File.Exists(vdf))
			{
				return;
			}
			foreach (var (depot, key) in DonateKeysService.ExtractKeys(File.ReadAllText(vdf)))
			{
				if (long.TryParse(depot, out var id) && !keys.ContainsKey(id))
				{
					keys[id] = key;
				}
			}
		}
		catch (Exception exception)
		{
			log.LogDebug(exception, "Reading depot keys from config.vdf failed");
		}
	}

	public string? ResolveManifestPath(long depotId, string manifestId)
	{
		string? path = CachedManifestPath(depotId, manifestId);
		if (path == null)
		{
			return null;
		}
		if (!ManifestFile.Matches(path, depotId, manifestId))
		{
			return null;
		}
		return path;
	}

	private string? CachedManifestPath(long depotId, string manifestId)
	{
		string name = $"{depotId}_{manifestId}.manifest";
		string? dir = steam.DepotCacheDir;
		if (dir == null)
		{
			return null;
		}
		string path = Path.Combine(dir, name);
		if (File.Exists(path))
		{
			return path;
		}
		string? legacyDir = steam.LegacyDepotCacheDir;
		if (legacyDir != null)
		{
			string legacy = Path.Combine(legacyDir, name);
			if (File.Exists(legacy))
			{
				return legacy;
			}
		}
		return path;
	}

	public bool DiscardCachedManifest(long depotId, string manifestId)
	{
		string? path = CachedManifestPath(depotId, manifestId);
		if (path == null)
		{
			return false;
		}
		try
		{
			if (!File.Exists(path))
			{
				return false;
			}
			File.Delete(path);
			log.LogDebug("Discarded unreadable cached manifest {Path}", path);
			return true;
		}
		catch (Exception exception)
		{
			log.LogDebug(exception, "Could not discard cached manifest {Path}", path);
			return false;
		}
	}

	public static long? FreeSpaceFor(string path)
	{
		try
		{
			string? root = Path.GetPathRoot(Path.GetFullPath(path));
			return (root == null) ? ((long?)null) : new long?(new DriveInfo(root).AvailableFreeSpace);
		}
		catch
		{
			return null;
		}
	}

	public static string DriveOf(string path)
	{
		try
		{
			return Path.GetPathRoot(Path.GetFullPath(path)) ?? "";
		}
		catch
		{
			return "";
		}
	}

	public static string WriteKeysFile(IReadOnlyDictionary<long, string> keys)
	{
		Directory.CreateDirectory(HttpFileDownloader.StagingFolder);
		string path = Path.Combine(HttpFileDownloader.StagingFolder, $"depotkeys_{Guid.NewGuid():N}.txt");
		StringBuilder sb = new StringBuilder();
		foreach (var (id, key) in keys)
		{
			sb.Append(id).Append(';').Append(key)
				.Append('\n');
		}
		File.WriteAllText(path, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		return path;
	}

	public async Task<DepotRunResult> RunAsync(long appId, DepotSelection sel, string keysFile, string outDir, bool validate, IProgress<double>? depotFraction, CancellationToken ct, IProgress<DepotPhase>? phase = null, IProgress<string>? createdFile = null)
	{
		return await Task.FromResult(new DepotRunResult(Ok: false, "Depot downloading is temporarily paused due to what steam caused, it may return in the future"));
	}

	private ProcessStartInfo BuildDepotDownloaderArgs(string exe, long appId, DepotSelection sel, string keysFile, string outDir, bool validate)
	{
		ProcessStartInfo psi = new ProcessStartInfo(exe)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			WorkingDirectory = ToolDir
		};
		ArgumentNullException.ThrowIfNull(sel.ManifestId, "sel.ManifestId");
		ArgumentNullException.ThrowIfNull(sel.ManifestPath, "sel.ManifestPath");
		string[] array = new string[14]
		{
			"-app",
			appId.ToString(),
			"-depot",
			sel.DepotId.ToString(),
			"-manifest",
			sel.ManifestId,
			"-depotkeys",
			keysFile,
			"-manifestfile",
			sel.ManifestPath,
			"-dir",
			outDir,
			"-max-downloads",
			32.ToString()
		};
		foreach (string a in array)
		{
			psi.ArgumentList.Add(a);
		}
		if (validate)
		{
			psi.ArgumentList.Add("-validate");
		}
		return psi;
	}

	private void ParseOutputLine(string data, ref DepotPhase? lastPhase, ref string? lastLine, IProgress<double>? depotFraction, IProgress<DepotPhase>? phase, IProgress<string>? createdFile)
	{
		Match m = ProgressRegex().Match(data);
		if (m.Success && double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pct))
		{
			if (lastPhase != DepotPhase.Downloading)
			{
				lastPhase = DepotPhase.Downloading;
				phase?.Report(DepotPhase.Downloading);
			}
			depotFraction?.Report(Math.Clamp(pct / 100.0, 0.0, 1.0));
			return;
		}
		string trimmed = data.Trim();
		if (createdFile != null && trimmed.StartsWith("Pre-allocating ", StringComparison.Ordinal))
		{
			string text = trimmed;
			int length = "Pre-allocating ".Length;
			string path = text.Substring(length, text.Length - length).Trim();
			if (path.Length > 0)
			{
				createdFile.Report(path);
			}
		}
		DepotPhase? depotPhase = PhaseOf(trimmed);
		if (depotPhase.HasValue)
		{
			DepotPhase p = depotPhase.GetValueOrDefault();
			if (p != lastPhase)
			{
				lastPhase = p;
				phase?.Report(p);
			}
		}
		string line = data.Trim();
		if (line.Length > 0 && !line.StartsWith("at ", StringComparison.Ordinal))
		{
			lastLine = line;
		}
	}

	public static bool HasDownloadedContent(string? dir)
	{
		if (!string.IsNullOrWhiteSpace(dir))
		{
			return Directory.Exists(Path.Combine(dir, ".DepotDownloader"));
		}
		return false;
	}

	public static bool TryDeleteCreatedFiles(string? dir, IReadOnlyCollection<string> createdFiles)
	{
		if (string.IsNullOrWhiteSpace(dir))
		{
			return false;
		}
		string root;
		try
		{
			root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir));
		}
		catch
		{
			return false;
		}
		bool allGone = true;
		HashSet<string> touched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string f in createdFiles)
		{
			try
			{
				string full = Path.GetFullPath(f, root);
				if (full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
				{
					if (File.Exists(full))
					{
						File.Delete(full);
					}
					string? parent = Path.GetDirectoryName(full);
					if (parent != null && parent.Length > 0)
					{
						touched.Add(parent);
					}
				}
			}
			catch
			{
				allGone = false;
			}
		}
		try
		{
			string marker = Path.Combine(root, ".DepotDownloader");
			if (Directory.Exists(marker))
			{
				Directory.Delete(marker, recursive: true);
			}
		}
		catch
		{
			allGone = false;
		}
		PruneEmptyDirectories(root, touched);
		return allGone;
	}

	private static void PruneEmptyDirectories(string root, HashSet<string> touched)
	{
		foreach (string item in touched.OrderByDescending((string d) => d.Length))
		{
			string dir = item;
			while (dir != null && dir.Length > root.Length && dir.StartsWith(root, StringComparison.OrdinalIgnoreCase))
			{
				try
				{
					if (!Directory.Exists(dir))
					{
						dir = Path.GetDirectoryName(dir)!;
						continue;
					}
					if (Directory.EnumerateFileSystemEntries(dir).Any())
					{
						break;
					}
					Directory.Delete(dir);
					goto IL_0062;
				}
				catch
				{
				}
				break;
				IL_0062:
				dir = Path.GetDirectoryName(dir)!;
			}
		}
	}

	private static void TryKill(Process proc)
	{
		try
		{
			if (!proc.HasExited)
			{
				proc.Kill(entireProcessTree: true);
			}
		}
		catch
		{
		}
	}
}
