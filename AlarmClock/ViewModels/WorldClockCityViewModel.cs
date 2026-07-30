using AlarmClock.Models;
using AlarmClock.Services;

namespace AlarmClock.ViewModels;

public sealed class WorldClockCityViewModel : ViewModelBase
{
    private readonly TimeZoneCatalogService _catalog;
    private readonly Func<WorldClockPreferences> _prefs;
    private readonly WorldClockCity _model;

    private string _digitalTime = string.Empty;
    private string _dayOfWeek = string.Empty;
    private string _fullDate = string.Empty;
    private string _utcOffset = string.Empty;
    private string _abbreviation = string.Empty;
    private string _difference = string.Empty;
    private string _relativeDay = string.Empty;
    private string _dayPeriod = string.Empty;
    private string _businessHours = string.Empty;
    private string _sunMoon = "☀";
    private bool _isBusinessHours;
    private double _hourAngle;
    private double _minuteAngle;
    private double _secondAngle;
    private DateTime _cityLocal;
    private bool _isPinned;

    public WorldClockCityViewModel(
        WorldClockCity model,
        TimeZoneCatalogService catalog,
        Func<WorldClockPreferences> prefs)
    {
        _model = model;
        _catalog = catalog;
        _prefs = prefs;
        _isPinned = model.IsPinned;
    }

    public WorldClockCity Model => _model;
    public Guid Id => _model.Id;
    public string DisplayName => _model.DisplayName;
    public bool IsLocal => _model.IsLocal;
    public string TimeZoneId => _model.TimeZoneId;

    public bool IsPinned
    {
        get => _isPinned;
        set
        {
            if (!SetProperty(ref _isPinned, value)) return;
            _model.IsPinned = value;
            OnPropertyChanged(nameof(PinGlyph));
            OnPropertyChanged(nameof(PinToolTip));
        }
    }

    public string PinGlyph => IsPinned ? "📌" : "📍";
    public string PinToolTip => IsPinned ? "Unpin" : "Pin to top";

    public string DigitalTime { get => _digitalTime; private set => SetProperty(ref _digitalTime, value); }
    public string DayOfWeek { get => _dayOfWeek; private set => SetProperty(ref _dayOfWeek, value); }
    public string FullDate { get => _fullDate; private set => SetProperty(ref _fullDate, value); }
    public string UtcOffset { get => _utcOffset; private set => SetProperty(ref _utcOffset, value); }
    public string Abbreviation { get => _abbreviation; private set => SetProperty(ref _abbreviation, value); }
    public string Difference { get => _difference; private set => SetProperty(ref _difference, value); }
    public string RelativeDay { get => _relativeDay; private set => SetProperty(ref _relativeDay, value); }
    public string DayPeriod { get => _dayPeriod; private set => SetProperty(ref _dayPeriod, value); }
    public string BusinessHoursText { get => _businessHours; private set => SetProperty(ref _businessHours, value); }
    public string SunMoonIcon { get => _sunMoon; private set => SetProperty(ref _sunMoon, value); }
    public bool IsBusinessHours { get => _isBusinessHours; private set => SetProperty(ref _isBusinessHours, value); }
    public double HourAngle { get => _hourAngle; private set => SetProperty(ref _hourAngle, value); }
    public double MinuteAngle { get => _minuteAngle; private set => SetProperty(ref _minuteAngle, value); }
    public double SecondAngle { get => _secondAngle; private set => SetProperty(ref _secondAngle, value); }
    public DateTime CityLocalTime => _cityLocal;

    public void Refresh(DateTime utcNow, TimeZoneInfo localTz)
    {
        var tz = _catalog.ResolveTimeZone(_model);
        var cityLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), tz);
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), localTz);
        _cityLocal = cityLocal;

        var prefs = _prefs();
        var timeFormat = prefs.Use24HourFormat
            ? (prefs.ShowSeconds ? "HH:mm:ss" : "HH:mm")
            : (prefs.ShowSeconds ? "h:mm:ss tt" : "h:mm tt");

        DigitalTime = cityLocal.ToString(timeFormat);
        DayOfWeek = cityLocal.ToString("dddd");
        FullDate = cityLocal.ToString("MMMM d, yyyy");
        UtcOffset = TimeZoneCatalogService.FormatOffset(tz, utcNow);
        Abbreviation = TimeZoneCatalogService.Abbreviation(tz, utcNow);
        Difference = TimeZoneCatalogService.FormatDifference(tz.GetUtcOffset(utcNow), localTz.GetUtcOffset(utcNow));
        RelativeDay = TimeZoneCatalogService.RelativeDayLabel(localNow, cityLocal);
        DayPeriod = TimeZoneCatalogService.DayPeriod(cityLocal.Hour);
        IsBusinessHours = TimeZoneCatalogService.IsBusinessHours(cityLocal.Hour);
        BusinessHoursText = IsBusinessHours ? "Business Hours" : "Outside Business Hours";
        SunMoonIcon = cityLocal.Hour is >= 6 and < 18 ? "☀" : "☾";

        // Analog hands (degrees from 12 o'clock)
        var h = cityLocal.Hour % 12;
        var m = cityLocal.Minute;
        var s = cityLocal.Second;
        HourAngle = h * 30.0 + m * 0.5;
        MinuteAngle = m * 6.0 + s * 0.1;
        SecondAngle = s * 6.0;

        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(CityLocalTime));
    }
}
