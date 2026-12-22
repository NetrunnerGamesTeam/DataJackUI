using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;
using DataJackUIGui.Services.AppInfo;
using DataJackUIGui.Services.GameData;

namespace DataJackUIGui.ViewModels;

public class GameToolsViewModel : ObservableObject
{
	private readonly SteamService _steam;

	private readonly SteamAppListCache _appList;

	private readonly GameStatsService _stats;

	private readonly PlaytimeService _playtime;

	private readonly AchievementIconCache _icons;

	private readonly ToastService _toast;

	private readonly Dictionary<long, string?> _schemaFetch = new Dictionary<long, string?>();

	private CancellationTokenSource? _iconLoad;

	private int? _originalMinutes;

	private readonly LaunchModStore _launchMods;

	[ObservableProperty]
	private bool _hasLaunchOverrides;

	[ObservableProperty]
	private LuaTileViewModel? _activeGame;

	[ObservableProperty]
	[NotifyPropertyChangedFor("StatsRestartNote", new string[] { "PlaytimeRestartNote" })]
	private bool _steamRunning;

	[ObservableProperty]
	private string? _achievementsMessage;

	[ObservableProperty]
	private string? _statsMessage;

	[ObservableProperty]
	private bool _showsSets;

	[ObservableProperty]
	private string _achievementSearchText = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor("StatsRestartNote")]
	private bool _cloudRedirectManaged;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor("SaveStatsCommand", new string[] { "UnlockAllCommand", "LockAllCommand" })]
	[NotifyPropertyChangedFor("StatsRestartNote")]
	private bool _isSaving;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor("SavePlaytimeCommand")]
	private string _playtimeHours = "";

	[ObservableProperty]
	private string? _playtimeMessage;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? editLaunchOptionsCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? showAllLaunchOverridesCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? unlockAllCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? lockAllCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? saveStatsCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? revertStatsCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? savePlaytimeCommand;

	public Action<long, string>? OpenLaunchOptions { get; set; }

	public Action? OpenAllLaunchOverrides { get; set; }

	public ObservableCollection<LaunchEntryViewModel> LaunchOverrides { get; } = new ObservableCollection<LaunchEntryViewModel>();

	public ObservableCollection<AchievementRowViewModel> Achievements { get; } = new ObservableCollection<AchievementRowViewModel>();

	public ObservableCollection<StatRowViewModel> Stats { get; } = new ObservableCollection<StatRowViewModel>();

	public string? StatsRestartNote
	{
		get
		{
			if (IsSaving)
			{
				return null;
			}
			if (SteamRunning && CloudRedirectManaged)
			{
				return string.Format(Strings.GameTools_RestartRequired, Strings.GameTools_RestartReason_CloudRedirect);
			}
			return null;
		}
	}

	public bool HasAchievements => Achievements.Count > 0;

	public bool HasNoAchievementMatches
	{
		get
		{
			if (HasAchievements && !string.IsNullOrWhiteSpace(AchievementSearchText))
			{
				return CollectionViewSource.GetDefaultView(Achievements).IsEmpty;
			}
			return false;
		}
	}

	public bool HasStatChanges
	{
		get
		{
			if (!Achievements.Any((AchievementRowViewModel a) => a.IsDirty))
			{
				return Stats.Any((StatRowViewModel s) => s.IsDirty);
			}
			return true;
		}
	}

	public bool PlaytimeDirty
	{
		get
		{
			int? num = ParseHours(PlaytimeHours);
			if (num.HasValue && _originalMinutes.HasValue)
			{
				return num.Value != _originalMinutes.Value;
			}
			return false;
		}
	}

	public string? PlaytimeRestartNote
	{
		get
		{
			if (SteamRunning && PlaytimeDirty)
			{
				return string.Format(Strings.GameTools_RestartRequired, Strings.GameTools_RestartReason_Playtime);
			}
			return null;
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool HasLaunchOverrides
	{
		get
		{
			return _hasLaunchOverrides;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_hasLaunchOverrides, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasLaunchOverrides);
				_hasLaunchOverrides = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasLaunchOverrides);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public LuaTileViewModel? ActiveGame
	{
		get
		{
			return _activeGame;
		}
		set
		{
			if (!EqualityComparer<LuaTileViewModel>.Default.Equals(_activeGame, value))
			{
				LuaTileViewModel? __oldValue = _activeGame;
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ActiveGame);
				_activeGame = value;
				OnActiveGameChanged(__oldValue, value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ActiveGame);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool SteamRunning
	{
		get
		{
			return _steamRunning;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_steamRunning, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SteamRunning);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.StatsRestartNote);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PlaytimeRestartNote);
				_steamRunning = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SteamRunning);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.StatsRestartNote);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PlaytimeRestartNote);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? AchievementsMessage
	{
		get
		{
			return _achievementsMessage;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_achievementsMessage, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.AchievementsMessage);
				_achievementsMessage = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.AchievementsMessage);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? StatsMessage
	{
		get
		{
			return _statsMessage;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_statsMessage, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.StatsMessage);
				_statsMessage = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.StatsMessage);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool ShowsSets
	{
		get
		{
			return _showsSets;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_showsSets, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowsSets);
				_showsSets = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowsSets);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string AchievementSearchText
	{
		get
		{
			return _achievementSearchText;
		}
		[MemberNotNull("_achievementSearchText")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_achievementSearchText, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.AchievementSearchText);
				_achievementSearchText = value;
				OnAchievementSearchTextChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.AchievementSearchText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool CloudRedirectManaged
	{
		get
		{
			return _cloudRedirectManaged;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_cloudRedirectManaged, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CloudRedirectManaged);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.StatsRestartNote);
				_cloudRedirectManaged = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CloudRedirectManaged);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.StatsRestartNote);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsSaving
	{
		get
		{
			return _isSaving;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isSaving, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsSaving);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.StatsRestartNote);
				_isSaving = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsSaving);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.StatsRestartNote);
				SaveStatsCommand.NotifyCanExecuteChanged();
				UnlockAllCommand.NotifyCanExecuteChanged();
				LockAllCommand.NotifyCanExecuteChanged();
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string PlaytimeHours
	{
		get
		{
			return _playtimeHours;
		}
		[MemberNotNull("_playtimeHours")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_playtimeHours, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PlaytimeHours);
				_playtimeHours = value;
				OnPlaytimeHoursChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PlaytimeHours);
				SavePlaytimeCommand.NotifyCanExecuteChanged();
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? PlaytimeMessage
	{
		get
		{
			return _playtimeMessage;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_playtimeMessage, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PlaytimeMessage);
				_playtimeMessage = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PlaytimeMessage);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand EditLaunchOptionsCommand => editLaunchOptionsCommand ?? (editLaunchOptionsCommand = new RelayCommand(EditLaunchOptions));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ShowAllLaunchOverridesCommand => showAllLaunchOverridesCommand ?? (showAllLaunchOverridesCommand = new RelayCommand(ShowAllLaunchOverrides));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand UnlockAllCommand => unlockAllCommand ?? (unlockAllCommand = new RelayCommand(UnlockAll, CanBulk));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand LockAllCommand => lockAllCommand ?? (lockAllCommand = new RelayCommand(LockAll, CanBulk));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand SaveStatsCommand => saveStatsCommand ?? (saveStatsCommand = new AsyncRelayCommand(SaveStatsAsync, CanSaveStats));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand RevertStatsCommand => revertStatsCommand ?? (revertStatsCommand = new AsyncRelayCommand(RevertStatsAsync, CanRevertStats));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand SavePlaytimeCommand => savePlaytimeCommand ?? (savePlaytimeCommand = new AsyncRelayCommand(SavePlaytimeAsync, CanSavePlaytime));

	public GameToolsViewModel(SteamService steam, SteamAppListCache appList, GameStatsService stats, PlaytimeService playtime, AchievementIconCache icons, ToastService toast, LaunchModStore launchMods)
	{
		_steam = steam;
		_appList = appList;
		_stats = stats;
		_playtime = playtime;
		_icons = icons;
		_toast = toast;
		_launchMods = launchMods;
		CollectionViewSource.GetDefaultView(Achievements).Filter = delegate(object obj)
		{
			if (!(obj is AchievementRowViewModel achievementRowViewModel))
			{
				return false;
			}
			string text = AchievementSearchText.Trim();
			if (text.Length == 0)
			{
				return true;
			}
			return achievementRowViewModel.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase) || achievementRowViewModel.Description.Contains(text, StringComparison.CurrentCultureIgnoreCase) || achievementRowViewModel.ApiName.Contains(text, StringComparison.OrdinalIgnoreCase);
		};
	}

	private void RefreshLaunchOverrides()
	{
		LaunchOverrides.Clear();
		if (ActiveGame != null)
		{
			LaunchMod? mod = _launchMods.Get((int)ActiveGame.AppId);
			if (mod != null)
			{
				foreach (LaunchOption o in mod.Desired)
				{
					LaunchOverrides.Add(new LaunchEntryViewModel(o));
				}
			}
		}
		HasLaunchOverrides = LaunchOverrides.Count > 0;
	}

	[RelayCommand]
	private void EditLaunchOptions()
	{
		if (ActiveGame != null)
		{
			OpenLaunchOptions?.Invoke(ActiveGame.AppId, ActiveGame.Name);
			RefreshLaunchOverrides();
		}
	}

	[RelayCommand]
	private void ShowAllLaunchOverrides()
	{
		OpenAllLaunchOverrides?.Invoke();
		RefreshLaunchOverrides();
	}

	public void AllowSchemaRefetch(long appId)
	{
		_schemaFetch.Remove(appId);
	}

	private async Task LoadGameAsync(LuaTileViewModel game)
	{
		SteamRunning = SteamService.IsSteamRunning();
		GameStatsSnapshot snap = await Task.Run(() => _stats.Load(game.AppId));
		int? minutes = (_originalMinutes = await Task.Run(() => _playtime.GetMinutes(game.AppId)));
		PlaytimeHours = (minutes.HasValue ? ((double)minutes.Value / 60.0).ToString("0.#", CultureInfo.CurrentCulture) : "");
		PlaytimeMessage = (minutes.HasValue ? null : Strings.GameTools_Playtime_None);
		OnPropertyChanged("PlaytimeRestartNote");
		RefreshLaunchOverrides();
		if (snap.HasSchema)
		{
			ShowStats(snap);
			return;
		}
		ClearRows();
		OnPropertyChanged("HasAchievements");
		OnPropertyChanged("HasNoAchievementMatches");
		if (!snap.AccountId.HasValue)
		{
			AchievementsMessage = Strings.GameTools_NoAccount;
			StatsMessage = Strings.GameTools_NoAccount;
			return;
		}
		if (_schemaFetch.TryGetValue(game.AppId, out string? cachedErr))
		{
			string msg = (AchievementsMessage = cachedErr ?? Strings.GameTools_NoSchema);
			StatsMessage = msg;
			return;
		}
		AchievementsMessage = Strings.GameTools_FetchingSchema;
		StatsMessage = Strings.GameTools_FetchingSchema;
		(bool Fetched, string? Error) fetchRes = await _stats.FetchSchemaAsync(game.AppId);
		_schemaFetch[game.AppId] = fetchRes.Error;
		if (ActiveGame?.AppId == game.AppId)
		{
			GameStatsSnapshot snap2 = await Task.Run(() => _stats.Load(game.AppId));
			if (snap2.HasSchema)
			{
				ShowStats(snap2);
				return;
			}
			string finalMsg = (AchievementsMessage = fetchRes.Error ?? Strings.GameTools_NoSchema);
			StatsMessage = finalMsg;
		}
	}

	private void ClearRows()
	{
		foreach (AchievementRowViewModel achievement in Achievements)
		{
			achievement.PropertyChanged -= OnRowChanged;
		}
		foreach (StatRowViewModel stat in Stats)
		{
			stat.PropertyChanged -= OnRowChanged;
		}
		Achievements.Clear();
		Stats.Clear();
	}

	private void ShowStats(GameStatsSnapshot snap)
	{
		CloudRedirectManaged = snap.CloudRedirectManaged;
		ClearRows();
		Dictionary<string, AchievementSetViewModel> sets = new Dictionary<string, AchievementSetViewModel>(StringComparer.OrdinalIgnoreCase);
		foreach (AchievementInfo ach in snap.Achievements)
		{
			string title = SetTitle(snap, ach.GroupId.GetValueOrDefault());
			if (!sets.TryGetValue(title, out var set))
			{
				set = (sets[title] = new AchievementSetViewModel(title));
			}
			AchievementRowViewModel row = new AchievementRowViewModel(ach, set);
			row.PropertyChanged += OnRowChanged;
			set.Rows.Add(row);
			Achievements.Add(row);
		}
		ShowsSets = sets.Count > 1;
		ListCollectionView view = (ListCollectionView)CollectionViewSource.GetDefaultView(Achievements);
		view.GroupDescriptions.Clear();
		if (ShowsSets)
		{
			view.GroupDescriptions.Add(new PropertyGroupDescription("Set"));
		}
		foreach (StatInfo stat in snap.Stats)
		{
			StatRowViewModel sRow = new StatRowViewModel(stat);
			sRow.PropertyChanged += OnRowChanged;
			Stats.Add(sRow);
		}
		OnPropertyChanged("HasAchievements");
		OnPropertyChanged("HasNoAchievementMatches");
		RowsChanged();
		AchievementsMessage = ((Achievements.Count == 0) ? Strings.GameTools_NoAchievements : null);
		StatsMessage = ((Stats.Count == 0) ? Strings.GameTools_NoStats : null);
		_iconLoad?.Cancel();
		_iconLoad = new CancellationTokenSource();
		_ = LoadIconsAsync(Achievements.ToList());
	}

	private async Task LoadIconsAsync(IReadOnlyList<AchievementRowViewModel> rows)
	{
		CancellationToken ct = _iconLoad?.Token ?? CancellationToken.None;
		foreach (AchievementRowViewModel r in rows)
		{
			if (ct.IsCancellationRequested)
			{
				return;
			}
			string? c = await _icons.GetAsync(r.Info.IconUrl, ct);
			string? g = await _icons.GetAsync(r.Info.IconGrayUrl, ct);
			if (!ct.IsCancellationRequested)
			{
				r.ColorIcon = c;
				r.GrayIcon = g;
			}
		}
	}

	private string SetTitle(GameStatsSnapshot snap, int groupId)
	{
		AchievementGroup? g = snap.Groups.FirstOrDefault((AchievementGroup x) => x.Id == groupId);
		if (!(g != null) || string.IsNullOrWhiteSpace(g.Name))
		{
			return Strings.GameTools_Set_Base;
		}
		return g.Name;
	}

	private void OnRowChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == "Unlocked" || e.PropertyName == "Text" || e.PropertyName == "IsValid")
		{
			RowsChanged();
			if (sender is AchievementRowViewModel r)
			{
				r.Set.NotifyProgressChanged();
			}
		}
	}

	private void RowsChanged()
	{
		SaveStatsCommand.NotifyCanExecuteChanged();
		RevertStatsCommand.NotifyCanExecuteChanged();
		UnlockAllCommand.NotifyCanExecuteChanged();
		LockAllCommand.NotifyCanExecuteChanged();
		OnPropertyChanged("HasStatChanges");
	}

	private bool CanBulk()
	{
		if (!IsSaving)
		{
			return BulkTargets().Any();
		}
		return false;
	}

	[RelayCommand(CanExecute = "CanBulk")]
	private void UnlockAll()
	{
		foreach (AchievementRowViewModel item in BulkTargets())
		{
			item.Unlocked = true;
		}
	}

	[RelayCommand(CanExecute = "CanBulk")]
	private void LockAll()
	{
		foreach (AchievementRowViewModel item in BulkTargets())
		{
			item.Unlocked = false;
		}
	}

	private IEnumerable<AchievementRowViewModel> BulkTargets()
	{
		ICollectionView defaultView = CollectionViewSource.GetDefaultView(Achievements);
		if (defaultView == null)
		{
			return Achievements;
		}
		return defaultView.Cast<AchievementRowViewModel>();
	}

	private bool CanSaveStats()
	{
		if (!IsSaving && HasStatChanges)
		{
			return Stats.All((StatRowViewModel s) => s.IsValid);
		}
		return false;
	}

	[RelayCommand(CanExecute = "CanSaveStats")]
	private async Task SaveStatsAsync()
	{
		if (ActiveGame == null)
		{
			return;
		}
		GameStatsEdit edit = new GameStatsEdit(Achievements.Where((AchievementRowViewModel a) => a.IsDirty).ToDictionary((AchievementRowViewModel a) => a.ApiName, (AchievementRowViewModel a) => a.Unlocked), Stats.Where((StatRowViewModel s) => s.IsDirty && s.Parsed.HasValue).ToDictionary((StatRowViewModel s) => s.ApiName, (StatRowViewModel s) => s.Parsed!.Value));
		IsSaving = true;
		try
		{
			StatsSaveResult result = await _stats.SaveAsync(ActiveGame.AppId, edit);
			HandleSave(ActiveGame, edit, result);
		}
		finally
		{
			IsSaving = false;
		}
	}

	private bool CanRevertStats()
	{
		if (!IsSaving)
		{
			return HasStatChanges;
		}
		return false;
	}

	[RelayCommand(CanExecute = "CanRevertStats")]
	private Task RevertStatsAsync()
	{
		foreach (AchievementRowViewModel achievement in Achievements)
		{
			achievement.Reset();
		}
		foreach (StatRowViewModel stat in Stats)
		{
			stat.Reset();
		}
		RowsChanged();
		return Task.CompletedTask;
	}

	private void HandleSave(LuaTileViewModel game, GameStatsEdit edit, StatsSaveResult r)
	{
		switch (r.Outcome)
		{
		case StatsSaveOutcome.SavedLive:
			_toast.Show(Strings.GameTools_Tab_Achievements, Strings.GameTools_Saved_Live);
			Accept(edit);
			break;
		case StatsSaveOutcome.LiveRejected:
			_toast.Show(Strings.GameTools_Tab_Achievements, string.Format(Strings.GameTools_LiveRejected, r.Error), error: true);
			break;
		case StatsSaveOutcome.SavedToFile:
			_toast.Show(Strings.GameTools_Tab_Achievements, Strings.GameTools_Saved_File);
			Accept(edit);
			break;
		default:
			_toast.Show(Strings.GameTools_Tab_Achievements, string.Format(Strings.GameTools_SaveFailed, r.Error), error: true);
			break;
		}
		void Accept(GameStatsEdit e)
		{
			foreach (AchievementRowViewModel a in Achievements)
			{
				if (e.Achievements.ContainsKey(a.ApiName))
				{
					a.AcceptChanges();
				}
			}
			foreach (StatRowViewModel s in Stats)
			{
				if (e.Stats.ContainsKey(s.ApiName))
				{
					s.AcceptChanges();
				}
			}
			RowsChanged();
		}
	}

	private static int? ParseHours(string text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var h) || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out h))
		{
			if (h < 0.0)
			{
				return null;
			}
			return (int)Math.Round(h * 60.0);
		}
		return null;
	}

	private bool CanSavePlaytime()
	{
		if (PlaytimeDirty)
		{
			return ParseHours(PlaytimeHours).HasValue;
		}
		return false;
	}

	[RelayCommand(CanExecute = "CanSavePlaytime")]
	private async Task SavePlaytimeAsync()
	{
		if (ActiveGame == null)
		{
			return;
		}
		int? mins = ParseHours(PlaytimeHours);
		if (mins.HasValue)
		{
			string? err = await Task.Run(() => _playtime.SetMinutes(ActiveGame.AppId, mins.Value));
			if (err != null)
			{
				_toast.Show(Strings.GameTools_Tab_Playtime, err, error: true);
				return;
			}
			_originalMinutes = mins;
			_toast.Show(Strings.GameTools_Tab_Playtime, Strings.GameTools_Saved_File);
			OnPropertyChanged("PlaytimeDirty");
			OnPropertyChanged("PlaytimeRestartNote");
			SavePlaytimeCommand.NotifyCanExecuteChanged();
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnActiveGameChanged(LuaTileViewModel? oldValue, LuaTileViewModel? newValue)
	{
		_iconLoad?.Cancel();
		if (newValue != null)
		{
			_ = LoadGameAsync(newValue);
			return;
		}
		ClearRows();
		LaunchOverrides.Clear();
		HasLaunchOverrides = false;
		PlaytimeHours = "";
		_originalMinutes = null;
		RowsChanged();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnAchievementSearchTextChanged(string value)
	{
		CollectionViewSource.GetDefaultView(Achievements)?.Refresh();
		OnPropertyChanged("HasNoAchievementMatches");
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnPlaytimeHoursChanged(string value)
	{
		OnPropertyChanged("PlaytimeDirty");
		OnPropertyChanged("PlaytimeRestartNote");
		SavePlaytimeCommand.NotifyCanExecuteChanged();
	}
}
