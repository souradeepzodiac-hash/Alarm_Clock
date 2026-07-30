using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using AlarmClock.Models;

namespace AlarmClock.Views;

public partial class AlarmRingWindow : Window
{
    private readonly AlarmItem _alarm;
    private bool _handled;

    public event EventHandler<int>? SnoozeRequested;
    public event EventHandler? DismissRequested;

    public AlarmRingWindow(AlarmItem alarm)
    {
        InitializeComponent();
        try
        {
            Icon = System.Windows.Media.Imaging.BitmapFrame.Create(
                new Uri("pack://application:,,,/Assets/app.ico"));
        }
        catch { /* optional branding */ }

        _alarm = alarm;
        LabelText.Text = alarm.Label;
        TimeText.Text = alarm.GetTimeDisplay();

        // Emphasize the alarm's preferred snooze duration
        HighlightDefaultSnooze(alarm.SnoozeMinutes);

        Loaded += (_, _) => StartPulse();
    }

    private void HighlightDefaultSnooze(int minutes)
    {
        var preferred = minutes switch
        {
            10 => Snooze10Btn,
            15 => Snooze15Btn,
            _ => Snooze5Btn
        };

        preferred.FontWeight = FontWeights.SemiBold;
        preferred.Opacity = 1.0;
        foreach (var btn in new[] { Snooze5Btn, Snooze10Btn, Snooze15Btn })
        {
            if (!ReferenceEquals(btn, preferred))
                btn.Opacity = 0.85;
        }
    }

    private void StartPulse()
    {
        var scale = BellHost.RenderTransform as ScaleTransform
                    ?? new ScaleTransform(1, 1);
        BellHost.RenderTransform = scale;

        var animX = new DoubleAnimation
        {
            From = 1,
            To = 1.12,
            Duration = TimeSpan.FromSeconds(0.7),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        var animY = animX.Clone();
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animX);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animY);
    }

    private void Snooze5_Click(object sender, RoutedEventArgs e) => Snooze(5);
    private void Snooze10_Click(object sender, RoutedEventArgs e) => Snooze(10);
    private void Snooze15_Click(object sender, RoutedEventArgs e) => Snooze(15);

    private void Snooze(int minutes)
    {
        if (_handled) return;
        _handled = true;
        SnoozeRequested?.Invoke(this, minutes);
        Close();
    }

    private void Dismiss_Click(object sender, RoutedEventArgs e)
    {
        if (_handled) return;
        _handled = true;
        DismissRequested?.Invoke(this, EventArgs.Empty);
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        // If user closes via Alt+F4 without choosing, treat as dismiss
        if (!_handled)
        {
            _handled = true;
            DismissRequested?.Invoke(this, EventArgs.Empty);
        }

        base.OnClosed(e);
    }
}
