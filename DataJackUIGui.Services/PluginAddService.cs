using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using DataJackUIGui.Models;
using DataJackUIGui.Resources;
using DataJackUIGui.Services.Downloads;

namespace DataJackUIGui.Services;

public class PluginAddService(DataJackUIApiClient api, SettingsService settings, AuthService auth, DownloadQueue queue, ManifestJobFactory jobs)
{
	public class SourceRow
	{
		public string Name { get; set; } = "";

		public string DisplayName { get; set; } = "";

		public string Status { get; set; } = "";

		public bool NeedsKey { get; set; }

		public bool Locked { get; set; }

		public string? Stats { get; set; }

		public bool Downloading { get; set; }

		public double Progress { get; set; }

		public bool Indeterminate { get; set; }

		public bool Available => Status == "available";

		public bool CanDownload
		{
			get
			{
				if (Available)
				{
					return !Locked;
				}
				return false;
			}
		}
	}

	public class AddState
	{
		public long AppId;

		public string? GameName;

		public bool Checking;

		public bool FastFetch;

		public bool SourcesLoaded;

		public List<SourceRow> Sources = new List<SourceRow>();

		public string? InstallStatus;

		public bool InstallFailed;

		public string? Error;

		public bool Busy;

		public HashSet<string> TriedSources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	}

	private readonly ConcurrentDictionary<long, AddState> _states = new ConcurrentDictionary<long, AddState>();

	public AddState? GetState(long appId)
	{
		if (!_states.TryGetValue(appId, out AddState? s))
		{
			return null;
		}
		return s;
	}

	public void Start(long appId, string? gameName = null)
	{
		AddState state = new AddState
		{
			AppId = appId,
			Checking = true,
			FastFetch = settings.FastFetch,
			GameName = (string.IsNullOrWhiteSpace(gameName) ? null : gameName.Trim())
		};
		_states[appId] = state;
		PluginLog.Log($"PluginAdd.Start appid={appId} fastFetch={state.FastFetch} guest={auth.IsGuest}");
		Task.Run(() => CheckAsync(appId, state));
	}

	public void Pick(long appId, string sourceName)
	{
		if (!_states.TryGetValue(appId, out AddState? state))
		{
			PluginLog.Log($"PluginAdd.Pick appid={appId} source='{sourceName}' -> NO STATE (Start not called?)");
			return;
		}
		if (state.Busy)
		{
			PluginLog.Log($"PluginAdd.Pick appid={appId} source='{sourceName}' -> BUSY, ignored");
			return;
		}
		SourceRow? row = state.Sources.FirstOrDefault((SourceRow r) => string.Equals(r.Name, sourceName, StringComparison.OrdinalIgnoreCase) || string.Equals(r.DisplayName, sourceName, StringComparison.OrdinalIgnoreCase));
		if (row == null)
		{
			PluginLog.Log($"PluginAdd.Pick appid={appId} source='{sourceName}' -> ROW NOT FOUND. have=[{string.Join(", ", state.Sources.Select((SourceRow s) => s.Name))}]");
			return;
		}
		PluginLog.Log($"PluginAdd.Pick appid={appId} source='{row.Name}' canDownload={row.CanDownload} needsKey={row.NeedsKey} -> downloading");
		Task.Run(() => DownloadAsync(appId, state, row));
	}

	private async Task CheckAsync(long appId, AddState state)
	{
		_ = 3;
		try
		{
			Task<string?>? nameTask = (string.IsNullOrEmpty(state.GameName) ? SafeGetGameNameAsync(appId) : null);
			List<SourceRow> rows = await BuildSourceRowsAsync(appId);
			if (nameTask != null)
			{
				state.GameName = await nameTask;
			}
			if (state.FastFetch)
			{
				await HandleFastFetchFallbackAsync(appId, state, rows);
				return;
			}
			PublishSources(state, rows, appId);
			await FillBadgesAsync(rows);
		}
		catch (Exception ex)
		{
			state.Error = ex.Message;
			state.Checking = false;
			PluginLog.Log($"PluginAdd.Check appid={appId} EXCEPTION: {ex}");
		}
	}

	private async Task<List<SourceRow>> BuildSourceRowsAsync(long appId)
	{
		Dictionary<string, string> statuses = await api.CheckSourcesAsync(appId.ToString());
		try
		{
			if (await api.CheckDepotBoxManifestAvailabilityAsync(appId.ToString()))
			{
				statuses["DepotBox"] = "available";
			}
		}
		catch
		{
		}
		return statuses.OrderByDescending<KeyValuePair<string, string>, int>((KeyValuePair<string, string> kv) => SourceMeta.GetPriority(kv.Key)).Select(delegate(KeyValuePair<string, string> kv)
		{
			SourceMeta.Meta meta = SourceMeta.Get(kv.Key);
			return new SourceRow
			{
				Name = kv.Key,
				DisplayName = (meta.DisplayName ?? kv.Key),
				Status = kv.Value,
				NeedsKey = meta.RequiresUserKey
			};
		}).ToList();
	}

	private async Task HandleFastFetchFallbackAsync(long appId, AddState state, List<SourceRow> rows)
	{
		PublishSources(state, rows, appId);
		SourceRow? best = (from r in rows
			where r.CanDownload && !state.TriedSources.Contains(r.Name)
			orderby SourceMeta.GetPriority(r.Name) descending
			select r).FirstOrDefault();
		if (best == null)
		{
			state.Error = Strings.Err_NoSourceAvailable;
			PluginLog.Log($"PluginAdd.Check appid={appId} FastFetch: no downloadable source");
		}
		else
		{
			state.TriedSources.Add(best.Name);
			await DownloadAsync(appId, state, best);
		}
	}

	private void PublishSources(AddState state, List<SourceRow> rows, long appId)
	{
		state.Sources = rows;
		state.SourcesLoaded = true;
		state.Checking = false;
		PluginLog.Log($"PluginAdd.Check appid={appId} sources=[{string.Join(", ", rows.Select((SourceRow r) => $"{r.Name}({r.Status},lock={r.Locked})"))}] fastFetch={state.FastFetch}");
	}

	private async Task<string?> SafeGetGameNameAsync(long appId)
	{
		try
		{
			return (await api.GetDetailsAsync(appId.ToString()))?.Name;
		}
		catch
		{
			return null;
		}
	}

	private async Task FillBadgesAsync(List<SourceRow> rows)
	{
		if (!auth.IsGuest)
		{
			await FillStandardBadgeAsync(rows);
		}
	}

	private async Task FillStandardBadgeAsync(List<SourceRow> rows)
	{
		try
		{
			Task<StandardUsage?> usageTask = api.GetStandardUsageAsync();
			Task<SupporterStatus?> supporterTask = api.GetSupporterStatusAsync();
			await Task.WhenAll(usageTask, supporterTask);
			StandardUsage? usage = usageTask.Result;
			bool isSupporter = supporterTask.Result?.IsSupporter ?? false;
			foreach (SourceRow r in rows.Where((SourceRow sourceRow) => !sourceRow.NeedsKey))
			{
				if (usage is not null)
				{
					r.Stats = (isSupporter ? $"{usage.Used} / Unlimited" : $"{usage.Used}/{usage.Limit}");
				}
			}
		}
		catch
		{
		}
	}

	private async Task DownloadAsync(long appId, AddState state, SourceRow row)
	{
		if (state.Busy)
		{
			return;
		}
		state.Busy = true;
		state.Error = null;
		state.InstallStatus = null;
		state.InstallFailed = false;
		row.Downloading = true;
		row.Indeterminate = true;
		row.Progress = 0.0;
		try
		{
			DownloadJob job = jobs.CreateManifestJob(appId, state.GameName, row.Name, row.NeedsKey);
			DownloadItem item = queue.Enqueue(job);
			item.PropertyChanged += OnChanged;
			try
			{
				JobResult? result = await item.Completion;
				if (result is null || !result.Ok)
				{
					PluginLog.Log($"PluginAdd.Download appid={appId} source='{row.Name}' FAILED: {result?.Message ?? item.Message}");
					if (state.FastFetch)
					{
						SourceRow? nextRow = (from r in state.Sources
							where r.CanDownload && !state.TriedSources.Contains(r.Name)
							orderby SourceMeta.GetPriority(r.Name) descending
							select r).FirstOrDefault();
						if (nextRow != null)
						{
							PluginLog.Log($"PluginAdd.Download appid={appId} falling back to next source='{nextRow.Name}'");
							state.TriedSources.Add(nextRow.Name);
							row.Downloading = false;
							row.Indeterminate = false;
							state.Busy = false;
							await DownloadAsync(appId, state, nextRow);
							return;
						}
					}
					state.Error = result?.Message ?? item.Message;
					state.InstallFailed = true;
				}
				else
				{
					state.InstallStatus = result.Message + " " + string.Format(Strings.Add_FastFetch_Via, row.Name);
					PluginLog.Log($"PluginAdd.Download appid={appId} source='{row.Name}' OK: {state.InstallStatus}");
				}
			}
			finally
			{
				item.PropertyChanged -= OnChanged;
			}
			void OnChanged(object? sender, PropertyChangedEventArgs e)
			{
				row.Indeterminate = item.IsIndeterminate;
				row.Progress = item.Percent;
				row.Downloading = item.IsActive;
			}
		}
		catch (Exception ex)
		{
			PluginLog.Log($"PluginAdd.Download appid={appId} source='{row.Name}' EXCEPTION: {ex}");
			if (state.FastFetch)
			{
				SourceRow? nextRow2 = (from r in state.Sources
					where r.CanDownload && !state.TriedSources.Contains(r.Name)
					orderby SourceMeta.GetPriority(r.Name) descending
					select r).FirstOrDefault();
				if (nextRow2 != null)
				{
					PluginLog.Log($"PluginAdd.Download appid={appId} falling back after exception to next source='{nextRow2.Name}'");
					state.TriedSources.Add(nextRow2.Name);
					row.Downloading = false;
					row.Indeterminate = false;
					state.Busy = false;
					await DownloadAsync(appId, state, nextRow2);
					return;
				}
			}
			state.Error = ex.Message;
			state.InstallFailed = true;
		}
		finally
		{
			row.Downloading = false;
			row.Indeterminate = false;
			state.Busy = false;
		}
	}
}
