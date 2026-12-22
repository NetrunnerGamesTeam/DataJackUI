using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;

namespace DataJackUIGui.ViewModels;

public class MainViewModel : ObservableObject
{
	private readonly AuthService _auth;

	private readonly SteamService _steam;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsRealUser")]
	[NotifyPropertyChangedFor("FooterStatus")]
	private bool _isGuest = true;

	[ObservableProperty]
	private bool _isSigningIn;

	[ObservableProperty]
	private string? _signInError;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? signInCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? restartSteamCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? fixZeroByteCacheCommand;

	public OnboardingViewModel Onboarding { get; }

	public string VersionLabel { get; } = "v" + ReadVersion();

	public bool IsRealUser => !IsGuest;

	public string FooterStatus => VersionLabel + " · " + (IsGuest ? Strings.Nav_Footer_Guest : Strings.Nav_Footer_LoggedIn);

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
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.FooterStatus);
				_isGuest = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsGuest);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsRealUser);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.FooterStatus);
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
	public string? SignInError
	{
		get
		{
			return _signInError;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_signInError, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SignInError);
				_signInError = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SignInError);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand SignInCommand => signInCommand ?? (signInCommand = new AsyncRelayCommand(SignInAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand RestartSteamCommand => restartSteamCommand ?? (restartSteamCommand = new AsyncRelayCommand(RestartSteam));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand FixZeroByteCacheCommand => fixZeroByteCacheCommand ?? (fixZeroByteCacheCommand = new AsyncRelayCommand(FixZeroByteCacheAsync));

	private static string ReadVersion()
	{
		string ver = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "?";
		int plus = ver.IndexOf('+');
		if (plus < 0)
		{
			return ver;
		}
		return ver.Substring(0, plus);
	}

	public MainViewModel(AuthService auth, SteamService steam, OnboardingViewModel onboarding)
	{
		_auth = auth;
		_steam = steam;
		Onboarding = onboarding;
		_auth.AuthStateChanged += delegate
		{
			IsGuest = _auth.IsGuest;
		};
	}

	public async Task InitializeAsync()
	{
		await _auth.InitializeAsync();
		IsGuest = _auth.IsGuest;
	}

	[RelayCommand]
	private async Task SignInAsync()
	{
		if (IsSigningIn)
		{
			return;
		}
		IsSigningIn = true;
		SignInError = null;
		try
		{
			await _auth.SignInAsync();
		}
		catch (Exception ex)
		{
			SignInError = ex.Message;
		}
		finally
		{
			IsSigningIn = false;
		}
	}

	[RelayCommand]
	private async Task RestartSteam()
	{
		if (await UiMessageBox.ShowConfirmAsync(Strings.Manage_RestartSteam_Title, Strings.Main_RestartSteam_Ask) && !_steam.RestartSteam())
		{
			await UiMessageBox.ShowConfirmAsync(Strings.Manage_RestartSteam_Title, Strings.Manage_RestartSteam_Failed, "OK", "");
		}
	}

	[RelayCommand]
	public async Task FixZeroByteCacheAsync()
	{
		if (await UiMessageBox.ShowConfirmAsync("Fix 0B Downloads & Refresh Cache", "This will close Steam, clear stale appinfo.vdf and packageinfo.vdf metadata caches, and restart Steam so Valve re-sends full depot sizes. Continue?", "Clear & Restart") && !_steam.ClearAppCacheAndRestart())
		{
			await UiMessageBox.ShowConfirmAsync(Strings.Manage_RestartSteam_Title, Strings.Manage_RestartSteam_Failed, "OK", "");
		}
	}
}
