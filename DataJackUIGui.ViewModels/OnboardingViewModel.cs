using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;

namespace DataJackUIGui.ViewModels;

public class OnboardingViewModel : ObservableObject
{
	private readonly AuthService _auth;

	private readonly CacheService _cache;

	private readonly SettingsService _settings;

	private readonly UnlockerService _unlocker;

	private readonly SteamService _steam;

	private readonly PluginInstallerService _installer;

	private readonly ToastService _toast;

	[ObservableProperty]
	private bool _isOpen;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsGuest")]
	[NotifyPropertyChangedFor("CanFinish")]
	private bool _isSignedIn;

	[ObservableProperty]
	private bool _isSigningIn;

	[ObservableProperty]
	private string _waitingMessage = "Waiting for authorization...";

	private CancellationTokenSource? _signInCts;

	[ObservableProperty]
	private bool _isOtpMode;

	[ObservableProperty]
	private string _otpInput = "";

	[ObservableProperty]
	private bool _applyRecommended = true;

	[ObservableProperty]
	private bool _installPlugin = true;

	[ObservableProperty]
	[NotifyPropertyChangedFor("NotBusy")]
	[NotifyPropertyChangedFor("CanFinish")]
	private bool _isBusy;

	[ObservableProperty]
	private string? _statusLine;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<bool>? setApplyRecommendedCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<bool>? setInstallPluginCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? cancelSignInCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? signInCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? signInWithDiscordBrowserCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? signInWithGoogleCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? cancelOtpModeCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? verifyOtpCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? finishCommand;

	public Func<Task>? RefreshHome { get; set; }

	public bool IsGuest => !IsSignedIn;

	public bool NotBusy => !IsBusy;

	public bool CanFinish
	{
		get
		{
			if (IsSignedIn)
			{
				return NotBusy;
			}
			return false;
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsOpen
	{
		get
		{
			return _isOpen;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isOpen, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsOpen);
				_isOpen = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsOpen);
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
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanFinish);
				_isSignedIn = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsSignedIn);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsGuest);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanFinish);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsSigningIn
	{
		get
		{
			return _isSigningIn;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isSigningIn, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsSigningIn);
				_isSigningIn = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsSigningIn);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string WaitingMessage
	{
		get
		{
			return _waitingMessage;
		}
		[MemberNotNull("_waitingMessage")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_waitingMessage, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.WaitingMessage);
				_waitingMessage = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.WaitingMessage);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsOtpMode
	{
		get
		{
			return _isOtpMode;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isOtpMode, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsOtpMode);
				_isOtpMode = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsOtpMode);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string OtpInput
	{
		get
		{
			return _otpInput;
		}
		[MemberNotNull("_otpInput")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_otpInput, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.OtpInput);
				_otpInput = value;
				OnOtpInputChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.OtpInput);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool ApplyRecommended
	{
		get
		{
			return _applyRecommended;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_applyRecommended, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ApplyRecommended);
				_applyRecommended = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ApplyRecommended);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool InstallPlugin
	{
		get
		{
			return _installPlugin;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_installPlugin, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.InstallPlugin);
				_installPlugin = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.InstallPlugin);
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
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.NotBusy);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanFinish);
				_isBusy = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsBusy);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.NotBusy);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanFinish);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? StatusLine
	{
		get
		{
			return _statusLine;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_statusLine, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.StatusLine);
				_statusLine = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.StatusLine);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<bool> SetApplyRecommendedCommand => setApplyRecommendedCommand ?? (setApplyRecommendedCommand = new RelayCommand<bool>(SetApplyRecommended));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<bool> SetInstallPluginCommand => setInstallPluginCommand ?? (setInstallPluginCommand = new RelayCommand<bool>(SetInstallPlugin));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CancelSignInCommand => cancelSignInCommand ?? (cancelSignInCommand = new RelayCommand(CancelSignIn));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand SignInCommand => signInCommand ?? (signInCommand = new AsyncRelayCommand(SignIn));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand SignInWithDiscordBrowserCommand => signInWithDiscordBrowserCommand ?? (signInWithDiscordBrowserCommand = new AsyncRelayCommand(SignInWithDiscordBrowser));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand SignInWithGoogleCommand => signInWithGoogleCommand ?? (signInWithGoogleCommand = new AsyncRelayCommand(SignInWithGoogle));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CancelOtpModeCommand => cancelOtpModeCommand ?? (cancelOtpModeCommand = new RelayCommand(CancelOtpMode));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand VerifyOtpCommand => verifyOtpCommand ?? (verifyOtpCommand = new AsyncRelayCommand(VerifyOtpAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand FinishCommand => finishCommand ?? (finishCommand = new RelayCommand(Finish));

	public OnboardingViewModel(AuthService auth, CacheService cache, SettingsService settings, UnlockerService unlocker, SteamService steam, PluginInstallerService installer, ToastService toast)
	{
		_auth = auth;
		_cache = cache;
		_settings = settings;
		_unlocker = unlocker;
		_steam = steam;
		_installer = installer;
		_toast = toast;
		_auth.AuthStateChanged += delegate
		{
			IsSignedIn = _auth.IsSignedIn;
			if (!_auth.IsSignedIn)
			{
				IsOpen = true;
			}
		};
		IsSignedIn = _auth.IsSignedIn;
	}

	[RelayCommand]
	private void SetApplyRecommended(bool value)
	{
		ApplyRecommended = value;
	}

	[RelayCommand]
	private void SetInstallPlugin(bool value)
	{
		InstallPlugin = value;
	}

	[RelayCommand]
	public void CancelSignIn()
	{
		_signInCts?.Cancel();
		IsSigningIn = false;
	}

	[RelayCommand]
	private async Task SignIn()
	{
		if (IsSigningIn)
		{
			return;
		}
		IsSigningIn = true;
		StatusLine = null;
		WaitingMessage = "Waiting for Discord...";
		_signInCts?.Cancel();
		_signInCts?.Dispose();
		_signInCts = new CancellationTokenSource();
		try
		{
			await _auth.SignInAsync(_signInCts.Token);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			StatusLine = ex2.Message;
		}
		finally
		{
			IsSigningIn = false;
		}
	}

	[RelayCommand]
	private async Task SignInWithDiscordBrowser()
	{
		_signInCts?.Cancel();
		_signInCts?.Dispose();
		_signInCts = new CancellationTokenSource();
		IsSigningIn = true;
		StatusLine = null;
		WaitingMessage = "Waiting for Discord in browser...";
		try
		{
			await _auth.SignInWithDiscordBrowserAsync(_signInCts.Token);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			StatusLine = ex2.Message;
		}
		finally
		{
			IsSigningIn = false;
		}
	}

	[RelayCommand]
	private async Task SignInWithGoogle()
	{
		if (IsSigningIn)
		{
			return;
		}
		IsSigningIn = true;
		StatusLine = null;
		WaitingMessage = "Waiting for Google...";
		_signInCts?.Cancel();
		_signInCts?.Dispose();
		_signInCts = new CancellationTokenSource();
		try
		{
			await _auth.SignInWithGoogleAsync(_signInCts.Token);
			IsOtpMode = false;
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			StatusLine = ex2.Message;
		}
		finally
		{
			IsSigningIn = false;
		}
	}

	[RelayCommand]
	private void CancelOtpMode()
	{
		IsOtpMode = false;
		OtpInput = "";
		StatusLine = null;
	}

	[RelayCommand]
	private async Task VerifyOtpAsync()
	{
		if (IsSigningIn)
		{
			return;
		}
		string code = (OtpInput ?? "").Trim();
		if (string.IsNullOrWhiteSpace(code) || code.Length != 6)
		{
			StatusLine = "Please enter a valid 6-digit OTP code.";
			return;
		}
		IsSigningIn = true;
		StatusLine = null;
		WaitingMessage = "Verifying OTP...";
		_signInCts?.Cancel();
		_signInCts?.Dispose();
		_signInCts = new CancellationTokenSource();
		try
		{
			await _auth.SignInWithOtpAsync(code, _signInCts.Token);
			IsOtpMode = false;
			OtpInput = "";
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			StatusLine = ex2.Message;
		}
		finally
		{
			IsSigningIn = false;
		}
	}

	[RelayCommand]
	private void Finish()
	{
		if (IsBusy)
		{
			return;
		}
		if (!IsSignedIn)
		{
			StatusLine = "You must sign in to continue.";
			return;
		}
		bool applyRecommended = ApplyRecommended;
		bool installPlugin = InstallPlugin;
		_cache.OnboardingComplete = true;
		IsOpen = false;
		if (applyRecommended || installPlugin)
		{
			_ = ApplyChoicesAsync(applyRecommended, installPlugin);
		}
	}

	private async Task ApplyChoicesAsync(bool applyRecommended, bool installPlugin)
	{
		IsBusy = true;
		_toast.Show(Strings.Onboarding_Title, Strings.Onboarding_Applying);
		try
		{
			_ = 3;
			try
			{
				await Task.Run((Action)_steam.StopSteam);
				if (applyRecommended)
				{
					_settings.FastFetch = true;
					ModeInstallResult result = await _unlocker.InstallAsync(UnlockerMode.IceBreaker);
					if (!result.Success)
					{
						_toast.Show(Strings.Onboarding_Title, result.Error ?? "", error: true);
					}
				}
				if (installPlugin)
				{
					var (ok, error) = await _installer.InstallAsync(null);
					if (!ok)
					{
						_toast.Show(Strings.Onboarding_Title, error ?? "", error: true);
					}
				}
				await Task.Run((Func<bool>)_steam.StartSteam);
			}
			catch (Exception ex)
			{
				_toast.Show(Strings.Onboarding_Title, ex.Message, error: true);
			}
		}
		finally
		{
			IsBusy = false;
			if (RefreshHome != null)
			{
				try
				{
					await RefreshHome();
				}
				catch
				{
				}
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnOtpInputChanged(string value)
	{
		if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length == 6 && !IsSigningIn)
		{
			_ = VerifyOtpAsync();
		}
	}
}
