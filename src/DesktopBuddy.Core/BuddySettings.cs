using System.Text.Json;
using System.Text.Json.Serialization;

namespace DesktopBuddy.Core;

public sealed class BuddySettings
{
    public const double MinWalkSpeed = 0.5;
    public const double MaxWalkSpeed = 3;
    public const int MinNapAfterMinutes = 1;
    public const int MaxNapAfterMinutes = 30;
    public const int MaxBreakEveryMinutes = 120;
    public const int MinFocusMinutes = 5;
    public const int MaxFocusMinutes = 90;

    /// <summary>Device-independent pixels per animation frame.</summary>
    public double WalkSpeed { get; set; } = 1.5;

    public int NapAfterMinutes { get; set; } = 5;

    public bool Paused { get; set; }

    /// <summary>Minutes of work between break reminders; 0 turns them off.</summary>
    public int BreakEveryMinutes { get; set; } = 50;

    public int FocusMinutes { get; set; } = 25;

    /// <summary>Sometimes follow the mouse along the taskbar and pounce on it.</summary>
    public bool ChaseMouse { get; set; } = true;

    /// <summary>Turn to look at windows that open, move or flash.</summary>
    public bool WatchWindows { get; set; } = true;

    public bool PlayWithYarn { get; set; } = true;

    /// <summary>Dogs play with a bone now and then: carry it about, chew it, toss it up.</summary>
    public bool PlayWithBone { get; set; } = true;

    /// <summary>Now and then roll over and ask for belly scratches.</summary>
    public bool AskForScratches { get; set; } = true;

    /// <summary>Now and then leave a little pile on the taskbar for the user to click away.</summary>
    public bool PoopNowAndThen { get; set; } = true;

    /// <summary>Hurry and sweat when the PC is busy.</summary>
    public bool ReactToCpu { get; set; } = true;

    /// <summary>Jump and grumble when clicked or grabbed awake.</summary>
    public bool GrumbleWhenWoken { get; set; } = true;

    public FurColor Fur { get; set; }

    public CatPattern Pattern { get; set; }

    /// <summary>Which cat or dog it is. Fur colour and pattern only change the original cat.</summary>
    public CatBreed Breed { get; set; }

    /// <summary>The name the user gave the buddy; empty means it goes by its own (see <see cref="BuddyName"/>).</summary>
    public string Name { get; set; } = "";

    /// <summary>The buddy wears a Christmas hat. Off unless the user puts it on.</summary>
    public bool ChristmasHat { get; set; }

    /// <summary>A point on the monitor the cat was last dropped on (physical pixels), so it comes back there.</summary>
    public int? HomeX { get; set; }

    public int? HomeY { get; set; }

    /// <summary>The user's own reminders, shown in the bubble until clicked.</summary>
    public List<Reminder> Reminders { get; set; } = new();

    /// <summary>The year the New Year's gift was last opened (or the buddy first ran), so it comes once a year.</summary>
    public int? NewYearGiftOpenedYear { get; set; }

    [JsonIgnore]
    public string DisplayName => BuddyName.Display(Name, Breed);

    [JsonIgnore]
    public CatLook Look => new(Fur, Pattern, Breed, ChristmasHat);

    public BuddySettings Normalized() => new()
    {
        WalkSpeed = double.IsFinite(WalkSpeed) ? Math.Clamp(WalkSpeed, MinWalkSpeed, MaxWalkSpeed) : 1.5,
        NapAfterMinutes = Math.Clamp(NapAfterMinutes, MinNapAfterMinutes, MaxNapAfterMinutes),
        Paused = Paused,
        BreakEveryMinutes = Math.Clamp(BreakEveryMinutes, 0, MaxBreakEveryMinutes),
        FocusMinutes = Math.Clamp(FocusMinutes, MinFocusMinutes, MaxFocusMinutes),
        ChaseMouse = ChaseMouse,
        WatchWindows = WatchWindows,
        PlayWithYarn = PlayWithYarn,
        PlayWithBone = PlayWithBone,
        AskForScratches = AskForScratches,
        PoopNowAndThen = PoopNowAndThen,
        ReactToCpu = ReactToCpu,
        GrumbleWhenWoken = GrumbleWhenWoken,
        Fur = Enum.IsDefined(Fur) ? Fur : default,
        Pattern = Enum.IsDefined(Pattern) ? Pattern : default,
        Breed = Enum.IsDefined(Breed) ? Breed : default,
        Name = BuddyName.Clean(Name),
        ChristmasHat = ChristmasHat,
        HomeX = HomeX,
        HomeY = HomeY,
        Reminders = DesktopBuddy.Core.Reminders.Normalized(Reminders),
        NewYearGiftOpenedYear = NewYearGiftOpenedYear,
    };
}

public static class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Reads settings, falling back to defaults when the file is missing or unreadable.</summary>
    public static BuddySettings Load(string path)
    {
        try
        {
            if (!File.Exists(path))
                return new BuddySettings();
            var settings = JsonSerializer.Deserialize<BuddySettings>(File.ReadAllText(path), Options);
            return (settings ?? new BuddySettings()).Normalized();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new BuddySettings();
        }
    }

    /// <summary>Writes to a temp file first so a crash mid-write can't leave a half-written file.</summary>
    public static void Save(string path, BuddySettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings.Normalized(), Options));
        File.Move(temp, path, overwrite: true);
    }
}
