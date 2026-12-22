using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;

namespace DataJackUIGui.ViewModels;

public class HomeViewModel : ObservableObject
{
	private readonly SteamService _steam;

	private readonly AuthService _auth;

	private readonly SettingsService _settings;

	private readonly SteamAppListCache _appList;

	private readonly SteamAppInfoCache _appInfo;

	private readonly CoverCache _covers;

	private readonly UnlockerService _unlocker;

	private readonly PluginInstallerService _plugin;

	private readonly ToastService _toast;

	[ObservableProperty]
	private int _gameCount;

	[ObservableProperty]
	private string _pluginStatusText = Strings.Plugin_Checking;

	[ObservableProperty]
	private string _pluginStatusColor = "#9ca3af";

	[ObservableProperty]
	private bool _showPluginInstall;

	[ObservableProperty]
	[NotifyPropertyChangedFor("NotInstallingPlugin")]
	private bool _isInstallingPlugin;

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasRecent")]
	private ObservableCollection<LuaTileViewModel> _recent = new ObservableCollection<LuaTileViewModel>();

	[ObservableProperty]
	private bool _steamFound;

	[ObservableProperty]
	private string _steamStatus = Strings.Home_CheckingSteam;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsGuest")]
	private bool _isSignedIn;

	[ObservableProperty]
	private string _accountStatus = Strings.Home_BrowsingAsGuest;

	[ObservableProperty]
	private string _modeStatus = Strings.Home_NoModeSelected;

	public const string SupportDiscordUrl = "https://discord.gg/SadzcAwdjW";

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<LuaTileViewModel>? openGameCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openPluginCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openManageCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openSettingsCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openModeCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openSupportDiscordCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? installPluginCommand;

	public Action<long>? NavigateToGame { get; set; }

	public Action? NavigateToPlugin { get; set; }

	public Action? NavigateToManage { get; set; }

	public Action? NavigateToSettings { get; set; }

	public Action? NavigateToMode { get; set; }

	public DropInstallViewModel Drop { get; }

	public bool NotInstallingPlugin => !IsInstallingPlugin;

	public bool HasRecent => Recent.Count > 0;

	public bool IsGuest => !IsSignedIn;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public int GameCount
	{
		get
		{
			return _gameCount;
		}
		set
		{
			if (!EqualityComparer<int>.Default.Equals(_gameCount, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.GameCount);
				_gameCount = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.GameCount);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string PluginStatusText
	{
		get
		{
			return _pluginStatusText;
		}
		[MemberNotNull("_pluginStatusText")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_pluginStatusText, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PluginStatusText);
				_pluginStatusText = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PluginStatusText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string PluginStatusColor
	{
		get
		{
			return _pluginStatusColor;
		}
		[MemberNotNull("_pluginStatusColor")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_pluginStatusColor, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PluginStatusColor);
				_pluginStatusColor = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PluginStatusColor);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool ShowPluginInstall
	{
		get
		{
			return _showPluginInstall;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_showPluginInstall, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowPluginInstall);
				_showPluginInstall = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowPluginInstall);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsInstallingPlugin
	{
		get
		{
			return _isInstallingPlugin;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isInstallingPlugin, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsInstallingPlugin);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.NotInstallingPlugin);
				_isInstallingPlugin = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsInstallingPlugin);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.NotInstallingPlugin);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public ObservableCollection<LuaTileViewModel> Recent
	{
		get
		{
			return _recent;
		}
		[MemberNotNull("_recent")]
		set
		{
			if (!EqualityComparer<ObservableCollection<LuaTileViewModel>>.Default.Equals(_recent, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Recent);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasRecent);
				_recent = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Recent);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasRecent);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool SteamFound
	{
		get
		{
			return _steamFound;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_steamFound, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SteamFound);
				_steamFound = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SteamFound);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SteamStatus
	{
		get
		{
			return _steamStatus;
		}
		[MemberNotNull("_steamStatus")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_steamStatus, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SteamStatus);
				_steamStatus = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SteamStatus);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsSignedIn
	{
		get
		{
			return _isSignedIn;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isSignedIn, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsSignedIn);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsGuest);
				_isSignedIn = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsSignedIn);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsGuest);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string AccountStatus
	{
		get
		{
			return _accountStatus;
		}
		[MemberNotNull("_accountStatus")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_accountStatus, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.AccountStatus);
				_accountStatus = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.AccountStatus);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string ModeStatus
	{
		get
		{
			return _modeStatus;
		}
		[MemberNotNull("_modeStatus")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_modeStatus, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ModeStatus);
				_modeStatus = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ModeStatus);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<LuaTileViewModel> OpenGameCommand => openGameCommand ?? (openGameCommand = new RelayCommand<LuaTileViewModel>(OpenGame!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenPluginCommand => openPluginCommand ?? (openPluginCommand = new RelayCommand(OpenPlugin));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenManageCommand => openManageCommand ?? (openManageCommand = new RelayCommand(OpenManage));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenSettingsCommand => openSettingsCommand ?? (openSettingsCommand = new RelayCommand(OpenSettings));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenModeCommand => openModeCommand ?? (openModeCommand = new RelayCommand(OpenMode));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenSupportDiscordCommand => openSupportDiscordCommand ?? (openSupportDiscordCommand = new RelayCommand(OpenSupportDiscord));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand InstallPluginCommand => installPluginCommand ?? (installPluginCommand = new AsyncRelayCommand(InstallPlugin));

	public HomeViewModel(SteamService steam, AuthService auth, SettingsService settings, SteamAppListCache appList, SteamAppInfoCache appInfo, CoverCache covers, DropInstallViewModel drop, UnlockerService unlocker, PluginInstallerService plugin, ToastService toast)
	{
		_steam = steam;
		_auth = auth;
		_settings = settings;
		_appList = appList;
		_appInfo = appInfo;
		_covers = covers;
		_unlocker = unlocker;
		_plugin = plugin;
		_toast = toast;
		Drop = drop;
		_auth.AuthStateChanged += RefreshAccount;
		_settings.CustomProfileChanged += RefreshAccount;
	}

	[RelayCommand]
	private void OpenGame(LuaTileViewModel tile)
	{
		NavigateToGame?.Invoke(tile.AppId);
	}

	[RelayCommand]
	private void OpenPlugin()
	{
		NavigateToPlugin?.Invoke();
	}

	[RelayCommand]
	private void OpenManage()
	{
		NavigateToManage?.Invoke();
	}

	[RelayCommand]
	private void OpenSettings()
	{
		NavigateToSettings?.Invoke();
	}

	[RelayCommand]
	private void OpenMode()
	{
		NavigateToMode?.Invoke();
	}

	[RelayCommand]
	private void OpenSupportDiscord()
	{
		try
		{
			Process.Start(new ProcessStartInfo("https://discord.gg/SadzcAwdjW")
			{
				UseShellExecute = true
			});
		}
		catch
		{
		}
	}

	[RelayCommand]
	private async Task InstallPlugin()
	{
		if (IsInstallingPlugin || !(await UiMessageBox.ShowConfirmAsync(Strings.Plugin_Confirm_RestartCaption, Strings.Plugin_Confirm_RestartBody, "OK", Strings.Mode_Cancel)))
		{
			return;
		}
		IsInstallingPlugin = true;
		PluginStatusText = Strings.Plugin_Checking;
		PluginStatusColor = "#9ca3af";
		try
		{
			Progress<double?> prog = new Progress<double?>(delegate(double? p)
			{
				if (!p.HasValue)
				{
					PluginStatusText = Strings.Plugin_Checking;
				}
				else
				{
					PluginStatusText = $"Installing... {p.Value * 100.0:0}%";
				}
			});
			var (ok, error) = await _plugin.InstallAsync(prog);
			_toast.Show(Strings.Plugin_Toast_Title, ok ? Strings.Plugin_Toast_Installed : string.Format(Strings.Plugin_Toast_InstallFailed, error), !ok);
		}
		finally
		{
			IsInstallingPlugin = false;
			await RefreshPluginStatusAsync();
		}
	}

	public async Task LoadAsync()
	{
		RefreshSteam();
		RefreshAccount();
		RefreshMode();
		_ = RefreshPluginStatusAsync();
		await RefreshLibraryAsync();
	}

	private async Task RefreshPluginStatusAsync()
	{
		try
		{
			PluginStatus st = await _plugin.GetStatusAsync();
			bool installed = st.FrontendInstalled;
			ShowPluginInstall = !installed;
			if (installed)
			{
				if (!st.UpdateAvailable)
				{
					string? tag = st.InstalledTag;
					string pluginStatusText = ((tag != null) ? (Strings.Plugin_Status_Installed + " · " + tag) : Strings.Plugin_Status_Installed);
					PluginStatusText = pluginStatusText;
					PluginStatusColor = "#34d399";
				}
				else
				{
					string pluginStatusText = Strings.Plugin_Badge_UpdateAvailable;
					PluginStatusText = pluginStatusText;
					PluginStatusColor = "#fbbf24";
				}
			}
			else
			{
				string pluginStatusText = Strings.Plugin_Status_NotInstalled;
				PluginStatusText = pluginStatusText;
				PluginStatusColor = "#9ca3af";
			}
		}
		catch
		{
		}
	}

	private void RefreshMode()
	{
		string? name = _unlocker.SelectedModeDisplayName;
		ModeStatus = ((name != null) ? string.Format(Strings.Home_ModeIs, name) : Strings.Home_NoModeSelected);
	}

	private void RefreshSteam()
	{
		SteamFound = _steam.IsValid;
		SteamStatus = (SteamFound ? string.Format(Strings.Home_SteamDetected, _steam.EffectivePath) : Strings.Home_SteamNotFound);
	}

	public async Task RefreshLibraryAsync()
	{
		if (!_steam.IsValid)
		{
			GameCount = 0;
			Recent = new ObservableCollection<LuaTileViewModel>();
			return;
		}
		await _appList.EnsureLoadedAsync();
		List<LuaTileViewModel> tiles = await Task.Run(() => (from t in LuaInstaller.EnumerateInstalled(_steam).Select<(long, string), LuaTileViewModel>(delegate((long AppId, string Path) f)
			{
				long item = f.AppId;
				FileInfo fileInfo = new FileInfo(f.Path);
				string? text = _appList.GetName(item) ?? _appInfo.GetCached(item)?.Name;
				DateTime addedAt = ((fileInfo.LastWriteTime > fileInfo.CreationTime) ? fileInfo.LastWriteTime : fileInfo.CreationTime);
				return new LuaTileViewModel(item, f.Path, addedAt, text ?? string.Format(Strings.Common_AppFallback, item), text == null);
			})
			orderby t.AddedAt descending
			select t).ToList());
		GameCount = tiles.Count;
		List<LuaTileViewModel> recent = tiles;
		Recent = new ObservableCollection<LuaTileViewModel>(recent);
		foreach (LuaTileViewModel item2 in recent)
		{
			_ = item2.EnsureResolvedAsync(_appInfo, _covers);
		}
	}

	private void RefreshAccount()
	{
		IsSignedIn = _auth.IsSignedIn;
		string effectiveName = ((!string.IsNullOrWhiteSpace(_settings.CustomUsername)) ? _settings.CustomUsername : "anonymous");
		AccountStatus = string.Format(Strings.Home_SignedInAs, effectiveName);
	}
}
