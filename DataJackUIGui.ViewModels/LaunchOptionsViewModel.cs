using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;
using DataJackUIGui.Services.AppInfo;

namespace DataJackUIGui.ViewModels;

public class LaunchOptionsViewModel : ObservableObject
{
	private readonly LaunchOptionsService _launch;

	private readonly ToastService _toast;

	private readonly SteamLibraryService? _library;

	private LaunchState? _state;

	private List<LaunchOption> _baseline = new List<LaunchOption>();

	private readonly List<LaunchEntryViewModel> _watched = new List<LaunchEntryViewModel>();

	[ObservableProperty]
	private string _gameName = "";

	[ObservableProperty]
	private long _appId;

	[ObservableProperty]
	private string? _installPath;

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanSave")]
	private bool _isLoading = true;

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanSave")]
	private string? _error;

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasSelection")]
	private LaunchEntryViewModel? _selected;

	[ObservableProperty]
	private bool _isModded;

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanSave")]
	private bool _isDirty;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? addEntryCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? deleteEntryCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? moveUpCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? moveDownCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? saveCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? restoreCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? showInFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? cancelCommand;

	public ObservableCollection<LaunchEntryViewModel> Entries { get; } = new ObservableCollection<LaunchEntryViewModel>();

	public ObservableCollection<string> TypeOptions { get; } = new ObservableCollection<string> { "default", "none", "option1", "option2", "vr" };

	public ObservableCollection<string> OsOptions { get; } = new ObservableCollection<string> { "windows", "macos", "linux", "" };

	public ObservableCollection<string> BranchOptions { get; } = new ObservableCollection<string> { "", "beta", "default", "development", "test", "legacy", "steam_legacy", "experimental" };

	public bool HasSelection => Selected != null;

	public Action<bool>? CloseWith { get; set; }

	public bool CanSave
	{
		get
		{
			if (_state is not null && Error == null)
			{
				return IsDirty;
			}
			return false;
		}
	}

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
	public long AppId
	{
		get
		{
			return _appId;
		}
		set
		{
			if (!EqualityComparer<long>.Default.Equals(_appId, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.AppId);
				_appId = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.AppId);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? InstallPath
	{
		get
		{
			return _installPath;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_installPath, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.InstallPath);
				_installPath = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.InstallPath);
			}
		}
	}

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
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanSave);
				_isLoading = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsLoading);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanSave);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? Error
	{
		get
		{
			return _error;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_error, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Error);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanSave);
				_error = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Error);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanSave);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public LaunchEntryViewModel? Selected
	{
		get
		{
			return _selected;
		}
		set
		{
			if (!EqualityComparer<LaunchEntryViewModel>.Default.Equals(_selected, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Selected);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasSelection);
				_selected = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Selected);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasSelection);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsModded
	{
		get
		{
			return _isModded;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isModded, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsModded);
				_isModded = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsModded);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsDirty
	{
		get
		{
			return _isDirty;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isDirty, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsDirty);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanSave);
				_isDirty = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsDirty);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanSave);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand AddEntryCommand => addEntryCommand ?? (addEntryCommand = new RelayCommand(AddEntry));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand DeleteEntryCommand => deleteEntryCommand ?? (deleteEntryCommand = new RelayCommand(DeleteEntry));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand MoveUpCommand => moveUpCommand ?? (moveUpCommand = new RelayCommand(MoveUp));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand MoveDownCommand => moveDownCommand ?? (moveDownCommand = new RelayCommand(MoveDown));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand SaveCommand => saveCommand ?? (saveCommand = new AsyncRelayCommand(Save));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand RestoreCommand => restoreCommand ?? (restoreCommand = new AsyncRelayCommand(Restore));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ShowInFolderCommand => showInFolderCommand ?? (showInFolderCommand = new RelayCommand(ShowInFolder));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CancelCommand => cancelCommand ?? (cancelCommand = new RelayCommand(Cancel));

	public LaunchOptionsViewModel(LaunchOptionsService launch, ToastService toast, SteamLibraryService? library = null)
	{
		_launch = launch;
		_toast = toast;
		_library = library;
		Entries.CollectionChanged += OnEntriesChanged;
	}

	private void OnEntriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		foreach (LaunchEntryViewModel item in _watched)
		{
			item.PropertyChanged -= OnEntryEdited;
		}
		_watched.Clear();
		foreach (LaunchEntryViewModel entry in Entries)
		{
			entry.PropertyChanged += OnEntryEdited;
			_watched.Add(entry);
		}
		RecomputeDirty();
	}

	private void OnEntryEdited(object? sender, PropertyChangedEventArgs e)
	{
		RecomputeDirty();
	}

	private void RecomputeDirty()
	{
		List<LaunchOption> current = Entries.Select((LaunchEntryViewModel e) => e.ToOption()).ToList();
		LaunchOption.Renumber(current);
		IsDirty = LaunchModStore.Differs(_baseline, current);
	}

	public async Task LoadAsync(long appId, string gameName)
	{
		AppId = appId;
		GameName = gameName;
		IsLoading = true;
		Error = null;
		try
		{
			LaunchState? state = await Task.Run(() => _launch.Read((int)appId));
			if (state is null)
			{
				Error = Strings.Launch_NotFound;
				return;
			}
			_state = state;
			OnPropertyChanged("CanSave");
			InstallPath = state.InstallDir;
			IsModded = state.IsModded;
			IReadOnlyList<LaunchOption>? readOnlyList = _launch.Store.Get((int)appId)?.Desired;
			IReadOnlyList<LaunchOption> obj = readOnlyList ?? state.Current;
			Entries.Clear();
			foreach (LaunchOption option in obj)
			{
				Entries.Add(new LaunchEntryViewModel(option));
			}
			Selected = Entries.FirstOrDefault();
			_baseline = Entries.Select((LaunchEntryViewModel e) => e.ToOption()).ToList();
			LaunchOption.Renumber(_baseline);
			IsDirty = false;
		}
		catch (AppInfoFormatException ex)
		{
			Error = string.Format(Strings.Launch_UnsupportedFormat, ex.Message);
		}
		catch (Exception ex2)
		{
			Error = string.Format(Strings.Launch_ReadFailed, ex2.Message);
		}
		finally
		{
			IsLoading = false;
		}
	}

	[RelayCommand]
	private void AddEntry()
	{
		LaunchEntryViewModel vm = new LaunchEntryViewModel(new LaunchOption
		{
			Index = LaunchOption.NextIndex(Entries.Select((LaunchEntryViewModel e) => e.ToOption())),
			Executable = "",
			Type = "default",
			OsList = "windows"
		});
		Entries.Add(vm);
		Selected = vm;
	}

	[RelayCommand]
	private void DeleteEntry()
	{
		LaunchEntryViewModel? entry = Selected;
		if (entry != null)
		{
			int at = Entries.IndexOf(entry);
			Entries.Remove(entry);
			Selected = ((Entries.Count == 0) ? null : Entries[Math.Min(at, Entries.Count - 1)]);
		}
	}

	[RelayCommand]
	private void MoveUp()
	{
		Move(-1);
	}

	[RelayCommand]
	private void MoveDown()
	{
		Move(1);
	}

	private void Move(int delta)
	{
		LaunchEntryViewModel? entry = Selected;
		if (entry != null)
		{
			int from = Entries.IndexOf(entry);
			int to = from + delta;
			if (to >= 0 && to < Entries.Count)
			{
				Entries.Move(from, to);
				Selected = entry;
			}
		}
	}

	[RelayCommand]
	private async Task Save()
	{
		if (_state is null)
		{
			return;
		}
		List<LaunchOption> desired = Entries.Select((LaunchEntryViewModel e) => e.ToOption()).ToList();
		LaunchOption.Renumber(desired);
		if (desired.Any((LaunchOption o) => string.IsNullOrWhiteSpace(o.Executable)))
		{
			Error = Strings.Launch_ExecutableRequired;
			return;
		}
		_launch.Stage((int)AppId, _state.ChangeNumber, _state.Current, desired);
		IsModded = true;
		if (await ConfirmAsync(Strings.Launch_ApplyNow_Body, Strings.Launch_ApplyNow_Title))
		{
			ApplyToSteam(new Dictionary<int, IReadOnlyList<LaunchOption>> { [(int)AppId] = desired });
		}
		else
		{
			_toast.Show(Strings.Launch_Title, Strings.Launch_Staged);
		}
		CloseWith?.Invoke(obj: true);
	}

	[RelayCommand]
	private async Task Restore()
	{
		IReadOnlyList<LaunchOption>? original = _launch.StageRestore((int)AppId);
		if (original == null)
		{
			_toast.Show(Strings.Launch_Title, Strings.Launch_NothingToRestore, error: true);
		}
		else if (await ConfirmAsync(Strings.Launch_Restore_Body, Strings.Launch_Restore_Title))
		{
			ApplyToSteam(new Dictionary<int, IReadOnlyList<LaunchOption>> { [(int)AppId] = original });
			_launch.Store.Remove((int)AppId);
			IsModded = false;
			CloseWith?.Invoke(obj: true);
		}
	}

	[RelayCommand]
	private void ShowInFolder()
	{
		if (!SteamService.ShowInExplorer(_library?.GetInstallDir(AppId)))
		{
			_toast.Show(Strings.Common_ShowInFolder, Strings.Manage_Steamless_NoInstall, error: true);
		}
	}

	[RelayCommand]
	private void Cancel()
	{
		CloseWith?.Invoke(obj: false);
	}

	private void ApplyToSteam(IReadOnlyDictionary<int, IReadOnlyList<LaunchOption>> edits)
	{
		ApplyResult result = _launch.Apply(edits, restartSteam: true);
		if (result.Ok)
		{
			_toast.Show(Strings.Launch_Title, result.SteamWasRunning ? Strings.Launch_Applied_Restarted : Strings.Launch_Applied);
		}
		else
		{
			_toast.Show(Strings.Launch_Title, string.Format(Strings.Launch_ApplyFailed, result.Error), error: true);
		}
	}

	private static Task<bool> ConfirmAsync(string body, string title)
	{
		return UiMessageBox.ShowConfirmAsync(title, body);
	}
}
