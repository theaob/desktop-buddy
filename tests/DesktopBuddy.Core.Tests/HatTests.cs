using DesktopBuddy.Core;

namespace DesktopBuddy.Core.Tests;

public class HatTests
{
    private static CatLook Plain(CatBreed breed) => new(default, default, breed);

    private static CatLook Hatted(CatBreed breed) => new(default, default, breed, ChristmasHat: true);

    public static TheoryData<CatBreed> AllBuddies()
    {
        var data = new TheoryData<CatBreed>();
        foreach (var breed in Enum.GetValues<CatBreed>())
            data.Add(breed);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllBuddies))]
    public void EveryBuddyWearsTheHatWhenWalkingAndSitting(CatBreed breed)
    {
        foreach (var pose in new[] { CatPose.WalkA, CatPose.WalkB, CatPose.Sit, CatPose.NapA, CatPose.RunA, CatPose.Loaf })
        {
            Assert.NotNull(CatPixels.HatSpot(breed, pose));
            Assert.NotEqual(CatPixels.Argb(pose, Plain(breed)), CatPixels.Argb(pose, Hatted(breed)));
        }
    }

    [Theory]
    [MemberData(nameof(AllBuddies))]
    public void TheHatStaysInsideTheFrame(CatBreed breed)
    {
        foreach (var pose in Enum.GetValues<CatPose>())
        {
            if (CatPixels.HatSpot(breed, pose) is not { } hat)
                continue;
            Assert.InRange(hat.X, 0, CatPixels.Width - hat.Art[0].Length);
            Assert.InRange(hat.Y, -1, CatPixels.HeightOf(breed) - hat.Art.Count);   // only the top outline may be cut off
        }
    }

    [Fact]
    public void TheTrayIconWearsTheHatToo()
    {
        foreach (var breed in new[] { CatBreed.Original, CatBreed.BeanCartoon, CatBreed.Mocha, CatBreed.Skye })
            Assert.NotEqual(CatPixels.IconArgb(Plain(breed)), CatPixels.IconArgb(Hatted(breed)));
    }

    [Fact]
    public void DogsRolledOnTheirBacksTakeTheHatOff()
    {
        Assert.Null(CatPixels.HatSpot(CatBreed.Mocha, CatPose.BellyA));
        Assert.Equal(CatPixels.Argb(CatPose.BellyA, Plain(CatBreed.Mocha)), CatPixels.Argb(CatPose.BellyA, Hatted(CatBreed.Mocha)));
    }

    [Fact]
    public void TheHatIsSavedWithTheSettings()
    {
        var settings = new BuddySettings { ChristmasHat = true };
        Assert.True(settings.Normalized().ChristmasHat);
        Assert.True(settings.Look.ChristmasHat);
        Assert.False(new BuddySettings().ChristmasHat);
    }
}
