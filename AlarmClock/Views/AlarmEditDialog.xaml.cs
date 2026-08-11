using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using AlarmClock.Models;
using AlarmClock.Services;
using Microsoft.Win32;

namespace AlarmClock.Views;

public partial class AlarmEditDialog : Window
{
    private readonly AudioService _audio;
    private readonly AlarmItem _working;
    private readonly bool _isNew;
    private string _customPath = string.Empty;
    private bool _loading;
    private bool _useCustomFile;
    private readonly ObservableCollection<MusicTrackItem> _tracks = new();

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
            Time = DateTime.Now.AddMinutes(5).TimeOfDay,
            BuiltInSound = BuiltInSound.Helium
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

        _tracks.Clear();
        var n = 1;
        foreach (var sound in BuiltInSoundCatalog.All)
        {
            _tracks.Add(new MusicTrackItem
            {
                Number = n++,
                Sound = sound,
                DisplayName = BuiltInSoundCatalog.GetDisplayName(sound),
                Subtitle = GetSubtitle(sound)
            });
        }

        MusicList.ItemsSource = _tracks;

        if (_working.UsesCustomSound)
        {
            _useCustomFile = true;
            _customPath = _working.CustomSoundPath;
            MusicList.SelectedIndex = -1;
            SelectedMusicLabel.Text = "Selected: Custom file";
            CustomSoundLabel.Text = "File: " + Path.GetFileName(_customPath);
        }
        else
        {
            _useCustomFile = false;
            var sound = BuiltInSoundCatalog.Normalize(_working.BuiltInSound);
            var item = _tracks.FirstOrDefault(x => x.Sound == sound) ?? _tracks[0];
            MusicList.SelectedItem = item;
            SelectedMusicLabel.Text = "Selected: " + item.DisplayName;
            CustomSoundLabel.Text = "Built-in track · press ▶ Play on any row to listen.";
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

    private static string GetSubtitle(BuiltInSound sound) => sound switch
    {
        BuiltInSound.Default => "Classic beep",
        BuiltInSound.Chime => "Soft bells",
        BuiltInSound.Digital => "Sharp pulse",
        BuiltInSound.Gentle => "Calm sweep",
        BuiltInSound.Urgent => "Fast alert",
        BuiltInSound.Helium => "Bright sparkle",
        BuiltInSound.Neon => "Twin glow",
        BuiltInSound.Argon => "Marimba",
        BuiltInSound.Carbon => "Deep pulse",
        BuiltInSound.Oxygen => "Rising bell",
        BuiltInSound.Nitrogen => "Arpeggio",
        BuiltInSound.Silicon => "Digital crystal",
        BuiltInSound.Sodium => "Warm sweep",
        BuiltInSound.Calcium => "Wooden tone",
        BuiltInSound.Iron => "Heavy beep",
        BuiltInSound.Copper => "Warm dual",
        BuiltInSound.Silver => "Bright sparkle",
        BuiltInSound.Gold => "Rich chime",
        BuiltInSound.Platinum => "Clear arpeggio",
        BuiltInSound.Zinc => "Quick alert",
        BuiltInSound.Titanium => "Industrial pulse",
        BuiltInSound.Cobalt => "Blue twin",
        BuiltInSound.Nickel => "Solid beep",
        BuiltInSound.Chromium => "Metallic pulse",
        BuiltInSound.Magnesium => "Light marimba",
        BuiltInSound.Lithium => "High sparkle",
        BuiltInSound.Xenon => "Deep space",
        BuiltInSound.Krypton => "Cosmic arpeggio",
        BuiltInSound.Aurora => "Sky rise",
        BuiltInSound.Cosmos => "Deep cosmos",
        _ => "Built-in tone"
    };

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

    private void MusicList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (MusicList.SelectedItem is not MusicTrackItem track) return;

        _useCustomFile = false;
        SelectedMusicLabel.Text = "Selected: " + track.DisplayName;
        CustomSoundLabel.Text = "Built-in track · press ▶ Play on any row to listen.";
    }

    private void PlayTrack_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: MusicTrackItem track })
            return;

        // Selecting while playing makes intent clear
        MusicList.SelectedItem = track;
        _useCustomFile = false;
        SelectedMusicLabel.Text = "Selected: " + track.DisplayName;
        _audio.Preview(track.Sound, VolumeSlider.Value);
    }

    private void Preview_Click(object sender, RoutedEventArgs e)
    {
        var volume = VolumeSlider.Value;
        if (_useCustomFile && !string.IsNullOrWhiteSpace(_customPath) && File.Exists(_customPath))
        {
            _audio.PreviewFile(_customPath, volume);
            return;
        }

        if (MusicList.SelectedItem is MusicTrackItem track)
            _audio.Preview(track.Sound, volume);
        else
            _audio.Preview(BuiltInSound.Default, volume);
    }

    private void StopPreview_Click(object sender, RoutedEventArgs e) => _audio.Stop();

    private void BrowseSound_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Choose your music file",
            Filter = "Audio files|*.wav;*.mp3;*.wma;*.m4a;*.aac;*.flac|All files|*.*"
        };

        if (dlg.ShowDialog(this) == true)
        {
            _customPath = dlg.FileName;
            _useCustomFile = true;
            MusicList.SelectedIndex = -1;
            SelectedMusicLabel.Text = "Selected: Custom file";
            CustomSoundLabel.Text = "File: " + Path.GetFileName(_customPath);
            _audio.PreviewFile(_customPath, VolumeSlider.Value);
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

        if (_useCustomFile)
        {
            if (string.IsNullOrWhiteSpace(_customPath) || !File.Exists(_customPath))
            {
                MessageBox.Show(this, "Choose a valid custom audio file, or pick a built-in track.", "Alarm",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            custom = _customPath;
        }
        else if (MusicList.SelectedItem is MusicTrackItem track)
        {
            builtIn = track.Sound;
        }
        else
        {
            MessageBox.Show(this, "Select a music track from the library.", "Alarm",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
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

    private sealed class MusicTrackItem
    {
        public int Number { get; init; }
        public BuiltInSound Sound { get; init; }
        public string DisplayName { get; init; } = string.Empty;
        public string Subtitle { get; init; } = string.Empty;
    }
}
