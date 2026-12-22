using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;
using DataJackUIGui.Services.Downloads;
using Microsoft.Win32;

namespace DataJackUIGui.ViewModels;

public class SettingsViewModel : ObservableObject
{
	private readonly SettingsService _settings;

	private readonly AuthService _auth;

	private readonly SteamService _steam;

	private readonly UpdateService _updateService;

	private readonly UnlockerService? _unlocker;

	private readonly SteamAutoCrackService? _sac;

	private readonly DownloadQueue? _queue;

	private readonly ManifestJobFactory? _jobs;

	[ObservableProperty]
	private bool _isCheckingForUpdates;

	[ObservableProperty]
	private bool _isDownloadingUpdate;

	[ObservableProperty]
	private double _downloadProgress;

	[ObservableProperty]
	private string? _updateStatusText;

	[ObservableProperty]
	private string _updateStatusColor = "#9ca3af";

	[ObservableProperty]
	private string _latestAppVersionBadge = "";

	[ObservableProperty]
	private bool _isCheckingIceBreaker;

	[ObservableProperty]
	private bool _isUpdatingIceBreaker;

	[ObservableProperty]
	private double _iceBreakerDownloadProgress;

	[ObservableProperty]
	private bool _iceBreakerUpdateAvailable;

	[ObservableProperty]
	private string? _iceBreakerVersionBadge;

	[ObservableProperty]
	private string? _iceBreakerStatusText;

	[ObservableProperty]
	private string _iceBreakerStatusColor = "#9ca3af";

	[ObservableProperty]
	private string? _displayName;

	[ObservableProperty]
	private string _username = "anonymous";

	[ObservableProperty]
	private string? _userId;

	[ObservableProperty]
	private string? _email;

	[ObservableProperty]
	private string? _avatarUrl;

	[ObservableProperty]
	private ImageSource? _avatarImage;

	[ObservableProperty]
	private bool _isAvatarDialogOpen;

	[ObservableProperty]
	private string _avatarUrlInput = "";

	[ObservableProperty]
	private bool _isEditingProfile;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsRealUser")]
	private bool _isGuest = true;

	[ObservableProperty]
	private string? _loginRequiredMessage;

	[ObservableProperty]
	private string _steamPath = "";

	[ObservableProperty]
	private bool _isSteamOverridden;

	[ObservableProperty]
	private string _steamSource = "";

	[ObservableProperty]
	private string? _steamWarning;

	[ObservableProperty]
	private bool _autoUpdateApps;

	[ObservableProperty]
	private bool _fastFetch;

	[ObservableProperty]
	private bool _donateKeys;

	[ObservableProperty]
	private DnsModeOption _selectedDnsMode;

	private const string RunKeyPath = "SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string RunValueName = "DataJackUI";

	[ObservableProperty]
	private bool _startWithWindows;

	[ObservableProperty]
	private bool _minimizeToTray;

	[ObservableProperty]
	private string _steamWebApiKey = "";

	[ObservableProperty]
	private string _toolsPath = "";

	[ObservableProperty]
	private string _cloudSavesBackupPath = "";

	[ObservableProperty]
	private bool _hasCustomCloudSavesBackupPath;

	[ObservableProperty]
	private LanguageOption _selectedLanguage;

	private bool _suppressLanguagePrompt;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? launchSteamAutoCrackCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? dismissLoginRequiredCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? browseCloudSavesBackupFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? resetCloudSavesBackupFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openCloudSavesBackupFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? startEditProfileCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? finishEditProfileCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? toggleEditProfileCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openAvatarDialogCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? closeAvatarDialogCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? pickLocalAvatarCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? applyAvatarUrlCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? resetAvatarCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? signInCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? overrideSteamFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? clearSteamOverrideCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openSteamFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openWebsiteCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? checkForUpdatesCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? applyUpdateCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? checkIceBreakerUpdatesCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? updateIceBreakerCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? signOutCommand;

	public string CurrentAppVersion => "v" + (typeof(SettingsViewModel).Assembly.GetName().Version?.ToString(3) ?? "2.21.0");

	public bool HasCustomAvatar => !string.IsNullOrWhiteSpace(_settings.CustomAvatarPath);

	public bool IsRealUser => !IsGuest;

	public ObservableCollection<DnsModeOption> DnsModeOptions { get; } = new ObservableCollection<DnsModeOption>
	{
		new DnsModeOption("Automatic (fallback on failure)", "Auto"),
		new DnsModeOption("Always use Cloudflare", "Always"),
		new DnsModeOption("Use system DNS only", "Never")
	};

	public Action? RequestShowWindow { get; set; }

	public string EffectiveCloudSavesBackupPath
	{
		get
		{
			if (string.IsNullOrWhiteSpace(_settings.CloudSavesLocalPath))
			{
				return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUI", "save_backups");
			}
			return _settings.CloudSavesLocalPath;
		}
	}

	public ObservableCollection<LanguageOption> LanguageOptions { get; } = new ObservableCollection<LanguageOption>
	{
		new LanguageOption(Strings.Settings_Language_SystemDefault, null),
		new LanguageOption("English", "en")
	};

	public Func<Task>? RequestSignIn { get; set; }

	public Action? RequestRestart { get; set; }

	public Action? RequestRestartPrompt { get; set; }

	public bool HasStagedUpdate => _updateService.HasStagedUpdate;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsCheckingForUpdates
	{
		get
		{
			return _isCheckingForUpdates;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isCheckingForUpdates, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsCheckingForUpdates);
				_isCheckingForUpdates = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsCheckingForUpdates);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsDownloadingUpdate
	{
		get
		{
			return _isDownloadingUpdate;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isDownloadingUpdate, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsDownloadingUpdate);
				_isDownloadingUpdate = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsDownloadingUpdate);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public double DownloadProgress
	{
		get
		{
			return _downloadProgress;
		}
		set
		{
			if (!EqualityComparer<double>.Default.Equals(_downloadProgress, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DownloadProgress);
				_downloadProgress = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DownloadProgress);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? UpdateStatusText
	{
		get
		{
			return _updateStatusText;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_updateStatusText, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.UpdateStatusText);
				_updateStatusText = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.UpdateStatusText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string UpdateStatusColor
	{
		get
		{
			return _updateStatusColor;
		}
		[MemberNotNull("_updateStatusColor")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_updateStatusColor, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.UpdateStatusColor);
				_updateStatusColor = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.UpdateStatusColor);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string LatestAppVersionBadge
	{
		get
		{
			return _latestAppVersionBadge;
		}
		[MemberNotNull("_latestAppVersionBadge")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_latestAppVersionBadge, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.LatestAppVersionBadge);
				_latestAppVersionBadge = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.LatestAppVersionBadge);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsCheckingIceBreaker
	{
		get
		{
			return _isCheckingIceBreaker;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isCheckingIceBreaker, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsCheckingIceBreaker);
				_isCheckingIceBreaker = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsCheckingIceBreaker);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsUpdatingIceBreaker
	{
		get
		{
			return _isUpdatingIceBreaker;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isUpdatingIceBreaker, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsUpdatingIceBreaker);
				_isUpdatingIceBreaker = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsUpdatingIceBreaker);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public double IceBreakerDownloadProgress
	{
		get
		{
			return _iceBreakerDownloadProgress;
		}
		set
		{
			if (!EqualityComparer<double>.Default.Equals(_iceBreakerDownloadProgress, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IceBreakerDownloadProgress);
				_iceBreakerDownloadProgress = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IceBreakerDownloadProgress);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IceBreakerUpdateAvailable
	{
		get
		{
			return _iceBreakerUpdateAvailable;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_iceBreakerUpdateAvailable, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IceBreakerUpdateAvailable);
				_iceBreakerUpdateAvailable = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IceBreakerUpdateAvailable);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? IceBreakerVersionBadge
	{
		get
		{
			return _iceBreakerVersionBadge;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_iceBreakerVersionBadge, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IceBreakerVersionBadge);
				_iceBreakerVersionBadge = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IceBreakerVersionBadge);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? IceBreakerStatusText
	{
		get
		{
			return _iceBreakerStatusText;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_iceBreakerStatusText, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IceBreakerStatusText);
				_iceBreakerStatusText = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IceBreakerStatusText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string IceBreakerStatusColor
	{
		get
		{
			return _iceBreakerStatusColor;
		}
		[MemberNotNull("_iceBreakerStatusColor")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_iceBreakerStatusColor, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IceBreakerStatusColor);
				_iceBreakerStatusColor = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IceBreakerStatusColor);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? DisplayName
	{
		get
		{
			return _displayName;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_displayName, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DisplayName);
				_displayName = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DisplayName);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string Username
	{
		get
		{
			return _username;
		}
		[MemberNotNull("_username")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_username, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Username);
				_username = value;
				OnUsernameChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Username);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? UserId
	{
		get
		{
			return _userId;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_userId, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.UserId);
				_userId = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.UserId);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? Email
	{
		get
		{
			return _email;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_email, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Email);
				_email = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Email);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? AvatarUrl
	{
		get
		{
			return _avatarUrl;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_avatarUrl, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.AvatarUrl);
				_avatarUrl = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.AvatarUrl);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public ImageSource? AvatarImage
	{
		get
		{
			return _avatarImage;
		}
		set
		{
			if (!EqualityComparer<ImageSource>.Default.Equals(_avatarImage, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.AvatarImage);
				_avatarImage = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.AvatarImage);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsAvatarDialogOpen
	{
		get
		{
			return _isAvatarDialogOpen;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isAvatarDialogOpen, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsAvatarDialogOpen);
				_isAvatarDialogOpen = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsAvatarDialogOpen);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string AvatarUrlInput
	{
		get
		{
			return _avatarUrlInput;
		}
		[MemberNotNull("_avatarUrlInput")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_avatarUrlInput, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.AvatarUrlInput);
				_avatarUrlInput = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.AvatarUrlInput);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsEditingProfile
	{
		get
		{
			return _isEditingProfile;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isEditingProfile, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsEditingProfile);
				_isEditingProfile = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsEditingProfile);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsGuest
	{
		get
		{
			return _isGuest;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isGuest, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsGuest);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsRealUser);
				_isGuest = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsGuest);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsRealUser);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? LoginRequiredMessage
	{
		get
		{
			return _loginRequiredMessage;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_loginRequiredMessage, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.LoginRequiredMessage);
				_loginRequiredMessage = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.LoginRequiredMessage);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SteamPath
	{
		get
		{
			return _steamPath;
		}
		[MemberNotNull("_steamPath")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_steamPath, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SteamPath);
				_steamPath = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SteamPath);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsSteamOverridden
	{
		get
		{
			return _isSteamOverridden;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isSteamOverridden, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsSteamOverridden);
				_isSteamOverridden = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsSteamOverridden);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SteamSource
	{
		get
		{
			return _steamSource;
		}
		[MemberNotNull("_steamSource")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_steamSource, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SteamSource);
				_steamSource = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SteamSource);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? SteamWarning
	{
		get
		{
			return _steamWarning;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_steamWarning, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SteamWarning);
				_steamWarning = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SteamWarning);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool AutoUpdateApps
	{
		get
		{
			return _autoUpdateApps;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_autoUpdateApps, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.AutoUpdateApps);
				_autoUpdateApps = value;
				OnAutoUpdateAppsChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.AutoUpdateApps);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool FastFetch
	{
		get
		{
			return _fastFetch;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_fastFetch, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.FastFetch);
				_fastFetch = value;
				OnFastFetchChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.FastFetch);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool DonateKeys
	{
		get
		{
			return _donateKeys;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_donateKeys, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DonateKeys);
				_donateKeys = value;
				OnDonateKeysChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DonateKeys);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public DnsModeOption SelectedDnsMode
	{
		get
		{
			return _selectedDnsMode;
		}
		[MemberNotNull("_selectedDnsMode")]
		set
		{
			if (!EqualityComparer<DnsModeOption>.Default.Equals(_selectedDnsMode, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedDnsMode);
				_selectedDnsMode = value;
				OnSelectedDnsModeChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedDnsMode);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool StartWithWindows
	{
		get
		{
			return _startWithWindows;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_startWithWindows, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.StartWithWindows);
				_startWithWindows = value;
				OnStartWithWindowsChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.StartWithWindows);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool MinimizeToTray
	{
		get
		{
			return _minimizeToTray;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_minimizeToTray, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.MinimizeToTray);
				_minimizeToTray = value;
				OnMinimizeToTrayChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.MinimizeToTray);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SteamWebApiKey
	{
		get
		{
			return _steamWebApiKey;
		}
		[MemberNotNull("_steamWebApiKey")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_steamWebApiKey, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SteamWebApiKey);
				_steamWebApiKey = value;
				OnSteamWebApiKeyChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SteamWebApiKey);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string ToolsPath
	{
		get
		{
			return _toolsPath;
		}
		[MemberNotNull("_toolsPath")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_toolsPath, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ToolsPath);
				_toolsPath = value;
				OnToolsPathChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ToolsPath);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string CloudSavesBackupPath
	{
		get
		{
			return _cloudSavesBackupPath;
		}
		[MemberNotNull("_cloudSavesBackupPath")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_cloudSavesBackupPath, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CloudSavesBackupPath);
				_cloudSavesBackupPath = value;
				OnCloudSavesBackupPathChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CloudSavesBackupPath);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool HasCustomCloudSavesBackupPath
	{
		get
		{
			return _hasCustomCloudSavesBackupPath;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_hasCustomCloudSavesBackupPath, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasCustomCloudSavesBackupPath);
				_hasCustomCloudSavesBackupPath = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasCustomCloudSavesBackupPath);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public LanguageOption SelectedLanguage
	{
		get
		{
			return _selectedLanguage;
		}
		[MemberNotNull("_selectedLanguage")]
		set
		{
			if (!EqualityComparer<LanguageOption>.Default.Equals(_selectedLanguage, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedLanguage);
				_selectedLanguage = value;
				OnSelectedLanguageChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedLanguage);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand LaunchSteamAutoCrackCommand => launchSteamAutoCrackCommand ?? (launchSteamAutoCrackCommand = new AsyncRelayCommand(LaunchSteamAutoCrack));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand DismissLoginRequiredCommand => dismissLoginRequiredCommand ?? (dismissLoginRequiredCommand = new RelayCommand(DismissLoginRequired));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand BrowseCloudSavesBackupFolderCommand => browseCloudSavesBackupFolderCommand ?? (browseCloudSavesBackupFolderCommand = new RelayCommand(BrowseCloudSavesBackupFolder));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ResetCloudSavesBackupFolderCommand => resetCloudSavesBackupFolderCommand ?? (resetCloudSavesBackupFolderCommand = new RelayCommand(ResetCloudSavesBackupFolder));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenCloudSavesBackupFolderCommand => openCloudSavesBackupFolderCommand ?? (openCloudSavesBackupFolderCommand = new RelayCommand(OpenCloudSavesBackupFolder));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand StartEditProfileCommand => startEditProfileCommand ?? (startEditProfileCommand = new RelayCommand(StartEditProfile));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand FinishEditProfileCommand => finishEditProfileCommand ?? (finishEditProfileCommand = new RelayCommand(FinishEditProfile));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ToggleEditProfileCommand => toggleEditProfileCommand ?? (toggleEditProfileCommand = new RelayCommand(ToggleEditProfile));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenAvatarDialogCommand => openAvatarDialogCommand ?? (openAvatarDialogCommand = new RelayCommand(OpenAvatarDialog));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CloseAvatarDialogCommand => closeAvatarDialogCommand ?? (closeAvatarDialogCommand = new RelayCommand(CloseAvatarDialog));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand PickLocalAvatarCommand => pickLocalAvatarCommand ?? (pickLocalAvatarCommand = new RelayCommand(PickLocalAvatar));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ApplyAvatarUrlCommand => applyAvatarUrlCommand ?? (applyAvatarUrlCommand = new RelayCommand(ApplyAvatarUrl));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ResetAvatarCommand => resetAvatarCommand ?? (resetAvatarCommand = new RelayCommand(ResetAvatar));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand SignInCommand => signInCommand ?? (signInCommand = new AsyncRelayCommand(SignInAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OverrideSteamFolderCommand => overrideSteamFolderCommand ?? (overrideSteamFolderCommand = new RelayCommand(OverrideSteamFolder));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ClearSteamOverrideCommand => clearSteamOverrideCommand ?? (clearSteamOverrideCommand = new RelayCommand(ClearSteamOverride));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenSteamFolderCommand => openSteamFolderCommand ?? (openSteamFolderCommand = new RelayCommand(OpenSteamFolder));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenWebsiteCommand => openWebsiteCommand ?? (openWebsiteCommand = new RelayCommand(OpenWebsite));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand CheckForUpdatesCommand => checkForUpdatesCommand ?? (checkForUpdatesCommand = new AsyncRelayCommand(CheckForUpdatesAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ApplyUpdateCommand => applyUpdateCommand ?? (applyUpdateCommand = new RelayCommand(ApplyUpdate));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand CheckIceBreakerUpdatesCommand => checkIceBreakerUpdatesCommand ?? (checkIceBreakerUpdatesCommand = new AsyncRelayCommand(CheckIceBreakerUpdatesAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand UpdateIceBreakerCommand => updateIceBreakerCommand ?? (updateIceBreakerCommand = new AsyncRelayCommand(UpdateIceBreakerAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand SignOutCommand => signOutCommand ?? (signOutCommand = new RelayCommand(SignOut));

	[RelayCommand]
	private async Task LaunchSteamAutoCrack()
	{
		if (_sac == null)
		{
			return;
		}
		if (await _sac.TryLaunchIfReadyAsync())
		{
			try
			{
				bool flag = _queue != null && _jobs != null && _queue.FindActive("tool:steamautocrack") == null;
				if (flag)
				{
					flag = await _sac.IsUpdateAvailableAsync();
				}
				if (flag)
				{
					_queue!.Enqueue(_jobs!.CreateSteamAutoCrackJob(launchWhenDone: false));
				}
				return;
			}
			catch
			{
				return;
			}
		}
		if (_queue != null && _jobs != null)
		{
			_queue.Enqueue(_jobs.CreateSteamAutoCrackJob());
		}
	}

	[RelayCommand]
	private void DismissLoginRequired()
	{
		LoginRequiredMessage = null;
	}

	[RelayCommand]
	private void BrowseCloudSavesBackupFolder()
	{
		OpenFolderDialog dialog = new OpenFolderDialog
		{
			Title = "Select Destination Folder for Local Backups",
			InitialDirectory = (Directory.Exists(EffectiveCloudSavesBackupPath) ? EffectiveCloudSavesBackupPath : "")
		};
		if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
		{
			CloudSavesBackupPath = dialog.FolderName;
		}
	}

	[RelayCommand]
	private void ResetCloudSavesBackupFolder()
	{
		CloudSavesBackupPath = "";
	}

	[RelayCommand]
	private void OpenCloudSavesBackupFolder()
	{
		string dir = EffectiveCloudSavesBackupPath;
		try
		{
			Directory.CreateDirectory(dir);
			Process.Start(new ProcessStartInfo(dir)
			{
				UseShellExecute = true
			});
		}
		catch
		{
		}
	}

	public SettingsViewModel(SettingsService settings, AuthService auth, SteamService steam, UpdateService updateService, UnlockerService? unlocker = null, SteamAutoCrackService? sac = null, DownloadQueue? queue = null, ManifestJobFactory? jobs = null)
	{
		_settings = settings;
		_auth = auth;
		_steam = steam;
		_updateService = updateService;
		_unlocker = unlocker;
		_sac = sac;
		_queue = queue;
		_jobs = jobs;
		_auth.AuthStateChanged += RefreshAccount;
		RefreshAccount();
		RefreshSteam();
		_latestAppVersionBadge = CurrentAppVersion;
		_ = FetchLatestAppVersionAsync();
		if (_unlocker != null)
		{
			_ = CheckIceBreakerUpdatesAsync();
		}
		_autoUpdateApps = settings.AutoUpdateApps;
		_fastFetch = settings.FastFetch;
		_donateKeys = settings.DonateKeys;
		_startWithWindows = settings.StartWithWindows;
		_minimizeToTray = settings.MinimizeToTray;
		_steamWebApiKey = settings.SteamWebApiKey ?? "";
		_toolsPath = settings.ToolsPath ?? "";
		_cloudSavesBackupPath = settings.CloudSavesLocalPath ?? "";
		_hasCustomCloudSavesBackupPath = !string.IsNullOrWhiteSpace(settings.CloudSavesLocalPath);
		_suppressLanguagePrompt = true;
		_selectedLanguage = LanguageOptions.FirstOrDefault((LanguageOption o) => o.Tag == settings.Language) ?? LanguageOptions[0];
		_suppressLanguagePrompt = false;
		_selectedDnsMode = DnsModeOptions.FirstOrDefault((DnsModeOption o) => o.Tag == settings.DnsMode) ?? DnsModeOptions[0];
	}

	private void RefreshSteam()
	{
		string? path = _steam.EffectivePath;
		IsSteamOverridden = _steam.IsOverridden;
		SteamPath = path ?? Strings.Settings_SteamNotFound;
		SteamSource = (IsSteamOverridden ? Strings.Settings_SteamSource_Custom : ((path == null) ? Strings.Settings_SteamSource_NotFound : Strings.Settings_SteamSource_Auto));
		SteamWarning = ((path != null && !_steam.IsValid) ? Strings.Settings_SteamWarning_NoExe : null);
	}

	public void RefreshAccount()
	{
		Dispatcher? dispatcher = Application.Current?.Dispatcher;
		if (dispatcher != null && !dispatcher.CheckAccess())
		{
			dispatcher.Invoke(Update);
		}
		else
		{
			Update();
		}
		void Update()
		{
			IsGuest = _auth.IsGuest;
			DisplayName = _auth.DisplayName;
			Username = _settings.CustomUsername ?? "anonymous";
			UserId = _auth.UserId ?? _auth.DiscordId;
			Email = _auth.Email;
			AvatarUrl = _auth.AvatarUrl;
			UpdateAvatarImage();
			OnPropertyChanged("HasCustomAvatar");
			if (!IsGuest)
			{
				LoginRequiredMessage = null;
			}
		}
	}

	[RelayCommand]
	private void StartEditProfile()
	{
		IsEditingProfile = true;
	}

	[RelayCommand]
	private void FinishEditProfile()
	{
		if (string.IsNullOrWhiteSpace(Username))
		{
			Username = "anonymous";
		}
		else
		{
			Username = Username.Trim();
		}
		IsEditingProfile = false;
	}

	[RelayCommand]
	private void ToggleEditProfile()
	{
		if (IsEditingProfile)
		{
			FinishEditProfile();
		}
		else
		{
			StartEditProfile();
		}
	}

	[RelayCommand]
	private void OpenAvatarDialog()
	{
		string? customAvatarPath = _settings.CustomAvatarPath;
		AvatarUrlInput = ((customAvatarPath != null && customAvatarPath.StartsWith("http", StringComparison.OrdinalIgnoreCase)) ? customAvatarPath : "");
		IsAvatarDialogOpen = true;
	}

	[RelayCommand]
	private void CloseAvatarDialog()
	{
		IsAvatarDialogOpen = false;
	}

	[RelayCommand]
	private void PickLocalAvatar()
	{
		OpenFileDialog dialog = new OpenFileDialog
		{
			Title = "Choose Profile Picture",
			Filter = "Image Files (*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.webp;*.bmp;*.gif|All Files (*.*)|*.*",
			CheckFileExists = true
		};
		if (dialog.ShowDialog() == true)
		{
			try
			{
				string fileName = dialog.FileName;
				string ext = Path.GetExtension(fileName);
				string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DataJackUIGui");
				Directory.CreateDirectory(text);
				string dest = Path.Combine(text, "avatar" + ext);
				File.Copy(fileName, dest, overwrite: true);
				_settings.CustomAvatarPath = dest;
			}
			catch
			{
				_settings.CustomAvatarPath = dialog.FileName;
			}
			UpdateAvatarImage();
			OnPropertyChanged("HasCustomAvatar");
			IsAvatarDialogOpen = false;
		}
	}

	[RelayCommand]
	private void ApplyAvatarUrl()
	{
		if (!string.IsNullOrWhiteSpace(AvatarUrlInput))
		{
			string url = AvatarUrlInput.Trim();
			if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
			{
				url = "https://" + url;
			}
			_settings.CustomAvatarPath = url;
			UpdateAvatarImage();
			OnPropertyChanged("HasCustomAvatar");
			IsAvatarDialogOpen = false;
		}
	}

	[RelayCommand]
	private void ResetAvatar()
	{
		_settings.CustomAvatarPath = null;
		UpdateAvatarImage();
		OnPropertyChanged("HasCustomAvatar");
		IsAvatarDialogOpen = false;
	}

	private void UpdateAvatarImage()
	{
		string? pathOrUrl = _settings.CustomAvatarPath ?? _auth.AvatarUrl;
		if (string.IsNullOrWhiteSpace(pathOrUrl))
		{
			AvatarImage = null;
			return;
		}
		try
		{
			if (pathOrUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || pathOrUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
			{
				BitmapImage bi = new BitmapImage();
				bi.BeginInit();
				bi.UriSource = new Uri(pathOrUrl, UriKind.Absolute);
				bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
				bi.CacheOption = BitmapCacheOption.OnLoad;
				bi.EndInit();
				AvatarImage = bi;
			}
			else if (File.Exists(pathOrUrl))
			{
				BitmapImage bi2 = new BitmapImage();
				bi2.BeginInit();
				bi2.UriSource = new Uri(pathOrUrl, UriKind.Absolute);
				bi2.CacheOption = BitmapCacheOption.OnLoad;
				bi2.EndInit();
				bi2.Freeze();
				AvatarImage = bi2;
			}
			else
			{
				AvatarImage = null;
			}
		}
		catch
		{
			AvatarImage = null;
		}
	}

	[RelayCommand]
	private async Task SignInAsync()
	{
		if (RequestSignIn != null)
		{
			await RequestSignIn();
		}
	}

	[RelayCommand]
	private void OverrideSteamFolder()
	{
		OpenFolderDialog dialog = new OpenFolderDialog
		{
			Title = Strings.Settings_ChooseSteamFolder,
			InitialDirectory = (_steam.EffectivePath ?? "")
		};
		if (dialog.ShowDialog() == true)
		{
			_settings.SteamPathOverride = dialog.FolderName;
			RefreshSteam();
			if (_unlocker != null)
			{
				_ = CheckIceBreakerUpdatesAsync();
			}
		}
	}

	[RelayCommand]
	private void ClearSteamOverride()
	{
		_settings.SteamPathOverride = null;
		RefreshSteam();
		if (_unlocker != null)
		{
			_ = CheckIceBreakerUpdatesAsync();
		}
	}

	[RelayCommand]
	private void OpenSteamFolder()
	{
		string? path = _steam.EffectivePath;
		if (path != null && Directory.Exists(path))
		{
			Process.Start(new ProcessStartInfo(path)
			{
				UseShellExecute = true
			});
		}
	}

	[RelayCommand]
	private void OpenWebsite()
	{
		Process.Start(new ProcessStartInfo("https://auth.netrunnergames.workers.dev")
		{
			UseShellExecute = true
		});
	}

	private async Task FetchLatestAppVersionAsync()
	{
		_ = 1;
		try
		{
			using HttpClient http = new HttpClient
			{
				Timeout = TimeSpan.FromSeconds(10.0)
			};
			http.DefaultRequestHeaders.Add("User-Agent", "DataJackUI/2.0");
			HttpResponseMessage res = await http.GetAsync("https://api.github.com/repos/NetrunnerGamesTeam/DataJackUI/releases/latest");
			if (!res.IsSuccessStatusCode)
			{
				return;
			}
			using JsonDocument doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
			if (doc.RootElement.TryGetProperty("tag_name", out var tagProp))
			{
				string? tag = tagProp.GetString()?.Trim();
				if (!string.IsNullOrEmpty(tag))
				{
					LatestAppVersionBadge = (tag.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? tag : ("v" + tag));
				}
			}
		}
		catch
		{
		}
	}

	[RelayCommand]
	private async Task CheckForUpdatesAsync()
	{
		_ = FetchLatestAppVersionAsync();
		IsCheckingForUpdates = true;
		IsDownloadingUpdate = false;
		DownloadProgress = 0.0;
		UpdateStatusText = "Checking for DataJackUI updates...";
		UpdateStatusColor = "#9ca3af";
		try
		{
			Progress<int> progress = new Progress<int>(delegate(int percent)
			{
				IsDownloadingUpdate = true;
				DownloadProgress = percent;
				UpdateStatusText = $"Downloading update... {percent}%";
			});
			await _updateService.CheckAndAutoUpdateAsync(progress);
			if (_updateService.HasStagedUpdate)
			{
				string? ver2 = _updateService.StagedVersion;
				UpdateStatusText = "Update " + ((ver2 != null) ? ("v" + ver2 + " ") : "") + "is downloaded and ready to apply on exit.";
				UpdateStatusColor = "#22c55e";
				OnPropertyChanged("HasStagedUpdate");
			}
			else
			{
				UpdateStatusText = "DataJackUI is up to date.";
				UpdateStatusColor = "#38bdf8";
			}
		}
		catch (Exception ex)
		{
			UpdateStatusText = "Update check failed: " + ex.Message;
			UpdateStatusColor = "#f87171";
		}
		finally
		{
			IsCheckingForUpdates = false;
			IsDownloadingUpdate = false;
		}
	}

	[RelayCommand]
	private void ApplyUpdate()
	{
		if (_updateService.HasStagedUpdate)
		{
			_updateService.ApplyAndRestart();
		}
	}

	[RelayCommand]
	private async Task CheckIceBreakerUpdatesAsync()
	{
		if (IsCheckingIceBreaker || IsUpdatingIceBreaker || _unlocker == null)
		{
			return;
		}
		IsCheckingIceBreaker = true;
		IceBreakerStatusText = "Checking for IceBreaker updates...";
		IceBreakerStatusColor = "#9ca3af";
		try
		{
			ModeState state = await _unlocker.GetStateAsync(UnlockerMode.IceBreaker, forceRefresh: true);
			if (!string.IsNullOrWhiteSpace(state.LatestVersion))
			{
				IceBreakerVersionBadge = (state.LatestVersion.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? state.LatestVersion : ("v" + state.LatestVersion));
			}
			switch (state.Status)
			{
			case ModeStatus.NotInstalled:
				IceBreakerUpdateAvailable = true;
				IceBreakerStatusText = "IceBreaker " + (IceBreakerVersionBadge ?? "latest") + " is available to install.";
				IceBreakerStatusColor = "#22c55e";
				break;
			case ModeStatus.UpdateAvailable:
				IceBreakerUpdateAvailable = true;
				IceBreakerStatusText = "Update " + IceBreakerVersionBadge + " is available.";
				IceBreakerStatusColor = "#22c55e";
				break;
			case ModeStatus.UpToDate:
				IceBreakerUpdateAvailable = false;
				IceBreakerStatusText = "IceBreaker is up to date.";
				IceBreakerStatusColor = "#38bdf8";
				break;
			default:
				IceBreakerUpdateAvailable = false;
				IceBreakerStatusText = "Could not check IceBreaker status (verify Steam folder).";
				IceBreakerStatusColor = "#f87171";
				break;
			}
		}
		catch (Exception ex)
		{
			IceBreakerStatusText = "Update check failed: " + ex.Message;
			IceBreakerStatusColor = "#f87171";
		}
		finally
		{
			IsCheckingIceBreaker = false;
		}
	}

	[RelayCommand]
	private async Task UpdateIceBreakerAsync()
	{
		if (IsUpdatingIceBreaker || _unlocker == null)
		{
			return;
		}
		if (SteamService.IsSteamRunning())
		{
			if (!(await UiMessageBox.ShowConfirmAsync("Close Steam to Update IceBreaker", "Steam is currently running and has version.dll loaded.\n\nDataJackUI needs to close Steam to update IceBreaker, then you can reopen Steam afterward.\n\nClose Steam and update now?", "Close Steam & Update")))
			{
				return;
			}
			IceBreakerStatusText = "Closing Steam...";
			IceBreakerStatusColor = "#9ca3af";
			await Task.Run((Action)_steam.StopSteam);
		}
		IsUpdatingIceBreaker = true;
		IceBreakerDownloadProgress = 0.0;
		IceBreakerStatusText = "Updating IceBreaker...";
		IceBreakerStatusColor = "#9ca3af";
		try
		{
			Progress<double?> progress = new Progress<double?>(delegate(double? p)
			{
				if (p.HasValue)
				{
					IceBreakerDownloadProgress = p.Value * 100.0;
				}
			});
			ModeInstallResult result = await _unlocker.InstallAsync(UnlockerMode.IceBreaker, progress);
			if (result.Success)
			{
				IceBreakerDownloadProgress = 100.0;
				IceBreakerUpdateAvailable = false;
				ModeState state = await _unlocker.GetStateAsync(UnlockerMode.IceBreaker);
				if (!string.IsNullOrWhiteSpace(state.LatestVersion))
				{
					IceBreakerVersionBadge = (state.LatestVersion.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? state.LatestVersion : ("v" + state.LatestVersion));
				}
				IceBreakerStatusText = "IceBreaker updated! Restart Steam to load the new DLL.";
				IceBreakerStatusColor = "#22c55e";
			}
			else
			{
				IceBreakerStatusText = "Update failed: " + result.Error;
				IceBreakerStatusColor = "#f87171";
			}
		}
		catch (Exception ex)
		{
			IceBreakerStatusText = "Update failed: " + ex.Message;
			IceBreakerStatusColor = "#f87171";
		}
		finally
		{
			IsUpdatingIceBreaker = false;
		}
	}

	[RelayCommand]
	private void SignOut()
	{
		_auth.SignOut();
	}

	public void OnViewLoaded()
	{
		RefreshAccount();
		FastFetch = _settings.FastFetch;
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnUsernameChanged(string value)
	{
		_settings.CustomUsername = value;
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnAutoUpdateAppsChanged(bool value)
	{
		_settings.AutoUpdateApps = value;
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnFastFetchChanged(bool value)
	{
		_settings.FastFetch = value;
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnDonateKeysChanged(bool value)
	{
		_settings.DonateKeys = value;
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedDnsModeChanged(DnsModeOption value)
	{
		if (value != null)
		{
			_settings.DnsMode = value.Tag;
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnStartWithWindowsChanged(bool value)
	{
		_settings.StartWithWindows = value;
		try
		{
			using RegistryKey? key = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true);
			if (key != null)
			{
				if (value)
				{
					key.SetValue("DataJackUI", "\"" + Environment.ProcessPath + "\" --minimized");
				}
				else
				{
					key.DeleteValue("DataJackUI", throwOnMissingValue: false);
				}
			}
		}
		catch
		{
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnMinimizeToTrayChanged(bool value)
	{
		_settings.MinimizeToTray = value;
		if (!value)
		{
			RequestShowWindow?.Invoke();
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSteamWebApiKeyChanged(string value)
	{
		_settings.SteamWebApiKey = value;
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnToolsPathChanged(string value)
	{
		_settings.ToolsPath = value;
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnCloudSavesBackupPathChanged(string value)
	{
		_settings.CloudSavesLocalPath = (string.IsNullOrWhiteSpace(value) ? null : value);
		HasCustomCloudSavesBackupPath = !string.IsNullOrWhiteSpace(_settings.CloudSavesLocalPath);
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedLanguageChanged(LanguageOption value)
	{
		if ((object)value != null && !_suppressLanguagePrompt)
		{
			_settings.Language = value.Tag;
			RequestRestartPrompt?.Invoke();
		}
	}
}
