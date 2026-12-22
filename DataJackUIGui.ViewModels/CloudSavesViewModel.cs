using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Models;
using DataJackUIGui.Services;
using Microsoft.Win32;
using Wpf.Ui.Controls;

namespace DataJackUIGui.ViewModels;

public class CloudSavesViewModel : ObservableObject
{
	private readonly CloudSavesService _cloudSaves;

	private readonly SettingsService _settings;

	private readonly SteamAppInfoCache _appInfo;

	private readonly CoverCache _covers;

	private readonly ToastService _toast;

	private readonly List<CloudGameItemViewModel> _allGames = new List<CloudGameItemViewModel>();

	[ObservableProperty]
	private bool _isLoading;

	[ObservableProperty]
	private bool _isBusy;

	[ObservableProperty]
	private string _statusMessage = "";

	[ObservableProperty]
	private string _searchText = "";

	[ObservableProperty]
	private CloudGameItemViewModel? _selectedGame;

	[ObservableProperty]
	private string _oneDriveStatus = "Checking…";

	[ObservableProperty]
	private bool _isOneDriveConnected;

	[ObservableProperty]
	private string? _oneDriveAccount;

	[ObservableProperty]
	private string _googleDriveStatus = "Checking…";

	[ObservableProperty]
	private bool _isGoogleDriveConnected;

	[ObservableProperty]
	private string? _googleDriveAccount;

	[ObservableProperty]
	private string _rcloneStatus = "Checking…";

	[ObservableProperty]
	private bool _isRcloneDetected;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? scanGamesCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? backupSelectedCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? backupAllCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<SaveBackupSnapshot?>? restoreSnapshotCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<SaveBackupSnapshot?>? deleteSnapshotCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? browseCustomSaveLocationCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? resetCustomSaveLocationCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openLiveSaveFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openSnapshotsFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<CloudGameItemViewModel?>? toggleGameExpandedCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<CloudGameItemViewModel?>? backupGameCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<SaveBackupSnapshot?>? restoreGameSnapshotCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<SaveBackupSnapshot?>? deleteGameSnapshotCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<CloudGameItemViewModel?>? openGameSaveFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<CloudGameItemViewModel?>? openGameSnapshotsFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<CloudGameItemViewModel?>? browseGameCustomSaveLocationCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? syncToCloudCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? syncFromCloudCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? configureRcloneCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? browseLocalBackupPathCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? resetLocalBackupPathCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openLocalBackupFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? browseRcloneExeCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openRcloneWebsiteCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? connectGoogleDriveCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? disconnectGoogleDriveCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? connectOneDriveCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? disconnectOneDriveCommand;

	public ObservableCollection<CloudGameItemViewModel> FilteredGames { get; } = new ObservableCollection<CloudGameItemViewModel>();

	public ObservableCollection<SaveBackupSnapshot> Snapshots { get; } = new ObservableCollection<SaveBackupSnapshot>();

	public CloudProviderOption[] ProviderOptions { get; } = new CloudProviderOption[4]
	{
		new CloudProviderOption
		{
			Key = "Local",
			DisplayName = "Local Storage",
			Icon = SymbolRegular.Folder24,
			Description = "Store backups in custom or default local folder",
			IsEnabled = true
		},
		new CloudProviderOption
		{
			Key = "GoogleDrive",
			DisplayName = "Google Drive",
			Icon = SymbolRegular.Cloud24,
			Description = "Sync backups directly to Google Drive cloud",
			IsEnabled = true
		},
		new CloudProviderOption
		{
			Key = "OneDrive",
			DisplayName = "Microsoft OneDrive (Coming Soon)",
			Icon = SymbolRegular.Cloud24,
			Description = "Sync backups directly to OneDrive cloud",
			IsEnabled = false
		},
		new CloudProviderOption
		{
			Key = "Rclone",
			DisplayName = "Rclone Remote",
			Icon = SymbolRegular.Server24,
			Description = "Sync with custom Rclone remotes (WebDAV, Nextcloud, S3, etc.)",
			IsEnabled = true
		}
	};

	public string[] AvailableProviders => new string[3] { "Local", "GoogleDrive", "Rclone" };

	public CloudProviderOption? SelectedProviderOption
	{
		get
		{
			return ProviderOptions.FirstOrDefault((CloudProviderOption p) => string.Equals(p.Key, SelectedProvider, StringComparison.OrdinalIgnoreCase)) ?? ProviderOptions[0];
		}
		set
		{
			if (value != null && value.IsEnabled && !string.Equals(SelectedProvider, value.Key, StringComparison.OrdinalIgnoreCase))
			{
				SelectedProvider = value.Key;
				OnPropertyChanged("SelectedProviderOption");
			}
		}
	}

	public string SelectedProvider
	{
		get
		{
			return _settings.CloudSavesProvider;
		}
		set
		{
			if (_settings.CloudSavesProvider != value)
			{
				_settings.CloudSavesProvider = value;
				OnPropertyChanged("SelectedProvider");
				OnPropertyChanged("SelectedProviderOption");
				OnPropertyChanged("IsRcloneProvider");
				OnPropertyChanged("IsLocalProvider");
				OnPropertyChanged("IsGoogleDriveProvider");
				OnPropertyChanged("IsOneDriveProvider");
			}
		}
	}

	public bool IsOneDriveProvider => string.Equals(SelectedProvider, "OneDrive", StringComparison.OrdinalIgnoreCase);

	public bool IsGoogleDriveProvider => string.Equals(SelectedProvider, "GoogleDrive", StringComparison.OrdinalIgnoreCase);

	public bool IsRcloneProvider => string.Equals(SelectedProvider, "Rclone", StringComparison.OrdinalIgnoreCase);

	public bool IsLocalProvider => string.Equals(SelectedProvider, "Local", StringComparison.OrdinalIgnoreCase);

	public string RcloneRemote
	{
		get
		{
			return _settings.CloudSavesRcloneRemote;
		}
		set
		{
			_settings.CloudSavesRcloneRemote = value;
			OnPropertyChanged("RcloneRemote");
		}
	}

	public string LocalBackupPath
	{
		get
		{
			return _settings.CloudSavesLocalPath ?? "";
		}
		set
		{
			string trimmed = (value ?? "").Trim();
			string? normalized = (string.IsNullOrWhiteSpace(trimmed) ? null : trimmed);
			if (_settings.CloudSavesLocalPath != normalized)
			{
				_settings.CloudSavesLocalPath = normalized;
				OnPropertyChanged("LocalBackupPath");
				OnPropertyChanged("HasCustomLocalBackupPath");
				OnPropertyChanged("EffectiveLocalBackupPath");
				_ = ScanGamesAsync();
			}
		}
	}

	public bool HasCustomLocalBackupPath => !string.IsNullOrWhiteSpace(_settings.CloudSavesLocalPath);

	public string EffectiveLocalBackupPath => _cloudSaves.BaseBackupDir;

	public string RcloneExePath
	{
		get
		{
			return _settings.CloudSavesRcloneExePath ?? "";
		}
		set
		{
			_settings.CloudSavesRcloneExePath = value;
			OnPropertyChanged("RcloneExePath");
			UpdateProviderDetection();
		}
	}

	public bool AutoSync
	{
		get
		{
			return _settings.CloudSavesAutoSync;
		}
		set
		{
			_settings.CloudSavesAutoSync = value;
			OnPropertyChanged("AutoSync");
		}
	}

	public bool HasFilteredGames => FilteredGames.Count > 0;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsLoading
	{
		get
		{
			return _isLoading;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isLoading, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsLoading);
				_isLoading = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsLoading);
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
				_isBusy = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsBusy);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string StatusMessage
	{
		get
		{
			return _statusMessage;
		}
		[MemberNotNull("_statusMessage")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_statusMessage, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.StatusMessage);
				_statusMessage = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.StatusMessage);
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
	public CloudGameItemViewModel? SelectedGame
	{
		get
		{
			return _selectedGame;
		}
		set
		{
			if (!EqualityComparer<CloudGameItemViewModel>.Default.Equals(_selectedGame, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedGame);
				_selectedGame = value;
				OnSelectedGameChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedGame);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string OneDriveStatus
	{
		get
		{
			return _oneDriveStatus;
		}
		[MemberNotNull("_oneDriveStatus")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_oneDriveStatus, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.OneDriveStatus);
				_oneDriveStatus = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.OneDriveStatus);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsOneDriveConnected
	{
		get
		{
			return _isOneDriveConnected;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isOneDriveConnected, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsOneDriveConnected);
				_isOneDriveConnected = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsOneDriveConnected);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? OneDriveAccount
	{
		get
		{
			return _oneDriveAccount;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_oneDriveAccount, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.OneDriveAccount);
				_oneDriveAccount = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.OneDriveAccount);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string GoogleDriveStatus
	{
		get
		{
			return _googleDriveStatus;
		}
		[MemberNotNull("_googleDriveStatus")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_googleDriveStatus, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.GoogleDriveStatus);
				_googleDriveStatus = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.GoogleDriveStatus);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsGoogleDriveConnected
	{
		get
		{
			return _isGoogleDriveConnected;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isGoogleDriveConnected, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsGoogleDriveConnected);
				_isGoogleDriveConnected = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsGoogleDriveConnected);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? GoogleDriveAccount
	{
		get
		{
			return _googleDriveAccount;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_googleDriveAccount, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.GoogleDriveAccount);
				_googleDriveAccount = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.GoogleDriveAccount);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string RcloneStatus
	{
		get
		{
			return _rcloneStatus;
		}
		[MemberNotNull("_rcloneStatus")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_rcloneStatus, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.RcloneStatus);
				_rcloneStatus = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.RcloneStatus);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsRcloneDetected
	{
		get
		{
			return _isRcloneDetected;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isRcloneDetected, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsRcloneDetected);
				_isRcloneDetected = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsRcloneDetected);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand ScanGamesCommand => scanGamesCommand ?? (scanGamesCommand = new AsyncRelayCommand(ScanGamesAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand BackupSelectedCommand => backupSelectedCommand ?? (backupSelectedCommand = new AsyncRelayCommand(BackupSelectedAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand BackupAllCommand => backupAllCommand ?? (backupAllCommand = new AsyncRelayCommand(BackupAllAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<SaveBackupSnapshot?> RestoreSnapshotCommand => restoreSnapshotCommand ?? (restoreSnapshotCommand = new AsyncRelayCommand<SaveBackupSnapshot?>(RestoreSnapshotAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<SaveBackupSnapshot?> DeleteSnapshotCommand => deleteSnapshotCommand ?? (deleteSnapshotCommand = new RelayCommand<SaveBackupSnapshot?>(DeleteSnapshot));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand BrowseCustomSaveLocationCommand => browseCustomSaveLocationCommand ?? (browseCustomSaveLocationCommand = new RelayCommand(BrowseCustomSaveLocation));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ResetCustomSaveLocationCommand => resetCustomSaveLocationCommand ?? (resetCustomSaveLocationCommand = new RelayCommand(ResetCustomSaveLocation));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenLiveSaveFolderCommand => openLiveSaveFolderCommand ?? (openLiveSaveFolderCommand = new RelayCommand(OpenLiveSaveFolder));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenSnapshotsFolderCommand => openSnapshotsFolderCommand ?? (openSnapshotsFolderCommand = new RelayCommand(OpenSnapshotsFolder));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<CloudGameItemViewModel?> ToggleGameExpandedCommand => toggleGameExpandedCommand ?? (toggleGameExpandedCommand = new RelayCommand<CloudGameItemViewModel?>(ToggleGameExpanded));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<CloudGameItemViewModel?> BackupGameCommand => backupGameCommand ?? (backupGameCommand = new AsyncRelayCommand<CloudGameItemViewModel?>(BackupGameAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<SaveBackupSnapshot?> RestoreGameSnapshotCommand => restoreGameSnapshotCommand ?? (restoreGameSnapshotCommand = new AsyncRelayCommand<SaveBackupSnapshot?>(RestoreGameSnapshotAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<SaveBackupSnapshot?> DeleteGameSnapshotCommand => deleteGameSnapshotCommand ?? (deleteGameSnapshotCommand = new RelayCommand<SaveBackupSnapshot?>(DeleteGameSnapshot));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<CloudGameItemViewModel?> OpenGameSaveFolderCommand => openGameSaveFolderCommand ?? (openGameSaveFolderCommand = new RelayCommand<CloudGameItemViewModel?>(OpenGameSaveFolder));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<CloudGameItemViewModel?> OpenGameSnapshotsFolderCommand => openGameSnapshotsFolderCommand ?? (openGameSnapshotsFolderCommand = new RelayCommand<CloudGameItemViewModel?>(OpenGameSnapshotsFolder));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<CloudGameItemViewModel?> BrowseGameCustomSaveLocationCommand => browseGameCustomSaveLocationCommand ?? (browseGameCustomSaveLocationCommand = new RelayCommand<CloudGameItemViewModel?>(BrowseGameCustomSaveLocation));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand SyncToCloudCommand => syncToCloudCommand ?? (syncToCloudCommand = new AsyncRelayCommand(SyncToCloudAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand SyncFromCloudCommand => syncFromCloudCommand ?? (syncFromCloudCommand = new AsyncRelayCommand(SyncFromCloudAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ConfigureRcloneCommand => configureRcloneCommand ?? (configureRcloneCommand = new RelayCommand(ConfigureRclone));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand BrowseLocalBackupPathCommand => browseLocalBackupPathCommand ?? (browseLocalBackupPathCommand = new RelayCommand(BrowseLocalBackupPath));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ResetLocalBackupPathCommand => resetLocalBackupPathCommand ?? (resetLocalBackupPathCommand = new RelayCommand(ResetLocalBackupPath));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenLocalBackupFolderCommand => openLocalBackupFolderCommand ?? (openLocalBackupFolderCommand = new RelayCommand(OpenLocalBackupFolder));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand BrowseRcloneExeCommand => browseRcloneExeCommand ?? (browseRcloneExeCommand = new RelayCommand(BrowseRcloneExe));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenRcloneWebsiteCommand => openRcloneWebsiteCommand ?? (openRcloneWebsiteCommand = new RelayCommand(OpenRcloneWebsite));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand ConnectGoogleDriveCommand => connectGoogleDriveCommand ?? (connectGoogleDriveCommand = new AsyncRelayCommand(ConnectGoogleDriveAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand DisconnectGoogleDriveCommand => disconnectGoogleDriveCommand ?? (disconnectGoogleDriveCommand = new RelayCommand(DisconnectGoogleDrive));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand ConnectOneDriveCommand => connectOneDriveCommand ?? (connectOneDriveCommand = new AsyncRelayCommand(ConnectOneDriveAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand DisconnectOneDriveCommand => disconnectOneDriveCommand ?? (disconnectOneDriveCommand = new RelayCommand(DisconnectOneDrive));

	public CloudSavesViewModel(CloudSavesService cloudSaves, SettingsService settings, SteamAppInfoCache appInfo, CoverCache covers, ToastService toast)
	{
		_cloudSaves = cloudSaves;
		_settings = settings;
		_appInfo = appInfo;
		_covers = covers;
		_toast = toast;
		UpdateProviderDetection();
	}

	public async Task InitializeAsync()
	{
		if (_allGames.Count == 0)
		{
			await ScanGamesAsync();
		}
	}

	[RelayCommand]
	public async Task ScanGamesAsync()
	{
		if (IsLoading)
		{
			return;
		}
		IsLoading = true;
		StatusMessage = "Scanning for game saves…";
		try
		{
			List<GameSaveTarget> obj = await Task.Run(() => _cloudSaves.EnumerateGameSaves());
			_allGames.Clear();
			foreach (GameSaveTarget t in obj)
			{
				CloudGameItemViewModel vm = new CloudGameItemViewModel(t, _covers.GetLocalPath(t.AppId));
				vm.RefreshSnapshots(_cloudSaves);
				_allGames.Add(vm);
			}
			ApplyFilter();
			UpdateProviderDetection();
			if (SelectedGame == null && FilteredGames.Count > 0)
			{
				SelectedGame = FilteredGames[0];
			}
			else if (SelectedGame != null)
			{
				SelectedGame = FilteredGames.FirstOrDefault((CloudGameItemViewModel g) => g.AppId == SelectedGame.AppId) ?? FilteredGames.FirstOrDefault();
			}
			StatusMessage = $"Found {_allGames.Count} game(s) with save data or snapshots.";
			_ = ResolveAllCoversAndNamesAsync();
		}
		catch (Exception ex)
		{
			StatusMessage = "Scan error: " + ex.Message;
		}
		finally
		{
			IsLoading = false;
		}
	}

	private void ApplyFilter()
	{
		FilteredGames.Clear();
		string q = SearchText.Trim();
		foreach (CloudGameItemViewModel g in _allGames)
		{
			if (string.IsNullOrWhiteSpace(q) || g.GameName.Contains(q, StringComparison.OrdinalIgnoreCase) || g.AppId.ToString().Contains(q, StringComparison.OrdinalIgnoreCase))
			{
				FilteredGames.Add(g);
			}
		}
		OnPropertyChanged("HasFilteredGames");
	}

	private async Task ResolveAllCoversAndNamesAsync()
	{
		List<CloudGameItemViewModel> games = _allGames.ToList();
		ParallelOptions parallelOptions = new ParallelOptions
		{
			MaxDegreeOfParallelism = 6
		};
		try
		{
			await Parallel.ForEachAsync(games, parallelOptions, async delegate(CloudGameItemViewModel g, CancellationToken ct)
			{
				await ResolveGameDetailsAsync(g);
			});
		}
		catch
		{
		}
	}

	private async Task ResolveGameDetailsAsync(CloudGameItemViewModel g)
	{
		_ = 2;
		try
		{
			if (string.IsNullOrEmpty(g.CoverPath))
			{
				string? local = _covers.GetLocalPath(g.AppId);
				if (local != null)
				{
					g.CoverPath = local;
				}
				else
				{
					string guess = SteamAppInfoCache.GuessHeaderImageUrl(g.AppId);
					local = await _covers.EnsureAsync(g.AppId, guess);
					if (!string.IsNullOrEmpty(local))
					{
						g.CoverPath = local;
					}
				}
			}
			if (!(g.GameName == g.AppId.ToString()))
			{
				return;
			}
			SteamAppInfo? steamAppInfo = _appInfo.GetCached(g.AppId);
			if (steamAppInfo is null)
			{
				steamAppInfo = await _appInfo.ResolveAsync(g.AppId);
			}
			SteamAppInfo? info = steamAppInfo;
			if (info != null && !string.IsNullOrWhiteSpace(info.Name))
			{
				g.GameName = info.Name;
			}
			if (string.IsNullOrEmpty(g.CoverPath) && !string.IsNullOrEmpty(info?.HeaderImage))
			{
				string? cover = await _covers.EnsureAsync(g.AppId, info.HeaderImage);
				if (!string.IsNullOrEmpty(cover))
				{
					g.CoverPath = cover;
				}
			}
		}
		catch
		{
		}
	}

	public void LoadSnapshotsForSelected()
	{
		Snapshots.Clear();
		if (SelectedGame == null)
		{
			return;
		}
		List<SaveBackupSnapshot> list = _cloudSaves.GetSnapshots(SelectedGame.AppId);
		foreach (SaveBackupSnapshot s in list)
		{
			Snapshots.Add(s);
		}
		DateTime? lastDate = ((list.Count > 0) ? new DateTime?(list[0].Timestamp) : ((DateTime?)null));
		SelectedGame.UpdateSnapshotCount(list.Count, lastDate);
	}

	[RelayCommand]
	public async Task BackupSelectedAsync()
	{
		if (SelectedGame == null)
		{
			return;
		}
		if (string.IsNullOrWhiteSpace(SelectedGame.SavePath) || !Directory.Exists(SelectedGame.SavePath))
		{
			_toast.Show("Cloud Saves", "No valid save path detected for this game.", error: true);
			return;
		}
		IsBusy = true;
		StatusMessage = "Creating backup snapshot for " + SelectedGame.GameName + "…";
		try
		{
			SaveBackupSnapshot snap = await Task.Run(() => _cloudSaves.CreateBackupSnapshot(SelectedGame.AppId, SelectedGame.GameName, SelectedGame.SavePath));
			LoadSnapshotsForSelected();
			_toast.Show("Cloud Saves", $"Backup created: {snap.SnapshotId} ({snap.FormattedSize})");
			StatusMessage = "Backup snapshot " + snap.SnapshotId + " created successfully.";
		}
		catch (Exception ex)
		{
			_toast.Show("Backup Failed", ex.Message, error: true);
			StatusMessage = "Backup failed: " + ex.Message;
		}
		finally
		{
			IsBusy = false;
		}
	}

	[RelayCommand]
	public async Task BackupAllAsync()
	{
		List<CloudGameItemViewModel> targets = _allGames.Where((CloudGameItemViewModel g) => g.HasSavePath).ToList();
		if (targets.Count == 0)
		{
			_toast.Show("Cloud Saves", "No games with active save folders found.", error: true);
			return;
		}
		IsBusy = true;
		StatusMessage = $"Backing up {targets.Count} game(s)…";
		int succeeded = 0;
		try
		{
			await Task.Run(delegate
			{
				foreach (CloudGameItemViewModel current in targets)
				{
					try
					{
						_cloudSaves.CreateBackupSnapshot(current.AppId, current.GameName, current.SavePath);
						current.RefreshSnapshots(_cloudSaves);
						succeeded++;
					}
					catch
					{
					}
				}
			});
			LoadSnapshotsForSelected();
			_toast.Show("Cloud Saves", $"Backed up {succeeded} game(s) successfully!");
			StatusMessage = $"Backed up {succeeded} of {targets.Count} game(s).";
		}
		finally
		{
			IsBusy = false;
		}
	}

	[RelayCommand]
	public async Task RestoreSnapshotAsync(SaveBackupSnapshot? snapshot)
	{
		if (snapshot == null || SelectedGame == null)
		{
			return;
		}
		IsBusy = true;
		StatusMessage = "Restoring snapshot " + snapshot.SnapshotId + "…";
		try
		{
			string target = (SelectedGame.HasSavePath ? SelectedGame.SavePath : snapshot.SourcePath);
			if (string.IsNullOrWhiteSpace(target))
			{
				_toast.Show("Restore Failed", "Could not determine target save directory.", error: true);
				return;
			}
			await Task.Run(delegate
			{
				_cloudSaves.RestoreSnapshot(snapshot, target);
			});
			LoadSnapshotsForSelected();
			(int, long, DateTime?) s = CloudSavesService.GetDirectoryStats(target);
			SelectedGame.UpdateStats(target, SelectedGame.LocationType, s.Item1, s.Item2, s.Item3);
			_toast.Show("Cloud Saves", "Restored snapshot " + snapshot.SnapshotId + " (Safety backup saved).");
			StatusMessage = "Restored snapshot " + snapshot.SnapshotId + " successfully.";
		}
		catch (Exception ex)
		{
			_toast.Show("Restore Failed", ex.Message, error: true);
			StatusMessage = "Restore failed: " + ex.Message;
		}
		finally
		{
			IsBusy = false;
		}
	}

	[RelayCommand]
	public void DeleteSnapshot(SaveBackupSnapshot? snapshot)
	{
		if (snapshot == null || SelectedGame == null)
		{
			return;
		}
		try
		{
			_cloudSaves.DeleteSnapshot(snapshot);
			LoadSnapshotsForSelected();
			_toast.Show("Cloud Saves", "Deleted snapshot " + snapshot.SnapshotId + ".");
		}
		catch (Exception ex)
		{
			_toast.Show("Delete Failed", ex.Message, error: true);
		}
	}

	[RelayCommand]
	public void BrowseCustomSaveLocation()
	{
		if (SelectedGame != null)
		{
			OpenFolderDialog dialog = new OpenFolderDialog
			{
				Title = "Select Save Folder for " + SelectedGame.GameName,
				InitialDirectory = (SelectedGame.HasSavePath ? SelectedGame.SavePath : null)
			};
			if (dialog.ShowDialog() == true)
			{
				string chosen = dialog.FolderName;
				_settings.SetCustomSavePath(SelectedGame.AppId, chosen);
				(int, long, DateTime?) stats = CloudSavesService.GetDirectoryStats(chosen);
				SelectedGame.UpdateStats(chosen, SaveLocationType.Custom, stats.Item1, stats.Item2, stats.Item3);
				_toast.Show("Cloud Saves", "Custom save location set: " + chosen);
			}
		}
	}

	[RelayCommand]
	public void ResetCustomSaveLocation()
	{
		if (SelectedGame != null)
		{
			_settings.SetCustomSavePath(SelectedGame.AppId, null);
			var (type, path, count, bytes, lastMod) = _cloudSaves.DetectSavePath(SelectedGame.AppId, SelectedGame.GameName);
			SelectedGame.UpdateStats(path ?? "", type, count, bytes, lastMod);
			_toast.Show("Cloud Saves", "Reset save path to auto-detection.");
		}
	}

	[RelayCommand]
	public void OpenLiveSaveFolder()
	{
		if (SelectedGame != null && !string.IsNullOrWhiteSpace(SelectedGame.SavePath))
		{
			SteamService.ShowInExplorer(SelectedGame.SavePath);
		}
	}

	[RelayCommand]
	public void OpenSnapshotsFolder()
	{
		if (SelectedGame == null)
		{
			SteamService.ShowInExplorer(_cloudSaves.BaseBackupDir);
			return;
		}
		string dir = _cloudSaves.GetAppBackupDir(SelectedGame.AppId);
		if (!Directory.Exists(dir))
		{
			Directory.CreateDirectory(dir);
		}
		SteamService.ShowInExplorer(dir);
	}

	[RelayCommand]
	public void ToggleGameExpanded(CloudGameItemViewModel? game)
	{
		if (game != null)
		{
			SelectedGame = game;
			game.IsExpanded = !game.IsExpanded;
			if (game.IsExpanded && game.Snapshots.Count == 0)
			{
				game.RefreshSnapshots(_cloudSaves);
			}
		}
	}

	[RelayCommand]
	public async Task BackupGameAsync(CloudGameItemViewModel? game)
	{
		CloudGameItemViewModel? target = game ?? SelectedGame;
		if (target == null)
		{
			return;
		}
		SelectedGame = target;
		if (string.IsNullOrWhiteSpace(target.SavePath) || !Directory.Exists(target.SavePath))
		{
			_toast.Show("Cloud Saves", "No valid save path detected for this game.", error: true);
			return;
		}
		IsBusy = true;
		StatusMessage = "Creating backup snapshot for " + target.GameName + "…";
		try
		{
			SaveBackupSnapshot snap = await Task.Run(() => _cloudSaves.CreateBackupSnapshot(target.AppId, target.GameName, target.SavePath));
			target.RefreshSnapshots(_cloudSaves);
			target.IsExpanded = true;
			LoadSnapshotsForSelected();
			_toast.Show("Cloud Saves", $"Backup created: {snap.SnapshotId} ({snap.FormattedSize})");
			StatusMessage = "Backup snapshot " + snap.SnapshotId + " created successfully.";
		}
		catch (Exception ex)
		{
			_toast.Show("Backup Failed", ex.Message, error: true);
			StatusMessage = "Backup failed: " + ex.Message;
		}
		finally
		{
			IsBusy = false;
		}
	}

	[RelayCommand]
	public async Task RestoreGameSnapshotAsync(SaveBackupSnapshot? snapshot)
	{
		if (snapshot == null)
		{
			return;
		}
		CloudGameItemViewModel? game = _allGames.FirstOrDefault((CloudGameItemViewModel g) => g.AppId == snapshot.AppId) ?? SelectedGame;
		if (game != null)
		{
			SelectedGame = game;
		}
		IsBusy = true;
		StatusMessage = "Restoring snapshot " + snapshot.SnapshotId + "…";
		try
		{
			string target = ((game != null && game.HasSavePath) ? game.SavePath : snapshot.SourcePath);
			if (string.IsNullOrWhiteSpace(target))
			{
				_toast.Show("Restore Failed", "Could not determine target save directory.", error: true);
				return;
			}
			await Task.Run(delegate
			{
				_cloudSaves.RestoreSnapshot(snapshot, target);
			});
			game?.RefreshSnapshots(_cloudSaves);
			LoadSnapshotsForSelected();
			if (game != null)
			{
				(int, long, DateTime?) s = CloudSavesService.GetDirectoryStats(target);
				game.UpdateStats(target, game.LocationType, s.Item1, s.Item2, s.Item3);
			}
			_toast.Show("Cloud Saves", "Restored snapshot " + snapshot.SnapshotId + " (Safety backup saved).");
			StatusMessage = "Restored snapshot " + snapshot.SnapshotId + " successfully.";
		}
		catch (Exception ex)
		{
			_toast.Show("Restore Failed", ex.Message, error: true);
			StatusMessage = "Restore failed: " + ex.Message;
		}
		finally
		{
			IsBusy = false;
		}
	}

	[RelayCommand]
	public void DeleteGameSnapshot(SaveBackupSnapshot? snapshot)
	{
		if (snapshot == null)
		{
			return;
		}
		CloudGameItemViewModel? game = _allGames.FirstOrDefault((CloudGameItemViewModel g) => g.AppId == snapshot.AppId) ?? SelectedGame;
		try
		{
			_cloudSaves.DeleteSnapshot(snapshot);
			game?.RefreshSnapshots(_cloudSaves);
			LoadSnapshotsForSelected();
			_toast.Show("Cloud Saves", "Deleted snapshot " + snapshot.SnapshotId + ".");
		}
		catch (Exception ex)
		{
			_toast.Show("Delete Failed", ex.Message, error: true);
		}
	}

	[RelayCommand]
	public void OpenGameSaveFolder(CloudGameItemViewModel? game)
	{
		CloudGameItemViewModel? target = game ?? SelectedGame;
		if (target != null && !string.IsNullOrWhiteSpace(target.SavePath))
		{
			SelectedGame = target;
			SteamService.ShowInExplorer(target.SavePath);
		}
	}

	[RelayCommand]
	public void OpenGameSnapshotsFolder(CloudGameItemViewModel? game)
	{
		CloudGameItemViewModel? target = game ?? SelectedGame;
		if (target == null)
		{
			SteamService.ShowInExplorer(_cloudSaves.BaseBackupDir);
			return;
		}
		SelectedGame = target;
		string dir = _cloudSaves.GetAppBackupDir(target.AppId);
		if (!Directory.Exists(dir))
		{
			Directory.CreateDirectory(dir);
		}
		SteamService.ShowInExplorer(dir);
	}

	[RelayCommand]
	public void BrowseGameCustomSaveLocation(CloudGameItemViewModel? game)
	{
		CloudGameItemViewModel? target = game ?? SelectedGame;
		if (target != null)
		{
			SelectedGame = target;
			OpenFolderDialog dialog = new OpenFolderDialog
			{
				Title = "Select Save Folder for " + target.GameName,
				InitialDirectory = (target.HasSavePath ? target.SavePath : null)
			};
			if (dialog.ShowDialog() == true)
			{
				string chosen = dialog.FolderName;
				_settings.SetCustomSavePath(target.AppId, chosen);
				(int, long, DateTime?) stats = CloudSavesService.GetDirectoryStats(chosen);
				target.UpdateStats(chosen, SaveLocationType.Custom, stats.Item1, stats.Item2, stats.Item3);
				_toast.Show("Cloud Saves", "Custom save location set: " + chosen);
			}
		}
	}

	[RelayCommand]
	public async Task SyncToCloudAsync()
	{
		if (IsBusy)
		{
			return;
		}
		IsBusy = true;
		StatusMessage = "Syncing backups to " + SelectedProvider + "…";
		Progress<string> progress = new Progress<string>(delegate(string msg)
		{
			StatusMessage = msg;
		});
		try
		{
			CloudSyncResult res = await _cloudSaves.SyncToCloudAsync(progress);
			if (res.Success)
			{
				_toast.Show("Cloud Sync", res.Message);
			}
			else
			{
				_toast.Show("Cloud Sync Error", res.Message, error: true);
			}
			StatusMessage = res.Message;
		}
		catch (Exception ex)
		{
			_toast.Show("Cloud Sync Error", ex.Message, error: true);
			StatusMessage = "Sync error: " + ex.Message;
		}
		finally
		{
			IsBusy = false;
		}
	}

	[RelayCommand]
	public async Task SyncFromCloudAsync()
	{
		if (IsBusy)
		{
			return;
		}
		IsBusy = true;
		StatusMessage = "Restoring backups from " + SelectedProvider + "…";
		Progress<string> progress = new Progress<string>(delegate(string msg)
		{
			StatusMessage = msg;
		});
		try
		{
			CloudSyncResult res = await _cloudSaves.SyncFromCloudAsync(progress);
			if (res.Success)
			{
				_toast.Show("Cloud Restore", res.Message);
				await ScanGamesAsync();
			}
			else
			{
				_toast.Show("Cloud Restore Error", res.Message, error: true);
			}
			StatusMessage = res.Message;
		}
		catch (Exception ex)
		{
			_toast.Show("Cloud Restore Error", ex.Message, error: true);
			StatusMessage = "Restore error: " + ex.Message;
		}
		finally
		{
			IsBusy = false;
		}
	}

	[RelayCommand]
	public void ConfigureRclone()
	{
		if (_cloudSaves.LaunchRcloneConfig())
		{
			_toast.Show("Rclone", "Opened rclone interactive configuration in a new window.");
		}
		else
		{
			_toast.Show("Rclone", "Failed to start rclone. Please verify rclone path.", error: true);
		}
	}

	[RelayCommand]
	public void BrowseLocalBackupPath()
	{
		OpenFolderDialog dialog = new OpenFolderDialog
		{
			Title = "Select Destination Folder for Local Backups",
			InitialDirectory = (Directory.Exists(_cloudSaves.BaseBackupDir) ? _cloudSaves.BaseBackupDir : null)
		};
		if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
		{
			LocalBackupPath = dialog.FolderName;
			_toast.Show("Local Backups", "Backup location updated: " + dialog.FolderName);
		}
	}

	[RelayCommand]
	public void ResetLocalBackupPath()
	{
		LocalBackupPath = "";
		_toast.Show("Local Backups", "Reset backup directory to default (%APPDATA%\\DataJackUI\\save_backups).");
	}

	[RelayCommand]
	public void OpenLocalBackupFolder()
	{
		string dir = _cloudSaves.BaseBackupDir;
		try
		{
			Directory.CreateDirectory(dir);
			Process.Start(new ProcessStartInfo
			{
				FileName = dir,
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			_toast.Show("Open Folder Error", ex.Message, error: true);
		}
	}

	[RelayCommand]
	public void BrowseRcloneExe()
	{
		OpenFileDialog dialog = new OpenFileDialog
		{
			Title = "Locate rclone.exe",
			Filter = "rclone executable (rclone.exe)|rclone.exe|All files (*.*)|*.*"
		};
		if (dialog.ShowDialog() == true)
		{
			RcloneExePath = dialog.FileName;
		}
	}

	[RelayCommand]
	public void OpenRcloneWebsite()
	{
		SteamService.OpenUrl("https://rclone.org/downloads/");
	}

	[RelayCommand]
	public async Task ConnectGoogleDriveAsync()
	{
		if (IsBusy)
		{
			return;
		}
		IsBusy = true;
		StatusMessage = "Connecting to Google Drive… Please complete authorization in your browser.";
		try
		{
			(bool, string, string?) res = await _cloudSaves.ConnectGoogleDriveAsync(delegate(string msg)
			{
				StatusMessage = msg;
			});
			if (res.Item1)
			{
				_toast.Show("Google Drive", "Connected successfully as " + (res.Item3 ?? "Google User") + ".");
				UpdateProviderDetection();
			}
			else
			{
				_toast.Show("Google Drive", res.Item2, error: true);
			}
			StatusMessage = res.Item2;
		}
		catch (Exception ex)
		{
			_toast.Show("Google Drive Error", ex.Message, error: true);
			StatusMessage = "Google Drive auth error: " + ex.Message;
		}
		finally
		{
			IsBusy = false;
		}
	}

	[RelayCommand]
	public void DisconnectGoogleDrive()
	{
		_cloudSaves.DisconnectGoogleDrive();
		UpdateProviderDetection();
		_toast.Show("Google Drive", "Disconnected Google Drive account.");
	}

	[RelayCommand]
	public async Task ConnectOneDriveAsync()
	{
		if (IsBusy)
		{
			return;
		}
		IsBusy = true;
		StatusMessage = "Connecting to OneDrive… Please complete authorization in your browser.";
		try
		{
			(bool, string, string?) res = await _cloudSaves.ConnectOneDriveAsync(delegate(string msg)
			{
				StatusMessage = msg;
			});
			if (res.Item1)
			{
				_toast.Show("OneDrive", "Connected successfully as " + (res.Item3 ?? "Microsoft User") + ".");
				UpdateProviderDetection();
			}
			else
			{
				_toast.Show("OneDrive", res.Item2, error: true);
			}
			StatusMessage = res.Item2;
		}
		catch (Exception ex)
		{
			_toast.Show("OneDrive Error", ex.Message, error: true);
			StatusMessage = "OneDrive auth error: " + ex.Message;
		}
		finally
		{
			IsBusy = false;
		}
	}

	[RelayCommand]
	public void DisconnectOneDrive()
	{
		_cloudSaves.DisconnectOneDrive();
		UpdateProviderDetection();
		_toast.Show("OneDrive", "Disconnected OneDrive account.");
	}

	public void UpdateProviderDetection()
	{
		IsOneDriveConnected = _cloudSaves.IsOneDriveConnected;
		OneDriveAccount = _cloudSaves.GetOneDriveAccount();
		if (IsOneDriveConnected)
		{
			OneDriveStatus = ((!string.IsNullOrEmpty(OneDriveAccount)) ? ("Connected (" + OneDriveAccount + ")") : "Connected");
		}
		else
		{
			string? oneDrive = _cloudSaves.ResolveOneDriveFolder();
			OneDriveStatus = ((oneDrive != null) ? "Local folder detected" : "Not connected");
		}
		IsGoogleDriveConnected = _cloudSaves.IsGoogleDriveConnected;
		GoogleDriveAccount = _cloudSaves.GetGoogleDriveAccount();
		if (IsGoogleDriveConnected)
		{
			GoogleDriveStatus = ((!string.IsNullOrEmpty(GoogleDriveAccount)) ? ("Connected (" + GoogleDriveAccount + ")") : "Connected");
		}
		else
		{
			string? gdrive = _cloudSaves.ResolveGoogleDriveFolder();
			GoogleDriveStatus = ((gdrive != null) ? "Local folder detected" : "Not connected");
		}
		string? rclone = _cloudSaves.FindRcloneExe();
		IsRcloneDetected = rclone != null;
		RcloneStatus = ((rclone != null) ? "Ready" : "Not found (click to configure)");
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSearchTextChanged(string value)
	{
		ApplyFilter();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedGameChanged(CloudGameItemViewModel? value)
	{
		LoadSnapshotsForSelected();
		if (value != null)
		{
			_ = ResolveGameDetailsAsync(value);
		}
	}
}
