using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using AlarmClock.Models;
using AlarmClock.Services;

namespace AlarmClock.ViewModels;

public sealed class MainViewModel : ViewModelBase, IDisposable
{
    private readonly StorageService _storage;
    private readonly StartupService _startup;
    private readonly ThemeService _theme;
    private readonly AlarmSchedulerService _scheduler;
    private readonly AudioService _audio;
    private readonly DispatcherTimer _clockTimer;
    private AppSettings _settings;
    private string _currentTime = string.Empty;
    private string _currentDate = string.Empty;
    private string _themePreference = ThemeService.System;
    private bool _launchOnStartup;
    private AlarmViewModel? _selectedAlarm;
    private string _statusMessage = "Ready";
    private string _currentPage = "Alarms";

    public MainViewModel(
        StorageService storage,
        StartupService startup,
        ThemeService theme,
        AlarmSchedulerService scheduler,
        AudioService audio)
    {
        _storage = storage;
        _startup = startup;
        _theme = theme;
        _scheduler = scheduler;
        _audio = audio;
        _settings = _storage.Load();
        _settings.WorldClock ??= new WorldClockPreferences();

        Alarms = new ObservableCollection<AlarmViewModel>();

        AddAlarmCommand = new RelayCommand(AddAlarm);
        // Allow per-row Edit/Delete via CommandParameter even when nothing is selected
        EditAlarmCommand = new RelayCommand(EditAlarm, p => p is AlarmViewModel || SelectedAlarm is not null);
        DeleteAlarmCommand = new RelayCommand(DeleteAlarm, p => p is AlarmViewModel || SelectedAlarm is not null);
        PreviewAlarmCommand = new RelayCommand(PreviewAlarm, p => p is AlarmViewModel);
        ToggleAlarmCommand = new RelayCommand(ToggleAlarm);
        SetThemeCommand = new RelayCommand(SetTheme);
        NavigateCommand = new RelayCommand(Navigate);

        WorldClock = new WorldClockViewModel(
            _settings.WorldClock,
            PersistAll,
            msg => StatusMessage = msg);

        WorldClock.RequestCreateAlarm += (_, city) => RequestCreateAlarmFromCity?.Invoke(this, city);
        WorldClock.RequestEditAlarms += (_, _) =>
        {
            CurrentPage = "Alarms";
            StatusMessage = "Edit alarms on the Alarms page.";
        };

        Timer = new TimerViewModel();
        Timer.TimerCompleted += OnTimerCompleted;

        Stopwatch = new StopwatchViewModel();

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();
        UpdateClock();

        LoadFromSettings();
        _scheduler.AlarmTriggered += OnAlarmTriggered;
        _scheduler.Start();
    }

    public ObservableCollection<AlarmViewModel> Alarms { get; }
    public WorldClockViewModel WorldClock { get; }
    public TimerViewModel Timer { get; }
    public StopwatchViewModel Stopwatch { get; }

    public ICommand AddAlarmCommand { get; }
    public ICommand EditAlarmCommand { get; }
    public ICommand DeleteAlarmCommand { get; }
    public ICommand PreviewAlarmCommand { get; }
    public ICommand ToggleAlarmCommand { get; }
    public ICommand SetThemeCommand { get; }
    public ICommand NavigateCommand { get; }

    /// <summary>"Alarms" | "WorldClock" | "Timer" | "Stopwatch"</summary>
    public string CurrentPage
    {
        get => _currentPage;
        set
        {
            if (!SetProperty(ref _currentPage, value))
                return;
            OnPropertyChanged(nameof(IsAlarmsPage));
            OnPropertyChanged(nameof(IsWorldClockPage));
            OnPropertyChanged(nameof(IsTimerPage));
            OnPropertyChanged(nameof(IsStopwatchPage));
            StatusMessage = CurrentPage switch
            {
                "WorldClock" => "World Clock",
                "Timer" => "Timer",
                "Stopwatch" => "Stopwatch",
                _ => "Alarms"
            };
        }
    }

    public bool IsAlarmsPage => CurrentPage == "Alarms";
    public bool IsWorldClockPage => CurrentPage == "WorldClock";
    public bool IsTimerPage => CurrentPage == "Timer";
    public bool IsStopwatchPage => CurrentPage == "Stopwatch";

    public event EventHandler? TimerFinished;

    public event EventHandler<WorldClockCityViewModel>? RequestCreateAlarmFromCity;

    public string CurrentTime
    {
        get => _currentTime;
        private set => SetProperty(ref _currentTime, value);
    }

    public string CurrentDate
    {
        get => _currentDate;
        private set => SetProperty(ref _currentDate, value);
    }

    public string ThemePreference
    {
        get => _themePreference;
        set
        {
            if (!SetProperty(ref _themePreference, value))
                return;
            _settings.Theme = value;
            _theme.Apply(value);
            Persist();
            OnPropertyChanged(nameof(IsSystemTheme));
            OnPropertyChanged(nameof(IsLightTheme));
            OnPropertyChanged(nameof(IsDarkTheme));
        }
    }

    public bool IsSystemTheme => ThemePreference == ThemeService.System;
    public bool IsLightTheme => ThemePreference == ThemeService.Light;
    public bool IsDarkTheme => ThemePreference == ThemeService.Dark;

    public bool LaunchOnStartup
    {
        get => _launchOnStartup;
        set
        {
            if (!SetProperty(ref _launchOnStartup, value))
                return;
            _settings.LaunchOnStartup = value;
            _startup.SetEnabled(value);
            Persist();
            StatusMessage = value
                ? "Will launch automatically at Windows startup."
                : "Startup launch disabled.";
        }
    }

    public AlarmViewModel? SelectedAlarm
    {
        get => _selectedAlarm;
        set
        {
            if (!SetProperty(ref _selectedAlarm, value))
                return;
            // Refresh Edit/Delete enabled state for toolbar-style commands
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string AlarmCountText =>
        Alarms.Count == 0
            ? "No alarms"
            : $"{Alarms.Count} alarm{(Alarms.Count == 1 ? "" : "s")} · {Alarms.Count(a => a.IsEnabled)} on";

    public event EventHandler<AlarmItem>? AlarmRinging;
    public event EventHandler? RequestAddAlarm;
    public event EventHandler<AlarmViewModel>? RequestEditAlarm;

    private void LoadFromSettings()
    {
        var theme = string.IsNullOrWhiteSpace(_settings.Theme)
            ? ThemeService.System
            : _settings.Theme;

        // Always apply on startup (SetProperty short-circuits when value equals default)
        _themePreference = theme;
        _settings.Theme = theme;
        _theme.Apply(theme);
        OnPropertyChanged(nameof(ThemePreference));
        OnPropertyChanged(nameof(IsSystemTheme));
        OnPropertyChanged(nameof(IsLightTheme));
        OnPropertyChanged(nameof(IsDarkTheme));

        _launchOnStartup = _settings.LaunchOnStartup;
        // Reflect registry if user changed it outside the app
        if (_startup.IsEnabled != _launchOnStartup)
            _startup.SetEnabled(_launchOnStartup);
        OnPropertyChanged(nameof(LaunchOnStartup));

        Alarms.Clear();
        foreach (var alarm in _settings.Alarms.OrderBy(a => a.Time))
        {
            var vm = new AlarmViewModel(alarm);
            vm.EnabledChanged += (_, _) => OnAlarmEnabledChanged();
            Alarms.Add(vm);
        }

        SyncScheduler();
        OnPropertyChanged(nameof(AlarmCountText));

        // World clock prefs may have been empty before first load
        if (_settings.WorldClock is null)
            _settings.WorldClock = new WorldClockPreferences();
        WorldClock.LoadFromPreferences(_settings.WorldClock);
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        var use24 = WorldClock.Use24HourFormat;
        var showSec = WorldClock.ShowSeconds;
        var fmt = use24
            ? (showSec ? "HH:mm:ss" : "HH:mm")
            : (showSec ? "h:mm:ss tt" : "h:mm tt");
        CurrentTime = now.ToString(fmt);
        CurrentDate = now.ToString("dddd, MMMM d");

        foreach (var a in Alarms)
            a.Refresh();

        // Efficient: single shared timer drives world clocks
        WorldClock.Tick();
    }

    private void Navigate(object? parameter)
    {
        if (parameter is string page)
            CurrentPage = page;
    }

    private void AddAlarm() => RequestAddAlarm?.Invoke(this, EventArgs.Empty);

    /// <summary>Builds a local alarm draft from a world-clock city's current local time.</summary>
    public AlarmItem CreateAlarmDraftFromCity(WorldClockCityViewModel city)
    {
        var cityLocal = city.CityLocalTime;
        // Convert city wall-clock time-of-day to the same clock reading on local device today/tomorrow.
        // User intent: fire when that city's time-of-day next occurs → convert via absolute instant.
        var tz = new TimeZoneCatalogService().ResolveTimeZone(city.Model);
        var utcNow = DateTime.UtcNow;
        var cityNow = TimeZoneInfo.ConvertTimeFromUtc(utcNow, tz);

        // Next occurrence of current city H:M in that zone
        var targetCity = new DateTime(cityNow.Year, cityNow.Month, cityNow.Day,
            cityNow.Hour, cityNow.Minute, 0, DateTimeKind.Unspecified);
        if (targetCity <= cityNow)
            targetCity = targetCity.AddDays(1);

        // Map unspecified city-local time into UTC then to system local
        var utcTarget = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(targetCity, DateTimeKind.Unspecified), tz);
        var localTarget = TimeZoneInfo.ConvertTimeFromUtc(utcTarget, TimeZoneInfo.Local);

        return new AlarmItem
        {
            Label = $"Alarm · {city.DisplayName}",
            Time = new TimeSpan(localTarget.Hour, localTarget.Minute, 0),
            IsEnabled = true,
            Repeat = RepeatType.Once,
            WorldClockCityName = city.DisplayName,
            WorldClockTimeZoneId = city.IsLocal ? TimeZoneInfo.Local.Id : city.TimeZoneId
        };
    }

    private void EditAlarm(object? parameter)
    {
        var target = parameter as AlarmViewModel ?? SelectedAlarm;
        if (target is not null)
            RequestEditAlarm?.Invoke(this, target);
    }

    private void PreviewAlarm(object? parameter)
    {
        if (parameter is not AlarmViewModel vm)
            return;

        try
        {
            if (vm.Model.UsesCustomSound)
                _audio.PreviewFile(vm.Model.CustomSoundPath, vm.Model.Volume);
            else
                _audio.Preview(
                    BuiltInSoundCatalog.Normalize(vm.Model.BuiltInSound),
                    vm.Model.Volume);

            StatusMessage = $"Playing “{vm.SoundDescription}”…";
        }
        catch
        {
            StatusMessage = "Could not play that music.";
        }
    }

    private void DeleteAlarm(object? parameter)
    {
        var target = parameter as AlarmViewModel ?? SelectedAlarm;
        if (target is null)
            return;

        var result = MessageBox.Show(
            $"Delete alarm \"{target.Label}\"?",
            "Delete Alarm",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        Alarms.Remove(target);
        if (ReferenceEquals(SelectedAlarm, target))
            SelectedAlarm = null;

        PersistFromCollection();
        StatusMessage = $"Deleted \"{target.Label}\".";
    }

    private void ToggleAlarm(object? parameter)
    {
        if (parameter is not AlarmViewModel vm)
            return;

        // Toggle already applied via binding two-way; ensure persist
        PersistFromCollection();
        StatusMessage = vm.IsEnabled
            ? $"Enabled \"{vm.Label}\"."
            : $"Disabled \"{vm.Label}\".";
    }

    private void SetTheme(object? parameter)
    {
        if (parameter is string theme)
            ThemePreference = theme;
    }

    private void OnAlarmEnabledChanged()
    {
        PersistFromCollection();
        OnPropertyChanged(nameof(AlarmCountText));
    }

    public void UpsertAlarm(AlarmItem item, bool isNew)
    {
        if (isNew)
        {
            var vm = new AlarmViewModel(item);
            vm.EnabledChanged += (_, _) => OnAlarmEnabledChanged();
            Alarms.Add(vm);
            SelectedAlarm = vm;
            StatusMessage = $"Added \"{item.Label}\".";
        }
        else
        {
            var existing = Alarms.FirstOrDefault(a => a.Id == item.Id);
            if (existing is null)
            {
                UpsertAlarm(item, isNew: true);
                return;
            }

            // Replace model data
            var idx = Alarms.IndexOf(existing);
            var replacement = new AlarmViewModel(item);
            replacement.EnabledChanged += (_, _) => OnAlarmEnabledChanged();
            Alarms[idx] = replacement;
            SelectedAlarm = replacement;
            StatusMessage = $"Updated \"{item.Label}\".";
        }

        // Keep list ordered by time
        var ordered = Alarms.OrderBy(a => a.Model.Time).ToList();
        Alarms.Clear();
        foreach (var a in ordered)
            Alarms.Add(a);

        PersistFromCollection();
    }

    public void ApplySnooze(AlarmItem alarm, int minutes)
    {
        var match = Alarms.FirstOrDefault(a => a.Id == alarm.Id);
        if (match is null)
            return;

        match.Model.SnoozeUntil = DateTime.Now.AddMinutes(minutes);
        match.Model.SnoozeMinutes = minutes;
        match.Refresh();
        PersistFromCollection();
        _scheduler.AcknowledgeFired(alarm.Id);
        _audio.Stop();
        StatusMessage = $"Snoozed \"{alarm.Label}\" for {minutes} minutes.";
    }

    public void DismissAlarm(AlarmItem alarm)
    {
        var match = Alarms.FirstOrDefault(a => a.Id == alarm.Id);
        if (match is null)
        {
            _scheduler.AcknowledgeFired(alarm.Id);
            _audio.Stop();
            return;
        }

        match.Model.SnoozeUntil = null;
        match.Model.LastFiredDate = DateTime.Now;

        if (match.Model.Repeat == RepeatType.Once)
        {
            // Disable once-alarms after they fire (without double-persist via EnabledChanged)
            match.Model.IsEnabled = false;
        }

        match.Refresh();
        PersistFromCollection();
        _scheduler.AcknowledgeFired(alarm.Id);
        _audio.Stop();
        StatusMessage = $"Dismissed \"{alarm.Label}\".";
    }


    private void OnAlarmTriggered(object? sender, AlarmItem alarm)
    {
        // Refresh live model reference if available
        var live = Alarms.FirstOrDefault(a => a.Id == alarm.Id)?.Model ?? alarm;
        live.LastFiredDate = DateTime.Now;
        live.SnoozeUntil = null;

        Application.Current?.Dispatcher.Invoke(() =>
        {
            StatusMessage = $"Ringing: {live.Label}";
            _audio.Play(live);
            AlarmRinging?.Invoke(this, live);
            PersistFromCollection();
        });
    }

    private void PersistFromCollection()
    {
        // Snapshot alarms + world-clock prefs, then one disk write
        for (var i = 0; i < WorldClock.Cities.Count; i++)
            WorldClock.Cities[i].Model.SortOrder = i;

        WorldClock.Preferences.Cities = WorldClock.Cities.Select(c => c.Model.Clone()).ToList();
        WorldClock.Preferences.Use24HourFormat = WorldClock.Use24HourFormat;
        WorldClock.Preferences.ShowSeconds = WorldClock.ShowSeconds;
        WorldClock.Preferences.ShowAnalogClocks = WorldClock.ShowAnalogClocks;
        WorldClock.Preferences.ShowUtcOffsets = WorldClock.ShowUtcOffsets;
        WorldClock.Preferences.SortMode = WorldClock.SortMode;

        PersistAll();
        SyncScheduler();
        OnPropertyChanged(nameof(AlarmCountText));
    }

    private void PersistAll()
    {
        _settings.Alarms = Alarms.Select(a => a.Model.Clone()).ToList();
        _settings.Theme = ThemePreference;
        _settings.LaunchOnStartup = LaunchOnStartup;
        _settings.WorldClock = WorldClock.Preferences;
        Persist();
    }

    private void Persist() => _storage.Save(_settings);

    private void SyncScheduler() =>
        _scheduler.UpdateAlarms(Alarms.Select(a => a.Model));

    private void OnTimerCompleted(object? sender, EventArgs e)
    {
        StatusMessage = "Timer finished!";
        // Play chime (looping until user dismisses / navigates)
        try
        {
            _audio.Play(new AlarmItem
            {
                Label = "Timer",
                BuiltInSound = BuiltInSound.Chime,
                Volume = 0.9
            });
        }
        catch
        {
            // ignore audio failures
        }

        TimerFinished?.Invoke(this, EventArgs.Empty);
    }

    public void StopTimerSound() => _audio.Stop();

    public void Dispose()
    {
        _clockTimer.Stop();
        _scheduler.AlarmTriggered -= OnAlarmTriggered;
        _scheduler.Dispose();
        Timer.TimerCompleted -= OnTimerCompleted;
        Timer.Dispose();
        Stopwatch.Dispose();
        _audio.Dispose();
    }
}
