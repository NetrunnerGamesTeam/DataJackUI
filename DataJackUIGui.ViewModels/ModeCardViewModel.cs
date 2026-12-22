using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;

namespace DataJackUIGui.ViewModels;

public class ModeCardViewModel(UnlockerMode mode, string title, string description) : ObservableObject
{
	[ObservableProperty]
	private string _statusText = Strings.Mode_Checking;

	[ObservableProperty]
	private string _buttonText = Strings.Mode_Btn_Install;

	[ObservableProperty]
	[NotifyPropertyChangedFor("ShowActionButton")]
	private bool _isActive;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsActionEnabled")]
	private bool _isBusy;

	public UnlockerMode Mode { get; } = mode;

	public string Title { get; } = title;

	public string Description { get; } = description;

	public bool ShowActionButton => true;

	public bool CanSelect => true;

	public bool IsActionEnabled
	{
		get
		{
			if (CanSelect)
			{
				return !IsBusy;
			}
			return false;
		}
	}

	public double CardOpacity => 1.0;

	public bool IsRecommended => Mode == UnlockerMode.IceBreaker;

	public bool IsExperimental => false;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string StatusText
	{
		get
		{
			return _statusText;
		}
		[MemberNotNull("_statusText")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_statusText, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.StatusText);
				_statusText = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.StatusText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string ButtonText
	{
		get
		{
			return _buttonText;
		}
		[MemberNotNull("_buttonText")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_buttonText, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ButtonText);
				_buttonText = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ButtonText);
			}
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
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowActionButton);
				_isActive = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsActive);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowActionButton);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsBusy
	{
		get
		{
			return _isBusy;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isBusy, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsBusy);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsActionEnabled);
				_isBusy = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsBusy);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsActionEnabled);
			}
		}
	}
}
