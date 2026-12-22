using System;
using System.Threading;
using System.Threading.Tasks;

namespace DataJackUIGui.Services.Downloads;

public sealed record DownloadJob(DownloadKind Kind, string DedupeKey, long AppId, string Title, string SubTitle, string? CoverPath, Func<DownloadItem, IProgress<DownloadProgress>, CancellationToken, Task<DownloadedFile>> DownloadAsync, Func<DownloadedFile, DownloadItem, CancellationToken, Task<JobResult>> InstallAsync, Func<DownloadedFile, DownloadItem, CancellationToken, Task<bool>>? ConfirmAsync = null, Action<DownloadItem, JobResult?>? OnFinished = null, Action? OnReveal = null, string? OutputPath = null);
