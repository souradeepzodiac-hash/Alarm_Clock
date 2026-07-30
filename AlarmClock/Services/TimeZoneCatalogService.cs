using System.Collections.ObjectModel;
using AlarmClock.Models;

namespace AlarmClock.Services;

/// <summary>
/// Resolves cities / IANA / Windows time zone ids via <see cref="TimeZoneInfo"/> (DST-aware).
/// </summary>
public sealed class TimeZoneCatalogService
{
    public sealed record CityTemplate(string DisplayName, string TimeZoneId, bool IsLocal = false);

    public sealed record ZoneSearchResult(string DisplayName, string TimeZoneId, string Detail);

    /// <summary>Country search hit (primary capital / official zone for that country).</summary>
    public sealed record CountrySearchResult(
        string Country,
        string CapitalOrCity,
        string TimeZoneId,
        string Detail);

    /// <summary>Default world-clock set required by the product.</summary>
    public static IReadOnlyList<CityTemplate> DefaultCities { get; } = new[]
    {
        new CityTemplate("Local Time", string.Empty, IsLocal: true),
        new CityTemplate("New York", "Eastern Standard Time"),
        new CityTemplate("London", "GMT Standard Time"),
        new CityTemplate("Paris", "Romance Standard Time"),
        new CityTemplate("Dubai", "Arabian Standard Time"),
        new CityTemplate("Kolkata", "India Standard Time"),
        new CityTemplate("Singapore", "Singapore Standard Time"),
        new CityTemplate("Tokyo", "Tokyo Standard Time"),
        new CityTemplate("Sydney", "AUS Eastern Standard Time"),
        new CityTemplate("Melbourne", "AUS Eastern Standard Time")
    };

    /// <summary>Country → Windows time zone (capital / primary zone). Search by country name.</summary>
    private static readonly (string Country, string Capital, string WindowsId)[] Countries =
    {
        ("India", "New Delhi", "India Standard Time"),
        ("United States", "Washington DC (Eastern)", "Eastern Standard Time"),
        ("United Kingdom", "London", "GMT Standard Time"),
        ("France", "Paris", "Romance Standard Time"),
        ("Germany", "Berlin", "W. Europe Standard Time"),
        ("Italy", "Rome", "W. Europe Standard Time"),
        ("Spain", "Madrid", "Romance Standard Time"),
        ("Portugal", "Lisbon", "GMT Standard Time"),
        ("Ireland", "Dublin", "GMT Standard Time"),
        ("Netherlands", "Amsterdam", "W. Europe Standard Time"),
        ("Belgium", "Brussels", "Romance Standard Time"),
        ("Switzerland", "Zurich", "W. Europe Standard Time"),
        ("Austria", "Vienna", "W. Europe Standard Time"),
        ("Sweden", "Stockholm", "W. Europe Standard Time"),
        ("Norway", "Oslo", "W. Europe Standard Time"),
        ("Denmark", "Copenhagen", "Romance Standard Time"),
        ("Finland", "Helsinki", "FLE Standard Time"),
        ("Poland", "Warsaw", "Central European Standard Time"),
        ("Czech Republic", "Prague", "Central Europe Standard Time"),
        ("Greece", "Athens", "GTB Standard Time"),
        ("Turkey", "Istanbul", "Turkey Standard Time"),
        ("Russia", "Moscow", "Russian Standard Time"),
        ("Ukraine", "Kyiv", "FLE Standard Time"),
        ("United Arab Emirates", "Dubai", "Arabian Standard Time"),
        ("Saudi Arabia", "Riyadh", "Arabian Standard Time"),
        ("Qatar", "Doha", "Arabian Standard Time"),
        ("Israel", "Jerusalem", "Israel Standard Time"),
        ("Egypt", "Cairo", "Egypt Standard Time"),
        ("South Africa", "Johannesburg", "South Africa Standard Time"),
        ("Nigeria", "Lagos", "W. Central Africa Standard Time"),
        ("Kenya", "Nairobi", "E. Africa Standard Time"),
        ("Morocco", "Casablanca", "Morocco Standard Time"),
        ("China", "Beijing", "China Standard Time"),
        ("Japan", "Tokyo", "Tokyo Standard Time"),
        ("South Korea", "Seoul", "Korea Standard Time"),
        ("North Korea", "Pyongyang", "Korea Standard Time"),
        ("Singapore", "Singapore", "Singapore Standard Time"),
        ("Malaysia", "Kuala Lumpur", "Singapore Standard Time"),
        ("Indonesia", "Jakarta", "SE Asia Standard Time"),
        ("Thailand", "Bangkok", "SE Asia Standard Time"),
        ("Vietnam", "Hanoi", "SE Asia Standard Time"),
        ("Philippines", "Manila", "Singapore Standard Time"),
        ("Hong Kong", "Hong Kong", "China Standard Time"),
        ("Taiwan", "Taipei", "Taipei Standard Time"),
        ("Pakistan", "Islamabad", "Pakistan Standard Time"),
        ("Bangladesh", "Dhaka", "Bangladesh Standard Time"),
        ("Sri Lanka", "Colombo", "Sri Lanka Standard Time"),
        ("Nepal", "Kathmandu", "Nepal Standard Time"),
        ("Australia", "Sydney", "AUS Eastern Standard Time"),
        ("New Zealand", "Auckland", "New Zealand Standard Time"),
        ("Canada", "Toronto (Eastern)", "Eastern Standard Time"),
        ("Mexico", "Mexico City", "Central Standard Time (Mexico)"),
        ("Brazil", "São Paulo", "E. South America Standard Time"),
        ("Argentina", "Buenos Aires", "Argentina Standard Time"),
        ("Chile", "Santiago", "Pacific SA Standard Time"),
        ("Colombia", "Bogotá", "SA Pacific Standard Time"),
        ("Peru", "Lima", "SA Pacific Standard Time"),
        ("Iran", "Tehran", "Iran Standard Time"),
        ("Iraq", "Baghdad", "Arabic Standard Time"),
        ("Afghanistan", "Kabul", "Afghanistan Standard Time"),
        ("Iceland", "Reykjavik", "Greenwich Standard Time"),
        ("Hungary", "Budapest", "Central Europe Standard Time"),
        ("Romania", "Bucharest", "GTB Standard Time"),
        ("Bulgaria", "Sofia", "FLE Standard Time"),
        ("Serbia", "Belgrade", "Central Europe Standard Time"),
        ("Croatia", "Zagreb", "Central Europe Standard Time"),
        ("Slovakia", "Bratislava", "Central Europe Standard Time"),
        ("Slovenia", "Ljubljana", "Central Europe Standard Time"),
        ("Estonia", "Tallinn", "FLE Standard Time"),
        ("Latvia", "Riga", "FLE Standard Time"),
        ("Lithuania", "Vilnius", "FLE Standard Time"),
        ("Kazakhstan", "Almaty", "Central Asia Standard Time"),
        ("Uzbekistan", "Tashkent", "West Asia Standard Time"),
        ("Mongolia", "Ulaanbaatar", "Ulaanbaatar Standard Time"),
        ("Myanmar", "Yangon", "Myanmar Standard Time"),
        ("Cambodia", "Phnom Penh", "SE Asia Standard Time"),
        ("Laos", "Vientiane", "SE Asia Standard Time"),
        ("Fiji", "Suva", "Fiji Standard Time"),
        ("Papua New Guinea", "Port Moresby", "West Pacific Standard Time"),
        ("Ethiopia", "Addis Ababa", "E. Africa Standard Time"),
        ("Ghana", "Accra", "Greenwich Standard Time"),
        ("Tanzania", "Dar es Salaam", "E. Africa Standard Time"),
        ("Uganda", "Kampala", "E. Africa Standard Time"),
        ("Algeria", "Algiers", "W. Central Africa Standard Time"),
        ("Tunisia", "Tunis", "W. Central Africa Standard Time"),
        ("Jordan", "Amman", "Jordan Standard Time"),
        ("Lebanon", "Beirut", "Middle East Standard Time"),
        ("Kuwait", "Kuwait City", "Arab Standard Time"),
        ("Bahrain", "Manama", "Arab Standard Time"),
        ("Oman", "Muscat", "Arabian Standard Time"),
        ("Yemen", "Sana'a", "Arab Standard Time"),
        ("Cyprus", "Nicosia", "GTB Standard Time"),
        ("Malta", "Valletta", "W. Europe Standard Time"),
        ("Luxembourg", "Luxembourg", "W. Europe Standard Time"),
        ("Monaco", "Monaco", "W. Europe Standard Time"),
        ("Vatican City", "Vatican City", "W. Europe Standard Time"),
        ("Cuba", "Havana", "Cuba Standard Time"),
        ("Jamaica", "Kingston", "SA Pacific Standard Time"),
        ("Bahamas", "Nassau", "Eastern Standard Time"),
        ("Trinidad and Tobago", "Port of Spain", "SA Western Standard Time"),
        ("Venezuela", "Caracas", "Venezuela Standard Time"),
        ("Ecuador", "Quito", "SA Pacific Standard Time"),
        ("Bolivia", "La Paz", "SA Western Standard Time"),
        ("Paraguay", "Asunción", "Paraguay Standard Time"),
        ("Uruguay", "Montevideo", "Montevideo Standard Time"),
        ("Panama", "Panama City", "SA Pacific Standard Time"),
        ("Costa Rica", "San José", "Central America Standard Time"),
        ("Guatemala", "Guatemala City", "Central America Standard Time"),
        ("Honduras", "Tegucigalpa", "Central America Standard Time"),
        ("El Salvador", "San Salvador", "Central America Standard Time"),
        ("Nicaragua", "Managua", "Central America Standard Time"),
        ("Belize", "Belmopan", "Central America Standard Time"),
        ("Dominican Republic", "Santo Domingo", "SA Western Standard Time"),
        ("Haiti", "Port-au-Prince", "SA Western Standard Time"),
        ("Puerto Rico", "San Juan", "SA Western Standard Time"),
        ("Greenland", "Nuuk", "Greenland Standard Time"),
        ("Alaska (US)", "Anchorage", "Alaskan Standard Time"),
        ("Hawaii (US)", "Honolulu", "Hawaiian Standard Time"),
        ("Scotland (UK)", "Edinburgh", "GMT Standard Time"),
        ("Wales (UK)", "Cardiff", "GMT Standard Time"),
        ("Northern Ireland (UK)", "Belfast", "GMT Standard Time"),
        ("South Sudan", "Juba", "E. Africa Standard Time"),
        ("Sudan", "Khartoum", "E. Africa Standard Time"),
        ("Zimbabwe", "Harare", "South Africa Standard Time"),
        ("Zambia", "Lusaka", "South Africa Standard Time"),
        ("Botswana", "Gaborone", "South Africa Standard Time"),
        ("Namibia", "Windhoek", "Namibia Standard Time"),
        ("Angola", "Luanda", "W. Central Africa Standard Time"),
        ("Mozambique", "Maputo", "South Africa Standard Time"),
        ("Madagascar", "Antananarivo", "E. Africa Standard Time"),
        ("Mauritius", "Port Louis", "Mauritius Standard Time"),
        ("Seychelles", "Victoria", "Mauritius Standard Time"),
        ("Maldives", "Malé", "West Asia Standard Time"),
        ("Bhutan", "Thimphu", "Bangladesh Standard Time"),
        ("Brunei", "Bandar Seri Begawan", "Singapore Standard Time"),
        ("Macau", "Macau", "China Standard Time")
    };

    private static readonly (string Name, string WindowsId)[] WellKnownCities =
    {
        ("New York", "Eastern Standard Time"),
        ("Los Angeles", "Pacific Standard Time"),
        ("Chicago", "Central Standard Time"),
        ("Denver", "Mountain Standard Time"),
        ("Toronto", "Eastern Standard Time"),
        ("Vancouver", "Pacific Standard Time"),
        ("Mexico City", "Central Standard Time (Mexico)"),
        ("São Paulo", "E. South America Standard Time"),
        ("Buenos Aires", "Argentina Standard Time"),
        ("London", "GMT Standard Time"),
        ("Paris", "Romance Standard Time"),
        ("Berlin", "W. Europe Standard Time"),
        ("Madrid", "Romance Standard Time"),
        ("Rome", "W. Europe Standard Time"),
        ("Amsterdam", "W. Europe Standard Time"),
        ("Moscow", "Russian Standard Time"),
        ("Istanbul", "Turkey Standard Time"),
        ("Cairo", "Egypt Standard Time"),
        ("Johannesburg", "South Africa Standard Time"),
        ("Dubai", "Arabian Standard Time"),
        ("Riyadh", "Arabian Standard Time"),
        ("Tehran", "Iran Standard Time"),
        ("Mumbai", "India Standard Time"),
        ("Kolkata", "India Standard Time"),
        ("Delhi", "India Standard Time"),
        ("Bangalore", "India Standard Time"),
        ("Chennai", "India Standard Time"),
        ("Hyderabad", "India Standard Time"),
        ("Karachi", "Pakistan Standard Time"),
        ("Dhaka", "Bangladesh Standard Time"),
        ("Bangkok", "SE Asia Standard Time"),
        ("Jakarta", "SE Asia Standard Time"),
        ("Singapore", "Singapore Standard Time"),
        ("Kuala Lumpur", "Singapore Standard Time"),
        ("Hong Kong", "China Standard Time"),
        ("Shanghai", "China Standard Time"),
        ("Beijing", "China Standard Time"),
        ("Taipei", "Taipei Standard Time"),
        ("Seoul", "Korea Standard Time"),
        ("Tokyo", "Tokyo Standard Time"),
        ("Osaka", "Tokyo Standard Time"),
        ("Sydney", "AUS Eastern Standard Time"),
        ("Melbourne", "AUS Eastern Standard Time"),
        ("Brisbane", "E. Australia Standard Time"),
        ("Perth", "W. Australia Standard Time"),
        ("Auckland", "New Zealand Standard Time"),
        ("Honolulu", "Hawaiian Standard Time"),
        ("Anchorage", "Alaskan Standard Time"),
        ("Reykjavik", "Greenwich Standard Time"),
        ("Stockholm", "W. Europe Standard Time"),
        ("Oslo", "W. Europe Standard Time"),
        ("Helsinki", "FLE Standard Time"),
        ("Warsaw", "Central European Standard Time"),
        ("Prague", "Central Europe Standard Time"),
        ("Vienna", "W. Europe Standard Time"),
        ("Zurich", "W. Europe Standard Time"),
        ("Lisbon", "GMT Standard Time"),
        ("Dublin", "GMT Standard Time"),
        ("Athens", "GTB Standard Time"),
        ("Nairobi", "E. Africa Standard Time"),
        ("Lagos", "W. Central Africa Standard Time"),
        ("Casablanca", "Morocco Standard Time"),
        ("Manila", "Singapore Standard Time"),
        ("Ho Chi Minh City", "SE Asia Standard Time"),
        ("Hanoi", "SE Asia Standard Time")
    };

    public static List<WorldClockCity> CreateDefaultCityList()
    {
        var list = new List<WorldClockCity>();
        var order = 0;
        foreach (var t in DefaultCities)
        {
            list.Add(new WorldClockCity
            {
                DisplayName = t.DisplayName,
                TimeZoneId = t.IsLocal ? TimeZoneInfo.Local.Id : t.TimeZoneId,
                IsLocal = t.IsLocal,
                IsPinned = t.IsLocal,
                SortOrder = order++
            });
        }

        return list;
    }

    public TimeZoneInfo ResolveTimeZone(WorldClockCity city)
    {
        if (city.IsLocal || string.IsNullOrWhiteSpace(city.TimeZoneId))
            return TimeZoneInfo.Local;

        return ResolveTimeZoneId(city.TimeZoneId) ?? TimeZoneInfo.Local;
    }

    public TimeZoneInfo? ResolveTimeZoneId(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch
        {
            // Try IANA → Windows
            try
            {
                if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var windowsId))
                    return TimeZoneInfo.FindSystemTimeZoneById(windowsId);
            }
            catch { /* ignore */ }

            // Try Windows → IANA reverse path (Linux-style runtimes)
            try
            {
                if (TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out var ianaId))
                    return TimeZoneInfo.FindSystemTimeZoneById(ianaId);
            }
            catch { /* ignore */ }

            // Fuzzy match system zones by id/display name
            foreach (var z in TimeZoneInfo.GetSystemTimeZones())
            {
                if (z.Id.Equals(id, StringComparison.OrdinalIgnoreCase) ||
                    z.DisplayName.Contains(id, StringComparison.OrdinalIgnoreCase) ||
                    z.StandardName.Contains(id, StringComparison.OrdinalIgnoreCase))
                    return z;
            }
        }

        return null;
    }

    /// <summary>Search countries by name. Selecting a country shows that country's time.</summary>
    public IReadOnlyList<CountrySearchResult> SearchCountries(string query, int max = 50)
    {
        query = (query ?? string.Empty).Trim();
        var matchAll = query.Length == 0;
        var results = new List<CountrySearchResult>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (country, capital, winId) in Countries)
        {
            if (!matchAll &&
                !country.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !capital.Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;

            var tz = ResolveTimeZoneId(winId);
            if (tz is null) continue;
            if (!seen.Add(country)) continue;

            var now = DateTime.UtcNow;
            var local = TimeZoneInfo.ConvertTimeFromUtc(now, tz);
            results.Add(new CountrySearchResult(
                country,
                capital,
                tz.Id,
                $"{local:h:mm tt} · {FormatOffset(tz, now)} · {capital}"));
        }

        return results
            .OrderBy(r => r.Country, StringComparer.OrdinalIgnoreCase)
            .Take(max)
            .ToList();
    }

    /// <summary>Legacy city/zone search (still used as fallback).</summary>
    public IReadOnlyList<ZoneSearchResult> Search(string query, int max = 40)
    {
        // Prefer country results mapped to display form
        var countries = SearchCountries(query, max);
        if (countries.Count > 0)
        {
            return countries
                .Select(c => new ZoneSearchResult(
                    c.Country,
                    c.TimeZoneId,
                    c.Detail + " · " + c.CapitalOrCity))
                .ToList();
        }

        query = (query ?? string.Empty).Trim();
        var results = new List<ZoneSearchResult>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var matchAll = query.Length == 0;

        foreach (var (name, winId) in WellKnownCities)
        {
            if (!matchAll &&
                !name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !winId.Contains(query, StringComparison.OrdinalIgnoreCase))
                continue;

            var tz = ResolveTimeZoneId(winId);
            if (tz is null) continue;
            if (!seen.Add(tz.Id + "|" + name)) continue;

            results.Add(new ZoneSearchResult(
                name,
                tz.Id,
                FormatOffset(tz) + " · " + Abbreviation(tz, DateTime.UtcNow)));
        }

        return results
            .OrderBy(r => r.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Take(max)
            .ToList();
    }

    public static string FormatOffset(TimeZoneInfo tz, DateTime? utc = null)
    {
        var offset = tz.GetUtcOffset(utc ?? DateTime.UtcNow);
        var sign = offset < TimeSpan.Zero ? "-" : "+";
        var abs = offset.Duration();
        return abs.Seconds != 0 || abs.Minutes % 60 != 0
            ? $"UTC{sign}{abs.Hours:00}:{abs.Minutes:00}"
            : abs.Minutes == 0
                ? $"UTC{sign}{abs.Hours}"
                : $"UTC{sign}{abs.Hours:00}:{abs.Minutes:00}";
    }

    public static string Abbreviation(TimeZoneInfo tz, DateTime utc)
    {
        // Prefer standard short names when available; fall back to offset token.
        try
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), tz);
            var isDst = tz.IsDaylightSavingTime(local);
            var name = isDst ? tz.DaylightName : tz.StandardName;
            var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && parts.All(p => p.Length > 0))
            {
                var abbr = string.Concat(parts.Where(p => char.IsLetter(p[0])).Select(p => p[0]));
                if (abbr.Length is >= 2 and <= 5)
                    return abbr.ToUpperInvariant();
            }

            if (name.Length is >= 2 and <= 5 && name.All(char.IsLetter))
                return name.ToUpperInvariant();
        }
        catch { /* ignore */ }

        var off = tz.GetUtcOffset(utc);
        return "GMT" + (off < TimeSpan.Zero ? "-" : "+") + Math.Abs(off.Hours);
    }

    public static string CleanDisplayName(TimeZoneInfo z)
    {
        // "(UTC+05:30) Chennai, Kolkata, Mumbai, New Delhi" → first city-ish token
        var dn = z.DisplayName;
        var idx = dn.IndexOf(')');
        if (idx >= 0 && idx + 1 < dn.Length)
        {
            var rest = dn[(idx + 1)..].Trim();
            var comma = rest.IndexOf(',');
            if (comma > 0) rest = rest[..comma].Trim();
            if (rest.Length > 0) return rest;
        }

        return z.Id;
    }

    public static string DayPeriod(int hour) => hour switch
    {
        >= 5 and < 12 => "Morning",
        >= 12 and < 17 => "Afternoon",
        >= 17 and < 21 => "Evening",
        _ => "Night"
    };

    public static bool IsBusinessHours(int hour) => hour is >= 9 and < 17;

    public static string RelativeDayLabel(DateTime localNowDate, DateTime cityLocalDate) =>
        (cityLocalDate.Date - localNowDate.Date).Days switch
        {
            0 => "Today",
            1 => "Tomorrow",
            -1 => "Yesterday",
            var d when d > 1 => $"+{d} days",
            var d => $"{d} days"
        };

    public static string FormatDifference(TimeSpan cityOffset, TimeSpan localOffset)
    {
        var delta = cityOffset - localOffset;
        if (delta == TimeSpan.Zero)
            return "Same as local";

        var sign = delta > TimeSpan.Zero ? "+" : "−";
        var abs = delta.Duration();
        if (abs.TotalHours == Math.Floor(abs.TotalHours) && abs.Minutes == 0)
            return $"{sign}{abs.TotalHours:0} h";

        return $"{sign}{abs.Hours} h {abs.Minutes:00} m";
    }
}
