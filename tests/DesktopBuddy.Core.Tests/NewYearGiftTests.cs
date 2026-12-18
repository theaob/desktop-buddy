using DesktopBuddy.Core;

namespace DesktopBuddy.Core.Tests;

public sealed class NewYearGiftTests
{
    [Fact]
    public void Comes_on_new_years_day_only()
    {
        Assert.True(NewYearGift.IsDue(new DateTime(2027, 1, 1, 0, 0, 5), null));
        Assert.True(NewYearGift.IsDue(new DateTime(2027, 1, 1, 23, 59, 0), null));
        Assert.False(NewYearGift.IsDue(new DateTime(2026, 12, 31, 23, 59, 59), null));
        Assert.False(NewYearGift.IsDue(new DateTime(2027, 1, 2, 0, 0, 0), null));
        Assert.False(NewYearGift.IsDue(new DateTime(2027, 6, 1), null));
    }

    [Fact]
    public void Comes_once_a_year()
    {
        var newYear = new DateTime(2027, 1, 1, 10, 0, 0);

        Assert.False(NewYearGift.IsDue(newYear, 2027));
        Assert.True(NewYearGift.IsDue(newYear, 2026));
        Assert.True(NewYearGift.IsDue(newYear.AddYears(1), 2027));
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
