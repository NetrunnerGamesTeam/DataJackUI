using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DataJackUIGui.Models;

namespace DataJackUIGui.Services;

public class SteamlessService(GithubProxy gh, SteamLibraryService library, SteamDepotInfo depots, CacheService cache, SettingsService settings)
{
	private static readonly string ToolDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "steamless");

	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true
	};

	private static readonly string[] SkipPatterns = new string[22]
	{
		"redist", "vcredist", "directx", "dxsetup", "vc_redist", "dotnet", "setup", "install", "uninstall", "crashreport",
		"crashhandler", "bugsplat", "easyanticheat", "battleye", "be_service", "launch", "_launcher", "bootstrap", "cefprocess", "cef_process",
		"steamwebhelper", "uplay"
	};

	private readonly SemaphoreSlim _toolGate = new SemaphoreSlim(1, 1);

	private static readonly TimeSpan ToolCheckInterval = TimeSpan.FromHours(6.0);

	private string CliPath
	{
		get
		{
			if (!string.IsNullOrEmpty(settings?.ToolsPath) && Directory.Exists(settings.ToolsPath))
			{
				string custom = Path.Combine(settings.ToolsPath, "Steamless.CLI.exe");
				if (File.Exists(custom))
				{
					return custom;
				}
				string customSub = Path.Combine(settings.ToolsPath, "Steamless", "Steamless.CLI.exe");
				if (File.Exists(customSub))
				{
					return customSub;
				}
			}
			string localAppTools = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools", "Steamless.CLI.exe");
			if (File.Exists(localAppTools))
			{
				return localAppTools;
			}
			string localAppToolsSub = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools", "Steamless", "Steamless.CLI.exe");
			if (File.Exists(localAppToolsSub))
			{
				return localAppToolsSub;
			}
			return Path.Combine(ToolDir, "Steamless.CLI.exe");
		}
	}

	private static bool CheckedRecently(long lastMs)
	{
		if (lastMs > 0)
		{
			return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - lastMs < (long)ToolCheckInterval.TotalMilliseconds;
		}
		return false;
	}

	public async Task<string?> EnsureToolAsync(IProgress<double?>? progress, CancellationToken ct = default(CancellationToken))
	{
		string path = CliPath;
		if (File.Exists(path) && CheckedRecently(cache.SteamlessCheckedAtMs))
		{
			return path;
		}
		await _toolGate.WaitAsync(ct);
		bool have = false;
		try
		{
			have = File.Exists(CliPath);
			if (have && CheckedRecently(cache.SteamlessCheckedAtMs))
			{
				return CliPath;
			}
			var (release, asset) = await FetchLatestReleaseAsync(ct);
			if (asset == null)
			{
				if (have)
				{
					RecordAttempt();
				}
				return have ? CliPath : null;
			}
			if (have && !string.IsNullOrEmpty(release!.TagName) && string.Equals(release.TagName, cache.SteamlessVersion, StringComparison.Ordinal))
			{
				RecordAttempt();
				return CliPath;
			}
			if (!(await DownloadAndExtractToolAsync(asset, progress, ct)))
			{
				if (have)
				{
					RecordAttempt();
				}
				return have ? CliPath : null;
			}
			cache.SteamlessVersion = release!.TagName;
			RecordAttempt();
			return CliPath;
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch
		{
			if (have)
			{
				RecordAttempt();
			}
			return have ? CliPath : null;
		}
		finally
		{
			_toolGate.Release();
		}
	}

	private void RecordAttempt()
	{
		cache.SteamlessCheckedAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
	}

	private async Task<(GithubRelease? release, GithubAsset? asset)> FetchLatestReleaseAsync(CancellationToken ct)
	{
		string url = "https://api.github.com/repos/atom0s/Steamless/releases/latest";
		using HttpResponseMessage? res = await gh.SendAsync(url, ct);
		if (res == null || !res.IsSuccessStatusCode)
		{
			return (release: null, asset: null);
		}
		GithubRelease? release = JsonSerializer.Deserialize<GithubRelease>(await res.Content.ReadAsStringAsync(ct), JsonOpts);
		GithubAsset? asset = release?.Assets.FirstOrDefault((GithubAsset a) => a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
		return (release: release, asset: asset);
	}

	private async Task<bool> DownloadAndExtractToolAsync(GithubAsset asset, IProgress<double?>? progress, CancellationToken ct)
	{
		Directory.CreateDirectory(ToolDir);
		string zipPath = Path.Combine(ToolDir, "steamless.zip");
		await gh.DownloadAsync(asset.DownloadUrl, zipPath, progress, ct);
		if (!AssetHash.Matches(zipPath, asset.Digest))
		{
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
		return File.Exists(CliPath);
	}

	public async Task<SteamlessResult> PatchGameAsync(long appId, IProgress<double?>? progress, CancellationToken ct = default(CancellationToken))
	{
		string? installDir = library.GetInstallDir(appId);
		if (installDir == null)
		{
			return new SteamlessResult(0, 0, 0, "no-install");
		}
		string? cli = await EnsureToolAsync(progress, ct);
		if (cli == null)
		{
			return new SteamlessResult(0, 0, 0, "tool");
		}
		IReadOnlyList<string> exes = await ResolveExesAsync(appId, installDir, ct);
		if (exes.Count == 0)
		{
			return new SteamlessResult(0, 0, 0, "no-exe");
		}
		int patched = 0;
		int unchanged = 0;
		foreach (string exe in exes)
		{
			ct.ThrowIfCancellationRequested();
			try
			{
				await RunCliAsync(cli, exe, ct);
				string unpacked = exe + ".unpacked.exe";
				if (File.Exists(unpacked))
				{
					string bak = exe + ".bak";
					if (!File.Exists(bak))
					{
						File.Copy(exe, bak);
					}
					File.Delete(exe);
					File.Move(unpacked, exe);
					patched++;
				}
				else
				{
					unchanged++;
				}
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch
			{
				unchanged++;
				try
				{
					File.Delete(exe + ".unpacked.exe");
				}
				catch
				{
				}
			}
		}
		return new SteamlessResult(patched, unchanged, exes.Count, null);
	}

	private async Task<IReadOnlyList<string>> ResolveExesAsync(long appId, string installDir, CancellationToken ct)
	{
		AppDepotInfo? info = await depots.GetAsync(appId, ct);
		if (info is not null)
		{
			IReadOnlyList<string> launchExes = info.LaunchExes;
			if (launchExes != null && launchExes.Count > 0)
			{
				List<string> resolved = info.LaunchExes.Select((string rel) => Path.Combine(installDir, rel)).Where(File.Exists).Distinct<string>(StringComparer.OrdinalIgnoreCase)
					.ToList();
				if (resolved.Count > 0)
				{
					return resolved;
				}
			}
		}
		try
		{
			return (from p in Directory.EnumerateFiles(installDir, "*.exe", SearchOption.AllDirectories)
				where !SkipPatterns.Any((string s) => Path.GetFileName(p).Contains(s, StringComparison.OrdinalIgnoreCase))
				select p).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToList();
		}
		catch
		{
			return Array.Empty<string>();
		}
	}

	private static async Task RunCliAsync(string cliPath, string exePath, CancellationToken ct)
	{
		ProcessStartInfo psi = new ProcessStartInfo(cliPath, "\"" + exePath + "\"")
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			WorkingDirectory = (Path.GetDirectoryName(cliPath) ?? Environment.CurrentDirectory)
		};
		using Process proc = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start Steamless.");
		await proc.WaitForExitAsync(ct);
	}
}
