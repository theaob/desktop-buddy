using DesktopBuddy.Core;

namespace DesktopBuddy.Core.Tests;

public sealed class StatsTests : IDisposable
{
    private static readonly DateTime Monday = new(2026, 12, 14, 9, 0, 0);
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "DesktopBuddyTests", Guid.NewGuid().ToString("N"));

    private string StatsPath => Path.Combine(_dir, "stats.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, recursive: true);
    }

    private static BuddyStats Fresh() => new() { Since = Monday, TodayDate = Monday.Date };

    [Fact]
    public void Time_on_screen_counts_only_while_shown()
    {
        var stats = Fresh();
        stats.AddTime(60, shown: true, userIdleSeconds: 0, Monday);
        stats.AddTime(30, shown: false, userIdleSeconds: 0, Monday);

        Assert.Equal(60, stats.Today.ShownSeconds);
        Assert.Equal(90, stats.Today.RunningSeconds);
        Assert.Equal(60, stats.Total.ShownSeconds);
        Assert.Equal(90, stats.Total.RunningSeconds);
    }

    [Fact]
    public void Time_with_you_leaves_out_time_away()
    {
        var stats = Fresh();
        stats.AddTime(10, shown: true, userIdleSeconds: 5, Monday);
        stats.AddTime(10, shown: true, userIdleSeconds: BuddyStats.AwayAfterSeconds + 1, Monday);

        Assert.Equal(20, stats.Total.ShownSeconds);
        Assert.Equal(10, stats.Total.WithYouSeconds);
    }

    [Fact]
    public void Events_count_today_and_all_time()
    {
        var stats = Fresh();
        stats.Record(StatEvent.Click, Monday);
        stats.Record(StatEvent.Click, Monday);
        stats.Record(StatEvent.PileCleaned, Monday);

        Assert.Equal(2, stats.Today.Clicks);
        Assert.Equal(2, stats.Total.Clicks);
        Assert.Equal(1, stats.Total.PilesCleaned);
        Assert.Equal(0, stats.Total.Drags);
    }

    [Fact]
    public void Every_event_has_a_counter()
    {
        foreach (var e in Enum.GetValues<StatEvent>())
        {
            var stats = Fresh();
            stats.Record(e, Monday);
            var t = stats.Total;
            long sum = t.Clicks + t.Drags + t.BellyRubs + t.Naps + t.Pounces + t.Games + t.PilesCleaned
                + t.FocusSessions + t.BreakReminders + t.RemindersDone;
            Assert.Equal(1, sum);
        }
    }

    [Fact]
    public void A_new_day_starts_today_afresh_and_keeps_the_totals()
    {
        var stats = Fresh();
        stats.AddTime(3600, shown: true, userIdleSeconds: 0, Monday);
        stats.Record(StatEvent.Click, Monday);

        var tuesday = Monday.AddDays(1);
        stats.AddTime(60, shown: true, userIdleSeconds: 0, tuesday);

        Assert.Equal(tuesday.Date, stats.TodayDate);
        Assert.Equal(60, stats.Today.ShownSeconds);
        Assert.Equal(0, stats.Today.Clicks);
        Assert.Equal(3660, stats.Total.ShownSeconds);
        Assert.Equal(1, stats.Total.Clicks);
        Assert.Equal(2, stats.DaysUsed);
        Assert.Equal(3600, stats.BestDaySeconds);
    }

    [Fact]
    public void Skipped_days_are_not_counted_as_used()
    {
        var stats = Fresh();
        stats.RollOver(Monday.AddDays(5));
        Assert.Equal(2, stats.DaysUsed);
    }

    [Fact]
    public void Clock_set_back_starts_a_new_today_without_adding_a_day()
    {
        var stats = Fresh();
        stats.Record(StatEvent.Click, Monday);
        stats.RollOver(Monday.AddDays(-1));

        Assert.Equal(1, stats.DaysUsed);
        Assert.Equal(0, stats.Today.Clicks);
        Assert.Equal(1, stats.Total.Clicks);
    }

    [Fact]
    public void Bad_time_slices_are_ignored()
    {
        var stats = Fresh();
        stats.AddTime(double.NaN, true, 0, Monday);
        stats.AddTime(-5, true, 0, Monday);
        stats.AddTime(double.PositiveInfinity, true, 0, Monday);
        Assert.Equal(0, stats.Total.RunningSeconds);
    }

    [Fact]
    public void Average_day_divides_by_days_used()
    {
        var stats = Fresh();
        stats.AddTime(7200, true, 0, Monday);
        stats.AddTime(3600, true, 0, Monday.AddDays(1));
        Assert.Equal(5400, stats.AverageDaySeconds);
    }

    [Theory]
    [InlineData(0, "under a minute")]
    [InlineData(59, "under a minute")]
    [InlineData(60, "1 min")]
    [InlineData(45 * 60 + 30, "45 min")]
    [InlineData(3600, "1 h")]
    [InlineData(3 * 3600 + 12 * 60, "3 h 12 min")]
    [InlineData(150 * 3600 + 5 * 60, "150 h")]
    public void Durations_read_naturally(double seconds, string expected)
    {
        Assert.Equal(expected, BuddyStats.Duration(seconds).Replace("\u00a0", " "));
    }

    [Fact]
    public void Missing_file_starts_afresh()
    {
        var stats = StatsStore.Load(StatsPath);
        Assert.Equal(0, stats.Total.ShownSeconds);
        Assert.Equal(1, stats.DaysUsed);
    }

    [Fact]
    public void Saved_stats_load_back()
    {
        var stats = Fresh();
        stats.AddTime(5000, true, 0, Monday);
        stats.Record(StatEvent.Drag, Monday);
        stats.RollOver(Monday.AddDays(1));
        stats.Record(StatEvent.Nap, Monday.AddDays(1));
        StatsStore.Save(StatsPath, stats);

        var loaded = StatsStore.Load(StatsPath);
        Assert.Equal(Monday, loaded.Since);
        Assert.Equal(Monday.AddDays(1).Date, loaded.TodayDate);
        Assert.Equal(5000, loaded.Total.ShownSeconds);
        Assert.Equal(1, loaded.Total.Drags);
        Assert.Equal(1, loaded.Today.Naps);
        Assert.Equal(0, loaded.Today.Drags);
        Assert.Equal(2, loaded.DaysUsed);
        Assert.Equal(5000, loaded.BestDaySeconds);
        Assert.False(File.Exists(StatsPath + ".tmp"));
    }

    [Fact]
    public void Damaged_file_starts_afresh_and_is_kept_aside()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(StatsPath, "{ not json");

        var stats = StatsStore.Load(StatsPath);

        Assert.Equal(0, stats.Total.Clicks);
        Assert.Equal("{ not json", File.ReadAllText(StatsPath + ".bad"));
    }

    [Fact]
    public void Nonsense_values_are_cleaned_up()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(StatsPath, """
            { "DaysUsed": -3, "Total": { "ShownSeconds": -10, "Clicks": -4, "WithYouSeconds": 99 }, "Today": null }
            """);

        var stats = StatsStore.Load(StatsPath);

        Assert.Equal(1, stats.DaysUsed);
        Assert.Equal(0, stats.Total.ShownSeconds);
        Assert.Equal(0, stats.Total.WithYouSeconds);
        Assert.Equal(0, stats.Total.Clicks);
        Assert.NotNull(stats.Today);
        Assert.False(File.Exists(StatsPath + ".bad"));
    }
}
