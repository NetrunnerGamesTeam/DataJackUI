using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;

namespace DataJackUIGui.ViewModels;

public class VariantRowViewModel : ObservableObject
{
	[ObservableProperty]
	private bool _isActive;

	public LuaVariant Variant { get; }

	public string Hash => Variant.Hash;

	public string? BuildId => Variant.BuildId;

	public bool HasPendingEdit { get; init; }

	public string Label => Variant.DisplayLabel;

	public string Meta
	{
		get
		{
			List<string> parts = new List<string>
			{
				string.Format(Strings.Builds_Meta_Depots, Variant.DepotCount, Variant.DlcCount),
				Variant.IsPinned ? Strings.Builds_Pinned : Strings.Builds_AutoUpdating
			};
			if (!string.IsNullOrWhiteSpace(Variant.Source))
			{
				parts.Add(string.Format(Strings.Builds_Source, Variant.Source));
			}
			if (HasPendingEdit)
			{
				parts.Add(Strings.Builds_Meta_Unsaved);
			}
			return string.Join("  ·  ", parts);
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsActive
	{
		get
		{
			return _isActive;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isActive, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsActive);
				_isActive = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsActive);
			}
		}
	}

	public VariantRowViewModel(LuaVariant variant)
	{
		Variant = variant;
	}
}
