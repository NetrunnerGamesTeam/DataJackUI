using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;
using DataJackUIGui.Services.Downloads;

namespace DataJackUIGui.ViewModels;

public class DownloadViewModel : PagedListViewModel<AddGameCardVm>
{
	private readonly DataJackUIApiClient _api;

	private readonly SettingsService _settings;

	private readonly AuthService _auth;

	private readonly ToastService _toast;

	private readonly LuaInstaller _installer;

	private readonly SteamAppListCache _appList;

	private readonly SteamAppInfoCache _appInfo;

	private readonly SteamDepotInfo _depotInfo;

	private readonly HardwareAppIdService _hardware;

	private readonly DownloadQueue _queue;

	private readonly ManifestJobFactory _jobs;

	private readonly CoverCache _covers;

	private readonly PaymentService _payment;

	private readonly DemoService _demo;

	private readonly DenuvoService _denuvo;

	private CancellationTokenSource? _searchCts;

	private CancellationTokenSource? _detailsCts;

	private IReadOnlyDictionary<long, ContentDepot> _depotsById = new Dictionary<long, ContentDepot>();

	[ObservableProperty]
	[NotifyPropertyChangedFor("CurrentPopularGame")]
	private int _currentPopularIndex;

	private DispatcherTimer? _carouselTimer;

	[ObservableProperty]
	[NotifyPropertyChangedFor("ShowPopularCarousel")]
	[NotifyPropertyChangedFor("ShowWeeklyTopSellers")]
	[NotifyPropertyChangedFor("ShowLatestMonthHits")]
	private string _searchText = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor("ShowPopularCarousel")]
	[NotifyPropertyChangedFor("ShowWeeklyTopSellers")]
	[NotifyPropertyChangedFor("ShowLatestMonthHits")]
	private bool _isSearching;

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasDetails")]
	[NotifyPropertyChangedFor("ShowFeatured")]
	[NotifyPropertyChangedFor("ShowResultsGrid")]
	[NotifyPropertyChangedFor("ShowPopularCarousel")]
	[NotifyPropertyChangedFor("ShowWeeklyTopSellers")]
	[NotifyPropertyChangedFor("ShowLatestMonthHits")]
	[NotifyPropertyChangedFor("ShowPagerView")]
	[NotifyPropertyChangedFor("IsDelistedGame")]
	[NotifyCanExecuteChangedFor("FetchCommand")]
	private GameDetails? _details;

	[ObservableProperty]
	[NotifyCanExecuteChangedFor("FetchCommand")]
	private bool _isChecking;

	[ObservableProperty]
	private double _checkingProgress;

	[ObservableProperty]
	private bool _isCheckingProgressIndeterminate = true;

	[ObservableProperty]
	private string? _checkingStatusLine;

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasSources")]
	[NotifyPropertyChangedFor("ShowFeatured")]
	private bool _sourcesLoaded;

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasDlcInfo")]
	[NotifyPropertyChangedFor("DlcComplete")]
	[NotifyPropertyChangedFor("CanGenerateDlc")]
	private DlcInfo? _dlcInfo;

	[ObservableProperty]
	private string? _error;

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasLastDownload")]
	private DownloadedFile? _lastDownload;

	private bool _silentInstall;

	private DownloadItem? _lastEnqueued;

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasInstallResult")]
	[NotifyPropertyChangedFor("ShowFeatured")]
	private string? _installStatus;

	[ObservableProperty]
	private bool _installFailed;

	private long? _installedAppId;

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasDiffAdded")]
	private List<DiffRow> _diffAdded = new List<DiffRow>();

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasDiffRemoved")]
	private List<DiffRow> _diffRemoved = new List<DiffRow>();

	[ObservableProperty]
	private bool _isConfirmingOverwrite;

	[ObservableProperty]
	private string _confirmTitle = "";

	[ObservableProperty]
	private string? _confirmNoChanges;

	private TaskCompletionSource<bool>? _pendingConfirm;

	private readonly SemaphoreSlim _confirmGate = new SemaphoreSlim(1, 1);

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsGenerating")]
	private DownloadItem? _dlcQueueItem;

	private bool _suppressSearch;

	private string? _fastFetchSource;

	private readonly HashSet<string> _triedFastFetchSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	[ObservableProperty]
	private bool _fastFetch;

	private Func<Task>? _pendingAfterPaymentAction;

	[ObservableProperty]
	private bool _isPaymentRequired;

	[ObservableProperty]
	private long _paymentAppId;

	[ObservableProperty]
	private string _paymentGameTitle = "";

	[ObservableProperty]
	private int _paymentAmount = 100;

	[ObservableProperty]
	private string _paymentAmountText = "₹100";

	[ObservableProperty]
	private ImageSource? _paymentQrImage;

	[ObservableProperty]
	private string _paymentUtr = "";

	[ObservableProperty]
	private string _paymentReferralCode = "";

	[ObservableProperty]
	private string? _paymentError;

	[ObservableProperty]
	private string? _paymentSuccessMessage;

	[ObservableProperty]
	private bool _isVerifyingPayment;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? cancelPaymentCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? verifyPaymentCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? playDemoCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? backToSearchCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<AddGameCardVm>? selectResultCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? nextPopularCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? prevPopularCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<int>? selectPopularIndexCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<PopularHeroGame?>? openPopularGameCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand<FeaturedItem>? selectFeaturedCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? closeResultsCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? fetchCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? generateDlcCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? confirmOverwriteCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? cancelOverwriteCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<DiffRow>? openSteamDbCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? revealInstalledCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openFixesCommand;

	public Func<Task>? RequestSignIn { get; set; }

	public Action<long>? NavigateToGame { get; set; }

	public Action<string?>? NavigateToFixes { get; set; }

	public ObservableCollection<SourceRowViewModel> Sources { get; } = new ObservableCollection<SourceRowViewModel>();

	public ObservableCollection<DlcDepot> DlcDepots { get; } = new ObservableCollection<DlcDepot>();

	public ObservableCollection<FeaturedItem> TopSellers { get; } = new ObservableCollection<FeaturedItem>();

	public ObservableCollection<FeaturedItem> NewReleases { get; } = new ObservableCollection<FeaturedItem>();

	public ObservableCollection<PopularHeroGame> PopularGames { get; } = new ObservableCollection<PopularHeroGame>();

	public bool HasPopularGames => PopularGames.Count > 0;

	public ObservableCollection<AddGameCardVm> WeeklyTopSellers { get; } = new ObservableCollection<AddGameCardVm>();

	public ObservableCollection<AddGameCardVm> LatestMonthHits { get; } = new ObservableCollection<AddGameCardVm>();

	public bool HasWeeklyTopSellers => WeeklyTopSellers.Count > 0;

	public bool HasLatestMonthHits => LatestMonthHits.Count > 0;

	public bool ShowWeeklyTopSellers
	{
		get
		{
			if (HasWeeklyTopSellers && string.IsNullOrWhiteSpace(SearchText) && !HasDetails)
			{
				return !IsSearching;
			}
			return false;
		}
	}

	public bool ShowLatestMonthHits
	{
		get
		{
			if (HasLatestMonthHits && string.IsNullOrWhiteSpace(SearchText) && !HasDetails)
			{
				return !IsSearching;
			}
			return false;
		}
	}

	public PopularHeroGame? CurrentPopularGame
	{
		get
		{
			if (PopularGames.Count <= 0 || CurrentPopularIndex < 0 || CurrentPopularIndex >= PopularGames.Count)
			{
				return null;
			}
			return PopularGames[CurrentPopularIndex];
		}
	}

	public bool ShowPopularCarousel
	{
		get
		{
			if (HasPopularGames && string.IsNullOrWhiteSpace(SearchText) && !HasDetails)
			{
				return !IsSearching;
			}
			return false;
		}
	}

	public bool HasTopSellers => TopSellers.Count > 0;

	public bool HasNewReleases => NewReleases.Count > 0;

	public bool ShowFeatured => false;

	public bool HasDetails => Details != null;

	public bool ShowResultsGrid
	{
		get
		{
			if (base.ShowItems)
			{
				return !HasDetails;
			}
			return false;
		}
	}

	public bool ShowPagerView
	{
		get
		{
			if (base.ShowPager)
			{
				return !HasDetails;
			}
			return false;
		}
	}

	public bool IsDelistedGame => Details?.IsDelisted ?? false;

	public string GenresText
	{
		get
		{
			if (Details != null)
			{
				return string.Join(", ", Details.Genres);
			}
			return "";
		}
	}

	public bool HasSources
	{
		get
		{
			if (SourcesLoaded)
			{
				return Sources.Count > 0;
			}
			return false;
		}
	}

	public bool HasDlcInfo => DlcInfo != null;

	public bool DlcComplete
	{
		get
		{
			DlcInfo? dlcInfo = DlcInfo;
			if (dlcInfo == null)
			{
				return false;
			}
			return dlcInfo.MissingCount == 0;
		}
	}

	public bool CanGenerateDlc
	{
		get
		{
			if (DlcInfo != null)
			{
				if (DlcInfo.HaveCount <= 0)
				{
					return DlcInfo.MissingCount == 0;
				}
				return true;
			}
			return false;
		}
	}

	public bool IsGenerating => DlcQueueItem?.IsActive ?? false;

	public bool HasLastDownload => LastDownload is not null;

	public DropInstallViewModel Drop { get; }

	public bool HasInstallResult => InstallStatus != null;

	public bool HasDiffAdded => DiffAdded.Count > 0;

	public bool HasDiffRemoved => DiffRemoved.Count > 0;

	public ObservableCollection<ResellerOption> Resellers { get; } = new ObservableCollection<ResellerOption>();

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public int CurrentPopularIndex
	{
		get
		{
			return _currentPopularIndex;
		}
		set
		{
			if (!EqualityComparer<int>.Default.Equals(_currentPopularIndex, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CurrentPopularIndex);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CurrentPopularGame);
				_currentPopularIndex = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CurrentPopularIndex);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CurrentPopularGame);
			}
		}
	}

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
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowPopularCarousel);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowWeeklyTopSellers);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowLatestMonthHits);
				_searchText = value;
				OnSearchTextChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SearchText);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowPopularCarousel);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowWeeklyTopSellers);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowLatestMonthHits);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsSearching
	{
		get
		{
			return _isSearching;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isSearching, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsSearching);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowPopularCarousel);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowWeeklyTopSellers);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowLatestMonthHits);
				_isSearching = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsSearching);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowPopularCarousel);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowWeeklyTopSellers);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowLatestMonthHits);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public GameDetails? Details
	{
		get
		{
			return _details;
		}
		set
		{
			if (!EqualityComparer<GameDetails>.Default.Equals(_details, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Details);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasDetails);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowFeatured);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowResultsGrid);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowPopularCarousel);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowWeeklyTopSellers);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowLatestMonthHits);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowPagerView);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsDelistedGame);
				_details = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Details);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasDetails);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowFeatured);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowResultsGrid);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowPopularCarousel);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowWeeklyTopSellers);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowLatestMonthHits);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowPagerView);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsDelistedGame);
				FetchCommand.NotifyCanExecuteChanged();
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsChecking
	{
		get
		{
			return _isChecking;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isChecking, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsChecking);
				_isChecking = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsChecking);
				FetchCommand.NotifyCanExecuteChanged();
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public double CheckingProgress
	{
		get
		{
			return _checkingProgress;
		}
		set
		{
			if (!EqualityComparer<double>.Default.Equals(_checkingProgress, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CheckingProgress);
				_checkingProgress = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CheckingProgress);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsCheckingProgressIndeterminate
	{
		get
		{
			return _isCheckingProgressIndeterminate;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isCheckingProgressIndeterminate, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsCheckingProgressIndeterminate);
				_isCheckingProgressIndeterminate = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsCheckingProgressIndeterminate);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? CheckingStatusLine
	{
		get
		{
			return _checkingStatusLine;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_checkingStatusLine, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CheckingStatusLine);
				_checkingStatusLine = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CheckingStatusLine);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool SourcesLoaded
	{
		get
		{
			return _sourcesLoaded;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_sourcesLoaded, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SourcesLoaded);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasSources);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowFeatured);
				_sourcesLoaded = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SourcesLoaded);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasSources);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowFeatured);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public DlcInfo? DlcInfo
	{
		get
		{
			return _dlcInfo;
		}
		set
		{
			if (!EqualityComparer<DataJackUIGui.Models.DlcInfo>.Default.Equals(_dlcInfo, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DlcInfo);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasDlcInfo);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DlcComplete);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanGenerateDlc);
				_dlcInfo = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DlcInfo);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasDlcInfo);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DlcComplete);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanGenerateDlc);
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
				_error = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Error);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public DownloadedFile? LastDownload
	{
		get
		{
			return _lastDownload;
		}
		set
		{
			if (!EqualityComparer<DownloadedFile>.Default.Equals(_lastDownload, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.LastDownload);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasLastDownload);
				_lastDownload = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.LastDownload);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasLastDownload);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? InstallStatus
	{
		get
		{
			return _installStatus;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_installStatus, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.InstallStatus);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasInstallResult);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowFeatured);
				_installStatus = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.InstallStatus);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasInstallResult);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowFeatured);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool InstallFailed
	{
		get
		{
			return _installFailed;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_installFailed, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.InstallFailed);
				_installFailed = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.InstallFailed);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public List<DiffRow> DiffAdded
	{
		get
		{
			return _diffAdded;
		}
		[MemberNotNull("_diffAdded")]
		set
		{
			if (!EqualityComparer<List<DiffRow>>.Default.Equals(_diffAdded, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DiffAdded);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasDiffAdded);
				_diffAdded = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DiffAdded);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasDiffAdded);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public List<DiffRow> DiffRemoved
	{
		get
		{
			return _diffRemoved;
		}
		[MemberNotNull("_diffRemoved")]
		set
		{
			if (!EqualityComparer<List<DiffRow>>.Default.Equals(_diffRemoved, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DiffRemoved);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasDiffRemoved);
				_diffRemoved = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DiffRemoved);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasDiffRemoved);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsConfirmingOverwrite
	{
		get
		{
			return _isConfirmingOverwrite;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isConfirmingOverwrite, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsConfirmingOverwrite);
				_isConfirmingOverwrite = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsConfirmingOverwrite);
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

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? ConfirmNoChanges
	{
		get
		{
			return _confirmNoChanges;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_confirmNoChanges, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ConfirmNoChanges);
				_confirmNoChanges = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ConfirmNoChanges);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public DownloadItem? DlcQueueItem
	{
		get
		{
			return _dlcQueueItem;
		}
		set
		{
			if (!EqualityComparer<DownloadItem>.Default.Equals(_dlcQueueItem, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DlcQueueItem);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsGenerating);
				_dlcQueueItem = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DlcQueueItem);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsGenerating);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool FastFetch
	{
		get
		{
			return _fastFetch;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_fastFetch, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.FastFetch);
				_fastFetch = value;
				OnFastFetchChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.FastFetch);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsPaymentRequired
	{
		get
		{
			return _isPaymentRequired;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isPaymentRequired, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsPaymentRequired);
				_isPaymentRequired = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsPaymentRequired);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public long PaymentAppId
	{
		get
		{
			return _paymentAppId;
		}
		set
		{
			if (!EqualityComparer<long>.Default.Equals(_paymentAppId, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PaymentAppId);
				_paymentAppId = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PaymentAppId);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string PaymentGameTitle
	{
		get
		{
			return _paymentGameTitle;
		}
		[MemberNotNull("_paymentGameTitle")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_paymentGameTitle, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PaymentGameTitle);
				_paymentGameTitle = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PaymentGameTitle);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public int PaymentAmount
	{
		get
		{
			return _paymentAmount;
		}
		set
		{
			if (!EqualityComparer<int>.Default.Equals(_paymentAmount, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PaymentAmount);
				_paymentAmount = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PaymentAmount);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string PaymentAmountText
	{
		get
		{
			return _paymentAmountText;
		}
		[MemberNotNull("_paymentAmountText")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_paymentAmountText, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PaymentAmountText);
				_paymentAmountText = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PaymentAmountText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public ImageSource? PaymentQrImage
	{
		get
		{
			return _paymentQrImage;
		}
		set
		{
			if (!EqualityComparer<ImageSource>.Default.Equals(_paymentQrImage, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PaymentQrImage);
				_paymentQrImage = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PaymentQrImage);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string PaymentUtr
	{
		get
		{
			return _paymentUtr;
		}
		[MemberNotNull("_paymentUtr")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_paymentUtr, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PaymentUtr);
				_paymentUtr = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PaymentUtr);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string PaymentReferralCode
	{
		get
		{
			return _paymentReferralCode;
		}
		[MemberNotNull("_paymentReferralCode")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_paymentReferralCode, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PaymentReferralCode);
				_paymentReferralCode = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PaymentReferralCode);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? PaymentError
	{
		get
		{
			return _paymentError;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_paymentError, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PaymentError);
				_paymentError = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PaymentError);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? PaymentSuccessMessage
	{
		get
		{
			return _paymentSuccessMessage;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_paymentSuccessMessage, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.PaymentSuccessMessage);
				_paymentSuccessMessage = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.PaymentSuccessMessage);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsVerifyingPayment
	{
		get
		{
			return _isVerifyingPayment;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isVerifyingPayment, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsVerifyingPayment);
				_isVerifyingPayment = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsVerifyingPayment);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CancelPaymentCommand => cancelPaymentCommand ?? (cancelPaymentCommand = new RelayCommand(CancelPayment));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand VerifyPaymentCommand => verifyPaymentCommand ?? (verifyPaymentCommand = new AsyncRelayCommand(VerifyPaymentAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand PlayDemoCommand => playDemoCommand ?? (playDemoCommand = new AsyncRelayCommand(PlayDemoAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand BackToSearchCommand => backToSearchCommand ?? (backToSearchCommand = new RelayCommand(BackToSearch));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<AddGameCardVm> SelectResultCommand => selectResultCommand ?? (selectResultCommand = new AsyncRelayCommand<AddGameCardVm>(SelectResultAsync!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand NextPopularCommand => nextPopularCommand ?? (nextPopularCommand = new RelayCommand(NextPopular));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand PrevPopularCommand => prevPopularCommand ?? (prevPopularCommand = new RelayCommand(PrevPopular));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<int> SelectPopularIndexCommand => selectPopularIndexCommand ?? (selectPopularIndexCommand = new RelayCommand<int>(SelectPopularIndex));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<PopularHeroGame?> OpenPopularGameCommand => openPopularGameCommand ?? (openPopularGameCommand = new AsyncRelayCommand<PopularHeroGame?>(OpenPopularGameAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand<FeaturedItem> SelectFeaturedCommand => selectFeaturedCommand ?? (selectFeaturedCommand = new AsyncRelayCommand<FeaturedItem>(SelectFeaturedAsync!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CloseResultsCommand => closeResultsCommand ?? (closeResultsCommand = new RelayCommand(CloseResults));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand FetchCommand => fetchCommand ?? (fetchCommand = new AsyncRelayCommand(FetchAsync, CanFetch));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand GenerateDlcCommand => generateDlcCommand ?? (generateDlcCommand = new AsyncRelayCommand(GenerateDlcAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ConfirmOverwriteCommand => confirmOverwriteCommand ?? (confirmOverwriteCommand = new RelayCommand(ConfirmOverwrite));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CancelOverwriteCommand => cancelOverwriteCommand ?? (cancelOverwriteCommand = new RelayCommand(CancelOverwrite));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<DiffRow> OpenSteamDbCommand => openSteamDbCommand ?? (openSteamDbCommand = new RelayCommand<DiffRow>(OpenSteamDb!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand RevealInstalledCommand => revealInstalledCommand ?? (revealInstalledCommand = new RelayCommand(RevealInstalled));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenFixesCommand => openFixesCommand ?? (openFixesCommand = new RelayCommand(OpenFixes));

	public async Task ProtocolInstall(long appId, Action<string, bool>? onComplete = null)
	{
		_silentInstall = onComplete != null;
		_lastEnqueued = null;
		FastFetch = true;
		_suppressSearch = true;
		SearchText = appId.ToString();
		_suppressSearch = false;
		ResetResults();
		try
		{
			Details = await _api.GetDetailsAsync(appId.ToString());
			OnPropertyChanged("GenresText");
		}
		catch
		{
			onComplete?.Invoke(Strings.Add_Err_Generic, arg2: true);
			_silentInstall = false;
			return;
		}
		if (HasDetails)
		{
			await FetchCommand.ExecuteAsync(null);
		}
		if (onComplete != null)
		{
			DownloadItem? item = _lastEnqueued;
			if (item != null)
			{
				await item.Completion;
			}
			if (InstallStatus != null)
			{
				onComplete(InstallStatus, InstallFailed);
			}
			else
			{
				onComplete(Error ?? Strings.Add_Err_Generic, arg2: true);
			}
			_silentInstall = false;
		}
	}

	public async Task StartPluginAddAsync(long appId)
	{
		_silentInstall = true;
		_suppressSearch = true;
		SearchText = appId.ToString();
		_suppressSearch = false;
		ResetResults();
		InstallStatus = null;
		Error = null;
		try
		{
			Details = await _api.GetDetailsAsync(appId.ToString());
			OnPropertyChanged("GenresText");
		}
		catch
		{
			Error = Strings.Add_Err_Generic;
			return;
		}
		if (HasDetails)
		{
			await FetchCommand.ExecuteAsync(null);
		}
	}

	public Task DownloadSourceByNameAsync(string name)
	{
		_silentInstall = true;
		SourceRowViewModel? row = Sources.FirstOrDefault((SourceRowViewModel s) => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase) || string.Equals(s.DisplayName, name, StringComparison.OrdinalIgnoreCase));
		if (row != null)
		{
			return DownloadFromSourceAsync(row);
		}
		return Task.CompletedTask;
	}

	public void SyncFastFetch()
	{
		FastFetch = _settings.FastFetch;
	}

	public void ShowPaymentModal(long appId, string gameTitle, bool isDenuvo, Func<Task> onVerified)
	{
		PaymentAppId = appId;
		PaymentGameTitle = (string.IsNullOrWhiteSpace(gameTitle) ? $"App {appId}" : gameTitle);
		PaymentAmount = (isDenuvo ? 200 : 100);
		PaymentAmountText = $"₹{PaymentAmount}";
		PaymentQrImage = (isDenuvo ? PaymentService.GetQr200Image() : PaymentService.GetQr100Image());
		PaymentUtr = "";
		PaymentReferralCode = "";
		PaymentError = null;
		PaymentSuccessMessage = null;
		IsVerifyingPayment = false;
		_pendingAfterPaymentAction = onVerified;
		IsPaymentRequired = true;
		_ = RefreshResellersAsync();
	}

	private async Task RefreshResellersAsync()
	{
		IReadOnlyList<ResellerOption> list = await _payment.GetResellersAsync();
		Dispatcher? dispatcher = Application.Current?.Dispatcher;
		if (dispatcher != null && !dispatcher.CheckAccess())
		{
			dispatcher.Invoke(Apply);
		}
		else
		{
			Apply();
		}
		void Apply()
		{
			string current = PaymentReferralCode;
			Resellers.Clear();
			foreach (ResellerOption r in list)
			{
				Resellers.Add(r);
			}
			if (!string.IsNullOrWhiteSpace(current))
			{
				PaymentReferralCode = current;
			}
		}
	}

	[RelayCommand]
	private void CancelPayment()
	{
		IsPaymentRequired = false;
		_pendingAfterPaymentAction = null;
		PaymentUtr = "";
		PaymentReferralCode = "";
		PaymentError = null;
		PaymentSuccessMessage = null;
		IsVerifyingPayment = false;
	}

	[RelayCommand]
	private async Task VerifyPaymentAsync()
	{
		if (IsVerifyingPayment)
		{
			return;
		}
		string utr = PaymentUtr?.Trim() ?? "";
		if (utr.Length != 12 || !long.TryParse(utr, out var _))
		{
			PaymentError = "Please enter a valid 12-digit numeric UPI Reference / UTR number.";
			return;
		}
		string referralCode = PaymentReferralCode?.Trim() ?? "";
		if (string.IsNullOrWhiteSpace(referralCode))
		{
			PaymentError = "Please select your Provider.";
			return;
		}
		IsVerifyingPayment = true;
		PaymentError = null;
		try
		{
			var (success, error) = await _payment.VerifyPaymentAsync(PaymentAppId, utr, PaymentAmount, PaymentAmount == 200, referralCode);
			if (!success)
			{
				PaymentError = error ?? "Payment verification failed. Check your UTR and try again.";
				return;
			}
			PaymentSuccessMessage = "✓ Payment verified! Syncing entitlements...";
			await _auth.RefreshEntitlementsAsync();
			if (!_auth.IsAppAllowed(PaymentAppId))
			{
				PaymentSuccessMessage = null;
				PaymentError = $"Payment verified, but App ID {PaymentAppId} was not added to your account's allowed list yet. Please try again or contact support.";
				return;
			}
			PaymentSuccessMessage = "✓ Payment verified! Unlocking download...";
			await Task.Delay(650);
			IsPaymentRequired = false;
			Func<Task>? action = _pendingAfterPaymentAction;
			_pendingAfterPaymentAction = null;
			if (action != null)
			{
				await action();
			}
		}
		finally
		{
			IsVerifyingPayment = false;
		}
	}

	[RelayCommand]
	private async Task PlayDemoAsync()
	{
		long appId = PaymentAppId;
		string gameTitle = PaymentGameTitle;
		_demo.RegisterDemo(appId, gameTitle);
		PaymentSuccessMessage = "✓ Demo Mode Activated (10 Min)! Unlocking download...";
		await Task.Delay(650);
		IsPaymentRequired = false;
		Func<Task>? action = _pendingAfterPaymentAction;
		_pendingAfterPaymentAction = null;
		if (action != null)
		{
			await action();
		}
	}

	private Task<bool> CheckIsDenuvoAsync(long appId)
	{
		if (_denuvo.IsDenuvoRemoved(appId))
		{
			return Task.FromResult(result: false);
		}
		if (_denuvo.IsDenuvo(appId))
		{
			return Task.FromResult(result: true);
		}
		GameDetails? details = Details;
		if (details != null && details.AppId == appId && details.HasDenuvo)
		{
			return Task.FromResult(result: true);
		}
		if (_appInfo.CheckHasDenuvoFromDisk(appId))
		{
			return Task.FromResult(result: true);
		}
		return Task.FromResult(result: false);
	}

	public DownloadViewModel(DataJackUIApiClient api, SettingsService settings, AuthService auth, ToastService toast, LuaInstaller installer, SteamAppListCache appList, SteamAppInfoCache appInfo, SteamDepotInfo depotInfo, HardwareAppIdService hardware, DropInstallViewModel drop, DownloadQueue queue, ManifestJobFactory jobs, CoverCache covers, PaymentService payment, DenuvoService denuvo, DemoService demo)
	{
		_api = api;
		_settings = settings;
		_auth = auth;
		_toast = toast;
		_installer = installer;
		_appList = appList;
		_appInfo = appInfo;
		_depotInfo = depotInfo;
		_hardware = hardware;
		_queue = queue;
		_jobs = jobs;
		_covers = covers;
		_payment = payment;
		_denuvo = denuvo;
		_demo = demo;
		_denuvo.EnsureFreshAsync();
		_appList.EnsureLoadedAsync();
		_hardware.EnsureFreshAsync();
		_ = SteamDelistedHelper.EnsureDelistedListLoadedAsync();
		_ = LoadBrowseSectionsAsync();
		_ = RefreshResellersAsync();
		Drop = drop;
		_fastFetch = settings.FastFetch;
		InitPageSize(settings.AddPageSize);
	}

	protected override void SavePageSizeSetting(int size)
	{
		_settings.AddPageSize = size;
	}

	protected override void OnPageSliced(IReadOnlyList<AddGameCardVm> slice)
	{
		foreach (AddGameCardVm item in slice)
		{
			_ = item.EnsureCoverAsync(_covers);
		}
	}

	public void SeedSearch(long appId)
	{
		_suppressSearch = true;
		SearchText = appId.ToString();
		_suppressSearch = false;
		ResetResults();
		Details = null;
		_ = SearchDebouncedAsync(appId.ToString());
		_ = FetchDetailsDebouncedAsync(appId.ToString());
	}

	private async Task<bool> PromptSignInIfGuestAsync(string message)
	{
		if (!_auth.IsGuest)
		{
			return false;
		}
		Error = message;
		_toast.Show(Strings.Fixes_SignInRequired, message);
		if (RequestSignIn != null)
		{
			await RequestSignIn();
		}
		return true;
	}

	protected override void OnPropertyChanged(PropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		bool flag;
		switch (e.PropertyName)
		{
		case "ShowItems":
		case "HasItems":
		case "Items":
		case "IsLoading":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			OnPropertyChanged("ShowResultsGrid");
		}
		switch (e.PropertyName)
		{
		case "ShowPager":
		case "TotalPages":
		case "CurrentPage":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			OnPropertyChanged("ShowPagerView");
		}
	}

	private static void RunOnUi(Action action)
	{
		Dispatcher? dispatcher = Application.Current?.Dispatcher;
		if (dispatcher != null && !dispatcher.CheckAccess())
		{
			dispatcher.Invoke(action);
		}
		else
		{
			action();
		}
	}

	private async Task SearchDebouncedAsync(string query)
	{
		_searchCts?.Cancel();
		_searchCts?.Dispose();
		CancellationTokenSource cts = (_searchCts = new CancellationTokenSource());
		try
		{
			await Task.Delay(150, cts.Token);
			string q = query.Trim();
			if (string.IsNullOrWhiteSpace(q))
			{
				SetFiltered(Array.Empty<AddGameCardVm>());
				RunOnUi(delegate
				{
					IsSearching = false;
				});
				return;
			}
			RunOnUi(delegate
			{
				IsSearching = true;
			});
			List<SteamSearchResult> results = await _api.SearchAsync(q, cts.Token);
			if (cts.Token.IsCancellationRequested)
			{
				return;
			}
			List<AddGameCardVm> cards = (from r in results
				where !_hardware.IsBlacklisted(r.AppId)
				select new AddGameCardVm(r)).ToList();
			string? appid = ExtractAppId(q);
			if (appid != null && long.TryParse(appid, out var parsedAppId) && !cards.Any((AddGameCardVm c) => c.AppId == parsedAppId))
			{
				try
				{
					GameDetails? details = await _api.GetDetailsAsync(appid, cts.Token);
					if (details != null && !_hardware.IsBlacklisted(details.AppId))
					{
						cards.Insert(0, new AddGameCardVm(new SteamSearchResult
						{
							AppId = details.AppId,
							Name = details.Name
						}));
					}
				}
				catch
				{
				}
			}
			SetFiltered(cards);
			if (cards.Count == 0)
			{
				RunOnUi(delegate
				{
					base.EmptyMessage = Strings.Fixes_Empty_None;
				});
			}
			_ = Task.Run(async delegate
			{
				foreach (AddGameCardVm card in cards)
				{
					if (cts.Token.IsCancellationRequested)
					{
						break;
					}
					bool? fast = SteamDelistedHelper.CheckDelistedFast(card.AppId);
					if (fast.HasValue)
					{
						if (card.IsDelisted != fast.Value)
						{
							RunOnUi(delegate
							{
								card.IsDelisted = fast.Value;
							});
						}
					}
					else if (await SteamDelistedHelper.IsDelistedAsync(card.AppId, cts.Token))
					{
						RunOnUi(delegate
						{
							card.IsDelisted = true;
						});
					}
				}
			}, cts.Token);
		}
		catch (OperationCanceledException)
		{
		}
		catch (ApiException ex2)
		{
			ApiException ex3 = ex2;
			ApiException ex4 = ex3;
			RunOnUi(delegate
			{
				Error = ex4.Message;
			});
			SetFiltered(Array.Empty<AddGameCardVm>());
		}
		catch
		{
			SetFiltered(Array.Empty<AddGameCardVm>());
		}
		finally
		{
			if (_searchCts == cts)
			{
				RunOnUi(delegate
				{
					IsSearching = false;
				});
			}
		}
	}

	private async Task FetchDetailsDebouncedAsync(string appid)
	{
		_detailsCts?.Cancel();
		_detailsCts?.Dispose();
		CancellationTokenSource cts = (_detailsCts = new CancellationTokenSource());
		try
		{
			await Task.Delay(400, cts.Token);
			GameDetails? details = await _api.GetDetailsAsync(appid, cts.Token);
			RunOnUi(delegate
			{
				Details = details;
				OnPropertyChanged("GenresText");
			});
		}
		catch (OperationCanceledException)
		{
		}
		catch
		{
			RunOnUi(delegate
			{
				Details = null;
			});
		}
	}

	[RelayCommand]
	private void BackToSearch()
	{
		_detailsCts?.Cancel();
		Details = null;
		ResetResults();
	}

	[RelayCommand]
	private async Task SelectResultAsync(AddGameCardVm card)
	{
		if (card == null)
		{
			return;
		}
		ResetResults();
		_detailsCts?.Cancel();
		_detailsCts?.Dispose();
		CancellationTokenSource cts = (_detailsCts = new CancellationTokenSource());
		try
		{
			GameDetails? d = await _api.GetDetailsAsync(card.AppId.ToString(), cts.Token);
			if (d != null && card.IsDelisted)
			{
				d.IsDelisted = true;
			}
			Details = d;
			OnPropertyChanged("GenresText");
			FetchCommand.NotifyCanExecuteChanged();
		}
		catch (OperationCanceledException)
		{
		}
		catch
		{
			Details = null;
		}
	}

	[RelayCommand]
	public void NextPopular()
	{
		if (PopularGames.Count != 0)
		{
			CurrentPopularIndex = (CurrentPopularIndex + 1) % PopularGames.Count;
		}
	}

	[RelayCommand]
	public void PrevPopular()
	{
		if (PopularGames.Count != 0)
		{
			CurrentPopularIndex = (CurrentPopularIndex - 1 + PopularGames.Count) % PopularGames.Count;
		}
	}

	[RelayCommand]
	public void SelectPopularIndex(int index)
	{
		if (index >= 0 && index < PopularGames.Count)
		{
			CurrentPopularIndex = index;
		}
	}

	[RelayCommand]
	public async Task OpenPopularGameAsync(PopularHeroGame? game)
	{
		if (game == null)
		{
			return;
		}
		ResetResults();
		_detailsCts?.Cancel();
		_detailsCts?.Dispose();
		CancellationTokenSource cts = (_detailsCts = new CancellationTokenSource());
		try
		{
			Details = await _api.GetDetailsAsync(game.AppId.ToString(), cts.Token);
			OnPropertyChanged("GenresText");
			FetchCommand.NotifyCanExecuteChanged();
		}
		catch (OperationCanceledException)
		{
		}
		catch
		{
			Details = null;
		}
	}

	public async Task LoadBrowseSectionsAsync()
	{
		await Task.WhenAll(LoadPopularGamesAsync(), LoadWeeklyTopSellersAsync(), LoadLatestMonthHitsAsync());
	}

	public async Task LoadWeeklyTopSellersAsync()
	{
		if (WeeklyTopSellers.Count > 0)
		{
			return;
		}
		foreach (StoreBrowseItem item in await _api.GetWeeklyTopSellersAsync())
		{
			if (!_hardware.IsBlacklisted(item.AppId) && !DataJackUIApiClient.IsKnownFreeOrExcluded(item.AppId) && SteamDelistedHelper.CheckDelistedFast(item.AppId) != true)
			{
				AddGameCardVm card = new AddGameCardVm(item.AppId, item.Name);
				_ = card.EnsureCoverAsync(_covers);
				WeeklyTopSellers.Add(card);
				if (WeeklyTopSellers.Count >= 10)
				{
					break;
				}
			}
		}
		OnPropertyChanged("HasWeeklyTopSellers");
		OnPropertyChanged("ShowWeeklyTopSellers");
	}

	public async Task LoadLatestMonthHitsAsync()
	{
		if (LatestMonthHits.Count > 0)
		{
			return;
		}
		foreach (StoreBrowseItem item in await _api.GetLatestMonthHitsAsync())
		{
			if (!_hardware.IsBlacklisted(item.AppId) && !DataJackUIApiClient.IsKnownFreeOrExcluded(item.AppId) && SteamDelistedHelper.CheckDelistedFast(item.AppId) != true)
			{
				AddGameCardVm card = new AddGameCardVm(item.AppId, item.Name);
				_ = card.EnsureCoverAsync(_covers);
				LatestMonthHits.Add(card);
				if (LatestMonthHits.Count >= 10)
				{
					break;
				}
			}
		}
		OnPropertyChanged("HasLatestMonthHits");
		OnPropertyChanged("ShowLatestMonthHits");
	}

	public async Task LoadPopularGamesAsync()
	{
		if (PopularGames.Count > 0)
		{
			return;
		}
		foreach (PopularHeroGame item in await _api.GetPopularGamesAsync())
		{
			if (!DataJackUIApiClient.IsKnownFreeOrExcluded(item.AppId))
			{
				PopularGames.Add(item);
				_ = EnsureHeroCachedAsync(item);
			}
		}
		OnPropertyChanged("HasPopularGames");
		OnPropertyChanged("CurrentPopularGame");
		OnPropertyChanged("ShowPopularCarousel");
		if (PopularGames.Count <= 0 || _carouselTimer != null)
		{
			return;
		}
		_carouselTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(6.0)
		};
		_carouselTimer.Tick += delegate
		{
			if (ShowPopularCarousel)
			{
				NextPopular();
			}
		};
		_carouselTimer.Start();
	}

	private async Task EnsureHeroCachedAsync(PopularHeroGame item)
	{
		if (!string.IsNullOrEmpty(item.LocalHero) && File.Exists(item.LocalHero))
		{
			return;
		}
		try
		{
			string? local = await _covers.EnsureHeroAsync(item.AppId, item.HeroImage);
			if (string.IsNullOrEmpty(local))
			{
				return;
			}
			Dispatcher? dispatcher = Application.Current?.Dispatcher;
			if (dispatcher != null && !dispatcher.CheckAccess())
			{
				dispatcher.Invoke(() => item.LocalHero = local);
			}
			else
			{
				item.LocalHero = local;
			}
		}
		catch
		{
		}
	}

	[RelayCommand]
	private async Task SelectFeaturedAsync(FeaturedItem item)
	{
		if ((object)item == null)
		{
			return;
		}
		ResetResults();
		_detailsCts?.Cancel();
		_detailsCts?.Dispose();
		CancellationTokenSource cts = (_detailsCts = new CancellationTokenSource());
		try
		{
			Details = await _api.GetDetailsAsync(item.AppId.ToString(), cts.Token);
			OnPropertyChanged("GenresText");
		}
		catch (OperationCanceledException)
		{
		}
		catch
		{
			Details = null;
		}
	}

	public async Task LoadFeaturedAsync()
	{
		if (TopSellers.Count > 0 || NewReleases.Count > 0)
		{
			return;
		}
		await _hardware.EnsureFreshAsync();
		var (top, fresh) = await _api.GetFeaturedAsync();
		foreach (SteamFeaturedItem i in top)
		{
			if (!_hardware.IsBlacklisted(i.Id))
			{
				TopSellers.Add(new FeaturedItem(i.Id, i.Name, i.LargeCapsuleImage));
			}
		}
		foreach (SteamFeaturedItem i2 in fresh)
		{
			if (!_hardware.IsBlacklisted(i2.Id))
			{
				NewReleases.Add(new FeaturedItem(i2.Id, i2.Name, i2.LargeCapsuleImage));
			}
		}
		OnPropertyChanged("HasTopSellers");
		OnPropertyChanged("HasNewReleases");
		OnPropertyChanged("ShowFeatured");
	}

	[RelayCommand]
	private void CloseResults()
	{
		SetFiltered(Array.Empty<AddGameCardVm>());
	}

	private bool CanFetch()
	{
		if (HasDetails && !IsChecking)
		{
			return !IsDelistedGame;
		}
		return false;
	}

	[RelayCommand(CanExecute = "CanFetch")]
	private async Task FetchAsync()
	{
		if (Details == null)
		{
			return;
		}
		bool flag = Details.IsDlc;
		if (flag)
		{
			flag = await PromptSignInIfGuestAsync(Strings.Add_SignIn_Dlc);
		}
		if (flag)
		{
			return;
		}
		ResetResults();
		IsChecking = true;
		IsCheckingProgressIndeterminate = true;
		CheckingProgress = 0.0;
		CheckingStatusLine = Strings.Add_Checking;
		try
		{
			if (Details.IsDlc)
			{
				await FetchDlcAsync();
			}
			else
			{
				await FetchGameAsync();
			}
		}
		catch (ApiException ex)
		{
			Error = ex.Message;
		}
		catch (Exception)
		{
			Error = Strings.Add_Err_Generic;
		}
		finally
		{
			IsChecking = false;
			CheckingStatusLine = null;
		}
	}

	private async Task FetchDlcAsync()
	{
		if (Details!.BaseAppId == null)
		{
			Error = Strings.Add_Err_BaseGame;
			return;
		}
		DlcInfo = await _api.GetDlcInfoAsync(Details.AppId.ToString(), Details.BaseAppId);
		DlcDepots.Clear();
		IEnumerable<DlcDepot>? enumerable = DlcInfo?.Depots.OrderByDescending((DlcDepot dlcDepot) => dlcDepot.Included);
		foreach (DlcDepot d in enumerable ?? Enumerable.Empty<DlcDepot>())
		{
			DlcDepots.Add(d);
		}
	}

	private async Task FetchGameAsync()
	{
		_triedFastFetchSources.Clear();
		Dictionary<string, string> source = await _api.CheckSourcesAsync(Details!.AppId.ToString());
		Sources.Clear();
		foreach (var (name, status) in source.OrderByDescending((KeyValuePair<string, string> kv) => SourceMeta.GetPriority(kv.Key)))
		{
			Sources.Add(new SourceRowViewModel(this, name, status));
		}
		SourceRowViewModel? best = (from s in Sources
			where s.CanDownload && !_triedFastFetchSources.Contains(s.Name)
			orderby SourceMeta.GetPriority(s.Name) descending
			select s).FirstOrDefault();
		if (best == null)
		{
			Error = Strings.Add_FastFetch_NoSource;
			return;
		}
		_triedFastFetchSources.Add(best.Name);
		_fastFetchSource = best.DisplayName;
		await DownloadFromSourceAsync(best);
	}

	public async Task RefreshStandardUsageAsync()
	{
		List<SourceRowViewModel> standardRows = Sources.Where((SourceRowViewModel s) => !s.NeedsKey).ToList();
		if (standardRows.Count == 0 || _auth.IsGuest)
		{
			return;
		}
		Task<StandardUsage?> usageTask = _api.GetStandardUsageAsync();
		Task<SupporterStatus?> supporterTask = _api.GetSupporterStatusAsync();
		await Task.WhenAll(usageTask, supporterTask);
		StandardUsage? usage = usageTask.Result;
		bool isSupporter = supporterTask.Result?.IsSupporter ?? false;
		foreach (SourceRowViewModel row in standardRows)
		{
			row.IsSupporter = isSupporter;
			if (usage is not null)
			{
				row.StatsText = (isSupporter ? $"{usage.Used} / {Strings.Add_Unlimited}" : $"{usage.Used}/{usage.Limit}");
			}
		}
	}

	public async Task<DownloadItem?> DownloadFromSourceAsync(SourceRowViewModel source)
	{
		if (Details == null)
		{
			return null;
		}
		if (await PromptSignInIfGuestAsync(Strings.Add_SignIn_Download))
		{
			return null;
		}
		long appId = Details.AppId;
		string gameName = Details.Name;
		Task<bool> isDenuvoTask = CheckIsDenuvoAsync(appId);
		Task<bool> isUnlockedTask = _payment.IsAppUnlockedAsync(appId);
		await Task.WhenAll<bool>(isDenuvoTask, isUnlockedTask);
		bool isDenuvo = isDenuvoTask.Result;
		if (!isUnlockedTask.Result)
		{
			ShowPaymentModal(appId, gameName, isDenuvo, async delegate
			{
				EnqueueSourceDownload(source, appId, gameName);
				await Task.CompletedTask;
			});
			return null;
		}
		return EnqueueSourceDownload(source, appId, gameName);
	}

	private DownloadItem EnqueueSourceDownload(SourceRowViewModel source, long appId, string gameName)
	{
		Error = null;
		LastDownload = null;
		InstallStatus = null;
		bool needsKey = source.NeedsKey;
		DownloadJob job = _jobs.CreateManifestJob(appId, gameName, source.Name, needsKey, _silentInstall ? null : ((Func<DownloadedFile, DownloadItem, CancellationToken, Task<bool>>)((DownloadedFile file, DownloadItem _, CancellationToken ct) => ConfirmOverwriteAsync(file, appId, gameName, ct))), delegate(DownloadItem item, JobResult? result)
		{
			OnManifestFinished(item, result, needsKey);
		}, delegate
		{
			NavigateToGame?.Invoke(appId);
		});
		return _lastEnqueued = (source.QueueItem = _queue.Enqueue(job));
	}

	[RelayCommand]
	private async Task GenerateDlcAsync()
	{
		if (Details?.BaseAppId == null || await PromptSignInIfGuestAsync(Strings.Add_SignIn_Download))
		{
			return;
		}
		long appId = Details.AppId;
		string gameName = Details.Name;
		bool isDenuvo = await CheckIsDenuvoAsync(appId);
		if (!(await _payment.IsAppUnlockedAsync(appId)))
		{
			ShowPaymentModal(appId, gameName, isDenuvo, async delegate
			{
				EnqueueDlcDownload(appId, Details.BaseAppId, gameName);
				await Task.CompletedTask;
			});
		}
		else
		{
			EnqueueDlcDownload(appId, Details.BaseAppId, gameName);
		}
	}

	private void EnqueueDlcDownload(long appId, string baseAppId, string gameName)
	{
		Error = null;
		LastDownload = null;
		InstallStatus = null;
		DownloadJob job = _jobs.CreateDlcJob(appId, baseAppId, gameName, delegate(DownloadItem item, JobResult? result)
		{
			OnManifestFinished(item, result, needsKey: false);
		}, delegate
		{
			NavigateToGame?.Invoke(appId);
		});
		DlcQueueItem = (_lastEnqueued = _queue.Enqueue(job));
	}

	private void OnManifestFinished(DownloadItem item, JobResult? result, bool needsKey)
	{
		_installedAppId = item.AppId;
		if (((result is null && item.Status == DownloadStatus.Failed) || (result is not null && !result.Ok)) && item.Status != DownloadStatus.Cancelled)
		{
			SourceRowViewModel? nextSource = (from s in Sources
				where s.CanDownload && !_triedFastFetchSources.Contains(s.Name)
				orderby SourceMeta.GetPriority(s.Name) descending
				select s).FirstOrDefault();
			if (nextSource != null)
			{
				_triedFastFetchSources.Add(nextSource.Name);
				_fastFetchSource = nextSource.DisplayName;
				_ = DownloadFromSourceAsync(nextSource);
				return;
			}
		}
		if (result is null)
		{
			if (item.Status == DownloadStatus.Failed)
			{
				Error = item.Message;
			}
			else
			{
				InstallStatus = item.Message;
				InstallFailed = false;
			}
		}
		else
		{
			if (result.Ok)
			{
				InstallFailed = false;
				InstallStatus = null;
				string gameName = Details?.Name ?? item.Title;
				Match dlcMatch = Regex.Match(result.Message ?? "", "(\\d+)\\s+DLC", RegexOptions.IgnoreCase);
				int parsedDlc;
				int dlcCount = ((dlcMatch.Success && int.TryParse(dlcMatch.Groups[1].Value, out parsedDlc)) ? parsedDlc : 0);
				string addedMsg = ((dlcCount > 0) ? $"{gameName} is added with {dlcCount} DLC" : (gameName + " is added"));
				_toast.Show("Game Added", addedMsg);
			}
			else
			{
				InstallFailed = true;
				InstallStatus = result.Message;
			}
			_fastFetchSource = null;
		}
		_ = RefreshStandardUsageAsync();
	}

	private async Task<bool> ConfirmOverwriteAsync(DownloadedFile file, long appId, string gameName, CancellationToken ct)
	{
		string? existing = _installer.ReadInstalledLua(appId);
		if (existing == null)
		{
			return true;
		}
		await _confirmGate.WaitAsync(ct);
		try
		{
			LuaContents? oldLua = LuaFileParser.Parse(existing, appId);
			LuaContents? newLua = ExtractLuaFromZip(file.FilePath, appId);
			if (newLua is null)
			{
				return true;
			}
			LuaDiff diff = LuaFileParser.Diff(oldLua, newLua);
			TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			await Application.Current.Dispatcher.InvokeAsync((Func<Task>)async delegate
			{
				await _appList.EnsureLoadedAsync();
				IReadOnlyDictionary<long, ContentDepot> depotsById = await BuildDepotLookupAsync(appId);
				_depotsById = depotsById;
				DiffAdded = diff.Added.Select(ToDiffRow).ToList();
				DiffRemoved = diff.Removed.Select(ToDiffRow).ToList();
				ConfirmTitle = string.Format(Strings.Add_Confirm_Replace, gameName);
				ConfirmNoChanges = (diff.HasChanges ? null : Strings.Add_Confirm_NoChanges);
				_pendingConfirm = tcs;
				IsConfirmingOverwrite = true;
				List<long> unnamed = (from e in diff.Added.Concat(diff.Removed)
					where DiffDisplayName(e) == null
					select e.Id).Distinct().ToList();
				if (unnamed.Count > 0)
				{
					await Parallel.ForEachAsync(unnamed, new ParallelOptions
					{
						MaxDegreeOfParallelism = 4
					}, async delegate(long id, CancellationToken _)
					{
						await _appInfo.ResolveAsync(id);
					});
					if (IsConfirmingOverwrite && _pendingConfirm == tcs)
					{
						DiffAdded = diff.Added.Select(ToDiffRow).ToList();
						DiffRemoved = diff.Removed.Select(ToDiffRow).ToList();
					}
				}
			});
			bool result;
			await using (ct.Register(delegate
			{
				tcs.TrySetResult(result: false);
			}))
			{
				bool answer = await tcs.Task;
				await Application.Current.Dispatcher.InvokeAsync(delegate
				{
					if (_pendingConfirm == tcs)
					{
						_pendingConfirm = null;
						IsConfirmingOverwrite = false;
					}
				});
				result = answer;
			}
			return result;
		}
		finally
		{
			_confirmGate.Release();
		}
	}

	[RelayCommand]
	private void ConfirmOverwrite()
	{
		IsConfirmingOverwrite = false;
		_pendingConfirm?.TrySetResult(result: true);
	}

	[RelayCommand]
	private void CancelOverwrite()
	{
		IsConfirmingOverwrite = false;
		_pendingConfirm?.TrySetResult(result: false);
	}

	private async Task<IReadOnlyDictionary<long, ContentDepot>> BuildDepotLookupAsync(long appId)
	{
		Dictionary<long, ContentDepot> map = new Dictionary<long, ContentDepot>();
		AppDepotInfo? info = await _depotInfo.GetAsync(appId);
		if (info is null)
		{
			return map;
		}
		foreach (ContentDepot d in info.Depots)
		{
			map[d.Id] = d;
			long? dlcAppId = d.DlcAppId;
			if (dlcAppId.HasValue)
			{
				long dlc = dlcAppId.GetValueOrDefault();
				map[dlc] = d;
			}
		}
		return map;
	}

	private string? DiffDisplayName(LuaEntry e)
	{
		long? num = _depotsById.GetValueOrDefault(e.Id)?.DlcAppId;
		if (num.HasValue)
		{
			long dlc = num.GetValueOrDefault();
			string? steamName = _appList.GetName(dlc) ?? _appInfo.GetCached(dlc)?.Name;
			if (steamName != null)
			{
				return steamName;
			}
		}
		return _appList.GetName(e.Id) ?? _appInfo.GetCached(e.Id)?.Name ?? e.Comment;
	}

	private DiffRow ToDiffRow(LuaEntry e)
	{
		ContentDepot? d = _depotsById.GetValueOrDefault(e.Id);
		bool isDlc = d?.IsDlc ?? false;
		bool isShared = d?.IsShared ?? false;
		string? title = DiffDisplayName(e) ?? GetFallbackTitle(e, d, isDlc, isShared);
		List<string> meta = new List<string> { e.Id.ToString() };
		if (d is not null && d.Size > 0)
		{
			meta.Add(FormatSize(d.Size));
		}
		if (!string.IsNullOrWhiteSpace(d?.Os))
		{
			meta.Add(PrettyOs(d.Os));
		}
		if (!string.IsNullOrWhiteSpace(d?.Language))
		{
			meta.Add(d.Language);
		}
		long? num = d?.DlcAppId;
		object obj;
		if (num.HasValue)
		{
			long dlcId = num.GetValueOrDefault();
			obj = $"https://steamdb.info/app/{dlcId}/";
		}
		else
		{
			obj = $"https://steamdb.info/depot/{e.Id}/";
		}
		string url = (string)obj;
		return new DiffRow(title, string.Join("  ·  ", meta), isDlc, isShared, url);
	}

	private static string GetFallbackTitle(LuaEntry e, ContentDepot? d, bool isDlc, bool isShared)
	{
		if (isDlc)
		{
			return string.Format(Strings.Manage_DlcName, d!.DlcAppId);
		}
		if (isShared)
		{
			return Strings.Manage_SharedDepot;
		}
		if (e.HasKey)
		{
			return Strings.Manage_Depot;
		}
		return string.Format(Strings.Manage_DlcName, e.Id);
	}

	[RelayCommand]
	private static void OpenSteamDb(DiffRow row)
	{
		SteamService.OpenUrl(row.SteamDbUrl);
	}

	private static string FormatSize(long bytes)
	{
		if (bytes <= 0)
		{
			return "";
		}
		double gb = (double)bytes / 1024.0 / 1024.0 / 1024.0;
		if (!(gb >= 1.0))
		{
			return $"{(double)bytes / 1024.0 / 1024.0:0.#} MB";
		}
		return $"{gb:0.##} GB";
	}

	private static string PrettyOs(string os)
	{
		switch (os)
		{
		case "windows":
			return "Windows";
		case "macos":
		case "macosx":
			return "macOS";
		case "linux":
			return "Linux";
		default:
			return os;
		}
	}

	private static LuaContents? ExtractLuaFromZip(string zipPath, long appId)
	{
		try
		{
			if (!ManifestJobFactory.IsZip(zipPath))
			{
				return LuaFileParser.Parse(zipPath, appId);
			}
			using ZipArchive archive = ZipFile.OpenRead(zipPath);
			ZipArchiveEntry? luaEntry = archive.Entries.FirstOrDefault((ZipArchiveEntry e) => e.Name.EndsWith(".lua", StringComparison.OrdinalIgnoreCase));
			if (luaEntry == null)
			{
				return null;
			}
			string tmp = Path.Combine(Path.GetTempPath(), $"datajackui_diff_{appId}_{Guid.NewGuid():N}.lua");
			luaEntry.ExtractToFile(tmp, overwrite: true);
			try
			{
				return LuaFileParser.Parse(tmp, appId);
			}
			finally
			{
				try
				{
					File.Delete(tmp);
				}
				catch
				{
				}
			}
		}
		catch
		{
			return null;
		}
	}

	[RelayCommand]
	private void RevealInstalled()
	{
		long? num = _installedAppId ?? Details?.AppId;
		if (num.HasValue)
		{
			long appId = num.GetValueOrDefault();
			NavigateToGame?.Invoke(appId);
		}
	}

	[RelayCommand]
	private void OpenFixes()
	{
		NavigateToFixes?.Invoke(Details?.Name);
	}

	private void ResetResults()
	{
		Sources.Clear();
		SourcesLoaded = false;
		DlcInfo = null;
		DlcDepots.Clear();
		Error = null;
		LastDownload = null;
		_fastFetchSource = null;
		_triedFastFetchSources.Clear();
	}

	private static string? ExtractAppId(string input)
	{
		string trimmed = input.Trim();
		if (Regex.IsMatch(trimmed, "^\\d{5,}$"))
		{
			return trimmed;
		}
		Match m = Regex.Match(trimmed, "/app/(\\d+)", RegexOptions.IgnoreCase);
		if (!m.Success)
		{
			return null;
		}
		return m.Groups[1].Value;
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSearchTextChanged(string value)
	{
		if (!_suppressSearch)
		{
			ResetResults();
			Details = null;
			if (string.IsNullOrWhiteSpace(value))
			{
				_searchCts?.Cancel();
				SetFiltered(Array.Empty<AddGameCardVm>());
				InstallStatus = null;
				Error = null;
				IsSearching = false;
			}
			else
			{
				_ = SearchDebouncedAsync(value);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnFastFetchChanged(bool value)
	{
		_settings.FastFetch = value;
	}
}
