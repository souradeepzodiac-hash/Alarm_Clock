using System.IO;
using System.Windows;
using System.Windows.Controls;
using AlarmClock.Models;
using AlarmClock.Services;
using Microsoft.Win32;
// OpenFileDialog = Microsoft.Win32 (not WinForms)

namespace AlarmClock.Views;

public partial class AlarmEditDialog : Window
{
    private readonly AudioService _audio;
    private readonly AlarmItem _working;
    private readonly bool _isNew;
    private string _customPath = string.Empty;
    private bool _loading;

    public AlarmItem? Result { get; private set; }

    public AlarmEditDialog(AlarmItem? existing, AudioService audio)
    {
        InitializeComponent();
        try
        {
            Icon = System.Windows.Media.Imaging.BitmapFrame.Create(
                new Uri("pack://application:,,,/Assets/app.ico"));
        }
        catch { /* optional branding */ }

        _audio = audio;
        _isNew = existing is null;
        _working = existing ?? new AlarmItem
        {
            Label = "Alarm",
            Time = DateTime.Now.AddMinutes(5).TimeOfDay
        };

        TitleText.Text = _isNew ? "Add alarm" : "Edit alarm";
        PopulateControls();
    }

    private void PopulateControls()
    {
        _loading = true;
        LabelBox.Text = _working.Label;

        for (var h = 1; h <= 12; h++)
            HourBox.Items.Add(h.ToString("00"));
        for (var m = 0; m < 60; m++)
            MinuteBox.Items.Add(m.ToString("00"));

        var t = DateTime.Today.Add(_working.Time);
        var hour12 = t.Hour % 12;
        if (hour12 == 0) hour12 = 12;
        HourBox.SelectedItem = hour12.ToString("00");
        MinuteBox.SelectedItem = t.Minute.ToString("00");
        AmPmBox.SelectedIndex = t.Hour >= 12 ? 1 : 0;

        switch (_working.Repeat)
        {
            case RepeatType.Daily: RepeatDaily.IsChecked = true; break;
            case RepeatType.Weekdays: RepeatWeekdays.IsChecked = true; break;
            case RepeatType.Custom: RepeatCustom.IsChecked = true; break;
            default: RepeatOnce.IsChecked = true; break;
        }

        SetDay(DaySun, 0);
        SetDay(DayMon, 1);
        SetDay(DayTue, 2);
        SetDay(DayWed, 3);
        SetDay(DayThu, 4);
        SetDay(DayFri, 5);
        SetDay(DaySat, 6);

        SoundBox.Items.Add("Default");
        SoundBox.Items.Add("Chime");
        SoundBox.Items.Add("Digital");
        SoundBox.Items.Add("Gentle");
        SoundBox.Items.Add("Urgent");
        SoundBox.Items.Add("Custom file…");

        if (_working.UsesCustomSound)
        {
            _customPath = _working.CustomSoundPath;
            SoundBox.SelectedIndex = 5;
            CustomSoundLabel.Text = Path.GetFileName(_customPath);
        }
        else
        {
            SoundBox.SelectedIndex = (int)_working.BuiltInSound;
            CustomSoundLabel.Text = "Using built-in sound";
        }

        VolumeSlider.Value = _working.Volume;
        VolumeLabel.Text = $"{(int)(_working.Volume * 100)}%";

        switch (_working.SnoozeMinutes)
        {
            case 10: Snooze10.IsChecked = true; break;
            case 15: Snooze15.IsChecked = true; break;
            default: Snooze5.IsChecked = true; break;
        }

        EnabledBox.IsChecked = _working.IsEnabled;
        UpdateCustomDaysVisibility();
        _loading = false;
    }

    private void SetDay(System.Windows.Controls.Primitives.ToggleButton btn, int day)
    {
        btn.IsChecked = _working.CustomDays.Contains(day);
    }

    private void Repeat_Changed(object sender, RoutedEventArgs e) => UpdateCustomDaysVisibility();

    private void UpdateCustomDaysVisibility()
    {
        if (CustomDaysPanel is null || RepeatCustom is null)
            return;
        CustomDaysPanel.Visibility = RepeatCustom.IsChecked == true
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (VolumeLabel is not null)
            VolumeLabel.Text = $"{(int)(e.NewValue * 100)}%";
    }

    private void SoundBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || SoundBox is null)
            return;

        if (SoundBox.SelectedIndex == 5 && string.IsNullOrWhiteSpace(_customPath))
            BrowseSound_Click(sender, new RoutedEventArgs());
        else if (SoundBox.SelectedIndex != 5)
            CustomSoundLabel.Text = "Using built-in sound";
        else if (!string.IsNullOrWhiteSpace(_customPath))
            CustomSoundLabel.Text = Path.GetFileName(_customPath);
    }

    private void BrowseSound_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Choose alarm sound",
            Filter = "Audio files|*.wav;*.mp3;*.wma;*.m4a;*.aac|All files|*.*"
        };

        if (dlg.ShowDialog(this) == true)
        {
            _customPath = dlg.FileName;
            SoundBox.SelectedIndex = 5;
            CustomSoundLabel.Text = Path.GetFileName(_customPath);
        }
        else if (string.IsNullOrWhiteSpace(_customPath) && SoundBox.SelectedIndex == 5)
        {
            SoundBox.SelectedIndex = 0;
        }
    }

    private void Preview_Click(object sender, RoutedEventArgs e)
    {
        var volume = VolumeSlider.Value;
        if (SoundBox.SelectedIndex == 5 && !string.IsNullOrWhiteSpace(_customPath))
            _audio.PreviewFile(_customPath, volume);
        else
        {
            var sound = (BuiltInSound)Math.Clamp(SoundBox.SelectedIndex, 0, 4);
            _audio.Preview(sound, volume);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _audio.Stop();
        DialogResult = false;
        Close();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _audio.Stop();

        var label = string.IsNullOrWhiteSpace(LabelBox.Text) ? "Alarm" : LabelBox.Text.Trim();
        var hour12 = int.Parse(HourBox.SelectedItem?.ToString() ?? "7");
        var minute = int.Parse(MinuteBox.SelectedItem?.ToString() ?? "0");
        var isPm = AmPmBox.SelectedIndex == 1;
        var hour24 = hour12 % 12 + (isPm ? 12 : 0);

        var repeat = RepeatType.Once;
        if (RepeatDaily.IsChecked == true) repeat = RepeatType.Daily;
        else if (RepeatWeekdays.IsChecked == true) repeat = RepeatType.Weekdays;
        else if (RepeatCustom.IsChecked == true) repeat = RepeatType.Custom;

        var customDays = new List<int>();
        if (repeat == RepeatType.Custom)
        {
            void Add(System.Windows.Controls.Primitives.ToggleButton b, int d)
            {
                if (b.IsChecked == true) customDays.Add(d);
            }

            Add(DaySun, 0);
            Add(DayMon, 1);
            Add(DayTue, 2);
            Add(DayWed, 3);
            Add(DayThu, 4);
            Add(DayFri, 5);
            Add(DaySat, 6);

            if (customDays.Count == 0)
            {
                MessageBox.Show(this, "Select at least one day for a custom repeat.", "Alarm",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
        }

        var snooze = 5;
        if (Snooze10.IsChecked == true) snooze = 10;
        else if (Snooze15.IsChecked == true) snooze = 15;

        BuiltInSound builtIn = BuiltInSound.Default;
        var custom = string.Empty;
        if (SoundBox.SelectedIndex == 5)
        {
            if (string.IsNullOrWhiteSpace(_customPath) || !File.Exists(_customPath))
            {
                MessageBox.Show(this, "Choose a valid custom audio file.", "Alarm",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            custom = _customPath;
        }
        else
        {
            builtIn = (BuiltInSound)Math.Clamp(SoundBox.SelectedIndex, 0, 4);
        }

        Result = new AlarmItem
        {
            Id = _working.Id,
            Label = label,
            Time = new TimeSpan(hour24, minute, 0),
            IsEnabled = EnabledBox.IsChecked == true,
            Repeat = repeat,
            CustomDays = customDays,
            BuiltInSound = builtIn,
            CustomSoundPath = custom,
            Volume = VolumeSlider.Value,
            SnoozeMinutes = snooze,
            SnoozeUntil = null,
            LastFiredDate = _working.LastFiredDate,
            WorldClockCityName = _working.WorldClockCityName,
            WorldClockTimeZoneId = _working.WorldClockTimeZoneId
        };

        DialogResult = true;
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        _audio.Stop();
        base.OnClosed(e);
    }
}
