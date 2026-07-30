namespace AlarmClock.Models;

/// <summary>Persisted world-clock city entry.</summary>
public sealed class WorldClockCity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Display name, e.g. "Tokyo".</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Windows or IANA time zone id. Empty when <see cref="IsLocal"/>.</summary>
    public string TimeZoneId { get; set; } = string.Empty;

    /// <summary>True for the device's local time zone entry.</summary>
    public bool IsLocal { get; set; }

    public bool IsPinned { get; set; }

    /// <summary>Manual sort order (lower = earlier). Pinned still sort first.</summary>
    public int SortOrder { get; set; }

    public WorldClockCity Clone() => new()
    {
        Id = Id,
        DisplayName = DisplayName,
        TimeZoneId = TimeZoneId,
        IsLocal = IsLocal,
        IsPinned = IsPinned,
        SortOrder = SortOrder
    };
}
