using DesktopBuddy.Core;

namespace DesktopBuddy.Core.Tests;

public sealed class BuddyNameTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("   ", "")]
    [InlineData("  Biscuit  ", "Biscuit")]
    [InlineData("Sir \t Fluff\nington", "Sir Fluff ington")]
    [InlineData("Mr\u0007 Whiskers", "Mr Whiskers")]
    public void Clean_tidies_what_was_typed(string? typed, string expected) =>
        Assert.Equal(expected, BuddyName.Clean(typed));

    [Fact]
    public void Clean_keeps_names_short()
    {
        string clean = BuddyName.Clean(new string('a', 100));
        Assert.Equal(BuddyName.MaxLength, clean.Length);
    }

    [Fact]
    public void Clean_does_not_split_an_emoji()
    {
        string typed = new string('a', BuddyName.MaxLength - 1) + "\U0001F431";
        string clean = BuddyName.Clean(typed);
        Assert.Equal(new string('a', BuddyName.MaxLength - 1), clean);
    }

    [Theory]
    [InlineData(CatBreed.Original, "Buddy")]
    [InlineData(CatBreed.BeanCartoon, "Bean")]
    [InlineData(CatBreed.SproutRealistic, "Sprout")]
    [InlineData(CatBreed.Mocha, "Mocha")]
    [InlineData(CatBreed.Skye, "Skye")]
    public void Unnamed_buddies_go_by_their_own_name(CatBreed breed, string expected) =>
        Assert.Equal(expected, BuddyName.Display("", breed));

    [Fact]
    public void A_given_name_wins() =>
        Assert.Equal("Noodle", BuddyName.Display(" Noodle ", CatBreed.Mocha));

    [Fact]
    public void Every_buddy_has_a_default_name()
    {
        foreach (var breed in Enum.GetValues<CatBreed>())
            Assert.False(string.IsNullOrWhiteSpace(BuddyName.DefaultFor(breed)));
    }

    [Theory]
    [InlineData(Species.Cat)]
    [InlineData(Species.Dog)]
    [InlineData(Species.Bird)]
    public void Greeting_uses_the_name(Species species) =>
        Assert.Contains("Noodle", BuddyName.Greeting("Noodle", species));
}
