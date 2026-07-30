namespace AlarmClock.Models;

public sealed class AppSettings
{
    public bool LaunchOnStartup { get; set; }

    /// <summary>System | Light | Dark</summary>
    public string Theme { get; set; } = "System";

    public List<AlarmItem> Alarms { get; set; } = new();

    public WorldClockPreferences WorldClock { get; set; } = new();
}
