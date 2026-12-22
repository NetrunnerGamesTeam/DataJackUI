using System.Globalization;
using System.Resources;

namespace DataJackUIGui.Resources;

public static class Strings
{
	private static readonly ResourceManager Rm = new ResourceManager("DataJackUIGui.Resources.Strings", typeof(Strings).Assembly);

	public static string Nav_Home => Get("Nav_Home");

	public static string Nav_Add => Get("Nav_Add");

	public static string Nav_Manage => Get("Nav_Manage");

	public static string Nav_Builds => Get("Nav_Builds");

	public static string Nav_Mode => Get("Nav_Mode");

	public static string Nav_Fixes => Get("Nav_Fixes");

	public static string Nav_OnlineFix => Get("Nav_OnlineFix");

	public static string Nav_RestartSteam => Get("Nav_RestartSteam");

	public static string Nav_Settings => Get("Nav_Settings");

	public static string Nav_SignInDiscord => Get("Nav_SignInDiscord");

	public static string Nav_SignInUsername => Get("Nav_SignInUsername");

	public static string Onboarding_WaitingOtp => Get("Onboarding_WaitingOtp");

	public static string Onboarding_EnterOtp => Get("Onboarding_EnterOtp");

	public static string Nav_SignInGoogle => Get("Nav_SignInGoogle");

	public static string Nav_WaitingForBrowser => Get("Nav_WaitingForBrowser");

	public static string Nav_Footer_Guest => Get("Nav_Footer_Guest");

	public static string Nav_Footer_LoggedIn => Get("Nav_Footer_LoggedIn");

	public static string Main_RestartSteam_Ask => Get("Main_RestartSteam_Ask");

	public static string Settings_Title => Get("Settings_Title");

	public static string Settings_Section_Account => Get("Settings_Section_Account");

	public static string Settings_Section_General => Get("Settings_Section_General");

	public static string Settings_Section_Steam => Get("Settings_Section_Steam");

	public static string Settings_Section_Install => Get("Settings_Section_Install");

	public static string Settings_Section_Community => Get("Settings_Section_Community");

	public static string Settings_SignOut => Get("Settings_SignOut");

	public static string Settings_BrowsingAsGuest => Get("Settings_BrowsingAsGuest");

	public static string Settings_GuestHint => Get("Settings_GuestHint");

	public static string Settings_SignInDiscord => Get("Settings_SignInDiscord");

	public static string Settings_LoginRequired => Get("Settings_LoginRequired");

	public static string Settings_ProfilePicture_Title => Get("Settings_ProfilePicture_Title");

	public static string Settings_ProfilePicture_Local => Get("Settings_ProfilePicture_Local");

	public static string Settings_ProfilePicture_LocalButton => Get("Settings_ProfilePicture_LocalButton");

	public static string Settings_ProfilePicture_Url => Get("Settings_ProfilePicture_Url");

	public static string Settings_ProfilePicture_UrlPlaceholder => Get("Settings_ProfilePicture_UrlPlaceholder");

	public static string Settings_ProfilePicture_ApplyUrl => Get("Settings_ProfilePicture_ApplyUrl");

	public static string Settings_ProfilePicture_Reset => Get("Settings_ProfilePicture_Reset");

	public static string Settings_ProfilePicture_Cancel => Get("Settings_ProfilePicture_Cancel");

	public static string Settings_ProfilePicture_ChangeTooltip => Get("Settings_ProfilePicture_ChangeTooltip");

	public static string Settings_EditProfile => Get("Settings_EditProfile");

	public static string Settings_DoneEditing => Get("Settings_DoneEditing");

	public static string Settings_ManageKeyHintPrefix => Get("Settings_ManageKeyHintPrefix");

	public static string Settings_Section_Hubcap => Get("Settings_Section_Hubcap");

	public static string Settings_HubcapKey => Get("Settings_HubcapKey");

	public static string Settings_HubcapKey_Hint => Get("Settings_HubcapKey_Hint");

	public static string Settings_HubcapKeyPlaceholder => Get("Settings_HubcapKeyPlaceholder");

	public static string Settings_HubcapValidate => Get("Settings_HubcapValidate");

	public static string Settings_HubcapClear => Get("Settings_HubcapClear");

	public static string Settings_HubcapGetKey => Get("Settings_HubcapGetKey");

	public static string Settings_HubcapKeyOk => Get("Settings_HubcapKeyOk");

	public static string Settings_HubcapKeyOkExpiry => Get("Settings_HubcapKeyOkExpiry");

	public static string Settings_HubcapKeyBad => Get("Settings_HubcapKeyBad");

	public static string Settings_HubcapKeyError => Get("Settings_HubcapKeyError");

	public static string Settings_HubcapActive => Get("Settings_HubcapActive");

	public static string Settings_HubcapRefresh => Get("Settings_HubcapRefresh");

	public static string Settings_Language => Get("Settings_Language");

	public static string Settings_Language_Hint => Get("Settings_Language_Hint");

	public static string Settings_Language_SystemDefault => Get("Settings_Language_SystemDefault");

	public static string Settings_SteamLocation => Get("Settings_SteamLocation");

	public static string Settings_Change => Get("Settings_Change");

	public static string Settings_Open => Get("Settings_Open");

	public static string Settings_ResetToAuto => Get("Settings_ResetToAuto");

	public static string Settings_AutoUpdateApps => Get("Settings_AutoUpdateApps");

	public static string Settings_AutoUpdateApps_Hint => Get("Settings_AutoUpdateApps_Hint");

	public static string Settings_DonateKeys => Get("Settings_DonateKeys");

	public static string Settings_DonateKeys_Hint => Get("Settings_DonateKeys_Hint");

	public static string Settings_Section_Startup => Get("Settings_Section_Startup");

	public static string Settings_StartWithWindows => Get("Settings_StartWithWindows");

	public static string Settings_StartWithWindows_Hint => Get("Settings_StartWithWindows_Hint");

	public static string Settings_MinimizeToTray => Get("Settings_MinimizeToTray");

	public static string Settings_MinimizeToTray_Hint => Get("Settings_MinimizeToTray_Hint");

	public static string Tray_Open => Get("Tray_Open");

	public static string Tray_AddGame => Get("Tray_AddGame");

	public static string Tray_Manage => Get("Tray_Manage");

	public static string Tray_Depots => Get("Tray_Depots");

	public static string Tray_Fixes => Get("Tray_Fixes");

	public static string Tray_Mode => Get("Tray_Mode");

	public static string Tray_Plugin => Get("Tray_Plugin");

	public static string Tray_Downloads => Get("Tray_Downloads");

	public static string Tray_RestartSteam => Get("Tray_RestartSteam");

	public static string Tray_Settings => Get("Tray_Settings");

	public static string Tray_Exit => Get("Tray_Exit");

	public static string Settings_SteamNotFound => Get("Settings_SteamNotFound");

	public static string Settings_SteamSource_Custom => Get("Settings_SteamSource_Custom");

	public static string Settings_SteamSource_NotFound => Get("Settings_SteamSource_NotFound");

	public static string Settings_SteamSource_Auto => Get("Settings_SteamSource_Auto");

	public static string Settings_SteamWarning_NoExe => Get("Settings_SteamWarning_NoExe");

	public static string Settings_ChooseSteamFolder => Get("Settings_ChooseSteamFolder");

	public static string Lang_Changed_Title => Get("Lang_Changed_Title");

	public static string Lang_Changed_Body => Get("Lang_Changed_Body");

	public static string Lang_Changed_Restart => Get("Lang_Changed_Restart");

	public static string Home_Welcome => Get("Home_Welcome");

	public static string Home_LuasOnBoard => Get("Home_LuasOnBoard");

	public static string Home_LastAdded => Get("Home_LastAdded");

	public static string Home_PluginStatus => Get("Home_PluginStatus");

	public static string Home_RecentlyAdded => Get("Home_RecentlyAdded");

	public static string Home_ViewDetails => Get("Home_ViewDetails");

	public static string Home_CheckingSteam => Get("Home_CheckingSteam");

	public static string Home_SteamDetected => Get("Home_SteamDetected");

	public static string Home_SteamNotFound => Get("Home_SteamNotFound");

	public static string Home_BrowsingAsGuest => Get("Home_BrowsingAsGuest");

	public static string Home_SignedIn => Get("Home_SignedIn");

	public static string Home_SignedInAs => Get("Home_SignedInAs");

	public static string Home_NoModeSelected => Get("Home_NoModeSelected");

	public static string Home_ModeIs => Get("Home_ModeIs");

	public static string Mode_Title => Get("Mode_Title");

	public static string Mode_Subtitle => Get("Mode_Subtitle");

	public static string Mode_CheckForUpdates => Get("Mode_CheckForUpdates");

	public static string Mode_Active => Get("Mode_Active");

	public static string Mode_Recommended => Get("Mode_Recommended");

	public static string Mode_Confirm_Body => Get("Mode_Confirm_Body");

	public static string Mode_Cancel => Get("Mode_Cancel");

	public static string Mode_CloseSteamContinue => Get("Mode_CloseSteamContinue");

	public static string Mode_Desc_Ost => Get("Mode_Desc_Ost");

	public static string Mode_Desc_IceBreaker => Get("Mode_Desc_IceBreaker");

	public static string Mode_Name_Custom => Get("Mode_Name_Custom");

	public static string Mode_Desc_Custom => Get("Mode_Desc_Custom");

	public static string Mode_Experimental => Get("Mode_Experimental");

	public static string Onboarding_Title => Get("Onboarding_Title");

	public static string Onboarding_SignIn_Blurb => Get("Onboarding_SignIn_Blurb");

	public static string Onboarding_SignedIn => Get("Onboarding_SignedIn");

	public static string Onboarding_Recommended_Title => Get("Onboarding_Recommended_Title");

	public static string Onboarding_Recommended_Detail => Get("Onboarding_Recommended_Detail");

	public static string Onboarding_Plugin_Title => Get("Onboarding_Plugin_Title");

	public static string Onboarding_Plugin_Detail => Get("Onboarding_Plugin_Detail");

	public static string Onboarding_Yes => Get("Onboarding_Yes");

	public static string Onboarding_No => Get("Onboarding_No");

	public static string Onboarding_Go => Get("Onboarding_Go");

	public static string Onboarding_Applying => Get("Onboarding_Applying");

	public static string Mode_Checking => Get("Mode_Checking");

	public static string Mode_StatusUnavailable => Get("Mode_StatusUnavailable");

	public static string Mode_NotActive => Get("Mode_NotActive");

	public static string Mode_NotInstalled => Get("Mode_NotInstalled");

	public static string Mode_UpToDate => Get("Mode_UpToDate");

	public static string Mode_UpdateAvailable => Get("Mode_UpdateAvailable");

	public static string Mode_UserManaged => Get("Mode_UserManaged");

	public static string Mode_Btn_Reinstall => Get("Mode_Btn_Reinstall");

	public static string Mode_Btn_Update => Get("Mode_Btn_Update");

	public static string Mode_Btn_Install => Get("Mode_Btn_Install");

	public static string Mode_Btn_Switch => Get("Mode_Btn_Switch");

	public static string Mode_Confirm_Reinstall => Get("Mode_Confirm_Reinstall");

	public static string Mode_Confirm_Switch => Get("Mode_Confirm_Switch");

	public static string Mode_Toast_Updated => Get("Mode_Toast_Updated");

	public static string Mode_Toast_Updated_Restarting => Get("Mode_Toast_Updated_Restarting");

	public static string Mode_Toast_Updated_Start => Get("Mode_Toast_Updated_Start");

	public static string Mode_Toast_InstallFailed => Get("Mode_Toast_InstallFailed");

	public static string Mode_Toast_InstallFailed_Body => Get("Mode_Toast_InstallFailed_Body");

	public static string Drop_Title => Get("Drop_Title");

	public static string Drop_LinkHint => Get("Drop_LinkHint");

	public static string Drop_BrowseFiles => Get("Drop_BrowseFiles");

	public static string Drop_Picker_Title => Get("Drop_Picker_Title");

	public static string Drop_Picker_Filter => Get("Drop_Picker_Filter");

	public static string Drop_Nothing => Get("Drop_Nothing");

	public static string Drop_Confirm_Replace => Get("Drop_Confirm_Replace");

	public static string Drop_Confirm_NoChanges => Get("Drop_Confirm_NoChanges");

	public static string Drop_NothingInstalled => Get("Drop_NothingInstalled");

	public static string Drop_Count_Luas => Get("Drop_Count_Luas");

	public static string Drop_Count_Manifests => Get("Drop_Count_Manifests");

	public static string Drop_Result_Installed => Get("Drop_Result_Installed");

	public static string Drop_Result_Failed => Get("Drop_Result_Failed");

	public static string Common_SearchPlaceholder => Get("Common_SearchPlaceholder");

	public static string Common_Loading => Get("Common_Loading");

	public static string Common_AppId => Get("Common_AppId");

	public static string Common_AppFallback => Get("Common_AppFallback");

	public static string Manage_Title => Get("Manage_Title");

	public static string Manage_Refresh => Get("Manage_Refresh");

	public static string Manage_Filters => Get("Manage_Filters");

	public static string Manage_Filter_Type => Get("Manage_Filter_Type");

	public static string Manage_Filter_Genre => Get("Manage_Filter_Genre");

	public static string Manage_Filter_Year => Get("Manage_Filter_Year");

	public static string Manage_Filter_Price => Get("Manage_Filter_Price");

	public static string Manage_Filter_Content => Get("Manage_Filter_Content");

	public static string Manage_Content_HideAdult => Get("Manage_Content_HideAdult");

	public static string Manage_Content_AdultOnly => Get("Manage_Content_AdultOnly");

	public static string Manage_Filter_SortBy => Get("Manage_Filter_SortBy");

	public static string Manage_ClearFilters => Get("Manage_ClearFilters");

	public static string Manage_Select => Get("Manage_Select");

	public static string Manage_DeleteThisLua => Get("Manage_DeleteThisLua");

	public static string Manage_ResultsPerPage => Get("Manage_ResultsPerPage");

	public static string Manage_Action_ViewDetails => Get("Manage_Action_ViewDetails");

	public static string Manage_Action_Update => Get("Manage_Action_Update");

	public static string Manage_Action_OpenStore => Get("Manage_Action_OpenStore");

	public static string Manage_Action_OpenInSteam => Get("Manage_Action_OpenInSteam");

	public static string Manage_Action_Reveal => Get("Manage_Action_Reveal");

	public static string Manage_Action_CopyAppId => Get("Manage_Action_CopyAppId");

	public static string Manage_Action_RemoveDrm => Get("Manage_Action_RemoveDrm");

	public static string Manage_Action_ManageBuild => Get("Manage_Action_ManageBuild");

	public static string Manage_AboutHeader => Get("Manage_AboutHeader");

	public static string Manage_Info_Developer => Get("Manage_Info_Developer");

	public static string Manage_Info_Publisher => Get("Manage_Info_Publisher");

	public static string Manage_ActionsHeader => Get("Manage_ActionsHeader");

	public static string Manage_Steamless_Confirm_Title => Get("Manage_Steamless_Confirm_Title");

	public static string Manage_Steamless_Confirm_Body => Get("Manage_Steamless_Confirm_Body");

	public static string Manage_Steamless_Working => Get("Manage_Steamless_Working");

	public static string Manage_Toast_Steamless_Done => Get("Manage_Toast_Steamless_Done");

	public static string Manage_Steamless_NoInstall => Get("Manage_Steamless_NoInstall");

	public static string Manage_Steamless_Failed => Get("Manage_Steamless_Failed");

	public static string Manage_CopyAppIdTip => Get("Manage_CopyAppIdTip");

	public static string Manage_LoadingDepotInfo => Get("Manage_LoadingDepotInfo");

	public static string Manage_MissingHint => Get("Manage_MissingHint");

	public static string Manage_UnknownHint => Get("Manage_UnknownHint");

	public static string Manage_Clear => Get("Manage_Clear");

	public static string Manage_DeleteSelected => Get("Manage_DeleteSelected");

	public static string Manage_LoadingGames => Get("Manage_LoadingGames");

	public static string Manage_Opt_Any => Get("Manage_Opt_Any");

	public static string Manage_Opt_Free => Get("Manage_Opt_Free");

	public static string Manage_Opt_Paid => Get("Manage_Opt_Paid");

	public static string Manage_Sort_RecentlyAdded => Get("Manage_Sort_RecentlyAdded");

	public static string Manage_Sort_NameAZ => Get("Manage_Sort_NameAZ");

	public static string Manage_Sort_ReleaseNewest => Get("Manage_Sort_ReleaseNewest");

	public static string Manage_Sort_Metacritic => Get("Manage_Sort_Metacritic");

	public static string Manage_Sort_MostReviewed => Get("Manage_Sort_MostReviewed");

	public static string Manage_PageSize_All => Get("Manage_PageSize_All");

	public static string Manage_PageLabel => Get("Manage_PageLabel");

	public static string Manage_SelectionLabel => Get("Manage_SelectionLabel");

	public static string Manage_FetchingDetails => Get("Manage_FetchingDetails");

	public static string Manage_Empty_NoMatch => Get("Manage_Empty_NoMatch");

	public static string Manage_Empty_NoLuas => Get("Manage_Empty_NoLuas");

	public static string Manage_Empty_NoSteam => Get("Manage_Empty_NoSteam");

	public static string Manage_Toast_NotFound_Title => Get("Manage_Toast_NotFound_Title");

	public static string Manage_Toast_NotFound_Body => Get("Manage_Toast_NotFound_Body");

	public static string Manage_Toast_Refreshed_Title => Get("Manage_Toast_Refreshed_Title");

	public static string Manage_Toast_Refreshed_Body => Get("Manage_Toast_Refreshed_Body");

	public static string Manage_DepotError => Get("Manage_DepotError");

	public static string Manage_Toggle_InLua => Get("Manage_Toggle_InLua");

	public static string Manage_Toggle_Missing => Get("Manage_Toggle_Missing");

	public static string Manage_Toggle_Unknown => Get("Manage_Toggle_Unknown");

	public static string Manage_Depot => Get("Manage_Depot");

	public static string Manage_SharedDepot => Get("Manage_SharedDepot");

	public static string Manage_DlcName => Get("Manage_DlcName");

	public static string Manage_Delete_Title => Get("Manage_Delete_Title");

	public static string Manage_Delete_Body => Get("Manage_Delete_Body");

	public static string Manage_Delete_WithFiles_Body => Get("Manage_Delete_WithFiles_Body");

	public static string Manage_Delete_Action_UninstallAll => Get("Manage_Delete_Action_UninstallAll");

	public static string Manage_Delete_Action_KeepFiles => Get("Manage_Delete_Action_KeepFiles");

	public static string Manage_DeleteMany_Title => Get("Manage_DeleteMany_Title");

	public static string Manage_DeleteMany_Body => Get("Manage_DeleteMany_Body");

	public static string Manage_RemoveFailed_Title => Get("Manage_RemoveFailed_Title");

	public static string Manage_RemoveFailed_File => Get("Manage_RemoveFailed_File");

	public static string Manage_RemoveFailed_Named => Get("Manage_RemoveFailed_Named");

	public static string Manage_RemoveFailed_Count => Get("Manage_RemoveFailed_Count");

	public static string Manage_RestartSteam_Title => Get("Manage_RestartSteam_Title");

	public static string Manage_RestartSteam_Failed => Get("Manage_RestartSteam_Failed");

	public static string Fixes_Title => Get("Fixes_Title");

	public static string OnlineFix_Title => Get("OnlineFix_Title");

	public static string OnlineFix_Subtitle => Get("OnlineFix_Subtitle");

	public static string Fixes_Loading => Get("Fixes_Loading");

	public static string Fixes_Build => Get("Fixes_Build");

	public static string Fixes_Manifest => Get("Fixes_Manifest");

	public static string Fixes_Fix => Get("Fixes_Fix");

	public static string Fixes_Sort_AZ => Get("Fixes_Sort_AZ");

	public static string Fixes_Sort_ZA => Get("Fixes_Sort_ZA");

	public static string Fixes_Count => Get("Fixes_Count");

	public static string Fixes_Err_Load => Get("Fixes_Err_Load");

	public static string Fixes_Empty_None => Get("Fixes_Empty_None");

	public static string Fixes_SignIn => Get("Fixes_SignIn");

	public static string Fixes_SignInRequired => Get("Fixes_SignInRequired");

	public static string Fixes_Toast_DownloadFailed => Get("Fixes_Toast_DownloadFailed");

	public static string Fixes_Toast_DownloadFailed_Body => Get("Fixes_Toast_DownloadFailed_Body");

	public static string Fixes_Toast_InstallFailed => Get("Fixes_Toast_InstallFailed");

	public static string Fixes_Toast_InstallFailed_Body => Get("Fixes_Toast_InstallFailed_Body");

	public static string Fixes_Toast_FixInstalled => Get("Fixes_Toast_FixInstalled");

	public static string Fixes_Toast_FixInstalled_Body => Get("Fixes_Toast_FixInstalled_Body");

	public static string Fixes_Toast_GameNotFound => Get("Fixes_Toast_GameNotFound");

	public static string Fixes_Toast_GameNotFound_Body => Get("Fixes_Toast_GameNotFound_Body");

	public static string Fixes_Toast_PartiallyApplied => Get("Fixes_Toast_PartiallyApplied");

	public static string Fixes_Toast_PartiallyApplied_Body => Get("Fixes_Toast_PartiallyApplied_Body");

	public static string Fixes_Toast_FixApplied => Get("Fixes_Toast_FixApplied");

	public static string Fixes_Toast_FixApplied_Body => Get("Fixes_Toast_FixApplied_Body");

	public static string Fixes_Toast_CouldntApply => Get("Fixes_Toast_CouldntApply");

	public static string Fixes_Toast_Refreshed_Title => Get("Fixes_Toast_Refreshed_Title");

	public static string Fixes_Toast_Refreshed_Body => Get("Fixes_Toast_Refreshed_Body");

	public static string Fixes_Revert => Get("Fixes_Revert");

	public static string Fixes_Revert_Cancel => Get("Fixes_Revert_Cancel");

	public static string Fixes_Revert_Confirm_Title => Get("Fixes_Revert_Confirm_Title");

	public static string Fixes_Revert_Confirm_Body => Get("Fixes_Revert_Confirm_Body");

	public static string Fixes_Revert_Done => Get("Fixes_Revert_Done");

	public static string Fixes_Revert_Done_Body => Get("Fixes_Revert_Done_Body");

	public static string Fixes_Revert_Partial => Get("Fixes_Revert_Partial");

	public static string Fixes_Revert_Partial_Body => Get("Fixes_Revert_Partial_Body");

	public static string Fixes_Revert_Failed => Get("Fixes_Revert_Failed");

	public static string Fixes_Revert_NoRecord => Get("Fixes_Revert_NoRecord");

	public static string Fixes_Revert_Conflict => Get("Fixes_Revert_Conflict");

	public static string Fixes_Revert_Conflict_Body => Get("Fixes_Revert_Conflict_Body");

	public static string Fixes_Applied_Hint => Get("Fixes_Applied_Hint");

	public static string Fixes_MyGames => Get("Fixes_MyGames");

	public static string Fixes_MyGames_Count => Get("Fixes_MyGames_Count");

	public static string Fixes_MyGames_NotInstalled => Get("Fixes_MyGames_NotInstalled");

	public static string Add_BypassNotice => Get("Add_BypassNotice");

	public static string Add_Title => Get("Add_Title");

	public static string Add_Subtitle => Get("Add_Subtitle");

	public static string Add_SearchPlaceholder => Get("Add_SearchPlaceholder");

	public static string Add_Searching => Get("Add_Searching");

	public static string Add_BackToSearch => Get("Add_BackToSearch");

	public static string Add_Featured_TopSellers => Get("Add_Featured_TopSellers");

	public static string Add_Featured_NewReleases => Get("Add_Featured_NewReleases");

	public static string Add_PopularGames => Get("Add_PopularGames");

	public static string Add_PopularNow => Get("Add_PopularNow");

	public static string Add_PlayingNow => Get("Add_PlayingNow");

	public static string Add_Released => Get("Add_Released");

	public static string Add_Fetch => Get("Add_Fetch");

	public static string Add_Checking => Get("Add_Checking");

	public static string Add_Reveal => Get("Add_Reveal");

	public static string Add_Supporter => Get("Add_Supporter");

	public static string Add_Unlimited => Get("Add_Unlimited");

	public static string Add_RequiresOwnKey => Get("Add_RequiresOwnKey");

	public static string Add_Discord => Get("Add_Discord");

	public static string Add_JoinDiscord => Get("Add_JoinDiscord");

	public static string Add_Download => Get("Add_Download");

	public static string Add_NeedsHubcapKey => Get("Add_NeedsHubcapKey");

	public static string Add_NeedsHubcapKey_Tip => Get("Add_NeedsHubcapKey_Tip");

	public static string Add_Depots => Get("Add_Depots");

	public static string Add_Available => Get("Add_Available");

	public static string Add_Missing => Get("Add_Missing");

	public static string Add_NoKey => Get("Add_NoKey");

	public static string Add_DownloadLua => Get("Add_DownloadLua");

	public static string Add_Generating => Get("Add_Generating");

	public static string Add_DlcHint => Get("Add_DlcHint");

	public static string Add_AlreadyHaveFiles => Get("Add_AlreadyHaveFiles");

	public static string Add_WeeklyTopSellers => Get("Add_WeeklyTopSellers");

	public static string Add_LatestMonthHits => Get("Add_LatestMonthHits");

	public static string Add_SignIn_Dlc => Get("Add_SignIn_Dlc");

	public static string Add_SignIn_Download => Get("Add_SignIn_Download");

	public static string Add_Err_BaseGame => Get("Add_Err_BaseGame");

	public static string Add_Err_Generic => Get("Add_Err_Generic");

	public static string Add_Err_Download => Get("Add_Err_Download");

	public static string Add_Confirm_Replace => Get("Add_Confirm_Replace");

	public static string Add_Confirm_NoChanges => Get("Add_Confirm_NoChanges");

	public static string Add_Status_Cancelled => Get("Add_Status_Cancelled");

	public static string Add_Status_InstallFailed => Get("Add_Status_InstallFailed");

	public static string Add_Status_AddedManifests => Get("Add_Status_AddedManifests");

	public static string Add_Status_AddedFetch => Get("Add_Status_AddedFetch");

	public static string Add_FastFetch => Get("Add_FastFetch");

	public static string Add_FastFetch_Hint => Get("Add_FastFetch_Hint");

	public static string Add_FastFetch_NoSource => Get("Add_FastFetch_NoSource");

	public static string Add_FastFetch_Via => Get("Add_FastFetch_Via");

	public static string Confirm_OpenSteamDb => Get("Confirm_OpenSteamDb");

	public static string Confirm_Shared => Get("Confirm_Shared");

	public static string Confirm_ReviewChanges => Get("Confirm_ReviewChanges");

	public static string Confirm_Adding => Get("Confirm_Adding");

	public static string Confirm_Removing => Get("Confirm_Removing");

	public static string Confirm_Skip => Get("Confirm_Skip");

	public static string Confirm_Replace => Get("Confirm_Replace");

	public static string Plugin_Title => Get("Plugin_Title");

	public static string Plugin_Subtitle => Get("Plugin_Subtitle");

	public static string Plugin_CardTitle => Get("Plugin_CardTitle");

	public static string Plugin_Badge_UpdateAvailable => Get("Plugin_Badge_UpdateAvailable");

	public static string Plugin_Row_InstalledVersion => Get("Plugin_Row_InstalledVersion");

	public static string Plugin_Row_LatestVersion => Get("Plugin_Row_LatestVersion");

	public static string Plugin_Row_Frontend => Get("Plugin_Row_Frontend");

	public static string Plugin_Row_Loader => Get("Plugin_Row_Loader");

	public static string Plugin_Millennium_Coexisting => Get("Plugin_Millennium_Coexisting");

	public static string Plugin_Footer => Get("Plugin_Footer");

	public static string Plugin_About_Header => Get("Plugin_About_Header");

	public static string Plugin_Feature_StoreButton => Get("Plugin_Feature_StoreButton");

	public static string Plugin_Feature_AutoUpdate => Get("Plugin_Feature_AutoUpdate");

	public static string Plugin_Feature_Millennium => Get("Plugin_Feature_Millennium");

	public static string Plugin_Btn_Install => Get("Plugin_Btn_Install");

	public static string Plugin_Btn_Update => Get("Plugin_Btn_Update");

	public static string Plugin_Btn_Reinstall => Get("Plugin_Btn_Reinstall");

	public static string Plugin_Btn_Uninstall => Get("Plugin_Btn_Uninstall");

	public static string Plugin_Btn_CheckForUpdates => Get("Plugin_Btn_CheckForUpdates");

	public static string Plugin_Checking => Get("Plugin_Checking");

	public static string Plugin_Status_Installed => Get("Plugin_Status_Installed");

	public static string Plugin_Status_NotInstalled => Get("Plugin_Status_NotInstalled");

	public static string Plugin_Status_UpToDate => Get("Plugin_Status_UpToDate");

	public static string Plugin_Status_OutOfDate => Get("Plugin_Status_OutOfDate");

	public static string Plugin_Version_Unknown => Get("Plugin_Version_Unknown");

	public static string Plugin_Version_Offline => Get("Plugin_Version_Offline");

	public static string Plugin_Status_OfflineCheck => Get("Plugin_Status_OfflineCheck");

	public static string Plugin_Status_Port8080Busy => Get("Plugin_Status_Port8080Busy");

	public static string Plugin_Confirm_RestartBody => Get("Plugin_Confirm_RestartBody");

	public static string Plugin_Confirm_RestartCaption => Get("Plugin_Confirm_RestartCaption");

	public static string Plugin_Toast_Title => Get("Plugin_Toast_Title");

	public static string Plugin_Toast_Installed => Get("Plugin_Toast_Installed");

	public static string Plugin_Toast_InstallFailed => Get("Plugin_Toast_InstallFailed");

	public static string Plugin_Toast_Removed => Get("Plugin_Toast_Removed");

	public static string Plugin_Toast_UninstallFailed => Get("Plugin_Toast_UninstallFailed");

	public static string Plugin_Toast_UpdateAvailable => Get("Plugin_Toast_UpdateAvailable");

	public static string Plugin_Toast_UpToDate => Get("Plugin_Toast_UpToDate");

	public static string Plugin_Err_SteamNotFound => Get("Plugin_Err_SteamNotFound");

	public static string Plugin_Err_GithubUnreachable => Get("Plugin_Err_GithubUnreachable");

	public static string Plugin_Err_MissingAssets => Get("Plugin_Err_MissingAssets");

	public static string Plugin_Err_VerifyFailed => Get("Plugin_Err_VerifyFailed");

	public static string Plugin_Err_NoDataJackUIJs => Get("Plugin_Err_NoDataJackUIJs");

	public static string Builds_Title => Get("Builds_Title");

	public static string Builds_Subtitle => Get("Builds_Subtitle");

	public static string Builds_PinningPauseNote => Get("Builds_PinningPauseNote");

	public static string Builds_NoSelection => Get("Builds_NoSelection");

	public static string Builds_ActiveBuild => Get("Builds_ActiveBuild");

	public static string Builds_Active => Get("Builds_Active");

	public static string Builds_Variant_Default => Get("Builds_Variant_Default");

	public static string Builds_Variant_Build => Get("Builds_Variant_Build");

	public static string Builds_Variant_Preset => Get("Builds_Variant_Preset");

	public static string Builds_Pinned => Get("Builds_Pinned");

	public static string Builds_AutoUpdating => Get("Builds_AutoUpdating");

	public static string Builds_LatestBuild => Get("Builds_LatestBuild");

	public static string Builds_Manifest => Get("Builds_Manifest");

	public static string Builds_ManifestLatest => Get("Builds_ManifestLatest");

	public static string Builds_PinDisabled => Get("Builds_PinDisabled");

	public static string Builds_Meta_Depots => Get("Builds_Meta_Depots");

	public static string Builds_Meta_Unsaved => Get("Builds_Meta_Unsaved");

	public static string Builds_Source => Get("Builds_Source");

	public static string Builds_Action_Apply => Get("Builds_Action_Apply");

	public static string Builds_Action_Rename => Get("Builds_Action_Rename");

	public static string Builds_Action_Edit => Get("Builds_Action_Edit");

	public static string Builds_Action_Delete => Get("Builds_Action_Delete");

	public static string Builds_Action_Save => Get("Builds_Action_Save");

	public static string Builds_Action_SaveAsPreset => Get("Builds_Action_SaveAsPreset");

	public static string Builds_Action_Cancel => Get("Builds_Action_Cancel");

	public static string Builds_RenamePlaceholder => Get("Builds_RenamePlaceholder");

	public static string Builds_Editor_Title => Get("Builds_Editor_Title");

	public static string Builds_Delete_Title => Get("Builds_Delete_Title");

	public static string Builds_Delete_Body => Get("Builds_Delete_Body");

	public static string Builds_Delete_ActiveTip => Get("Builds_Delete_ActiveTip");

	public static string Builds_Apply_Done => Get("Builds_Apply_Done");

	public static string Builds_Apply_Failed => Get("Builds_Apply_Failed");

	public static string Builds_Save_Done => Get("Builds_Save_Done");

	public static string Builds_Save_Failed => Get("Builds_Save_Failed");

	public static string Builds_Preset_Saved => Get("Builds_Preset_Saved");

	public static string Builds_Action_SaveTo => Get("Builds_Action_SaveTo");

	public static string Builds_Action_SaveAsNew => Get("Builds_Action_SaveAsNew");

	public static string Builds_Save_Updated => Get("Builds_Save_Updated");

	public static string Builds_Depot_Lock => Get("Builds_Depot_Lock");

	public static string Builds_Depot_LockTip => Get("Builds_Depot_LockTip");

	public static string Builds_Depot_EnableTip => Get("Builds_Depot_EnableTip");

	public static string Builds_Depot_Search => Get("Builds_Depot_Search");

	public static string Builds_Depot_NoMatch => Get("Builds_Depot_NoMatch");

	public static string Builds_Depot_InactiveNote => Get("Builds_Depot_InactiveNote");

	public static string Manage_Action_LaunchOptions => Get("Manage_Action_LaunchOptions");

	public static string Launch_Title => Get("Launch_Title");

	public static string Launch_Loading => Get("Launch_Loading");

	public static string Launch_NotFound => Get("Launch_NotFound");

	public static string Launch_UnsupportedFormat => Get("Launch_UnsupportedFormat");

	public static string Launch_ReadFailed => Get("Launch_ReadFailed");

	public static string Launch_ExecutableRequired => Get("Launch_ExecutableRequired");

	public static string Launch_Add => Get("Launch_Add");

	public static string Launch_Delete => Get("Launch_Delete");

	public static string Launch_Field_Executable => Get("Launch_Field_Executable");

	public static string Launch_Field_Arguments => Get("Launch_Field_Arguments");

	public static string Launch_Field_WorkingDir => Get("Launch_Field_WorkingDir");

	public static string Launch_Field_Description => Get("Launch_Field_Description");

	public static string Launch_Field_Os => Get("Launch_Field_Os");

	public static string Launch_Field_Type => Get("Launch_Field_Type");

	public static string Launch_Field_BetaKey => Get("Launch_Field_BetaKey");

	public static string Launch_Field_BetaKey_Tip => Get("Launch_Field_BetaKey_Tip");

	public static string Launch_Field_OwnsDlc => Get("Launch_Field_OwnsDlc");

	public static string Launch_InstallPath => Get("Launch_InstallPath");

	public static string Launch_SteamRestartNote => Get("Launch_SteamRestartNote");

	public static string Launch_Restore => Get("Launch_Restore");

	public static string Launch_Restore_Tip => Get("Launch_Restore_Tip");

	public static string Launch_Restore_Title => Get("Launch_Restore_Title");

	public static string Launch_Restore_Body => Get("Launch_Restore_Body");

	public static string Launch_NothingToRestore => Get("Launch_NothingToRestore");

	public static string Launch_ApplyNow_Title => Get("Launch_ApplyNow_Title");

	public static string Launch_ApplyNow_Body => Get("Launch_ApplyNow_Body");

	public static string Launch_Staged => Get("Launch_Staged");

	public static string Launch_Applied => Get("Launch_Applied");

	public static string Launch_Applied_Restarted => Get("Launch_Applied_Restarted");

	public static string Launch_ApplyFailed => Get("Launch_ApplyFailed");

	public static string Launch_Drift_Title => Get("Launch_Drift_Title");

	public static string Launch_Drift_Body => Get("Launch_Drift_Body");

	public static string Launch_Drift_Action => Get("Launch_Drift_Action");

	public static string Err_SteamNotFound => Get("Err_SteamNotFound");

	public static string Err_GithubUnreachable => Get("Err_GithubUnreachable");

	public static string Err_UpdateServerUnreachable => Get("Err_UpdateServerUnreachable");

	public static string Err_Cancelled => Get("Err_Cancelled");

	public static string Err_CancelledByUser => Get("Err_CancelledByUser");

	public static string Err_ReleaseMissingDownload => Get("Err_ReleaseMissingDownload");

	public static string Err_ReleaseMissingFile => Get("Err_ReleaseMissingFile");

	public static string Err_VerifyFailed => Get("Err_VerifyFailed");

	public static string Err_VerifyFailedFile => Get("Err_VerifyFailedFile");

	public static string Err_DownloadMissingFiles => Get("Err_DownloadMissingFiles");

	public static string Err_WriteFailedCount => Get("Err_WriteFailedCount");

	public static string Err_WriteFailedFile => Get("Err_WriteFailedFile");

	public static string Err_OpenDownloadFailed => Get("Err_OpenDownloadFailed");

	public static string Err_NoSourceAvailable => Get("Err_NoSourceAvailable");

	public static string Auth_Err_Timeout => Get("Auth_Err_Timeout");

	public static string Auth_Err_TokenExchangeFailed => Get("Auth_Err_TokenExchangeFailed");

	public static string Auth_Err_TokenExchangeEmpty => Get("Auth_Err_TokenExchangeEmpty");

	public static string Auth_Err_NotSignedIn => Get("Auth_Err_NotSignedIn");

	public static string Auth_Err_RefreshFailed => Get("Auth_Err_RefreshFailed");

	public static string Auth_Err_RefreshEmpty => Get("Auth_Err_RefreshEmpty");

	public static string Api_Err_EmptyDownloadLink => Get("Api_Err_EmptyDownloadLink");

	public static string Api_Err_DownloadFailed => Get("Api_Err_DownloadFailed");

	public static string Api_Err_RequestFailed => Get("Api_Err_RequestFailed");

	public static string Api_Err_SessionExpired => Get("Api_Err_SessionExpired");

	public static string Hubcap_Err_InvalidKey => Get("Hubcap_Err_InvalidKey");

	public static string Hubcap_Err_LimitReached => Get("Hubcap_Err_LimitReached");

	public static string Hubcap_Err_NoManifest => Get("Hubcap_Err_NoManifest");

	public static string Hubcap_Err_DownloadFailed => Get("Hubcap_Err_DownloadFailed");

	public static string Nav_Downloads => Get("Nav_Downloads");

	public static string Downloads_Title => Get("Downloads_Title");

	public static string Downloads_Empty => Get("Downloads_Empty");

	public static string Downloads_Section_Active => Get("Downloads_Section_Active");

	public static string Downloads_Section_History => Get("Downloads_Section_History");

	public static string Downloads_Status_Queued => Get("Downloads_Status_Queued");

	public static string Downloads_Status_Downloading => Get("Downloads_Status_Downloading");

	public static string Downloads_Status_AwaitingConfirm => Get("Downloads_Status_AwaitingConfirm");

	public static string Downloads_Status_Installing => Get("Downloads_Status_Installing");

	public static string Downloads_Status_Completed => Get("Downloads_Status_Completed");

	public static string Downloads_Status_Failed => Get("Downloads_Status_Failed");

	public static string Downloads_Status_Cancelled => Get("Downloads_Status_Cancelled");

	public static string Downloads_Action_Cancel => Get("Downloads_Action_Cancel");

	public static string Downloads_Action_Retry => Get("Downloads_Action_Retry");

	public static string Downloads_Action_Remove => Get("Downloads_Action_Remove");

	public static string Downloads_Action_MoveUp => Get("Downloads_Action_MoveUp");

	public static string Downloads_Action_MoveDown => Get("Downloads_Action_MoveDown");

	public static string Downloads_Action_ClearHistory => Get("Downloads_Action_ClearHistory");

	public static string Downloads_Action_Review => Get("Downloads_Action_Review");

	public static string Downloads_Of => Get("Downloads_Of");

	public static string Downloads_Eta => Get("Downloads_Eta");

	public static string Downloads_ActionRequired => Get("Downloads_ActionRequired");

	public static string Downloads_Err_Interrupted => Get("Downloads_Err_Interrupted");

	public static string Downloads_Kind_Dlc => Get("Downloads_Kind_Dlc");

	public static string Fixes_NotInstalled_Hint => Get("Fixes_NotInstalled_Hint");

	public static string Downloads_Status_Paused => Get("Downloads_Status_Paused");

	public static string Downloads_Status_Verifying => Get("Downloads_Status_Verifying");

	public static string Downloads_Action_Pause => Get("Downloads_Action_Pause");

	public static string Downloads_Action_Resume => Get("Downloads_Action_Resume");

	public static string Downloads_Kind_Depot => Get("Downloads_Kind_Depot");

	public static string Downloads_Depots_Progress => Get("Downloads_Depots_Progress");

	public static string Depot_Err_Tool => Get("Depot_Err_Tool");

	public static string Depot_Err_NoKeys => Get("Depot_Err_NoKeys");

	public static string Depot_Err_NoSpace => Get("Depot_Err_NoSpace");

	public static string Depot_Err_Failed => Get("Depot_Err_Failed");

	public static string Depot_Status_Done => Get("Depot_Status_Done");

	public static string Builds_Action_Download => Get("Builds_Action_Download");

	public static string Builds_Select_Title => Get("Builds_Select_Title");

	public static string Builds_Select_Confirm => Get("Builds_Select_Confirm");

	public static string Builds_Select_NoManifest => Get("Builds_Select_NoManifest");

	public static string Builds_Select_SignIn => Get("Builds_Select_SignIn");

	public static string Depot_Err_SignIn => Get("Depot_Err_SignIn");

	public static string Depot_Err_NoManifest => Get("Depot_Err_NoManifest");

	public static string Downloads_Depot_FetchingManifest => Get("Downloads_Depot_FetchingManifest");

	public static string Builds_Select_All => Get("Builds_Select_All");

	public static string Builds_Select_None => Get("Builds_Select_None");

	public static string Builds_Select_ChooseFolder => Get("Builds_Select_ChooseFolder");

	public static string Builds_Select_SaveTo => Get("Builds_Select_SaveTo");

	public static string Builds_Select_Space => Get("Builds_Select_Space");

	public static string Downloads_Depots_Preparing => Get("Downloads_Depots_Preparing");

	public static string Downloads_Depots_GettingTool => Get("Downloads_Depots_GettingTool");

	public static string Downloads_Kind_Tool => Get("Downloads_Kind_Tool");

	public static string Downloads_SteamAutoCrack => Get("Downloads_SteamAutoCrack");

	public static string Downloads_SAC_GettingRuntime => Get("Downloads_SAC_GettingRuntime");

	public static string Downloads_SAC_GettingTool => Get("Downloads_SAC_GettingTool");

	public static string Downloads_SAC_Launched => Get("Downloads_SAC_Launched");

	public static string Downloads_SAC_Err_Runtime => Get("Downloads_SAC_Err_Runtime");

	public static string Downloads_SAC_Err_Restart => Get("Downloads_SAC_Err_Restart");

	public static string Downloads_SAC_Err_Tool => Get("Downloads_SAC_Err_Tool");

	public static string Downloads_SAC_Err_Launch => Get("Downloads_SAC_Err_Launch");

	public static string Downloads_SAC_Updated => Get("Downloads_SAC_Updated");

	public static string Downloads_Depot_PreAllocating => Get("Downloads_Depot_PreAllocating");

	public static string Downloads_Depot_Validating => Get("Downloads_Depot_Validating");

	public static string Depot_Cancel_Title => Get("Depot_Cancel_Title");

	public static string Depot_Cancel_Body => Get("Depot_Cancel_Body");

	public static string Depot_Cancel_DeleteFailed => Get("Depot_Cancel_DeleteFailed");

	public static string Common_CopyAppId => Get("Common_CopyAppId");

	public static string Common_ShowInFolder => Get("Common_ShowInFolder");

	public static string Err_ClipboardBusy => Get("Err_ClipboardBusy");

	public static string Err_PathMissing => Get("Err_PathMissing");

	public static string Builds_Select_NoKey => Get("Builds_Select_NoKey");

	public static string Depot_Err_BadKey => Get("Depot_Err_BadKey");

	public static string Depot_Err_NoKeyFor => Get("Depot_Err_NoKeyFor");

	public static string Builds_Select_SharedHint => Get("Builds_Select_SharedHint");

	public static string Downloads_ClearHistory_Confirm => Get("Downloads_ClearHistory_Confirm");

	public static string Nav_CloudSaves => Get("Nav_CloudSaves");

	public static string CloudSaves_Title => Get("CloudSaves_Title");

	public static string CloudSaves_Subtitle => Get("CloudSaves_Subtitle");

	public static string CloudSaves_Scan => Get("CloudSaves_Scan");

	public static string CloudSaves_ScanTooltip => Get("CloudSaves_ScanTooltip");

	public static string CloudSaves_BackupAll => Get("CloudSaves_BackupAll");

	public static string CloudSaves_BackupAllTooltip => Get("CloudSaves_BackupAllTooltip");

	public static string CloudSaves_SyncCloud => Get("CloudSaves_SyncCloud");

	public static string CloudSaves_SyncCloudTooltip => Get("CloudSaves_SyncCloudTooltip");

	public static string CloudSaves_RestoreCloud => Get("CloudSaves_RestoreCloud");

	public static string CloudSaves_RestoreCloudTooltip => Get("CloudSaves_RestoreCloudTooltip");

	public static string CloudSaves_Provider => Get("CloudSaves_Provider");

	public static string CloudSaves_ConfigureRclone => Get("CloudSaves_ConfigureRclone");

	public static string CloudSaves_AutoSync => Get("CloudSaves_AutoSync");

	public static string CloudSaves_AutoSyncTooltip => Get("CloudSaves_AutoSyncTooltip");

	public static string CloudSaves_Connect => Get("CloudSaves_Connect");

	public static string CloudSaves_Disconnect => Get("CloudSaves_Disconnect");

	public static string CloudSaves_Connected => Get("CloudSaves_Connected");

	public static string CloudSaves_NotConnected => Get("CloudSaves_NotConnected");

	public static string CloudSaves_Snapshots => Get("CloudSaves_Snapshots");

	public static string CloudSaves_Restore => Get("CloudSaves_Restore");

	public static string CloudSaves_Delete => Get("CloudSaves_Delete");

	public static string CloudSaves_BackupNow => Get("CloudSaves_BackupNow");

	public static string CloudSaves_OpenFolder => Get("CloudSaves_OpenFolder");

	public static string CloudSaves_NoSavesFound => Get("CloudSaves_NoSavesFound");

	public static string CloudSaves_NoSnapshots => Get("CloudSaves_NoSnapshots");

	public static string Launch_Edit => Get("Launch_Edit");

	public static string GameTools_RestartReason_Playtime => Get("GameTools_RestartReason_Playtime");

	public static string Launch_AllOverrides_Empty => Get("Launch_AllOverrides_Empty");

	public static string GameTools_Hidden => Get("GameTools_Hidden");

	public static string GameTools_Protected => Get("GameTools_Protected");

	public static string GameTools_SearchAchievements => Get("GameTools_SearchAchievements");

	public static string Launch_RestoreAll => Get("Launch_RestoreAll");

	public static string GameTools_NoSchema => Get("GameTools_NoSchema");

	public static string GameTools_UnlockAll => Get("GameTools_UnlockAll");

	public static string GameTools_LockAll => Get("GameTools_LockAll");

	public static string Launch_RestoreAll_Title => Get("Launch_RestoreAll_Title");

	public static string GameTools_RestartReason_CloudRedirect => Get("GameTools_RestartReason_CloudRedirect");

	public static string GameTools_Tab_Achievements => Get("GameTools_Tab_Achievements");

	public static string Nav_GameTools => Get("Nav_GameTools");

	public static string GameTools_Tab_Playtime => Get("GameTools_Tab_Playtime");

	public static string GameTools_NoAchievementMatch => Get("GameTools_NoAchievementMatch");

	public static string GameTools_NoStats => Get("GameTools_NoStats");

	public static string GameTools_UnlockedAt => Get("GameTools_UnlockedAt");

	public static string GameTools_Saved_File => Get("GameTools_Saved_File");

	public static string GameTools_Saved_Live => Get("GameTools_Saved_Live");

	public static string GameTools_Set_Base => Get("GameTools_Set_Base");

	public static string GameTools_RestartReason_Launch => Get("GameTools_RestartReason_Launch");

	public static string GameTools_NoAccount => Get("GameTools_NoAccount");

	public static string Launch_RestoreAll_Body => Get("Launch_RestoreAll_Body");

	public static string Launch_NoOverrides => Get("Launch_NoOverrides");

	public static string Launch_AllOverrides => Get("Launch_AllOverrides");

	public static string GameTools_LiveRejected => Get("GameTools_LiveRejected");

	public static string GameTools_RestartRequired => Get("GameTools_RestartRequired");

	public static string GameTools_Playtime_None => Get("GameTools_Playtime_None");

	public static string GameTools_SaveFailed => Get("GameTools_SaveFailed");

	public static string GameTools_NoAchievements => Get("GameTools_NoAchievements");

	public static string GameTools_PickGame => Get("GameTools_PickGame");

	public static string GameTools_Tab_Stats => Get("GameTools_Tab_Stats");

	public static string GameTools_Playtime_Hours => Get("GameTools_Playtime_Hours");

	public static string GameTools_FetchingSchema => Get("GameTools_FetchingSchema");

	public static string GameTools_FetchFailed => Get("GameTools_FetchFailed");

	public static string Get(string key)
	{
		return Rm.GetString(key, CultureInfo.CurrentUICulture) ?? key;
	}
}
