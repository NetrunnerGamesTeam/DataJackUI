using System;
using System.Collections.Generic;

namespace DataJackUIGui.Services;

public record AppOverview(string? ShortDescription, IReadOnlyList<string> Developers, IReadOnlyList<string> Publishers, IReadOnlyList<string> Genres)
{
	public string DeveloperLabel => string.Join(", ", Developers);

	public string PublisherLabel => string.Join(", ", Publishers);

	public bool HasDescription => !string.IsNullOrWhiteSpace(ShortDescription);

	public bool HasDeveloper => Developers.Count > 0;

	public bool HasDistinctPublisher
	{
		get
		{
			if (Publishers.Count > 0)
			{
				return !string.Equals(PublisherLabel, DeveloperLabel, StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
	}

	public bool HasGenres => Genres.Count > 0;

	public bool HasAnything
	{
		get
		{
			if (!HasDescription && !HasDeveloper)
			{
				return HasGenres;
			}
			return true;
		}
	}
}
