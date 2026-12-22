using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;

namespace DataJackUIGui.ViewModels;

public class AchievementSetViewModel(string title) : ObservableObject
{
	[ObservableProperty]
	[NotifyPropertyChangedFor("ToggleLabel")]
	private bool _isExpanded = true;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? toggleCommand;

	public string Title { get; } = title;

	public List<AchievementRowViewModel> Rows { get; } = new List<AchievementRowViewModel>();

	public string Summary => $"{Rows.Count((AchievementRowViewModel r) => r.Unlocked)}/{Rows.Count}";

	public string ToggleLabel => (IsExpanded ? "▾" : "▸") + " " + Title;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsExpanded
	{
		get
		{
			return _isExpanded;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isExpanded, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsExpanded);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ToggleLabel);
				_isExpanded = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsExpanded);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ToggleLabel);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ToggleCommand => toggleCommand ?? (toggleCommand = new RelayCommand(Toggle));

	[RelayCommand]
	private void Toggle()
	{
		IsExpanded = !IsExpanded;
	}

	public void NotifyProgressChanged()
	{
		OnPropertyChanged("Summary");
	}
}
