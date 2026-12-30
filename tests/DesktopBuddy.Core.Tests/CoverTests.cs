using DesktopBuddy.Core;

namespace DesktopBuddy.Core.Tests;

public class CoverTests
{
    private const double Frame = 1.0 / 15;

    private static void Run(BehaviorEngine engine, double seconds)
    {
        for (double t = 0; t < seconds; t += Frame)
            engine.Tick(Frame, 0);
    }

    [Fact]
    public void A_cat_tries_to_cover_its_pile_then_walks_off()
    {
        var engine = new BehaviorEngine(new Random(42)) { CoverAllowed = true };
        int piles = 0;
        engine.Pooped += () => piles++;
        engine.Poop();
        Run(engine, BehaviorEngine.SquatSeconds + Frame);
        Assert.Equal(1, piles);  // the pile is down before it starts scraping, and stays there
        Assert.Equal(BuddyState.Cover, engine.State);
        Run(engine, BehaviorEngine.CoverSeconds - 0.2);
        Assert.Equal(BuddyState.Cover, engine.State);
        Run(engine, 0.2 + Frame);
        Assert.Equal(BuddyState.Walk, engine.State);
        Assert.Equal(1, piles);
    }

    [Fact]
    public void Without_covering_it_walks_straight_off()
    {
        var engine = new BehaviorEngine(new Random(42));
        engine.Poop();
        Run(engine, BehaviorEngine.SquatSeconds + Frame);
        Assert.Equal(BuddyState.Walk, engine.State);
    }

    [Fact]
    public void Covering_scrapes_paw_forward_and_back()
    {
        var poses = new HashSet<CatPose>();
        for (double t = 0; t < BehaviorEngine.CoverSeconds; t += Frame)
            poses.Add(CatAnimation.PoseFor(BuddyState.Cover, t));
        Assert.Equal(new HashSet<CatPose> { CatPose.CoverA, CatPose.CoverB }, poses);
    }

    [Fact]
    public void Only_the_tabbies_have_their_own_covering_poses()
    {
        foreach (var breed in Enum.GetValues<CatBreed>())
            Assert.Equal(breed is CatBreed.GreyTabby or CatBreed.OrangeTabby, CatPixels.HasOwnArt(breed, CatPose.CoverA) && CatPixels.HasOwnArt(breed, CatPose.CoverB));
        // The rest show a crouch instead, should they ever be asked for it.
        Assert.Equal(CatPixels.Rows(CatBreed.Original, CatPose.CrouchA), CatPixels.Rows(CatBreed.Original, CatPose.CoverA));
    }
}
