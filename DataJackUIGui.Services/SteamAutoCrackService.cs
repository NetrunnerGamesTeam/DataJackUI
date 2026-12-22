using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DataJackUIGui.Models;
using DataJackUIGui.Services.Downloads;
using Microsoft.Extensions.Logging;

namespace DataJackUIGui.Services;

public class SteamAutoCrackService(GithubProxy gh, CacheService cache, ILogger<SteamAutoCrackService> log, SettingsService? settings = null)
{
	private static readonly string ToolDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "steamautocrack");

	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true
	};

	private static readonly TimeSpan ToolCheckInterval = TimeSpan.FromHours(6.0);

	private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

	private string ExePath
	{
		get
		{
			if (!string.IsNullOrEmpty(settings?.ToolsPath) && Directory.Exists(settings.ToolsPath))
			{
				string custom = Path.Combine(settings.ToolsPath, "SteamAutoCrack.exe");
				if (File.Exists(custom))
				{
					return custom;
				}
				string customSub = Path.Combine(settings.ToolsPath, "SteamAutoCrack", "SteamAutoCrack.exe");
				if (File.Exists(customSub))
				{
					return customSub;
				}
			}
			string localAppTools = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools", "SteamAutoCrack.exe");
			if (File.Exists(localAppTools))
			{
				return localAppTools;
			}
			string localAppToolsSub = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools", "SteamAutoCrack", "SteamAutoCrack.exe");
			if (File.Exists(localAppToolsSub))
			{
				return localAppToolsSub;
			}
			return Path.Combine(ToolDir, "SteamAutoCrack.exe");
		}
	}

	private static string RuntimeArchitecture => RuntimeInformation.OSArchitecture switch
	{
		Architecture.X86 => "x86", 
		Architecture.Arm64 => "arm64", 
		_ => "x64", 
	};

	private static bool CheckedRecently(long lastMs)
	{
		if (lastMs > 0)
		{
			return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - lastMs < (long)ToolCheckInterval.TotalMilliseconds;
		}
		return false;
	}

	public async Task<bool> RuntimeInstalledAsync()
	{
		return await Task.Run(delegate
		{
			try
			{
				string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "shared", "Microsoft.WindowsDesktop.App");
				if (Directory.Exists(path) && Directory.GetDirectories(path, "10.*").Length != 0)
				{
					return true;
				}
				using Process? process = Process.Start(new ProcessStartInfo("dotnet", "--list-runtimes")
				{
					RedirectStandardOutput = true,
					UseShellExecute = false,
					CreateNoWindow = true
				});
				if (process != null)
				{
					string text = process.StandardOutput.ReadToEnd();
					process.WaitForExit(3000);
					if (text.Contains("Microsoft.WindowsDesktop.App 10.", StringComparison.OrdinalIgnoreCase))
					{
						return true;
					}
				}
			}
			catch (Exception exception)
			{
				log.LogDebug(exception, "Checking for the .NET runtime failed");
			}
			return false;
		});
	}

	public async Task<SacPrepareResult> EnsureRuntimeAsync(IProgress<double?>? progress, CancellationToken ct = default(CancellationToken))
	{
		_ = 5;
		try
		{
			if (await RuntimeInstalledAsync())
			{
				return SacPrepareResult.Ready;
			}
			Directory.CreateDirectory(ToolDir);
			string arch = RuntimeArchitecture;
			string installer = Path.Combine(ToolDir, "windowsdesktop-runtime-10.0-" + arch + ".exe");
			string downloadUrl = "https://builds.dotnet.microsoft.com/dotnet/WindowsDesktop/10.0.14/windowsdesktop-runtime-10.0.14-win-" + arch + ".exe";
			ct.ThrowIfCancellationRequested();
			using (HttpClient client = new HttpClient())
			{
				using HttpResponseMessage response = await client.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
				response.EnsureSuccessStatusCode();
				long total = response.Content.Headers.ContentLength ?? 60000000;
				using Stream stream = await response.Content.ReadAsStreamAsync(ct);
				using FileStream fileStream = File.Create(installer);
				byte[] buffer = new byte[81920];
				long read = 0L;
				while (true)
				{
					int num;
					int n = (num = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct));
					if (num <= 0)
					{
						break;
					}
					await fileStream.WriteAsync(buffer.AsMemory(0, n), ct);
					read += n;
					progress?.Report((double)read / (double)total);
				}
			}
			ct.ThrowIfCancellationRequested();
			ProcessStartInfo installPsi = new ProcessStartInfo(installer, "/install /quiet /norestart")
			{
				UseShellExecute = true
			};
			using Process? proc = Process.Start(installPsi);
			if (proc == null)
			{
				return SacPrepareResult.RuntimeFailed;
			}
			await proc.WaitForExitAsync(ct);
			try
			{
				File.Delete(installer);
			}
			catch
			{
			}
			if (proc.ExitCode == 0)
			{
				return SacPrepareResult.Ready;
			}
			if (proc.ExitCode == 1602 || proc.ExitCode == 1223)
			{
				return SacPrepareResult.RuntimeDeclined;
			}
			if (proc.ExitCode == 3010)
			{
				return SacPrepareResult.RuntimeNeedsRestart;
			}
			return SacPrepareResult.RuntimeFailed;
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception exception)
		{
			log.LogDebug(exception, "Installing the .NET runtime for SteamAutoCrack failed");
			return SacPrepareResult.RuntimeFailed;
		}
	}

	public async Task<string?> EnsureToolAsync(IProgress<DownloadProgress>? progress, bool force = false, CancellationToken ct = default(CancellationToken))
	{
		if (!force && File.Exists(ExePath) && CheckedRecently(cache.SteamAutoCrackCheckedAtMs))
		{
			return ExePath;
		}
		await _gate.WaitAsync(ct);
		bool have = false;
		try
		{
			have = File.Exists(ExePath);
			if (!force && have && CheckedRecently(cache.SteamAutoCrackCheckedAtMs))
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
			if (!force && have && !string.IsNullOrEmpty(release!.TagName) && string.Equals(release.TagName, cache.SteamAutoCrackVersion, StringComparison.Ordinal))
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
			cache.SteamAutoCrackVersion = release!.TagName;
			RecordAttempt();
			return ExePath;
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception exception)
		{
			log.LogDebug(exception, "Obtaining SteamAutoCrack failed");
			if (have)
			{
				RecordAttempt();
			}
			return have ? ExePath : null;
		}
		finally
		{
			_gate.Release();
		}
	}

	private void RecordAttempt()
	{
		cache.SteamAutoCrackCheckedAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
	}

	private async Task<(GithubRelease? release, GithubAsset? asset)> FetchLatestReleaseAsync(CancellationToken ct)
	{
		string url = "https://api.github.com/repos/SteamAutoCracks/Steam-auto-crack/releases/latest";
		using HttpResponseMessage? res = await gh.SendAsync(url, ct);
		if (res == null || !res.IsSuccessStatusCode)
		{
			log.LogDebug("SteamAutoCrack release lookup failed: {Status}", res?.StatusCode);
			return (release: null, asset: null);
		}
		GithubRelease? release = JsonSerializer.Deserialize<GithubRelease>(await res.Content.ReadAsStringAsync(ct), JsonOpts);
		GithubAsset? asset = release?.Assets.FirstOrDefault((GithubAsset a) => a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase));
		if (asset == null)
		{
			log.LogDebug("SteamAutoCrack release has no .zip asset");
		}
		return (release: release, asset: asset);
	}

	private async Task<bool> DownloadAndExtractToolAsync(GithubAsset asset, IProgress<DownloadProgress>? progress, CancellationToken ct)
	{
		Directory.CreateDirectory(ToolDir);
		string zipPath = Path.Combine(ToolDir, "steamautocrack.zip");
		ProgressRelay<double?>? sink = ((progress == null) ? null : new ProgressRelay<double?>(delegate(double? f)
		{
			progress.Report(new DownloadProgress((long)(f.GetValueOrDefault() * (double)asset.Size), (asset.Size > 0) ? new long?(asset.Size) : ((long?)null)));
		}));
		await gh.DownloadAsync(asset.DownloadUrl, zipPath, sink, ct);
		if (!AssetHash.Matches(zipPath, asset.Digest))
		{
			log.LogDebug("SteamAutoCrack asset digest mismatch; keeping the existing copy");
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

	public async Task<bool> TryLaunchIfReadyAsync(CancellationToken ct = default(CancellationToken))
	{
		if (!File.Exists(ExePath))
		{
			return false;
		}
		if (!(await RuntimeInstalledAsync()))
		{
			return false;
		}
		return Launch();
	}

	public async Task<bool> IsUpdateAvailableAsync(CancellationToken ct = default(CancellationToken))
	{
		if (!File.Exists(ExePath))
		{
			return false;
		}
		if (CheckedRecently(cache.SteamAutoCrackCheckedAtMs))
		{
			return false;
		}
		await _gate.WaitAsync(ct);
		try
		{
			if (CheckedRecently(cache.SteamAutoCrackCheckedAtMs))
			{
				return false;
			}
			string url = "https://api.github.com/repos/SteamAutoCracks/Steam-auto-crack/releases/latest";
			using HttpResponseMessage? res = await gh.SendAsync(url, ct);
			if (res == null || !res.IsSuccessStatusCode)
			{
				RecordAttempt();
				return false;
			}
			GithubRelease? release = JsonSerializer.Deserialize<GithubRelease>(await res.Content.ReadAsStringAsync(ct), JsonOpts);
			RecordAttempt();
			return !string.IsNullOrEmpty(release?.TagName) && !string.Equals(release.TagName, cache.SteamAutoCrackVersion, StringComparison.Ordinal);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception exception)
		{
			log.LogDebug(exception, "Checking for a SteamAutoCrack update failed");
			cache.SteamAutoCrackCheckedAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
			return false;
		}
		finally
		{
			_gate.Release();
		}
		void RecordAttempt()
		{
			cache.SteamAutoCrackCheckedAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
		}
	}

	public bool Launch()
	{
		if (!File.Exists(ExePath))
		{
			return false;
		}
		try
		{
			Process.Start(new ProcessStartInfo(ExePath)
			{
				UseShellExecute = true,
				WorkingDirectory = ToolDir
			});
			return true;
		}
		catch (Exception exception)
		{
			log.LogDebug(exception, "Launching SteamAutoCrack failed");
			return false;
		}
	}
}
