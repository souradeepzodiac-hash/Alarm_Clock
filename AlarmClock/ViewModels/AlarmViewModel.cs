using AlarmClock.Models;

namespace AlarmClock.ViewModels;

public sealed class AlarmViewModel : ViewModelBase
{
    private readonly AlarmItem _model;

    public AlarmViewModel(AlarmItem model)
    {
        _model = model;
    }

    public AlarmItem Model => _model;

    public Guid Id => _model.Id;

    public string Label
    {
        get => _model.Label;
        set
        {
            if (_model.Label == value) return;
            _model.Label = value;
            OnPropertyChanged();
        }
    }

    public string TimeDisplay => _model.GetTimeDisplay();

    public string RepeatDescription => _model.GetRepeatDescription();

    public bool IsEnabled
    {
        get => _model.IsEnabled;
        set
        {
            if (_model.IsEnabled == value) return;
            _model.IsEnabled = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(NextTriggerText));
            EnabledChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public string StatusText => IsEnabled ? "On" : "Off";

    public string NextTriggerText
    {
        get
        {
            if (!IsEnabled)
                return "Disabled";

            if (_model.SnoozeUntil.HasValue && _model.SnoozeUntil > DateTime.Now)
                return "Snoozed until " + _model.SnoozeUntil.Value.ToString("h:mm tt");

            var next = _model.GetNextTrigger(DateTime.Now);
            if (next is null)
                return "No upcoming time";

            var n = next.Value;
            if (n.Date == DateTime.Today)
                return "Today · " + n.ToString("h:mm tt");
            if (n.Date == DateTime.Today.AddDays(1))
                return "Tomorrow · " + n.ToString("h:mm tt");
            return n.ToString("ddd · h:mm tt");
        }
    }

    public string SoundDescription =>
        _model.UsesCustomSound
            ? "Custom music"
            : BuiltInSoundCatalog.GetDisplayName(
                BuiltInSoundCatalog.Normalize(_model.BuiltInSound));

    public string VolumePercent => $"{(int)(_model.Volume * 100)}%";

    public string OriginDescription =>
        string.IsNullOrWhiteSpace(_model.WorldClockCityName)
            ? string.Empty
            : "From " + _model.WorldClockCityName;

    public bool HasWorldClockOrigin => !string.IsNullOrWhiteSpace(_model.WorldClockCityName);

    public event EventHandler? EnabledChanged;

    public void Refresh()
    {
        OnPropertyChanged(nameof(Label));
        OnPropertyChanged(nameof(TimeDisplay));
        OnPropertyChanged(nameof(RepeatDescription));
        OnPropertyChanged(nameof(IsEnabled));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(NextTriggerText));
        OnPropertyChanged(nameof(SoundDescription));
        OnPropertyChanged(nameof(VolumePercent));
        OnPropertyChanged(nameof(OriginDescription));
        OnPropertyChanged(nameof(HasWorldClockOrigin));
    }
}
