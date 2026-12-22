using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using CommunityToolkit.Mvvm.Input;
using DataJackUIGui.Models;
using DataJackUIGui.Services;

namespace DataJackUIGui.ViewModels;

public class FixGameCardVm : ObservableObject
{
	private readonly FixesViewModel? _parent;

	[ObservableProperty]
	private string _name;

	[ObservableProperty]
	private string _displayAppId;

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanFix", new string[] { "CanRevert" })]
	private bool _isApplied;

	[ObservableProperty]
	[NotifyPropertyChangedFor("CanFix", new string[] { "CanRevert" })]
	private bool _isBusy;

	[ObservableProperty]
	private string? _cover;

	private readonly DenuvoGameListing g;

	private int _resolving;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? fixCommand;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	private AsyncRelayCommand? revertCommand;

	public string AppId { get; }

	public string? HeaderImage { get; }

	public int FixCount { get; }

	public IReadOnlyList<string> TagIds { get; }

	public string FixCountLabel => FixTypeLabel;

	public string? OnlineUrl => g.OnlineUrl;

	public bool CanFix
	{
		get
		{
			if (!IsApplied)
			{
				return !IsBusy;
			}
			return false;
		}
	}

	public bool CanRevert
	{
		get
		{
			if (IsApplied)
			{
				return !IsBusy;
			}
			return false;
		}
	}

	public bool HasPlaceholderName
	{
		get
		{
			long result;
			if (!string.IsNullOrWhiteSpace(Name) && !Name.StartsWith("App ", StringComparison.OrdinalIgnoreCase))
			{
				return long.TryParse(Name.Trim(), out result);
			}
			return true;
		}
	}

	public string FixTypeLabel
	{
		get
		{
			List<string> kinds = new List<string>();
			foreach (DenuvoTag t in g.Tags)
			{
				string id = (t.Id ?? t.Slug ?? "").ToLowerInvariant();
				if (id.Contains("online"))
				{
					kinds.Add("Online Fix");
				}
				else if (id.Contains("bypass"))
				{
					kinds.Add("Bypass");
				}
				else if (!string.IsNullOrWhiteSpace(t.Name) && !id.Contains("hypervisor"))
				{
					kinds.Add(t.Name);
				}
			}
			if (kinds.Count == 0)
			{
				kinds.Add("Bypass");
			}
			return string.Join(" • ", kinds.Distinct<string>(StringComparer.OrdinalIgnoreCase));
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string Name
	{
		get
		{
			return _name;
		}
		[MemberNotNull("_name")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_name, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Name);
				_name = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Name);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string DisplayAppId
	{
		get
		{
			return _displayAppId;
		}
		[MemberNotNull("_displayAppId")]
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_displayAppId, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.DisplayAppId);
				_displayAppId = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.DisplayAppId);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsApplied
	{
		get
		{
			return _isApplied;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isApplied, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsApplied);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanFix);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanRevert);
				_isApplied = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsApplied);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanFix);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanRevert);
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
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanFix);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.CanRevert);
				_isBusy = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsBusy);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanFix);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.CanRevert);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? Cover
	{
		get
		{
			return _cover;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_cover, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Cover);
				_cover = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Cover);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand FixCommand => fixCommand ?? (fixCommand = new AsyncRelayCommand(Fix));

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.RelayCommandGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public IAsyncRelayCommand RevertCommand => revertCommand ?? (revertCommand = new AsyncRelayCommand(Revert));

	public FixGameCardVm(DenuvoGameListing g, CoverCache? covers = null, FixesViewModel? parent = null)
	{
		this.g = g;
		_parent = parent;
		AppId = g.AppId;
		_displayAppId = g.AppId;
		_name = g.Name;
		HeaderImage = g.HeaderImage;
		FixCount = g.FixCount;
		TagIds = g.Tags.Select((DenuvoTag t) => t.Id).ToList();
		if (covers != null && long.TryParse(AppId, out var appid))
		{
			_cover = covers.GetLocalPath(appid);
		}
	}

	[RelayCommand]
	private async Task Fix()
	{
		if (_parent != null)
		{
			await _parent.ApplyCardFixAsync(this);
		}
	}

	[RelayCommand]
	private async Task Revert()
	{
		if (_parent != null)
		{
			await _parent.RevertCardFixAsync(this);
		}
	}

	public bool Matches(string q)
	{
		if (!Name.Contains(q, StringComparison.OrdinalIgnoreCase) && !AppId.Contains(q, StringComparison.OrdinalIgnoreCase))
		{
			return DisplayAppId.Contains(q, StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public bool MatchesTag(string tagIdOrSlug)
	{
		if (TagIds.Any((string t) => string.Equals(t, tagIdOrSlug, StringComparison.OrdinalIgnoreCase)))
		{
			return true;
		}
		string tag = tagIdOrSlug.ToLowerInvariant();
		if (tag == "bypass")
		{
			return g.Tags.Any((DenuvoTag t) => t.Id.Contains("bypass", StringComparison.OrdinalIgnoreCase) || t.Name.Contains("bypass", StringComparison.OrdinalIgnoreCase) || t.Slug.Contains("bypass", StringComparison.OrdinalIgnoreCase) || t.Id.Contains("voices38", StringComparison.OrdinalIgnoreCase) || t.Id.Contains("rockstar", StringComparison.OrdinalIgnoreCase) || t.Id.Contains("ubisoft", StringComparison.OrdinalIgnoreCase) || t.Id.Contains("generic", StringComparison.OrdinalIgnoreCase));
		}
		if (tag == "online")
		{
			return g.Tags.Any((DenuvoTag t) => t.Id.Contains("online", StringComparison.OrdinalIgnoreCase) || t.Name.Contains("online", StringComparison.OrdinalIgnoreCase) || t.Slug.Contains("online", StringComparison.OrdinalIgnoreCase));
		}
		return false;
	}

	public async Task EnsureCoverAsync(CoverCache covers, SteamAppInfoCache appInfo, SteamAppListCache? appList = null)
	{
		long appid = 0L;
		if (!long.TryParse(AppId, out appid))
		{
			if (appList != null && !string.IsNullOrWhiteSpace(Name))
			{
				List<SteamSearchResult> matches = appList.Search(Name, 1);
				if (matches.Count > 0)
				{
					appid = matches[0].AppId;
					Dispatcher? dispatcher = Application.Current?.Dispatcher;
					if (dispatcher != null && !dispatcher.CheckAccess())
					{
						dispatcher.Invoke(() => DisplayAppId = appid.ToString());
					}
					else
					{
						DisplayAppId = appid.ToString();
					}
				}
			}
		}
		else
		{
			DisplayAppId = appid.ToString();
		}
		if (appid > 0 && HasPlaceholderName)
		{
			string? cachedName = appList?.GetName(appid) ?? appInfo.GetCached(appid)?.Name;
			if (!string.IsNullOrWhiteSpace(cachedName) && !cachedName.StartsWith("App ", StringComparison.OrdinalIgnoreCase))
			{
				UpdateName(cachedName);
			}
			else
			{
				_ = Task.Run(async delegate
				{
					try
					{
						SteamAppInfo? info2 = await appInfo.ResolveAsync(appid);
						if (!string.IsNullOrWhiteSpace(info2?.Name))
						{
							UpdateName(info2.Name);
							appList?.AddOrUpdate(appid, info2.Name);
						}
					}
					catch
					{
					}
				});
			}
		}
		if (Cover != null || Interlocked.Exchange(ref _resolving, 1) == 1)
		{
			return;
		}
		try
		{
			string? local = ((appid > 0) ? covers.GetLocalPath(appid) : null);
			if (local == null)
			{
				string rawUrl = ((appid > 0) ? $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appid}/header.jpg" : ((!string.IsNullOrWhiteSpace(HeaderImage)) ? HeaderImage : ""));
				if (!string.IsNullOrWhiteSpace(rawUrl))
				{
					string sanitized = SteamCdnUrl.Sanitize(rawUrl) ?? rawUrl;
					long coverKey = ((appid > 0) ? appid : (AppId.GetHashCode() & 0x7FFFFFFF));
					local = await covers.EnsureAsync(coverKey, sanitized);
				}
				if (local == null && appid > 0)
				{
					SteamAppInfo? info = await appInfo.ResolveAsync(appid);
					if (!string.IsNullOrWhiteSpace(info?.HeaderImage))
					{
						string fallbackSanitized = SteamCdnUrl.Sanitize(info.HeaderImage) ?? info.HeaderImage;
						local = await covers.EnsureAsync(appid, fallbackSanitized);
					}
					if (!string.IsNullOrWhiteSpace(info?.Name) && HasPlaceholderName)
					{
						UpdateName(info.Name);
						appList?.AddOrUpdate(appid, info.Name);
					}
				}
			}
			if (local == null)
			{
				return;
			}
			Dispatcher? dispatcher2 = Application.Current?.Dispatcher;
			if (dispatcher2 != null && !dispatcher2.CheckAccess())
			{
				dispatcher2.Invoke(() => Cover = local);
			}
			else
			{
				Cover = local;
			}
		}
		catch
		{
		}
		finally
		{
			Interlocked.Exchange(ref _resolving, 0);
		}
	}

	private void UpdateName(string newName)
	{
		Dispatcher? dispatcher = Application.Current?.Dispatcher;
		if (dispatcher != null && !dispatcher.CheckAccess())
		{
			dispatcher.Invoke(() => Name = newName);
		}
		else
		{
			Name = newName;
		}
	}
}
