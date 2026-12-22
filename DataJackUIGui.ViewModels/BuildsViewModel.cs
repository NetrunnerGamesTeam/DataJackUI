using System;
using System.CodeDom.Compiler;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;
using DataJackUIGui.Services.Downloads;
using Microsoft.Win32;

namespace DataJackUIGui.ViewModels;

public class BuildsViewModel : PagedListViewModel<LuaTileViewModel>
{
	public class DepotPickRow : ObservableObject
	{
		[ObservableProperty]
		private bool _isSelected;

		public required long DepotId { get; init; }

		public required string Title { get; init; }

		public required string Meta { get; init; }

		public required long Size { get; init; }

		public string? ManifestId { get; init; }

		public string? ManifestPath { get; init; }

		public bool NeedsFetch => ManifestPath == null;

		public string? BlockReason { get; init; }

		public bool CanDownload => BlockReason == null;

		public string? Os { get; init; }

		public string? Language { get; init; }

		public bool IsOtherPlatform
		{
			get
			{
				string? os = Os;
				if (os != null && os.Length > 0)
				{
					return !Os!.Contains("windows", StringComparison.OrdinalIgnoreCase);
				}
				return false;
			}
		}

		public bool IsShared => FromAppId.HasValue;

		public bool IsDlc { get; init; }

		public long? FromAppId { get; init; }

		[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
		[ExcludeFromCodeCoverage]
		public bool IsSelected
		{
			get
			{
				return _isSelected;
			}
			set
			{
				if (!EqualityComparer<bool>.Default.Equals(_isSelected, value))
				{
					OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsSelected);
					_isSelected = value;
					OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsSelected);
				}
			}
		}
	}

	private readonly SteamService _steam;

	private readonly LuaVault _vault;

	private readonly SteamAppListCache _appList;

	private readonly SteamAppInfoCache _appInfo;

	private readonly CoverCache _covers;

	private readonly SteamDepotInfo _depotInfo;

	private readonly ToastService _toast;

	private readonly SettingsService _settings;

	private List<LuaTileViewModel> _allGames = new List<LuaTileViewModel>();

	private long _depotLoadToken;

	private readonly DepotDownloaderService _depotTool;

	private readonly DownloadQueue _queue;

	private readonly ManifestJobFactory _jobs;

	private readonly SteamLibraryService _library;

	private readonly HardwareAppIdService _hardware;

	private readonly DataJackUIApiClient? _api;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsDepotsTab")]
	private int _selectedTab;

	[ObservableProperty]
	private string _searchText = "";

	[ObservableProperty]
	private LuaTileViewModel? _selectedGame;

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasSelection")]
	private LuaTileViewModel? _activeGame;

	private Task? _loading;

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanApply")]
	[NotifyPropertyChangedFor("CanDelete")]
	[NotifyPropertyChangedFor("CanRename")]
	private VariantRowViewModel? _selectedVariant;

	private bool _suppressDepotReload;

	[ObservableProperty]
	private string? _latestBuildLabel;

	private bool _refreshingVariants;

	[ObservableProperty]
	private bool _isRenaming;

	[ObservableProperty]
	private string _renameText = "";

	[ObservableProperty]
	private bool _isEditing;

	[ObservableProperty]
	private string _editorText = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsBrowseMode")]
	private bool _isSelectMode;

	[ObservableProperty]
	private IReadOnlyList<DepotPickRow> _depotPicks = Array.Empty<DepotPickRow>();

	[ObservableProperty]
	private string _depotOutDir = "";

	[ObservableProperty]
	private long? _freeBytes;

	[ObservableProperty]
	private bool _isLoadingDepots;

	[ObservableProperty]
	private string? _depotError;

	[ObservableProperty]
	private bool _editingInactiveBuild;

	private IReadOnlyList<DepotRow> _allInLua = Array.Empty<DepotRow>();

	private IReadOnlyList<DepotRow> _allMissing = Array.Empty<DepotRow>();

	private IReadOnlyList<DepotRow> _allUnknown = Array.Empty<DepotRow>();

	[ObservableProperty]
	private IReadOnlyList<DepotRow> _inLua = Array.Empty<DepotRow>();

	[ObservableProperty]
	private IReadOnlyList<DepotRow> _missing = Array.Empty<DepotRow>();

	[ObservableProperty]
	private IReadOnlyList<DepotRow> _unknown = Array.Empty<DepotRow>();

	[ObservableProperty]
	private string _depotSearchText = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor("InLuaToggleLabel")]
	private bool _isInLuaExpanded = true;

	[ObservableProperty]
	[NotifyPropertyChangedFor("MissingToggleLabel")]
	private bool _isMissingExpanded = true;

	[ObservableProperty]
	[NotifyPropertyChangedFor("UnknownToggleLabel")]
	private bool _isUnknownExpanded;

	[ObservableProperty]
	private string _customBuildId = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanLockBuildId")]
	private bool _isLockingBuildId;

	[ObservableProperty]
	private string _customDepotId = "";

	[ObservableProperty]
	private string _customManifestId = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanLockCustomManifest")]
	private bool _isLockingCustomManifest;

	[ObservableProperty]
	private string _workshopInput = "";

	[ObservableProperty]
	private bool _isLoadingWorkshop;

	[ObservableProperty]
	private string? _workshopError;

	[ObservableProperty]
	private DataJackUIApiClient.WorkshopItemInfo? _workshopItem;

	private static readonly HashSet<string> SteamLanguageCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"arabic", "bulgarian", "schinese", "tchinese", "czech", "danish", "dutch", "english", "finnish", "french",
		"german", "greek", "hungarian", "indonesian", "italian", "japanese", "koreana", "norwegian", "polish", "portuguese",
		"brazilian", "romanian", "russian", "spanish", "latam", "swedish", "thai", "turkish", "ukrainian", "vietnamese"
	};

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? openInManageCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? refreshCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? applyCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? deleteVariantCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? startRenameCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? commitRenameCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? cancelRenameCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? editCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? cancelEditCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? saveEditCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? saveInPlaceCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? saveAsPresetCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? changeDepotFolderCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? startDepotDownloadCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? cancelDepotDownloadCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? selectAllDepotsCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? confirmDepotDownloadCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? toggleInLuaCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? toggleMissingCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? toggleUnknownCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<DepotRow>? openSteamDbCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand? copyAppIdCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? lookupWorkshopCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? downloadWorkshopManifestCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? lockBuildIdCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<DepotRow>? selectDepotForLockCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? lockCustomManifestCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<DepotRow>? toggleLockCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private RelayCommand<DepotRow>? toggleEnabledCommand;

	public GameToolsViewModel Tools { get; }

	public bool IsDepotsTab => SelectedTab == 0;

	public bool HasSelection => ActiveGame != null;

	public Action<long>? NavigateToManage { get; set; }

	public ObservableCollection<VariantRowViewModel> Variants { get; } = new ObservableCollection<VariantRowViewModel>();

	private bool SelectionDescribesLive
	{
		get
		{
			VariantRowViewModel? selectedVariant = SelectedVariant;
			if (selectedVariant == null || selectedVariant.IsActive)
			{
				return true;
			}
			return false;
		}
	}

	public bool CanApply
	{
		get
		{
			VariantRowViewModel? selectedVariant = SelectedVariant;
			if (selectedVariant != null)
			{
				return !selectedVariant.IsActive;
			}
			return false;
		}
	}

	public bool CanDelete
	{
		get
		{
			VariantRowViewModel? selectedVariant = SelectedVariant;
			if (selectedVariant != null)
			{
				return !selectedVariant.IsActive;
			}
			return false;
		}
	}

	public bool CanRename => SelectedVariant != null;

	public LuaVariant? EditBaseVariant
	{
		get
		{
			LuaTileViewModel? g = ActiveGame;
			if (g != null)
			{
				string? h = _vault.GetEditBase(g.AppId);
				if (h != null)
				{
					return _vault.GetVariants(g.AppId).FirstOrDefault((LuaVariant v) => v.Hash == h);
				}
			}
			return null;
		}
	}

	public bool HasEditBase => EditBaseVariant is not null;

	public string SaveInPlaceLabel
	{
		get
		{
			LuaVariant? v = EditBaseVariant;
			if (v is null)
			{
				return Strings.Builds_Action_SaveAsPreset;
			}
			return string.Format(Strings.Builds_Action_SaveTo, v.DisplayLabel);
		}
	}

	public bool IsBrowseMode => !IsSelectMode;

	public string DownloadConfirmLabel => string.Format(Strings.Builds_Select_Confirm, DepotPicks.Count((DepotPickRow p) => p.IsSelected), ByteFormat.Size(DepotPicks.Where((DepotPickRow p) => p.IsSelected).Sum((DepotPickRow p) => p.Size)));

	public bool HasDepotSelection => DepotPicks.Any((DepotPickRow p) => p.IsSelected);

	public long RequiredBytes => DepotPicks.Where((DepotPickRow p) => p != null && p.IsSelected && p.CanDownload).Sum((DepotPickRow p) => p.Size);

	public bool HasEnoughSpace
	{
		get
		{
			long? freeBytes = FreeBytes;
			if (freeBytes.HasValue)
			{
				long free = freeBytes.GetValueOrDefault();
				return free >= RequiredBytes;
			}
			return true;
		}
	}

	public string SpaceLabel
	{
		get
		{
			long? freeBytes = FreeBytes;
			if (freeBytes.HasValue)
			{
				long free = freeBytes.GetValueOrDefault();
				return string.Format(Strings.Builds_Select_Space, ByteFormat.Size(RequiredBytes), ByteFormat.Size(free), DepotDownloaderService.DriveOf(DepotOutDir));
			}
			return "";
		}
	}

	public Action? RequestShowDownloads { get; set; }

	public bool HasNoDepotMatches
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(DepotSearchText) && !IsLoadingDepots && InLua.Count == 0 && Missing.Count == 0)
			{
				return Unknown.Count == 0;
			}
			return false;
		}
	}

	public int InLuaCount => InLua.Count;

	public int MissingCount => Missing.Count;

	public int UnknownCount => Unknown.Count;

	public bool HasInLua => InLua.Count > 0;

	public bool HasMissing => Missing.Count > 0;

	public bool HasUnknown => Unknown.Count > 0;

	public string InLuaToggleLabel => (IsInLuaExpanded ? "▾" : "▸") + " " + Strings.Manage_Toggle_InLua;

	public string MissingToggleLabel => (IsMissingExpanded ? "▾" : "▸") + " " + Strings.Manage_Toggle_Missing;

	public string UnknownToggleLabel => (IsUnknownExpanded ? "▾" : "▸") + " " + Strings.Manage_Toggle_Unknown;

	public bool CanLockBuildId => !IsLockingBuildId;

	public bool CanLockCustomManifest => !IsLockingCustomManifest;

	public bool HasWorkshopItem => WorkshopItem is not null;

	public bool IsWorkshopManifestType => string.Equals(WorkshopItem?.Type, "manifest", StringComparison.OrdinalIgnoreCase);

	public string WorkshopSizeText
	{
		get
		{
			DataJackUIApiClient.WorkshopItemInfo? workshopItem = WorkshopItem;
			if (workshopItem is null || workshopItem.SizeBytes <= 0)
			{
				return "Unknown";
			}
			return ByteFormat.Size(WorkshopItem!.SizeBytes);
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public int SelectedTab
	{
		get
		{
			return _selectedTab;
		}
		set
		{
			if (!EqualityComparer<int>.Default.Equals(_selectedTab, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedTab);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsDepotsTab);
				_selectedTab = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedTab);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsDepotsTab);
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
				_searchText = value;
				OnSearchTextChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SearchText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public LuaTileViewModel? SelectedGame
	{
		get
		{
			return _selectedGame;
		}
		set
		{
			if (!EqualityComparer<LuaTileViewModel>.Default.Equals(_selectedGame, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedGame);
				_selectedGame = value;
				OnSelectedGameChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedGame);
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
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ActiveGame);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasSelection);
				_activeGame = value;
				OnActiveGameChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ActiveGame);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasSelection);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public VariantRowViewModel? SelectedVariant
	{
		get
		{
			return _selectedVariant;
		}
		set
		{
			if (!EqualityComparer<VariantRowViewModel>.Default.Equals(_selectedVariant, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SelectedVariant);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanApply);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanDelete);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanRename);
				_selectedVariant = value;
				OnSelectedVariantChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SelectedVariant);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanApply);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanDelete);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanRename);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? LatestBuildLabel
	{
		get
		{
			return _latestBuildLabel;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_latestBuildLabel, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.LatestBuildLabel);
				_latestBuildLabel = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.LatestBuildLabel);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsRenaming
	{
		get
		{
			return _isRenaming;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isRenaming, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsRenaming);
				_isRenaming = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsRenaming);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string RenameText
	{
		get
		{
			return _renameText;
		}
		[MemberNotNull("_renameText")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_renameText, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.RenameText);
				_renameText = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.RenameText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsEditing
	{
		get
		{
			return _isEditing;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isEditing, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsEditing);
				_isEditing = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsEditing);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string EditorText
	{
		get
		{
			return _editorText;
		}
		[MemberNotNull("_editorText")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_editorText, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.EditorText);
				_editorText = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.EditorText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsSelectMode
	{
		get
		{
			return _isSelectMode;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isSelectMode, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsSelectMode);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsBrowseMode);
				_isSelectMode = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsSelectMode);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsBrowseMode);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IReadOnlyList<DepotPickRow> DepotPicks
	{
		get
		{
			return _depotPicks;
		}
		[MemberNotNull("_depotPicks")]
		set
		{
			if (!EqualityComparer<IReadOnlyList<DepotPickRow>>.Default.Equals(_depotPicks, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DepotPicks);
				_depotPicks = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DepotPicks);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string DepotOutDir
	{
		get
		{
			return _depotOutDir;
		}
		[MemberNotNull("_depotOutDir")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_depotOutDir, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DepotOutDir);
				_depotOutDir = value;
				OnDepotOutDirChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DepotOutDir);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public long? FreeBytes
	{
		get
		{
			return _freeBytes;
		}
		set
		{
			if (!EqualityComparer<long?>.Default.Equals(_freeBytes, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.FreeBytes);
				_freeBytes = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.FreeBytes);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsLoadingDepots
	{
		get
		{
			return _isLoadingDepots;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isLoadingDepots, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsLoadingDepots);
				_isLoadingDepots = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsLoadingDepots);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? DepotError
	{
		get
		{
			return _depotError;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_depotError, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DepotError);
				_depotError = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DepotError);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EditingInactiveBuild
	{
		get
		{
			return _editingInactiveBuild;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_editingInactiveBuild, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.EditingInactiveBuild);
				_editingInactiveBuild = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.EditingInactiveBuild);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IReadOnlyList<DepotRow> InLua
	{
		get
		{
			return _inLua;
		}
		[MemberNotNull("_inLua")]
		set
		{
			if (!EqualityComparer<IReadOnlyList<DepotRow>>.Default.Equals(_inLua, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.InLua);
				_inLua = value;
				OnInLuaChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.InLua);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IReadOnlyList<DepotRow> Missing
	{
		get
		{
			return _missing;
		}
		[MemberNotNull("_missing")]
		set
		{
			if (!EqualityComparer<IReadOnlyList<DepotRow>>.Default.Equals(_missing, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Missing);
				_missing = value;
				OnMissingChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Missing);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IReadOnlyList<DepotRow> Unknown
	{
		get
		{
			return _unknown;
		}
		[MemberNotNull("_unknown")]
		set
		{
			if (!EqualityComparer<IReadOnlyList<DepotRow>>.Default.Equals(_unknown, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Unknown);
				_unknown = value;
				OnUnknownChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Unknown);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string DepotSearchText
	{
		get
		{
			return _depotSearchText;
		}
		[MemberNotNull("_depotSearchText")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_depotSearchText, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DepotSearchText);
				_depotSearchText = value;
				OnDepotSearchTextChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DepotSearchText);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsInLuaExpanded
	{
		get
		{
			return _isInLuaExpanded;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isInLuaExpanded, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsInLuaExpanded);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.InLuaToggleLabel);
				_isInLuaExpanded = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsInLuaExpanded);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.InLuaToggleLabel);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsMissingExpanded
	{
		get
		{
			return _isMissingExpanded;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isMissingExpanded, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsMissingExpanded);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.MissingToggleLabel);
				_isMissingExpanded = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsMissingExpanded);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.MissingToggleLabel);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsUnknownExpanded
	{
		get
		{
			return _isUnknownExpanded;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isUnknownExpanded, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsUnknownExpanded);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.UnknownToggleLabel);
				_isUnknownExpanded = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsUnknownExpanded);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.UnknownToggleLabel);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string CustomBuildId
	{
		get
		{
			return _customBuildId;
		}
		[MemberNotNull("_customBuildId")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_customBuildId, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CustomBuildId);
				_customBuildId = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CustomBuildId);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsLockingBuildId
	{
		get
		{
			return _isLockingBuildId;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isLockingBuildId, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsLockingBuildId);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanLockBuildId);
				_isLockingBuildId = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsLockingBuildId);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanLockBuildId);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string CustomDepotId
	{
		get
		{
			return _customDepotId;
		}
		[MemberNotNull("_customDepotId")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_customDepotId, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CustomDepotId);
				_customDepotId = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CustomDepotId);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string CustomManifestId
	{
		get
		{
			return _customManifestId;
		}
		[MemberNotNull("_customManifestId")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_customManifestId, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CustomManifestId);
				_customManifestId = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CustomManifestId);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsLockingCustomManifest
	{
		get
		{
			return _isLockingCustomManifest;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isLockingCustomManifest, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsLockingCustomManifest);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanLockCustomManifest);
				_isLockingCustomManifest = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsLockingCustomManifest);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanLockCustomManifest);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string WorkshopInput
	{
		get
		{
			return _workshopInput;
		}
		[MemberNotNull("_workshopInput")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_workshopInput, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.WorkshopInput);
				_workshopInput = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.WorkshopInput);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsLoadingWorkshop
	{
		get
		{
			return _isLoadingWorkshop;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isLoadingWorkshop, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsLoadingWorkshop);
				_isLoadingWorkshop = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsLoadingWorkshop);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? WorkshopError
	{
		get
		{
			return _workshopError;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_workshopError, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.WorkshopError);
				_workshopError = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.WorkshopError);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public DataJackUIApiClient.WorkshopItemInfo? WorkshopItem
	{
		get
		{
			return _workshopItem;
		}
		set
		{
			if (!EqualityComparer<DataJackUIApiClient.WorkshopItemInfo>.Default.Equals(_workshopItem, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.WorkshopItem);
				_workshopItem = value;
				OnWorkshopItemChanged(value);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.WorkshopItem);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand OpenInManageCommand => openInManageCommand ?? (openInManageCommand = new RelayCommand(OpenInManage));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand RefreshCommand => refreshCommand ?? (refreshCommand = new AsyncRelayCommand(Refresh));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ApplyCommand => applyCommand ?? (applyCommand = new RelayCommand(Apply));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand DeleteVariantCommand => deleteVariantCommand ?? (deleteVariantCommand = new AsyncRelayCommand(DeleteVariant));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand StartRenameCommand => startRenameCommand ?? (startRenameCommand = new RelayCommand(StartRename));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CommitRenameCommand => commitRenameCommand ?? (commitRenameCommand = new RelayCommand(CommitRename));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CancelRenameCommand => cancelRenameCommand ?? (cancelRenameCommand = new RelayCommand(CancelRename));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand EditCommand => editCommand ?? (editCommand = new RelayCommand(Edit));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CancelEditCommand => cancelEditCommand ?? (cancelEditCommand = new RelayCommand(CancelEdit));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand SaveEditCommand => saveEditCommand ?? (saveEditCommand = new RelayCommand(SaveEdit));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand SaveInPlaceCommand => saveInPlaceCommand ?? (saveInPlaceCommand = new RelayCommand(SaveInPlace));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand SaveAsPresetCommand => saveAsPresetCommand ?? (saveAsPresetCommand = new RelayCommand(SaveAsPreset));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ChangeDepotFolderCommand => changeDepotFolderCommand ?? (changeDepotFolderCommand = new RelayCommand(ChangeDepotFolder));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand StartDepotDownloadCommand => startDepotDownloadCommand ?? (startDepotDownloadCommand = new RelayCommand(StartDepotDownload));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CancelDepotDownloadCommand => cancelDepotDownloadCommand ?? (cancelDepotDownloadCommand = new RelayCommand(CancelDepotDownload));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand SelectAllDepotsCommand => selectAllDepotsCommand ?? (selectAllDepotsCommand = new RelayCommand(SelectAllDepots));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ConfirmDepotDownloadCommand => confirmDepotDownloadCommand ?? (confirmDepotDownloadCommand = new RelayCommand(ConfirmDepotDownload));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ToggleInLuaCommand => toggleInLuaCommand ?? (toggleInLuaCommand = new RelayCommand(ToggleInLua));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ToggleMissingCommand => toggleMissingCommand ?? (toggleMissingCommand = new RelayCommand(ToggleMissing));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand ToggleUnknownCommand => toggleUnknownCommand ?? (toggleUnknownCommand = new RelayCommand(ToggleUnknown));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<DepotRow> OpenSteamDbCommand => openSteamDbCommand ?? (openSteamDbCommand = new RelayCommand<DepotRow>(OpenSteamDb!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand CopyAppIdCommand => copyAppIdCommand ?? (copyAppIdCommand = new RelayCommand(CopyAppId));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand LookupWorkshopCommand => lookupWorkshopCommand ?? (lookupWorkshopCommand = new AsyncRelayCommand(LookupWorkshopAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand DownloadWorkshopManifestCommand => downloadWorkshopManifestCommand ?? (downloadWorkshopManifestCommand = new AsyncRelayCommand(DownloadWorkshopManifestAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand LockBuildIdCommand => lockBuildIdCommand ?? (lockBuildIdCommand = new AsyncRelayCommand(LockBuildIdAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<DepotRow> SelectDepotForLockCommand => selectDepotForLockCommand ?? (selectDepotForLockCommand = new RelayCommand<DepotRow>(SelectDepotForLock!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand LockCustomManifestCommand => lockCustomManifestCommand ?? (lockCustomManifestCommand = new AsyncRelayCommand(LockCustomManifestAsync));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<DepotRow> ToggleLockCommand => toggleLockCommand ?? (toggleLockCommand = new RelayCommand<DepotRow>(ToggleLock!));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IRelayCommand<DepotRow> ToggleEnabledCommand => toggleEnabledCommand ?? (toggleEnabledCommand = new RelayCommand<DepotRow>(ToggleEnabled!));

	public BuildsViewModel(SteamService steam, LuaVault vault, SteamAppListCache appList, SteamAppInfoCache appInfo, CoverCache covers, SteamDepotInfo depotInfo, ToastService toast, SettingsService settings, DepotDownloaderService depotTool, DownloadQueue queue, ManifestJobFactory jobs, SteamLibraryService library, HardwareAppIdService hardware, GameToolsViewModel tools, DataJackUIApiClient? api = null)
	{
		Tools = tools;
		_api = api;
		_depotTool = depotTool;
		_queue = queue;
		_jobs = jobs;
		_library = library;
		_hardware = hardware;
		_steam = steam;
		_vault = vault;
		_appList = appList;
		_appInfo = appInfo;
		_covers = covers;
		_depotInfo = depotInfo;
		_toast = toast;
		_settings = settings;
		base.PageSizeOptions.Clear();
		string[] array = new string[5] { "10", "17", "25", "50", "All" };
		foreach (string option in array)
		{
			base.PageSizeOptions.Add(option);
		}
		InitPageSize(settings.BuildsPageSize);
		if (!base.PageSizeOptions.Contains(base.SelectedPageSize))
		{
			base.SelectedPageSize = "10";
		}
		_vault.VaultChanged += delegate(long appId)
		{
			OnUi(delegate
			{
				LuaTileViewModel? activeGame = ActiveGame;
				if (activeGame != null && activeGame.AppId == appId)
				{
					RefreshVariants();
				}
			});
		};
	}

	protected override void SavePageSizeSetting(int size)
	{
		_settings.BuildsPageSize = size;
	}

	public Task LoadAsync()
	{
		Task? loading = _loading;
		if (loading != null && !loading.IsCompleted)
		{
			return loading;
		}
		return _loading = LoadCoreAsync();
	}

	private async Task LoadCoreAsync()
	{
		base.IsLoading = true;
		try
		{
			if (_steam.StPlugInDir == null)
			{
				_allGames = new List<LuaTileViewModel>();
				base.EmptyMessage = Strings.Manage_Empty_NoSteam;
				ApplyGameFilter();
				return;
			}
			await _appList.EnsureLoadedAsync();
			_allGames = await Task.Run(delegate
			{
				HashSet<long> hashSet = (from g in _library.EnumerateInstalled()
					select g.AppId).ToHashSet();
				Dictionary<long, string> dictionary = LuaInstaller.EnumerateInstalled(_steam).ToDictionary<(long, string), long, string>(((long AppId, string Path) f) => f.AppId, ((long AppId, string Path) f) => f.Path);
				HashSet<long> hashSet2 = new HashSet<long>(dictionary.Keys);
				foreach (long current in hashSet)
				{
					hashSet2.Add(current);
				}
				foreach (var item2 in _vault.EnumerateLooseBuildLuas())
				{
					long item = item2.AppId;
					hashSet2.Add(item);
				}
				hashSet2.RemoveWhere((long id) => _hardware.IsBlacklisted(id));
				ConcurrentDictionary<long, string> resolvedNames = new ConcurrentDictionary<long, string>();
				List<long>? list = hashSet2.Where((long id) => _appList.GetName(id) == null && _appInfo.GetCached(id) is null).ToList();
				if (list.Count > 0)
				{
					SemaphoreSlim gate = new SemaphoreSlim(8);
					try
					{
						Task.WhenAll(((IEnumerable<long>)list).Select((Func<long, Task>)async delegate(long id)
						{
							await gate.WaitAsync().ConfigureAwait(continueOnCapturedContext: false);
							try
							{
								string? resolved = (await _appInfo.ResolveAsync(id).ConfigureAwait(continueOnCapturedContext: false))?.Name;
								if (resolved != null)
								{
									resolvedNames[id] = resolved;
								}
							}
							finally
							{
								gate.Release();
							}
						})).GetAwaiter().GetResult();
					}
					finally
					{
						if (gate != null)
						{
							((IDisposable)gate).Dispose();
						}
					}
				}
				List<LuaTileViewModel> list2 = new List<LuaTileViewModel>();
				foreach (long current2 in hashSet2)
				{
					string? value;
					string? text = (dictionary.TryGetValue(current2, out value) ? value : Path.Combine(_steam.DataLuaDir ?? "", $"{current2}.lua"));
					string? text2 = _appList.GetName(current2) ?? _appInfo.GetCached(current2)?.Name;
					if (text2 == null && resolvedNames.TryGetValue(current2, out string? value2))
					{
						text2 = value2;
					}
					DateTime addedAt = (File.Exists(text) ? File.GetLastWriteTime(text) : DateTime.MinValue);
					list2.Add(new LuaTileViewModel(current2, text, addedAt, text2 ?? string.Format(Strings.Common_AppFallback, current2), text2 == null));
				}
				return list2.OrderBy<LuaTileViewModel, string>((LuaTileViewModel t) => t.Name, StringComparer.OrdinalIgnoreCase).ToList();
			});
			base.EmptyMessage = Strings.Manage_Empty_NoLuas;
			ApplyGameFilter();
			await RefreshBadgesAsync();
			LuaTileViewModel? prev = ActiveGame;
			if (prev != null)
			{
				ActiveGame = _allGames.FirstOrDefault((LuaTileViewModel g) => g.AppId == prev.AppId);
				SelectedGame = base.Items.FirstOrDefault((LuaTileViewModel g) => g.AppId == prev.AppId);
			}
		}
		finally
		{
			base.IsLoading = false;
		}
	}

	private void ApplyGameFilter()
	{
		string q = SearchText.Trim();
		SetFiltered(string.IsNullOrEmpty(q) ? ((IEnumerable<LuaTileViewModel>)_allGames) : ((IEnumerable<LuaTileViewModel>)_allGames.Where((LuaTileViewModel g) => g.Matches(q)).ToList()));
	}

	private async Task RefreshBadgesAsync()
	{
		List<LuaTileViewModel> games = _allGames.ToList();
		Dictionary<long, string?> badges = await Task.Run(() => games.ToDictionary((LuaTileViewModel luaTileViewModel) => luaTileViewModel.AppId, (LuaTileViewModel luaTileViewModel) => BadgeFor(luaTileViewModel.AppId)));
		foreach (LuaTileViewModel g in games)
		{
			if (badges.TryGetValue(g.AppId, out var badge))
			{
				g.VariantBadge = badge;
			}
		}
	}

	private string? BadgeFor(long appId)
	{
		if (!_vault.HasVariants(appId))
		{
			return null;
		}
		string? activeHash = _vault.GetActiveHash(appId);
		if (activeHash == null)
		{
			return null;
		}
		return _vault.GetVariants(appId).FirstOrDefault((LuaVariant v) => v.Hash == activeHash)?.DisplayLabel;
	}

	public async Task SelectAppAsync(long appId)
	{
		LuaTileViewModel? game = _allGames.FirstOrDefault((LuaTileViewModel g) => g.AppId == appId);
		if (game == null)
		{
			await LoadAsync();
			game = _allGames.FirstOrDefault((LuaTileViewModel g) => g.AppId == appId);
		}
		if (game == null)
		{
			_toast.Show(Strings.Manage_Toast_NotFound_Title, Strings.Manage_Toast_NotFound_Body, error: true);
			return;
		}
		if (!_filtered.Contains(game))
		{
			SearchText = "";
			ApplyGameFilter();
		}
		int index = _filtered.IndexOf(game);
		if (index >= 0 && base.PageSize > 0)
		{
			base.CurrentPage = index / base.PageSize + 1;
		}
		ActiveGame = game;
		SelectedGame = base.Items.FirstOrDefault((LuaTileViewModel g) => g.AppId == appId);
	}

	public void ResolveGame(LuaTileViewModel game)
	{
		_ = game.EnsureResolvedAsync(_appInfo, _covers);
		_ = game.EnsureIconAsync(_depotInfo);
	}

	[RelayCommand]
	private void OpenInManage()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game != null)
		{
			NavigateToManage?.Invoke(game.AppId);
		}
	}

	[RelayCommand]
	private Task Refresh()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game != null)
		{
			_depotInfo.Invalidate(game.AppId);
		}
		return LoadAsync();
	}

	private void RefreshVariants()
	{
		if (_refreshingVariants)
		{
			return;
		}
		_refreshingVariants = true;
		try
		{
			RefreshVariantsCore();
		}
		finally
		{
			_refreshingVariants = false;
		}
	}

	private void RefreshVariantsCore()
	{
		Variants.Clear();
		SelectedVariant = null;
		LuaTileViewModel? game = ActiveGame;
		if (game == null)
		{
			return;
		}
		_vault.SyncDefaultFromLive(game.AppId);
		_vault.AdoptLooseBuildLuas(game.AppId);
		_vault.ApplyBuildIfNothingLive(game.AppId);
		string? liveHash = _vault.GetActiveHash(game.AppId);
		IReadOnlyList<LuaVariant> stored = _vault.GetVariants(game.AppId);
		string? editBase = _vault.GetEditBase(game.AppId);
		string? activeHash = ResolveActiveHash(liveHash, stored, editBase);
		string? pendingHash = ((activeHash != liveHash) ? activeHash : null);
		if (pendingHash == null && editBase != null)
		{
			_vault.SetEditBase(game.AppId, null);
		}
		foreach (LuaVariant v in stored)
		{
			Variants.Add(new VariantRowViewModel(v)
			{
				IsActive = (v.Hash == activeHash),
				HasPendingEdit = (v.Hash == pendingHash)
			});
		}
		SelectedVariant = Variants.FirstOrDefault((VariantRowViewModel variantRowViewModel) => variantRowViewModel.IsActive) ?? Variants.FirstOrDefault();
		string? badge = BadgeFor(game.AppId);
		foreach (LuaTileViewModel item in _allGames.Where((LuaTileViewModel g) => g.AppId == game.AppId))
		{
			item.VariantBadge = badge;
		}
		OnPropertyChanged("EditBaseVariant");
		OnPropertyChanged("HasEditBase");
		OnPropertyChanged("SaveInPlaceLabel");
	}

	internal static string? ResolveActiveHash(string? liveHash, IReadOnlyList<LuaVariant> stored, string? editBase)
	{
		if (liveHash == null)
		{
			return null;
		}
		if (stored.Any((LuaVariant v) => v.Hash == liveHash))
		{
			return liveHash;
		}
		if (editBase == null || !stored.Any((LuaVariant v) => v.Hash == editBase))
		{
			return liveHash;
		}
		return editBase;
	}

	[RelayCommand]
	private void Apply()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game == null)
		{
			return;
		}
		LuaVariant? variant = SelectedVariant?.Variant;
		if (variant is not null)
		{
			if (!_vault.Apply(game.AppId, variant))
			{
				_toast.Show(Strings.Builds_Title, Strings.Builds_Apply_Failed, error: true);
				return;
			}
			RefreshVariants();
			_toast.Show(Strings.Builds_Title, string.Format(Strings.Builds_Apply_Done, variant.DisplayLabel));
		}
	}

	[RelayCommand]
	private async Task DeleteVariant()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game != null)
		{
			LuaVariant? variant = SelectedVariant?.Variant;
			if (variant is not null && await UiMessageBox.ShowConfirmAsync(Strings.Builds_Delete_Title, string.Format(Strings.Builds_Delete_Body, variant.DisplayLabel)) && _vault.Delete(game.AppId, variant.Hash))
			{
				RefreshVariants();
			}
		}
	}

	[RelayCommand]
	private void StartRename()
	{
		LuaVariant? v = SelectedVariant?.Variant;
		if (v is not null)
		{
			RenameText = v.Label ?? v.DisplayLabel;
			IsRenaming = true;
		}
	}

	[RelayCommand]
	private void CommitRename()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game != null)
		{
			LuaVariant? v = SelectedVariant?.Variant;
			if (v is not null)
			{
				_vault.Rename(game.AppId, v.Hash, RenameText);
			}
		}
		IsRenaming = false;
		RefreshVariants();
	}

	[RelayCommand]
	private void CancelRename()
	{
		IsRenaming = false;
	}

	[RelayCommand]
	private void Edit()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game != null)
		{
			EditorText = _vault.ReadLiveText(game.AppId);
			IsEditing = true;
		}
	}

	[RelayCommand]
	private void CancelEdit()
	{
		IsEditing = false;
		EditorText = "";
	}

	[RelayCommand]
	private void SaveEdit()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game != null)
		{
			RememberEditBase(game.AppId);
			if (!_vault.WriteLive(game.AppId, EditorText))
			{
				_toast.Show(Strings.Builds_Title, Strings.Builds_Save_Failed, error: true);
				return;
			}
			IsEditing = false;
			SaveInPlace();
		}
	}

	[RelayCommand]
	private void SaveInPlace()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game == null)
		{
			return;
		}
		string? baseHash = _vault.GetEditBase(game.AppId);
		if (baseHash == null)
		{
			_vault.SyncDefaultFromLive(game.AppId);
			return;
		}
		_suppressDepotReload = true;
		LuaVariant? updated;
		try
		{
			updated = _vault.UpdateVariant(game.AppId, baseHash, _vault.ReadLiveText(game.AppId));
			if (updated is not null)
			{
				RefreshVariants();
				SelectedVariant = Variants.FirstOrDefault((VariantRowViewModel v) => v.Hash == updated.Hash) ?? SelectedVariant;
			}
		}
		finally
		{
			_suppressDepotReload = false;
		}
		if (updated is null)
		{
			SaveAsPreset();
			return;
		}
		_ = LoadDepotsAsync(quiet: true);
		_toast.Show(Strings.Builds_Title, string.Format(Strings.Builds_Save_Updated, updated.DisplayLabel));
	}

	[RelayCommand]
	private void SaveAsPreset()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game == null)
		{
			return;
		}
		string text = (IsEditing ? EditorText : _vault.ReadLiveText(game.AppId));
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		LuaVariant? saved = _vault.SaveText(game.AppId, text, null);
		if (saved is null)
		{
			_toast.Show(Strings.Builds_Title, Strings.Builds_Save_Failed, error: true);
			return;
		}
		IsEditing = false;
		RefreshVariants();
		SelectedVariant = Variants.FirstOrDefault((VariantRowViewModel v) => v.Hash == saved.Hash) ?? SelectedVariant;
		_toast.Show(Strings.Builds_Title, Strings.Builds_Preset_Saved);
	}

	private void RaiseSpaceProps()
	{
		OnPropertyChanged("RequiredBytes");
		OnPropertyChanged("HasEnoughSpace");
		OnPropertyChanged("SpaceLabel");
	}

	[RelayCommand]
	private void ChangeDepotFolder()
	{
		OpenFolderDialog dialog = new OpenFolderDialog
		{
			Title = Strings.Builds_Select_ChooseFolder,
			InitialDirectory = DepotOutDir
		};
		if (dialog.ShowDialog() == true)
		{
			DepotOutDir = dialog.FolderName;
		}
	}

	private void OnPickChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (!(e.PropertyName != "IsSelected"))
		{
			OnPropertyChanged("DownloadConfirmLabel");
			OnPropertyChanged("HasDepotSelection");
			RaiseSpaceProps();
		}
	}

	[RelayCommand]
	private void StartDepotDownload()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game == null)
		{
			return;
		}
		foreach (DepotPickRow depotPick in DepotPicks)
		{
			depotPick.PropertyChanged -= OnPickChanged;
		}
		string? steamLanguage = SteamService.SteamLanguage;
		IReadOnlyDictionary<long, string> keys = _depotTool.ResolveKeys(game.AppId);
		List<DepotPickRow> picks = _allInLua.Where((DepotRow r) => !r.IsDlc || r.Size > 0).Select(delegate(DepotRow r)
		{
			string? text = r.ManifestId ?? r.PublicManifestId ?? r.CommentedManifestId;
			string? text2 = ((text == null) ? null : _depotTool.ResolveManifestPath(r.Id, text));
			ManifestInfo? manifestInfo = ManifestFile.TryRead(text2);
			long num;
			if (manifestInfo.HasValue)
			{
				ManifestInfo valueOrDefault = manifestInfo.GetValueOrDefault();
				if (valueOrDefault.SizeOnDisk > 0)
				{
					num = valueOrDefault.SizeOnDisk;
					goto IL_0098;
				}
			}
			num = ((r.ManifestId != null && r.LuaSize > 0) ? r.LuaSize : ((r.Size > 0) ? r.Size : r.LuaSize));
			goto IL_0098;
			IL_0098:
			long size = num;
			string? blockReason = ((text == null && !r.FromAppId.HasValue) ? Strings.Builds_Select_NoManifest : ((!keys.ContainsKey(r.Id)) ? Strings.Builds_Select_NoKey : ((text2 == null && !_depotTool.CanFetchManifests) ? Strings.Builds_Select_SignIn : null)));
			DepotPickRow depotPickRow = new DepotPickRow
			{
				DepotId = r.Id,
				Title = r.Title,
				Meta = r.Meta,
				Size = size,
				ManifestId = text,
				ManifestPath = text2,
				Os = r.Os,
				Language = r.Language,
				IsDlc = r.IsDlc,
				FromAppId = r.FromAppId,
				BlockReason = blockReason
			};
			depotPickRow.IsSelected = depotPickRow.CanDownload && !depotPickRow.IsOtherPlatform && !depotPickRow.IsShared && WantedLanguage(depotPickRow.Language, steamLanguage);
			return depotPickRow;
		}).ToList();
		ApplyNoLanguageMatchFallback(picks);
		foreach (DepotPickRow item in picks)
		{
			item.PropertyChanged += OnPickChanged;
		}
		DepotPicks = picks;
		string defaultRoot = Path.Combine(DownloadsFolder(), "DataJackUI Depots", game.AppId.ToString());
		try
		{
			Directory.CreateDirectory(defaultRoot);
		}
		catch
		{
		}
		DepotOutDir = defaultRoot;
		IsSelectMode = true;
		OnPropertyChanged("DownloadConfirmLabel");
		OnPropertyChanged("HasDepotSelection");
		RaiseSpaceProps();
	}

	[RelayCommand]
	private void CancelDepotDownload()
	{
		foreach (DepotPickRow depotPick in DepotPicks)
		{
			depotPick.PropertyChanged -= OnPickChanged;
		}
		DepotPicks = Array.Empty<DepotPickRow>();
		IsSelectMode = false;
	}

	private static bool WantedLanguage(string? depotLanguage, string? steamLanguage)
	{
		if (depotLanguage != null && !depotLanguage.Equals("english", StringComparison.OrdinalIgnoreCase))
		{
			if (steamLanguage != null)
			{
				return depotLanguage.Equals(steamLanguage, StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
		return true;
	}

	private static void ApplyNoLanguageMatchFallback(IReadOnlyList<DepotPickRow> picks)
	{
		if (picks.Any((DepotPickRow depotPickRow) => depotPickRow.IsSelected && !depotPickRow.IsDlc))
		{
			return;
		}
		List<DepotPickRow> languageDepots = picks.Where((DepotPickRow depotPickRow) => depotPickRow.Language != null).ToList();
		if (languageDepots.Count == 0)
		{
			return;
		}
		foreach (DepotPickRow p in languageDepots)
		{
			p.IsSelected = p.CanDownload && !p.IsOtherPlatform && !p.IsShared;
		}
	}

	[RelayCommand]
	private void SelectAllDepots()
	{
		foreach (DepotPickRow depotPick in DepotPicks)
		{
			depotPick.IsSelected = depotPick.CanDownload;
		}
	}

	private static string DownloadsFolder()
	{
		try
		{
			using RegistryKey? key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\User Shell Folders");
			if (key?.GetValue("{374DE290-123F-4565-9164-39C4925E467B}") is string { Length: >0 } raw)
			{
				string expanded = Environment.ExpandEnvironmentVariables(raw);
				if (Directory.Exists(expanded))
				{
					return expanded;
				}
			}
		}
		catch
		{
		}
		string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
		string guess = Path.Combine(profile, "Downloads");
		if (!Directory.Exists(guess))
		{
			return profile;
		}
		return guess;
	}

	[RelayCommand]
	private void ConfirmDepotDownload()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game != null)
		{
			List<DepotSelection> selections = (from p in DepotPicks
				where p != null && p.IsSelected && p.CanDownload
				select new DepotSelection(p.DepotId, p.ManifestId, p.ManifestPath, p.Size)
				{
					FromAppId = p.FromAppId
				}).ToList();
			if (selections.Count != 0)
			{
				string outDir = DepotOutDir;
				string name = (string.IsNullOrWhiteSpace(game.Name) ? game.AppId.ToString() : game.Name);
				_queue.Enqueue(_jobs.CreateDepotJob(game.AppId, name, selections, outDir));
				CancelDepotDownload();
				RequestShowDownloads?.Invoke();
			}
		}
	}

	private void ApplyDepotFilter()
	{
		string q = DepotSearchText;
		InLua = _allInLua.Where((DepotRow r) => r.Matches(q)).ToList();
		Missing = _allMissing.Where((DepotRow r) => r.Matches(q)).ToList();
		Unknown = _allUnknown.Where((DepotRow r) => r.Matches(q)).ToList();
		OnPropertyChanged("HasNoDepotMatches");
	}

	[RelayCommand]
	private void ToggleInLua()
	{
		IsInLuaExpanded = !IsInLuaExpanded;
	}

	[RelayCommand]
	private void ToggleMissing()
	{
		IsMissingExpanded = !IsMissingExpanded;
	}

	[RelayCommand]
	private void ToggleUnknown()
	{
		IsUnknownExpanded = !IsUnknownExpanded;
	}

	[RelayCommand]
	private static void OpenSteamDb(DepotRow row)
	{
		SteamService.OpenUrl(row.SteamDbUrl);
	}

	[RelayCommand]
	private void CopyAppId()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game != null && !SteamService.CopyToClipboard(game.AppId.ToString()))
		{
			_toast.Show(Strings.Common_CopyAppId, Strings.Err_ClipboardBusy, error: true);
		}
	}

	[RelayCommand]
	private async Task LookupWorkshopAsync()
	{
		if (_api == null || IsLoadingWorkshop)
		{
			return;
		}
		IsLoadingWorkshop = true;
		WorkshopError = null;
		WorkshopItem = null;
		try
		{
			var (item, err) = await _api.LookupWorkshopItemAsync(WorkshopInput);
			if (item is null)
			{
				WorkshopError = err ?? "Workshop item not found.";
			}
			else
			{
				WorkshopItem = item;
			}
		}
		finally
		{
			IsLoadingWorkshop = false;
		}
	}

	[RelayCommand]
	private async Task DownloadWorkshopManifestAsync()
	{
		if (_api == null)
		{
			return;
		}
		DataJackUIApiClient.WorkshopItemInfo? item = WorkshopItem;
		if (item is null || !IsWorkshopManifestType)
		{
			return;
		}
		string? steamDir = _steam.EffectivePath;
		if (steamDir == null)
		{
			_toast.Show("Workshop", "Steam path is not configured.", error: true);
			return;
		}
		string destPath = Path.Combine(steamDir, "depotcache", item.Filename);
		IsLoadingWorkshop = true;
		WorkshopError = null;
		try
		{
			var (ok, err) = await _api.DownloadWorkshopManifestAsync(item.WorkshopId, destPath);
			if (!ok)
			{
				WorkshopError = err ?? "Failed to download workshop manifest.";
			}
			else
			{
				_toast.Show("Workshop", "Downloaded " + item.Filename + " for " + item.Title);
			}
		}
		finally
		{
			IsLoadingWorkshop = false;
		}
	}

	[RelayCommand]
	private async Task LockBuildIdAsync()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game == null)
		{
			_toast.Show(Strings.Builds_Title, "Please select an installed game first.", error: true);
			return;
		}
		string buildIdStr = CustomBuildId.Trim();
		if (string.IsNullOrWhiteSpace(buildIdStr))
		{
			_toast.Show(Strings.Builds_Title, "Please enter a valid Build ID.", error: true);
			return;
		}
		IsLockingBuildId = true;
		try
		{
			List<(long DepotId, string ManifestId)> targetPairs = new List<(long, string)>();
			LuaVariant? matchingVariant = _vault.GetVariants(game.AppId).FirstOrDefault((LuaVariant v) => string.Equals(v.BuildId, buildIdStr, StringComparison.OrdinalIgnoreCase));
			string value;
			if (matchingVariant is not null && matchingVariant.ManifestIds.Count > 0)
			{
				foreach (KeyValuePair<string, string> manifestId in matchingVariant.ManifestIds)
				{
					manifestId.Deconstruct(out var key, out value);
					string s = key;
					string manifestIdStr = value;
					if (long.TryParse(s, out var depotId) && !string.IsNullOrWhiteSpace(manifestIdStr))
					{
						targetPairs.Add((depotId, manifestIdStr));
					}
				}
			}
			if (targetPairs.Count == 0 && _api != null)
			{
				foreach (KeyValuePair<long, string> item in await _api.GetBuildManifestsFromDepotBoxAsync(buildIdStr))
				{
					item.Deconstruct(out var key2, out value);
					long depotId2 = key2;
					string manifestIdStr2 = value;
					if (!targetPairs.Any<(long, string)>(((long DepotId, string ManifestId) p) => p.DepotId == depotId2))
					{
						targetPairs.Add((depotId2, manifestIdStr2));
					}
				}
			}
			AppDepotInfo? appDepotInfo = await _depotInfo.GetAsync(game.AppId);
			if (appDepotInfo is not null)
			{
				foreach (ContentDepot depot in appDepotInfo.Depots)
				{
					if (!targetPairs.Any<(long, string)>(((long DepotId, string ManifestId) p) => p.DepotId == depot.Id) && !string.IsNullOrWhiteSpace(depot.PublicManifestId))
					{
						targetPairs.Add((depot.Id, depot.PublicManifestId));
					}
				}
			}
			if (targetPairs.Count == 0 && _allInLua.Count > 0)
			{
				foreach (DepotRow row in _allInLua)
				{
					string? mid = row.ManifestId ?? row.CommentedManifestId ?? row.PublicManifestId;
					if (!string.IsNullOrWhiteSpace(mid))
					{
						targetPairs.Add((row.Id, mid));
					}
				}
			}
			if (targetPairs.Count == 0)
			{
				_toast.Show("Build Lock Error", "No depot and manifest IDs could be found for Build ID " + buildIdStr + ".", error: true);
				return;
			}
			int successCount = 0;
			_vault.BackupLiveLua(game.AppId);
			foreach (var item2 in targetPairs.Distinct())
			{
				var (depotId3, _) = item2;
				if (long.TryParse(item2.ManifestId, out var mid2))
				{
					EditLive((string text) => LuaEditor.SetDepotManifest(text, depotId3, mid2.ToString()));
					successCount++;
				}
			}
			await LoadDepotsAsync(quiet: true);
			if (successCount > 0)
			{
				_toast.Show(Strings.Builds_Title, $"Locked {successCount} depot manifest(s) for Build {buildIdStr}!");
				if (await UiMessageBox.ShowConfirmAsync("Lock Build Complete", $"Successfully locked {successCount} depot manifest(s) for Build {buildIdStr} in {game.Name}'s Lua configuration.\n\nRestart Steam now so Steam downloads this build natively?", "Restart Steam", "Later") && !_steam.RestartSteam())
				{
					_toast.Show(Strings.Manage_RestartSteam_Title, Strings.Manage_RestartSteam_Failed, error: true);
				}
			}
		}
		finally
		{
			IsLockingBuildId = false;
		}
	}

	[RelayCommand]
	private void SelectDepotForLock(DepotRow row)
	{
		CustomDepotId = row.Id.ToString();
		CustomManifestId = row.ManifestId ?? row.CommentedManifestId ?? row.PublicManifestId ?? "";
	}

	[RelayCommand]
	private async Task LockCustomManifestAsync()
	{
		LuaTileViewModel? game = ActiveGame;
		if (game == null)
		{
			_toast.Show(Strings.Builds_Title, "Please select an installed game first.", error: true);
			return;
		}
		if (string.IsNullOrWhiteSpace(CustomDepotId) || !long.TryParse(CustomDepotId.Trim(), out var depotId) || depotId <= 0)
		{
			_toast.Show(Strings.Builds_Title, "Please enter a valid numeric Depot ID.", error: true);
			return;
		}
		if (string.IsNullOrWhiteSpace(CustomManifestId) || !long.TryParse(CustomManifestId.Trim(), out var manifestId) || manifestId <= 0)
		{
			_toast.Show(Strings.Builds_Title, "Please enter a valid numeric Manifest ID.", error: true);
			return;
		}
		IsLockingCustomManifest = true;
		try
		{
			_vault.BackupLiveLua(game.AppId);
			EditLive((string text) => LuaEditor.SetDepotManifest(text, depotId, manifestId.ToString()));
			await LoadDepotsAsync(quiet: true);
			_toast.Show(Strings.Builds_Title, $"Depot {depotId} locked to manifest {manifestId} in Lua!");
			if (await UiMessageBox.ShowConfirmAsync("Lock Build Complete", $"Depot {depotId} was locked to manifest {manifestId} in {game.Name}'s Lua configuration.\n\nRestart Steam now so Steam downloads this build natively?", "Restart Steam", "Later") && !_steam.RestartSteam())
			{
				_toast.Show(Strings.Manage_RestartSteam_Title, Strings.Manage_RestartSteam_Failed, error: true);
			}
		}
		catch (Exception ex)
		{
			_toast.Show(Strings.Builds_Title, ex.Message, error: true);
		}
		finally
		{
			IsLockingCustomManifest = false;
		}
	}

	[RelayCommand]
	private void ToggleLock(DepotRow row)
	{
		if (row.CanLock)
		{
			EditLive((string text) => LuaEditor.SetDepotLocked(text, row.ToggleId, !row.IsLocked));
		}
	}

	[RelayCommand]
	private void ToggleEnabled(DepotRow row)
	{
		if (row.CanEnable)
		{
			EditLive((string text) => LuaEditor.SetDepotEnabled(text, row.ToggleId, !row.IsEnabled));
		}
	}

	private void EditLive(Func<string, string> edit)
	{
		LuaTileViewModel? game = ActiveGame;
		if (game == null)
		{
			return;
		}
		bool editingLive = SelectionDescribesLive;
		LuaVariant? target = SelectedVariant?.Variant;
		string? before = ((editingLive || target is null) ? _vault.ReadLiveText(game.AppId) : _vault.ReadText(game.AppId, target.Hash));
		if (string.IsNullOrEmpty(before))
		{
			return;
		}
		string after = edit(before);
		if (after == before)
		{
			return;
		}
		_suppressDepotReload = true;
		string? newHash = null;
		bool ok;
		try
		{
			(ok, newHash) = ApplyEdit(game.AppId, editingLive, target, after);
			if (ok)
			{
				RefreshVariants();
			}
		}
		finally
		{
			_suppressDepotReload = false;
		}
		if (!ok)
		{
			_toast.Show(Strings.Builds_Title, Strings.Builds_Save_Failed, error: true);
			return;
		}
		if (newHash != null)
		{
			SelectedVariant = Variants.FirstOrDefault((VariantRowViewModel v) => v.Hash == newHash) ?? SelectedVariant;
		}
		_ = LoadDepotsAsync(quiet: true);
	}

	private (bool ok, string? newHash) ApplyEdit(long appId, bool editingLive, LuaVariant? target, string after)
	{
		if (editingLive || target is null)
		{
			RememberEditBase(appId);
			return (ok: _vault.WriteLive(appId, after), newHash: null);
		}
		LuaVariant? updated = _vault.UpdateVariant(appId, target.Hash, after);
		return (ok: updated is not null, newHash: updated?.Hash);
	}

	private void RememberEditBase(long appId)
	{
		LuaVariant? current = _vault.GetActiveVariant(appId);
		if (current is not null && !(current.Kind == "default"))
		{
			_vault.SetEditBase(appId, current.Hash);
		}
	}

	private async Task LoadDepotsAsync(bool quiet = false)
	{
		long token = ++_depotLoadToken;
		LuaTileViewModel? game = ActiveGame;
		if (game == null)
		{
			ClearRows();
			return;
		}
		DepotError = null;
		if (!quiet)
		{
			ResetForLoading();
		}
		long appId = game.AppId;
		bool editingLive = SelectionDescribesLive;
		EditingInactiveBuild = !editingLive;
		string? storedHash = (editingLive ? null : SelectedVariant!.Hash);
		LuaContents? lua = await Task.Run(delegate
		{
			if (storedHash == null)
			{
				string? text = _vault.LivePath(appId);
				if (text == null)
				{
					return (LuaContents?)null;
				}
				return LuaFileParser.Parse(text, appId);
			}
			return ParseVariant(appId, storedHash);
		});
		if (token != _depotLoadToken)
		{
			return;
		}
		AppDepotInfo? info = await _depotInfo.GetAsync(appId);
		if (token == _depotLoadToken)
		{
			bool isFallbackInfo = false;
			if (info is null)
			{
				isFallbackInfo = true;
				info = new AppDepotInfo(appId, Array.Empty<ContentDepot>(), Array.Empty<long>(), Array.Empty<string>());
			}
			if (info.PublicBuildId != null)
			{
				LatestBuildLabel = string.Format(Strings.Builds_LatestBuild, info.PublicBuildId);
			}
			BuildRows(info, lua);
			IsLoadingDepots = false;
			if (isFallbackInfo && InLuaCount == 0 && MissingCount == 0 && UnknownCount == 0)
			{
				DepotError = Strings.Manage_DepotError;
			}
			await ResolveMissingDlcNamesAsync(info, lua, token);
		}
	}

	private void ClearRows()
	{
		_allInLua = Array.Empty<DepotRow>();
		_allMissing = Array.Empty<DepotRow>();
		_allUnknown = Array.Empty<DepotRow>();
		InLua = Array.Empty<DepotRow>();
		Missing = Array.Empty<DepotRow>();
		Unknown = Array.Empty<DepotRow>();
		DepotError = null;
		IsLoadingDepots = false;
	}

	private void ResetForLoading()
	{
		IsLoadingDepots = true;
		_allInLua = Array.Empty<DepotRow>();
		_allMissing = Array.Empty<DepotRow>();
		_allUnknown = Array.Empty<DepotRow>();
		InLua = Array.Empty<DepotRow>();
		Missing = Array.Empty<DepotRow>();
		Unknown = Array.Empty<DepotRow>();
		LatestBuildLabel = null;
	}

	private async Task ResolveMissingDlcNamesAsync(AppDepotInfo info, LuaContents? lua, long token)
	{
		HashSet<long> named = (from e in Declarations(lua)
			where e.Value.Comment != null
			select e.Key).ToHashSet();
		List<long> unnamedDlc = (from a in (from d in info.Depots
				where d.DlcAppId.HasValue
				select d.DlcAppId!.Value).Concat(info.DlcIds).Distinct()
			where _appList.GetName(a) == null && _appInfo.GetCached(a)?.Name == null && !named.Contains(a)
			select a).ToList();
		if (unnamedDlc.Count > 0)
		{
			await Parallel.ForEachAsync(unnamedDlc, new ParallelOptions
			{
				MaxDegreeOfParallelism = 4
			}, async delegate(long id, CancellationToken _)
			{
				await _appInfo.ResolveAsync(id);
			});
			if (token == _depotLoadToken)
			{
				BuildRows(info, lua);
			}
		}
	}

	private static void AddDeclaredButUnlisted(List<ContentDepot> items, Dictionary<long, LuaEntry> declared, long baseAppId, HashSet<long> depotDlcIds)
	{
		HashSet<long> known = items.Select((ContentDepot d) => d.Id).ToHashSet();
		foreach (var (id, entry) in declared)
		{
			if (!known.Contains(id) && !depotDlcIds.Contains(id) && id != baseAppId)
			{
				bool isDepot = entry.HasKey;
				long? fromAppId = (isDepot ? SharedOwnerFromComment(entry.Comment) : ((long?)null));
				items.Add(new ContentDepot(id, entry.SizeOnDisk.GetValueOrDefault(), isDepot ? ((long?)null) : new long?(id), fromAppId.HasValue, null, isDepot ? LanguageFromComment(entry.Comment) : null)
				{
					FromAppId = fromAppId
				});
			}
		}
	}

	private static string? LanguageFromComment(string? comment)
	{
		if (string.IsNullOrWhiteSpace(comment))
		{
			return null;
		}
		string[] array = comment.Split(new char[7] { ' ', '\t', '(', ')', ',', '-', ':' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		foreach (string word in array)
		{
			if (SteamLanguageCodes.TryGetValue(word, out string? code))
			{
				return code.ToLowerInvariant();
			}
		}
		return null;
	}

	private static long? SharedOwnerFromComment(string? comment)
	{
		if (comment != null)
		{
			Match m = SharedFromAppRegex().Match(comment);
			if (m != null && m.Success && long.TryParse(m.Groups[1].Value, out var owner))
			{
				return owner;
			}
		}
		return null;
	}
	[GeneratedCode("System.Text.RegularExpressions.Generator", "8.0.14.26413")]
	private static Regex SharedFromAppRegex()
	{
		return _003CRegexGenerator_g_003EF9EEEA8EF1E96BFA4BDD309CE040558DF3D43C9082EB9ABDDDDAE1DDB8916F802__SharedFromAppRegex_18.Instance;
	}

	private static Dictionary<long, LuaEntry> Declarations(LuaContents? lua)
	{
		Dictionary<long, LuaEntry> all = new Dictionary<long, LuaEntry>();
		if (lua is null)
		{
			return all;
		}
		foreach (LuaEntry e in lua.DisabledEntries)
		{
			all[e.Id] = e;
		}
		foreach (LuaEntry e2 in lua.Entries)
		{
			all[e2.Id] = e2;
		}
		return all;
	}

	private LuaContents? ParseVariant(long appId, string? hash)
	{
		if (hash == null)
		{
			return null;
		}
		string tmp = Path.Combine(Path.GetTempPath(), $"luabuilds_{Guid.NewGuid():N}.lua");
		try
		{
			File.WriteAllText(tmp, _vault.ReadText(appId, hash));
			return LuaFileParser.Parse(tmp, appId);
		}
		catch
		{
			return null;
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

	private void BuildRows(AppDepotInfo info, LuaContents? lua)
	{
		Dictionary<long, LuaEntry> declared = Declarations(lua);
		HashSet<long> active = lua?.Entries.Select((LuaEntry e) => e.Id).ToHashSet() ?? new HashSet<long>();
		long baseAppId = lua?.BaseAppId ?? info.AppId;
		Dictionary<long, string> luaNames = declared.Where<KeyValuePair<long, LuaEntry>>((KeyValuePair<long, LuaEntry> kv) => kv.Value.Comment != null).ToDictionary((KeyValuePair<long, LuaEntry> kv) => kv.Key, (KeyValuePair<long, LuaEntry> kv) => kv.Value.Comment!);
		IReadOnlyDictionary<long, string> installedDepots = _library.GetInstalledDepots(info.AppId);
		List<ContentDepot> items = new List<ContentDepot>(info.Depots);
		HashSet<long> depotDlcIds = (from d in info.Depots
			where d.DlcAppId.HasValue
			select d.DlcAppId!.Value).ToHashSet();
		foreach (long dlcId in info.DlcIds)
		{
			if (!depotDlcIds.Contains(dlcId))
			{
				items.Add(new ContentDepot(dlcId, 0L, dlcId, IsShared: false, null, null));
			}
		}
		AddDeclaredButUnlisted(items, declared, baseAppId, depotDlcIds);
		_allInLua = (from d in items.Where(IsInLua)
			select CreateDepotRow(d, declared, active, baseAppId, luaNames, installedDepots)).ToList();
		_allMissing = (from d in items
			where !IsInLua(d) && !IsUnknown(d)
			select CreateDepotRow(d, declared, active, baseAppId, luaNames, installedDepots)).ToList();
		_allUnknown = (from d in items
			where !IsInLua(d) && IsUnknown(d)
			select CreateDepotRow(d, declared, active, baseAppId, luaNames, installedDepots)).ToList();
		ApplyDepotFilter();
		bool DlcNameKnown(long num)
		{
			if (_appList.GetName(num) == null && _appInfo.GetCached(num)?.Name == null)
			{
				return luaNames.ContainsKey(num);
			}
			return true;
		}
		bool IsInLua(ContentDepot d)
		{
			if (!declared.ContainsKey(d.Id))
			{
				long? dlcAppId = d.DlcAppId;
				if (dlcAppId.HasValue)
				{
					long a = dlcAppId.GetValueOrDefault();
					if (declared.ContainsKey(a))
					{
						goto IL_004b;
					}
				}
				return installedDepots.ContainsKey(d.Id);
			}
			goto IL_004b;
			IL_004b:
			return true;
		}
		bool IsUnknown(ContentDepot d)
		{
			if (!d.IsShared && (!d.IsDlc || DlcNameKnown(d.DlcAppId!.Value)))
			{
				if (!d.IsDlc)
				{
					return d.Size == 0;
				}
				return false;
			}
			return true;
		}
	}

	private DepotRow CreateDepotRow(ContentDepot d, Dictionary<long, LuaEntry> declared, HashSet<long> active, long baseAppId, Dictionary<long, string> luaNames, IReadOnlyDictionary<long, string>? installedDepots = null)
	{
		long? dlcAppId = d.DlcAppId;
		object? obj;
		if (dlcAppId.HasValue)
		{
			long dlcId = dlcAppId.GetValueOrDefault();
			obj = _appList.GetName(dlcId) ?? _appInfo.GetCached(dlcId)?.Name;
		}
		else
		{
			obj = null;
		}
		if (obj == null)
		{
			obj = luaNames.GetValueOrDefault(d.Id) ?? (d.IsDlc ? string.Format(Strings.Manage_DlcName, d.DlcAppId) : (d.IsShared ? Strings.Manage_SharedDepot : Strings.Manage_Depot));
		}
		string title = (string)obj;
		List<string> meta = new List<string> { d.Id.ToString() };
		if (d.Size > 0)
		{
			meta.Add(FormatSize(d.Size));
		}
		if (!string.IsNullOrWhiteSpace(d.Os))
		{
			meta.Add(PrettyOs(d.Os));
		}
		if (!string.IsNullOrWhiteSpace(d.Language))
		{
			meta.Add(d.Language);
		}
		dlcAppId = d.DlcAppId;
		object obj2;
		if (dlcAppId.HasValue)
		{
			long dlc = dlcAppId.GetValueOrDefault();
			obj2 = $"https://steamdb.info/app/{dlc}/";
		}
		else
		{
			obj2 = $"https://steamdb.info/depot/{d.Id}/";
		}
		string url = (string)obj2;
		long declId = (declared.ContainsKey(d.Id) ? d.Id : (d.DlcAppId ?? d.Id));
		declared.TryGetValue(declId, out LuaEntry? entry);
		bool inLua = entry is not null || (installedDepots?.ContainsKey(d.Id) ?? false);
		string? im;
		string? manifestId = entry?.ManifestId ?? ((installedDepots != null && installedDepots.TryGetValue(d.Id, out im)) ? im : null);
		return new DepotRow(d.Id, title, string.Join("  ·  ", meta), d.IsDlc, d.IsShared, url, manifestId, entry?.CommentedManifestId, d.PublicManifestId, inLua, active.Contains(declId) || inLua, entry is not null, declId == baseAppId)
		{
			ToggleId = declId,
			Size = d.Size,
			Os = d.Os,
			Language = d.Language,
			FromAppId = d.FromAppId,
			LuaSize = (entry?.SizeOnDisk).GetValueOrDefault()
		};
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

	private static string FormatSize(long bytes)
	{
		if (bytes <= 0)
		{
			return "";
		}
		double gb = (double)bytes / 1024.0 / 1024.0 / 1024.0;
		if (!(gb >= 1.0))
		{
			double mb = (double)bytes / 1024.0 / 1024.0;
			return $"{mb:0.#} MB";
		}
		return $"{gb:0.##} GB";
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

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSearchTextChanged(string value)
	{
		ApplyGameFilter();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedGameChanged(LuaTileViewModel? value)
	{
		if (value != null)
		{
			ActiveGame = value;
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnActiveGameChanged(LuaTileViewModel? value)
	{
		Tools.ActiveGame = value;
		CancelEdit();
		IsRenaming = false;
		DepotSearchText = "";
		CustomBuildId = "";
		CustomDepotId = "";
		CustomManifestId = "";
		RefreshVariants();
		_ = LoadDepotsAsync();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnSelectedVariantChanged(VariantRowViewModel? value)
	{
		IsRenaming = false;
		if (!_suppressDepotReload)
		{
			_ = LoadDepotsAsync();
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnDepotOutDirChanged(string value)
	{
		FreeBytes = DepotDownloaderService.FreeSpaceFor(value);
		RaiseSpaceProps();
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnInLuaChanged(IReadOnlyList<DepotRow> value)
	{
		OnPropertyChanged("InLuaCount");
		OnPropertyChanged("HasInLua");
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnMissingChanged(IReadOnlyList<DepotRow> value)
	{
		OnPropertyChanged("MissingCount");
		OnPropertyChanged("HasMissing");
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnUnknownChanged(IReadOnlyList<DepotRow> value)
	{
		OnPropertyChanged("UnknownCount");
		OnPropertyChanged("HasUnknown");
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnDepotSearchTextChanged(string value)
	{
		ApplyDepotFilter();
		OnPropertyChanged("HasNoDepotMatches");
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	private void OnWorkshopItemChanged(DataJackUIApiClient.WorkshopItemInfo? value)
	{
		OnPropertyChanged("HasWorkshopItem");
		OnPropertyChanged("IsWorkshopManifestType");
		OnPropertyChanged("WorkshopSizeText");
	}
}
