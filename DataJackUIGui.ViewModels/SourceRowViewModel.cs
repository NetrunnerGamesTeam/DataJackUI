using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Models;
using DataJackUIGui.Services.Downloads;

namespace DataJackUIGui.ViewModels;

public class SourceRowViewModel : ObservableObject
{
	private readonly DownloadViewModel _parent;

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanDownload")]
	private bool _isLocked;

	[ObservableProperty]
	private string? _statsText;

	[ObservableProperty]
	private bool _isSupporter;

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanDownload")]
	private DownloadItem? _queueItem;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? downloadCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openDiscordCommand;

	public string Name { get; }

	public string DisplayName { get; }

	public string Status { get; }

	public string? DiscordUrl { get; }

	public bool NeedsKey { get; }

	public bool IsAvailable => Status == "available";

	public string StatusLabel => Status.ToUpperInvariant();

	public bool ShowStatus => Status != "unknown";

	public bool CanDownload
	{
		get
		{
			if (IsAvailable && !IsLocked)
			{
				DownloadItem? queueItem = QueueItem;
				if (queueItem == null)
				{
					return true;
				}
				return !queueItem.IsActive;
			}
			return false;
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsLocked
	{
		get
		{
			return _isLocked;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isLocked, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsLocked);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanDownload);
				_isLocked = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsLocked);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanDownload);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? StatsText
	{
		get
		{
			return _statsText;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_statsText, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.StatsText);
				_statsText = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.StatsText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsSupporter
	{
		get
		{
			return _isSupporter;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isSupporter, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsSupporter);
				_isSupporter = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsSupporter);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public DownloadItem? QueueItem
	{
		get
		{
			return _queueItem;
		}
		set
		{
			if (!EqualityComparer<DownloadItem>.Default.Equals(_queueItem, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.QueueItem);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanDownload);
				_queueItem = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.QueueItem);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanDownload);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand DownloadCommand => downloadCommand ?? (downloadCommand = new AsyncRelayCommand(DownloadAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenDiscordCommand => openDiscordCommand ?? (openDiscordCommand = new RelayCommand(OpenDiscord));

	public SourceRowViewModel(DownloadViewModel parent, string name, string status)
	{
		_parent = parent;
		Name = name;
		Status = status;
		SourceMeta.Meta meta = SourceMeta.Get(name);
		DisplayName = meta.DisplayName ?? name;
		DiscordUrl = meta.DiscordUrl;
		NeedsKey = meta.RequiresUserKey;
	}

	[RelayCommand]
	private async Task DownloadAsync()
	{
		await _parent.DownloadFromSourceAsync(this);
	}

	[RelayCommand]
	private void OpenDiscord()
	{
		if (DiscordUrl != null)
		{
			Process.Start(new ProcessStartInfo(DiscordUrl)
			{
				UseShellExecute = true
			});
		}
	}
}
