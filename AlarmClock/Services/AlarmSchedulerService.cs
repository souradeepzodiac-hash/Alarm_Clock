using System.Windows.Threading;
using AlarmClock.Models;

namespace AlarmClock.Services;

/// <summary>
/// Polls enabled alarms every second and raises AlarmTriggered when due.
/// Works while the main window is minimized or hidden in the tray.
/// </summary>
public sealed class AlarmSchedulerService : IDisposable
{
    private readonly DispatcherTimer _timer;
    private readonly object _gate = new();
    private List<AlarmItem> _alarms = new();
    private readonly HashSet<Guid> _firing = new();

    public event EventHandler<AlarmItem>? AlarmTriggered;

    public AlarmSchedulerService()
    {
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _timer.Tick += OnTick;
    }

    public void Start() => _timer.Start();

    public void Stop() => _timer.Stop();

    public void UpdateAlarms(IEnumerable<AlarmItem> alarms)
    {
        lock (_gate)
        {
            _alarms = alarms.Select(a => a.Clone()).ToList();
        }
    }

    public void AcknowledgeFired(Guid alarmId)
    {
        lock (_gate)
        {
            _firing.Remove(alarmId);
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        List<AlarmItem> due = new();
        var now = DateTime.Now;

        lock (_gate)
        {
            foreach (var alarm in _alarms)
            {
                if (!alarm.IsEnabled || _firing.Contains(alarm.Id))
                    continue;

                if (IsDue(alarm, now))
                {
                    _firing.Add(alarm.Id);
                    due.Add(alarm.Clone());
                }
            }
        }

        foreach (var alarm in due)
            AlarmTriggered?.Invoke(this, alarm);
    }

    private static bool IsDue(AlarmItem alarm, DateTime now)
    {
        // Snooze takes priority
        if (alarm.SnoozeUntil.HasValue)
        {
            if (now >= alarm.SnoozeUntil.Value)
                return true;
            return false;
        }

        // Match within a 1-second window of the target time
        var target = now.Date.Add(alarm.Time);
        var delta = (now - target).TotalSeconds;
        if (delta < 0 || delta >= 1.0)
            return false;

        // Avoid re-firing the same minute after dismiss for Once
        if (alarm.LastFiredDate.HasValue)
        {
            var last = alarm.LastFiredDate.Value;
            if (last.Date == now.Date &&
                last.Hour == now.Hour &&
                last.Minute == now.Minute)
                return false;
        }

        return alarm.Repeat switch
        {
            RepeatType.Once => true,
            RepeatType.Daily => true,
            RepeatType.Weekdays => now.DayOfWeek is DayOfWeek.Monday or DayOfWeek.Tuesday
                or DayOfWeek.Wednesday or DayOfWeek.Thursday or DayOfWeek.Friday,
            RepeatType.Custom => alarm.CustomDays.Contains((int)now.DayOfWeek),
            _ => false
        };
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnTick;
    }
}
