using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using DataJackUIGui.Resources;

namespace DataJackUIGui.Services.Downloads;

public class DownloadItem : ObservableObject
{
	private readonly TaskCompletionSource<JobResult?> _completion = new TaskCompletionSource<JobResult?>(TaskCreationOptions.RunContinuationsAsynchronously);

	private readonly Queue<(long Ticks, long Bytes)> _samples = new Queue<(long, long)>();

	private static readonly TimeSpan RateWindow = TimeSpan.FromSeconds(3.0);

	private static readonly TimeSpan MinSpan = TimeSpan.FromSeconds(0.5);

	private const int MaxSamples = 64;

	[ObservableProperty]
	[NotifyPropertyChangedFor("IsActive", new string[]
	{
		"IsRunning", "StatusLabel", "CanCancel", "CanRetry", "CanRemove", "CanReorder", "ShowProgress", "NeedsAction", "RateLabel", "EtaLabel",
		"CanPause", "CanResume"
	})]
	private DownloadStatus _status;

	[ObservableProperty]
	[NotifyPropertyChangedFor("Percent", new string[] { "SizeLabel" })]
	private long _bytesRead;

	[ObservableProperty]
	[NotifyPropertyChangedFor("Percent", new string[] { "SizeLabel", "IsIndeterminate" })]
	private long? _totalBytes;

	[ObservableProperty]
	[NotifyPropertyChangedFor("RateLabel")]
	private double _bytesPerSecond;

	[ObservableProperty]
	[NotifyPropertyChangedFor("EtaLabel")]
	private TimeSpan? _eta;

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasMessage")]
	private string? _message;

	[ObservableProperty]
	[NotifyPropertyChangedFor("HasDetail")]
	private string? _detail;

	private string? _installedPath;

	internal Func<DateTime> UtcNow { get; init; } = () => DateTime.UtcNow;

	public string Id { get; } = Guid.NewGuid().ToString("N");

	public DownloadJob Job { get; }

	public DateTimeOffset EnqueuedAt { get; }

	internal CancellationTokenSource Cts { get; private set; }

	internal bool PauseRequested { get; set; }

	internal bool NeedsValidate { get; set; }

	public Task<JobResult?> Completion => _completion.Task;

	public string Title => Job.Title;

	public string SubTitle => Job.SubTitle;

	public string? CoverPath => Job.CoverPath;

	public long AppId => Job.AppId;

	public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

	public bool HasDetail => !string.IsNullOrWhiteSpace(Detail);

	internal HashSet<long> CompletedDepots { get; } = new HashSet<long>();

	internal HashSet<string> CreatedFiles { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public string? RevealPath => _installedPath ?? Job.OutputPath;

	public bool CanCopyAppId => AppId > 0;

	public bool CanShowInFolder => !string.IsNullOrWhiteSpace(RevealPath);

	public bool IsIndeterminate
	{
		get
		{
			long? totalBytes = TotalBytes;
			return !totalBytes.HasValue || totalBytes.GetValueOrDefault() <= 0;
		}
	}

	public double Percent
	{
		get
		{
			long? totalBytes = TotalBytes;
			if (!totalBytes.HasValue || totalBytes.GetValueOrDefault() <= 0)
			{
				return 0.0;
			}
			return (double)BytesRead * 100.0 / (double)TotalBytes!.Value;
		}
	}

	public bool IsActive
	{
		get
		{
			DownloadStatus status = Status;
			if ((uint)status <= 5u)
			{
				return true;
			}
			return false;
		}
	}

	public bool IsRunning
	{
		get
		{
			switch (Status)
			{
			case DownloadStatus.Downloading:
			case DownloadStatus.Installing:
			case DownloadStatus.Verifying:
				return true;
			default:
				return false;
			}
		}
	}

	public bool ShowProgress
	{
		get
		{
			DownloadStatus status = Status;
			if (status == DownloadStatus.Downloading || (uint)(status - 3) <= 2u)
			{
				return true;
			}
			return false;
		}
	}

	public bool NeedsAction => Status == DownloadStatus.AwaitingConfirmation;

	public bool CanCancel => IsActive;

	public bool CanRetry
	{
		get
		{
			DownloadStatus status = Status;
			if ((uint)(status - 7) <= 1u)
			{
				return true;
			}
			return false;
		}
	}

	public bool CanRemove => !IsActive;

	public bool CanReorder => Status == DownloadStatus.Queued;

	public bool CanPause
	{
		get
		{
			DownloadStatus status = Status;
			if ((status == DownloadStatus.Downloading || status == DownloadStatus.Verifying) ? true : false)
			{
				return Job.Kind == DownloadKind.Depot;
			}
			return false;
		}
	}

	public bool CanResume => Status == DownloadStatus.Paused;

	public string StatusLabel => Status switch
	{
		DownloadStatus.Queued => Strings.Downloads_Status_Queued, 
		DownloadStatus.Downloading => Strings.Downloads_Status_Downloading, 
		DownloadStatus.AwaitingConfirmation => Strings.Downloads_Status_AwaitingConfirm, 
		DownloadStatus.Installing => Strings.Downloads_Status_Installing, 
		DownloadStatus.Paused => Strings.Downloads_Status_Paused, 
		DownloadStatus.Verifying => Strings.Downloads_Status_Verifying, 
		DownloadStatus.Completed => Strings.Downloads_Status_Completed, 
		DownloadStatus.Failed => Strings.Downloads_Status_Failed, 
		_ => Strings.Downloads_Status_Cancelled, 
	};

	public string SizeLabel
	{
		get
		{
			long? totalBytes;
			if (BytesRead <= 0)
			{
				totalBytes = TotalBytes;
				if (!totalBytes.HasValue || totalBytes.GetValueOrDefault() <= 0)
				{
					return "";
				}
			}
			totalBytes = TotalBytes;
			if (totalBytes.HasValue && totalBytes.GetValueOrDefault() > 0)
			{
				return string.Format(Strings.Downloads_Of, ByteFormat.Size(BytesRead), ByteFormat.Size(TotalBytes!.Value));
			}
			return ByteFormat.Size(BytesRead);
		}
	}

	public string RateLabel
	{
		get
		{
			if (Status != DownloadStatus.Downloading)
			{
				return "";
			}
			return ByteFormat.Rate(BytesPerSecond);
		}
	}

	public string EtaLabel
	{
		get
		{
			if (Status == DownloadStatus.Downloading)
			{
				TimeSpan? eta = Eta;
				if (eta.HasValue)
				{
					TimeSpan eta2 = eta.GetValueOrDefault();
					string d = ByteFormat.Duration(eta2);
					if (d.Length != 0)
					{
						return string.Format(Strings.Downloads_Eta, d);
					}
					return "";
				}
			}
			return "";
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public DownloadStatus Status
	{
		get
		{
			return _status;
		}
		set
		{
			if (!EqualityComparer<DownloadStatus>.Default.Equals(_status, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Status);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsActive);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsRunning);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.StatusLabel);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanCancel);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanRetry);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanRemove);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanReorder);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.ShowProgress);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.NeedsAction);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.RateLabel);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.EtaLabel);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanPause);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanResume);
				_status = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Status);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsActive);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsRunning);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.StatusLabel);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanCancel);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanRetry);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanRemove);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanReorder);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.ShowProgress);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.NeedsAction);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.RateLabel);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.EtaLabel);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanPause);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanResume);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public long BytesRead
	{
		get
		{
			return _bytesRead;
		}
		set
		{
			if (!EqualityComparer<long>.Default.Equals(_bytesRead, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.BytesRead);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Percent);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SizeLabel);
				_bytesRead = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.BytesRead);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Percent);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SizeLabel);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public long? TotalBytes
	{
		get
		{
			return _totalBytes;
		}
		set
		{
			if (!EqualityComparer<long?>.Default.Equals(_totalBytes, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.TotalBytes);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Percent);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.SizeLabel);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsIndeterminate);
				_totalBytes = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.TotalBytes);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Percent);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.SizeLabel);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsIndeterminate);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public double BytesPerSecond
	{
		get
		{
			return _bytesPerSecond;
		}
		set
		{
			if (!EqualityComparer<double>.Default.Equals(_bytesPerSecond, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.BytesPerSecond);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.RateLabel);
				_bytesPerSecond = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.BytesPerSecond);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.RateLabel);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public TimeSpan? Eta
	{
		get
		{
			return _eta;
		}
		set
		{
			if (!EqualityComparer<TimeSpan?>.Default.Equals(_eta, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Eta);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.EtaLabel);
				_eta = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Eta);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.EtaLabel);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? Message
	{
		get
		{
			return _message;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_message, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Message);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasMessage);
				_message = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Message);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasMessage);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? Detail
	{
		get
		{
			return _detail;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_detail, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Detail);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.HasDetail);
				_detail = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Detail);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.HasDetail);
			}
		}
	}

	public DownloadItem(DownloadJob job)
	{
		Job = job;
		Cts = new CancellationTokenSource();
		EnqueuedAt = DateTimeOffset.Now;
	}

	internal void ResetCts()
	{
		try
		{
			Cts.Dispose();
		}
		catch
		{
		}
		Cts = new CancellationTokenSource();
	}

	internal void RecordInstalledPath(string? path)
	{
		if (!string.IsNullOrWhiteSpace(path))
		{
			_installedPath = path;
			OnPropertyChanged("RevealPath");
			OnPropertyChanged("CanShowInFolder");
		}
	}

	internal void ApplySample(long bytesRead, long? total)
	{
		BytesRead = bytesRead;
		TotalBytes = total;
		long now = UtcNow().Ticks;
		_samples.Enqueue((now, bytesRead));
		while (_samples.Count > 64)
		{
			_samples.Dequeue();
		}
		while (_samples.Count > 2 && now - _samples.Peek().Ticks > RateWindow.Ticks && now - _samples.ElementAt(1).Ticks >= MinSpan.Ticks)
		{
			_samples.Dequeue();
		}
		if (_samples.Count >= 2)
		{
			(long Ticks, long Bytes) tuple = _samples.Peek();
			long oldTicks = tuple.Ticks;
			long oldBytes = tuple.Bytes;
			double seconds = (double)(now - oldTicks) / 10000000.0;
			if (!(seconds < MinSpan.TotalSeconds))
			{
				double rate = (BytesPerSecond = (double)(bytesRead - oldBytes) / seconds);
				Eta = ((rate > 0.0 && total.HasValue && total.GetValueOrDefault() > 0 && total.Value > bytesRead) ? new TimeSpan?(TimeSpan.FromSeconds((double)(total.Value - bytesRead) / rate)) : ((TimeSpan?)null));
			}
		}
	}

	internal void ResetMetrics()
	{
		_samples.Clear();
		BytesRead = 0L;
		TotalBytes = null;
		BytesPerSecond = 0.0;
		Eta = null;
		Message = null;
	}

	internal void SettleCompletion(JobResult? result)
	{
		_completion.TrySetResult(result);
	}
}
