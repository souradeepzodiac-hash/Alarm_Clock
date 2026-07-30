using System.Collections.ObjectModel;
using System.Windows.Input;
using AlarmClock.Models;
using AlarmClock.Services;

namespace AlarmClock.ViewModels;

public sealed class WorldClockViewModel : ViewModelBase
{
    private readonly TimeZoneCatalogService _catalog = new();
    private readonly Action _persist;
    private readonly Action<string> _status;
    private WorldClockPreferences _prefs;
    private string _searchText = string.Empty;
    private WorldClockCityViewModel? _selectedCity;
    private bool _use24Hour;
    private bool _showSeconds = true;
    private bool _showAnalog = true;
    private bool _showUtc = true;
    private string _sortMode = "Manual";

    public WorldClockViewModel(WorldClockPreferences prefs, Action persist, Action<string> status)
    {
        _prefs = prefs;
        _persist = persist;
        _status = status;

        Cities = new ObservableCollection<WorldClockCityViewModel>();
        SearchResults = new ObservableCollection<TimeZoneCatalogService.ZoneSearchResult>();

        AddCityCommand = new RelayCommand(AddFromSearch, _ => SelectedSearchResult is not null);
        RemoveCityCommand = new RelayCommand(RemoveCity, p => p is WorldClockCityViewModel c && !c.IsLocal);
        TogglePinCommand = new RelayCommand(TogglePin);
        MoveUpCommand = new RelayCommand(MoveUp, CanMoveUp);
        MoveDownCommand = new RelayCommand(MoveDown, CanMoveDown);
        CreateAlarmCommand = new RelayCommand(CreateAlarm, p => p is WorldClockCityViewModel);
        EditAlarmsCommand = new RelayCommand(EditAlarms);
        ClearSearchCommand = new RelayCommand(() => SearchText = string.Empty);
        ResetDefaultsCommand = new RelayCommand(ResetDefaults);

        LoadFromPreferences(prefs);
    }

    public ObservableCollection<WorldClockCityViewModel> Cities { get; }
    public ObservableCollection<TimeZoneCatalogService.ZoneSearchResult> SearchResults { get; }

    public ICommand AddCityCommand { get; }
    public ICommand RemoveCityCommand { get; }
    public ICommand TogglePinCommand { get; }
    public ICommand MoveUpCommand { get; }
    public ICommand MoveDownCommand { get; }
    public ICommand CreateAlarmCommand { get; }
    public ICommand EditAlarmsCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand ResetDefaultsCommand { get; }

    public event EventHandler<WorldClockCityViewModel>? RequestCreateAlarm;
    public event EventHandler? RequestEditAlarms;

    public WorldClockCityViewModel? SelectedCity
    {
        get => _selectedCity;
        set
        {
            if (SetProperty(ref _selectedCity, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    private TimeZoneCatalogService.ZoneSearchResult? _selectedSearchResult;
    public TimeZoneCatalogService.ZoneSearchResult? SelectedSearchResult
    {
        get => _selectedSearchResult;
        set
        {
            if (SetProperty(ref _selectedSearchResult, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (!SetProperty(ref _searchText, value))
                return;
            RefreshSearch();
        }
    }

    public bool Use24HourFormat
    {
        get => _use24Hour;
        set
        {
            if (!SetProperty(ref _use24Hour, value)) return;
            _prefs.Use24HourFormat = value;
            PersistCities();
            Tick();
        }
    }

    public bool ShowSeconds
    {
        get => _showSeconds;
        set
        {
            if (!SetProperty(ref _showSeconds, value)) return;
            _prefs.ShowSeconds = value;
            PersistCities();
            Tick();
        }
    }

    public bool ShowAnalogClocks
    {
        get => _showAnalog;
        set
        {
            if (!SetProperty(ref _showAnalog, value)) return;
            _prefs.ShowAnalogClocks = value;
            PersistCities();
            OnPropertyChanged(nameof(ShowAnalogClocks));
        }
    }

    public bool ShowUtcOffsets
    {
        get => _showUtc;
        set
        {
            if (!SetProperty(ref _showUtc, value)) return;
            _prefs.ShowUtcOffsets = value;
            PersistCities();
        }
    }

    public bool IsManualSort => string.Equals(_sortMode, "Manual", StringComparison.OrdinalIgnoreCase);
    public bool IsAlphabeticalSort => string.Equals(_sortMode, "Alphabetical", StringComparison.OrdinalIgnoreCase);

    public string SortMode
    {
        get => _sortMode;
        set
        {
            if (!SetProperty(ref _sortMode, value)) return;
            _prefs.SortMode = value;
            OnPropertyChanged(nameof(IsManualSort));
            OnPropertyChanged(nameof(IsAlphabeticalSort));
            ApplySort();
            PersistCities();
        }
    }

    public WorldClockPreferences Preferences => _prefs;

    public void LoadFromPreferences(WorldClockPreferences prefs)
    {
        _prefs = prefs ?? new WorldClockPreferences();
        if (_prefs.Cities.Count == 0)
            _prefs.Cities = TimeZoneCatalogService.CreateDefaultCityList();

        _use24Hour = _prefs.Use24HourFormat;
        _showSeconds = _prefs.ShowSeconds;
        _showAnalog = _prefs.ShowAnalogClocks;
        _showUtc = _prefs.ShowUtcOffsets;
        _sortMode = string.IsNullOrWhiteSpace(_prefs.SortMode) ? "Manual" : _prefs.SortMode;

        OnPropertyChanged(nameof(Use24HourFormat));
        OnPropertyChanged(nameof(ShowSeconds));
        OnPropertyChanged(nameof(ShowAnalogClocks));
        OnPropertyChanged(nameof(ShowUtcOffsets));
        OnPropertyChanged(nameof(SortMode));
        OnPropertyChanged(nameof(IsManualSort));
        OnPropertyChanged(nameof(IsAlphabeticalSort));

        RebuildCityViewModels();
        Tick();
    }

    public void Tick()
    {
        var utc = DateTime.UtcNow;
        var local = TimeZoneInfo.Local;
        foreach (var c in Cities)
            c.Refresh(utc, local);
    }

    public void Reorder(int fromIndex, int toIndex)
    {
        if (fromIndex < 0 || toIndex < 0 || fromIndex >= Cities.Count || toIndex >= Cities.Count)
            return;
        if (fromIndex == toIndex) return;

        Cities.Move(fromIndex, toIndex);
        for (var i = 0; i < Cities.Count; i++)
            Cities[i].Model.SortOrder = i;

        _sortMode = "Manual";
        _prefs.SortMode = "Manual";
        OnPropertyChanged(nameof(SortMode));
        OnPropertyChanged(nameof(IsManualSort));
        OnPropertyChanged(nameof(IsAlphabeticalSort));
        PersistCities();
        _status("City order saved.");
    }

    private void RebuildCityViewModels()
    {
        Cities.Clear();
        IEnumerable<WorldClockCity> ordered = _prefs.Cities;
        if (IsAlphabeticalSort)
        {
            ordered = _prefs.Cities
                .OrderByDescending(c => c.IsPinned)
                .ThenBy(c => c.DisplayName, StringComparer.OrdinalIgnoreCase);
        }
        else
        {
            ordered = _prefs.Cities
                .OrderByDescending(c => c.IsPinned)
                .ThenBy(c => c.SortOrder)
                .ThenBy(c => c.DisplayName, StringComparer.OrdinalIgnoreCase);
        }

        foreach (var city in ordered)
            Cities.Add(new WorldClockCityViewModel(city, _catalog, () => _prefs));
    }

    private void ApplySort()
    {
        var snapshot = Cities.Select(c => c.Model.Clone()).ToList();
        _prefs.Cities = snapshot;
        RebuildCityViewModels();
        Tick();
    }

    private void RefreshSearch()
    {
        SearchResults.Clear();
        SelectedSearchResult = null;
        foreach (var r in _catalog.Search(_searchText))
            SearchResults.Add(r);
    }

    private void AddFromSearch(object? _)
    {
        if (SelectedSearchResult is null) return;

        var exists = Cities.Any(c =>
            !c.IsLocal &&
            c.TimeZoneId.Equals(SelectedSearchResult.TimeZoneId, StringComparison.OrdinalIgnoreCase) &&
            c.DisplayName.Equals(SelectedSearchResult.DisplayName, StringComparison.OrdinalIgnoreCase));

        if (exists)
        {
            _status($"\"{SelectedSearchResult.DisplayName}\" is already in your list.");
            return;
        }

        var city = new WorldClockCity
        {
            DisplayName = SelectedSearchResult.DisplayName,
            TimeZoneId = SelectedSearchResult.TimeZoneId,
            IsLocal = false,
            IsPinned = false,
            SortOrder = Cities.Count
        };

        Cities.Add(new WorldClockCityViewModel(city, _catalog, () => _prefs));
        PersistCities();
        Tick();
        SearchText = string.Empty;
        SelectedCity = Cities.LastOrDefault();
        _status($"Showing time for {city.DisplayName}.");
    }

    private void RemoveCity(object? parameter)
    {
        var target = parameter as WorldClockCityViewModel ?? SelectedCity;
        if (target is null || target.IsLocal) return;

        Cities.Remove(target);
        if (ReferenceEquals(SelectedCity, target))
            SelectedCity = null;

        PersistCities();
        _status($"Removed {target.DisplayName}.");
    }

    private void TogglePin(object? parameter)
    {
        if (parameter is not WorldClockCityViewModel vm) return;
        vm.IsPinned = !vm.IsPinned;
        ApplySort();
        PersistCities();
        _status(vm.IsPinned ? $"Pinned {vm.DisplayName}." : $"Unpinned {vm.DisplayName}.");
    }

    private bool CanMoveUp(object? p)
    {
        if (!IsManualSort) return false;
        var vm = p as WorldClockCityViewModel ?? SelectedCity;
        return vm is not null && Cities.IndexOf(vm) > 0;
    }

    private bool CanMoveDown(object? p)
    {
        if (!IsManualSort) return false;
        var vm = p as WorldClockCityViewModel ?? SelectedCity;
        if (vm is null) return false;
        var i = Cities.IndexOf(vm);
        return i >= 0 && i < Cities.Count - 1;
    }

    private void MoveUp(object? p)
    {
        var vm = p as WorldClockCityViewModel ?? SelectedCity;
        if (vm is null) return;
        var i = Cities.IndexOf(vm);
        if (i > 0) Reorder(i, i - 1);
    }

    private void MoveDown(object? p)
    {
        var vm = p as WorldClockCityViewModel ?? SelectedCity;
        if (vm is null) return;
        var i = Cities.IndexOf(vm);
        if (i >= 0 && i < Cities.Count - 1) Reorder(i, i + 1);
    }

    private void CreateAlarm(object? p)
    {
        if (p is WorldClockCityViewModel vm)
            RequestCreateAlarm?.Invoke(this, vm);
    }

    private void EditAlarms(object? _) => RequestEditAlarms?.Invoke(this, EventArgs.Empty);

    private void ResetDefaults()
    {
        _prefs.Cities = TimeZoneCatalogService.CreateDefaultCityList();
        RebuildCityViewModels();
        PersistCities();
        Tick();
        _status("World Clock reset to default cities.");
    }

    public void PersistCities()
    {
        for (var i = 0; i < Cities.Count; i++)
            Cities[i].Model.SortOrder = i;

        _prefs.Cities = Cities.Select(c => c.Model.Clone()).ToList();
        _prefs.Use24HourFormat = Use24HourFormat;
        _prefs.ShowSeconds = ShowSeconds;
        _prefs.ShowAnalogClocks = ShowAnalogClocks;
        _prefs.ShowUtcOffsets = ShowUtcOffsets;
        _prefs.SortMode = SortMode;
        _persist();
    }
}
