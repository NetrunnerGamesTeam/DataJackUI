using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;

namespace DataJackUIGui.ViewModels;

public class ModeViewModel : ObservableObject
{
	private readonly UnlockerService _unlocker;

	private readonly ToastService _toast;

	private readonly SteamService _steam;

	[ObservableProperty]
	[NotifyPropertyChangedFor("NotBusy")]
	private bool _isBusy;

	[ObservableProperty]
	private double _progress;

	[ObservableProperty]
	private bool _isProgressIndeterminate;

	[ObservableProperty]
	private bool _isConfirming;

	[ObservableProperty]
	private string _confirmTitle = "";

	private ModeCardViewModel? _pendingCard;

	private bool _detectionAttempted;

	private DateTime _lastCheck;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? checkForUpdatesCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<ModeCardViewModel>? installCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? cancelConfirmCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? confirmInstallCommand;

	public ObservableCollection<ModeCardViewModel> Cards { get; } = new ObservableCollection<ModeCardViewModel>();

	public bool NotBusy => !IsBusy;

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
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.NotBusy);
				_isBusy = value;
				OnIsBusyChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsBusy);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.NotBusy);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public double Progress
	{
		get
		{
			return _progress;
		}
		set
		{
			if (!EqualityComparer<double>.Default.Equals(_progress, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Progress);
				_progress = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Progress);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsProgressIndeterminate
	{
		get
		{
			return _isProgressIndeterminate;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isProgressIndeterminate, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsProgressIndeterminate);
				_isProgressIndeterminate = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsProgressIndeterminate);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsConfirming
	{
		get
		{
			return _isConfirming;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isConfirming, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsConfirming);
				_isConfirming = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsConfirming);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string ConfirmTitle
	{
		get
		{
			return _confirmTitle;
		}
		[MemberNotNull("_confirmTitle")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_confirmTitle, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ConfirmTitle);
				_confirmTitle = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ConfirmTitle);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand CheckForUpdatesCommand => checkForUpdatesCommand ?? (checkForUpdatesCommand = new AsyncRelayCommand(CheckForUpdates));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<ModeCardViewModel> InstallCommand => installCommand ?? (installCommand = new RelayCommand<ModeCardViewModel>(Install!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CancelConfirmCommand => cancelConfirmCommand ?? (cancelConfirmCommand = new RelayCommand(CancelConfirm));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand ConfirmInstallCommand => confirmInstallCommand ?? (confirmInstallCommand = new AsyncRelayCommand(ConfirmInstall));

	public ModeViewModel(UnlockerService unlocker, ToastService toast, SteamService steam)
	{
		_unlocker = unlocker;
		_toast = toast;
		_steam = steam;
	}

	private bool IsModeVisible(ModeDefinition def)
	{
		if (def.HiddenUnlessFile == null)
		{
			return true;
		}
		if (_unlocker.SelectedMode == def.Mode)
		{
			return true;
		}
		string? root = _steam.EffectivePath;
		if (root != null)
		{
			return File.Exists(Path.Combine(root, def.HiddenUnlessFile));
		}
		return false;
	}

	private void SyncCards()
	{
		List<ModeDefinition> visible = _unlocker.Modes.Where(IsModeVisible).ToList();
		int i;
		for (i = Cards.Count - 1; i >= 0; i--)
		{
			if (!visible.Any((ModeDefinition d) => d.Mode == Cards[i].Mode))
			{
				Cards.RemoveAt(i);
			}
		}
		foreach (ModeDefinition def in visible)
		{
			if (!Cards.Any((ModeCardViewModel c) => c.Mode == def.Mode))
			{
				int idx = visible.IndexOf(def);
				idx = Math.Min(idx, Cards.Count);
				Cards.Insert(idx, new ModeCardViewModel(def.Mode, def.DisplayName, def.Description)
				{
					IsBusy = IsBusy
				});
			}
		}
	}

	public async Task LoadAsync(bool forceRefresh = false)
	{
		if (!_detectionAttempted && !_unlocker.SelectedMode.HasValue)
		{
			_detectionAttempted = true;
			await _unlocker.DetectActiveModeAsync();
		}
		SyncCards();
		UnlockerMode? active = _unlocker.SelectedMode;
		foreach (ModeCardViewModel card in Cards)
		{
			ModeState localState = _unlocker.GetLocalState(card.Mode);
			Apply(card, localState);
		}
		_ = Task.Run(async delegate
		{
			foreach (ModeCardViewModel card2 in Cards)
			{
				if (card2.Mode == active)
				{
					ModeState state = await _unlocker.GetStateAsync(card2.Mode, forceRefresh);
					Application.Current?.Dispatcher?.Invoke(delegate
					{
						Apply(card2, state);
					});
				}
			}
		});
	}

	[RelayCommand]
	private async Task CheckForUpdates()
	{
		if (IsBusy)
		{
			return;
		}
		IsBusy = true;
		try
		{
			_lastCheck = DateTime.UtcNow;
			await LoadAsync(forceRefresh: true);
			_toast.Show(Strings.Mode_Title, Strings.Plugin_Toast_UpToDate);
		}
		finally
		{
			IsBusy = false;
		}
	}

	private void Apply(ModeCardViewModel card, ModeState s)
	{
		ModeCardViewModel modeCardViewModel;
		if (s.Status == ModeStatus.Unknown)
		{
			card.StatusText = Strings.Mode_StatusUnavailable;
		}
		else if (!s.IsActive)
		{
			card.StatusText = Strings.Mode_NotActive;
		}
		else
		{
			modeCardViewModel = card;
			modeCardViewModel.StatusText = s.Status switch
			{
				ModeStatus.NotInstalled => Strings.Mode_NotInstalled, 
				ModeStatus.UpToDate => Strings.Mode_UpToDate, 
				ModeStatus.UpdateAvailable => Strings.Mode_UpdateAvailable, 
				_ => Strings.Mode_StatusUnavailable, 
			};
		}
		modeCardViewModel = card;
		bool isActive = s.IsActive;
		ModeStatus status = s.Status;
		string buttonText = ((!isActive) ? Strings.Mode_Btn_Switch : (status switch
		{
			ModeStatus.UpToDate => Strings.Mode_Btn_Reinstall, 
			ModeStatus.UpdateAvailable => Strings.Mode_Btn_Update, 
			_ => Strings.Mode_Btn_Install, 
		}));
		modeCardViewModel.ButtonText = buttonText;
		card.IsActive = s.IsActive;
	}

	[RelayCommand]
	private void Install(ModeCardViewModel card)
	{
		if (!IsBusy)
		{
			_pendingCard = card;
			ConfirmTitle = (card.IsActive ? string.Format(Strings.Mode_Confirm_Reinstall, card.Title) : string.Format(Strings.Mode_Confirm_Switch, card.Title));
			IsConfirming = true;
		}
	}

	[RelayCommand]
	private void CancelConfirm()
	{
		IsConfirming = false;
		_pendingCard = null;
	}

	[RelayCommand]
	private async Task ConfirmInstall()
	{
		IsConfirming = false;
		ModeCardViewModel? card = _pendingCard;
		_pendingCard = null;
		if (card != null)
		{
			await RunInstall(card.Mode);
		}
	}

	private async Task RunInstall(UnlockerMode mode)
	{
		if (IsBusy)
		{
			return;
		}
		IsBusy = true;
		IsProgressIndeterminate = true;
		Progress = 0.0;
		try
		{
			Progress<double?> prog = new Progress<double?>(delegate(double? p)
			{
				IsProgressIndeterminate = !p.HasValue;
				if (p.HasValue)
				{
					Progress = p.Value * 100.0;
				}
			});
			bool wasRunning = SteamService.IsSteamRunning();
			if (wasRunning)
			{
				await Task.Run((Action)_steam.StopSteam);
			}
			ModeInstallResult result = await _unlocker.InstallAsync(mode, prog);
			if (result.Success)
			{
				bool flag = wasRunning;
				if (flag)
				{
					flag = await Task.Run((Func<bool>)_steam.StartSteam);
				}
				bool started = flag;
				_toast.Show(Strings.Mode_Toast_Updated, started ? string.Format(Strings.Mode_Toast_Updated_Restarting, mode) : string.Format(Strings.Mode_Toast_Updated_Start, mode));
			}
			else
			{
				if (wasRunning)
				{
					await Task.Run((Func<bool>)_steam.StartSteam);
				}
				_toast.Show(Strings.Mode_Toast_InstallFailed, result.Error ?? Strings.Mode_Toast_InstallFailed_Body, error: true);
			}
			await LoadAsync();
		}
		finally
		{
			IsBusy = false;
			IsProgressIndeterminate = false;
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnIsBusyChanged(bool value)
	{
		foreach (ModeCardViewModel card in Cards)
		{
			card.IsBusy = value;
		}
	}
}
