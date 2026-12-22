using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DataJackUIGui.Models;
using DataJackUIGui.Services.Downloads;
using Microsoft.Extensions.Logging;

namespace DataJackUIGui.Services;

public class AppliedFixIndexService(SteamLibraryService library, ILogger<AppliedFixIndexService> log)
{
	private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui");

	private static readonly string FilePath = Path.Combine(Dir, "applied-fixes.json");

	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true,
		WriteIndented = true
	};

	private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

	public async Task<IReadOnlyList<AppliedFixIndexEntry>> ListAsync(CancellationToken ct = default(CancellationToken))
	{
		await _gate.WaitAsync(ct);
		try
		{
			AppliedFixIndex appliedFixIndex = Load();
			List<AppliedFixIndexEntry> live = new List<AppliedFixIndexEntry>(appliedFixIndex.Entries.Count);
			bool pruned = false;
			foreach (AppliedFixIndexEntry e in appliedFixIndex.Entries)
			{
				if (!ct.IsCancellationRequested)
				{
					if (RecordExists(e))
					{
						live.Add(e);
					}
					else
					{
						pruned = true;
					}
					continue;
				}
				break;
			}
			if (pruned)
			{
				Save(new AppliedFixIndex
				{
					Entries = live
				});
			}
			return live.OrderByDescending<AppliedFixIndexEntry, string>((AppliedFixIndexEntry appliedFixIndexEntry) => appliedFixIndexEntry.AppliedAt, StringComparer.Ordinal).ToList();
		}
		finally
		{
			_gate.Release();
		}
	}

	public async Task<IReadOnlyList<AppliedFixIndexEntry>> RebuildAsync(CancellationToken ct = default(CancellationToken))
	{
		List<AppliedFixIndexEntry> found = await Task.Run(() => Scan(ct), ct);
		await _gate.WaitAsync(ct);
		try
		{
			Save(new AppliedFixIndex
			{
				Entries = found
			});
		}
		finally
		{
			_gate.Release();
		}
		log.LogDebug("Rebuilt the applied-fix index by scanning: {Count} fix(es)", found.Count);
		return found;
	}

	public void Add(long appId, string fixId, string gameName, string installDir, string appliedAt, int fileCount)
	{
		Mutate(delegate(List<AppliedFixIndexEntry> entries)
		{
			entries.RemoveAll((AppliedFixIndexEntry e) => e.AppId == appId && e.FixId == fixId);
			entries.Add(new AppliedFixIndexEntry
			{
				AppId = appId,
				FixId = fixId,
				GameName = gameName,
				InstallDir = installDir,
				AppliedAt = appliedAt,
				FileCount = fileCount
			});
		});
	}

	public void Remove(long appId, string fixId)
	{
		Mutate(delegate(List<AppliedFixIndexEntry> entries)
		{
			entries.RemoveAll((AppliedFixIndexEntry e) => e.AppId == appId && e.FixId == fixId);
		});
	}

	private void Mutate(Action<List<AppliedFixIndexEntry>> change)
	{
		_gate.Wait();
		try
		{
			AppliedFixIndex index = Load();
			change(index.Entries);
			Save(index);
		}
		catch (Exception exception)
		{
			log.LogDebug(exception, "Could not update the applied-fix index");
		}
		finally
		{
			_gate.Release();
		}
	}

	private static AppliedFixIndex Load()
	{
		try
		{
			if (!File.Exists(FilePath))
			{
				return new AppliedFixIndex();
			}
			return JsonSerializer.Deserialize<AppliedFixIndex>(File.ReadAllText(FilePath), JsonOpts) ?? new AppliedFixIndex();
		}
		catch
		{
			return new AppliedFixIndex();
		}
	}

	private static void Save(AppliedFixIndex index)
	{
		try
		{
			Directory.CreateDirectory(Dir);
			File.WriteAllText(FilePath, JsonSerializer.Serialize(index, JsonOpts));
		}
		catch
		{
		}
	}

	private static bool RecordExists(AppliedFixIndexEntry e)
	{
		try
		{
			return !string.IsNullOrEmpty(e.InstallDir) && File.Exists(ManifestJobFactory.GetFixRecordPath(e.InstallDir, e.FixId));
		}
		catch
		{
			return false;
		}
	}

	private List<AppliedFixIndexEntry> Scan(CancellationToken ct)
	{
		List<AppliedFixIndexEntry> found = new List<AppliedFixIndexEntry>();
		foreach (SteamLibraryService.InstalledGame game in library.EnumerateInstalled())
		{
			if (ct.IsCancellationRequested)
			{
				break;
			}
			string installDir = game.InstallDir;
			string fixDir = Path.Combine(installDir, ".datajackui-fix");
			string[] records;
			try
			{
				if (!Directory.Exists(fixDir))
				{
					continue;
				}
				records = Directory.GetFiles(fixDir, "*.json");
				goto IL_0069;
			}
			catch
			{
			}
			continue;
			IL_0069:
			string[] array = records;
			for (int i = 0; i < array.Length; i++)
			{
				DenuvoFixRecord? record = ManifestJobFactory.ReadFixRecord(array[i]);
				if (record != null && !string.IsNullOrEmpty(record.FixId))
				{
					found.Add(new AppliedFixIndexEntry
					{
						AppId = ((record.AppId != 0L) ? record.AppId : game.AppId),
						FixId = record.FixId,
						GameName = game.Name,
						InstallDir = installDir,
						AppliedAt = record.AppliedAt,
						FileCount = record.Files.Count
					});
				}
			}
		}
		return found;
	}
}
