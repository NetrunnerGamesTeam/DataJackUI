using System.Collections.Generic;

namespace DataJackUIGui.Services;

internal class VaultIndex
{
	public long AppId { get; set; }

	public List<LuaVariant> Variants { get; set; } = new List<LuaVariant>();

	public string? EditBaseHash { get; set; }
}
