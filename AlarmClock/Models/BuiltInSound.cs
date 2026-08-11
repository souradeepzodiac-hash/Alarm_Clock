namespace AlarmClock.Models;

/// <summary>
/// Built-in alarm music library (30 unique synthesized tones).
/// Numeric values are stable for JSON persistence.
/// </summary>
public enum BuiltInSound
{
    // Original set (kept for saved-alarm compatibility)
    Default = 0,
    Chime = 1,
    Digital = 2,
    Gentle = 3,
    Urgent = 4,

    // Element & atmosphere collection
    Helium = 5,
    Neon = 6,
    Argon = 7,
    Carbon = 8,
    Oxygen = 9,
    Nitrogen = 10,
    Silicon = 11,
    Sodium = 12,
    Calcium = 13,
    Iron = 14,
    Copper = 15,
    Silver = 16,
    Gold = 17,
    Platinum = 18,
    Zinc = 19,
    Titanium = 20,
    Cobalt = 21,
    Nickel = 22,
    Chromium = 23,
    Magnesium = 24,
    Lithium = 25,
    Xenon = 26,
    Krypton = 27,
    Aurora = 28,
    Cosmos = 29
}

/// <summary>Display names and helpers for the built-in music library.</summary>
public static class BuiltInSoundCatalog
{
    public static readonly BuiltInSound[] All =
    {
        BuiltInSound.Default,
        BuiltInSound.Chime,
        BuiltInSound.Digital,
        BuiltInSound.Gentle,
        BuiltInSound.Urgent,
        BuiltInSound.Helium,
        BuiltInSound.Neon,
        BuiltInSound.Argon,
        BuiltInSound.Carbon,
        BuiltInSound.Oxygen,
        BuiltInSound.Nitrogen,
        BuiltInSound.Silicon,
        BuiltInSound.Sodium,
        BuiltInSound.Calcium,
        BuiltInSound.Iron,
        BuiltInSound.Copper,
        BuiltInSound.Silver,
        BuiltInSound.Gold,
        BuiltInSound.Platinum,
        BuiltInSound.Zinc,
        BuiltInSound.Titanium,
        BuiltInSound.Cobalt,
        BuiltInSound.Nickel,
        BuiltInSound.Chromium,
        BuiltInSound.Magnesium,
        BuiltInSound.Lithium,
        BuiltInSound.Xenon,
        BuiltInSound.Krypton,
        BuiltInSound.Aurora,
        BuiltInSound.Cosmos
    };

    public static string GetDisplayName(BuiltInSound sound) => sound switch
    {
        BuiltInSound.Default => "Default",
        BuiltInSound.Chime => "Chime",
        BuiltInSound.Digital => "Digital",
        BuiltInSound.Gentle => "Gentle",
        BuiltInSound.Urgent => "Urgent",
        BuiltInSound.Helium => "Helium",
        BuiltInSound.Neon => "Neon",
        BuiltInSound.Argon => "Argon",
        BuiltInSound.Carbon => "Carbon",
        BuiltInSound.Oxygen => "Oxygen",
        BuiltInSound.Nitrogen => "Nitrogen",
        BuiltInSound.Silicon => "Silicon",
        BuiltInSound.Sodium => "Sodium",
        BuiltInSound.Calcium => "Calcium",
        BuiltInSound.Iron => "Iron",
        BuiltInSound.Copper => "Copper",
        BuiltInSound.Silver => "Silver",
        BuiltInSound.Gold => "Gold",
        BuiltInSound.Platinum => "Platinum",
        BuiltInSound.Zinc => "Zinc",
        BuiltInSound.Titanium => "Titanium",
        BuiltInSound.Cobalt => "Cobalt",
        BuiltInSound.Nickel => "Nickel",
        BuiltInSound.Chromium => "Chromium",
        BuiltInSound.Magnesium => "Magnesium",
        BuiltInSound.Lithium => "Lithium",
        BuiltInSound.Xenon => "Xenon",
        BuiltInSound.Krypton => "Krypton",
        BuiltInSound.Aurora => "Aurora",
        BuiltInSound.Cosmos => "Cosmos",
        _ => sound.ToString()
    };

    public static string GetFileName(BuiltInSound sound) =>
        $"{sound.ToString().ToLowerInvariant()}.wav";

    public static bool IsDefined(BuiltInSound sound) =>
        Enum.IsDefined(typeof(BuiltInSound), sound);

    public static BuiltInSound Normalize(BuiltInSound sound) =>
        IsDefined(sound) ? sound : BuiltInSound.Default;
}
