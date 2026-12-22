using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using DataJackUIGui.Resources;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DataJackUIGui.Services.Downloads;

public class DownloadQueue : IHostedService, IDisposable
{
	private readonly CacheService _cache;

	private readonly ILogger<DownloadQueue> _log;

	private readonly SemaphoreSlim _kick = new SemaphoreSlim(0);

	private readonly SemaphoreSlim _installGate = new SemaphoreSlim(1, 1);

	private static readonly TimeSpan AutoDismissDelay = TimeSpan.FromSeconds(3.0);

	private readonly CancellationTokenSource _shutdown = new CancellationTokenSource();

	private Task? _pump;

	private Dispatcher Dispatcher => Application.Current?.Dispatcher ?? System.Windows.Threading.Dispatcher.CurrentDispatcher;

	public ObservableCollection<DownloadItem> Items { get; } = new ObservableCollection<DownloadItem>();

	public ObservableCollection<DownloadHistoryEntry> History { get; } = new ObservableCollection<DownloadHistoryEntry>();

	public int ActiveCount => Items.Count((DownloadItem i) => i.IsActive);

	public event Action? StateChanged;

	public DownloadQueue(CacheService cache, ILogger<DownloadQueue> log)
	{
		_cache = cache;
		_log = log;
	}

	public Task StartAsync(CancellationToken ct)
	{
		foreach (DownloadHistoryRecord r in from downloadHistoryRecord in _cache.GetDownloadHistory()
			orderby downloadHistoryRecord.CompletedAtMs descending
			select downloadHistoryRecord)
		{
			History.Add(new DownloadHistoryEntry(r));
		}
		_pump = Task.Run(() => PumpAsync(_shutdown.Token), CancellationToken.None);
		return Task.CompletedTask;
	}

	public async Task StopAsync(CancellationToken ct)
	{
		_shutdown.Cancel();
		List<DownloadItem> active = new List<DownloadItem>();
		await Dispatcher.InvokeAsync(() => active = Items.Where((DownloadItem i) => i.IsActive).ToList());
		foreach (DownloadItem item in active)
		{
			try
			{
				item.Cts.Cancel();
			}
			catch
			{
			}
		}
		await Dispatcher.InvokeAsync(delegate
		{
			foreach (DownloadItem current in active)
			{
				if (current.IsActive)
				{
					DownloadItem downloadItem = current;
					if (downloadItem.Message == null)
					{
						string text = (downloadItem.Message = Strings.Downloads_Err_Interrupted);
					}
					current.Status = DownloadStatus.Cancelled;
					History.Insert(0, new DownloadHistoryEntry(DownloadHistoryEntry.From(current, DownloadStatus.Cancelled)));
					current.SettleCompletion(null);
				}
			}
			PersistHistory();
		});
		if (_pump != null)
		{
			try
			{
				await _pump.WaitAsync(TimeSpan.FromSeconds(3.0), ct);
			}
			catch
			{
			}
		}
	}

	public void Dispose()
	{
		_shutdown.Dispose();
		_kick.Dispose();
		_installGate.Dispose();
	}

	public DownloadItem Enqueue(DownloadJob job)
	{
		return Dispatcher.Invoke(delegate
		{
			DownloadItem? downloadItem = FindActiveCore(job.DedupeKey);
			if (downloadItem != null)
			{
				_log.LogDebug("Download already queued, reusing item: {Key}", job.DedupeKey);
				return downloadItem;
			}
			DownloadItem downloadItem2 = new DownloadItem(job);
			Items.Add(downloadItem2);
			downloadItem2.PropertyChanged += OnItemPropertyChanged;
			this.StateChanged?.Invoke();
			Kick();
			return downloadItem2;
		});
	}

	public DownloadItem? FindActive(string dedupeKey)
	{
		return Dispatcher.Invoke(() => FindActiveCore(dedupeKey));
	}

	private DownloadItem? FindActiveCore(string dedupeKey)
	{
		return Items.FirstOrDefault((DownloadItem i) => i.IsActive && string.Equals(i.Job.DedupeKey, dedupeKey, StringComparison.OrdinalIgnoreCase));
	}

	public void Cancel(DownloadItem item)
	{
		Dispatcher.Invoke(delegate
		{
			if (item.IsActive)
			{
				DownloadStatus status = item.Status;
				bool flag = ((status == DownloadStatus.Queued || status == DownloadStatus.Paused) ? true : false);
				bool flag2 = flag;
				try
				{
					item.Cts.Cancel();
				}
				catch
				{
				}
				if (flag2)
				{
					item.PauseRequested = false;
					Finish(item, DownloadStatus.Cancelled, Strings.Err_CancelledByUser, null);
				}
				Kick();
			}
		});
	}

	public void Pause(DownloadItem item)
	{
		Dispatcher.Invoke(delegate
		{
			if (item.CanPause)
			{
				item.PauseRequested = true;
				item.Status = DownloadStatus.Paused;
				item.BytesPerSecond = 0.0;
				item.Eta = null;
				try
				{
					item.Cts.Cancel();
				}
				catch
				{
				}
				this.StateChanged?.Invoke();
			}
		});
	}

	public void Resume(DownloadItem item)
	{
		Dispatcher.Invoke(delegate
		{
			if (item.CanResume)
			{
				item.PauseRequested = false;
				item.NeedsValidate = true;
				item.ResetCts();
				item.Status = DownloadStatus.Queued;
				this.StateChanged?.Invoke();
				Kick();
			}
		});
	}

	public DownloadItem Retry(DownloadItem item)
	{
		Dispatcher.Invoke(delegate
		{
			Remove(item);
		});
		DownloadItem fresh = Enqueue(item.Job);
		if (item.Job.Kind == DownloadKind.Depot && fresh != item)
		{
			foreach (long id in item.CompletedDepots)
			{
				fresh.CompletedDepots.Add(id);
			}
			foreach (string f in item.CreatedFiles)
			{
				fresh.CreatedFiles.Add(f);
			}
			fresh.NeedsValidate = true;
		}
		return fresh;
	}

	public void Move(DownloadItem item, int delta)
	{
		Dispatcher.Invoke(delegate
		{
			if (item.Status == DownloadStatus.Queued)
			{
				int num = Items.IndexOf(item);
				if (num >= 0)
				{
					int num2 = Math.Clamp(num + delta, 0, Items.Count - 1);
					if (num2 != num)
					{
						Items.Move(num, num2);
						Kick();
					}
				}
			}
		});
	}

	public void Remove(DownloadItem item)
	{
		Dispatcher.Invoke(delegate
		{
			if (!item.IsActive)
			{
				item.PropertyChanged -= OnItemPropertyChanged;
				Items.Remove(item);
				this.StateChanged?.Invoke();
			}
		});
	}

	public void ClearHistory()
	{
		Dispatcher.Invoke(delegate
		{
			History.Clear();
			PersistHistory();
		});
	}

	public void RemoveHistory(DownloadHistoryEntry entry)
	{
		Dispatcher.Invoke(delegate
		{
			if (History.Remove(entry))
			{
				PersistHistory();
			}
		});
	}

	private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
	{
		if (e.PropertyName == "Status")
		{
			this.StateChanged?.Invoke();
		}
	}

	private void Kick()
	{
		try
		{
			_kick.Release();
		}
		catch (SemaphoreFullException)
		{
		}
		catch (ObjectDisposedException)
		{
		}
	}

	private async Task PumpAsync(CancellationToken ct)
	{
		while (!ct.IsCancellationRequested)
		{
			try
			{
				await _kick.WaitAsync(ct);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			try
			{
				await Dispatcher.InvokeAsync(StartEligible);
			}
			catch (Exception exception)
			{
				_log.LogDebug(exception, "Download pump cycle failed");
			}
		}
	}

	private void StartEligible()
	{
		foreach (DownloadItem item in Items.Where((DownloadItem i) => i.Status == DownloadStatus.Queued && !i.Cts.IsCancellationRequested).ToList())
		{
			item.Status = DownloadStatus.Downloading;
			this.StateChanged?.Invoke();
			_ = RunItemAsync(item);
		}
	}

	private async Task RunItemAsync(DownloadItem item)
	{
		DownloadedFile? file = null;
		CancellationToken ct = item.Cts.Token;
		try
		{
			long lastPostTicks = 0L;
			ProgressRelay<DownloadProgress> sink = new ProgressRelay<DownloadProgress>(delegate(DownloadProgress p)
			{
				long ticks = DateTime.UtcNow.Ticks;
				long? totalBytes = p.TotalBytes;
				if ((totalBytes.HasValue && totalBytes.GetValueOrDefault() > 0 && p.BytesRead >= totalBytes.Value) || ticks - lastPostTicks >= 1000000)
				{
					lastPostTicks = ticks;
					Dispatcher.InvokeAsync(delegate
					{
						item.ApplySample(p.BytesRead, p.TotalBytes);
					}, DispatcherPriority.Background);
				}
			});
			DownloadedFile downloadedFile = await Task.Run(() => item.Job.DownloadAsync(item, sink, ct), ct);
			file = downloadedFile;
			Func<DownloadedFile, DownloadItem, CancellationToken, Task<bool>>? confirm = item.Job.ConfirmAsync;
			if (confirm != null)
			{
				await Dispatcher.InvokeAsync(delegate
				{
					item.Status = DownloadStatus.AwaitingConfirmation;
					this.StateChanged?.Invoke();
				});
				bool proceed;
				try
				{
					proceed = await confirm(file, item, ct);
				}
				catch (OperationCanceledException)
				{
					proceed = false;
				}
				catch (Exception exception)
				{
					_log.LogDebug(exception, "Download confirm gate threw; treating as declined");
					proceed = false;
				}
				if (!proceed || ct.IsCancellationRequested)
				{
					DeleteStaged(file.FilePath);
					await Dispatcher.InvokeAsync(delegate
					{
						Finish(item, DownloadStatus.Cancelled, Strings.Add_Status_Cancelled, null);
					});
					return;
				}
			}
			await Dispatcher.InvokeAsync(() => item.Status = DownloadStatus.Installing);
			await _installGate.WaitAsync(CancellationToken.None);
			JobResult result;
			try
			{
				result = await Task.Run(() => item.Job.InstallAsync(file, item, ct), CancellationToken.None);
			}
			finally
			{
				_installGate.Release();
			}
			await Dispatcher.InvokeAsync(delegate
			{
				Finish(item, result.Ok ? DownloadStatus.Completed : DownloadStatus.Failed, result.Message, result);
			});
		}
		catch (OperationCanceledException)
		{
			if (item.PauseRequested)
			{
				return;
			}
			if (file is not null)
			{
				DeleteStaged(file.FilePath);
			}
			await Dispatcher.InvokeAsync(delegate
			{
				Finish(item, DownloadStatus.Cancelled, Strings.Err_CancelledByUser, null);
			});
		}
		catch (Exception ex3)
		{
			if (file is not null)
			{
				DeleteStaged(file.FilePath);
			}
			_log.LogDebug(ex3, "Download job failed: {Key}", item.Job.DedupeKey);
			bool flag = ((ex3 is ApiException || ex3 is DownloadAbortedException) ? true : false);
			string message = (flag ? ex3.Message : Strings.Add_Err_Download);
			DownloadStatus status = ((ex3 is DownloadAbortedException { IsCancellation: not false }) ? DownloadStatus.Cancelled : DownloadStatus.Failed);
			await Dispatcher.InvokeAsync(delegate
			{
				Finish(item, status, message, null);
			});
		}
		finally
		{
			Kick();
		}
	}

	private void Finish(DownloadItem item, DownloadStatus status, string? message, JobResult? result)
	{
		if (item.IsActive)
		{
			item.Message = message;
			item.Status = status;
			item.RecordInstalledPath(result?.InstalledPath);
			History.Insert(0, new DownloadHistoryEntry(DownloadHistoryEntry.From(item, status)));
			while (History.Count > 100)
			{
				History.RemoveAt(History.Count - 1);
			}
			PersistHistory();
			item.SettleCompletion(result);
			try
			{
				item.Job.OnFinished?.Invoke(item, result);
			}
			catch (Exception exception)
			{
				_log.LogDebug(exception, "Download OnFinished continuation threw");
			}
			this.StateChanged?.Invoke();
			if (status == DownloadStatus.Completed)
			{
				_ = AutoDismissAsync(item);
			}
		}
	}

	private async Task AutoDismissAsync(DownloadItem item)
	{
		try
		{
			await Task.Delay(AutoDismissDelay, _shutdown.Token);
		}
		catch (OperationCanceledException)
		{
			return;
		}
		try
		{
			await Dispatcher.InvokeAsync(delegate
			{
				if (item.Status == DownloadStatus.Completed && Items.Contains(item))
				{
					Remove(item);
				}
			});
		}
		catch (Exception exception)
		{
			_log.LogDebug(exception, "Auto-dismiss failed");
		}
	}

	private void PersistHistory()
	{
		try
		{
			_cache.SaveDownloadHistory(History.Select((DownloadHistoryEntry h) => h.Record));
		}
		catch (Exception exception)
		{
			_log.LogDebug(exception, "Persisting download history failed");
		}
	}

	private static void DeleteStaged(string path)
	{
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
	}
}
