using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;
using DataJackUIGui.Services.Downloads;

namespace DataJackUIGui.ViewModels;

public class FixItemVm(DenuvoFix f) : ObservableObject
{
	[ObservableProperty]
	[NotifyPropertyChangedFor("CanDownloadManifest")]
	private DownloadItem? _manifestItem;

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanDownloadFix")]
	private DownloadItem? _fixItem;

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanDownloadFix", new string[] { "FixHint" })]
	private bool _gameInstalled;

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasApplied", new string[] { "CanDownloadFix", "FixHint" })]
	private bool _isApplied;

	public string Id { get; } = f.Id;

	public string Title { get; } = f.Title;

	public string? Description { get; } = f.Description;

	public IReadOnlyList<DenuvoTag> Tags { get; } = f.Tags;

	public bool HasManifest { get; } = f.HasManifest;

	public bool HasFix { get; } = f.HasFix || !f.HasManifest;

	public string? ManifestFilename { get; } = f.ManifestFilename;

	public string? FixFilename { get; } = f.FixFilename;

	public string DateLabel { get; } = FormatDate(f.CreatedAt);

	public string? SizeLabel { get; } = FormatSize(f.FileSize, f.SizeStr);

	public bool HasSize => !string.IsNullOrEmpty(SizeLabel);

	public string? Notes { get; } = f.Notes;

	public bool HasNotes => !string.IsNullOrWhiteSpace(Notes);

	public bool HasApplied => IsApplied;

	public bool CanDownloadManifest
	{
		get
		{
			if (HasManifest)
			{
				DownloadItem? manifestItem = ManifestItem;
				if (manifestItem == null)
				{
					return true;
				}
				return !manifestItem.IsActive;
			}
			return false;
		}
	}

	public bool CanDownloadFix
	{
		get
		{
			if (HasFix && !IsApplied)
			{
				DownloadItem? fixItem = FixItem;
				if (fixItem == null)
				{
					return true;
				}
				return !fixItem.IsActive;
			}
			return false;
		}
	}

	public string? FixHint
	{
		get
		{
			if (!IsApplied)
			{
				return null;
			}
			return Strings.Fixes_Applied_Hint;
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public DownloadItem? ManifestItem
	{
		get
		{
			return _manifestItem;
		}
		set
		{
			if (!EqualityComparer<DownloadItem>.Default.Equals(_manifestItem, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ManifestItem);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanDownloadManifest);
				_manifestItem = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ManifestItem);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanDownloadManifest);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public DownloadItem? FixItem
	{
		get
		{
			return _fixItem;
		}
		set
		{
			if (!EqualityComparer<DownloadItem>.Default.Equals(_fixItem, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.FixItem);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanDownloadFix);
				_fixItem = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.FixItem);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanDownloadFix);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool GameInstalled
	{
		get
		{
			return _gameInstalled;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_gameInstalled, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.GameInstalled);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanDownloadFix);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.FixHint);
				_gameInstalled = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.GameInstalled);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanDownloadFix);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.FixHint);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsApplied
	{
		get
		{
			return _isApplied;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isApplied, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsApplied);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasApplied);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanDownloadFix);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.FixHint);
				_isApplied = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsApplied);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasApplied);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanDownloadFix);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.FixHint);
			}
		}
	}

	private static string FormatDate(string? iso)
	{
		if (!DateTimeOffset.TryParse(iso, out var d))
		{
			return "";
		}
		return d.UtcDateTime.ToString("d MMM yyyy");
	}

	private static string? FormatSize(long? bytes, string? explicitSize)
	{
		if (!string.IsNullOrWhiteSpace(explicitSize) && !string.Equals(explicitSize, "Fix archive", StringComparison.OrdinalIgnoreCase))
		{
			if (!long.TryParse(explicitSize, out var parsedBytes))
			{
				return explicitSize;
			}
			bytes = parsedBytes;
		}
		if ((!bytes.HasValue || bytes.GetValueOrDefault() <= 0) ? true : false)
		{
			return null;
		}
		double b = bytes.Value;
		if (!(b >= 1073741824.0))
		{
			if (!(b >= 1048576.0))
			{
				if (!(b >= 1024.0))
				{
					return $"{b} B";
				}
				return $"{b / 1024.0:0.#} KB";
			}
			return $"{b / 1048576.0:0.#} MB";
		}
		return $"{b / 1073741824.0:0.##} GB";
	}
}
