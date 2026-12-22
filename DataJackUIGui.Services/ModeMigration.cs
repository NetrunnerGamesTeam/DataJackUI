using System;
using DataJackUIGui.Models;

namespace DataJackUIGui.Services;

public static class ModeMigration
{
	public static bool Apply(SettingsService settings)
	{
		var (newMode, result) = Migrate(settings.SelectedMode);
		if (newMode != settings.SelectedMode)
		{
			settings.SelectedMode = newMode;
		}
		return result;
	}

	public static (string? Mode, bool ResetOnboarding) Migrate(string? stored)
	{
		if (string.IsNullOrWhiteSpace(stored))
		{
			return (Mode: null, ResetOnboarding: false);
		}
		if (Enum.TryParse<UnlockerMode>(stored, out var current))
		{
			return (Mode: current.ToString(), ResetOnboarding: false);
		}
		switch (stored)
		{
		case "Bst":
		case "BetterSteamTools":
		case "OpenSteamToolsNightly":
			return (Mode: UnlockerMode.Ost.ToString(), ResetOnboarding: false);
		default:
			return (Mode: null, ResetOnboarding: true);
		}
	}
}
