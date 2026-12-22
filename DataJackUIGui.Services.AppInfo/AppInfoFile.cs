using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace DataJackUIGui.Services.AppInfo;

public sealed class AppInfoFile : IDisposable
{
	public const uint Magic27 = 123094055u;

	public const uint Magic28 = 123094056u;

	public const uint Magic29 = 123094057u;

	private const int Sha1TextOffset = 16;

	private const int ChangeNumberOffset = 36;

	private const int Sha1BinaryOffset = 40;

	private readonly FileStream _file;

	private readonly Dictionary<int, AppInfoEntry> _index = new Dictionary<int, AppInfoEntry>();

	private readonly List<byte[]> _stringBytes = new List<byte[]>();

	private long _appsStart;

	public string Path { get; }

	public uint MagicNumber { get; }

	public uint Universe { get; }

	public List<string> Strings { get; } = new List<string>();

	public bool IndexedKeys => MagicNumber >= 123094057;

	public int MetaLength
	{
		get
		{
			if (MagicNumber < 123094056)
			{
				return 40;
			}
			return 60;
		}
	}

	public IReadOnlyDictionary<int, AppInfoEntry> Entries => _index;

	public AppInfoFile(string path)
	{
		Path = path;
		_file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
		MagicNumber = BinaryVdf.ReadUInt32(_file);
		Universe = BinaryVdf.ReadUInt32(_file);
		uint magicNumber = MagicNumber;
		if (magicNumber - 123094055 > 2)
		{
			throw new AppInfoFormatException($"Unknown appinfo version 0x{MagicNumber:X8}.");
		}
		if (IndexedKeys)
		{
			long tableOffset = BinaryVdf.ReadInt64(_file);
			long resume = _file.Position;
			ReadStringTable(tableOffset);
			_file.Position = resume;
		}
		_appsStart = _file.Position;
		BuildIndex();
	}

	private void ReadStringTable(long offset)
	{
		_file.Position = offset;
		uint count = BinaryVdf.ReadUInt32(_file);
		for (uint i = 0u; i < count; i++)
		{
			byte[] raw = BinaryVdf.ReadCStringBytes(_file);
			_stringBytes.Add(raw);
			Strings.Add(Encoding.UTF8.GetString(raw));
		}
	}

	private void BuildIndex()
	{
		_file.Position = _appsStart;
		while (true)
		{
			long offset = _file.Position;
			byte[] header = new byte[8];
			if (_file.Read(header, 0, 8) < 8)
			{
				break;
			}
			int appId = BitConverter.ToInt32(header, 0);
			if (appId == 0)
			{
				break;
			}
			int size = BitConverter.ToInt32(header, 4);
			uint changeNumber = BitConverter.ToUInt32(BinaryVdf.ReadExactly(_file, MetaLength), 36);
			_index[appId] = new AppInfoEntry(appId, offset, size, changeNumber);
			_file.Position = offset + 8 + size;
		}
	}

	public VdfTable? ReadApp(int appId)
	{
		if (!_index.TryGetValue(appId, out AppInfoEntry? entry))
		{
			return null;
		}
		_file.Position = entry.Offset + 8 + MetaLength;
		return BinaryVdf.Read(_file, Strings, IndexedKeys);
	}

	public VdfTable? ReadAppBody(int appId)
	{
		return ReadApp(appId)?.GetTable("appinfo");
	}

	public void SaveAs(string destination, IReadOnlyDictionary<int, VdfTable> edits)
	{
		List<byte[]> strings = new List<byte[]>(_stringBytes);
		Dictionary<string, uint> lookup = new Dictionary<string, uint>(strings.Count, StringComparer.Ordinal);
		for (int i = 0; i < Strings.Count; i++)
		{
			lookup.TryAdd(Strings[i], (uint)i);
		}
		using (FileStream output = File.Open(destination, FileMode.Create, FileAccess.Write, FileShare.None))
		{
			BinaryVdf.WriteUInt32(output, MagicNumber);
			BinaryVdf.WriteUInt32(output, Universe);
			long tableOffsetPos = output.Position;
			if (IndexedKeys)
			{
				output.Write(BitConverter.GetBytes(0L));
			}
			foreach (AppInfoEntry entry in _index.Values.OrderBy((AppInfoEntry e) => e.Offset))
			{
				_file.Position = entry.Offset + 8;
				byte[] meta = BinaryVdf.ReadExactly(_file, MetaLength);
				if (edits.TryGetValue(entry.AppId, out VdfTable? replacement))
				{
					using MemoryStream blob = new MemoryStream();
					BinaryVdf.Write(blob, replacement, Intern, IndexedKeys);
					byte[] bytes = blob.ToArray();
					if (MagicNumber >= 123094056)
					{
						SHA1.HashData(bytes).CopyTo(meta, 40);
					}
					BinaryVdf.WriteInt32(output, entry.AppId);
					BinaryVdf.WriteInt32(output, meta.Length + bytes.Length);
					output.Write(meta);
					output.Write(bytes);
				}
				else
				{
					BinaryVdf.WriteInt32(output, entry.AppId);
					BinaryVdf.WriteInt32(output, entry.Size);
					output.Write(meta);
					CopyRange(_file, output, entry.Size - MetaLength);
				}
			}
			BinaryVdf.WriteInt32(output, 0);
			if (!IndexedKeys)
			{
				return;
			}
			long tableOffset = output.Position;
			BinaryVdf.WriteInt32(output, strings.Count);
			foreach (byte[] s in strings)
			{
				BinaryVdf.WriteCString(output, s);
			}
			output.Position = tableOffsetPos;
			output.Write(BitConverter.GetBytes(tableOffset));
		}
		uint Intern(string key)
		{
			if (lookup.TryGetValue(key, out var index))
			{
				return index;
			}
			index = (uint)strings.Count;
			strings.Add(Encoding.UTF8.GetBytes(key));
			lookup[key] = index;
			return index;
		}
	}

	private static void CopyRange(Stream from, Stream to, int count)
	{
		byte[] buffer = new byte[81920];
		while (count > 0)
		{
			int read = from.Read(buffer, 0, Math.Min(buffer.Length, count));
			if (read <= 0)
			{
				throw new EndOfStreamException("appinfo.vdf ended mid-app.");
			}
			to.Write(buffer, 0, read);
			count -= read;
		}
	}

	public void Dispose()
	{
		_file.Dispose();
	}
}
