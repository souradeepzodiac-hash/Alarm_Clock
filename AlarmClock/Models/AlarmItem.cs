using System.IO;
using System.Text.Json.Serialization;

namespace AlarmClock.Models;

public sealed class AlarmItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Label { get; set; } = "Alarm";

    /// <summary>Time of day for the alarm (hours/minutes/seconds).</summary>
    public TimeSpan Time { get; set; } = DateTime.Now.AddMinutes(1).TimeOfDay;

    public bool IsEnabled { get; set; } = true;

    public RepeatType Repeat { get; set; } = RepeatType.Once;

    /// <summary>Used when Repeat is Custom. Sunday = 0 ... Saturday = 6.</summary>
    public List<int> CustomDays { get; set; } = new();

    public BuiltInSound BuiltInSound { get; set; } = BuiltInSound.Default;

    /// <summary>Optional path to a custom audio file. Empty means use BuiltInSound.</summary>
    public string CustomSoundPath { get; set; } = string.Empty;

    /// <summary>0.0 – 1.0</summary>
    public double Volume { get; set; } = 0.8;

    /// <summary>Snooze duration in minutes: 5, 10, or 15.</summary>
    public int SnoozeMinutes { get; set; } = 5;

    /// <summary>When set, the alarm fires at this absolute time (snooze).</summary>
    public DateTime? SnoozeUntil { get; set; }

    /// <summary>Last date (local) this alarm fired, to avoid double-fire for Once/Daily.</summary>
    public DateTime? LastFiredDate { get; set; }

    /// <summary>Optional city label when created from World Clock.</summary>
    public string? WorldClockCityName { get; set; }

    /// <summary>Optional source time zone id when created from World Clock.</summary>
    public string? WorldClockTimeZoneId { get; set; }

    [JsonIgnore]
    public bool UsesCustomSound =>
        !string.IsNullOrWhiteSpace(CustomSoundPath) && File.Exists(CustomSoundPath);

    public AlarmItem Clone()
    {
        return new AlarmItem
        {
            Id = Id,
            Label = Label,
            Time = Time,
            IsEnabled = IsEnabled,
            Repeat = Repeat,
            CustomDays = new List<int>(CustomDays),
            BuiltInSound = BuiltInSound,
            CustomSoundPath = CustomSoundPath,
            Volume = Volume,
            SnoozeMinutes = SnoozeMinutes,
            SnoozeUntil = SnoozeUntil,
            LastFiredDate = LastFiredDate,
            WorldClockCityName = WorldClockCityName,
            WorldClockTimeZoneId = WorldClockTimeZoneId
        };
    }

    public string GetRepeatDescription()
    {
        return Repeat switch
        {
            RepeatType.Once => "Once",
            RepeatType.Daily => "Daily",
            RepeatType.Weekdays => "Weekdays",
            RepeatType.Custom when CustomDays.Count > 0 =>
                string.Join(", ", CustomDays.OrderBy(d => d).Select(DayShortName)),
            RepeatType.Custom => "Custom",
            _ => "Once"
        };
    }

    public string GetTimeDisplay() =>
        DateTime.Today.Add(Time).ToString("h:mm tt");

    public DateTime? GetNextTrigger(DateTime from)
    {
        if (!IsEnabled)
            return null;

        if (SnoozeUntil.HasValue && SnoozeUntil.Value > from)
            return SnoozeUntil.Value;

        return Repeat switch
        {
            RepeatType.Once => NextOnce(from),
            RepeatType.Daily => NextDaily(from),
            RepeatType.Weekdays => NextMatchingDays(from, d =>
                d is DayOfWeek.Monday or DayOfWeek.Tuesday or DayOfWeek.Wednesday
                    or DayOfWeek.Thursday or DayOfWeek.Friday),
            RepeatType.Custom => NextMatchingDays(from, d => CustomDays.Contains((int)d)),
            _ => null
        };
    }

    private DateTime? NextOnce(DateTime from)
    {
        // Once-alarms fire a single time. After dismiss, the app disables them.
        // If still enabled (user re-enabled), find the next future occurrence.
        var candidate = from.Date.Add(Time);
        if (candidate <= from)
            candidate = candidate.AddDays(1);

        // Avoid showing "today" again if we already fired this calendar day for this slot
        if (LastFiredDate.HasValue && LastFiredDate.Value.Date == candidate.Date)
            return null;

        return candidate;
    }

    private DateTime NextDaily(DateTime from)
    {
        var candidate = from.Date.Add(Time);
        if (candidate <= from)
            candidate = candidate.AddDays(1);
        return candidate;
    }

    private DateTime? NextMatchingDays(DateTime from, Func<DayOfWeek, bool> match)
    {
        for (var i = 0; i < 8; i++)
        {
            var day = from.Date.AddDays(i);
            if (!match(day.DayOfWeek))
                continue;

            var candidate = day.Add(Time);
            if (candidate > from)
                return candidate;
        }

        return null;
    }

    private static string DayShortName(int day) =>
        ((DayOfWeek)day) switch
        {
            DayOfWeek.Sunday => "Sun",
            DayOfWeek.Monday => "Mon",
            DayOfWeek.Tuesday => "Tue",
            DayOfWeek.Wednesday => "Wed",
            DayOfWeek.Thursday => "Thu",
            DayOfWeek.Friday => "Fri",
            DayOfWeek.Saturday => "Sat",
            _ => "?"
        };
}
