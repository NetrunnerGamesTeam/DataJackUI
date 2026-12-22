using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;
using DataJackUIGui.Services.Downloads;

namespace DataJackUIGui.ViewModels;

public class FixesViewModel : PagedListViewModel<FixGameCardVm>
{
	private readonly DataJackUIApiClient api;

	private readonly AuthService auth;

	private readonly CoverCache covers;

	private readonly SteamAppInfoCache appInfo;

	private readonly SteamAppListCache appList;

	private readonly ToastService toast;

	private readonly SettingsService settings;

	private readonly DownloadQueue queue;

	private readonly ManifestJobFactory jobs;

	private readonly SteamLibraryService library;

	private readonly SteamService steam;

	protected List<FixGameCardVm> _allGames = new List<FixGameCardVm>();

	[ObservableProperty]
	private string _searchText = "";

	[ObservableProperty]
	private string? _selectedTagId;

	[ObservableProperty]
	private string _selectedSort = "A to Z";

	protected HashSet<long> _installedAppIds = new HashSet<long>();

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanFilter")]
	private bool _loaded;

	[ObservableProperty]
	[NotifyPropertyChangedFor("MyGamesHint")]
	private bool _myGamesOnly;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsDetailOpen")]
	private FixGameCardVm? _selectedGame;

	[ObservableProperty]
	private bool _isLoadingFixes;

	private List<FixItemVm> _allFixes = new List<FixItemVm>();

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasFixTags")]
	private string? _selectedFixTagId;

	private (FixItemVm Fix, FixGameCardVm Game)? _pendingRevert;

	[ObservableProperty]
	private bool _isConfirmingRevert;

	[ObservableProperty]
	private string _confirmRevertTitle = "";

	[ObservableProperty]
	private string _confirmRevertBody = "";

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? refreshCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<string?>? selectTagCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<FixGameCardVm>? copyAppIdCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<FixGameCardVm>? showInFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<FixGameCardVm>? openGameCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<string?>? selectFixTagCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? closeDetailCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<FixItemVm>? downloadManifestCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<FixItemVm>? downloadFixCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<FixItemVm>? revertFixCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? cancelRevertConfirmCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? confirmRevertCommand;

	public Func<Task>? RequestSignIn { get; set; }

	public ObservableCollection<TagPillVm> Tags { get; } = new ObservableCollection<TagPillVm>();

	public ObservableCollection<string> SortOptions { get; } = new ObservableCollection<string> { "A to Z", "Z to A" };

	public bool CanFilter
	{
		get
		{
			if (Loaded)
			{
				return _allGames.Count > 0;
			}
			return false;
		}
	}

	public string MyGamesHint
	{
		get
		{
			if (_installedAppIds.Count == 0)
			{
				return Strings.Fixes_MyGames_NotInstalled;
			}
			int withFixes = _allGames.Count((FixGameCardVm g) => long.TryParse(g.AppId, out var result) && _installedAppIds.Contains(result));
			return string.Format(Strings.Fixes_MyGames_Count, withFixes);
		}
	}

	public bool IsDetailOpen => SelectedGame != null;

	public ObservableCollection<FixItemVm> Fixes { get; } = new ObservableCollection<FixItemVm>();

	public ObservableCollection<TagPillVm> FixTags { get; } = new ObservableCollection<TagPillVm>();

	public bool HasFixTags => FixTags.Count > 0;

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
	public string? SelectedTagId
	{
		get
		{
			return _selectedTagId;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_selectedTagId, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedTagId);
				_selectedTagId = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedTagId);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SelectedSort
	{
		get
		{
			return _selectedSort;
		}
		[MemberNotNull("_selectedSort")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_selectedSort, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedSort);
				_selectedSort = value;
				OnSelectedSortChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedSort);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool Loaded
	{
		get
		{
			return _loaded;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_loaded, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Loaded);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanFilter);
				_loaded = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Loaded);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanFilter);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool MyGamesOnly
	{
		get
		{
			return _myGamesOnly;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_myGamesOnly, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.MyGamesOnly);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.MyGamesHint);
				_myGamesOnly = value;
				OnMyGamesOnlyChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.MyGamesOnly);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.MyGamesHint);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public FixGameCardVm? SelectedGame
	{
		get
		{
			return _selectedGame;
		}
		set
		{
			if (!EqualityComparer<FixGameCardVm>.Default.Equals(_selectedGame, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedGame);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsDetailOpen);
				_selectedGame = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedGame);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsDetailOpen);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsLoadingFixes
	{
		get
		{
			return _isLoadingFixes;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isLoadingFixes, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsLoadingFixes);
				_isLoadingFixes = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsLoadingFixes);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? SelectedFixTagId
	{
		get
		{
			return _selectedFixTagId;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_selectedFixTagId, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedFixTagId);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasFixTags);
				_selectedFixTagId = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedFixTagId);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasFixTags);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsConfirmingRevert
	{
		get
		{
			return _isConfirmingRevert;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isConfirmingRevert, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsConfirmingRevert);
				_isConfirmingRevert = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsConfirmingRevert);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string ConfirmRevertTitle
	{
		get
		{
			return _confirmRevertTitle;
		}
		[MemberNotNull("_confirmRevertTitle")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_confirmRevertTitle, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ConfirmRevertTitle);
				_confirmRevertTitle = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ConfirmRevertTitle);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string ConfirmRevertBody
	{
		get
		{
			return _confirmRevertBody;
		}
		[MemberNotNull("_confirmRevertBody")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_confirmRevertBody, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ConfirmRevertBody);
				_confirmRevertBody = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ConfirmRevertBody);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand RefreshCommand => refreshCommand ?? (refreshCommand = new AsyncRelayCommand(Refresh));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<string?> SelectTagCommand => selectTagCommand ?? (selectTagCommand = new RelayCommand<string?>(SelectTag));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<FixGameCardVm> CopyAppIdCommand => copyAppIdCommand ?? (copyAppIdCommand = new RelayCommand<FixGameCardVm>(CopyAppId!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<FixGameCardVm> ShowInFolderCommand => showInFolderCommand ?? (showInFolderCommand = new RelayCommand<FixGameCardVm>(ShowInFolder!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<FixGameCardVm> OpenGameCommand => openGameCommand ?? (openGameCommand = new AsyncRelayCommand<FixGameCardVm>(OpenGame!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<string?> SelectFixTagCommand => selectFixTagCommand ?? (selectFixTagCommand = new RelayCommand<string?>(SelectFixTag));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CloseDetailCommand => closeDetailCommand ?? (closeDetailCommand = new RelayCommand(CloseDetail));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<FixItemVm> DownloadManifestCommand => downloadManifestCommand ?? (downloadManifestCommand = new AsyncRelayCommand<FixItemVm>(DownloadManifest!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<FixItemVm> DownloadFixCommand => downloadFixCommand ?? (downloadFixCommand = new AsyncRelayCommand<FixItemVm>(DownloadFix!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<FixItemVm> RevertFixCommand => revertFixCommand ?? (revertFixCommand = new RelayCommand<FixItemVm>(RevertFix!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CancelRevertConfirmCommand => cancelRevertConfirmCommand ?? (cancelRevertConfirmCommand = new RelayCommand(CancelRevertConfirm));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand ConfirmRevertCommand => confirmRevertCommand ?? (confirmRevertCommand = new AsyncRelayCommand(ConfirmRevert));

	public FixesViewModel(DataJackUIApiClient api, AuthService auth, CoverCache covers, SteamAppInfoCache appInfo, SteamAppListCache appList, ToastService toast, SettingsService settings, DownloadQueue queue, ManifestJobFactory jobs, SteamLibraryService library, SteamService steam)
	{
		this.api = api;
		this.auth = auth;
		this.covers = covers;
		this.appInfo = appInfo;
		this.appList = appList;
		this.toast = toast;
		this.settings = settings;
		this.queue = queue;
		this.jobs = jobs;
		this.library = library;
		this.steam = steam;
		InitPageSize(settings.FixesPageSize);
	}

	protected override void SavePageSizeSetting(int size)
	{
		settings.FixesPageSize = size;
	}

	protected override void OnPageSliced(IReadOnlyList<FixGameCardVm> slice)
	{
		foreach (FixGameCardVm item in slice)
		{
			_ = item.EnsureCoverAsync(covers, appInfo, appList);
		}
		Task.Run(delegate
		{
			foreach (FixGameCardVm card in slice)
			{
				long num = ResolveAppId(card);
				if (num > 0)
				{
					bool applied = jobs.HasAppliedFix(num, card.AppId);
					Dispatcher? dispatcher = Application.Current?.Dispatcher;
					if (dispatcher != null && !dispatcher.CheckAccess())
					{
						dispatcher.Invoke(() => card.IsApplied = applied);
					}
					else
					{
						card.IsApplied = applied;
					}
				}
			}
		});
	}

	protected virtual List<FixGameCardVm> FilterLoadedGames(List<FixGameCardVm> all)
	{
		return all;
	}

	protected virtual void PopulateTags()
	{
		Tags.Clear();
		Tags.Add(new TagPillVm(new DenuvoTag
		{
			Id = "bypass",
			Name = "Bypass",
			Slug = "bypass"
		}));
		Tags.Add(new TagPillVm(new DenuvoTag
		{
			Id = "online",
			Name = "Online Fix",
			Slug = "online"
		}));
	}

	public virtual async Task LoadAsync(bool force = false)
	{
		if (!force && _allGames.Count > 0)
		{
			return;
		}
		base.IsLoading = true;
		try
		{
			DenuvoListingsResponse? data = await api.GetDenuvoListingsAsync();
			if (data == null)
			{
				base.EmptyMessage = Strings.Fixes_Err_Load;
				return;
			}
			List<FixGameCardVm> all = data.Games.Select((DenuvoGameListing g) => new FixGameCardVm(g, covers, this)).ToList();
			_allGames = FilterLoadedGames(all);
			PopulateTags();
			HashSet<long> installedAppIds = ((!steam.IsValid) ? new HashSet<long>() : (await Task.Run(() => (from i in LuaInstaller.EnumerateInstalled(steam)
				select i.AppId).ToHashSet())));
			_installedAppIds = installedAppIds;
			OnPropertyChanged("MyGamesHint");
			ApplyFilter();
			if (_allGames.Count == 0)
			{
				base.EmptyMessage = Strings.Fixes_Empty_None;
			}
		}
		catch
		{
			base.EmptyMessage = Strings.Fixes_Err_Load;
		}
		finally
		{
			base.IsLoading = false;
			Loaded = true;
		}
	}

	[RelayCommand]
	private Task Refresh()
	{
		return RefreshWithCooldownAsync(async delegate
		{
			if (SearchText.Length > 0)
			{
				SearchText = "";
			}
			if (SelectedTagId != null)
			{
				SelectTag(SelectedTagId);
			}
			if (MyGamesOnly)
			{
				MyGamesOnly = false;
			}
			await LoadAsync(force: true);
			toast.Show(Strings.Fixes_Toast_Refreshed_Title, string.Format(Strings.Fixes_Toast_Refreshed_Body, _allGames.Count));
		});
	}

	[RelayCommand]
	private void SelectTag(string? tagId)
	{
		SelectedTagId = ((SelectedTagId == tagId) ? null : tagId);
		if (MyGamesOnly)
		{
			MyGamesOnly = false;
		}
		foreach (TagPillVm tag in Tags)
		{
			tag.IsSelected = tag.Id == SelectedTagId;
		}
		ApplyFilter();
	}

	protected void ApplyFilter()
	{
		string q = SearchText.Trim();
		IEnumerable<FixGameCardVm> shown = _allGames;
		string? tag = SelectedTagId;
		if (tag != null)
		{
			shown = shown.Where((FixGameCardVm g) => g.MatchesTag(tag));
		}
		if (MyGamesOnly)
		{
			shown = shown.Where((FixGameCardVm g) => long.TryParse(g.AppId, out var result) && _installedAppIds.Contains(result));
		}
		if (q.Length > 0)
		{
			shown = shown.Where((FixGameCardVm g) => g.Matches(q));
		}
		shown = ((!string.Equals(SelectedSort, "Z to A", StringComparison.OrdinalIgnoreCase)) ? shown.OrderBy<FixGameCardVm, string>((FixGameCardVm g) => g.Name, StringComparer.OrdinalIgnoreCase) : shown.OrderByDescending<FixGameCardVm, string>((FixGameCardVm g) => g.Name, StringComparer.OrdinalIgnoreCase));
		SetFiltered(shown);
	}

	public async Task OpenForAppIdAsync(long appId)
	{
		if (_allGames.Count == 0)
		{
			await LoadAsync();
		}
		FixGameCardVm? game = _allGames.FirstOrDefault((FixGameCardVm g) => g.AppId == appId.ToString());
		if (game != null)
		{
			SearchText = "";
			SelectedTagId = null;
			ApplyFilter();
			await OpenGame(game);
		}
	}

	[RelayCommand]
	private void CopyAppId(FixGameCardVm game)
	{
		if (!SteamService.CopyToClipboard(game.AppId))
		{
			toast.Show(Strings.Common_CopyAppId, Strings.Err_ClipboardBusy, error: true);
		}
	}

	public long ResolveAppId(FixGameCardVm card)
	{
		if (long.TryParse(card.AppId, out var numericId))
		{
			return numericId;
		}
		if (long.TryParse(card.DisplayAppId, out var displayId))
		{
			return displayId;
		}
		if (appList != null && !string.IsNullOrWhiteSpace(card.Name))
		{
			List<SteamSearchResult> matches = appList.Search(card.Name, 1);
			if (matches.Count > 0)
			{
				Dispatcher? dispatcher = Application.Current?.Dispatcher;
				if (dispatcher != null && !dispatcher.CheckAccess())
				{
					dispatcher.Invoke(() => card.DisplayAppId = matches[0].AppId.ToString());
				}
				else
				{
					card.DisplayAppId = matches[0].AppId.ToString();
				}
				return matches[0].AppId;
			}
		}
		return 0L;
	}

	public async Task ApplyCardFixAsync(FixGameCardVm card)
	{
		if (card.IsBusy)
		{
			return;
		}
		long appId = ResolveAppId(card);
		string? installDir = ((appId > 0) ? library.GetInstallDir(appId) : null);
		if (string.IsNullOrEmpty(installDir) || !Directory.Exists(installDir))
		{
			toast.Show(Strings.Fixes_Toast_GameNotFound, string.Format(Strings.Fixes_Toast_GameNotFound_Body, card.Name), error: true);
			return;
		}
		card.IsBusy = true;
		try
		{
			DenuvoFixesResponse? data = await api.GetDenuvoFixesAsync(card.AppId);
			if (appId > 0 && appId.ToString() != card.AppId)
			{
				DenuvoFixesResponse? steamData = await api.GetDenuvoFixesAsync(appId.ToString());
				List<DenuvoFix>? list = steamData?.Fixes;
				if (list != null && list.Count > 0)
				{
					if (data == null)
					{
						data = steamData;
					}
					foreach (DenuvoFix sf in steamData!.Fixes)
					{
						if (!data!.Fixes.Any((DenuvoFix f) => f.Id == sf.Id))
						{
							data.Fixes.Add(sf);
						}
					}
				}
			}
			if (data == null && card.TagIds.Any((string t) => t.Equals("bypass", StringComparison.OrdinalIgnoreCase)))
			{
				data = DataJackUIApiClient.CreateFallbackFixesResponse(card.AppId, card.Name);
			}
			string searchKey = ((appId > 0) ? appId.ToString() : card.AppId);
			if (!string.IsNullOrWhiteSpace(card.OnlineUrl))
			{
				DataJackUIApiClient.OnlineFixScrapeResult? scrape = await api.ScrapeOnlineFixArticleUrlAsync(searchKey, card.OnlineUrl, card.Name);
				if (scrape?.DirectFixUrl != null)
				{
					if (data == null)
					{
						data = new DenuvoFixesResponse
						{
							AppId = card.AppId,
							Name = card.Name,
							Fixes = new List<DenuvoFix>()
						};
					}
					data.Fixes.RemoveAll((DenuvoFix f) => f.Tags.Any((DenuvoTag t) => string.Equals(t.Id, "online", StringComparison.OrdinalIgnoreCase)));
					data.Fixes.Add(new DenuvoFix
					{
						Id = ((appId > 0) ? $"{appId}_ofme_0" : (card.AppId + "_ofme_0")),
						Title = scrape.Title,
						Description = scrape.VersionStr,
						Notes = scrape.Notes,
						FixFilename = scrape.FixFileName,
						Tags = new List<DenuvoTag>(1)
						{
							new DenuvoTag
							{
								Id = "online",
								Name = "Online Fix",
								Slug = "online"
							}
						}
					});
				}
			}
			DenuvoFix? chosenFix = data?.Fixes.FirstOrDefault((DenuvoFix f) => f.HasFix) ?? data?.Fixes.FirstOrDefault();
			if (chosenFix == null)
			{
				card.IsBusy = false;
				toast.Show(Strings.Fixes_Toast_DownloadFailed, "No compatible fix files found for this game.", error: true);
				return;
			}
			string fallbackName = chosenFix.FixFilename ?? (card.AppId + "_fix.zip");
			string fixTitle = chosenFix.Title ?? (card.Name + " Fix");
			DownloadJob job = jobs.CreateDenuvoJob(chosenFix.Id, "fix", fallbackName, appId, card.Name, fixTitle, delegate(DownloadItem item, JobResult? result)
			{
				card.IsBusy = false;
				if (result is null && item.Status == DownloadStatus.Failed)
				{
					toast.Show(Strings.Fixes_Toast_DownloadFailed, item.Message ?? Strings.Fixes_Toast_DownloadFailed_Body, error: true);
				}
				else if (result is not null && result.Ok)
				{
					card.IsApplied = true;
				}
			});
			queue.Enqueue(job);
		}
		catch (Exception ex)
		{
			card.IsBusy = false;
			toast.Show(Strings.Fixes_Toast_DownloadFailed, ex.Message, error: true);
		}
	}

	public async Task RevertCardFixAsync(FixGameCardVm card)
	{
		if (card.IsBusy)
		{
			return;
		}
		long appId = ResolveAppId(card);
		if (appId == 0L || !(await UiMessageBox.ShowConfirmAsync(string.Format(Strings.Fixes_Revert_Confirm_Title, card.Name), string.Format(Strings.Fixes_Revert_Confirm_Body, card.Name), Strings.Fixes_Revert, Strings.Fixes_Revert_Cancel)))
		{
			return;
		}
		card.IsBusy = true;
		try
		{
			if ((await Task.Run(() => jobs.RevertGameFix(appId, card.AppId, card.Name))).Ok)
			{
				card.IsApplied = false;
			}
		}
		finally
		{
			card.IsBusy = false;
		}
	}

	[RelayCommand]
	private void ShowInFolder(FixGameCardVm game)
	{
		if (!SteamService.ShowInExplorer(long.TryParse(game.AppId, out var appId) ? library.GetInstallDir(appId) : null))
		{
			toast.Show(Strings.Fixes_Toast_GameNotFound, string.Format(Strings.Fixes_Toast_GameNotFound_Body, game.Name), error: true);
		}
	}

	private static void ClearCursor()
	{
		(Application.Current?.Dispatcher)?.Invoke(delegate
		{
			Mouse.Capture(null);
			Mouse.OverrideCursor = null;
		});
	}

	[RelayCommand]
	private async Task OpenGame(FixGameCardVm game)
	{
		ClearCursor();
		SelectedGame = game;
		_ = game.EnsureCoverAsync(covers, appInfo, appList);
		long realAppId = 0L;
		if (long.TryParse(game.AppId, out var parsedId))
		{
			realAppId = parsedId;
		}
		else if (appList != null && !string.IsNullOrWhiteSpace(game.Name))
		{
			List<SteamSearchResult> matches = appList.Search(game.Name, 1);
			if (matches.Count > 0)
			{
				realAppId = matches[0].AppId;
				game.DisplayAppId = realAppId.ToString();
			}
		}
		if (game.HasPlaceholderName && realAppId > 0)
		{
			try
			{
				SteamAppInfo? info = await appInfo.ResolveAsync(realAppId);
				if (!string.IsNullOrWhiteSpace(info?.Name))
				{
					game.Name = info.Name;
					appList?.AddOrUpdate(realAppId, info.Name);
				}
			}
			catch
			{
			}
		}
		Fixes.Clear();
		_allFixes = new List<FixItemVm>();
		FixTags.Clear();
		SelectedFixTagId = null;
		IsLoadingFixes = true;
		try
		{
			int num = 0;
			try
			{
				DenuvoFixesResponse? data = await api.GetDenuvoFixesAsync(game.AppId);
				if (realAppId > 0 && realAppId.ToString() != game.AppId)
				{
					DenuvoFixesResponse? steamData = await api.GetDenuvoFixesAsync(realAppId.ToString());
					List<DenuvoFix>? list = steamData?.Fixes;
					if (list != null && list.Count > 0)
					{
						if (data == null)
						{
							data = steamData;
						}
						foreach (DenuvoFix sf in steamData!.Fixes)
						{
							if (!data!.Fixes.Any((DenuvoFix f) => f.Id == sf.Id))
							{
								data.Fixes.Add(sf);
							}
						}
					}
				}
				if (data == null && game.TagIds.Any((string t) => t.Equals("bypass", StringComparison.OrdinalIgnoreCase)))
				{
					data = DataJackUIApiClient.CreateFallbackFixesResponse(game.AppId, game.Name);
				}
				if (data == null)
				{
					data = new DenuvoFixesResponse
					{
						AppId = game.AppId,
						Name = game.Name,
						HeaderImage = game.HeaderImage,
						Fixes = new List<DenuvoFix>()
					};
				}
				if (data.Name.StartsWith("App ", StringComparison.OrdinalIgnoreCase) && !game.HasPlaceholderName)
				{
					data.Name = game.Name;
				}
				foreach (DenuvoFix fix in data.Fixes)
				{
					if (!string.IsNullOrWhiteSpace(fix.DownloadUrl) && fix.DownloadUrl.Contains("hosters.online-fix.me"))
					{
						api.CacheOnlineFixHosterUrl(fix.Id, fix.DownloadUrl, fix.FixFilename);
						api.CacheOnlineFixHosterUrl(game.AppId, fix.DownloadUrl, fix.FixFilename);
						if (realAppId > 0)
						{
							api.CacheOnlineFixHosterUrl(realAppId.ToString(), fix.DownloadUrl, fix.FixFilename);
						}
					}
				}
				try
				{
					string searchKey = ((realAppId > 0) ? realAppId.ToString() : game.AppId);
					if (!string.IsNullOrWhiteSpace(game.Name))
					{
						DataJackUIApiClient.OnlineFixScrapeResult? onlineFixScrapeResult = (string.IsNullOrWhiteSpace(game.OnlineUrl) ? (await api.ScrapeOnlineFixForGameAsync(searchKey, game.Name)) : (await api.ScrapeOnlineFixArticleUrlAsync(searchKey, game.OnlineUrl, game.Name)));
						DataJackUIApiClient.OnlineFixScrapeResult? of = onlineFixScrapeResult;
						if (of?.DirectFixUrl != null)
						{
							data.Fixes.RemoveAll((DenuvoFix f) => f.Tags.Any((DenuvoTag t) => string.Equals(t.Id, "online", StringComparison.OrdinalIgnoreCase)));
							DenuvoFix newFix = new DenuvoFix
							{
								Id = ((realAppId > 0) ? $"{realAppId}_ofme_0" : (game.AppId + "_ofme_0")),
								Title = of.Title,
								Description = of.VersionStr,
								Notes = of.Notes,
								FixFilename = of.FixFileName,
								Tags = new List<DenuvoTag>(1)
								{
									new DenuvoTag
									{
										Id = "online",
										Name = "Online Fix",
										Slug = "online"
									}
								}
							};
							data.Fixes.Add(newFix);
							api.CacheOnlineFixScrape(newFix.Id, of);
							api.CacheOnlineFixScrape(game.AppId, of);
							if (realAppId > 0)
							{
								api.CacheOnlineFixScrape(realAppId.ToString(), of);
							}
						}
					}
				}
				catch
				{
				}
				await ProcessGameDataAsync(game, data);
			}
			catch
			{
				num = 1;
			}
			if (num == 1)
			{
				DenuvoFixesResponse fallback = (game.TagIds.Any((string t) => t.Equals("bypass", StringComparison.OrdinalIgnoreCase)) ? DataJackUIApiClient.CreateFallbackFixesResponse(game.AppId, game.Name) : new DenuvoFixesResponse
				{
					AppId = game.AppId,
					Name = game.Name,
					HeaderImage = game.HeaderImage,
					Fixes = new List<DenuvoFix>()
				});
				await ProcessGameDataAsync(game, fallback);
			}
		}
		finally
		{
			IsLoadingFixes = false;
			ClearCursor();
		}
	}

	private async Task ProcessGameDataAsync(FixGameCardVm game, DenuvoFixesResponse data)
	{
		_allFixes = data.Fixes.Select((DenuvoFix f2) => new FixItemVm(f2)).ToList();
		long gameAppId = 0L;
		if (!long.TryParse(game.AppId, out gameAppId))
		{
			long.TryParse(game.DisplayAppId, out gameAppId);
		}
		string? text = ((gameAppId <= 0) ? null : (await Task.Run(() => library.GetInstallDir(gameAppId))));
		string? installDir = text;
		foreach (FixItemVm f in _allFixes)
		{
			f.GameInstalled = installDir != null;
			f.IsApplied = installDir != null && File.Exists(ManifestJobFactory.GetFixRecordPath(installDir, f.Id));
		}
		List<DenuvoTag> distinct = (from g in _allFixes.SelectMany((FixItemVm fixItemVm) => fixItemVm.Tags).GroupBy<DenuvoTag, string>((DenuvoTag denuvoTag) => denuvoTag.Id, StringComparer.OrdinalIgnoreCase)
			select g.First() into denuvoTag
			orderby denuvoTag.Name
			select denuvoTag).ToList();
		if (distinct.Count > 1)
		{
			foreach (DenuvoTag t in distinct)
			{
				FixTags.Add(new TagPillVm(t));
			}
		}
		if (!string.IsNullOrWhiteSpace(SelectedTagId) && _allFixes.Any((FixItemVm fixItemVm) => fixItemVm.Tags.Any((DenuvoTag denuvoTag) => string.Equals(denuvoTag.Id, SelectedTagId, StringComparison.OrdinalIgnoreCase) || string.Equals(denuvoTag.Slug, SelectedTagId, StringComparison.OrdinalIgnoreCase) || (denuvoTag.Id != null && denuvoTag.Id.Contains(SelectedTagId, StringComparison.OrdinalIgnoreCase)))))
		{
			SelectedFixTagId = SelectedTagId;
			foreach (TagPillVm pill in FixTags)
			{
				pill.IsSelected = string.Equals(pill.Id, SelectedFixTagId, StringComparison.OrdinalIgnoreCase) || (pill.Id != null && pill.Id.Contains(SelectedFixTagId, StringComparison.OrdinalIgnoreCase));
			}
		}
		else
		{
			SelectedFixTagId = null;
		}
		OnPropertyChanged("HasFixTags");
		ApplyFixFilter();
	}

	[RelayCommand]
	private void SelectFixTag(string? tagId)
	{
		SelectedFixTagId = (string.Equals(SelectedFixTagId, tagId, StringComparison.OrdinalIgnoreCase) ? null : tagId);
		foreach (TagPillVm fixTag in FixTags)
		{
			fixTag.IsSelected = string.Equals(fixTag.Id, SelectedFixTagId, StringComparison.OrdinalIgnoreCase);
		}
		ApplyFixFilter();
	}

	private void ApplyFixFilter()
	{
		IEnumerable<FixItemVm> shown = _allFixes;
		string? tag = SelectedFixTagId;
		if (tag != null)
		{
			shown = shown.Where((FixItemVm fixItemVm) => fixItemVm.Tags.Any((DenuvoTag t) => string.Equals(t.Id, tag, StringComparison.OrdinalIgnoreCase) || string.Equals(t.Slug, tag, StringComparison.OrdinalIgnoreCase) || (t.Id != null && t.Id.Contains(tag, StringComparison.OrdinalIgnoreCase))));
		}
		Fixes.Clear();
		foreach (FixItemVm f in shown)
		{
			Fixes.Add(f);
		}
	}

	[RelayCommand]
	private void CloseDetail()
	{
		ClearCursor();
		SelectedGame = null;
	}

	[RelayCommand]
	private Task DownloadManifest(FixItemVm fix)
	{
		return RunDownload(fix, "manifest");
	}

	[RelayCommand]
	private Task DownloadFix(FixItemVm fix)
	{
		return RunDownload(fix, "fix");
	}

	[RelayCommand]
	private void RevertFix(FixItemVm fix)
	{
		FixGameCardVm? game = SelectedGame;
		if (game != null)
		{
			_pendingRevert = (fix, game);
			ConfirmRevertTitle = string.Format(Strings.Fixes_Revert_Confirm_Title, game.Name);
			ConfirmRevertBody = string.Format(Strings.Fixes_Revert_Confirm_Body, game.Name);
			IsConfirmingRevert = true;
		}
	}

	[RelayCommand]
	private void CancelRevertConfirm()
	{
		IsConfirmingRevert = false;
		_pendingRevert = null;
	}

	[RelayCommand]
	private async Task ConfirmRevert()
	{
		IsConfirmingRevert = false;
		(FixItemVm, FixGameCardVm)? pending = _pendingRevert;
		_pendingRevert = null;
		if (pending.HasValue)
		{
			var (fix, game) = pending.GetValueOrDefault();
			if (long.TryParse(game.AppId, out var appId) && (await Task.Run(() => jobs.RevertDenuvoFix(appId, fix.Id, game.Name))).Ok)
			{
				fix.IsApplied = false;
			}
		}
	}

	private async Task RunDownload(FixItemVm fix, string slot)
	{
		if (await PromptSignInIfGuestAsync(Strings.Fixes_SignIn))
		{
			return;
		}
		FixGameCardVm? game = SelectedGame;
		if (game != null)
		{
			long.TryParse(game.AppId, out var appId);
			if (appId == 0L && long.TryParse(game.DisplayAppId, out var displayId))
			{
				appId = displayId;
			}
			EnqueueDownloadJob(fix, slot, game, appId);
		}
	}

	private void EnqueueDownloadJob(FixItemVm fix, string slot, FixGameCardVm game, long appId)
	{
		string fallback = ((slot == "manifest") ? (fix.ManifestFilename ?? (game.AppId + ".zip")) : (fix.FixFilename ?? (game.AppId + "_fix.zip")));
		DownloadJob job = jobs.CreateDenuvoJob(fix.Id, slot, fallback, appId, game.Name, fix.Title, delegate(DownloadItem downloadItem, JobResult? result)
		{
			if (result is null && downloadItem.Status == DownloadStatus.Failed)
			{
				toast.Show(Strings.Fixes_Toast_DownloadFailed, downloadItem.Message ?? Strings.Fixes_Toast_DownloadFailed_Body, error: true);
			}
			else if (slot == "fix" && result is not null && result.Ok)
			{
				fix.IsApplied = true;
			}
		});
		DownloadItem item = queue.Enqueue(job);
		if (slot == "manifest")
		{
			fix.ManifestItem = item;
		}
		else
		{
			fix.FixItem = item;
		}
	}

	private async Task<bool> PromptSignInIfGuestAsync(string message)
	{
		if (!auth.IsGuest)
		{
			return false;
		}
		toast.Show(Strings.Fixes_SignInRequired, message);
		if (RequestSignIn != null)
		{
			await RequestSignIn();
		}
		return true;
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSearchTextChanged(string value)
	{
		ApplyFilter();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedSortChanged(string value)
	{
		ApplyFilter();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnMyGamesOnlyChanged(bool value)
	{
		if (value)
		{
			SelectedTagId = null;
			foreach (TagPillVm tag in Tags)
			{
				tag.IsSelected = false;
			}
		}
		ApplyFilter();
	}
}
