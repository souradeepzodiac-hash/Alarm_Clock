using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using AlarmClock.Models;
using AlarmClock.Services;
using AlarmClock.ViewModels;
using AlarmClock.Views;
using Color = System.Drawing.Color;
using Pen = System.Drawing.Pen;
using PixelFormat = System.Drawing.Imaging.PixelFormat;
using SolidBrush = System.Drawing.SolidBrush;

namespace AlarmClock;

public partial class MainWindow : Window
{
    private readonly StorageService _storage = new();
    private readonly StartupService _startup = new();
    private readonly ThemeService _theme = new();
    private readonly AlarmSchedulerService _scheduler = new();
    private readonly AudioService _audio = new();
    private readonly MainViewModel _viewModel;
    private TrayIconService? _tray;
    private NotificationService? _notifications;
    private AlarmRingWindow? _ringWindow;
    private bool _forceClose;

    public MainWindow()
    {
        InitializeComponent();
        ApplyAppBranding();
        EnsureCaptionButtonsHitTestable();
        UpdateMaximizeCaption();

        // Logo/header must never start invisible
        if (HeaderPanel is not null) HeaderPanel.Opacity = 1;
        if (HomeLogo is not null)
        {
            HomeLogo.Visibility = Visibility.Visible;
            HomeLogo.Opacity = 1;
        }

        _viewModel = new MainViewModel(_storage, _startup, _theme, _scheduler, _audio);
        DataContext = _viewModel;

        _viewModel.RequestAddAlarm += (_, _) => OpenEditor(null);
        _viewModel.RequestEditAlarm += (_, alarm) => OpenEditor(alarm);
        _viewModel.RequestCreateAlarmFromCity += (_, city) => OpenEditorFromCity(city);
        _viewModel.AlarmRinging += OnAlarmRinging;
        _viewModel.TimerFinished += OnTimerFinished;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        _viewModel.Alarms.CollectionChanged += (_, _) => UpdateEmptyState();

        UpdateEmptyState();
        UpdateHeaderSubtitle();
    }

    private void EnsureCaptionButtonsHitTestable()
    {
        // Required when WindowChrome owns the caption area
        foreach (var btn in new[] { BtnMinimize, BtnMaximize, BtnClose })
        {
            if (btn is null) continue;
            System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(btn, true);
            btn.Visibility = Visibility.Visible;
            btn.Opacity = 1;
        }

        if (CaptionButtons is not null)
            System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(CaptionButtons, true);
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        if (e.ChangedButton == MouseButton.Left)
        {
            try { DragMove(); } catch { /* ignore during state transitions */ }
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        // Real minimize → taskbar (do NOT hide to tray; that felt like "close")
        WindowState = WindowState.Minimized;
    }

    private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void Close_Click(object sender, RoutedEventArgs e) => HideToTraySafe();

    private void HideToTraySafe()
    {
        // X / close keeps app running in tray so alarms continue
        if (_tray is not null)
        {
            _tray.HideToTray();
            return;
        }

        Hide();
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
        UpdateMaximizeCaption();
    }

    private void UpdateMaximizeCaption()
    {
        if (MaximizeGlyph is not null)
        {
            MaximizeGlyph.Text = WindowState == WindowState.Maximized ? "❐" : "☐";
        }

        if (BtnMaximize is not null)
            BtnMaximize.ToolTip = WindowState == WindowState.Maximized ? "Restore" : "Maximize";
    }

    private void ApplyAppBranding()
    {
        // Prefer embedded assets; always fall back to a drawn icon so taskbar never lacks branding
        if (!TrySetWindowIcon("pack://application:,,,/Assets/app.ico") &&
            !TrySetWindowIcon("pack://application:,,,/Assets/app.png"))
        {
            ApplyDrawnWindowIcon();
        }

        if (HomeLogo is not null)
        {
            HomeLogo.Visibility = Visibility.Visible;
            HomeLogo.Opacity = 1;
        }
    }

    private bool TrySetWindowIcon(string packUri)
    {
        try
        {
            var streamInfo = Application.GetResourceStream(new Uri(packUri));
            if (streamInfo?.Stream is null)
                return false;

            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = streamInfo.Stream;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            Icon = image;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void ApplyDrawnWindowIcon()
    {
        try
        {
            const int size = 64;
            using var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using var bg = new SolidBrush(Color.FromArgb(255, 0, 120, 212));
                g.FillEllipse(bg, 2, 2, size - 4, size - 4);

                using var face = new SolidBrush(Color.White);
                g.FillEllipse(face, 14, 16, 36, 36);

                using var pen = new Pen(Color.FromArgb(255, 0, 70, 130), 3f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                g.DrawLine(pen, 32, 34, 32, 20);
                g.DrawLine(pen, 32, 34, 42, 40);

                using var bell = new SolidBrush(Color.FromArgb(255, 255, 210, 60));
                g.FillEllipse(bell, 16, 10, 12, 12);
                g.FillEllipse(bell, 36, 10, 12, 12);
            }

            var hIcon = bmp.GetHicon();
            try
            {
                var source = Imaging.CreateBitmapSourceFromHIcon(
                    hIcon,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                Icon = source;
            }
            finally
            {
                DestroyIcon(hIcon);
            }
        }
        catch
        {
            // Non-fatal: UI vector logo still shows in the header
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool DestroyIcon(IntPtr handle);

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _tray = new TrayIconService(this);
        _tray.Initialize();
        _tray.ExitRequested += (_, _) => ForceClose();
        _notifications = new NotificationService(_tray);

        _theme.Apply(_viewModel.ThemePreference);

        if (HeaderPanel is not null) HeaderPanel.Opacity = 1;
        if (HomeLogo is not null)
        {
            HomeLogo.Visibility = Visibility.Visible;
            HomeLogo.Opacity = 1;
        }

        if (Resources["HeaderIn"] is Storyboard sb)
            sb.Begin();

        if (App.StartMinimized)
        {
            Hide();
            _tray.ShowBalloon("Alarm Clock", "Running in the background. Alarms are active.");
        }
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.AlarmCountText)
            or nameof(MainViewModel.CurrentPage)
            or nameof(MainViewModel.IsAlarmsPage)
            or null)
        {
            UpdateEmptyState();
            UpdateHeaderSubtitle();
        }
    }

    private void UpdateHeaderSubtitle()
    {
        if (HeaderSubtitle is null)
            return;

        HeaderSubtitle.Text = _viewModel.CurrentPage switch
        {
            "WorldClock" => $"{_viewModel.WorldClock.Cities.Count} clocks · live",
            "Timer" => _viewModel.Timer.IsRunning
                ? (_viewModel.Timer.IsPaused ? "Timer paused" : $"Timer · {_viewModel.Timer.DisplayTime}")
                : (_viewModel.Timer.IsFinished ? "Timer finished" : "Countdown timer"),
            "Stopwatch" => _viewModel.Stopwatch.IsRunning
                ? (_viewModel.Stopwatch.IsPaused ? "Stopwatch paused" : $"Stopwatch · {_viewModel.Stopwatch.DisplayTime}")
                : "Stopwatch",
            _ => _viewModel.AlarmCountText
        };
    }

    private void UpdateEmptyState()
    {
        if (EmptyState is null || AlarmList is null)
            return;

        if (!_viewModel.IsAlarmsPage)
            return;

        var empty = _viewModel.Alarms.Count == 0;
        EmptyState.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        AlarmList.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
    }

    private void NavAlarms_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.CurrentPage = "Alarms";
        UpdateEmptyState();
        UpdateHeaderSubtitle();
    }

    private void NavWorldClock_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.CurrentPage = "WorldClock";
        UpdateHeaderSubtitle();
    }

    private void NavTimer_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.CurrentPage = "Timer";
        UpdateHeaderSubtitle();
    }

    private void NavStopwatch_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.CurrentPage = "Stopwatch";
        UpdateHeaderSubtitle();
    }

    private void OnTimerFinished(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            _tray?.ShowBalloon("Timer", "Time’s up! Your countdown has finished.");

            // Bring app forward if hidden
            if (!IsVisible)
                _tray?.ShowMainWindow();
            else
            {
                Activate();
                if (WindowState == WindowState.Minimized)
                    WindowState = WindowState.Normal;
            }

            _viewModel.CurrentPage = "Timer";
            UpdateHeaderSubtitle();

            var result = MessageBox.Show(
                this,
                "Time’s up!",
                "Timer",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            if (result == MessageBoxResult.OK)
                _viewModel.StopTimerSound();
        });
    }

    private void OpenEditor(AlarmViewModel? existing)
    {
        var dialog = new AlarmEditDialog(existing?.Model.Clone(), _audio)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true && dialog.Result is not null)
        {
            _viewModel.UpsertAlarm(dialog.Result, isNew: existing is null);
            UpdateEmptyState();
            UpdateHeaderSubtitle();
        }
    }

    private void OpenEditorFromCity(WorldClockCityViewModel city)
    {
        var draft = _viewModel.CreateAlarmDraftFromCity(city);
        var dialog = new AlarmEditDialog(draft, _audio)
        {
            Owner = this
        };

        // Ensure user lands on Alarms after saving
        if (dialog.ShowDialog() == true && dialog.Result is not null)
        {
            // Preserve world-clock provenance
            dialog.Result.WorldClockCityName ??= city.DisplayName;
            dialog.Result.WorldClockTimeZoneId ??= city.IsLocal ? TimeZoneInfo.Local.Id : city.TimeZoneId;

            _viewModel.UpsertAlarm(dialog.Result, isNew: true);
            _viewModel.CurrentPage = "Alarms";
            _viewModel.StatusMessage =
                $"Alarm set for {dialog.Result.GetTimeDisplay()} local (from {city.DisplayName}).";
            UpdateEmptyState();
            UpdateHeaderSubtitle();
        }
    }

    private void OnAlarmRinging(object? sender, AlarmItem alarm)
    {
        _notifications?.NotifyAlarm(alarm);

        Dispatcher.Invoke(() =>
        {
            if (_ringWindow is not null)
            {
                _ringWindow.Close();
                _ringWindow = null;
            }

            _ringWindow = new AlarmRingWindow(alarm);
            _ringWindow.SnoozeRequested += (_, minutes) =>
            {
                _viewModel.ApplySnooze(alarm, minutes);
                _ringWindow = null;
            };
            _ringWindow.DismissRequested += (_, _) =>
            {
                _viewModel.DismissAlarm(alarm);
                _ringWindow = null;
            };
            _ringWindow.Closed += (_, _) =>
            {
                if (_ringWindow is not null && !_ringWindow.IsLoaded)
                    _ringWindow = null;
            };
            _ringWindow.Show();
            _ringWindow.Activate();
        });
    }

    private void AlarmEnabled_Changed(object sender, RoutedEventArgs e) =>
        _viewModel.StatusMessage = "Alarm updated.";

    private void ThemeSystem_Click(object sender, RoutedEventArgs e) =>
        _viewModel.ThemePreference = ThemeService.System;

    private void ThemeLight_Click(object sender, RoutedEventArgs e) =>
        _viewModel.ThemePreference = ThemeService.Light;

    private void ThemeDark_Click(object sender, RoutedEventArgs e) =>
        _viewModel.ThemePreference = ThemeService.Dark;

    private void HideToTray_Click(object sender, RoutedEventArgs e) =>
        _tray?.HideToTray();

    private void Exit_Click(object sender, RoutedEventArgs e) => ForceClose();

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        // Allow real minimize to the taskbar. Close (X) still uses HideToTray.
        UpdateMaximizeCaption();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (_forceClose)
            return;

        e.Cancel = true;
        _tray?.HideToTray();
    }

    private void ForceClose()
    {
        _forceClose = true;
        _audio.Stop();
        _viewModel.Dispose();
        _tray?.Dispose();
        _ringWindow?.Close();
        Application.Current.Shutdown();
    }
}
