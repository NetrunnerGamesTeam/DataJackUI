using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace DataJackUIGui.Services;

public class DepotCacheMigrationService(SteamService steam, ILogger<DepotCacheMigrationService> log)
{
	public Task<DepotCacheMigrationResult> RunAsync(CancellationToken ct = default(CancellationToken))
	{
		return Task.Run(() => Run(ct), ct);
	}

	public DepotCacheMigrationResult Run(CancellationToken ct = default(CancellationToken))
	{
		string? legacyDir = steam.LegacyDepotCacheDir;
		if (legacyDir != null)
		{
			string? realDir = steam.DepotCacheDir;
			if (realDir != null)
			{
				return Migrate(legacyDir, realDir, log, ct);
			}
		}
		return default(DepotCacheMigrationResult);
	}

	public static DepotCacheMigrationResult Migrate(string legacyDir, string realDir, ILogger log, CancellationToken ct = default(CancellationToken))
	{
		if (string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(legacyDir)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(realDir)), StringComparison.OrdinalIgnoreCase))
		{
			return default(DepotCacheMigrationResult);
		}
		string[] files;
		try
		{
			if (!Directory.Exists(legacyDir))
			{
				return default(DepotCacheMigrationResult);
			}
			files = Directory.GetFiles(legacyDir, "*.manifest");
		}
		catch (Exception exception)
		{
			log.LogDebug(exception, "Legacy depotcache at {Dir} is unreadable; skipping migration", legacyDir);
			return default(DepotCacheMigrationResult);
		}
		if (files.Length == 0)
		{
			TryRemoveIfEmpty(legacyDir, log);
			return default(DepotCacheMigrationResult);
		}
		int moved = 0;
		int present = 0;
		int rejected = 0;
		int failed = 0;
		string[] array = files;
		foreach (string src in array)
		{
			if (ct.IsCancellationRequested)
			{
				break;
			}
			ProcessFile(src, realDir, log, ref moved, ref present, ref rejected, ref failed);
		}
		if (moved > 0)
		{
			log.LogInformation("Moved {Moved} stranded manifest(s) from {Legacy} into {Real} ({Present} already there, {Rejected} not valid, {Failed} failed)", moved, legacyDir, realDir, present, rejected, failed);
		}
		else if (failed > 0)
		{
			log.LogDebug("Depotcache migration moved nothing; {Failed} failed", failed);
		}
		TryRemoveIfEmpty(legacyDir, log);
		return new DepotCacheMigrationResult(moved, present, rejected, failed);
	}

	private static void ProcessFile(string src, string realDir, ILogger log, ref int moved, ref int present, ref int rejected, ref int failed)
	{
		string name = Path.GetFileName(src);
		string dest = Path.Combine(realDir, name);
		try
		{
			if (File.Exists(dest))
			{
				present++;
				return;
			}
		}
		catch
		{
			failed++;
			return;
		}
		if (!ParseName(name, out long depotId, out string gid) || !ManifestFile.Matches(src, depotId, gid))
		{
			rejected++;
			return;
		}
		try
		{
			Directory.CreateDirectory(realDir);
			File.Move(src, dest);
			moved++;
		}
		catch (Exception exception)
		{
			failed++;
			log.LogDebug(exception, "Could not move stranded manifest {Name} into {Dir}", name, realDir);
		}
	}

	private static bool ParseName(string fileName, out long depotId, out string gid)
	{
		depotId = 0L;
		gid = "";
		string stem = Path.GetFileNameWithoutExtension(fileName);
		int split = stem.IndexOf('_');
		if (split <= 0 || split == stem.Length - 1)
		{
			return false;
		}
		if (!long.TryParse(stem.Substring(0, split), out depotId))
		{
			return false;
		}
		string text = stem;
		int num = split + 1;
		gid = text.Substring(num, text.Length - num);
		ulong result;
		return ulong.TryParse(gid, out result);
	}

	private static void TryRemoveIfEmpty(string dir, ILogger log)
	{
		try
		{
			if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any())
			{
				Directory.Delete(dir);
			}
		}
		catch (Exception exception)
		{
			log.LogDebug(exception, "Could not remove the empty legacy depotcache at {Dir}", dir);
		}
	}
}
