namespace AlarmClock.Models;

public sealed class WorldClockPreferences
{
    /// <summary>When true, use 24-hour digital clocks.</summary>
    public bool Use24HourFormat { get; set; }

    public bool ShowSeconds { get; set; } = true;

    public bool ShowAnalogClocks { get; set; } = true;

    public bool ShowUtcOffsets { get; set; } = true;

    /// <summary>"Manual" or "Alphabetical".</summary>
    public string SortMode { get; set; } = "Manual";

    public List<WorldClockCity> Cities { get; set; } = new();
}
