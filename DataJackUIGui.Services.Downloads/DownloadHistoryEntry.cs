using System;
using CommunityToolkit.Mvvm.ComponentModel;
using DataJackUIGui.Resources;

namespace DataJackUIGui.Services.Downloads;

public class DownloadHistoryEntry : ObservableObject
{
	public DownloadHistoryRecord Record { get; }

	public DownloadStatus Status { get; }

	public string Id => Record.Id;

	public long AppId => Record.AppId;

	public string Title => Record.Title;

	public string SubTitle => Record.SubTitle;

	public string? Message => Record.Message;

	public bool HasMessage => !string.IsNullOrWhiteSpace(Record.Message);

	public bool Failed => Status == DownloadStatus.Failed;

	public string SizeLabel
	{
		get
		{
			if (Record.Bytes <= 0)
			{
				return "";
			}
			return ByteFormat.Size(Record.Bytes);
		}
	}

	public string StatusLabel => Status switch
	{
		DownloadStatus.Completed => Strings.Downloads_Status_Completed, 
		DownloadStatus.Failed => Strings.Downloads_Status_Failed, 
		_ => Strings.Downloads_Status_Cancelled, 
	};

	public bool CanCopyAppId => Record.AppId > 0;

	public bool CanShowInFolder => !string.IsNullOrWhiteSpace(Record.RevealPath);

	public string WhenLabel => DateTimeOffset.FromUnixTimeMilliseconds(Record.CompletedAtMs).LocalDateTime.ToString("g");

	public DownloadHistoryEntry(DownloadHistoryRecord record)
	{
		Record = record;
		Status = (Enum.TryParse<DownloadStatus>(record.Status, out var s) ? s : DownloadStatus.Completed);
	}

	public static DownloadHistoryRecord From(DownloadItem item, DownloadStatus status)
	{
		return new DownloadHistoryRecord(item.Id, item.Job.Kind.ToString(), item.AppId, item.Title, item.SubTitle, item.BytesRead, status.ToString(), item.Message, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), item.RevealPath);
	}
}
