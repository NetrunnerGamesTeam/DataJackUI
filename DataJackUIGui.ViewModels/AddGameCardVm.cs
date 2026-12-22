using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel.__Internals;
using DataJackUIGui.Models;
using DataJackUIGui.Services;

namespace DataJackUIGui.ViewModels;

public class AddGameCardVm : ObservableObject
{
	[ObservableProperty]
	[NotifyPropertyChangedFor("Cover")]
	private string? _localCover;

	private int _resolving;

	[ObservableProperty]
	private bool _isDelisted;

	public long AppId { get; }

	public string Name { get; }

	public string HeaderImage => $"https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/{AppId}/header.jpg";

	public string Cover => LocalCover ?? HeaderImage;

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public string? LocalCover
	{
		get
		{
			return _localCover;
		}
		set
		{
			if (!EqualityComparer<string>.Default.Equals(_localCover, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.LocalCover);
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.Cover);
				_localCover = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.LocalCover);
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.Cover);
			}
		}
	}

	[GeneratedCode("CommunityToolkit.Mvvm.SourceGenerators.ObservablePropertyGenerator", "8.4.0.0")]
	[ExcludeFromCodeCoverage]
	public bool IsDelisted
	{
		get
		{
			return _isDelisted;
		}
		set
		{
			if (!EqualityComparer<bool>.Default.Equals(_isDelisted, value))
			{
				OnPropertyChanging(__KnownINotifyPropertyChangingArgs.IsDelisted);
				_isDelisted = value;
				OnPropertyChanged(__KnownINotifyPropertyChangedArgs.IsDelisted);
			}
		}
	}

	public AddGameCardVm(SteamSearchResult r)
	{
		AppId = r.AppId;
		Name = r.Name;
		IsDelisted = r.IsDelisted;
	}

	public AddGameCardVm(long appId, string name, bool isDelisted = false)
	{
		AppId = appId;
		Name = name;
		IsDelisted = isDelisted;
	}

	public async Task EnsureCoverAsync(CoverCache covers)
	{
		if (LocalCover != null || Interlocked.Exchange(ref _resolving, 1) == 1)
		{
			return;
		}
		try
		{
			string? text = covers.GetLocalPath(AppId);
			if (text == null)
			{
				text = await covers.EnsureAsync(AppId, HeaderImage);
			}
			string? local = text;
			if (local == null)
			{
				return;
			}
			Dispatcher? dispatcher = Application.Current?.Dispatcher;
			if (dispatcher != null && !dispatcher.CheckAccess())
			{
				dispatcher.Invoke(() => LocalCover = local);
			}
			else
			{
				LocalCover = local;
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
}
