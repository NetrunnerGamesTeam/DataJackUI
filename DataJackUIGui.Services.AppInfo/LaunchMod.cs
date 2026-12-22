using System;
using System.Collections.Generic;

namespace DataJackUIGui.Services.AppInfo;

public sealed class LaunchMod
{
	public int AppId { get; set; }

	public uint ChangeNumber { get; set; }

	public List<LaunchOption> Original { get; set; } = new List<LaunchOption>();

	public List<LaunchOption> Desired { get; set; } = new List<LaunchOption>();

	public DateTime SavedAt { get; set; } = DateTime.UtcNow;
}
