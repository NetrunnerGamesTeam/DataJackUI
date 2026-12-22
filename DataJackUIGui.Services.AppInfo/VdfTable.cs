using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DataJackUIGui.Services.AppInfo;

public sealed class VdfTable
{
	public List<VdfProperty> Items { get; } = new List<VdfProperty>();

	public VdfProperty? Find(string name)
	{
		return Items.FirstOrDefault((VdfProperty p) => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
	}

	public VdfTable? GetTable(string name)
	{
		return Find(name)?.AsTable();
	}

	public string? GetText(string name)
	{
		return Find(name)?.AsText();
	}

	public VdfTable EnsureTable(string name)
	{
		VdfTable? existing = GetTable(name);
		if (existing != null)
		{
			return existing;
		}
		VdfTable table = new VdfTable();
		Items.Add(VdfProperty.Table(name, table));
		return table;
	}

	public void SetText(string name, string? value)
	{
		if (string.IsNullOrEmpty(value))
		{
			Remove(name);
			return;
		}
		VdfProperty? existing = Find(name);
		if (existing != null)
		{
			existing.Value = Encoding.UTF8.GetBytes(value);
		}
		else
		{
			Items.Add(VdfProperty.Text(name, value));
		}
	}

	public void Remove(string name)
	{
		for (int i = Items.Count - 1; i >= 0; i--)
		{
			if (string.Equals(Items[i].Name, name, StringComparison.OrdinalIgnoreCase))
			{
				Items.RemoveAt(i);
			}
		}
	}

	public VdfTable Clone()
	{
		VdfTable copy = new VdfTable();
		foreach (VdfProperty p in Items)
		{
			object v = p.Value;
			object obj = ((v is VdfTable t) ? t.Clone() : ((!(v is byte[] b)) ? v : b.ToArray()));
			object value = obj;
			copy.Items.Add(new VdfProperty(p.Name, p.Type, value));
		}
		return copy;
	}
}
