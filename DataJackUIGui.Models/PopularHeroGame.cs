using CommunityToolkit.Mvvm.ComponentModel;

namespace DataJackUIGui.Models;

public class PopularHeroGame : ObservableObject
{
	private string? _localHero;

	public long AppId { get; set; }

	public string Name { get; set; } = "";

	public int Rank { get; set; }

	public int PeakInGame { get; set; }

	public string HeroImage { get; set; } = "";

	public string? LocalHero
	{
		get
		{
			return _localHero;
		}
		set
		{
			if (SetProperty(ref _localHero, value, "LocalHero"))
			{
				OnPropertyChanged("DisplayHeroImage");
			}
		}
	}

	public string DisplayHeroImage
	{
		get
		{
			if (string.IsNullOrEmpty(LocalHero))
			{
				return HeroImage;
			}
			return LocalHero;
		}
	}

	public string FormattedPlayers => $"{PeakInGame:N0} playing";
}
