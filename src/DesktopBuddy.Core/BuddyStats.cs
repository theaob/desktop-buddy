using System.Text.Json;

namespace DesktopBuddy.Core;

/// <summary>Things worth counting.</summary>
public enum StatEvent
{
    Click,          // a click on the buddy (a pet, or waking it up)
    Drag,           // picked up and carried somewhere
    BellyRub,       // rolled over and got its belly scratched
    Nap,            // fell asleep
    Pounce,         // leapt at the mouse
    Game,           // a game with the yarn ball or the bone
    PileCleaned,    // a pile clicked away
    FocusDone,      // a focus session that ran to the end
    BreakReminder,  // a nudge to take a break
    ReminderDone,   // one of the user's reminders, clicked when done
}

/// <summary>Running totals for one span of time: a day, or all time.</summary>
public sealed class StatCounts
{
    /// <summary>Seconds the buddy was on screen.</summary>
    public double ShownSeconds { get; set; }

    /// <summary>Seconds the buddy was on screen while the user was at the PC (not idle).</summary>
    public double WithYouSeconds { get; set; }

    /// <summary>Seconds Desktop Buddy was running, on screen or not.</summary>
    public double RunningSeconds { get; set; }

    public long Clicks { get; set; }
    public long Drags { get; set; }
    public long BellyRubs { get; set; }
    public long Naps { get; set; }
    public long Pounces { get; set; }
    public long Games { get; set; }
    public long PilesCleaned { get; set; }
    public long FocusSessions { get; set; }
    public long BreakReminders { get; set; }
    public long RemindersDone { get; set; }

    internal void Add(StatEvent e)
    {
        switch (e)
        {
            case StatEvent.Click: Clicks++; break;
            case StatEvent.Drag: Drags++; break;
            case StatEvent.BellyRub: BellyRubs++; break;
            case StatEvent.Nap: Naps++; break;
            case StatEvent.Pounce: Pounces++; break;
            case StatEvent.Game: Games++; break;
            case StatEvent.PileCleaned: PilesCleaned++; break;
            case StatEvent.FocusDone: FocusSessions++; break;
            case StatEvent.BreakReminder: BreakReminders++; break;
            case StatEvent.ReminderDone: RemindersDone++; break;
        }
    }

    /// <summary>Drops anything a hand-edited or damaged file could hold: negative, NaN or endless values.</summary>
    internal StatCounts Normalized() => new()
    {
        ShownSeconds = Seconds(ShownSeconds),
        WithYouSeconds = Math.Min(Seconds(WithYouSeconds), Seconds(ShownSeconds)),
        RunningSeconds = Math.Max(Seconds(RunningSeconds), Seconds(ShownSeconds)),
        Clicks = Math.Max(0, Clicks),
        Drags = Math.Max(0, Drags),
        BellyRubs = Math.Max(0, BellyRubs),
        Naps = Math.Max(0, Naps),
        Pounces = Math.Max(0, Pounces),
        Games = Math.Max(0, Games),
        PilesCleaned = Math.Max(0, PilesCleaned),
        FocusSessions = Math.Max(0, FocusSessions),
        BreakReminders = Math.Max(0, BreakReminders),
        RemindersDone = Math.Max(0, RemindersDone),
    };

    private static double Seconds(double value) => double.IsFinite(value) && value > 0 ? value : 0;
}

/// <summary>
/// Usage statistics: how long the buddy has been around and what it got up to, for today and all time.
/// Kept in its own file next to the settings, and only on this PC.
/// </summary>
public sealed class BuddyStats
{
    /// <summary>Counts as "with you" while the user has touched the mouse or keyboard within this many seconds.</summary>
    public const double AwayAfterSeconds = 120;

    /// <summary>When counting started (first run, or the last reset).</summary>
    public DateTime Since { get; set; } = DateTime.Now;

    /// <summary>The day <see cref="Today"/> belongs to.</summary>
    public DateTime TodayDate { get; set; } = DateTime.Today;

    public StatCounts Today { get; set; } = new();

    public StatCounts Total { get; set; } = new();

    /// <summary>Days Desktop Buddy ran on, counting today.</summary>
    public int DaysUsed { get; set; } = 1;

    /// <summary>The most time on screen in one day.</summary>
    public double BestDaySeconds { get; set; }

    /// <summary>Adds a slice of running time.</summary>
    public void AddTime(double seconds, bool shown, double userIdleSeconds, DateTime now)
    {
        if (!double.IsFinite(seconds) || seconds <= 0)
            return;
        RollOver(now);
        foreach (var counts in new[] { Today, Total })
        {
            counts.RunningSeconds += seconds;
            if (!shown)
                continue;
            counts.ShownSeconds += seconds;
            if (userIdleSeconds < AwayAfterSeconds)
                counts.WithYouSeconds += seconds;
        }
        BestDaySeconds = Math.Max(BestDaySeconds, Today.ShownSeconds);
    }

    public void Record(StatEvent e, DateTime now)
    {
        RollOver(now);
        Today.Add(e);
        Total.Add(e);
    }

    /// <summary>Starts a fresh day once the date has changed.</summary>
    public void RollOver(DateTime now)
    {
        if (now.Date == TodayDate.Date)
            return;
        // A clock set backwards starts a new day too, but only a later date counts as another day of use.
        if (now.Date > TodayDate.Date)
            DaysUsed++;
        TodayDate = now.Date;
        Today = new StatCounts();
    }

    /// <summary>Average time on screen per day of use.</summary>
    public double AverageDaySeconds => Total.ShownSeconds / Math.Max(1, DaysUsed);

    public BuddyStats Normalized()
    {
        var total = (Total ?? new StatCounts()).Normalized();
        var today = (Today ?? new StatCounts()).Normalized();
        return new BuddyStats
        {
            Since = Since == default ? DateTime.Now : Since,
            TodayDate = TodayDate == default ? DateTime.Today : TodayDate.Date,
            Today = today,
            Total = total,
            DaysUsed = Math.Max(1, DaysUsed),
            BestDaySeconds = double.IsFinite(BestDaySeconds) ? Math.Clamp(BestDaySeconds, today.ShownSeconds, Math.Max(today.ShownSeconds, total.ShownSeconds)) : today.ShownSeconds,
        };
    }

    /// <summary>A length of time the way people say it: "under a minute", "45 min", "3 h 12 min", "1,204 h".</summary>
    public static string Duration(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 60)
            return "under a minute";
        long minutes = (long)(seconds / 60);
        if (minutes < 60)
            return $"{minutes} min";
        long hours = minutes / 60;
        if (hours >= 100)
            return $"{hours:N0} h";
        return minutes % 60 == 0 ? $"{hours} h" : $"{hours} h {minutes % 60} min";
    }
}

public static class StatsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>Reads the stats, starting afresh when the file is missing or unreadable.</summary>
    public static BuddyStats Load(string path)
    {
        try
        {
            if (!File.Exists(path))
                return new BuddyStats();
            var stats = JsonSerializer.Deserialize<BuddyStats>(File.ReadAllText(path), Options);
            return (stats ?? new BuddyStats()).Normalized();
        }
        catch (JsonException)
        {
            // Keep the damaged file aside rather than lose it to the next save.
            try { File.Copy(path, path + ".bad", overwrite: true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return new BuddyStats();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new BuddyStats();
        }
    }

    /// <summary>Writes to a temp file first so a crash mid-write can't leave a half-written file.</summary>
    public static void Save(string path, BuddyStats stats)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(stats.Normalized(), Options));
        File.Move(temp, path, overwrite: true);
    }
}
