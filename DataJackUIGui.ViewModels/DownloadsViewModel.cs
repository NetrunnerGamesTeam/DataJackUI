using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Services;
using DataJackUIGui.Services.Downloads;

namespace DataJackUIGui.ViewModels;

public class DownloadsViewModel : ObservableObject
{
	private readonly DownloadQueue _queue;

	private readonly UnifiedLogService _logs;

	private readonly ToastService _toast;

	[ObservableProperty]
	private string _selectedSourceFilter = "All";

	[ObservableProperty]
	private string _selectedLevelFilter = "All";

	[ObservableProperty]
	private string _searchText = "";

	[ObservableProperty]
	private bool _autoScroll = true;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? clearLogsCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? copyLogsCommand;

	public ICollectionView FilteredLogs { get; }

	public string[] SourceFilters { get; } = new string[4] { "All", "DataJackUI", "IceBreaker", "Jack-in" };

	public string[] LevelFilters { get; } = new string[4] { "All", "Info", "Warning", "Error" };

	public int TotalLogCount => _logs.Entries.Count;

	public DownloadQueue Queue => _queue;

	public Action<DownloadItem>? RevealItem { get; set; }

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SelectedSourceFilter
	{
		get
		{
			return _selectedSourceFilter;
		}
		[MemberNotNull("_selectedSourceFilter")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_selectedSourceFilter, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedSourceFilter);
				_selectedSourceFilter = value;
				OnSelectedSourceFilterChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedSourceFilter);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SelectedLevelFilter
	{
		get
		{
			return _selectedLevelFilter;
		}
		[MemberNotNull("_selectedLevelFilter")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_selectedLevelFilter, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedLevelFilter);
				_selectedLevelFilter = value;
				OnSelectedLevelFilterChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedLevelFilter);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SearchText
	{
		get
		{
			return _searchText;
		}
		[MemberNotNull("_searchText")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_searchText, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SearchText);
				_searchText = value;
				OnSearchTextChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SearchText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool AutoScroll
	{
		get
		{
			return _autoScroll;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_autoScroll, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.AutoScroll);
				_autoScroll = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.AutoScroll);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ClearLogsCommand => clearLogsCommand ?? (clearLogsCommand = new RelayCommand(ClearLogs));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CopyLogsCommand => copyLogsCommand ?? (copyLogsCommand = new RelayCommand(CopyLogs));

	public DownloadsViewModel(DownloadQueue queue, UnifiedLogService logs, ToastService toast)
	{
		_queue = queue;
		_logs = logs;
		_toast = toast;
		FilteredLogs = CollectionViewSource.GetDefaultView(_logs.Entries);
		FilteredLogs.Filter = FilterLogEntry;
		_logs.EntriesChanged += delegate
		{
			OnPropertyChanged("TotalLogCount");
			FilteredLogs.Refresh();
		};
	}

	private bool FilterLogEntry(object obj)
	{
		if (!(obj is LogEntry entry))
		{
			return false;
		}
		if (SelectedSourceFilter != "All" && !string.Equals(entry.SourceLabel, SelectedSourceFilter, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (SelectedLevelFilter != "All" && !string.Equals(entry.Level.ToString(), SelectedLevelFilter, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (!string.IsNullOrWhiteSpace(SearchText) && !entry.Message.Contains(SearchText, StringComparison.OrdinalIgnoreCase) && !entry.SourceLabel.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return true;
	}

	[RelayCommand]
	private void ClearLogs()
	{
		_logs.Clear();
	}

	[RelayCommand]
	private void CopyLogs()
	{
		try
		{
			IEnumerable<string> lines = from LogEntry e in FilteredLogs
				select $"[{e.Timestamp}] [{e.SourceLabel}] [{e.LevelLabel}] {e.Message}";
			Clipboard.SetText(string.Join(Environment.NewLine, lines));
			_toast.Show("Logs Copied", "Filtered logs copied to clipboard.");
		}
		catch
		{
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedSourceFilterChanged(string value)
	{
		FilteredLogs.Refresh();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedLevelFilterChanged(string value)
	{
		FilteredLogs.Refresh();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSearchTextChanged(string value)
	{
		FilteredLogs.Refresh();
	}
}
