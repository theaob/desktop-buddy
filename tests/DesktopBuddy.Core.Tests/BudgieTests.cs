using DesktopBuddy.Core;

namespace DesktopBuddy.Core.Tests;

public class BudgieTests
{
    private const double Frame = 1.0 / 15;

    private static HashSet<CatPose> PosesOver(BuddyState state, double seconds, CatBreed breed = CatBreed.Original, double from = 0)
    {
        var poses = new HashSet<CatPose>();
        for (double t = from; t < seconds; t += Frame / 4)
            poses.Add(CatAnimation.PoseFor(state, t, breed: breed));
        return poses;
    }

    [Fact]
    public void The_budgie_is_a_bird_with_its_own_ruffle_and_nobody_else_has_one()
    {
        Assert.Equal(Species.Bird, Buddies.SpeciesOf(CatBreed.Budgie));
        foreach (var breed in Enum.GetValues<CatBreed>())
            Assert.Equal(breed == CatBreed.Budgie, CatPixels.HasOwnArt(breed, CatPose.RuffleA));
        // Anyone else asked for a ruffle just sits.
        Assert.Equal(CatPixels.Rows(CatBreed.Skye, CatPose.Sit), CatPixels.Rows(CatBreed.Skye, CatPose.RuffleB));
    }

    [Fact]
    public void A_ruffle_puffs_up_shakes_side_to_side_then_settles()
    {
        Assert.Equal(CatPose.RuffleA, CatAnimation.PoseFor(BuddyState.Ruffle, 0.1));
        Assert.Equal(new HashSet<CatPose> { CatPose.RuffleB, CatPose.RuffleC }, PosesOver(BuddyState.Ruffle, 1.0, from: 0.3));
        Assert.Equal(CatPose.RuffleA, CatAnimation.PoseFor(BuddyState.Ruffle, 1.2));
        var look = new CatLook(default, default, CatBreed.Budgie);
        Assert.NotEqual(CatPixels.Argb(CatPose.RuffleB, look), CatPixels.Argb(CatPose.RuffleC, look));
    }

    [Fact]
    public void A_bird_that_can_ruffle_does_so_now_and_then_and_then_sits()
    {
        var engine = new BehaviorEngine(new Random(7)) { BirdAllowed = true, RuffleAllowed = true, AskForScratchesAllowed = false };
        bool ruffled = false;
        for (double t = 0; t < 30 * 60 && !ruffled; t += Frame)
        {
            engine.Tick(Frame, 0);
            ruffled = engine.State == BuddyState.Ruffle;
        }
        Assert.True(ruffled);
        for (double t = 0; t < BehaviorEngine.RuffleSeconds + Frame; t += Frame)
            engine.Tick(Frame, 0);
        Assert.Equal(BuddyState.Sit, engine.State);
    }

    [Fact]
    public void Other_birds_never_ruffle()
    {
        var engine = new BehaviorEngine(new Random(7)) { BirdAllowed = true, AskForScratchesAllowed = false };
        for (double t = 0; t < 30 * 60; t += Frame)
        {
            engine.Tick(Frame, 0);
            Assert.NotEqual(BuddyState.Ruffle, engine.State);
        }
    }

    [Fact]
    public void The_budgie_plucks_a_feather_when_it_grooms()
    {
        // Quick nibbles first, then a pause with the beak in the wing, then the tug held for a moment.
        Assert.Equal(new HashSet<CatPose> { CatPose.GroomA, CatPose.GroomB }, PosesOver(BuddyState.Groom, 0.5, CatBreed.Budgie));
        Assert.Equal(new HashSet<CatPose> { CatPose.GroomA }, PosesOver(BuddyState.Groom, 0.89, CatBreed.Budgie, from: 0.5));
        Assert.Equal(new HashSet<CatPose> { CatPose.GroomB }, PosesOver(BuddyState.Groom, 1.39, CatBreed.Budgie, from: 0.9));
        // Everyone else grooms as before.
        Assert.Equal(CatAnimation.PoseFor(BuddyState.Groom, 0.7), CatAnimation.PoseFor(BuddyState.Groom, 0.7, breed: CatBreed.Skye));
    }

    [Fact]
    public void The_budgie_lifts_its_wing_slowly_for_a_belly_rub()
    {
        // Under one lift a second, so it doesn't look like flapping; the cats roll faster.
        Assert.Equal(new HashSet<CatPose> { CatPose.BellyA }, PosesOver(BuddyState.BellyUp, 1.2, CatBreed.Budgie));
        Assert.Equal(2, PosesOver(BuddyState.BellyUp, 1.2).Count);
        Assert.Equal(CatPose.BellyB, CatAnimation.PoseFor(BuddyState.AskBelly, 1.5, breed: CatBreed.Budgie));
    }

    [Fact]
    public void The_budgie_pecks_at_seeds_on_the_ground()
    {
        // The seeds are a colour of their own, on the bottom row only, in both peck frames.
        const uint seed = 0xFFC89A5A;
        var look = new CatLook(default, default, CatBreed.Budgie);
        int w = CatPixels.Width, h = CatPixels.HeightOf(CatBreed.Budgie);
        foreach (var pose in new[] { CatPose.PeckA, CatPose.PeckB })
        {
            var px = CatPixels.Argb(pose, look);
            Assert.Contains(seed, px.Skip((h - 1) * w));
            Assert.DoesNotContain(seed, px.Take((h - 1) * w));
        }
        Assert.DoesNotContain(seed, CatPixels.Argb(CatPose.Sit, look));
    }
}
