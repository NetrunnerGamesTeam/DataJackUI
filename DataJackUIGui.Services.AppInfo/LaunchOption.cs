using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace DataJackUIGui.Services.AppInfo;

public sealed class LaunchOption
{
	public string Index { get; set; } = "0";

	public string SourceIndex { get; set; } = "";

	public string Executable { get; set; } = "";

	public string Arguments { get; set; } = "";

	public string WorkingDir { get; set; } = "";

	public string Description { get; set; } = "";

	public string Type { get; set; } = "default";

	public string OsList { get; set; } = "";

	public string OsArch { get; set; } = "";

	public string BetaKey { get; set; } = "";

	public string OwnsDlc { get; set; } = "";

	[JsonIgnore]
	public string Summary => string.Join("  ·  ", new string?[3]
	{
		Executable,
		string.IsNullOrWhiteSpace(Arguments) ? null : Arguments,
		string.IsNullOrWhiteSpace(OsList) ? null : OsList
	}.Where((string? s) => !string.IsNullOrWhiteSpace(s)));

	public LaunchOption Clone()
	{
		return (LaunchOption)MemberwiseClone();
	}

	public static LaunchOption FromTable(string index, VdfTable table)
	{
		VdfTable? config = table.GetTable("config");
		return new LaunchOption
		{
			Index = index,
			SourceIndex = index,
			Executable = (table.GetText("executable") ?? ""),
			Arguments = (table.GetText("arguments") ?? ""),
			WorkingDir = (table.GetText("workingdir") ?? ""),
			Description = (table.GetText("description") ?? ""),
			Type = (table.GetText("type") ?? ""),
			OsList = (config?.GetText("oslist") ?? ""),
			OsArch = (config?.GetText("osarch") ?? ""),
			BetaKey = (config?.GetText("BetaKey") ?? ""),
			OwnsDlc = (config?.GetText("ownsdlc") ?? "")
		};
	}

	public VdfTable ToTable(VdfTable? existing = null)
	{
		VdfTable table = existing ?? new VdfTable();
		table.SetText("executable", Executable);
		table.SetText("arguments", Arguments);
		table.SetText("workingdir", WorkingDir);
		table.SetText("description", Description);
		table.SetText("type", Type);
		if (!string.IsNullOrEmpty(OsList) || !string.IsNullOrEmpty(OsArch) || !string.IsNullOrEmpty(BetaKey) || !string.IsNullOrEmpty(OwnsDlc))
		{
			VdfTable vdfTable = table.EnsureTable("config");
			vdfTable.SetText("oslist", OsList);
			vdfTable.SetText("osarch", OsArch);
			vdfTable.SetText("BetaKey", BetaKey);
			vdfTable.SetText("ownsdlc", OwnsDlc);
		}
		else
		{
			VdfTable? cfg = table.GetTable("config");
			if (cfg != null && cfg.Items.Count == 0)
			{
				table.Remove("config");
			}
		}
		return table;
	}

	public static List<LaunchOption> ReadAll(VdfTable appBody)
	{
		VdfTable? launch = appBody.GetTable("config")?.GetTable("launch");
		if (launch == null)
		{
			return new List<LaunchOption>();
		}
		return (from p in launch.Items
			where p.Type == VdfType.Table
			select FromTable(p.Name, (VdfTable)p.Value)).ToList();
	}

	public static void WriteAll(VdfTable appBody, IReadOnlyList<LaunchOption> options)
	{
		VdfTable config = appBody.EnsureTable("config");
		VdfTable? previous = config.GetTable("launch");
		VdfTable launch = new VdfTable();
		foreach (LaunchOption option in options)
		{
			string lookup = (string.IsNullOrEmpty(option.SourceIndex) ? option.Index : option.SourceIndex);
			VdfTable? existing = previous?.GetTable(lookup)?.Clone();
			launch.Items.Add(VdfProperty.Table(option.Index, option.ToTable(existing)));
		}
		config.Remove("launch");
		config.Items.Add(VdfProperty.Table("launch", launch));
	}

	public static void Renumber(IReadOnlyList<LaunchOption> options)
	{
		for (int i = 0; i < options.Count; i++)
		{
			options[i].Index = i.ToString();
		}
	}

	public static string NextIndex(IEnumerable<LaunchOption> options)
	{
		int max = -1;
		foreach (LaunchOption option in options)
		{
			if (int.TryParse(option.Index, out var n) && n > max)
			{
				max = n;
			}
		}
		return (max + 1).ToString();
	}
}
