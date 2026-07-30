using System.Windows;
using AlarmClock.Models;

namespace AlarmClock.Services;

/// <summary>
/// Shows user-visible notifications when an alarm fires (balloon + optional ring window).
/// Native only — no toast web dependencies.
/// </summary>
public sealed class NotificationService
{
    private readonly TrayIconService _tray;

    public NotificationService(TrayIconService tray)
    {
        _tray = tray;
    }

    public void NotifyAlarm(AlarmItem alarm)
    {
        var time = alarm.GetTimeDisplay();
        _tray.ShowBalloon(
            "⏰ " + alarm.Label,
            $"Alarm for {time} is ringing.",
            System.Windows.Forms.ToolTipIcon.Info);

        // Also flash the taskbar if the window is visible but not active
        var main = Application.Current?.MainWindow;
        if (main is not null && main.IsVisible)
        {
            main.Dispatcher.Invoke(() =>
            {
                System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(main, true);
                if (!main.IsActive)
                    main.Activate();
            });
        }
    }
}
