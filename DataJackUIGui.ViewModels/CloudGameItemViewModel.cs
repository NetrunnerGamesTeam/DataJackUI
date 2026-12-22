using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using DataJackUIGui.Services;

namespace DataJackUIGui.ViewModels;

public class CloudGameItemViewModel : ObservableObject
{
	private readonly GameSaveTarget _target;

	[ObservableProperty]
	private string _gameName;

	[ObservableProperty]
	private string? _coverPath;

	[ObservableProperty]
	private string _savePath;

	[ObservableProperty]
	private SaveLocationType _locationType;

	[ObservableProperty]
	private int _fileCount;

	[ObservableProperty]
	private long _totalSizeBytes;

	[ObservableProperty]
	private DateTime? _lastModified;

	[ObservableProperty]
	private int _snapshotCount;

	[ObservableProperty]
	private DateTime? _lastBackupDate;

	[ObservableProperty]
	private bool _isExpanded;

	public long AppId { get; }

	public ObservableCollection<SaveBackupSnapshot> Snapshots { get; } = new ObservableCollection<SaveBackupSnapshot>();

	public bool HasBackups => SnapshotCount > 0;

	public bool HasSavePath
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(SavePath))
			{
				return Directory.Exists(SavePath);
			}
			return false;
		}
	}

	public string FormattedSize => CloudSavesService.FormatBytes(TotalSizeBytes);

	public string LocationDisplay => LocationType switch
	{
		SaveLocationType.SteamUserData => "Steam UserData", 
		SaveLocationType.Documents => "Documents / My Games", 
		SaveLocationType.SavedGames => "Saved Games", 
		SaveLocationType.AppDataLocal => "Local AppData", 
		SaveLocationType.AppDataRoaming => "Roaming AppData", 
		SaveLocationType.InstallDir => "Game Directory", 
		SaveLocationType.Custom => "Custom Location", 
		_ => "Local Storage", 
	};

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string GameName
	{
		get
		{
			return _gameName;
		}
		[MemberNotNull("_gameName")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_gameName, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.GameName);
				_gameName = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.GameName);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? CoverPath
	{
		get
		{
			return _coverPath;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_coverPath, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CoverPath);
				_coverPath = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CoverPath);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SavePath
	{
		get
		{
			return _savePath;
		}
		[MemberNotNull("_savePath")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_savePath, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SavePath);
				_savePath = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SavePath);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public SaveLocationType LocationType
	{
		get
		{
			return _locationType;
		}
		set
		{
			if (!EqualityComparer<SaveLocationType>.Default.Equals(_locationType, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.LocationType);
				_locationType = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.LocationType);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public int FileCount
	{
		get
		{
			return _fileCount;
		}
		set
		{
			if (!EqualityComparer<int>.Default.Equals(_fileCount, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.FileCount);
				_fileCount = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.FileCount);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public long TotalSizeBytes
	{
		get
		{
			return _totalSizeBytes;
		}
		set
		{
			if (!EqualityComparer<long>.Default.Equals(_totalSizeBytes, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.TotalSizeBytes);
				_totalSizeBytes = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.TotalSizeBytes);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public DateTime? LastModified
	{
		get
		{
			return _lastModified;
		}
		set
		{
			if (!EqualityComparer<DateTime?>.Default.Equals(_lastModified, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.LastModified);
				_lastModified = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.LastModified);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public int SnapshotCount
	{
		get
		{
			return _snapshotCount;
		}
		set
		{
			if (!EqualityComparer<int>.Default.Equals(_snapshotCount, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SnapshotCount);
				_snapshotCount = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SnapshotCount);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public DateTime? LastBackupDate
	{
		get
		{
			return _lastBackupDate;
		}
		set
		{
			if (!EqualityComparer<DateTime?>.Default.Equals(_lastBackupDate, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.LastBackupDate);
				_lastBackupDate = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.LastBackupDate);
			}
		}
	}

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
				_isExpanded = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsExpanded);
			}
		}
	}

	public CloudGameItemViewModel(GameSaveTarget target, string? initialCover = null)
	{
		_target = target;
		AppId = target.AppId;
		GameName = target.GameName;
		SavePath = target.SavePath;
		LocationType = target.LocationType;
		FileCount = target.FileCount;
		TotalSizeBytes = target.TotalSizeBytes;
		LastModified = target.LastModified;
		SnapshotCount = target.SnapshotCount;
		LastBackupDate = target.LastBackupDate;
		_coverPath = initialCover;
	}

	public void UpdateStats(string path, SaveLocationType type, int count, long bytes, DateTime? lastMod)
	{
		SavePath = path;
		LocationType = type;
		FileCount = count;
		TotalSizeBytes = bytes;
		LastModified = lastMod;
		OnPropertyChanged("FormattedSize");
		OnPropertyChanged("HasSavePath");
		OnPropertyChanged("LocationDisplay");
	}

	public void UpdateSnapshotCount(int count, DateTime? lastDate)
	{
		SnapshotCount = count;
		LastBackupDate = lastDate;
		OnPropertyChanged("HasBackups");
	}

	public void RefreshSnapshots(CloudSavesService svc)
	{
		Snapshots.Clear();
		List<SaveBackupSnapshot> list = svc.GetSnapshots(AppId);
		foreach (SaveBackupSnapshot s in list)
		{
			Snapshots.Add(s);
		}
		DateTime? lastDate = ((list.Count > 0) ? new DateTime?(list[0].Timestamp) : ((DateTime?)null));
		UpdateSnapshotCount(list.Count, lastDate);
	}
}
