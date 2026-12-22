using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DataJackUIGui.Models;

namespace DataJackUIGui.Services;

public class UpdateService : IDisposable
{
	private readonly GithubProxy _githubProxy = new GithubProxy();

	private bool _hasDirectStagedUpdate;

	private string? _directStagedVersion;

	private CancellationTokenSource? _periodicCts;

	public bool HasStagedUpdate => _hasDirectStagedUpdate;

	public string? StagedVersion => _directStagedVersion;

	public Func<string, Task<bool>>? PromptUserForUpdate { get; set; }

	public TimeSpan PeriodicCheckInterval { get; set; } = TimeSpan.FromHours(6.0);

	public bool IsPeriodicCheckRunning
	{
		get
		{
			if (_periodicCts != null)
			{
				return !_periodicCts.IsCancellationRequested;
			}
			return false;
		}
	}

	internal Func<Task<string?>>? CustomCheckForUpdatesHandler { get; set; }

	internal Func<string, Task>? CustomDownloadUpdatesHandler { get; set; }

	internal Action<string[]?>? CustomApplyUpdatesHandler { get; set; }

	public static string PendingUpdateDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DataJackUI", "pending_update");

	public event Action? UpdateReady;

	public async Task CheckAndAutoUpdateAsync(IProgress<int>? progress = null, CancellationToken ct = default(CancellationToken))
	{
		if (CustomCheckForUpdatesHandler != null)
		{
			string? targetVer = await CustomCheckForUpdatesHandler();
			if (string.IsNullOrWhiteSpace(targetVer))
			{
				return;
			}
			if (CustomDownloadUpdatesHandler != null)
			{
				await CustomDownloadUpdatesHandler(targetVer);
			}
			this.UpdateReady?.Invoke();
			return;
		}
		try
		{
			await CheckAndDownloadDirectUpdateAsync(progress, ct);
		}
		catch (Exception ex2)
		{
			PluginLog.Log("[UpdateService] CheckAndDownloadDirectUpdateAsync error: " + ex2.Message);
		}
	}

	public async Task<bool> CheckAndDownloadDirectUpdateAsync(IProgress<int>? progress = null, CancellationToken ct = default(CancellationToken))
	{
		DataJackUIGui.Models.GithubRelease? release = await FetchLatestReleaseAsync(ct);
		if (release == null || string.IsNullOrWhiteSpace(release.TagName))
		{
			return false;
		}
		Version currentVer = GetCurrentAssemblyVersion();
		if (!TryParseVersion(release.TagName, out Version? latestVer) || latestVer <= currentVer)
		{
			return false;
		}
		PluginLog.Log($"[UpdateService] Direct update available: current v{currentVer} -> target v{latestVer}");
		GithubAsset? asset = release.Assets.FirstOrDefault((GithubAsset a) => string.Equals(a.Name, "DataJackUI-Update.zip", StringComparison.OrdinalIgnoreCase)) ?? release.Assets.FirstOrDefault((GithubAsset a) => string.Equals(a.Name, "DataJackUI-Portable.zip", StringComparison.OrdinalIgnoreCase));
		if (asset == null || string.IsNullOrWhiteSpace(asset.DownloadUrl))
		{
			PluginLog.Log("[UpdateService] Neither DataJackUI-Update.zip nor DataJackUI-Portable.zip found in latest release assets.");
			return false;
		}
		string stagingDir = PendingUpdateDir;
		string tempZip = Path.Combine(stagingDir, $"update_{Guid.NewGuid():N}.zip");
		try
		{
			if (Directory.Exists(stagingDir))
			{
				try
				{
					Directory.Delete(stagingDir, recursive: true);
				}
				catch
				{
				}
			}
			Directory.CreateDirectory(stagingDir);
			IProgress<double?>? proxyProgress = ((progress != null) ? new Progress<double?>(delegate(double? val)
			{
				if (val.HasValue)
				{
					progress.Report((int)Math.Clamp(val.Value * 100.0, 0.0, 100.0));
				}
			}) : null);
			PluginLog.Log($"[UpdateService] Downloading {asset.Name} from {asset.DownloadUrl}...");
			await _githubProxy.DownloadAsync(asset.DownloadUrl, tempZip, proxyProgress, ct);
			PluginLog.Log("[UpdateService] Extracting update to " + stagingDir + "...");
			ZipFile.ExtractToDirectory(tempZip, stagingDir, overwriteFiles: true);
			_hasDirectStagedUpdate = true;
			_directStagedVersion = latestVer!.ToString();
			PluginLog.Log($"[UpdateService] Successfully staged direct update v{latestVer} at {stagingDir}.");
			this.UpdateReady?.Invoke();
			return true;
		}
		finally
		{
			if (File.Exists(tempZip))
			{
				try
				{
					File.Delete(tempZip);
				}
				catch
				{
				}
			}
		}
	}

	private static Version GetCurrentAssemblyVersion()
	{
		return Assembly.GetEntryAssembly()?.GetName().Version ?? Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);
	}

	private static bool TryParseVersion(string tag, out Version? version)
	{
		string raw = tag.TrimStart('v', 'V').Trim();
		int plusIdx = raw.IndexOf('+');
		if (plusIdx >= 0)
		{
			raw = raw.Substring(0, plusIdx);
		}
		int dashIdx = raw.IndexOf('-');
		if (dashIdx >= 0)
		{
			raw = raw.Substring(0, dashIdx);
		}
		return Version.TryParse(raw, out version);
	}

	private async Task<DataJackUIGui.Models.GithubRelease?> FetchLatestReleaseAsync(CancellationToken ct = default(CancellationToken))
	{
		string url = "https://api.github.com/repos/NetrunnerGamesTeam/DataJackUI/releases/latest";
		try
		{
			using HttpResponseMessage? res = await _githubProxy.SendAsync(url, ct);
			if (res != null && res.IsSuccessStatusCode)
			{
				DataJackUIGui.Models.GithubRelease? rel = JsonSerializer.Deserialize<DataJackUIGui.Models.GithubRelease>(await res.Content.ReadAsStringAsync(ct), new JsonSerializerOptions
				{
					PropertyNameCaseInsensitive = true
				});
				if (rel != null)
				{
					return rel;
				}
			}
		}
		catch (Exception ex)
		{
			PluginLog.Log("[UpdateService] FetchLatestReleaseAsync via GitHub API failed: " + ex.Message);
		}
		try
		{
			string staticUrl = "https://proxy.netrunnergames.workers.dev/DataJackUI/releases.win.json";
			using HttpClient http = new HttpClient
			{
				Timeout = TimeSpan.FromSeconds(10.0)
			};
			using HttpResponseMessage res = await http.GetAsync(staticUrl, ct);
			if (res.IsSuccessStatusCode)
			{
				using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
				if (doc.RootElement.TryGetProperty("Assets", out var assetsElem) && assetsElem.ValueKind == JsonValueKind.Array)
				{
					string? maxVer = null;
					Version? highestVer = null;
					foreach (JsonElement item2 in assetsElem.EnumerateArray())
					{
						if (item2.TryGetProperty("Version", out var vElem))
						{
							string vStr = vElem.GetString() ?? "";
							if (TryParseVersion(vStr, out Version? parsed) && (highestVer == null || parsed > highestVer))
							{
								highestVer = parsed;
								maxVer = vStr;
							}
						}
					}
					if (!string.IsNullOrEmpty(maxVer))
					{
						return new DataJackUIGui.Models.GithubRelease
						{
							TagName = "v" + maxVer,
							Assets = 
							{
								new GithubAsset
								{
									Name = "DataJackUI-Update.zip",
									DownloadUrl = "https://github.com/NetrunnerGamesTeam/DataJackUI/releases/download/v" + maxVer + "/DataJackUI-Update.zip"
								},
								new GithubAsset
								{
									Name = "DataJackUI-Portable.zip",
									DownloadUrl = "https://github.com/NetrunnerGamesTeam/DataJackUI/releases/download/v" + maxVer + "/DataJackUI-Portable.zip"
								}
							}
						};
					}
				}
			}
		}
		catch (Exception ex2)
		{
			PluginLog.Log("[UpdateService] FetchLatestReleaseAsync via static releases.win.json failed: " + ex2.Message);
		}
		return null;
	}

	public async Task CheckAndStageAsync()
	{
		await CheckAndAutoUpdateAsync();
	}

	public async Task<bool> CheckForUpdatesAndPromptAsync()
	{
		if (CustomCheckForUpdatesHandler != null)
		{
			string? targetVer = await CustomCheckForUpdatesHandler();
			if (string.IsNullOrWhiteSpace(targetVer))
			{
				return false;
			}
			if ((PromptUserForUpdate == null) ? (await DefaultPromptAsync(targetVer)) : (await PromptUserForUpdate(targetVer)))
			{
				if (CustomDownloadUpdatesHandler != null)
				{
					await CustomDownloadUpdatesHandler(targetVer);
				}
				this.UpdateReady?.Invoke();
				if (CustomApplyUpdatesHandler != null)
				{
					CustomApplyUpdatesHandler(null);
				}
				else
				{
					ApplyAndRestart();
				}
				return true;
			}
			if (CustomDownloadUpdatesHandler != null)
			{
				await CustomDownloadUpdatesHandler(targetVer);
			}
			this.UpdateReady?.Invoke();
			return false;
		}
		try
		{
			DataJackUIGui.Models.GithubRelease? release = await FetchLatestReleaseAsync();
			if (release != null && !string.IsNullOrWhiteSpace(release.TagName))
			{
				Version currentVer = GetCurrentAssemblyVersion();
				if (TryParseVersion(release.TagName, out Version? latestVer) && latestVer > currentVer)
				{
					string targetVersion2 = latestVer.ToString();
					bool flag = ((PromptUserForUpdate == null) ? (await DefaultPromptAsync(targetVersion2)) : (await PromptUserForUpdate(targetVersion2)));
					bool updateNow = flag;
					if (await CheckAndDownloadDirectUpdateAsync())
					{
						if (updateNow)
						{
							ApplyAndRestart();
							return true;
						}
						return false;
					}
				}
			}
		}
		catch (Exception ex2)
		{
			PluginLog.Log("[UpdateService] Direct CheckForUpdatesAndPromptAsync fallback error: " + ex2.Message);
		}
		return false;
	}

	private static async Task<bool> DefaultPromptAsync(string version)
	{
		return await UiMessageBox.ShowConfirmAsync("Update Available", "A new version of DataJackUI (v" + version + ") is available.\n\nWould you like to update now?", "Update Now", "Later");
	}

	public void StartPeriodicChecks(TimeSpan? interval = null)
	{
		StopPeriodicChecks();
		TimeSpan period = interval ?? PeriodicCheckInterval;
		PeriodicCheckInterval = period;
		_periodicCts = new CancellationTokenSource();
		CancellationToken ct = _periodicCts.Token;
		Task.Run(async delegate
		{
			using PeriodicTimer timer = new PeriodicTimer(period);
			while (!ct.IsCancellationRequested)
			{
				try
				{
					await timer.WaitForNextTickAsync(ct);
					await CheckAndAutoUpdateAsync(null, ct);
				}
				catch (OperationCanceledException)
				{
					break;
				}
				catch
				{
				}
			}
		}, ct);
	}

	public void StopPeriodicChecks()
	{
		_periodicCts?.Cancel();
		_periodicCts?.Dispose();
		_periodicCts = null;
	}

	public void ApplyAndRestart(string[]? restartArgs = null)
	{
		if (CustomApplyUpdatesHandler != null)
		{
			CustomApplyUpdatesHandler(restartArgs);
		}
		else if (_hasDirectStagedUpdate)
		{
			ApplyDirectUpdateAndRestart(restartArgs);
		}
	}

	public void ApplyOnExit()
	{
		if (_hasDirectStagedUpdate)
		{
			ApplyDirectUpdateOnExit();
		}
	}

	private void ApplyDirectUpdateAndRestart(string[]? restartArgs)
	{
		string stagingDir = PendingUpdateDir;
		if (!Directory.Exists(stagingDir))
		{
			return;
		}
		string targetDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
		string exePath = Environment.ProcessPath ?? Path.Combine(targetDir, "DataJackUI.exe");
		string obj = ((restartArgs != null && restartArgs.Length > 0) ? string.Join(" ", restartArgs.Select((string a) => "\"" + a.Replace("\"", "\\\"") + "\"")) : "");
		int currentPid = Environment.ProcessId;
		string safeStaging = stagingDir.Replace("'", "''");
		string safeTarget = targetDir.Replace("'", "''");
		string safeExe = exePath.Replace("'", "''");
		string safeArgs = obj.Replace("'", "''");
		string script = $"$pidToWait = {currentPid}; try {{ Wait-Process -Id $pidToWait -Timeout 15 -ErrorAction SilentlyContinue }} catch {{}}; Get-ChildItem -LiteralPath '{safeStaging}' -Force | ForEach-Object {{ Copy-Item -LiteralPath $_.FullName -Destination '{safeTarget}' -Recurse -Force }}; Remove-Item -LiteralPath '{safeStaging}' -Recurse -Force -ErrorAction SilentlyContinue; " + (string.IsNullOrEmpty(safeArgs) ? ("Start-Process -FilePath '" + safeExe + "'") : $"Start-Process -FilePath '{safeExe}' -ArgumentList '{safeArgs}'");
		string encodedCommand = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
		ProcessStartInfo psi = new ProcessStartInfo
		{
			FileName = "powershell.exe",
			Arguments = "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand " + encodedCommand,
			CreateNoWindow = true,
			UseShellExecute = false
		};
		try
		{
			PluginLog.Log("[UpdateService] Launching direct updater script for target: " + targetDir);
			Process.Start(psi);
			Environment.Exit(0);
		}
		catch (Exception ex)
		{
			PluginLog.Log("[UpdateService] Failed to start direct updater script: " + ex.Message);
		}
	}

	private void ApplyDirectUpdateOnExit()
	{
		string stagingDir = PendingUpdateDir;
		if (!Directory.Exists(stagingDir))
		{
			return;
		}
		string targetDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
		int currentPid = Environment.ProcessId;
		string safeStaging = stagingDir.Replace("'", "''");
		string safeTarget = targetDir.Replace("'", "''");
		string script = $"$pidToWait = {currentPid}; try {{ Wait-Process -Id $pidToWait -Timeout 15 -ErrorAction SilentlyContinue }} catch {{}}; Get-ChildItem -LiteralPath '{safeStaging}' -Force | ForEach-Object {{ Copy-Item -LiteralPath $_.FullName -Destination '{safeTarget}' -Recurse -Force }}; Remove-Item -LiteralPath '{safeStaging}' -Recurse -Force -ErrorAction SilentlyContinue;";
		string encodedCommand = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
		ProcessStartInfo psi = new ProcessStartInfo
		{
			FileName = "powershell.exe",
			Arguments = "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand " + encodedCommand,
			CreateNoWindow = true,
			UseShellExecute = false
		};
		try
		{
			PluginLog.Log("[UpdateService] Launching exit direct updater script for target: " + targetDir);
			Process.Start(psi);
		}
		catch (Exception ex)
		{
			PluginLog.Log("[UpdateService] Failed to start exit direct updater script: " + ex.Message);
		}
	}

	public void Dispose()
	{
		StopPeriodicChecks();
	}
}
