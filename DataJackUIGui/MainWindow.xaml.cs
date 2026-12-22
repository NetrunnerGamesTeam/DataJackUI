using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Markup;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;
using DataJackUIGui.ViewModels;
using DataJackUIGui.Views;
using Wpf.Ui.Controls;

namespace DataJackUIGui;

public partial class MainWindow : FluentWindow, IComponentConnector
{
	private readonly SettingsService _settings;

	private NotifyIcon? _trayIcon;

	private bool _reallyExiting;

	public MainWindow(MainViewModel viewModel, IServiceProvider services, SettingsService settings)
	{
		MainWindow mainWindow = this;
		_settings = settings;
		InitializeComponent();
		base.DataContext = viewModel;
		RootNavigation.SetServiceProvider(services);
		InitializeTrayIcon();
		base.Closing += OnWindowClosing;
		base.Loaded += async delegate
		{
			mainWindow.RootNavigation.Navigate(typeof(HomeView));
			try
			{
				await viewModel.InitializeAsync();
			}
			catch
			{
			}
		};
	}

	private void InitializeTrayIcon()
	{
		_trayIcon = new NotifyIcon
		{
			Text = "DataJackUI",
			Visible = true
		};
		try
		{
			using Stream? stream = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/icon.ico"))?.Stream;
			if (stream != null)
			{
				_trayIcon.Icon = new Icon(stream);
			}
		}
		catch
		{
		}
		_trayIcon.DoubleClick += delegate
		{
			RestoreFromTray();
		};
		ContextMenuStrip menu = new ContextMenuStrip
		{
			Renderer = new DarkAcrylicMenuRenderer(),
			ShowImageMargin = true,
			ShowCheckMargin = false,
			ImageScalingSize = new System.Drawing.Size(20, 20),
			Font = new Font("Segoe UI Variable Text", 9.5f, System.Drawing.FontStyle.Regular, GraphicsUnit.Point),
			Padding = new Padding(0, 6, 0, 6)
		};
		menu.HandleCreated += delegate
		{
			DarkAcrylicMenuRenderer.EnableAcrylic(menu.Handle);
		};
		Padding itemPadding = new Padding(0, 5, 0, 5);
		menu.Items.Add(CreateMenuItem(Strings.Tray_Open, "\ue80f", delegate
		{
			base.Dispatcher.Invoke(RestoreFromTray);
		}));
		menu.Items.Add(new ToolStripSeparator());
		menu.Items.Add(CreateMenuItem(Strings.Tray_AddGame, "\ue710", delegate
		{
			base.Dispatcher.Invoke(delegate
			{
				RestoreFromTray();
				NavigateToAdd();
			});
		}));
		menu.Items.Add(CreateMenuItem(Strings.Tray_Manage, "\ue7fc", delegate
		{
			base.Dispatcher.Invoke(delegate
			{
				RestoreFromTray();
				NavigateToManage();
			});
		}));
		menu.Items.Add(CreateMenuItem(Strings.Tray_Depots, "\uf003", delegate
		{
			base.Dispatcher.Invoke(delegate
			{
				RestoreFromTray();
				NavigateToBuilds();
			});
		}));
		menu.Items.Add(CreateMenuItem(Strings.Tray_Fixes, "\ue90f", delegate
		{
			base.Dispatcher.Invoke(delegate
			{
				RestoreFromTray();
				NavigateToFixes();
			});
		}));
		menu.Items.Add(CreateMenuItem(Strings.Tray_Plugin, "\uea86", delegate
		{
			base.Dispatcher.Invoke(delegate
			{
				RestoreFromTray();
				NavigateToPlugin();
			});
		}));
		menu.Items.Add(CreateMenuItem(Strings.Tray_Downloads, "\ue896", delegate
		{
			base.Dispatcher.Invoke(delegate
			{
				RestoreFromTray();
				NavigateToDownloads();
			});
		}));
		menu.Items.Add(new ToolStripSeparator());
		menu.Items.Add(CreateMenuItem(Strings.Tray_RestartSteam, "\ue777", delegate
		{
			base.Dispatcher.Invoke(delegate
			{
				if (base.DataContext is MainViewModel mainViewModel)
				{
					mainViewModel.RestartSteamCommand.Execute(null);
				}
			});
		}));
		menu.Items.Add(CreateMenuItem(Strings.Tray_Settings, "\ue713", delegate
		{
			base.Dispatcher.Invoke(delegate
			{
				RestoreFromTray();
				NavigateToSettings();
			});
		}));
		menu.Items.Add(new ToolStripSeparator());
		menu.Items.Add(CreateMenuItem(Strings.Tray_Exit, "\ue7e8", delegate
		{
			base.Dispatcher.Invoke(ExitApp);
		}));
		_trayIcon.ContextMenuStrip = menu;
		ToolStripMenuItem CreateMenuItem(string text, string glyph, Action onClick)
		{
			return new ToolStripMenuItem(text, TrayIconGlyphs.CreateIcon(glyph), delegate
			{
				onClick();
			})
			{
				Padding = itemPadding,
				AutoSize = true,
				ImageScaling = ToolStripItemImageScaling.None
			};
		}
	}

	private void OnWindowClosing(object? sender, CancelEventArgs e)
	{
		if (!_reallyExiting && (_settings.MinimizeToTray || Program.SessionTrayLock))
		{
			e.Cancel = true;
			Hide();
			if (_trayIcon != null)
			{
				_trayIcon.Visible = true;
			}
		}
		else
		{
			_trayIcon?.Dispose();
			System.Windows.Application.Current.Shutdown();
		}
	}

	private void ExitApp()
	{
		_reallyExiting = true;
		if (_trayIcon != null)
		{
			_trayIcon.Visible = false;
		}
		Close();
	}

	public void RestoreFromTray()
	{
		Show();
		base.WindowState = WindowState.Normal;
		if (_trayIcon != null)
		{
			_trayIcon.Visible = true;
		}
		Activate();
		base.Topmost = true;
		base.Topmost = false;
		Focus();
	}

	public void StartSilent()
	{
		if (_trayIcon != null)
		{
			_trayIcon.Visible = true;
		}
	}

	public void ShowInstallNotification(string message, bool error)
	{
		if (_trayIcon != null)
		{
			_trayIcon.Visible = true;
			_trayIcon.ShowBalloonTip(5000, "DataJackUI", message, (!error) ? ToolTipIcon.Info : ToolTipIcon.Error);
		}
	}

	public void NavigateToAdd()
	{
		RootNavigation.Navigate(typeof(DownloadView));
	}

	public void NavigateToDownloads()
	{
		RootNavigation.Navigate(typeof(DownloadsView));
	}

	public void NavigateToManage()
	{
		RootNavigation.Navigate(typeof(ManageView));
	}

	public void NavigateToBuilds()
	{
		RootNavigation.Navigate(typeof(BuildsView));
	}

	public void NavigateToSettings()
	{
		RootNavigation.Navigate(typeof(SettingsView));
	}

	public void NavigateToFixes()
	{
		RootNavigation.Navigate(typeof(FixesView));
	}

	public void NavigateToPlugin()
	{
		RootNavigation.Navigate(typeof(PluginView));
	}

	public void NavigateToFaq()
	{
		RootNavigation.Navigate(typeof(FaqView));
	}

	public void NavigateToMode()
	{
		RootNavigation.Navigate(typeof(ModeView));
	}

	private void TogglePane_Click(object sender, RoutedEventArgs e)
	{
		RootNavigation.IsPaneOpen = !RootNavigation.IsPaneOpen;
	}

	private void RestartSteam_Click(object sender, RoutedEventArgs e)
	{
		if (base.DataContext is MainViewModel vm)
		{
			vm.RestartSteamCommand.Execute(null);
		}
	}

	private void FixZeroByte_Click(object sender, RoutedEventArgs e)
	{
		if (base.DataContext is MainViewModel vm)
		{
			_ = vm.FixZeroByteCacheAsync();
		}
	}

}
