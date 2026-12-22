using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace DataJackUIGui.Services.AppInfo;

public static class BinaryVdf
{
	public static VdfTable Read(Stream s, IReadOnlyList<string> strings, bool indexedKeys)
	{
		VdfTable table = new VdfTable();
		while (true)
		{
			int marker = s.ReadByte();
			if (marker < 0 || marker == 8 || marker == 11)
			{
				break;
			}
			VdfType type = (VdfType)marker;
			string name = (indexedKeys ? strings[(int)ReadUInt32(s)] : ReadCString(s));
			object obj;
			switch (type)
			{
			case VdfType.Table:
				obj = Read(s, strings, indexedKeys);
				break;
			case VdfType.String:
				obj = ReadCStringBytes(s);
				break;
			case VdfType.Int32:
			case VdfType.Pointer:
			case VdfType.Color:
				obj = ReadInt32(s);
				break;
			case VdfType.UInt64:
				obj = ReadUInt64(s);
				break;
			case VdfType.Int64:
				obj = ReadInt64(s);
				break;
			case VdfType.Float:
				obj = BitConverter.ToSingle(ReadExactly(s, 4));
				break;
			default:
				throw new InvalidDataException($"Unsupported VDF value type 0x{marker:X2}");
			}
			object value = obj;
			table.Items.Add(new VdfProperty(name, type, value));
		}
		return table;
	}

	public static void Write(Stream s, VdfTable table, Func<string, uint> intern, bool indexedKeys)
	{
		foreach (VdfProperty p in table.Items)
		{
			s.WriteByte((byte)p.Type);
			if (indexedKeys)
			{
				WriteUInt32(s, intern(p.Name));
			}
			else
			{
				WriteCString(s, Encoding.UTF8.GetBytes(p.Name));
			}
			switch (p.Type)
			{
			case VdfType.Table:
				Write(s, (VdfTable)p.Value, intern, indexedKeys);
				break;
			case VdfType.String:
				WriteCString(s, (byte[])p.Value);
				break;
			case VdfType.Int32:
			case VdfType.Pointer:
			case VdfType.Color:
				WriteInt32(s, (int)p.Value);
				break;
			case VdfType.UInt64:
				s.Write(BitConverter.GetBytes((ulong)p.Value));
				break;
			case VdfType.Int64:
				s.Write(BitConverter.GetBytes((long)p.Value));
				break;
			case VdfType.Float:
				s.Write(BitConverter.GetBytes((float)p.Value));
				break;
			default:
				throw new InvalidDataException($"Can't serialize VDF type {p.Type}");
			}
		}
		s.WriteByte(8);
	}

	public static byte[] ReadExactly(Stream s, int count)
	{
		byte[] buffer = new byte[count];
		s.ReadExactly(buffer);
		return buffer;
	}

	public static uint ReadUInt32(Stream s)
	{
		return BitConverter.ToUInt32(ReadExactly(s, 4));
	}

	public static int ReadInt32(Stream s)
	{
		return BitConverter.ToInt32(ReadExactly(s, 4));
	}

	public static ulong ReadUInt64(Stream s)
	{
		return BitConverter.ToUInt64(ReadExactly(s, 8));
	}

	public static long ReadInt64(Stream s)
	{
		return BitConverter.ToInt64(ReadExactly(s, 8));
	}

	public static void WriteUInt32(Stream s, uint v)
	{
		s.Write(BitConverter.GetBytes(v));
	}

	public static void WriteInt32(Stream s, int v)
	{
		s.Write(BitConverter.GetBytes(v));
	}

	public static byte[] ReadCStringBytes(Stream s)
	{
		MemoryStream buffer = new MemoryStream();
		int b;
		while ((b = s.ReadByte()) > 0)
		{
			buffer.WriteByte((byte)b);
		}
		return buffer.ToArray();
	}

	public static string ReadCString(Stream s)
	{
		return Encoding.UTF8.GetString(ReadCStringBytes(s));
	}

	public static void WriteCString(Stream s, byte[] raw)
	{
		s.Write(raw);
		s.WriteByte(0);
	}
}
