using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Threading;

namespace AlarmClock.ViewModels;

public sealed class LapItem
{
    public int Number { get; init; }
    public string LapTime { get; init; } = "00:00.00";
    public string TotalTime { get; init; } = "00:00.00";
}

/// <summary>
/// High-resolution stopwatch with lap list. UI ticks via DispatcherTimer.
/// </summary>
public sealed class StopwatchViewModel : ViewModelBase, IDisposable
{
    private readonly Stopwatch _watch = new();
    private readonly DispatcherTimer _ticker;
    private readonly List<TimeSpan> _lapMarks = new();
    private bool _isRunning;
    private bool _isPaused;
    private string _displayTime = "00:00.00";
    private string _statusText = "Ready — press Start";
    private string _currentLapHint = "Lap —";

    public StopwatchViewModel()
    {
        _ticker = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        _ticker.Tick += OnTick;

        Laps = new ObservableCollection<LapItem>();

        StartCommand = new RelayCommand(Start, () => !IsRunning || IsPaused);
        PauseCommand = new RelayCommand(Pause, () => IsRunning && !IsPaused);
        ResumeCommand = new RelayCommand(Resume, () => IsPaused);
        ResetCommand = new RelayCommand(Reset, () => IsRunning || IsPaused || Laps.Count > 0 || _watch.ElapsedTicks > 0);
        LapCommand = new RelayCommand(Lap, () => IsRunning && !IsPaused);
    }

    public ObservableCollection<LapItem> Laps { get; }

    public ICommand StartCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand ResumeCommand { get; }
    public ICommand ResetCommand { get; }
    public ICommand LapCommand { get; }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (!SetProperty(ref _isRunning, value)) return;
            OnPropertyChanged(nameof(ShowStart));
            OnPropertyChanged(nameof(ShowPause));
            OnPropertyChanged(nameof(ShowResume));
            OnPropertyChanged(nameof(PrimaryActionLabel));
            RaiseCommands();
        }
    }

    public bool IsPaused
    {
        get => _isPaused;
        private set
        {
            if (!SetProperty(ref _isPaused, value)) return;
            OnPropertyChanged(nameof(ShowStart));
            OnPropertyChanged(nameof(ShowPause));
            OnPropertyChanged(nameof(ShowResume));
            OnPropertyChanged(nameof(PrimaryActionLabel));
            RaiseCommands();
        }
    }

    public bool ShowStart => !IsRunning && !IsPaused;
    public bool ShowPause => IsRunning && !IsPaused;
    public bool ShowResume => IsPaused;
    public string PrimaryActionLabel => IsPaused ? "Resume" : IsRunning ? "Running…" : "Start";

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

    public string CurrentLapHint
    {
        get => _currentLapHint;
        private set => SetProperty(ref _currentLapHint, value);
    }

    public string LapCountText =>
        Laps.Count == 0 ? "No laps yet" : $"{Laps.Count} lap{(Laps.Count == 1 ? "" : "s")}";

    public bool HasLaps => Laps.Count > 0;


    private void Start()
    {
        if (IsPaused)
        {
            Resume();
            return;
        }

        if (!_watch.IsRunning && _watch.ElapsedTicks == 0)
            _watch.Reset();

        _watch.Start();
        IsRunning = true;
        IsPaused = false;
        StatusText = "Stopwatch running…";
        _ticker.Start();
        UpdateDisplay();
        RaiseCommands();
    }

    private void Pause()
    {
        if (!IsRunning || IsPaused) return;
        _watch.Stop();
        IsPaused = true;
        StatusText = "Paused";
        _ticker.Stop();
        UpdateDisplay();
        RaiseCommands();
    }

    private void Resume()
    {
        if (!IsPaused) return;
        _watch.Start();
        IsPaused = false;
        IsRunning = true;
        StatusText = "Stopwatch running…";
        _ticker.Start();
        UpdateDisplay();
        RaiseCommands();
    }

    private void Reset()
    {
        _ticker.Stop();
        _watch.Reset();
        _lapMarks.Clear();
        Laps.Clear();
        IsRunning = false;
        IsPaused = false;
        DisplayTime = "00:00.00";
        CurrentLapHint = "Lap —";
        StatusText = "Ready — press Start";
        OnPropertyChanged(nameof(LapCountText));
        OnPropertyChanged(nameof(HasLaps));
        RaiseCommands();
    }

    private void Lap()
    {
        if (!IsRunning || IsPaused) return;

        var total = _watch.Elapsed;
        var previous = _lapMarks.Count == 0 ? TimeSpan.Zero : _lapMarks[^1];
        var lapSpan = total - previous;
        _lapMarks.Add(total);

        var item = new LapItem
        {
            Number = _lapMarks.Count,
            LapTime = Format(lapSpan),
            TotalTime = Format(total)
        };

        // Newest lap on top
        Laps.Insert(0, item);
        OnPropertyChanged(nameof(LapCountText));
        OnPropertyChanged(nameof(HasLaps));
        UpdateDisplay();
        RaiseCommands();
    }

    private void OnTick(object? sender, EventArgs e) => UpdateDisplay();

    private void UpdateDisplay()
    {
        var total = _watch.Elapsed;
        DisplayTime = Format(total);

        var previous = _lapMarks.Count == 0 ? TimeSpan.Zero : _lapMarks[^1];
        CurrentLapHint = "Lap " + Format(total - previous);
    }

    private static string Format(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        // hh:mm:ss.ff when >= 1 hour, else mm:ss.ff
        if (t.TotalHours >= 1)
            return $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}.{t.Milliseconds / 10:00}";
        return $"{(int)t.TotalMinutes:00}:{t.Seconds:00}.{t.Milliseconds / 10:00}";
    }

    private void RaiseCommands()
    {
        (StartCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (PauseCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (ResumeCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (ResetCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (LapCommand as RelayCommand)?.RaiseCanExecuteChanged();
        CommandManager.InvalidateRequerySuggested();
    }

    public void Dispose()
    {
        _ticker.Stop();
        _ticker.Tick -= OnTick;
        _watch.Stop();
    }
}
