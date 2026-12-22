using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataJackUIGui.Services;

public class LuaVault
{
	private static readonly string DefaultRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui", "luavault");

	private readonly string _root;

	private readonly Func<string?> _stPlugInDir;

	private readonly Func<IEnumerable<string>>? _searchDirs;

	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		WriteIndented = true,
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
	};

	private readonly object _gate = new object();

	public event Action<long>? VaultChanged;

	public LuaVault(SteamService steam)
		: this(() => steam.PreferredLuaDir ?? steam.StPlugInDir, DefaultRoot, () => steam.LuaSearchDirs)
	{
	}

	internal LuaVault(Func<string?> stPlugInDir, string root, Func<IEnumerable<string>>? searchDirs = null)
	{
		_stPlugInDir = stPlugInDir;
		_root = root;
		_searchDirs = searchDirs;
	}

	private string AppDir(long appId)
	{
		return Path.Combine(_root, appId.ToString());
	}

	private string IndexPath(long appId)
	{
		return Path.Combine(AppDir(appId), "index.json");
	}

	private string VariantPath(long appId, string hash)
	{
		return Path.Combine(AppDir(appId), hash + ".lua");
	}

	public string? LivePath(long appId)
	{
		if (_searchDirs != null)
		{
			foreach (string searchDir in _searchDirs())
			{
				if (!string.IsNullOrWhiteSpace(searchDir))
				{
					string candidate = Path.Combine(searchDir, $"{appId}.lua");
					if (File.Exists(candidate))
					{
						return candidate;
					}
				}
			}
		}
		string? defaultDir = _stPlugInDir();
		if (defaultDir == null)
		{
			return null;
		}
		return Path.Combine(defaultDir, $"{appId}.lua");
	}

	public string? BackupLiveLua(long appId, bool overwrite = false)
	{
		string? live = LivePath(appId);
		if (live == null || !File.Exists(live))
		{
			return null;
		}
		string backup = Path.ChangeExtension(live, ".datalua");
		try
		{
			if (overwrite || !File.Exists(backup))
			{
				File.Copy(live, backup, overwrite: true);
			}
			return backup;
		}
		catch
		{
			return null;
		}
	}

	public IReadOnlyList<LuaVariant> GetVariants(long appId)
	{
		lock (_gate)
		{
			return LoadIndex(appId).Variants.OrderByDescending((LuaVariant v) => v.CapturedAt).ToList();
		}
	}

	public string? GetActiveHash(long appId)
	{
		string? path = LivePath(appId);
		if (path == null || !File.Exists(path))
		{
			return null;
		}
		return HashFile(path);
	}

	public bool HasVariants(long appId)
	{
		return HasStoredVariants(appId);
	}

	private bool HasStoredVariants(long appId)
	{
		lock (_gate)
		{
			return LoadIndex(appId).Variants.Count > 0;
		}
	}

	public LuaVariant? GetActiveVariant(long appId)
	{
		string? hash = GetActiveHash(appId);
		if (hash != null)
		{
			return GetVariants(appId).FirstOrDefault((LuaVariant v) => v.Hash == hash);
		}
		return null;
	}

	public IEnumerable<(long AppId, string BuildId, string Path)> EnumerateLooseBuildLuas()
	{
		IEnumerable<string> enumerable;
		if (_searchDirs == null)
		{
			string? d = _stPlugInDir();
			if (d == null)
			{
				enumerable = Enumerable.Empty<string>();
			}
			else
			{
				IEnumerable<string> enumerable2 = new[] { d };
				enumerable = enumerable2;
			}
		}
		else
		{
			enumerable = _searchDirs();
		}
		IEnumerable<string> dirs = enumerable;
		HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string dir in dirs)
		{
			if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
			{
				continue;
			}
			foreach (string path in Directory.EnumerateFiles(dir, "*_*.lua"))
			{
				if (!seen.Add(path))
				{
					continue;
				}
				long? appId = LuaInstaller.AppIdFromFileName(path);
				string? buildId = LuaInstaller.BuildIdFromFileName(path);
				if (appId.HasValue)
				{
					long id = appId.GetValueOrDefault();
					if (buildId != null)
					{
						yield return (AppId: id, BuildId: buildId, Path: path);
					}
				}
			}
		}
	}

	public void AdoptLooseBuildLuas(long appId)
	{
		foreach (var (id, buildId, path) in EnumerateLooseBuildLuas())
		{
			if (id == appId)
			{
				Capture(appId, path, "build", buildId);
			}
		}
	}

	public LuaVariant? ApplyBuildIfNothingLive(long appId)
	{
		if (GetActiveHash(appId) != null)
		{
			return null;
		}
		LuaVariant? build = GetVariants(appId).FirstOrDefault((LuaVariant v) => v.BuildId != null);
		if (build is null)
		{
			return null;
		}
		if (!Apply(appId, build))
		{
			return null;
		}
		return build;
	}

	public IReadOnlyList<long> AppsWithVariants()
	{
		try
		{
			if (!Directory.Exists(_root))
			{
				return Array.Empty<long>();
			}
			return (from d in Directory.EnumerateDirectories(_root)
				select (!long.TryParse(Path.GetFileName(d), out var result)) ? 0 : result into id
				where id > 0 && HasStoredVariants(id)
				select id).ToList();
		}
		catch
		{
			return Array.Empty<long>();
		}
	}

	public string ReadText(long appId, string hash)
	{
		try
		{
			string path = VariantPath(appId, hash);
			return File.Exists(path) ? File.ReadAllText(path) : "";
		}
		catch
		{
			return "";
		}
	}

	public string ReadLiveText(long appId)
	{
		try
		{
			string? path = LivePath(appId);
			return (path != null && File.Exists(path)) ? File.ReadAllText(path) : "";
		}
		catch
		{
			return "";
		}
	}

	public LuaVariant? Capture(long appId, string luaPath, string kind, string? buildId = null, string? source = null)
	{
		try
		{
			if (!File.Exists(luaPath))
			{
				return null;
			}
			string hash = HashFile(luaPath);
			bool changed;
			LuaVariant result;
			lock (_gate)
			{
				VaultIndex index = LoadIndex(appId);
				LuaVariant? existing = index.Variants.FirstOrDefault((LuaVariant v) => v.Hash == hash);
				if (existing is not null)
				{
					changed = existing.BuildId == null && buildId != null;
					if (!changed)
					{
						return existing;
					}
					result = existing with
					{
						BuildId = buildId,
						Kind = "build",
						Source = (existing.Source ?? source)
					};
					index.Variants[index.Variants.IndexOf(existing)] = result;
				}
				else
				{
					Directory.CreateDirectory(AppDir(appId));
					File.Copy(luaPath, VariantPath(appId, hash), overwrite: true);
					result = Describe(appId, luaPath, hash, kind, buildId, source);
					index.Variants.Add(result);
					changed = true;
				}
				SaveIndex(appId, index);
			}
			if (changed)
			{
				this.VaultChanged?.Invoke(appId);
			}
			return result;
		}
		catch
		{
			return null;
		}
	}

	public void SyncDefaultFromLive(long appId)
	{
		if (SyncDefaultFromLiveCore(appId))
		{
			this.VaultChanged?.Invoke(appId);
		}
	}

	private bool SyncDefaultFromLiveCore(long appId)
	{
		try
		{
			string? live = LivePath(appId);
			if (live == null || !File.Exists(live))
			{
				return false;
			}
			string liveHash = HashFile(live);
			lock (_gate)
			{
				VaultIndex index = LoadIndex(appId);
				bool changed = CollapseDefaults(appId, index, liveHash);
				bool num = index.Variants.Any((LuaVariant v) => v.Hash == liveHash);
				bool editPending = index.EditBaseHash != null;
				if (!num && !editPending)
				{
					foreach (LuaVariant old in index.Variants.Where((LuaVariant v) => v.Kind == "default" && v.Hash != liveHash).ToList())
					{
						index.Variants.Remove(old);
						DeleteVariantFile(appId, old.Hash);
					}
					Directory.CreateDirectory(AppDir(appId));
					File.Copy(live, VariantPath(appId, liveHash), overwrite: true);
					index.Variants.Add(Describe(appId, live, liveHash, "default", null, null));
					changed = true;
				}
				if (changed)
				{
					SaveIndex(appId, index);
				}
				return changed;
			}
		}
		catch
		{
			return false;
		}
	}

	private bool CollapseDefaults(long appId, VaultIndex index, string? liveHash)
	{
		List<LuaVariant> defaults = index.Variants.Where((LuaVariant luaVariant) => luaVariant.Kind == "default").ToList();
		if (defaults.Count <= 1)
		{
			return false;
		}
		LuaVariant keep = defaults.FirstOrDefault((LuaVariant luaVariant) => luaVariant.Hash == liveHash) ?? defaults.OrderByDescending((LuaVariant luaVariant) => luaVariant.CapturedAt).First();
		foreach (LuaVariant v in defaults.Where((LuaVariant luaVariant) => luaVariant != keep && luaVariant.Hash != liveHash))
		{
			index.Variants.Remove(v);
			DeleteVariantFile(appId, v.Hash);
		}
		return true;
	}

	private void DeleteVariantFile(long appId, string hash)
	{
		try
		{
			File.Delete(VariantPath(appId, hash));
		}
		catch
		{
		}
	}

	public bool Apply(long appId, LuaVariant variant)
	{
		string? live = LivePath(appId);
		string source = VariantPath(appId, variant.Hash);
		if (live == null || !File.Exists(source))
		{
			return false;
		}
		try
		{
			SyncDefaultFromLiveCore(appId);
			Directory.CreateDirectory(Path.GetDirectoryName(live)!);
			File.Copy(source, live, overwrite: true);
			StampNow(live);
			SetEditBase(appId, null);
			this.VaultChanged?.Invoke(appId);
			return true;
		}
		catch
		{
			return false;
		}
	}

	public bool WriteLive(long appId, string text)
	{
		string? live = LivePath(appId);
		if (live == null)
		{
			return false;
		}
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(live)!);
			File.WriteAllText(live, text);
			StampNow(live);
			this.VaultChanged?.Invoke(appId);
			return true;
		}
		catch
		{
			return false;
		}
	}

	public LuaVariant? SaveText(long appId, string text, string? label)
	{
		string tmp = Path.Combine(Path.GetTempPath(), $"luavault_{Guid.NewGuid():N}.lua");
		try
		{
			File.WriteAllText(tmp, text);
			LuaVariant? variant = Capture(appId, tmp, "preset");
			if (variant is null)
			{
				return null;
			}
			SetEditBase(appId, null);
			if (!string.IsNullOrWhiteSpace(label))
			{
				Rename(appId, variant.Hash, label);
				return variant with
				{
					Label = label
				};
			}
			return variant;
		}
		catch
		{
			return null;
		}
		finally
		{
			try
			{
				File.Delete(tmp);
			}
			catch
			{
			}
		}
	}

	public string? GetEditBase(long appId)
	{
		lock (_gate)
		{
			return LoadIndex(appId).EditBaseHash;
		}
	}

	public void SetEditBase(long appId, string? hash)
	{
		lock (_gate)
		{
			VaultIndex index = LoadIndex(appId);
			if (!(index.EditBaseHash == hash))
			{
				index.EditBaseHash = hash;
				SaveIndex(appId, index);
			}
		}
	}

	public LuaVariant? UpdateVariant(long appId, string oldHash, string text)
	{
		string tmp = Path.Combine(Path.GetTempPath(), $"luavault_{Guid.NewGuid():N}.lua");
		try
		{
			File.WriteAllText(tmp, text);
			string newHash = HashFile(tmp);
			LuaVariant result;
			lock (_gate)
			{
				VaultIndex index = LoadIndex(appId);
				int i = index.Variants.FindIndex((LuaVariant v) => v.Hash == oldHash);
				if (i < 0)
				{
					return null;
				}
				LuaVariant old = index.Variants[i];
				int existing = index.Variants.FindIndex((LuaVariant v) => v.Hash == newHash);
				if (existing >= 0 && existing != i)
				{
					index.Variants.RemoveAt(i);
					result = index.Variants.First((LuaVariant v) => v.Hash == newHash);
				}
				else
				{
					Directory.CreateDirectory(AppDir(appId));
					File.Copy(tmp, VariantPath(appId, newHash), overwrite: true);
					result = Describe(appId, tmp, newHash, old.Kind, old.BuildId, old.Source)with
					{
						Label = old.Label,
						CapturedAt = old.CapturedAt
					};
					index.Variants[i] = result;
				}
				index.EditBaseHash = null;
				SaveIndex(appId, index);
				if (newHash != oldHash)
				{
					DeleteVariantFile(appId, oldHash);
				}
			}
			this.VaultChanged?.Invoke(appId);
			return result;
		}
		catch
		{
			return null;
		}
		finally
		{
			try
			{
				File.Delete(tmp);
			}
			catch
			{
			}
		}
	}

	public void Rename(long appId, string hash, string? label)
	{
		lock (_gate)
		{
			VaultIndex index = LoadIndex(appId);
			int i = index.Variants.FindIndex((LuaVariant v) => v.Hash == hash);
			if (i < 0)
			{
				return;
			}
			index.Variants[i] = index.Variants[i]with
			{
				Label = (string.IsNullOrWhiteSpace(label) ? null : label.Trim())
			};
			SaveIndex(appId, index);
		}
		this.VaultChanged?.Invoke(appId);
	}

	public bool Delete(long appId, string hash)
	{
		if (GetActiveHash(appId) == hash)
		{
			return false;
		}
		lock (_gate)
		{
			VaultIndex index = LoadIndex(appId);
			if (index.Variants.RemoveAll((LuaVariant v) => v.Hash == hash) == 0)
			{
				return false;
			}
			SaveIndex(appId, index);
		}
		DeleteVariantFile(appId, hash);
		this.VaultChanged?.Invoke(appId);
		return true;
	}

	private static LuaVariant Describe(long appId, string luaPath, string hash, string kind, string? buildId, string? source)
	{
		LuaContents? lua = LuaFileParser.Parse(luaPath, appId);
		Dictionary<string, string> pins = lua?.ActivePins.ToDictionary<KeyValuePair<long, string>, string, string>((KeyValuePair<long, string> p) => p.Key.ToString(), (KeyValuePair<long, string> p) => p.Value) ?? new Dictionary<string, string>();
		return new LuaVariant(hash, (buildId != null) ? "build" : kind, buildId, null, DateTime.UtcNow, source, pins, lua?.DepotCount ?? 0, lua?.DlcCount ?? 0);
	}

	public static string HashFile(string path)
	{
		using FileStream stream = File.OpenRead(path);
		return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
	}

	public static string HashText(string text)
	{
		return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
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

	private VaultIndex LoadIndex(long appId)
	{
		try
		{
			string path = IndexPath(appId);
			if (File.Exists(path))
			{
				VaultIndex? loaded = JsonSerializer.Deserialize<VaultIndex>(File.ReadAllText(path), JsonOpts);
				if (loaded != null)
				{
					return loaded;
				}
			}
			string bak = path + ".bak";
			if (File.Exists(bak))
			{
				VaultIndex? fromBak = JsonSerializer.Deserialize<VaultIndex>(File.ReadAllText(bak), JsonOpts);
				if (fromBak != null)
				{
					return fromBak;
				}
			}
		}
		catch
		{
		}
		return new VaultIndex
		{
			AppId = appId
		};
	}

	private void SaveIndex(long appId, VaultIndex index)
	{
		index.AppId = appId;
		string path = IndexPath(appId);
		string tmp = path + ".tmp";
		Directory.CreateDirectory(AppDir(appId));
		File.WriteAllText(tmp, JsonSerializer.Serialize(index, JsonOpts));
		try
		{
			if (File.Exists(path))
			{
				File.Copy(path, path + ".bak", overwrite: true);
			}
		}
		catch
		{
		}
		File.Move(tmp, path, overwrite: true);
	}
}
