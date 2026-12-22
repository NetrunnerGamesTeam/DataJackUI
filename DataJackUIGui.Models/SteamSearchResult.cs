namespace DataJackUIGui.Models;

public class SteamSearchResult
{
	public long AppId { get; set; }

	public string Name { get; set; } = "";

	public string? Icon { get; set; }

	public bool IsDelisted { get; set; }
}
