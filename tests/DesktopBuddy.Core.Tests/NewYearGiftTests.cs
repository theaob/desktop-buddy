using DesktopBuddy.Core;

namespace DesktopBuddy.Core.Tests;

public sealed class NewYearGiftTests
{
    [Fact]
    public void Comes_the_first_time_the_pc_is_on_in_a_new_year()
    {
        Assert.True(NewYearGift.IsDue(new DateTime(2027, 1, 1, 0, 0, 5), 2026));
        Assert.True(NewYearGift.IsDue(new DateTime(2027, 1, 4, 9, 0, 0), 2026));  // off over the holiday
        Assert.True(NewYearGift.IsDue(new DateTime(2027, 3, 10), 2026));
        Assert.False(NewYearGift.IsDue(new DateTime(2026, 12, 31, 23, 59, 59), 2026));
    }

    [Fact]
    public void Comes_once_a_year()
    {
        Assert.False(NewYearGift.IsDue(new DateTime(2027, 1, 1, 10, 0, 0), 2027));
        Assert.False(NewYearGift.IsDue(new DateTime(2027, 1, 2), 2027));
        Assert.True(NewYearGift.IsDue(new DateTime(2028, 1, 1), 2027));
    }

    [Fact]
    public void A_fresh_buddy_waits_for_the_next_new_year()
    {
        var june = new DateTime(2027, 6, 15);

        Assert.False(NewYearGift.IsDue(june, null));
        Assert.Equal(2027, NewYearGift.StartYear(june, null));
        Assert.True(NewYearGift.IsDue(new DateTime(2028, 1, 2), 2027));
    }

    [Fact]
    public void A_fresh_buddy_on_new_years_day_gives_a_gift_straight_away()
    {
        var newYear = new DateTime(2027, 1, 1, 12, 0, 0);

        Assert.True(NewYearGift.IsDue(newYear, null));
        Assert.Null(NewYearGift.StartYear(newYear, null));
        Assert.Null(NewYearGift.StartYear(new DateTime(2027, 6, 1), 2026));
    }

    [Fact]
    public void Each_year_brings_a_different_message()
    {
        int count = NewYearGift.Messages.Count;
        var seen = Enumerable.Range(2027, count).Select(NewYearGift.MessageFor).ToHashSet();

        Assert.Equal(count, seen.Count);
        Assert.NotEqual(NewYearGift.MessageFor(2027), NewYearGift.MessageFor(2028));
    }

    [Fact]
    public void Messages_fit_the_bubble()
    {
        Assert.NotEmpty(NewYearGift.Messages);
        Assert.All(NewYearGift.Messages, m =>
        {
            Assert.False(string.IsNullOrWhiteSpace(m));
            Assert.True(m.Length <= Reminder.MaxTextLength, m);
        });
    }

    [Fact]
    public void Gift_ids_are_not_ordinary_reminder_ids()
    {
        Assert.True(NewYearGift.IsGiftId(NewYearGift.WrappedId));
        Assert.True(NewYearGift.IsGiftId(NewYearGift.OpenedId));
        Assert.False(NewYearGift.IsGiftId(Guid.NewGuid()));
    }

    [Fact]
    public void Opened_year_survives_a_save()
    {
        string path = Path.Combine(Path.GetTempPath(), $"buddy-{Guid.NewGuid()}.json");
        try
        {
            SettingsStore.Save(path, new BuddySettings { NewYearGiftOpenedYear = 2027 });
            Assert.Equal(2027, SettingsStore.Load(path).NewYearGiftOpenedYear);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
