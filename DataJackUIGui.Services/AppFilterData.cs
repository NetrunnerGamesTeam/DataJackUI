using System;
using System.Collections.Generic;

namespace DataJackUIGui.Services;

public record AppFilterData(string? Type, IReadOnlyList<string> Genres, bool Windows, bool Mac, bool Linux, int? ReleaseYear, DateTime? ReleaseDate, string? ReleaseDateText, bool IsFree, int? Metacritic, long? Reviews, bool IsAdult);
