using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;

namespace DataJackUIGui.Services.Downloads;

public class ManifestJobFactory(DataJackUIApiClient api, LuaInstaller installer, SteamLibraryService library, CoverCache covers, ToastService toast, DepotDownloaderService depotTool, SteamDepotInfo depotInfo, SteamAutoCrackService sac, AppliedFixIndexService fixIndex, IceBreakerIpcClient ipc)
{
	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true
	};

	internal const string FixRecordDir = ".datajackui-fix";

	public DownloadJob CreateManifestJob(long appId, string? gameName, string sourceName, bool needsKey, Func<DownloadedFile, DownloadItem, CancellationToken, Task<bool>>? confirm = null, Action<DownloadItem, JobResult?>? onFinished = null, Action? onReveal = null)
	{
		string title = gameName ?? appId.ToString();
		return new DownloadJob(DownloadKind.Manifest, $"manifest:{appId}", appId, title, SourceMeta.Get(sourceName).DisplayName ?? sourceName, covers.GetLocalPath(appId), delegate(DownloadItem _, IProgress<DownloadProgress> progress, CancellationToken ct)
		{
			if (string.Equals(sourceName, "DepotBox", StringComparison.OrdinalIgnoreCase))
			{
				return api.DownloadDepotBoxManifestAsync(appId.ToString(), gameName, progress, ct);
			}
			if (string.Equals(sourceName, "Ryuu", StringComparison.OrdinalIgnoreCase) || sourceName.StartsWith("Ryuu", StringComparison.OrdinalIgnoreCase))
			{
				return api.DownloadRyuuManifestAsync(appId.ToString(), gameName, progress, ct);
			}
			return string.Equals(sourceName, "Sushi", StringComparison.OrdinalIgnoreCase) ? api.DownloadPublicSushiManifestAsync(appId.ToString(), progress, ct) : api.DownloadManifestAsync(appId.ToString(), sourceName, gameName, progress, ct);
		}, (DownloadedFile file, DownloadItem _, CancellationToken _) => Task.FromResult(InstallManifest(file, appId, title)), confirm, onFinished, onReveal);
	}

	public DownloadJob CreateDlcJob(long appId, string baseAppId, string? gameName, Action<DownloadItem, JobResult?>? onFinished = null, Action? onReveal = null)
	{
		string title = gameName ?? appId.ToString();
		return new DownloadJob(DownloadKind.Dlc, $"dlc:{appId}", appId, title, Strings.Downloads_Kind_Dlc, covers.GetLocalPath(appId), (DownloadItem _, IProgress<DownloadProgress> progress, CancellationToken ct) => api.GenerateDlcAsync(appId.ToString(), baseAppId, gameName, progress, ct), (DownloadedFile file, DownloadItem _, CancellationToken _) => Task.FromResult(InstallManifest(file, appId, title)), null, onFinished, onReveal);
	}

	public DownloadJob CreateDenuvoJob(string fixId, string slot, string fallbackName, long appId, string gameName, string fixTitle, Action<DownloadItem, JobResult?>? onFinished = null)
	{
		bool isManifestSlot = slot == "manifest";
		return new DownloadJob(isManifestSlot ? DownloadKind.DenuvoManifest : DownloadKind.DenuvoFix, "denuvo:" + fixId + ":" + slot, appId, gameName, fixTitle, covers.GetLocalPath(appId), (DownloadItem _, IProgress<DownloadProgress> progress, CancellationToken ct) => api.DownloadDenuvoAsync(fixId, slot, fallbackName, progress, ct), (DownloadedFile file, DownloadItem _, CancellationToken _) => Task.FromResult(isManifestSlot ? InstallDenuvoManifest(file, appId, gameName) : ApplyDenuvoFix(file, appId, fixId, gameName)), null, onFinished);
	}

	public DownloadJob CreateDepotJob(long appId, string gameName, IReadOnlyList<DepotSelection> selections, string outDir, Action<DownloadItem, JobResult?>? onFinished = null)
	{
		return new DownloadJob(DownloadKind.Depot, $"depot:{appId}", appId, gameName, Strings.Downloads_Kind_Depot, covers.GetLocalPath(appId), (DownloadItem item, IProgress<DownloadProgress> progress, CancellationToken ct) => RunDepotsAsync(item, appId, gameName, selections, outDir, progress, ct), (DownloadedFile _, DownloadItem _, CancellationToken _) => Task.FromResult(new JobResult(Ok: true, string.Format(Strings.Depot_Status_Done, selections.Count, outDir), outDir)), null, onFinished, null, outDir);
	}

	public DownloadJob CreateSteamAutoCrackJob(bool launchWhenDone = true, Action<DownloadItem, JobResult?>? onFinished = null)
	{
		return new DownloadJob(DownloadKind.Tool, "tool:steamautocrack", 0L, "SteamAutoCrack", Strings.Downloads_Kind_Tool, null, async delegate(DownloadItem item, IProgress<DownloadProgress> progress, CancellationToken ct)
		{
			OnUi(delegate
			{
				item.Detail = Strings.Downloads_SAC_GettingRuntime;
			});
			ProgressRelay<double?> runtimeProgress = new ProgressRelay<double?>(delegate(double? f)
			{
				if (f.HasValue)
				{
					double valueOrDefault = f.GetValueOrDefault();
					progress.Report(new DownloadProgress((long)(valueOrDefault * 1000.0), 1000L));
				}
			});
			SacPrepareResult prepared = await sac.EnsureRuntimeAsync(runtimeProgress, ct);
			if (prepared != SacPrepareResult.Ready)
			{
				bool flag = (uint)(prepared - 1) <= 1u;
				bool notAFailure = flag;
				throw new DownloadAbortedException(prepared switch
				{
					SacPrepareResult.RuntimeDeclined => Strings.Err_CancelledByUser, 
					SacPrepareResult.RuntimeNeedsRestart => Strings.Downloads_SAC_Err_Restart, 
					_ => Strings.Downloads_SAC_Err_Runtime, 
				}, notAFailure);
			}
			OnUi(delegate
			{
				item.Detail = Strings.Downloads_SAC_GettingTool;
			});
			progress.Report(new DownloadProgress(0L, null));
			string path = (await sac.EnsureToolAsync(progress, !launchWhenDone, ct)) ?? throw new DownloadAbortedException(Strings.Downloads_SAC_Err_Tool);
			OnUi(delegate
			{
				item.Detail = null;
			});
			return new DownloadedFile(Path.GetDirectoryName(path)!, "SteamAutoCrack");
		}, (DownloadedFile _, DownloadItem _, CancellationToken _) => Task.FromResult((!launchWhenDone) ? new JobResult(Ok: true, Strings.Downloads_SAC_Updated) : (sac.Launch() ? new JobResult(Ok: true, Strings.Downloads_SAC_Launched) : new JobResult(Ok: false, Strings.Downloads_SAC_Err_Launch))), null, onFinished);
	}

	private async Task<DownloadedFile> RunDepotsAsync(DownloadItem item, long appId, string gameName, IReadOnlyList<DepotSelection> selections, string outDir, IProgress<DownloadProgress> progress, CancellationToken ct)
	{
		IReadOnlyDictionary<long, string> keys = depotTool.ResolveKeys(appId);
		if (keys.Count == 0)
		{
			throw new DownloadAbortedException(Strings.Depot_Err_NoKeys);
		}
		bool outDirExisted = Directory.Exists(outDir);
		OnUi(delegate
		{
			item.Detail = Strings.Downloads_Depots_GettingTool;
		});
		if (await depotTool.EnsureToolAsync(progress, ct) == null)
		{
			throw new DownloadAbortedException(Strings.Depot_Err_Tool);
		}
		progress.Report(new DownloadProgress(0L, null));
		List<DepotSelection> resolved = await ResolveAllDepotsAsync(item, selections, keys, ct);
		CheckDiskSpace(resolved, item, outDir);
		return await DownloadDepotsPhaseAsync(item, appId, gameName, resolved, keys, outDir, outDirExisted, progress, ct);
	}

	private async Task<List<DepotSelection>> ResolveAllDepotsAsync(DownloadItem item, IReadOnlyList<DepotSelection> selections, IReadOnlyDictionary<long, string> keys, CancellationToken ct)
	{
		List<DepotSelection> resolved = new List<DepotSelection>(selections.Count);
		for (int i = 0; i < selections.Count; i++)
		{
			ct.ThrowIfCancellationRequested();
			string prep = string.Format(Strings.Downloads_Depots_Preparing, i + 1, selections.Count);
			OnUi(delegate
			{
				item.Detail = prep;
			});
			DepotSelection sized = await ResolveSharedAsync(selections[i], ct);
			if (!item.CompletedDepots.Contains(sized.DepotId))
			{
				sized = sized with { ManifestPath = await EnsureManifestAsync(item, sized, prep, ct) };
				if (!keys.TryGetValue(sized.DepotId, out string? hex) || !TryParseKey(hex, out byte[] key))
				{
					throw new DownloadAbortedException(string.Format(Strings.Depot_Err_NoKeyFor, sized.DepotId));
				}
				if (!ManifestFile.KeyLooksValid(sized.ManifestPath, key))
				{
					throw new DownloadAbortedException(string.Format(Strings.Depot_Err_BadKey, sized.DepotId));
				}
			}
			ManifestInfo? manifestInfo = ManifestFile.TryRead(sized.ManifestPath);
			if (manifestInfo.HasValue)
			{
				ManifestInfo info = manifestInfo.GetValueOrDefault();
				if (info.SizeOnDisk > 0)
				{
					sized = sized with
					{
						Size = info.SizeOnDisk
					};
				}
			}
			resolved.Add(sized);
		}
		return resolved;
	}

	private void CheckDiskSpace(List<DepotSelection> resolved, DownloadItem item, string outDir)
	{
		long needed = resolved.Where((DepotSelection s) => !item.CompletedDepots.Contains(s.DepotId)).Sum((DepotSelection s) => s.Size);
		if (needed <= 0)
		{
			return;
		}
		long? num = DepotDownloaderService.FreeSpaceFor(outDir);
		if (num.HasValue)
		{
			long free = num.GetValueOrDefault();
			if (free < needed)
			{
				throw new DownloadAbortedException(string.Format(Strings.Depot_Err_NoSpace, ByteFormat.Size(needed), ByteFormat.Size(free)));
			}
		}
	}

	private async Task<DownloadedFile> DownloadDepotsPhaseAsync(DownloadItem item, long appId, string gameName, List<DepotSelection> resolved, IReadOnlyDictionary<long, string> keys, string outDir, bool outDirExisted, IProgress<DownloadProgress> progress, CancellationToken ct)
	{
		string keysFile = DepotDownloaderService.WriteKeysFile(keys);
		long totalSize = resolved.Sum((DepotSelection s) => s.Size);
		try
		{
			long done = 0L;
			for (int i = 0; i < resolved.Count; i++)
			{
				ct.ThrowIfCancellationRequested();
				DepotSelection ready = resolved[i];
				if (item.CompletedDepots.Contains(ready.DepotId))
				{
					done += ready.Size;
					continue;
				}
				if (ready.Size > 0)
				{
					long? num = DepotDownloaderService.FreeSpaceFor(outDir);
					if (num.HasValue)
					{
						long left = num.GetValueOrDefault();
						if (left < ready.Size)
						{
							throw new DownloadAbortedException(string.Format(Strings.Depot_Err_NoSpace, ByteFormat.Size(ready.Size), ByteFormat.Size(left)));
						}
					}
				}
				string step = string.Format(Strings.Downloads_Depots_Progress, i + 1, resolved.Count);
				OnUi(delegate
				{
					item.Detail = step;
				});
				bool validate = item.NeedsValidate || outDirExisted;
				item.NeedsValidate = false;
				await DownloadSingleDepotAsync(item, appId, ready, keysFile, outDir, validate, totalSize, done, step, progress, ct);
				item.CompletedDepots.Add(ready.DepotId);
				done += ready.Size;
				progress.Report(new DownloadProgress(done, totalSize));
			}
			OnUi(delegate
			{
				item.Detail = null;
			});
			return new DownloadedFile(outDir, gameName);
		}
		finally
		{
			DeleteStaged(keysFile);
		}
	}

	private async Task DownloadSingleDepotAsync(DownloadItem item, long appId, DepotSelection ready, string keysFile, string outDir, bool validate, long totalSize, long baseBytes, string step, IProgress<DownloadProgress> progress, CancellationToken ct)
	{
		ProgressRelay<double> relay = new ProgressRelay<double>(delegate(double f)
		{
			progress.Report(new DownloadProgress(baseBytes + (long)(f * (double)ready.Size), totalSize));
		});
		ProgressRelay<DepotPhase> phases = new ProgressRelay<DepotPhase>(delegate(DepotPhase ph)
		{
			OnUi(delegate
			{
				DownloadItem downloadItem = item;
				downloadItem.Detail = ph switch
				{
					DepotPhase.PreAllocating => step + " · " + Strings.Downloads_Depot_PreAllocating, 
					DepotPhase.Validating => step + " · " + Strings.Downloads_Depot_Validating, 
					DepotPhase.Manifest => step + " · " + Strings.Downloads_Depot_FetchingManifest, 
					_ => step, 
				};
				item.Status = ((ph != DepotPhase.Validating) ? DownloadStatus.Downloading : DownloadStatus.Verifying);
			});
		});
		ProgressRelay<string> created = new ProgressRelay<string>(delegate(string path)
		{
			item.CreatedFiles.Add(path);
		});
		DepotRunResult res = await depotTool.RunAsync(appId, ready, keysFile, outDir, validate, relay, ct, phases, created);
		if (!res.Ok)
		{
			throw new DownloadAbortedException((res.Error == "tool") ? Strings.Depot_Err_Tool : string.Format(Strings.Depot_Err_Failed, ready.DepotId, res.Error ?? ""));
		}
	}

	private static bool TryParseKey(string? hex, out byte[] key)
	{
		key = Array.Empty<byte>();
		if (hex == null || hex.Length != 64)
		{
			return false;
		}
		try
		{
			key = Convert.FromHexString(hex);
			return true;
		}
		catch (FormatException)
		{
			return false;
		}
	}

	private async Task<DepotSelection> ResolveSharedAsync(DepotSelection sel, CancellationToken ct)
	{
		if (sel.ManifestId == null)
		{
			long? fromAppId = sel.FromAppId;
			if (fromAppId.HasValue)
			{
				long owner = fromAppId.GetValueOrDefault();
				ContentDepot? owned = (await depotInfo.GetAsync(owner, ct))?.Depots.FirstOrDefault((ContentDepot d) => d.Id == sel.DepotId);
				if (owned is null || owned.PublicManifestId == null)
				{
					throw new DownloadAbortedException(Strings.Depot_Err_NoManifest);
				}
				return sel with
				{
					ManifestId = owned.PublicManifestId,
					Size = owned.Size
				};
			}
		}
		return sel;
	}

	private async Task<string> EnsureManifestAsync(DownloadItem item, DepotSelection sel, string step, CancellationToken ct)
	{
		string? have = depotTool.ResolveManifestPath(sel.DepotId, sel.ManifestId!);
		if (have != null)
		{
			return have;
		}
		depotTool.DiscardCachedManifest(sel.DepotId, sel.ManifestId!);
		if (!depotTool.CanFetchManifests)
		{
			throw new DownloadAbortedException(Strings.Depot_Err_SignIn);
		}
		OnUi(delegate
		{
			item.Detail = step + " · " + Strings.Downloads_Depot_FetchingManifest;
		});
		DownloadedFile staged;
		try
		{
			staged = await api.DownloadDepotManifestAsync(sel.DepotId, sel.ManifestId!, null, ct);
		}
		catch (AuthException)
		{
			throw new DownloadAbortedException(Strings.Depot_Err_SignIn);
		}
		string unzipDir = Path.Combine(Path.GetDirectoryName(staged.FilePath)!, "mf_" + Guid.NewGuid().ToString("N"));
		try
		{
			string manifestFile = staged.FilePath;
			if (IsZip(staged.FilePath))
			{
				Directory.CreateDirectory(unzipDir);
				using ZipArchive archive = ZipFile.OpenRead(staged.FilePath);
				ZipArchiveEntry? source = archive.Entries.FirstOrDefault((ZipArchiveEntry e) => !string.IsNullOrEmpty(e.Name)) ?? throw new DownloadAbortedException(Strings.Depot_Err_NoManifest);
				manifestFile = Path.Combine(unzipDir, $"{sel.DepotId}_{sel.ManifestId}.manifest");
				source.ExtractToFile(manifestFile, overwrite: true);
			}
			if (!IsSteamManifest(manifestFile))
			{
				throw new DownloadAbortedException(Strings.Depot_Err_NoManifest);
			}
			InstallResult result = installer.InstallManifestFile(manifestFile);
			if (result.AnyFailed)
			{
				throw new DownloadAbortedException(result.Error ?? Strings.Depot_Err_NoManifest);
			}
		}
		finally
		{
			DeleteStaged(staged.FilePath);
			try
			{
				if (Directory.Exists(unzipDir))
				{
					Directory.Delete(unzipDir, recursive: true);
				}
			}
			catch
			{
			}
		}
		OnUi(delegate
		{
			item.Detail = step;
		});
		return depotTool.ResolveManifestPath(sel.DepotId, sel.ManifestId!) ?? throw new DownloadAbortedException(Strings.Depot_Err_NoManifest);
	}

	private static void OnUi(Action a)
	{
		System.Windows.Application.Current?.Dispatcher.InvokeAsync(a);
	}

	private JobResult InstallManifest(DownloadedFile file, long appId, string gameName)
	{
		try
		{
			InstallResult result = (IsZip(file.FilePath) ? installer.InstallZip(file.FilePath, appId) : installer.InstallLua(file.FilePath, appId));
			if (result.Error != null)
			{
				return new JobResult(Ok: false, result.Error);
			}
			if (result.AnyFailed)
			{
				return new JobResult(Ok: false, string.Format(Strings.Add_Status_InstallFailed, result.Failed.Count));
			}
			int dlcCount = 0;
			string? installedLua = installer.ReadInstalledLua(appId);
			if (!string.IsNullOrEmpty(installedLua) && File.Exists(installedLua))
			{
				LuaContents? parsed = LuaFileParser.Parse(installedLua, appId);
				if (parsed is not null)
				{
					dlcCount = parsed.Entries.Count((LuaEntry e) => e.Id != appId);
				}
			}
			string message = ((dlcCount > 0) ? $"{gameName} has been downloaded with {dlcCount} DLC{((dlcCount == 1) ? "" : "s")}." : (gameName + " has been downloaded."));
			Task.Run(async delegate
			{
				try
				{
					await ipc.ReloadManifestsAsync();
				}
				catch
				{
				}
			});
			return new JobResult(Ok: true, message, installedLua);
		}
		finally
		{
			DeleteStaged(file.FilePath);
		}
	}

	private JobResult InstallDenuvoManifest(DownloadedFile file, long appId, string gameName)
	{
		try
		{
			InstallResult result = (file.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) ? installer.InstallZip(file.FilePath, appId, forceLocked: true) : installer.InstallLuaFile(file.FilePath, appId, forceLocked: true));
			if (result.AnyFailed)
			{
				string err = result.Error ?? Strings.Fixes_Toast_InstallFailed_Body;
				toast.Show(Strings.Fixes_Toast_InstallFailed, err, error: true);
				return new JobResult(Ok: false, err);
			}
			string message = string.Format(Strings.Fixes_Toast_FixInstalled_Body, gameName);
			toast.Show(Strings.Fixes_Toast_FixInstalled, message);
			Task.Run(async delegate
			{
				try
				{
					await ipc.ReloadManifestsAsync();
				}
				catch
				{
				}
			});
			return new JobResult(Ok: true, message, installer.ReadInstalledLua(appId));
		}
		finally
		{
			DeleteStaged(file.FilePath);
		}
	}

	private JobResult ApplyDenuvoFix(DownloadedFile file, long appId, string fixId, string gameName)
	{
		try
		{
			string? installDir = library.GetInstallDir(appId);
			if (string.IsNullOrEmpty(installDir) || !Directory.Exists(installDir))
			{
				string? selectedDir = null;
				(System.Windows.Application.Current?.Dispatcher)?.Invoke(delegate
				{
					using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog
					{
						Description = string.Format(Strings.Fixes_Toast_GameNotFound_Body, gameName),
						UseDescriptionForTitle = true,
						ShowNewFolderButton = false
					};
					if (folderBrowserDialog.ShowDialog() == DialogResult.OK && Directory.Exists(folderBrowserDialog.SelectedPath))
					{
						selectedDir = folderBrowserDialog.SelectedPath;
					}
				});
				installDir = selectedDir;
			}
			if (string.IsNullOrEmpty(installDir) || !Directory.Exists(installDir))
			{
				string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
				Directory.CreateDirectory(text);
				string destZip = Path.Combine(text, file.FileName);
				File.Copy(file.FilePath, destZip, overwrite: true);
				string fallbackMsg = "Game folder not found for " + gameName + ". Fix archive saved to Downloads: " + file.FileName;
				toast.Show("Fix Downloaded", fallbackMsg);
				return new JobResult(Ok: true, fallbackMsg, destZip);
			}
			string fixKey = SafeFixKey(fixId);
			string fixDir = Path.Combine(installDir, ".datajackui-fix");
			string recordPath = Path.Combine(fixDir, fixKey + ".json");
			DenuvoFixRecord record = new DenuvoFixRecord
			{
				AppId = appId,
				FixId = fixId,
				AppliedAt = DateTimeOffset.UtcNow.ToString("o")
			};
			ZipArchive? archive = null;
			try
			{
				archive = ZipFile.OpenRead(file.FilePath);
			}
			catch (Exception)
			{
				string targetFile = Path.Combine(installDir, file.FileName);
				try
				{
					File.Copy(file.FilePath, targetFile, overwrite: true);
					string msg = string.Format(Strings.Fixes_Toast_FixApplied_Body, gameName) + " (" + file.FileName + ")";
					toast.Show(Strings.Fixes_Toast_FixApplied, msg);
					return new JobResult(Ok: true, msg, targetFile);
				}
				catch (Exception ex2)
				{
					toast.Show(Strings.Fixes_Toast_CouldntApply, ex2.Message, error: true);
					return new JobResult(Ok: false, ex2.Message);
				}
			}
			using (archive)
			{
				List<(string, string, string?, ZipArchiveEntry)> plan = new List<(string, string, string?, ZipArchiveEntry)>();
				int failed = 0;
				foreach (ZipArchiveEntry entry in archive.Entries)
				{
					if (!string.IsNullOrEmpty(entry.Name))
					{
						string relPath = entry.FullName.Replace('\\', '/');
						string? dest = ResolveInside(installDir, entry.FullName);
						if (dest == null)
						{
							failed++;
						}
						else
						{
							plan.Add((relPath, dest, File.Exists(dest) ? (fixKey + "/" + relPath + ".bak") : null, entry));
						}
					}
				}
				foreach (var (relPath2, _, bakRel, _) in plan)
				{
					record.Files.Add(new DenuvoFixRecordEntry
					{
						RelativePath = relPath2,
						Action = ((bakRel == null) ? "added" : "modified"),
						BackupPath = bakRel
					});
				}
				try
				{
					Directory.CreateDirectory(fixDir);
					File.WriteAllText(recordPath, SerializeRecord(record));
				}
				catch (Exception ex3)
				{
					toast.Show(Strings.Fixes_Toast_CouldntApply, ex3.Message, error: true);
					return new JobResult(Ok: false, ex3.Message);
				}
				List<DenuvoFixRecordEntry> applied = new List<DenuvoFixRecordEntry>(plan.Count);
				foreach (var step in plan)
				{
					try
					{
						applied.Add(ApplySingleFixFile(step.Item1, step.Item2, step.Item3, step.Item4, fixDir));
					}
					catch
					{
						failed++;
					}
				}
				record.Files = applied;
				try
				{
					File.WriteAllText(recordPath, SerializeRecord(record));
				}
				catch
				{
				}
				fixIndex.Add(appId, fixId, gameName, installDir, record.AppliedAt, record.Files.Count);
				if (failed > 0)
				{
					string err = string.Format(Strings.Fixes_Toast_PartiallyApplied_Body, failed);
					toast.Show(Strings.Fixes_Toast_PartiallyApplied, err, error: true);
					return new JobResult(Ok: false, err);
				}
				string message = string.Format(Strings.Fixes_Toast_FixApplied_Body, gameName);
				toast.Show(Strings.Fixes_Toast_FixApplied, message);
				return new JobResult(Ok: true, message, installDir);
			}
		}
		catch (Exception ex4)
		{
			toast.Show(Strings.Fixes_Toast_CouldntApply, ex4.Message, error: true);
			return new JobResult(Ok: false, ex4.Message);
		}
		finally
		{
			DeleteStaged(file.FilePath);
		}
	}

	private DenuvoFixRecordEntry ApplySingleFixFile(string relPath, string dest, string? bakRel, ZipArchiveEntry entry, string fixDir)
	{
		DenuvoFixRecordEntry recordEntry;
		if (bakRel != null)
		{
			string bakAbs = Path.Combine(fixDir, bakRel);
			if (!File.Exists(bakAbs))
			{
				Directory.CreateDirectory(Path.GetDirectoryName(bakAbs)!);
				File.Copy(dest, bakAbs, overwrite: false);
			}
			recordEntry = new DenuvoFixRecordEntry
			{
				RelativePath = relPath,
				Action = "modified",
				BackupPath = bakRel,
				HashBefore = FileHash.Sha256(dest)
			};
		}
		else
		{
			recordEntry = new DenuvoFixRecordEntry
			{
				RelativePath = relPath,
				Action = "added"
			};
		}
		Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
		entry.ExtractToFile(dest, overwrite: true);
		recordEntry.HashAfter = FileHash.Sha256(dest);
		return recordEntry;
	}

	private static string SerializeRecord(DenuvoFixRecord record)
	{
		return JsonSerializer.Serialize(record, new JsonSerializerOptions
		{
			WriteIndented = true
		});
	}

	internal static string SafeFixKey(string fixId)
	{
		return string.Concat(fixId.Select((char ch) => (!Enumerable.Contains(Path.GetInvalidFileNameChars(), ch)) ? ch : '_'));
	}

	internal static string GetFixRecordPath(string installDir, string fixId)
	{
		return Path.Combine(installDir, ".datajackui-fix", SafeFixKey(fixId) + ".json");
	}

	private static string? ResolveInside(string root, string relative)
	{
		try
		{
			string rootFull = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
			string full = Path.GetFullPath(Path.Combine(rootFull, relative));
			return full.StartsWith(rootFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? full : null;
		}
		catch
		{
			return null;
		}
	}

	internal static DenuvoFixRecord? ReadFixRecord(string recordPath)
	{
		try
		{
			if (!File.Exists(recordPath))
			{
				return null;
			}
			return JsonSerializer.Deserialize<DenuvoFixRecord>(File.ReadAllText(recordPath), JsonOpts);
		}
		catch
		{
			return null;
		}
	}

	public bool HasAppliedFix(long appId, string? specificFixId = null)
	{
		try
		{
			string? installDir = library.GetInstallDir(appId);
			if (string.IsNullOrEmpty(installDir) || !Directory.Exists(installDir))
			{
				return false;
			}
			if (!string.IsNullOrEmpty(specificFixId))
			{
				return File.Exists(GetFixRecordPath(installDir, specificFixId));
			}
			string fixDir = Path.Combine(installDir, ".datajackui-fix");
			return Directory.Exists(fixDir) && Directory.EnumerateFiles(fixDir, "*.json").Any();
		}
		catch
		{
			return false;
		}
	}

	public JobResult RevertGameFix(long appId, string? fixId, string gameName)
	{
		try
		{
			string? installDir = library.GetInstallDir(appId);
			if (installDir == null)
			{
				string err = string.Format(Strings.Fixes_Toast_GameNotFound_Body, gameName);
				toast.Show(Strings.Fixes_Toast_GameNotFound, err, error: true);
				return new JobResult(Ok: false, err);
			}
			if (string.IsNullOrEmpty(fixId))
			{
				string fixDir = Path.Combine(installDir, ".datajackui-fix");
				if (Directory.Exists(fixDir))
				{
					string[] recordFiles = Directory.GetFiles(fixDir, "*.json");
					if (recordFiles.Length != 0)
					{
						DenuvoFixRecord? rec = ReadFixRecord(recordFiles[0]);
						fixId = ((rec == null || string.IsNullOrEmpty(rec.FixId)) ? Path.GetFileNameWithoutExtension(recordFiles[0]) : rec.FixId);
					}
				}
			}
			if (string.IsNullOrEmpty(fixId))
			{
				string err2 = Strings.Fixes_Revert_NoRecord;
				toast.Show(Strings.Fixes_Revert_Failed, err2, error: true);
				return new JobResult(Ok: false, err2);
			}
			return RevertDenuvoFix(appId, fixId, gameName);
		}
		catch (Exception ex)
		{
			toast.Show(Strings.Fixes_Revert_Failed, ex.Message, error: true);
			return new JobResult(Ok: false, ex.Message);
		}
	}

	public JobResult RevertDenuvoFix(long appId, string fixId, string gameName)
	{
		try
		{
			string? installDir = library.GetInstallDir(appId);
			if (installDir == null)
			{
				string err = string.Format(Strings.Fixes_Toast_GameNotFound_Body, gameName);
				toast.Show(Strings.Fixes_Toast_GameNotFound, err, error: true);
				return new JobResult(Ok: false, err);
			}
			string recordPath = GetFixRecordPath(installDir, fixId);
			DenuvoFixRecord? record = ReadFixRecord(recordPath);
			if (record == null)
			{
				string err2 = Strings.Fixes_Revert_NoRecord;
				toast.Show(Strings.Fixes_Revert_Failed, err2, error: true);
				return new JobResult(Ok: false, err2);
			}
			int restored = 0;
			int deleted = 0;
			int errors = 0;
			int conflicts = 0;
			string? conflictFile = null;
			foreach (DenuvoFixRecordEntry entry in record.Files)
			{
				RevertSingleEntry(entry, installDir, ref restored, ref deleted, ref errors, ref conflicts, ref conflictFile);
			}
			if (conflicts > 0)
			{
				string conflictErr = string.Format(Strings.Fixes_Revert_Conflict_Body, conflictFile, conflicts);
				toast.Show(Strings.Fixes_Revert_Conflict, conflictErr, error: true);
				return new JobResult(Ok: false, conflictErr);
			}
			if (errors > 0)
			{
				string err3 = string.Format(Strings.Fixes_Revert_Partial_Body, errors);
				toast.Show(Strings.Fixes_Revert_Partial, err3, error: true);
				return new JobResult(Ok: false, err3);
			}
			string backupDir = Path.Combine(installDir, ".datajackui-fix", SafeFixKey(fixId));
			try
			{
				if (Directory.Exists(backupDir))
				{
					Directory.Delete(backupDir, recursive: true);
				}
			}
			catch
			{
			}
			try
			{
				if (File.Exists(recordPath))
				{
					File.Delete(recordPath);
				}
			}
			catch
			{
			}
			fixIndex.Remove(appId, fixId);
			string message = string.Format(Strings.Fixes_Revert_Done_Body, restored, deleted);
			toast.Show(Strings.Fixes_Revert_Done, message);
			return new JobResult(Ok: true, message, installDir);
		}
		catch (Exception ex)
		{
			toast.Show(Strings.Fixes_Revert_Failed, ex.Message, error: true);
			return new JobResult(Ok: false, ex.Message);
		}
	}

	private void RevertSingleEntry(DenuvoFixRecordEntry entry, string installDir, ref int restored, ref int deleted, ref int errors, ref int conflicts, ref string? conflictFile)
	{
		string? dest = ResolveInside(installDir, entry.RelativePath);
		if (dest == null)
		{
			errors++;
			return;
		}
		try
		{
			if (entry.Action == "modified")
			{
				string? bakRel = entry.BackupPath;
				if (bakRel != null)
				{
					string? bakAbs = ResolveInside(Path.Combine(installDir, ".datajackui-fix"), bakRel);
					if (bakAbs == null)
					{
						errors++;
					}
					else if (!File.Exists(bakAbs))
					{
						errors++;
					}
					else if (File.Exists(dest) && !FileHash.Matches(dest, entry.HashAfter) && !FileHash.Matches(dest, entry.HashBefore))
					{
						conflicts++;
						if (conflictFile == null)
						{
							conflictFile = entry.RelativePath;
						}
					}
					else
					{
						File.Copy(bakAbs, dest, overwrite: true);
						restored++;
					}
					return;
				}
			}
			if (!(entry.Action == "added") || !File.Exists(dest))
			{
				return;
			}
			if (!FileHash.Matches(dest, entry.HashAfter))
			{
				conflicts++;
				if (conflictFile == null)
				{
					conflictFile = entry.RelativePath;
				}
			}
			else
			{
				File.Delete(dest);
				deleted++;
			}
		}
		catch
		{
			errors++;
		}
	}

	public static bool IsZip(string path)
	{
		try
		{
			using FileStream fs = File.OpenRead(path);
			Span<byte> sig = stackalloc byte[4];
			return fs.Read(sig) == 4 && sig[0] == 80 && sig[1] == 75 && sig[2] == 3 && sig[3] == 4;
		}
		catch
		{
			return false;
		}
	}

	private static bool IsSteamManifest(string path)
	{
		try
		{
			using FileStream fs = File.OpenRead(path);
			Span<byte> sig = stackalloc byte[4];
			return fs.Read(sig) == 4 && sig[0] == 208 && sig[1] == 23 && sig[2] == 246 && sig[3] == 113;
		}
		catch
		{
			return false;
		}
	}

	public static void DeleteStaged(string path)
	{
		MachineProtectionService.SecureDelete(path);
	}
}
