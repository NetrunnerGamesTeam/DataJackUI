using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace DataJackUIGui.Services;

public static class ManifestFile
{
	private const uint PayloadMagic = 1911953360u;

	private const uint MetadataMagic = 524817086u;

	private const uint EofMagic = 851711403u;

	private const int FieldDepotId = 1;

	private const int FieldGidManifest = 2;

	private const int FieldFilenamesEncrypted = 4;

	private const int FieldSizeOnDisk = 5;

	public static ManifestInfo? TryRead(string? path)
	{
		if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
		{
			return null;
		}
		try
		{
			using FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			if (IsZippedManifest(fs))
			{
				return ParseMetadata(FindSection(Unwrap(File.ReadAllBytes(path)), 524817086u));
			}
			return FindAndParseMetadata(fs);
		}
		catch
		{
			return null;
		}
	}

	private static bool IsZippedManifest(FileStream fs)
	{
		Span<byte> peek = stackalloc byte[2];
		bool result = fs.Read(peek) == 2 && peek[0] == 80 && peek[1] == 75;
		fs.Position = 0L;
		return result;
	}

	private static ManifestInfo? FindAndParseMetadata(FileStream fs)
	{
		byte[] header = new byte[8];
		while (fs.Position + 8 <= fs.Length)
		{
			if (fs.Read(header, 0, 8) != 8)
			{
				return null;
			}
			uint magic = BinaryPrimitives.ReadUInt32LittleEndian(header);
			uint len = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4));
			if (magic == 851711403)
			{
				break;
			}
			if (len > int.MaxValue || fs.Position + len > fs.Length)
			{
				return null;
			}
			if (magic != 524817086)
			{
				fs.Position += len;
				continue;
			}
			byte[] meta = new byte[len];
			if (fs.ReadAtLeast(meta, (int)len, throwOnEndOfStream: false) != (int)len)
			{
				return null;
			}
			return ParseMetadata(meta);
		}
		return null;
	}

	private static ManifestInfo? ParseMetadata(byte[]? meta)
	{
		if (meta == null)
		{
			return null;
		}
		long depotId = 0L;
		long size = 0L;
		ulong gid = 0uL;
		bool encrypted = false;
		int o = 0;
		while (o < meta.Length)
		{
			if (!ReadTag(meta, ref o, out var field, out var wire))
			{
				return null;
			}
			if (wire == 0)
			{
				if (!ReadVarint(meta, ref o, out var v))
				{
					return null;
				}
				switch (field)
				{
				case 1:
					depotId = (long)v;
					break;
				case 2:
					gid = v;
					break;
				case 4:
					encrypted = v != 0;
					break;
				case 5:
					size = (long)v;
					break;
				}
			}
			else if (!SkipField(meta, ref o, wire))
			{
				return null;
			}
		}
		return new ManifestInfo(depotId, encrypted, size, gid);
	}

	public static bool Matches(string? path, long depotId, string manifestId)
	{
		ManifestInfo? manifestInfo = TryRead(path);
		if (manifestInfo.HasValue)
		{
			ManifestInfo info = manifestInfo.GetValueOrDefault();
			if (info.DepotId == depotId && ulong.TryParse(manifestId, out var gid))
			{
				return info.GidManifest == gid;
			}
		}
		return false;
	}

	public static bool KeyLooksValid(string? path, byte[] key)
	{
		if (string.IsNullOrWhiteSpace(path) || !File.Exists(path) || key.Length != 32)
		{
			return true;
		}
		ManifestInfo? manifestInfo = TryRead(path);
		if (!manifestInfo.HasValue || !manifestInfo.GetValueOrDefault().FilenamesEncrypted)
		{
			return true;
		}
		try
		{
			byte[]? payload = FindSection(Unwrap(File.ReadAllBytes(path)), 1911953360u);
			if (payload == null)
			{
				return true;
			}
			string? name = FirstFilename(payload);
			if (name == null)
			{
				return true;
			}
			byte[] cipher;
			try
			{
				cipher = Convert.FromBase64String(name);
			}
			catch (FormatException)
			{
				return true;
			}
			if (cipher.Length <= 16 || cipher.Length % 16 != 0)
			{
				return true;
			}
			return TryDecryptName(cipher, key);
		}
		catch
		{
			return true;
		}
	}

	private static bool TryDecryptName(byte[] cipher, byte[] key)
	{
		using Aes ecb = Aes.Create();
		ecb.Key = key;
		ecb.Mode = CipherMode.ECB;
		ecb.Padding = PaddingMode.None;
		byte[] iv = ecb.CreateDecryptor().TransformFinalBlock(cipher, 0, 16);
		using Aes cbc = Aes.Create();
		cbc.Key = key;
		cbc.IV = iv;
		cbc.Mode = CipherMode.CBC;
		cbc.Padding = PaddingMode.PKCS7;
		try
		{
			byte[] array = cbc.CreateDecryptor().TransformFinalBlock(cipher, 16, cipher.Length - 16);
			foreach (byte b in array)
			{
				if (b < 32 && b != 0)
				{
					return false;
				}
			}
			return true;
		}
		catch (CryptographicException)
		{
			return false;
		}
	}

	private static byte[] Unwrap(byte[] data)
	{
		if (data.Length < 2 || data[0] != 80 || data[1] != 75)
		{
			return data;
		}
		using ZipArchive zip = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
		ZipArchiveEntry? entry = zip.Entries.FirstOrDefault();
		if (entry == null)
		{
			return data;
		}
		using Stream s = entry.Open();
		using MemoryStream buf = new MemoryStream();
		s.CopyTo(buf);
		return buf.ToArray();
	}

	private static byte[]? FindSection(byte[] data, uint magic)
	{
		int o = 0;
		while (o + 8 <= data.Length)
		{
			uint m = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(o));
			int len = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(o + 4));
			o += 8;
			if (m == 851711403 || len < 0 || o + len > data.Length)
			{
				break;
			}
			if (m == magic)
			{
				return data[o..(o + len)];
			}
			o += len;
		}
		return null;
	}

	private static string? FirstFilename(byte[] payload)
	{
		int o = 0;
		while (o < payload.Length)
		{
			if (!ReadTag(payload, ref o, out var field, out var wire))
			{
				return null;
			}
			if (field == 1 && wire == 2)
			{
				return ParseFileMapping(payload, ref o);
			}
			if (!SkipField(payload, ref o, wire))
			{
				return null;
			}
		}
		return null;
	}

	private static string? ParseFileMapping(byte[] payload, ref int o)
	{
		if (!ReadVarint(payload, ref o, out var len))
		{
			return null;
		}
		int end = o + (int)len;
		if (end > payload.Length)
		{
			return null;
		}
		while (o < end)
		{
			if (!ReadTag(payload, ref o, out var f2, out var w2))
			{
				return null;
			}
			if (f2 == 1 && w2 == 2)
			{
				if (!ReadVarint(payload, ref o, out var n))
				{
					return null;
				}
				if (o + (int)n > payload.Length)
				{
					return null;
				}
				string result = Encoding.UTF8.GetString(payload, o, (int)n);
				o += (int)n;
				return result;
			}
			if (!SkipField(payload, ref o, w2))
			{
				return null;
			}
		}
		o = end;
		return null;
	}

	private static bool ReadTag(byte[] d, ref int o, out int field, out int wire)
	{
		field = (wire = 0);
		if (!ReadVarint(d, ref o, out var tag))
		{
			return false;
		}
		field = (int)(tag >> 3);
		wire = (int)(tag & 7);
		return true;
	}

	private static bool ReadVarint(byte[] d, ref int o, out ulong value)
	{
		value = 0uL;
		int shift = 0;
		while (o < d.Length)
		{
			byte b = d[o++];
			value |= (ulong)((long)(b & 0x7F) << shift);
			if ((b & 0x80) == 0)
			{
				return true;
			}
			shift += 7;
			if (shift > 63)
			{
				return false;
			}
		}
		return false;
	}

	private static bool SkipField(byte[] d, ref int o, int wire)
	{
		switch (wire)
		{
		case 0:
		{
			ulong value;
			return ReadVarint(d, ref o, out value);
		}
		case 1:
			o += 8;
			return o <= d.Length;
		case 5:
			o += 4;
			return o <= d.Length;
		case 2:
		{
			if (!ReadVarint(d, ref o, out var len))
			{
				return false;
			}
			o += (int)len;
			return o <= d.Length;
		}
		default:
			return false;
		}
	}
}
