using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using DataJackUIGui.Services.GameData;

namespace DataJackUIGui.ViewModels;

public class AchievementRowViewModel : ObservableObject
{
	private bool _original;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsDirty", new string[] { "IconPath", "ShowProgress" })]
	private bool _unlocked;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IconPath")]
	private string? _colorIcon;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IconPath")]
	private string? _grayIcon;

	public AchievementInfo Info { get; }

	public AchievementSetViewModel Set { get; }

	public bool ShowProgress
	{
		get
		{
			if (!Unlocked)
			{
				return Info.Progress != null;
			}
			return false;
		}
	}

	public double ProgressMin => Info.Progress?.Min ?? 0.0;

	public double ProgressMax => Info.Progress?.Max ?? 1.0;

	public double ProgressValue => Math.Clamp(Info.Progress?.Value ?? 0.0, ProgressMin, ProgressMax);

	public string ProgressText
	{
		get
		{
			if (Info.Progress == null)
			{
				return "";
			}
			double val = Math.Clamp(Info.Progress.Value, ProgressMin, ProgressMax);
			return string.Format(CultureInfo.CurrentCulture, "{0:0.#} / {1:0.#}", val, ProgressMax);
		}
	}

	public string ApiName => Info.ApiName;

	public string Name => Info.Name;

	public string Description => Info.Description;

	public bool Hidden => Info.Hidden;

	public string? UnlockedAtText => Info.UnlockedAt?.ToLocalTime().ToString("g");

	public bool IsDirty => Unlocked != _original;

	public string? IconPath
	{
		get
		{
			object? obj;
			if (!Unlocked)
			{
				obj = GrayIcon;
				if (obj == null)
				{
					return ColorIcon;
				}
			}
			else
			{
				obj = ColorIcon ?? GrayIcon;
			}
			return (string?)obj;
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool Unlocked
	{
		get
		{
			return _unlocked;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_unlocked, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Unlocked);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsDirty);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IconPath);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowProgress);
				_unlocked = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Unlocked);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsDirty);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IconPath);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowProgress);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? ColorIcon
	{
		get
		{
			return _colorIcon;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_colorIcon, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ColorIcon);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IconPath);
				_colorIcon = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ColorIcon);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IconPath);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? GrayIcon
	{
		get
		{
			return _grayIcon;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_grayIcon, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.GrayIcon);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IconPath);
				_grayIcon = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.GrayIcon);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IconPath);
			}
		}
	}

	public AchievementRowViewModel(AchievementInfo info, AchievementSetViewModel set)
	{
		Info = info;
		Set = set;
		_unlocked = info.Unlocked;
		_original = info.Unlocked;
	}

	public void Reset()
	{
		Unlocked = _original;
	}

	public void AcceptChanges()
	{
		_original = Unlocked;
		OnPropertyChanged("IsDirty");
	}
}
