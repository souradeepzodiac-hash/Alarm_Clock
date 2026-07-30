using System.Drawing;
using System.Windows;
using System.Windows.Forms;

namespace AlarmClock.Services;

/// <summary>
/// System tray icon using WinForms NotifyIcon (native Windows shell integration).
/// </summary>
public sealed class TrayIconService : IDisposable
{
    private NotifyIcon? _notifyIcon;
    private readonly Window _mainWindow;
    private bool _exitRequested;

    public event EventHandler? ExitRequested;
    public event EventHandler? ShowRequested;

    public TrayIconService(Window mainWindow)
    {
        _mainWindow = mainWindow;
    }

    public void Initialize()
    {
        _notifyIcon = new NotifyIcon
        {
            Text = "Alarm Clock",
            Visible = true,
            Icon = CreateIcon()
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open Alarm Clock", null, (_, _) => ShowMainWindow());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => RequestExit());
        _notifyIcon.ContextMenuStrip = menu;

        _notifyIcon.DoubleClick += (_, _) => ShowMainWindow();
        _notifyIcon.BalloonTipClicked += (_, _) => ShowMainWindow();
    }

    public void ShowBalloon(string title, string text, ToolTipIcon icon = ToolTipIcon.Info)
    {
        if (_notifyIcon is null)
            return;

        _notifyIcon.BalloonTipTitle = title;
        _notifyIcon.BalloonTipText = text;
        _notifyIcon.BalloonTipIcon = icon;
        _notifyIcon.ShowBalloonTip(5000);
    }

    public void ShowMainWindow()
    {
        ShowRequested?.Invoke(this, EventArgs.Empty);

        Application.Current.Dispatcher.Invoke(() =>
        {
            _mainWindow.Show();
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
            _mainWindow.Topmost = true;
            _mainWindow.Topmost = false;
            _mainWindow.Focus();
        });
    }

    public void HideToTray()
    {
        try
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (_mainWindow.IsVisible)
                    _mainWindow.Hide();
            });
        }
        catch
        {
            try { _mainWindow.Hide(); } catch { /* ignore */ }
        }

        try
        {
            ShowBalloon("Alarm Clock", "Still running in the system tray. Alarms remain active.");
        }
        catch
        {
            // Balloon tips can fail if tray not ready; window is still hidden.
        }
    }

    public bool ExitRequestedFlag => _exitRequested;

    private void RequestExit()
    {
        _exitRequested = true;
        ExitRequested?.Invoke(this, EventArgs.Empty);
    }

    private static Icon CreateIcon()
    {
        // Prefer embedded app icon if present; otherwise draw a simple clock glyph.
        try
        {
            var uri = new Uri("pack://application:,,,/Assets/app.ico");
            var streamInfo = Application.GetResourceStream(uri);
            if (streamInfo?.Stream is not null)
                return new Icon(streamInfo.Stream);
        }
        catch
        {
            // fall through
        }

        return CreateDrawnIcon();
    }

    private static Icon CreateDrawnIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // Rounded Fluent tile
            using var bg = new SolidBrush(Color.FromArgb(255, 0, 120, 212));
            g.FillEllipse(bg, 0, 0, 31, 31);

            // Face
            using var face = new SolidBrush(Color.White);
            g.FillEllipse(face, 7, 8, 18, 18);

            using var ring = new Pen(Color.FromArgb(255, 0, 90, 158), 1.5f);
            g.DrawEllipse(ring, 7, 8, 18, 18);

            // Hands ~7:00
            using var hand = new Pen(Color.FromArgb(255, 0, 70, 130), 2f)
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round
            };
            g.DrawLine(hand, 16, 17, 16, 11); // minute
            g.DrawLine(hand, 16, 17, 12, 21); // hour

            // Bells
            using var bell = new SolidBrush(Color.FromArgb(255, 255, 210, 60));
            g.FillEllipse(bell, 8, 4, 6, 6);
            g.FillEllipse(bell, 18, 4, 6, 6);
        }

        var hIcon = bmp.GetHicon();
        // Clone so we own a safe copy (GetHicon handle must not be freed by bitmap)
        using var tmp = Icon.FromHandle(hIcon);
        return (Icon)tmp.Clone();
    }

    public void Dispose()
    {
        if (_notifyIcon is not null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }
    }
}
