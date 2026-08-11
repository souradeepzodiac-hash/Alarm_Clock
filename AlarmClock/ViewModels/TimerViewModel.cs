using System.Globalization;
using System.Windows.Input;
using System.Windows.Threading;

namespace AlarmClock.ViewModels;

/// <summary>
/// Countdown timer with presets, pause/resume, and completion event.
/// Controls stay visible; state uses enable/disable (not collapse) for a stable UI.
/// </summary>
public sealed class TimerViewModel : ViewModelBase, IDisposable
{
    private readonly DispatcherTimer _ticker;
    private DateTime? _deadlineUtc;
    private TimeSpan _remainingWhenPaused = TimeSpan.Zero;
    private TimeSpan _totalDuration = TimeSpan.FromMinutes(5);
    private int _hours;
    private int _minutes = 5;
    private int _seconds;
    private bool _isRunning;
    private bool _isPaused;
    private bool _isFinished;
    private double _progress;
    private string _displayTime = "00:05:00";
    private string _statusText = "Set a duration and press Start";
    private string _hoursText = "0";
    private string _minutesText = "5";
    private string _secondsText = "0";

    public TimerViewModel()
    {
        _ticker = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(50)
        };
        _ticker.Tick += OnTick;

        PrimaryCommand = new RelayCommand(PrimaryAction, () => CanPrimary);
        PauseCommand = new RelayCommand(Pause, () => IsRunning && !IsPaused);
        ResetCommand = new RelayCommand(Reset, () => IsRunning || IsPaused || IsFinished || DurationFromInputs() > TimeSpan.Zero);
        SetPresetCommand = new RelayCommand(SetPreset, _ => CanEditDuration);
        AdjustHoursCommand = new RelayCommand(AdjustHours, _ => CanEditDuration);
        AdjustMinutesCommand = new RelayCommand(AdjustMinutes, _ => CanEditDuration);
        AdjustSecondsCommand = new RelayCommand(AdjustSeconds, _ => CanEditDuration);

        RefreshDisplayFromInputs();
    }

    public ICommand PrimaryCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand ResetCommand { get; }
    public ICommand SetPresetCommand { get; }
    public ICommand AdjustHoursCommand { get; }
    public ICommand AdjustMinutesCommand { get; }
    public ICommand AdjustSecondsCommand { get; }

    public event EventHandler? TimerCompleted;

    public int Hours
    {
        get => _hours;
        set => SetUnit(ref _hours, value, 0, 23, nameof(Hours), nameof(HoursText), ref _hoursText);
    }

    public int Minutes
    {
        get => _minutes;
        set => SetUnit(ref _minutes, value, 0, 59, nameof(Minutes), nameof(MinutesText), ref _minutesText);
    }

    public int Seconds
    {
        get => _seconds;
        set => SetUnit(ref _seconds, value, 0, 59, nameof(Seconds), nameof(SecondsText), ref _secondsText);
    }

    public string HoursText
    {
        get => _hoursText;
        set => SetUnitText(ref _hoursText, value, v => Hours = v, nameof(HoursText));
    }

    public string MinutesText
    {
        get => _minutesText;
        set => SetUnitText(ref _minutesText, value, v => Minutes = v, nameof(MinutesText));
    }

    public string SecondsText
    {
        get => _secondsText;
        set => SetUnitText(ref _secondsText, value, v => Seconds = v, nameof(SecondsText));
    }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (!SetProperty(ref _isRunning, value)) return;
            NotifyUiState();
        }
    }

    public bool IsPaused
    {
        get => _isPaused;
        private set
        {
            if (!SetProperty(ref _isPaused, value)) return;
            NotifyUiState();
        }
    }

    public bool IsFinished
    {
        get => _isFinished;
        private set
        {
            if (!SetProperty(ref _isFinished, value)) return;
            NotifyUiState();
        }
    }

    /// <summary>True when the timer is idle (not mid-run / not paused).</summary>
    public bool CanEditDuration => !IsRunning && !IsPaused;

    public bool CanPrimary =>
        IsPaused || (!IsRunning && DurationFromInputs() > TimeSpan.Zero) || IsFinished;

    public string PrimaryActionLabel =>
        IsPaused ? "Resume"
        : IsFinished ? "Start again"
        : IsRunning ? "Running…"
        : "Start";

    public string DisplayTime
    {
        get => _displayTime;
        private set => SetProperty(ref _displayTime, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public double Progress
    {
        get => _progress;
        private set => SetProperty(ref _progress, value);
    }

    public TimeSpan Remaining =>
        IsRunning && !IsPaused && _deadlineUtc is DateTime d
            ? TimeSpan.FromTicks(Math.Max(0, (d - DateTime.UtcNow).Ticks))
            : _remainingWhenPaused;

    private void SetUnit(ref int field, int value, int min, int max, string name, string textName, ref string text)
    {
        var v = Math.Clamp(value, min, max);
        if (!SetProperty(ref field, v, name)) return;
        text = v.ToString(CultureInfo.InvariantCulture);
        OnPropertyChanged(textName);
        if (CanEditDuration)
            RefreshDisplayFromInputs();
        RaiseCommands();
    }

    private void SetUnitText(ref string field, string? value, Action<int> apply, string name)
    {
        var s = value ?? string.Empty;
        if (!SetProperty(ref field, s, name)) return;
        if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n))
            apply(n);
        RaiseCommands();
    }

    private void NotifyUiState()
    {
        OnPropertyChanged(nameof(CanEditDuration));
        OnPropertyChanged(nameof(PrimaryActionLabel));
        OnPropertyChanged(nameof(CanPrimary));
        RaiseCommands();
    }

    private void PrimaryAction()
    {
        if (IsPaused)
        {
            Resume();
            return;
        }

        if (IsRunning)
            return;

        Start();
    }

    private void Start()
    {
        CommitTextFields();

        var duration = DurationFromInputs();
        if (duration <= TimeSpan.Zero)
        {
            StatusText = "Choose a duration greater than zero";
            return;
        }

        _totalDuration = duration;
        _remainingWhenPaused = duration;
        _deadlineUtc = DateTime.UtcNow + duration;
        IsFinished = false;
        IsPaused = false;
        IsRunning = true;
        StatusText = "Running";
        _ticker.Start();
        UpdateProgressAndDisplay();
    }

    private void Pause()
    {
        if (!IsRunning || IsPaused) return;

        _remainingWhenPaused = Remaining;
        _deadlineUtc = null;
        IsPaused = true;
        StatusText = "Paused";
        _ticker.Stop();
        UpdateProgressAndDisplay();
    }

    private void Resume()
    {
        if (!IsPaused) return;

        if (_remainingWhenPaused <= TimeSpan.Zero)
        {
            Complete();
            return;
        }

        _deadlineUtc = DateTime.UtcNow + _remainingWhenPaused;
        IsPaused = false;
        IsRunning = true;
        StatusText = "Running";
        _ticker.Start();
        UpdateProgressAndDisplay();
    }

    private void Reset()
    {
        _ticker.Stop();
        IsRunning = false;
        IsPaused = false;
        IsFinished = false;
        _deadlineUtc = null;
        _remainingWhenPaused = TimeSpan.Zero;
        Progress = 0;
        RefreshDisplayFromInputs();
        StatusText = "Set a duration and press Start";
    }

    private void SetPreset(object? parameter)
    {
        if (!CanEditDuration)
            return;

        var totalSeconds = parameter switch
        {
            int i => i,
            string s when int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) => n,
            _ => 0
        };
        if (totalSeconds <= 0) return;

        if (IsFinished)
            Reset();

        var ts = TimeSpan.FromSeconds(totalSeconds);
        Hours = (int)ts.TotalHours;
        Minutes = ts.Minutes;
        Seconds = ts.Seconds;
        StatusText = $"Preset · {Format(ts)}";
    }

    private void AdjustHours(object? p) => Hours += ParseDelta(p);
    private void AdjustMinutes(object? p) => Minutes += ParseDelta(p);
    private void AdjustSeconds(object? p) => Seconds += ParseDelta(p);

    private static int ParseDelta(object? param) =>
        param switch
        {
            int i => i,
            string s when int.TryParse(s, out var n) => n,
            _ => 0
        };

    private void OnTick(object? sender, EventArgs e)
    {
        if (!IsRunning || IsPaused || _deadlineUtc is null)
            return;

        var left = _deadlineUtc.Value - DateTime.UtcNow;
        if (left <= TimeSpan.Zero)
        {
            Complete();
            return;
        }

        _remainingWhenPaused = left;
        UpdateProgressAndDisplay();
    }

    private void Complete()
    {
        _ticker.Stop();
        _deadlineUtc = null;
        _remainingWhenPaused = TimeSpan.Zero;
        IsRunning = false;
        IsPaused = false;
        IsFinished = true;
        Progress = 1;
        DisplayTime = "00:00:00";
        StatusText = "Time’s up!";
        TimerCompleted?.Invoke(this, EventArgs.Empty);
    }

    private void RefreshDisplayFromInputs()
    {
        var d = DurationFromInputs();
        _totalDuration = d;
        _remainingWhenPaused = d;
        DisplayTime = Format(d);
        Progress = 0;
    }

    private void UpdateProgressAndDisplay()
    {
        var left = Remaining;
        DisplayTime = Format(left);
        if (_totalDuration.TotalMilliseconds <= 0)
        {
            Progress = 0;
            return;
        }

        var done = 1.0 - left.TotalMilliseconds / _totalDuration.TotalMilliseconds;
        Progress = Math.Clamp(done, 0, 1);
    }

    private void CommitTextFields()
    {
        if (int.TryParse(_hoursText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var h))
            Hours = h;
        if (int.TryParse(_minutesText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var m))
            Minutes = m;
        if (int.TryParse(_secondsText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var s))
            Seconds = s;
    }

    private TimeSpan DurationFromInputs() =>
        TimeSpan.FromHours(Hours) + TimeSpan.FromMinutes(Minutes) + TimeSpan.FromSeconds(Seconds);

    private static string Format(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        var totalHours = (int)t.TotalHours;
        return $"{totalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
    }

    private void RaiseCommands()
    {
        (PrimaryCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (PauseCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (ResetCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (SetPresetCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (AdjustHoursCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (AdjustMinutesCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (AdjustSecondsCommand as RelayCommand)?.RaiseCanExecuteChanged();
        CommandManager.InvalidateRequerySuggested();
    }

    public void Dispose()
    {
        _ticker.Stop();
        _ticker.Tick -= OnTick;
    }
}
