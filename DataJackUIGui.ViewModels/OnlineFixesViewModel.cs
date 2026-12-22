using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;
using DataJackUIGui.Services;
using DataJackUIGui.Services.Downloads;

namespace DataJackUIGui.ViewModels;

public class OnlineFixesViewModel : FixesViewModel
{
	private readonly DataJackUIApiClient _api;

	private readonly CoverCache _covers;

	private readonly SteamService _steam;

	private readonly SteamLibraryService _library;

	private readonly ManifestJobFactory _jobs;

	private readonly DownloadQueue _queue;

	private readonly ToastService _toast;

	private readonly AuthService _auth;

	private readonly SteamAppListCache _appList;

	public virtual string HeaderTitle => Strings.Nav_OnlineFix;

	public OnlineFixesViewModel(DataJackUIApiClient api, AuthService auth, CoverCache covers, SteamAppInfoCache appInfo, SteamAppListCache appList, ToastService toast, SettingsService settings, DownloadQueue queue, ManifestJobFactory jobs, SteamLibraryService library, SteamService steam)
		: base(api, auth, covers, appInfo, appList, toast, settings, queue, jobs, library, steam)
	{
		_api = api;
		_auth = auth;
		_covers = covers;
		_steam = steam;
		_library = library;
		_jobs = jobs;
		_queue = queue;
		_toast = toast;
		_appList = appList;
	}

	public override async Task LoadAsync(bool force = false)
	{
		if (!force && _allGames.Count > 0)
		{
			return;
		}
		base.IsLoading = true;
		try
		{
			DenuvoListingsResponse? data = await _api.GetOnlineFixListingsAsync();
			if (data == null)
			{
				base.EmptyMessage = Strings.Fixes_Err_Load;
				return;
			}
			_allGames = ((IEnumerable<DenuvoGameListing>)data.Games).Select((Func<DenuvoGameListing, FixGameCardVm>)((DenuvoGameListing g) => new OnlineFixGameCardVm(g, _covers, this))).ToList();
			PopulateTags();
			HashSet<long> installedAppIds = ((!_steam.IsValid) ? new HashSet<long>() : (await Task.Run(() => (from i in LuaInstaller.EnumerateInstalled(_steam)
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
			base.Loaded = true;
		}
	}

	protected override void OnPageSliced(IReadOnlyList<FixGameCardVm> slice)
	{
		base.OnPageSliced(slice);
		Task.Run(delegate
		{
			foreach (OnlineFixGameCardVm card in slice.OfType<OnlineFixGameCardVm>())
			{
				long num = ResolveAppId(card);
				if (num > 0)
				{
					bool applied = _jobs.HasAppliedFix(num, card.AppId);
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

	public new long ResolveAppId(FixGameCardVm card)
	{
		return base.ResolveAppId(card);
	}

	public async Task ShowCardNotesAsync(OnlineFixGameCardVm card)
	{
		if (!string.IsNullOrWhiteSpace(card.Notes))
		{
			await UiMessageBox.ShowConfirmAsync(card.Name + " - Setup Notes", card.Notes, "OK", "");
			return;
		}
		card.IsLoadingNotes = true;
		try
		{
			string? notes = null;
			string? targetUrl = ((!string.IsNullOrWhiteSpace(card.OnlineUrl)) ? card.OnlineUrl : null);
			if (string.IsNullOrWhiteSpace(targetUrl) && !string.IsNullOrWhiteSpace(card.AppId) && card.AppId.StartsWith("of_", StringComparison.OrdinalIgnoreCase))
			{
				string idNum = card.AppId.Substring(3);
				targetUrl = "https://online-fix.me/games/survival/" + idNum + "-po-seti.html";
			}
			if (!string.IsNullOrWhiteSpace(targetUrl))
			{
				notes = await _api.GetOnlineFixNotesAsync(targetUrl);
			}
			if (string.IsNullOrWhiteSpace(notes))
			{
				long appId = ResolveAppId(card);
				string searchKey = ((appId > 0) ? appId.ToString() : card.AppId);
				if (!string.IsNullOrWhiteSpace(targetUrl))
				{
					notes = (await _api.ScrapeOnlineFixArticleUrlAsync(searchKey, targetUrl, card.Name))?.Notes;
				}
				if (string.IsNullOrWhiteSpace(notes))
				{
					notes = (await _api.ScrapeOnlineFixForGameAsync(searchKey, card.Name))?.Notes;
				}
			}
			if (!string.IsNullOrWhiteSpace(notes))
			{
				card.Notes = notes;
			}
			await UiMessageBox.ShowConfirmAsync(card.Name + " - Setup Notes", (!string.IsNullOrWhiteSpace(notes)) ? notes : "No special setup notes found for this game.", "OK", "");
		}
		catch (Exception ex)
		{
			await UiMessageBox.ShowConfirmAsync(card.Name + " - Setup Notes", "Unable to load setup notes: " + ex.Message, "OK", "");
		}
		finally
		{
			card.IsLoadingNotes = false;
		}
	}

	public async Task ApplyCardFixAsync(OnlineFixGameCardVm card)
	{
		if (card.IsBusy)
		{
			return;
		}
		long appId = ResolveAppId(card);
		string? installDir = ((appId > 0) ? _library.GetInstallDir(appId) : null);
		if (string.IsNullOrEmpty(installDir) || !Directory.Exists(installDir))
		{
			_toast.Show(Strings.Fixes_Toast_GameNotFound, string.Format(Strings.Fixes_Toast_GameNotFound_Body, card.Name), error: true);
			return;
		}
		card.IsBusy = true;
		try
		{
			string searchKey = ((appId > 0) ? appId.ToString() : card.AppId);
			DataJackUIApiClient.OnlineFixScrapeResult? onlineFixScrapeResult = (string.IsNullOrWhiteSpace(card.OnlineUrl) ? (await _api.ScrapeOnlineFixForGameAsync(searchKey, card.Name)) : (await _api.ScrapeOnlineFixArticleUrlAsync(searchKey, card.OnlineUrl, card.Name)));
			string fixId = card.AppId;
			string fallbackName = onlineFixScrapeResult?.FixFileName ?? (card.AppId + "_fix.zip");
			string fixTitle = onlineFixScrapeResult?.Title ?? (card.Name + " Online Fix");
			DownloadJob job = _jobs.CreateDenuvoJob(fixId, "fix", fallbackName, appId, card.Name, fixTitle, delegate(DownloadItem item, JobResult? result)
			{
				card.IsBusy = false;
				if (result is null && item.Status == DownloadStatus.Failed)
				{
					_toast.Show(Strings.Fixes_Toast_DownloadFailed, item.Message ?? Strings.Fixes_Toast_DownloadFailed_Body, error: true);
				}
				else if (result is not null && result.Ok)
				{
					card.IsApplied = true;
				}
			});
			DownloadItem queueItem = _queue.Enqueue(job);
			card.DownloadItem = queueItem;
		}
		catch (Exception ex)
		{
			card.IsBusy = false;
			_toast.Show(Strings.Fixes_Toast_DownloadFailed, ex.Message, error: true);
		}
	}

	public async Task RevertCardFixAsync(OnlineFixGameCardVm card)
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
			if ((await Task.Run(() => _jobs.RevertGameFix(appId, card.AppId, card.Name))).Ok)
			{
				card.IsApplied = false;
			}
		}
		finally
		{
			card.IsBusy = false;
		}
	}
}
