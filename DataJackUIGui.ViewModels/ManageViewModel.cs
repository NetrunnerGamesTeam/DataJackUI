using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;
using Wpf.Ui.Controls;

namespace DataJackUIGui.ViewModels;

public class ManageViewModel : PagedListViewModel<LuaTileViewModel>
{
	private readonly SteamService _steam;

	private readonly SteamAppListCache _appList;

	private readonly SteamAppInfoCache _appInfo;

	private readonly CoverCache _covers;

	private readonly ToastService _toast;

	private readonly SettingsService _settings;

	private readonly SteamlessService _steamless;

	private List<LuaTileViewModel> _all = new List<LuaTileViewModel>();

	private CancellationTokenSource? _prefetchCts;

	[ObservableProperty]
	private string _searchText = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsInstalledTabSelected")]
	[NotifyPropertyChangedFor("IsCloudTabSelected")]
	private int _libraryViewMode;

	[ObservableProperty]
	private bool _isFilterPanelOpen;

	public const string AnyOption = "Any";

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasActiveFilters")]
	private string _selectedType = "Any";

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasActiveFilters")]
	private string _selectedGenre = "Any";

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasActiveFilters")]
	private string _selectedYear = "Any";

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasActiveFilters")]
	private string _selectedPrice = "Any";

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasActiveFilters")]
	private string _selectedContent = "Any";

	[ObservableProperty]
	private string _selectedSort = "Recently added";

	[ObservableProperty]
	[NotifyPropertyChangedFor("FilterPendingText")]
	private int _pendingDetailsCount;

	[ObservableProperty]
	private bool _hasPendingDetails;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsDetailOpen")]
	private LuaTileViewModel? _selectedTile;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsSelecting")]
	[NotifyPropertyChangedFor("SelectionLabel")]
	private int _selectedCount;

	private readonly AuthService _auth;

	private readonly SteamLibraryService _library;

	private readonly IceBreakerIpcClient _ipc;

	private readonly SteamCefClient _cef;

	[ObservableProperty]
	private AppOverview? _overview;

	[ObservableProperty]
	[NotifyPropertyChangedFor("NotBusy")]
	private bool _isBusy;

	[ObservableProperty]
	private double _progress;

	[ObservableProperty]
	private bool _isProgressIndeterminate;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<string>? setViewModeCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<LuaTileViewModel>? openDetailCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? closeDetailCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<LuaTileViewModel>? manageBuildCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<LuaTileViewModel>? editLaunchOptionsCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<LuaTileViewModel>? fixZeroByteCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<LuaTileViewModel>? openStorePageCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<LuaTileViewModel>? openInSteamCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<LuaTileViewModel>? revealFileCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<LuaTileViewModel>? openGameFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<LuaTileViewModel>? copyAppIdCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<LuaTileViewModel>? updateCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<LuaTileViewModel?>? removeDrmCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<LuaTileViewModel>? deleteCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? clearSelectionCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? deleteSelectedCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? refreshCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<LuaTileViewModel>? installCloudGameCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? clearFiltersCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? toggleFilterPanelCommand;

	public Action<long>? NavigateToAdd { get; set; }

	public Action<long>? NavigateToBuilds { get; set; }

	public bool IsInstalledTabSelected => LibraryViewMode == 0;

	public bool IsCloudTabSelected => LibraryViewMode == 1;

	public ObservableCollection<string> TypeOptions { get; } = new ObservableCollection<string> { "Any" };

	public ObservableCollection<string> GenreOptions { get; } = new ObservableCollection<string> { "Any" };

	public ObservableCollection<string> YearOptions { get; } = new ObservableCollection<string> { "Any" };

	public ObservableCollection<string> PriceOptions { get; } = new ObservableCollection<string> { "Any", "Free", "Paid" };

	public ObservableCollection<string> ContentOptions { get; } = new ObservableCollection<string> { "Any", "Hide adult", "Adult only" };

	public ObservableCollection<string> SortOptions { get; } = new ObservableCollection<string> { "Recently added", "Name (A–Z)", "Release date (newest)", "Metacritic", "Most reviewed" };

	public bool HasActiveFilters
	{
		get
		{
			if (!(SelectedType != "Any") && !(SelectedGenre != "Any") && !(SelectedYear != "Any") && !(SelectedPrice != "Any"))
			{
				return SelectedContent != "Any";
			}
			return true;
		}
	}

	public string FilterPendingText => string.Format(Strings.Manage_FetchingDetails, PendingDetailsCount);

	public bool IsDetailOpen => SelectedTile != null;

	public bool IsSelecting => SelectedCount > 0;

	public string SelectionLabel => string.Format(Strings.Manage_SelectionLabel, SelectedCount);

	public Action<long, string>? OpenLaunchOptions { get; set; }

	public bool NotBusy => !IsBusy;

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
	public int LibraryViewMode
	{
		get
		{
			return _libraryViewMode;
		}
		set
		{
			if (!EqualityComparer<int>.Default.Equals(_libraryViewMode, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.LibraryViewMode);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsInstalledTabSelected);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsCloudTabSelected);
				_libraryViewMode = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.LibraryViewMode);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsInstalledTabSelected);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsCloudTabSelected);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsFilterPanelOpen
	{
		get
		{
			return _isFilterPanelOpen;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isFilterPanelOpen, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsFilterPanelOpen);
				_isFilterPanelOpen = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsFilterPanelOpen);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SelectedType
	{
		get
		{
			return _selectedType;
		}
		[MemberNotNull("_selectedType")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_selectedType, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedType);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasActiveFilters);
				_selectedType = value;
				OnSelectedTypeChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedType);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasActiveFilters);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SelectedGenre
	{
		get
		{
			return _selectedGenre;
		}
		[MemberNotNull("_selectedGenre")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_selectedGenre, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedGenre);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasActiveFilters);
				_selectedGenre = value;
				OnSelectedGenreChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedGenre);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasActiveFilters);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SelectedYear
	{
		get
		{
			return _selectedYear;
		}
		[MemberNotNull("_selectedYear")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_selectedYear, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedYear);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasActiveFilters);
				_selectedYear = value;
				OnSelectedYearChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedYear);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasActiveFilters);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SelectedPrice
	{
		get
		{
			return _selectedPrice;
		}
		[MemberNotNull("_selectedPrice")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_selectedPrice, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedPrice);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasActiveFilters);
				_selectedPrice = value;
				OnSelectedPriceChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedPrice);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasActiveFilters);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string SelectedContent
	{
		get
		{
			return _selectedContent;
		}
		[MemberNotNull("_selectedContent")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_selectedContent, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedContent);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasActiveFilters);
				_selectedContent = value;
				OnSelectedContentChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedContent);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasActiveFilters);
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
	public int PendingDetailsCount
	{
		get
		{
			return _pendingDetailsCount;
		}
		set
		{
			if (!EqualityComparer<int>.Default.Equals(_pendingDetailsCount, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PendingDetailsCount);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.FilterPendingText);
				_pendingDetailsCount = value;
				OnPendingDetailsCountChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PendingDetailsCount);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.FilterPendingText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool HasPendingDetails
	{
		get
		{
			return _hasPendingDetails;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_hasPendingDetails, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasPendingDetails);
				_hasPendingDetails = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasPendingDetails);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public LuaTileViewModel? SelectedTile
	{
		get
		{
			return _selectedTile;
		}
		set
		{
			if (!EqualityComparer<LuaTileViewModel>.Default.Equals(_selectedTile, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedTile);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsDetailOpen);
				_selectedTile = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedTile);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsDetailOpen);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public int SelectedCount
	{
		get
		{
			return _selectedCount;
		}
		set
		{
			if (!EqualityComparer<int>.Default.Equals(_selectedCount, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedCount);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsSelecting);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectionLabel);
				_selectedCount = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedCount);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsSelecting);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectionLabel);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public AppOverview? Overview
	{
		get
		{
			return _overview;
		}
		set
		{
			if (!EqualityComparer<AppOverview>.Default.Equals(_overview, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Overview);
				_overview = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Overview);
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
				_isBusy = value;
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

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<string> SetViewModeCommand => setViewModeCommand ?? (setViewModeCommand = new RelayCommand<string>(SetViewMode!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<LuaTileViewModel> OpenDetailCommand => openDetailCommand ?? (openDetailCommand = new AsyncRelayCommand<LuaTileViewModel>(OpenDetailAsync!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CloseDetailCommand => closeDetailCommand ?? (closeDetailCommand = new RelayCommand(CloseDetail));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<LuaTileViewModel> ManageBuildCommand => manageBuildCommand ?? (manageBuildCommand = new RelayCommand<LuaTileViewModel>(ManageBuild!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<LuaTileViewModel> EditLaunchOptionsCommand => editLaunchOptionsCommand ?? (editLaunchOptionsCommand = new RelayCommand<LuaTileViewModel>(EditLaunchOptions!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<LuaTileViewModel> FixZeroByteCommand => fixZeroByteCommand ?? (fixZeroByteCommand = new AsyncRelayCommand<LuaTileViewModel>(FixZeroByte!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<LuaTileViewModel> OpenStorePageCommand => openStorePageCommand ?? (openStorePageCommand = new RelayCommand<LuaTileViewModel>(OpenStorePage!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<LuaTileViewModel> OpenInSteamCommand => openInSteamCommand ?? (openInSteamCommand = new RelayCommand<LuaTileViewModel>(OpenInSteam!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<LuaTileViewModel> RevealFileCommand => revealFileCommand ?? (revealFileCommand = new RelayCommand<LuaTileViewModel>(RevealFile!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<LuaTileViewModel> OpenGameFolderCommand => openGameFolderCommand ?? (openGameFolderCommand = new RelayCommand<LuaTileViewModel>(OpenGameFolder!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<LuaTileViewModel> CopyAppIdCommand => copyAppIdCommand ?? (copyAppIdCommand = new RelayCommand<LuaTileViewModel>(CopyAppId!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<LuaTileViewModel> UpdateCommand => updateCommand ?? (updateCommand = new RelayCommand<LuaTileViewModel>(Update!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<LuaTileViewModel?> RemoveDrmCommand => removeDrmCommand ?? (removeDrmCommand = new AsyncRelayCommand<LuaTileViewModel?>(RemoveDrm));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<LuaTileViewModel> DeleteCommand => deleteCommand ?? (deleteCommand = new AsyncRelayCommand<LuaTileViewModel>(Delete!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ClearSelectionCommand => clearSelectionCommand ?? (clearSelectionCommand = new RelayCommand(ClearSelection));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand DeleteSelectedCommand => deleteSelectedCommand ?? (deleteSelectedCommand = new AsyncRelayCommand(DeleteSelected));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand RefreshCommand => refreshCommand ?? (refreshCommand = new AsyncRelayCommand(Refresh));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<LuaTileViewModel> InstallCloudGameCommand => installCloudGameCommand ?? (installCloudGameCommand = new RelayCommand<LuaTileViewModel>(InstallCloudGame!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ClearFiltersCommand => clearFiltersCommand ?? (clearFiltersCommand = new RelayCommand(ClearFilters));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ToggleFilterPanelCommand => toggleFilterPanelCommand ?? (toggleFilterPanelCommand = new RelayCommand(ToggleFilterPanel));

	[RelayCommand]
	public void SetViewMode(string mode)
	{
		int target = ((mode == "1" || mode.Equals("Cloud", StringComparison.OrdinalIgnoreCase)) ? 1 : 0);
		if (LibraryViewMode != target)
		{
			LibraryViewMode = target;
			ApplyFilter();
		}
	}

	protected override void SavePageSizeSetting(int size)
	{
		_settings.ManagePageSize = size;
	}

	public ManageViewModel(SteamService steam, SteamAppListCache appList, SteamAppInfoCache appInfo, CoverCache covers, ToastService toast, SettingsService settings, SteamlessService steamless, AuthService auth, SteamLibraryService library, IceBreakerIpcClient ipc, SteamCefClient cef)
	{
		_steam = steam;
		_appList = appList;
		_appInfo = appInfo;
		_covers = covers;
		_toast = toast;
		_settings = settings;
		_steamless = steamless;
		_auth = auth;
		_library = library;
		_ipc = ipc;
		_cef = cef;
		InitPageSize(settings.ManagePageSize);
	}

	public void ResolveTile(LuaTileViewModel tile)
	{
		_ = tile.EnsureResolvedAsync(_appInfo, _covers);
	}

	public async Task OpenDetailForAppIdAsync(long appId)
	{
		LuaTileViewModel? tile = _all.FirstOrDefault((LuaTileViewModel t) => t.AppId == appId);
		if (tile == null)
		{
			await LoadAsync();
			tile = _all.FirstOrDefault((LuaTileViewModel t) => t.AppId == appId);
		}
		if (tile != null)
		{
			await OpenDetailAsync(tile);
		}
		else
		{
			_toast.Show(Strings.Manage_Toast_NotFound_Title, Strings.Manage_Toast_NotFound_Body, error: true);
		}
	}

	[RelayCommand]
	private async Task OpenDetailAsync(LuaTileViewModel tile)
	{
		SelectedTile = tile;
		Overview = _appInfo.GetOverview(tile.AppId);
		await tile.EnsureResolvedAsync(_appInfo, _covers);
		bool flag = Overview is null;
		if (flag)
		{
			flag = await _appInfo.EnsureFullDetailsAsync(tile.AppId);
		}
		if (flag && SelectedTile == tile)
		{
			Overview = _appInfo.GetOverview(tile.AppId);
		}
	}

	[RelayCommand]
	private void CloseDetail()
	{
		SelectedTile = null;
		Overview = null;
	}

	[RelayCommand]
	private void ManageBuild(LuaTileViewModel tile)
	{
		NavigateToBuilds?.Invoke(tile.AppId);
	}

	[RelayCommand]
	private void EditLaunchOptions(LuaTileViewModel tile)
	{
		OpenLaunchOptions?.Invoke(tile.AppId, tile.Name);
	}

	[RelayCommand]
	private async Task FixZeroByte(LuaTileViewModel tile)
	{
		if (tile != null && await UiMessageBox.ShowConfirmAsync("Fix 0B Download & Re-fetch Metadata", $"This will restart Steam and purge cached appinfo/packageinfo metadata for \"{tile.Name}\" (App ID {tile.AppId}) so Valve re-sends full depot sizes. Continue?", "Fix & Restart Steam") && !_steam.ClearAppCacheAndRestart(tile.AppId))
		{
			_toast.Show(Strings.Manage_RestartSteam_Title, Strings.Manage_RestartSteam_Failed, error: true);
		}
	}

	[RelayCommand]
	private static void OpenStorePage(LuaTileViewModel tile)
	{
		SteamService.OpenUrl($"steam://store/{tile.AppId}");
	}

	[RelayCommand]
	private static void OpenInSteam(LuaTileViewModel tile)
	{
		SteamService.OpenUrl($"steam://nav/games/details/{tile.AppId}");
	}

	[RelayCommand]
	private static void RevealFile(LuaTileViewModel tile)
	{
		SteamService.RevealInExplorer(tile.FilePath);
	}

	[RelayCommand]
	private void OpenGameFolder(LuaTileViewModel tile)
	{
		string? dir = _library.GetInstallDir(tile.AppId);
		if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
		{
			Process.Start(new ProcessStartInfo(dir)
			{
				UseShellExecute = true
			});
		}
		else
		{
			_toast.Show(tile.Name, "Game folder not found on disk (game may not be installed yet).", error: true);
		}
	}

	[RelayCommand]
	private void CopyAppId(LuaTileViewModel tile)
	{
		if (!SteamService.CopyToClipboard(tile.AppId.ToString()))
		{
			_toast.Show(Strings.Common_CopyAppId, Strings.Err_ClipboardBusy, error: true);
		}
	}

	[RelayCommand]
	private void Update(LuaTileViewModel tile)
	{
		NavigateToAdd?.Invoke(tile.AppId);
	}

	[RelayCommand]
	private async Task RemoveDrm(LuaTileViewModel? tile)
	{
		if (tile == null || IsBusy || !(await UiMessageBox.ShowConfirmAsync(Strings.Manage_Steamless_Confirm_Title, Strings.Manage_Steamless_Confirm_Body)))
		{
			return;
		}
		IsBusy = true;
		IsProgressIndeterminate = true;
		Progress = 0.0;
		Progress<double?> prog = new Progress<double?>(delegate(double? p)
		{
			IsProgressIndeterminate = !p.HasValue;
			if (p.HasValue)
			{
				Progress = p.Value * 100.0;
			}
		});
		try
		{
			SteamlessResult result = await _steamless.PatchGameAsync(tile.AppId, prog);
			if (result.Failed)
			{
				string? error = result.Error;
				string text = ((error == "no-install") ? Strings.Manage_Steamless_NoInstall : ((!(error == "no-exe")) ? string.Format(Strings.Manage_Steamless_Failed, "") : Strings.Manage_Steamless_NoInstall));
				string msg = text;
				_toast.Show(Strings.Manage_Action_RemoveDrm, msg, error: true);
			}
			else
			{
				_toast.Show(Strings.Manage_Action_RemoveDrm, string.Format(Strings.Manage_Toast_Steamless_Done, result.Patched, result.Unchanged));
			}
		}
		catch (Exception ex)
		{
			_toast.Show(Strings.Manage_Action_RemoveDrm, string.Format(Strings.Manage_Steamless_Failed, ex.Message), error: true);
		}
		finally
		{
			IsBusy = false;
			IsProgressIndeterminate = false;
		}
	}

	[RelayCommand]
	private async Task Delete(LuaTileViewModel tile)
	{
		string? installDir = _library.GetInstallDir(tile.AppId);
		bool num = installDir != null && Directory.Exists(installDir);
		bool deleteGameFiles = false;
		if (num)
		{
			Wpf.Ui.Controls.MessageBoxResult choice = await UiMessageBox.ShowThreeOptionAsync(Strings.Manage_Delete_Title, string.Format(Strings.Manage_Delete_WithFiles_Body, tile.Name, tile.AppId, installDir), Strings.Manage_Delete_Action_UninstallAll, Strings.Manage_Delete_Action_KeepFiles);
			if (choice == Wpf.Ui.Controls.MessageBoxResult.None)
			{
				return;
			}
			deleteGameFiles = choice == Wpf.Ui.Controls.MessageBoxResult.Primary;
		}
		await CleanUpGameArtifactsAsync(tile.AppId, tile.FilePath, deleteGameFiles ? installDir : null);
		if (!(await TryDeleteFileAsync(tile.FilePath, tile.Name)))
		{
			return;
		}
		RemoveTile(tile);
		_ = Task.Run(async delegate
		{
			_ = 3;
			try
			{
				await _ipc.LockAppAsync((uint)tile.AppId);
				await _ipc.ReloadManifestsAsync();
				bool flag = _cef != null;
				if (flag)
				{
					flag = await _cef!.IsCefDebuggingAvailableAsync();
				}
				if (flag)
				{
					await _cef!.ReloadSteamUiAsync();
				}
			}
			catch
			{
			}
		});
	}

	private void RecountSelection()
	{
		SelectedCount = _all.Count((LuaTileViewModel t) => t.IsSelected);
	}

	[RelayCommand]
	private void ClearSelection()
	{
		foreach (LuaTileViewModel item in _all.Where((LuaTileViewModel t) => t.IsSelected))
		{
			item.IsSelected = false;
		}
		SelectedCount = 0;
	}

	[RelayCommand]
	private async Task DeleteSelected()
	{
		List<LuaTileViewModel> targets = _all.Where((LuaTileViewModel luaTileViewModel) => luaTileViewModel.IsSelected).ToList();
		if (targets.Count == 0 || !(await UiMessageBox.ShowConfirmAsync(Strings.Manage_DeleteMany_Title, string.Format(Strings.Manage_DeleteMany_Body, targets.Count))))
		{
			return;
		}
		int failed = 0;
		foreach (LuaTileViewModel t in targets)
		{
			await CleanUpGameArtifactsAsync(t.AppId, t.FilePath, null);
			if (await TryDeleteFileAsync(t.FilePath, t.Name, silent: true))
			{
				t.SelectionChanged = null;
				_all.Remove(t);
				if (SelectedTile == t)
				{
					CloseDetail();
				}
			}
			else
			{
				failed++;
			}
		}
		ApplyFilter();
		SelectedCount = _all.Count((LuaTileViewModel luaTileViewModel) => luaTileViewModel.IsSelected);
		_ = Task.Run(async delegate
		{
			_ = 3;
			try
			{
				foreach (LuaTileViewModel t2 in targets)
				{
					try
					{
						await _ipc.LockAppAsync((uint)t2.AppId);
					}
					catch
					{
					}
				}
				await _ipc.ReloadManifestsAsync();
				bool flag = _cef != null;
				if (flag)
				{
					flag = await _cef!.IsCefDebuggingAvailableAsync();
				}
				if (flag)
				{
					await _cef!.ReloadSteamUiAsync();
				}
			}
			catch
			{
			}
		});
		if (failed > 0)
		{
			await UiMessageBox.ShowConfirmAsync(Strings.Manage_RemoveFailed_Title, string.Format(Strings.Manage_RemoveFailed_Count, failed), "OK", "");
		}
	}

	private async Task CleanUpGameArtifactsAsync(long appId, string luaPath, string? installDir)
	{
		await Task.Run(delegate
		{
			if (installDir != null && Directory.Exists(installDir))
			{
				try
				{
					Directory.Delete(installDir, recursive: true);
				}
				catch
				{
				}
			}
			foreach (string current in _library.GetAllLibraryRoots())
			{
				string path = Path.Combine(current, "steamapps", $"appmanifest_{appId}.acf");
				if (File.Exists(path))
				{
					try
					{
						File.Delete(path);
					}
					catch
					{
					}
				}
				string path2 = Path.Combine(current, "steamapps", "downloading", appId.ToString());
				if (Directory.Exists(path2))
				{
					try
					{
						Directory.Delete(path2, recursive: true);
					}
					catch
					{
					}
				}
				string path3 = Path.Combine(current, "steamapps", "temp", appId.ToString());
				if (Directory.Exists(path3))
				{
					try
					{
						Directory.Delete(path3, recursive: true);
					}
					catch
					{
					}
				}
				string path4 = Path.Combine(current, "steamapps", "shadercache", appId.ToString());
				if (Directory.Exists(path4))
				{
					try
					{
						Directory.Delete(path4, recursive: true);
					}
					catch
					{
					}
				}
				if (installDir != null && Directory.Exists(installDir))
				{
					string value = Path.Combine(current, "steamapps", "common");
					if (installDir.StartsWith(value, StringComparison.OrdinalIgnoreCase))
					{
						try
						{
							Directory.Delete(installDir, recursive: true);
						}
						catch
						{
						}
					}
				}
			}
			try
			{
				string? directoryName = Path.GetDirectoryName(luaPath);
				if (!string.IsNullOrEmpty(directoryName) && Directory.Exists(directoryName))
				{
					string[] files = Directory.GetFiles(directoryName, $"{appId}_*.lua");
					foreach (string path5 in files)
					{
						try
						{
							File.Delete(path5);
						}
						catch
						{
						}
					}
				}
			}
			catch
			{
			}
			string? depotCacheDir = _steam.DepotCacheDir;
			if (depotCacheDir != null && Directory.Exists(depotCacheDir))
			{
				try
				{
					foreach (long current2 in _library.GetInstalledDepots(appId).Keys)
					{
						string[] files = Directory.GetFiles(depotCacheDir, $"{current2}_*.manifest");
						foreach (string path6 in files)
						{
							try
							{
								File.SetAttributes(path6, FileAttributes.Normal);
								File.Delete(path6);
							}
							catch
							{
							}
						}
					}
					if (File.Exists(luaPath))
					{
						foreach (Match item in Regex.Matches(File.ReadAllText(luaPath), "setManifestid\\(\\s*(\\d+)\\s*,\\s*\"(\\d+)\"", RegexOptions.IgnoreCase))
						{
							string value2 = item.Groups[1].Value;
							string value3 = item.Groups[2].Value;
							string path7 = Path.Combine(depotCacheDir, value2 + "_" + value3 + ".manifest");
							if (File.Exists(path7))
							{
								try
								{
									File.SetAttributes(path7, FileAttributes.Normal);
									File.Delete(path7);
								}
								catch
								{
								}
							}
						}
						return;
					}
				}
				catch
				{
				}
			}
		});
	}

	private static async Task<bool> TryDeleteFileAsync(string path, string name, bool silent = false)
	{
		bool result = default(bool);
		object obj;
		int num;
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
			result = true;
			return result;
		}
		catch (Exception ex)
		{
			obj = ex;
			num = 1;
		}
		if (num != 1)
		{
			return result;
		}
		Exception ex2 = (Exception)obj;
		if (!silent)
		{
			await UiMessageBox.ShowConfirmAsync(Strings.Manage_RemoveFailed_Title, string.Format(Strings.Manage_RemoveFailed_Named, name, ex2.Message), "OK", "");
		}
		return false;
	}

	private void RemoveTile(LuaTileViewModel tile)
	{
		tile.SelectionChanged = null;
		_all.Remove(tile);
		if (SelectedTile == tile)
		{
			CloseDetail();
		}
		ApplyFilter();
	}

	public async Task LoadAsync()
	{
		if (base.IsLoading)
		{
			return;
		}
		base.IsLoading = true;
		try
		{
			if (!_steam.IsValid)
			{
				_all = new List<LuaTileViewModel>();
				ApplyFilter();
				SetEmpty(Strings.Manage_Empty_NoSteam);
				return;
			}
			await _appList.EnsureLoadedAsync();
			List<LuaTileViewModel> installedTiles = await Task.Run(() => (from t in LuaInstaller.EnumerateInstalled(_steam).Select<(long, string), LuaTileViewModel>(delegate((long AppId, string Path) f)
				{
					FileInfo fileInfo = new FileInfo(f.Path);
					string? text = _appList.GetName(f.AppId) ?? ParseLuaName(f.Path) ?? _appInfo.GetCached(f.AppId)?.Name;
					bool nameIsPlaceholder = text == null;
					DateTime addedAt = ((fileInfo.LastWriteTime > fileInfo.CreationTime) ? fileInfo.LastWriteTime : fileInfo.CreationTime);
					return new LuaTileViewModel(f.AppId, f.Path, addedAt, text ?? string.Format(Strings.Common_AppFallback, f.AppId), nameIsPlaceholder);
				})
				orderby t.AddedAt descending
				select t).ToList());
			HashSet<long> installedAppIds = new HashSet<long>(installedTiles.Select((LuaTileViewModel t) => t.AppId));
			List<LuaTileViewModel> cloudTiles = new List<LuaTileViewModel>();
			if (_auth.IsSignedIn)
			{
				List<long>? allowed = _auth.CurrentEntitlement?.AllowedAppIds;
				if (allowed != null && allowed.Count > 0)
				{
					foreach (long appId in allowed)
					{
						if (!installedAppIds.Contains(appId))
						{
							string? name = _appList.GetName(appId) ?? _appInfo.GetCached(appId)?.Name;
							bool placeholder = name == null;
							LuaTileViewModel tile = new LuaTileViewModel(appId, "", DateTime.UtcNow, name ?? string.Format(Strings.Common_AppFallback, appId), placeholder)
							{
								IsCloudOnly = true
							};
							cloudTiles.Add(tile);
						}
					}
				}
			}
			List<LuaTileViewModel> tiles = installedTiles.Concat(cloudTiles).ToList();
			foreach (LuaTileViewModel item in tiles)
			{
				item.SelectionChanged = RecountSelection;
			}
			_all = tiles;
			SelectedCount = 0;
			PopulateFilterOptions();
			ApplyFilter();
			if (_all.Count == 0)
			{
				SetEmpty(Strings.Manage_Empty_NoLuas);
			}
			StartCoverPrefetch(_all);
		}
		finally
		{
			base.IsLoading = false;
		}
	}

	private void StartCoverPrefetch(IReadOnlyList<LuaTileViewModel> tiles)
	{
		_prefetchCts?.Cancel();
		_prefetchCts?.Dispose();
		CancellationTokenSource cts = (_prefetchCts = new CancellationTokenSource());
		List<long> appids = tiles.Select((LuaTileViewModel t) => t.AppId).ToList();
		Task.Run(async delegate
		{
			_ = 1;
			try
			{
				await Parallel.ForEachAsync(appids, new ParallelOptions
				{
					MaxDegreeOfParallelism = 8,
					CancellationToken = cts.Token
				}, async delegate(long appid, CancellationToken _)
				{
					try
					{
						await LuaTileViewModel.ResolveCoverFileAsync(appid, _appInfo, _covers);
					}
					catch
					{
					}
				});
				DateTime lastUi = DateTime.MinValue;
				await _appInfo.BackfillFullDetailsAsync(appids, delegate
				{
					if (!cts.Token.IsCancellationRequested && !(DateTime.UtcNow - lastUi < TimeSpan.FromSeconds(2.0)))
					{
						lastUi = DateTime.UtcNow;
						OnUi(delegate
						{
							PopulateFilterOptions();
							RefreshPendingCount();
						});
					}
				}, cts.Token);
				if (!cts.Token.IsCancellationRequested)
				{
					OnUi(delegate
					{
						PopulateFilterOptions();
						ApplyFilter(resetPage: false);
					});
				}
			}
			catch (OperationCanceledException)
			{
			}
		});
	}

	private static void OnUi(Action action)
	{
		Dispatcher? dispatcher = Application.Current?.Dispatcher;
		if (dispatcher == null || dispatcher.CheckAccess())
		{
			action();
		}
		else
		{
			dispatcher.Invoke(action);
		}
	}

	[RelayCommand]
	private Task Refresh()
	{
		return RefreshWithCooldownAsync(async delegate
		{
			if (!string.IsNullOrEmpty(SearchText))
			{
				SearchText = "";
			}
			await LoadAsync();
			_toast.Show(Strings.Manage_Toast_Refreshed_Title, string.Format(Strings.Manage_Toast_Refreshed_Body, _all.Count));
		});
	}

	private void SetEmpty(string message)
	{
		base.EmptyMessage = message;
	}

	private void RefreshPendingCount()
	{
		PendingDetailsCount = _all.Count((LuaTileViewModel t) => _appInfo.GetFilterData(t.AppId) is null);
	}

	[RelayCommand]
	public void InstallCloudGame(LuaTileViewModel tile)
	{
		if (tile != null)
		{
			NavigateToAdd?.Invoke(tile.AppId);
		}
	}

	private void ApplyFilter(bool resetPage = true)
	{
		string q = SearchText.Trim();
		bool filtersActive = HasActiveFilters;
		IEnumerable<LuaTileViewModel> result = _all;
		result = ((LibraryViewMode != 0) ? result.Where((LuaTileViewModel t) => t.IsCloudOnly || _auth.IsAppAllowed(t.AppId)) : result.Where((LuaTileViewModel t) => !t.IsCloudOnly));
		if (!string.IsNullOrEmpty(q))
		{
			result = result.Where((LuaTileViewModel t) => t.Matches(q));
		}
		result = result.Where(delegate(LuaTileViewModel t)
		{
			AppFilterData? filterData = _appInfo.GetFilterData(t.AppId);
			t.DetailsLoaded = filterData is not null;
			t.UpdateReleaseLabel(_appInfo);
			if (!filtersActive)
			{
				return true;
			}
			return filterData is not null && MatchesFilters(filterData);
		});
		List<LuaTileViewModel> list = result.ToList();
		list = SortTiles(list);
		PendingDetailsCount = _all.Count((LuaTileViewModel t) => _appInfo.GetFilterData(t.AppId) is null);
		base.EmptyMessage = ((_all.Count > 0) ? Strings.Manage_Empty_NoMatch : Strings.Manage_Empty_NoLuas);
		SetFiltered(list, resetPage);
	}

	private bool MatchesFilters(AppFilterData d)
	{
		if (!MatchType(d))
		{
			return false;
		}
		if (!MatchGenre(d))
		{
			return false;
		}
		if (!MatchYear(d))
		{
			return false;
		}
		if (!MatchPrice(d))
		{
			return false;
		}
		if (!MatchContent(d))
		{
			return false;
		}
		return true;
	}

	private bool MatchType(AppFilterData d)
	{
		if (!(SelectedType == "Any"))
		{
			return string.Equals(d.Type, SelectedType, StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private bool MatchGenre(AppFilterData d)
	{
		if (!(SelectedGenre == "Any"))
		{
			return d.Genres.Any((string g) => string.Equals(g, SelectedGenre, StringComparison.OrdinalIgnoreCase));
		}
		return true;
	}

	private bool MatchYear(AppFilterData d)
	{
		if (!(SelectedYear == "Any"))
		{
			if (d.ReleaseYear.HasValue)
			{
				return d.ReleaseYear.Value.ToString() == SelectedYear;
			}
			return false;
		}
		return true;
	}

	private bool MatchPrice(AppFilterData d)
	{
		if (SelectedPrice == "Any")
		{
			return true;
		}
		if (!(SelectedPrice == "Free"))
		{
			return !d.IsFree;
		}
		return d.IsFree;
	}

	private bool MatchContent(AppFilterData d)
	{
		if (SelectedContent == "Hide adult")
		{
			return !d.IsAdult;
		}
		if (SelectedContent == "Adult only")
		{
			return d.IsAdult;
		}
		return true;
	}

	private List<LuaTileViewModel> SortTiles(List<LuaTileViewModel> tiles)
	{
		return SelectedSort switch
		{
			"Name (A–Z)" => tiles.OrderBy<LuaTileViewModel, string>((LuaTileViewModel t) => t.Name, StringComparer.OrdinalIgnoreCase).ToList(), 
			"Release date (newest)" => tiles.OrderByDescending((LuaTileViewModel t) => _appInfo.GetFilterData(t.AppId)?.ReleaseDate ?? DateTime.MinValue).ToList(), 
			"Metacritic" => tiles.OrderByDescending((LuaTileViewModel t) => _appInfo.GetFilterData(t.AppId)?.Metacritic ?? int.MinValue).ToList(), 
			"Most reviewed" => tiles.OrderByDescending((LuaTileViewModel t) => _appInfo.GetFilterData(t.AppId)?.Reviews ?? long.MinValue).ToList(), 
			_ => tiles.OrderByDescending((LuaTileViewModel t) => t.AddedAt).ToList(), 
		};
	}

	[RelayCommand]
	private void ClearFilters()
	{
		SelectedType = "Any";
		SelectedGenre = "Any";
		SelectedYear = "Any";
		SelectedPrice = "Any";
		SelectedContent = "Any";
		OnPropertyChanged("HasActiveFilters");
		ApplyFilter();
	}

	[RelayCommand]
	private void ToggleFilterPanel()
	{
		IsFilterPanelOpen = !IsFilterPanelOpen;
	}

	private void PopulateFilterOptions()
	{
		SortedSet<string> types = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
		SortedSet<string> genres = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
		SortedSet<int> years = new SortedSet<int>();
		foreach (LuaTileViewModel t in _all)
		{
			AppFilterData? d = _appInfo.GetFilterData(t.AppId);
			if (d is null)
			{
				continue;
			}
			if (!string.IsNullOrWhiteSpace(d.Type))
			{
				types.Add(d.Type);
			}
			foreach (string g in d.Genres)
			{
				genres.Add(g);
			}
			int? releaseYear = d.ReleaseYear;
			if (releaseYear.HasValue)
			{
				int y = releaseYear.GetValueOrDefault();
				years.Add(y);
			}
		}
		RebuildOptionList(TypeOptions, types);
		RebuildOptionList(GenreOptions, genres);
		RebuildOptionList(YearOptions, from num in years
			orderby num descending
			select num.ToString());
	}

	private static void RebuildOptionList(ObservableCollection<string> target, IEnumerable<string> values)
	{
		List<string> wanted = values.ToList();
		if (target.Count == 0 || target[0] != "Any")
		{
			target.Insert(0, "Any");
		}
		for (int i = target.Count - 1; i >= 1; i--)
		{
			if (!wanted.Contains(target[i]))
			{
				target.RemoveAt(i);
			}
		}
		foreach (string v in wanted)
		{
			if (!target.Contains(v))
			{
				target.Add(v);
			}
		}
	}

	private static string? ParseLuaName(string path)
	{
		try
		{
			using StreamReader reader = new StreamReader(path);
			string? line0 = reader.ReadLine();
			string? line1 = reader.ReadLine();
			if (line0 != null && line1 != null && line0.Contains("Created by", StringComparison.OrdinalIgnoreCase) && line1.StartsWith("--"))
			{
				string name = line1.TrimStart('-', ' ').Trim();
				return string.IsNullOrWhiteSpace(name) ? null : name;
			}
		}
		catch
		{
		}
		return null;
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSearchTextChanged(string value)
	{
		ApplyFilter();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedTypeChanged(string value)
	{
		ApplyFilter();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedGenreChanged(string value)
	{
		ApplyFilter();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedYearChanged(string value)
	{
		ApplyFilter();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedPriceChanged(string value)
	{
		ApplyFilter();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedContentChanged(string value)
	{
		ApplyFilter();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedSortChanged(string value)
	{
		ApplyFilter();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnPendingDetailsCountChanged(int value)
	{
		HasPendingDetails = value > 0;
	}
}
