using System;

namespace DataJackUIGui.Services;

public record DemoGameEntry(long AppId, string GameTitle, string? ExePath, DateTime CreatedAt, int TimeLimitMinutes = 10, bool Expired = false);
