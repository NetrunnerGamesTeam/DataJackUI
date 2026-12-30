using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;
using DataJackUIGui.Services.AppInfo;
using DataJackUIGui.Services.Downloads;
using DataJackUIGui.Services.GameData;
using DataJackUIGui.ViewModels;
using DataJackUIGui.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DataJackUIGui;

public partial class App : Application, IComponentConnector
{
	private readonly IHost _host;

	private bool _exitAfterSilentInstall;

	private readonly SemaphoreSlim _updateFlowGate = new SemaphoreSlim(1, 1);

	internal static Func<Task>? RunUpdateFlow;

	private FileSystemWatcher? _luaWatcher;

	private Timer? _luaDebounceTimer;

	private UpdateService Updates => _host.Services.GetRequiredService<UpdateService>();

	public App()
	{
		Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
		base.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e)
		{
			e.Handled = true;
		};
		AppDomain.CurrentDomain.UnhandledException += delegate
		{
		};
		_host = Host.CreateDefaultBuilder().ConfigureServices(delegate(IServiceCollection services)
		{
			services.AddSingleton<SettingsService>();
			services.AddSingleton<CacheService>();
			services.AddSingleton<SteamService>();
			services.AddSingleton<IceBreakerIpcClient>();
			services.AddSingleton<SteamCefClient>();
			services.AddSingleton<SteamAppListCache>();
			services.AddSingleton<SteamAppInfoCache>();
			services.AddSingleton<CoverCache>();
			services.AddSingleton<ToastService>();
			services.AddSingleton<UnifiedLogService>();
			services.AddSingleton<SteamDepotInfo>();
			services.AddSingleton<LuaVault>();
			services.AddSingleton<LaunchModStore>();
			services.AddSingleton<LaunchOptionsService>();
			services.AddSingleton<LuaInstaller>();
			services.AddSingleton<SteamLibraryService>();
			services.AddSingleton<DonateKeysService>();
			services.AddSingleton<AnalyticsService>();
			services.AddSingleton<GithubProxy>();
			services.AddSingleton<HardwareAppIdService>();
			services.AddSingleton<DenuvoService>();
			services.AddSingleton<SteamlessService>();
			services.AddSingleton<SteamAutoCrackService>();
			services.AddSingleton<DepotDownloaderService>();
			services.AddSingleton<DepotCacheMigrationService>();
			services.AddSingleton<AppliedFixIndexService>();
			services.AddSingleton<UnlockerService>();
			services.AddSingleton<PluginInstallerService>();
			services.AddTransient<DropInstallViewModel>();
			services.AddSingleton<AuthService>();
			services.AddSingleton<PaymentService>();
			services.AddSingleton<DemoService>();
			services.AddSingleton<DataJackUIApiClient>();
			services.AddSingleton<UpdateService>();
			services.AddSingleton<DownloadQueue>();
			services.AddHostedService((IServiceProvider sp) => sp.GetRequiredService<DownloadQueue>());
			services.AddSingleton<ManifestJobFactory>();
			services.AddSingleton<PluginAddService>();
			services.AddSingleton<HttpServerService>();
			services.AddHostedService((IServiceProvider sp) => sp.GetRequiredService<HttpServerService>());
			services.AddSingleton<CefInjectorService>();
			services.AddHostedService((IServiceProvider sp) => sp.GetRequiredService<CefInjectorService>());
			services.AddSingleton<CloudSavesService>();
			services.AddSingleton<DownloadViewModel>();
			services.AddSingleton<SettingsViewModel>();
			services.AddSingleton<ManageViewModel>();
			services.AddSingleton<StatsHelperClient>();
			services.AddSingleton<GameStatsService>();
			services.AddSingleton<PlaytimeService>();
			services.AddSingleton<AchievementIconCache>();
			services.AddSingleton<GameToolsViewModel>();
			services.AddSingleton<BuildsViewModel>();
			services.AddTransient<LaunchOptionsViewModel>();
			services.AddSingleton<HomeViewModel>();
			services.AddSingleton<ModeViewModel>();
			services.AddSingleton<FixesViewModel>();
			services.AddSingleton<OnlineFixesViewModel>();
			services.AddSingleton<DownloadsViewModel>();
			services.AddSingleton<PluginViewModel>();
			services.AddSingleton<CloudSavesViewModel>();
			services.AddSingleton<FaqViewModel>();
			services.AddSingleton<OnboardingViewModel>();
			services.AddSingleton<MainViewModel>();
			services.AddSingleton<HomeView>();
			services.AddSingleton<DownloadView>();
			services.AddSingleton<DownloadsView>();
			services.AddSingleton<ManageView>();
			services.AddSingleton<BuildsView>();
			services.AddSingleton<ModeView>();
			services.AddSingleton<FixesView>();
			services.AddSingleton<OnlineFixesView>();
			services.AddSingleton<PluginView>();
			services.AddSingleton<CloudSavesView>();
			services.AddSingleton<FaqView>();
			services.AddSingleton<SettingsView>();
			services.AddSingleton<MainWindow>();
		}).Build();
	}

	private async Task CheckLaunchOptionDriftAsync()
	{
		try
		{
			LaunchOptionsService launch = _host.Services.GetRequiredService<LaunchOptionsService>();
			if (launch.Store.IsEmpty)
			{
				return;
			}
			IReadOnlyList<int> drifted = await Task.Run((Func<IReadOnlyList<int>>)launch.FindDrifted);
			if (drifted.Count == 0)
			{
				return;
			}
			ToastService toast = _host.Services.GetRequiredService<ToastService>();
			base.Dispatcher.Invoke(delegate
			{
				toast.ShowAction(Strings.Launch_Drift_Title, string.Format(Strings.Launch_Drift_Body, drifted.Count), Strings.Launch_Drift_Action, delegate
				{
					_ = ReapplyDriftedAsync(launch, drifted, toast);
				});
			});
		}
		catch
		{
		}
	}

	private static async Task ReapplyDriftedAsync(LaunchOptionsService launch, IReadOnlyList<int> drifted, ToastService toast)
	{
		if (await UiMessageBox.ShowConfirmAsync(Strings.Launch_ApplyNow_Title, Strings.Launch_ApplyNow_Body))
		{
			ApplyResult result = await Task.Run(() => launch.Reapply(drifted));
			if (result.Ok)
			{
				toast.Show(Strings.Launch_Title, result.SteamWasRunning ? Strings.Launch_Applied_Restarted : Strings.Launch_Applied);
			}
			else
			{
				toast.Show(Strings.Launch_Title, string.Format(Strings.Launch_ApplyFailed, result.Error), error: true);
			}
		}
	}

	private async Task RunUpdateFlowAsync()
	{
		if (!_updateFlowGate.Wait(0))
		{
			return;
		}
		try
		{
			try
			{
				await Updates.CheckAndStageAsync();
			}
			catch
			{
			}
			if (Updates.HasStagedUpdate)
			{
				base.Dispatcher.Invoke(delegate
				{
					Updates.ApplyAndRestart(new string[2] { "--minimized", "--tray-locked" });
				});
				return;
			}
			try
			{
				PluginInstallerService installer = _host.Services.GetRequiredService<PluginInstallerService>();
				PluginStatus st = await installer.GetStatusAsync(force: true);
				if (!st.UpdateAvailable)
				{
					return;
				}
				if (!st.DllMatches)
				{
					ToastService t = _host.Services.GetRequiredService<ToastService>();
					base.Dispatcher.Invoke(delegate
					{
						t.Show("DataJackUI", "Updating plugin. Steam will restart.");
					});
				}
				await installer.InstallAsync(null);
			}
			catch
			{
			}
		}
		finally
		{
			_updateFlowGate.Release();
		}
	}

	protected override async void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		try
		{
			await StartupAsync();
		}
		catch (Exception ex)
		{
			string detail = ex.InnerException != null ? $"{ex.Message}\n\nInner: {ex.InnerException.Message}" : ex.Message;
			MessageBox.Show("DataJackUI could not start.\n\n" + detail, "DataJackUI", MessageBoxButton.OK, MessageBoxImage.Hand);
			Shutdown(1);
		}
	}

	private async Task StartupAsync()
	{
		RunStartupCleanup();
		await _host.StartAsync();
		if (ModeMigration.Apply(_host.Services.GetRequiredService<SettingsService>()))
		{
			_host.Services.GetRequiredService<CacheService>().OnboardingComplete = false;
		}
		_host.Services.GetRequiredService<UnlockerService>().EnsureLuaPathRegistered();
		MainViewModel main = _host.Services.GetRequiredService<MainViewModel>();
		SettingsViewModel settingsVm = _host.Services.GetRequiredService<SettingsViewModel>();
		MainWindow window = _host.Services.GetRequiredService<MainWindow>();
		WireSettingsAndWindow(settingsVm, main, window);
		WireGlobalEvents(window);
		WireNavigation(window);
		WireLibraryRefresh(window);
		string? url = Program.StartupUrl ?? ProtocolService.TryReadPending();
		bool silentStartup = (url != null && ProtocolService.Parse(url).Silent) || Program.StartMinimized;
		_exitAfterSilentInstall = silentStartup && Program.StartupUrl != null && !settingsVm.MinimizeToTray;
		await ShowOrInitializeSilentAsync(silentStartup, window, main);
		if (url != null)
		{
			HandleProtocolUrl(url);
		}
		StartBackgroundTasks();
	}

	private void RunStartupCleanup()
	{
		Task.Run(delegate
		{
			try
			{
				string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "DataJackUI");
				if (Directory.Exists(path))
				{
					Directory.Delete(path, recursive: true);
				}
			}
			catch
			{
			}
			HttpFileDownloader.SweepStale();
		});
	}

	private void WireSettingsAndWindow(SettingsViewModel settingsVm, MainViewModel main, MainWindow window)
	{
		settingsVm.RequestRestart = RelaunchApp;
		settingsVm.RequestShowWindow = delegate
		{
			base.Dispatcher.Invoke(window.RestoreFromTray);
		};
		settingsVm.RequestSignIn = () => main.SignInCommand.ExecuteAsync(null);
		Func<Task> navigateToSignIn = delegate
		{
			base.Dispatcher.Invoke(delegate
			{
				settingsVm.LoginRequiredMessage = Strings.Settings_LoginRequired;
				window.NavigateToSettings();
			});
			return Task.CompletedTask;
		};
		_host.Services.GetRequiredService<DownloadViewModel>().RequestSignIn = navigateToSignIn;
		_host.Services.GetRequiredService<FixesViewModel>().RequestSignIn = navigateToSignIn;
		_host.Services.GetRequiredService<OnlineFixesViewModel>().RequestSignIn = navigateToSignIn;
		ToastService toast = _host.Services.GetRequiredService<ToastService>();
		toast.Attach(window.RootToastPresenter);
		settingsVm.RequestRestartPrompt = delegate
		{
			base.Dispatcher.Invoke(delegate
			{
				toast.ShowAction(Strings.Lang_Changed_Title, Strings.Lang_Changed_Body, Strings.Lang_Changed_Restart, delegate
				{
					settingsVm.RequestRestart?.Invoke();
				});
			});
		};
	}

	private void WireGlobalEvents(MainWindow window)
	{
		if (Program.ShowWindowSignal != null)
		{
			ThreadPool.RegisterWaitForSingleObject(Program.ShowWindowSignal, delegate
			{
				base.Dispatcher.Invoke(delegate
				{
					string? text = ProtocolService.TryReadPending();
					if (text == null || !ProtocolService.Parse(text).Silent)
					{
						window.RestoreFromTray();
					}
					if (text != null)
					{
						HandleProtocolUrl(text);
					}
				});
			}, null, -1, executeOnlyOnce: false);
		}
		if (Program.EnableTrayLockSignal != null)
		{
			ThreadPool.RegisterWaitForSingleObject(Program.EnableTrayLockSignal, delegate
			{
				Program.SessionTrayLock = true;
			}, null, -1, executeOnlyOnce: false);
		}
		if (Program.RecheckUpdatesSignal != null)
		{
			ThreadPool.RegisterWaitForSingleObject(Program.RecheckUpdatesSignal, delegate
			{
				_ = RunUpdateFlowAsync();
			}, null, -1, executeOnlyOnce: false);
		}
		RunUpdateFlow = RunUpdateFlowAsync;
		_ = CheckLaunchOptionDriftAsync();
	}

	private void WireNavigation(MainWindow window)
	{
		DownloadViewModel download = _host.Services.GetRequiredService<DownloadViewModel>();
		ManageViewModel manage = _host.Services.GetRequiredService<ManageViewModel>();
		BuildsViewModel builds = _host.Services.GetRequiredService<BuildsViewModel>();
		HomeViewModel home = _host.Services.GetRequiredService<HomeViewModel>();
		MainViewModel requiredService = _host.Services.GetRequiredService<MainViewModel>();
		manage.NavigateToAdd = delegate(long appId)
		{
			base.Dispatcher.Invoke(delegate
			{
				window.NavigateToAdd();
				download.SeedSearch(appId);
			});
		};
		manage.NavigateToBuilds = delegate(long appId)
		{
			base.Dispatcher.Invoke(delegate
			{
				window.NavigateToBuilds();
				_ = builds.SelectAppAsync(appId);
			});
		};
		Action<long, string> openLaunch = delegate(long appId, string name)
		{
			base.Dispatcher.Invoke(delegate
			{
				LaunchOptionsDialog launchOptionsDialog = new LaunchOptionsDialog(_host.Services.GetRequiredService<LaunchOptionsViewModel>(), appId, name);
				launchOptionsDialog.Owner = window;
				launchOptionsDialog.ShowDialog();
			});
		};
		manage.OpenLaunchOptions = openLaunch;
		GameToolsViewModel requiredService2 = _host.Services.GetRequiredService<GameToolsViewModel>();
		requiredService2.OpenLaunchOptions = openLaunch;
		requiredService2.OpenAllLaunchOverrides = delegate
		{
			base.Dispatcher.Invoke(delegate
			{
				LaunchOverridesDialog launchOverridesDialog = new LaunchOverridesDialog(_host.Services.GetRequiredService<LaunchOptionsService>(), _host.Services.GetRequiredService<SteamAppListCache>(), _host.Services.GetRequiredService<ToastService>(), openLaunch);
				launchOverridesDialog.Owner = window;
				launchOverridesDialog.ShowDialog();
			});
		};
		Action<long> openInManage = delegate(long appId)
		{
			base.Dispatcher.Invoke(delegate
			{
				window.NavigateToManage();
				_ = manage.OpenDetailForAppIdAsync(appId);
			});
		};
		home.NavigateToGame = openInManage;
		download.NavigateToGame = openInManage;
		builds.NavigateToManage = openInManage;
		FixesViewModel fixes = _host.Services.GetRequiredService<FixesViewModel>();
		download.NavigateToFixes = delegate(string? gameName)
		{
			base.Dispatcher.Invoke(delegate
			{
				window.NavigateToFixes();
				if (!string.IsNullOrWhiteSpace(gameName))
				{
					fixes.SearchText = gameName;
				}
			});
		};
		_host.Services.GetRequiredService<DownloadsViewModel>().RevealItem = delegate
		{
			window.NavigateToAdd();
		};
		builds.RequestShowDownloads = delegate
		{
			base.Dispatcher.Invoke(window.NavigateToDownloads);
		};
		Func<long, Task> installByAppId = delegate(long appId)
		{
			base.Dispatcher.Invoke(delegate
			{
				HandleProtocolUrl($"datajackui://install/{appId}");
			});
			return Task.CompletedTask;
		};
		home.Drop.InstallByAppId = installByAppId;
		download.Drop.InstallByAppId = installByAppId;
		home.NavigateToPlugin = delegate
		{
			base.Dispatcher.Invoke(window.NavigateToPlugin);
		};
		home.NavigateToManage = delegate
		{
			base.Dispatcher.Invoke(window.NavigateToManage);
		};
		home.NavigateToSettings = delegate
		{
			base.Dispatcher.Invoke(window.NavigateToSettings);
		};
		home.NavigateToMode = delegate
		{
			base.Dispatcher.Invoke(window.NavigateToMode);
		};
		requiredService.Onboarding.RefreshHome = () => base.Dispatcher.Invoke(() => home.LoadAsync());
	}

	private void WireLibraryRefresh(MainWindow window)
	{
		LuaInstaller requiredService = _host.Services.GetRequiredService<LuaInstaller>();
		SteamAppInfoCache appInfo = _host.Services.GetRequiredService<SteamAppInfoCache>();
		ManageViewModel manage = _host.Services.GetRequiredService<ManageViewModel>();
		BuildsViewModel builds = _host.Services.GetRequiredService<BuildsViewModel>();
		HomeViewModel home = _host.Services.GetRequiredService<HomeViewModel>();
		SteamCefClient cef = _host.Services.GetRequiredService<SteamCefClient>();
		IceBreakerIpcClient ipc = _host.Services.GetRequiredService<IceBreakerIpcClient>();
		SteamService steam = _host.Services.GetRequiredService<SteamService>();
		requiredService.Installed += delegate(long appId)
		{
			base.Dispatcher.InvokeAsync(() => TriggerReloadAsync(appId));
		};
		try
		{
			string? plugDir = steam.StPlugInDir;
			if (!string.IsNullOrEmpty(plugDir))
			{
				Directory.CreateDirectory(plugDir);
				_luaWatcher = new FileSystemWatcher(plugDir, "*.lua")
				{
					NotifyFilter = (NotifyFilters.FileName | NotifyFilters.LastWrite),
					EnableRaisingEvents = true
				};
				_luaWatcher.Created += OnLuaDirectoryChanged;
				_luaWatcher.Changed += OnLuaDirectoryChanged;
				_luaWatcher.Deleted += OnLuaDirectoryChanged;
				_luaWatcher.Renamed += delegate(object s, RenamedEventArgs e)
				{
					OnLuaDirectoryChanged(s, e);
				};
			}
		}
		catch
		{
		}
		void OnLuaDirectoryChanged(object sender, FileSystemEventArgs e)
		{
			_luaDebounceTimer?.Dispose();
			_luaDebounceTimer = new Timer(delegate
			{
				long appId = 0L;
				if (long.TryParse(Path.GetFileNameWithoutExtension(e.Name ?? "").Split('_')[0], out var result))
				{
					appId = result;
				}
				base.Dispatcher.InvokeAsync(() => TriggerReloadAsync(appId));
			}, null, 500, -1);
		}
		async Task TriggerReloadAsync(long appId = 0L)
		{
			_ = manage.LoadAsync();
			_ = builds.LoadAsync();
			await home.RefreshLibraryAsync();
			bool flag = appId > 0;
			if (flag)
			{
				flag = await appInfo.EnsureFullDetailsAsync(appId);
			}
			if (flag)
			{
				await home.RefreshLibraryAsync();
			}
			try
			{
				if (await ipc.IsAvailableAsync())
				{
					await ipc.ReloadManifestsAsync();
				}
				flag = cef != null;
				if (flag)
				{
					flag = await cef!.IsCefDebuggingAvailableAsync();
				}
				if (flag)
				{
					await cef!.ReloadSteamUiAsync();
				}
			}
			catch
			{
			}
		}
	}

	private async Task ShowOrInitializeSilentAsync(bool silentStartup, MainWindow window, MainViewModel main)
	{
		if (silentStartup)
		{
			window.StartSilent();
			try
			{
				await main.InitializeAsync();
				return;
			}
			catch
			{
				return;
			}
		}
		window.Show();
		try
		{
			await main.InitializeAsync();
		}
		catch
		{
		}
		CacheService cache = _host.Services.GetRequiredService<CacheService>();
		if (!_host.Services.GetRequiredService<AuthService>().IsSignedIn)
		{
			main.Onboarding.IsOpen = true;
			return;
		}
		if (cache.OnboardingComplete)
		{
			return;
		}
		UnlockerService unlocker = _host.Services.GetRequiredService<UnlockerService>();
		PluginInstallerService installer = _host.Services.GetRequiredService<PluginInstallerService>();
		UnlockerMode? selectedMode = unlocker.SelectedMode;
		bool flag;
		if (selectedMode.HasValue)
		{
			UnlockerMode valueOrDefault = selectedMode.GetValueOrDefault();
			if ((uint)valueOrDefault <= 1u)
			{
				flag = true;
				goto IL_019e;
			}
		}
		flag = false;
		goto IL_019e;
		IL_019e:
		if (flag && installer.IsInstalledLocally())
		{
			cache.OnboardingComplete = true;
		}
		else
		{
			main.Onboarding.IsOpen = true;
		}
	}

	private async Task EnsureSteamWithCefDebuggingAsync()
	{
		try
		{
			SteamService steam = _host.Services.GetRequiredService<SteamService>();
			if (steam.EffectivePath != null)
			{
				if (!SteamService.IsSteamRunning())
				{
					steam.StartSteam();
				}
				else if (!(await _host.Services.GetRequiredService<SteamCefClient>().IsCefDebuggingAvailableAsync()))
				{
					steam.RestartSteam();
				}
			}
		}
		catch
		{
		}
	}

	private void StartBackgroundTasks()
	{
		if (Program.SessionTrayLock)
		{
			_ = RunUpdateFlowAsync();
		}
		_ = _host.Services.GetRequiredService<DonateKeysService>().SendPendingKeysIfEnabledAsync();
		_ = _host.Services.GetRequiredService<AnalyticsService>().TrackAppLaunchAsync();
		_host.Services.GetRequiredService<HardwareAppIdService>().EnsureFreshAsync();
		_host.Services.GetRequiredService<DepotCacheMigrationService>().RunAsync();
		_ = EnsureSteamWithCefDebuggingAsync();
		Task.Run(async delegate
		{
			_ = 1;
			try
			{
				await Task.Delay(2000);
				await Updates.CheckAndAutoUpdateAsync();
				if (Updates.HasStagedUpdate)
				{
					ToastService toast = _host.Services.GetRequiredService<ToastService>();
					string ver = Updates.StagedVersion ?? "new version";
					base.Dispatcher.Invoke(delegate
					{
						toast.Show("Update Ready", "DataJackUI v" + ver + " has been downloaded and will apply when you close the app.");
					});
				}
				Updates.StartPeriodicChecks(TimeSpan.FromHours(6.0));
			}
			catch
			{
			}
		});
	}

	protected override async void OnExit(ExitEventArgs e)
	{
		try
		{
			Updates.StopPeriodicChecks();
			if (Updates.HasStagedUpdate)
			{
				Updates.ApplyOnExit();
			}
			await _host.StopAsync();
			_host.Dispose();
		}
		catch (Exception)
		{
		}
		finally
		{
			base.OnExit(e);
		}
	}

	private void RelaunchApp()
	{
		try
		{
			string? exe = Environment.ProcessPath;
			if (exe != null)
			{
				Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 2 /nobreak >nul & start \"\" \"" + exe + "\"")
				{
					CreateNoWindow = true,
					UseShellExecute = false
				});
			}
		}
		catch
		{
		}
		finally
		{
			Shutdown();
		}
	}

	private void HandleProtocolUrl(string url)
	{
		var (action, appId, silent, code) = ProtocolService.Parse(url);
		if (action == null)
		{
			return;
		}
		MainWindow window = _host.Services.GetRequiredService<MainWindow>();
		switch (action)
		{
		case "oauth":
		case "auth":
			if (!string.IsNullOrEmpty(code))
			{
				_ = _host.Services.GetRequiredService<AuthService>().ExchangeCodeForSessionAsync(code);
			}
			break;
		case "game":
			if (appId.HasValue)
			{
				HandleGameProtocol(appId.Value, window);
			}
			break;
		case "install":
			if (appId.HasValue)
			{
				HandleInstallProtocol(appId.Value, silent, window);
			}
			break;
		case "manage":
			if (appId.HasValue)
			{
				HandleManageProtocol(appId.Value, window);
			}
			break;
		case "fix":
			if (appId.HasValue)
			{
				HandleFixProtocol(appId.Value, window);
			}
			break;
		}
	}

	private void HandleGameProtocol(long appId, MainWindow window)
	{
		window.NavigateToAdd();
		_host.Services.GetRequiredService<DownloadViewModel>().SeedSearch(appId);
	}

	private void HandleInstallProtocol(long appId, bool silent, MainWindow window)
	{
		DownloadViewModel download = _host.Services.GetRequiredService<DownloadViewModel>();
		if (silent)
		{
			_ = download.ProtocolInstall(appId, delegate(string msg, bool error)
			{
				base.Dispatcher.Invoke(delegate
				{
					window.ShowInstallNotification(msg, error);
					DownloadQueue requiredService = _host.Services.GetRequiredService<DownloadQueue>();
					if (_exitAfterSilentInstall && requiredService.ActiveCount == 0)
					{
						Task.Delay(6000).ContinueWith(delegate
						{
							base.Dispatcher.Invoke(base.Shutdown);
						});
					}
				});
			});
		}
		else
		{
			window.NavigateToAdd();
			_ = download.ProtocolInstall(appId);
		}
	}

	private void HandleManageProtocol(long appId, MainWindow window)
	{
		window.NavigateToManage();
		_ = _host.Services.GetRequiredService<ManageViewModel>().OpenDetailForAppIdAsync(appId);
	}

	private void HandleFixProtocol(long appId, MainWindow window)
	{
		window.NavigateToFixes();
		_ = _host.Services.GetRequiredService<FixesViewModel>().OpenForAppIdAsync(appId);
	}
}
