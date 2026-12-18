using DesktopBuddy.Core;

namespace DesktopBuddy.Core.Tests;

public sealed class ReminderTests
{
    // 2026-12-18 is a Friday.
    private static readonly DateTime Friday9 = new(2026, 12, 18, 9, 0, 0);

    private static Reminder At(DateTime due, ReminderRepeat repeat = ReminderRepeat.Once, string text = "Call the vet") =>
        new() { Text = text, DueAt = due, Repeat = repeat };

    [Fact]
    public void Nothing_is_due_before_its_time()
    {
        var list = new List<Reminder> { At(Friday9) };

        Assert.Null(Reminders.NextDue(list, Friday9.AddMinutes(-1)));
        Assert.Same(list[0], Reminders.NextDue(list, Friday9));
    }

    [Fact]
    public void Oldest_due_reminder_comes_first()
    {
        var later = At(Friday9.AddHours(1), text: "later");
        var earlier = At(Friday9, text: "earlier");
        var future = At(Friday9.AddDays(1), text: "future");
        var list = new List<Reminder> { later, future, earlier };

        var now = Friday9.AddHours(2);
        Assert.Same(earlier, Reminders.NextDue(list, now));
        Assert.Equal(2, Reminders.DueCount(list, now));
        Assert.Same(future, Reminders.Upcoming(list, now));
    }

    [Fact]
    public void Acknowledging_a_one_off_removes_it()
    {
        var list = new List<Reminder> { At(Friday9) };

        Assert.True(Reminders.Acknowledge(list, list[0].Id, Friday9.AddMinutes(3)));

        Assert.Empty(list);
    }

    [Fact]
    public void Acknowledging_an_unknown_reminder_does_nothing()
    {
        var list = new List<Reminder> { At(Friday9) };

        Assert.False(Reminders.Acknowledge(list, Guid.NewGuid(), Friday9));

        Assert.Single(list);
    }

    [Fact]
    public void Daily_reminder_moves_to_tomorrow()
    {
        var list = new List<Reminder> { At(Friday9, ReminderRepeat.Daily) };

        Reminders.Acknowledge(list, list[0].Id, Friday9.AddMinutes(5));

        Assert.Equal(Friday9.AddDays(1), list[0].DueAt);
    }

    [Fact]
    public void Repeats_skip_times_missed_while_the_pc_was_off()
    {
        var list = new List<Reminder> { At(Friday9, ReminderRepeat.Daily) };

        // Back after a week away, at 08:00: the next one is today at 09:00, not a backlog.
        Reminders.Acknowledge(list, list[0].Id, Friday9.AddDays(7).AddHours(-1));

        Assert.Equal(Friday9.AddDays(7), list[0].DueAt);
    }

    [Fact]
    public void Weekday_reminder_skips_the_weekend()
    {
        Assert.Equal(new DateTime(2026, 12, 21, 9, 0, 0),
            Reminders.NextAfter(Friday9, ReminderRepeat.Weekdays, Friday9.AddMinutes(1)));
    }

    [Fact]
    public void Weekly_reminder_keeps_its_day()
    {
        Assert.Equal(Friday9.AddDays(7), Reminders.NextAfter(Friday9, ReminderRepeat.Weekly, Friday9));
        Assert.Equal(Friday9.AddDays(7), Reminders.NextAfter(Friday9, ReminderRepeat.Weekly, Friday9.AddDays(3)));
    }

    [Fact]
    public void Weekday_reminder_set_on_a_saturday_starts_on_monday()
    {
        var saturday = new DateTime(2026, 12, 19, 10, 0, 0);

        Assert.Equal(new DateTime(2026, 12, 21, 10, 0, 0), Reminders.FirstAt(saturday, ReminderRepeat.Weekdays));
        Assert.Equal(saturday, Reminders.FirstAt(saturday, ReminderRepeat.Daily));
    }

    [Fact]
    public void Normalizing_drops_blanks_and_trims_long_text()
    {
        var id = Guid.NewGuid();
        var list = Reminders.Normalized(new Reminder?[]
        {
            null,
            new() { Text = "   " },
            new() { Id = id, Text = "  water plants  ", DueAt = Friday9, Repeat = (ReminderRepeat)42 },
            new() { Id = id, Text = new string('x', 500), DueAt = Friday9 },
        });

        Assert.Equal(2, list.Count);
        Assert.Equal("water plants", list[0].Text);
        Assert.Equal(ReminderRepeat.Once, list[0].Repeat);
        Assert.Equal(id, list[0].Id);
        Assert.NotEqual(id, list[1].Id);
        Assert.Equal(Reminder.MaxTextLength, list[1].Text.Length);
    }
}
