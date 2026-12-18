namespace DesktopBuddy.Core;

public enum ReminderRepeat
{
    Once,
    Daily,
    Weekdays,
    Weekly,
}

/// <summary>Something the user asked to be reminded of. The buddy shows it in its bubble until it's clicked.</summary>
public sealed class Reminder
{
    public const int MaxTextLength = 200;

    public Guid Id { get; set; } = Guid.NewGuid();

    public string Text { get; set; } = "";

    /// <summary>When it shows next, in local time.</summary>
    public DateTime DueAt { get; set; }

    public ReminderRepeat Repeat { get; set; }

    public Reminder Copy() => new() { Id = Id, Text = Text, DueAt = DueAt, Repeat = Repeat };
}

public static class Reminders
{
    /// <summary>More than enough for a taskbar pet; keeps a broken settings file from growing without end.</summary>
    public const int MaxCount = 100;

    /// <summary>The oldest reminder that is due by <paramref name="now"/>, or null.</summary>
    public static Reminder? NextDue(IEnumerable<Reminder> reminders, DateTime now) =>
        reminders.Where(r => r.DueAt <= now).OrderBy(r => r.DueAt).FirstOrDefault();

    /// <summary>How many reminders are due by <paramref name="now"/>.</summary>
    public static int DueCount(IEnumerable<Reminder> reminders, DateTime now) => reminders.Count(r => r.DueAt <= now);

    /// <summary>The next reminder still to come after <paramref name="now"/>, or null.</summary>
    public static Reminder? Upcoming(IEnumerable<Reminder> reminders, DateTime now) =>
        reminders.Where(r => r.DueAt > now).OrderBy(r => r.DueAt).FirstOrDefault();

    /// <summary>
    /// The user clicked the reminder away: a one-off is done and removed, a repeating one moves on to
    /// its next time after <paramref name="now"/> (times missed while the PC was off are skipped).
    /// </summary>
    /// <returns>False when no reminder has that id (it was deleted while showing).</returns>
    public static bool Acknowledge(List<Reminder> reminders, Guid id, DateTime now)
    {
        int index = reminders.FindIndex(r => r.Id == id);
        if (index < 0)
            return false;
        var reminder = reminders[index];
        if (reminder.Repeat == ReminderRepeat.Once)
            reminders.RemoveAt(index);
        else
            reminder.DueAt = NextAfter(reminder.DueAt, reminder.Repeat, now);
        return true;
    }

    /// <summary>
    /// The first time after <paramref name="after"/> at <paramref name="due"/>'s time of day that the
    /// repeat allows: any day, a weekday, or the same day of the week as <paramref name="due"/>.
    /// </summary>
    public static DateTime NextAfter(DateTime due, ReminderRepeat repeat, DateTime after)
    {
        var next = after.Date + due.TimeOfDay;
        if (next <= after)
            next = next.AddDays(1);
        while (!Allowed(next, due, repeat))
            next = next.AddDays(1);
        return next;
    }

    /// <summary>The first time at or after <paramref name="due"/> that the repeat allows, so a weekday reminder set for Saturday starts on Monday.</summary>
    public static DateTime FirstAt(DateTime due, ReminderRepeat repeat)
    {
        var first = due;
        while (!Allowed(first, due, repeat))
            first = first.AddDays(1);
        return first;
    }

    /// <summary>A copy that is safe to keep: trimmed text, no blanks or duplicate ids, at most <see cref="MaxCount"/>.</summary>
    public static List<Reminder> Normalized(IEnumerable<Reminder?>? reminders)
    {
        var result = new List<Reminder>();
        var seen = new HashSet<Guid>();
        foreach (var r in reminders ?? Enumerable.Empty<Reminder?>())
        {
            if (r is null || result.Count >= MaxCount)
                continue;
            string text = (r.Text ?? "").Trim();
            if (text.Length == 0)
                continue;
            if (text.Length > Reminder.MaxTextLength)
                text = text[..Reminder.MaxTextLength];
            var id = r.Id == Guid.Empty || !seen.Add(r.Id) ? Guid.NewGuid() : r.Id;
            seen.Add(id);
            result.Add(new Reminder
            {
                Id = id,
                Text = text,
                DueAt = r.DueAt,
                Repeat = Enum.IsDefined(r.Repeat) ? r.Repeat : ReminderRepeat.Once,
            });
        }
        return result;
    }

    /// <summary>A short label for the list in the reminders window, like "Every weekday at 09:30".</summary>
    public static string Describe(Reminder r) => r.Repeat switch
    {
        ReminderRepeat.Daily => $"Every day at {r.DueAt:HH:mm}",
        ReminderRepeat.Weekdays => $"Every weekday at {r.DueAt:HH:mm}",
        ReminderRepeat.Weekly => $"Every {r.DueAt:dddd} at {r.DueAt:HH:mm}",
        _ => $"{r.DueAt:ddd d MMM yyyy} at {r.DueAt:HH:mm}",
    };

    private static bool Allowed(DateTime day, DateTime due, ReminderRepeat repeat) => repeat switch
    {
        ReminderRepeat.Weekdays => day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday),
        ReminderRepeat.Weekly => day.DayOfWeek == due.DayOfWeek,
        _ => true,
    };
}
