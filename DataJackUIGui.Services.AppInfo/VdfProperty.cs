using System.Text;

namespace DataJackUIGui.Services.AppInfo;

public sealed class VdfProperty(string name, VdfType type, object value)
{
	public string Name { get; set; } = name;

	public VdfType Type { get; } = type;

	public object Value { get; set; } = value;

	public VdfTable? AsTable()
	{
		return Value as VdfTable;
	}

	public string AsText()
	{
		object? obj;
		if (!(Value is byte[] b))
		{
			obj = Value?.ToString();
			if (obj == null)
			{
				return "";
			}
		}
		else
		{
			obj = Encoding.UTF8.GetString(b);
		}
		return (string)obj;
	}

	public static VdfProperty Text(string name, string value)
	{
		return new VdfProperty(name, VdfType.String, Encoding.UTF8.GetBytes(value));
	}

	public static VdfProperty Table(string name, VdfTable value)
	{
		return new VdfProperty(name, VdfType.Table, value);
	}
}
