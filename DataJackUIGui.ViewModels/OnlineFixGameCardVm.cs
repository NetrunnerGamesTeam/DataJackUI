using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Models;
using DataJackUIGui.Services;
using DataJackUIGui.Services.Downloads;

namespace DataJackUIGui.ViewModels;

public class OnlineFixGameCardVm : FixGameCardVm
{
	private readonly OnlineFixesViewModel _parent;

	[ObservableProperty]
	private string? _notes;

	[ObservableProperty]
	private bool _isLoadingNotes;

	[ObservableProperty]
	private DownloadItem? _downloadItem;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? showNotesCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? Notes
	{
		get
		{
			return _notes;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_notes, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Notes);
				_notes = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Notes);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsLoadingNotes
	{
		get
		{
			return _isLoadingNotes;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isLoadingNotes, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsLoadingNotes);
				_isLoadingNotes = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsLoadingNotes);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public DownloadItem? DownloadItem
	{
		get
		{
			return _downloadItem;
		}
		set
		{
			if (!EqualityComparer<DataJackUIGui.Services.Downloads.DownloadItem>.Default.Equals(_downloadItem, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DownloadItem);
				_downloadItem = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DownloadItem);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand ShowNotesCommand => showNotesCommand ?? (showNotesCommand = new AsyncRelayCommand(ShowNotes));

	public OnlineFixGameCardVm(DenuvoGameListing g, CoverCache? covers, OnlineFixesViewModel parent)
		: base(g, covers, parent)
	{
		_parent = parent;
	}

	[RelayCommand]
	private async Task ShowNotes()
	{
		await _parent.ShowCardNotesAsync(this);
	}
}
