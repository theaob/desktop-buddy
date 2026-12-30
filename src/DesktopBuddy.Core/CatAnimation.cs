namespace DesktopBuddy.Core;

public enum CatPose
{
    WalkA, WalkB, Sit, SitBlink, NapA, NapB, PettedA, PettedB, Dangle,
    HeldBelly, Leap, CrouchA, CrouchB, ScratchA, ScratchB, Bat, LookUp,
    FallA, FallB, Land, Drowsy, Stretch, Yawn,
    SitTail, GroomA, GroomB, Loaf, LoafBlink, BellyA, BellyB, Startle, Curl, RunA, RunB,
    RunC, RunD,
    // Dogs only: playing with a bone.
    CarryA, CarryB, ChewA, ChewB, Toss, Catch, PlayBow,
    // Birds only: pecking at seeds, singing, flapping in place.
    PeckA, PeckB, SingA, SingB, FlapA, FlapB,
    SquatA, SquatB,  // doing its business: rump low, tail up; eyes shut tight on the second frame
    CoverA, CoverB,  // cats only, after a squat: a front paw scrapes forward along the ground, then pulls back
    RuffleA, RuffleB, RuffleC,  // birds with the art for it: puffed up, then shaking the body a pixel to one side and the other
}

public static class CatAnimation
{
    private const double StepsPerSecond = 5;
    private const double BlinkEverySeconds = 4;
    private const double BlinkSeconds = 0.15;
    private const double BreathSeconds = 1.2;
    private const double HeartBobsPerSecond = 4;
    private const double ScratchesPerSecond = 8;
    private const double WigglesPerSecond = 6;
    private const double FlailsPerSecond = 7;
    private const double GallopFramesPerSecond = 12;
    private const double GroomStrokesPerSecond = 3;
    private const double RollsPerSecond = 3;
    private const double BegWigglesPerSecond = 1.5;
    private const double ChewsPerSecond = 2.5;
    private const double SingNotesPerSecond = 1.5;
    private const double FlapsPerSecond = 6;

    // Pecking: head down looking for a moment, then a quick peck, over and over.
    private const double PeckEverySeconds = 0.9;
    private const double PeckFrom = 0.6;

    // Tossing the bone: up in the air until the mark, then caught and held, over and over.
    private const double TossEverySeconds = 1.2;
    private const double TossUntil = 0.5;

    // A long nap ends up curled into a ball.
    public const double CurlAfterSeconds = 60;

    // A sitting cat swishes its tail now and then; a loafing one slow-blinks.
    private const double SwishEverySeconds = 4;
    private const double SwishFrom = 1.6;
    private const double SwishUntil = 2.2;
    private const double SwishesPerSecond = 5;
    private const double SlowBlinkEverySeconds = 5;
    private const double SlowBlinkSeconds = 0.5;

    // Waking up: drowsy until the first mark, stretching until the second, then a yawn.
    private const double DrowsyUntil = 0.9;
    private const double StretchUntil = 2.0;

    // Squatting: looks around until this mark, then shuts its eyes tight and gets on with it.
    private const double SquatLookSeconds = 1.2;

    // Ruffling: puffs up, shakes from side to side quickly, then settles.
    private const double RuffleShakeFrom = 0.25;
    private const double RuffleShakeUntil = 1.05;
    private const double RuffleShakesPerSecond = 10;

    // Plucking (the budgie's groom): quick nibbles, a short pause with the beak in the wing, then a tug, over and over.
    private const double PluckEverySeconds = 1.4;
    private const double NibbleUntil = 0.5;
    private const double NibblesPerSecond = 8;
    private const double TugFrom = 0.9;

    // A bird lifting its wing for a belly rub goes slowly, so it doesn't look like flapping.
    private const double CalmRollsPerSecond = 0.8;

    // Buddies whose groom is plucking at a feather and whose belly rub is a slow wing lift, rather than the cat's.
    private static readonly HashSet<CatBreed> Pluckers = new() { CatBreed.Budgie };

    // Covering the pile: paw forward, paw back, a few strokes a second.
    private const double ScrapesPerSecond = 5;

    // Clicked awake: fur on end until the first mark, a glare until the second, then a yawn.
    private const double WokenStartleUntil = 0.8;
    private const double WokenGlareUntil = 2.2;

    // The snot bubble swells and shrinks with each slow breath, and pops as the cat wakes.
    private static readonly int[] BubbleCycle = { 0, 1, 2, 3, 3, 2, 1, 0 };
    private const double BubbleStepSeconds = 0.45;
    private const double PopSeconds = 0.3;

    /// <summary>Snot bubble size for this moment: 0 none, 1 to 3 growing, or <see cref="CatPixels.BubblePop"/> as it bursts.</summary>
    public static int SnotBubble(BuddyState state, double secondsInState) => state switch
    {
        BuddyState.Nap or BuddyState.Doze => BubbleCycle[(int)(secondsInState / BubbleStepSeconds) % BubbleCycle.Length],
        BuddyState.WakeUp or BuddyState.Woken when secondsInState < PopSeconds => CatPixels.BubblePop,
        _ => 0,
    };

    /// <summary>Which frame to show for a state that has lasted <paramref name="secondsInState"/>.</summary>
    /// <param name="moving">For following and playing: false while the cat stands still (under the mouse, or batting the ball).</param>
    /// <param name="grip">How a carried cat hangs.</param>
    /// <param name="running">The cat is in a hurry (a busy PC, or chasing the yarn), so it gallops instead of walking.</param>
    /// <param name="breed">Which buddy it is: the budgie plucks when it grooms and lifts its wing slowly for a belly rub.</param>
    public static CatPose PoseFor(BuddyState state, double secondsInState, bool moving = true, DragGrip grip = DragGrip.Scruff,
        bool running = false, CatBreed breed = CatBreed.Original) => state switch
    {
        BuddyState.Groom when Pluckers.Contains(breed) => Pluck(secondsInState),
        BuddyState.BellyUp or BuddyState.AskBelly when Pluckers.Contains(breed)
            => Alternate(secondsInState * CalmRollsPerSecond, CatPose.BellyA, CatPose.BellyB),
        BuddyState.Walk => running ? Gallop(secondsInState) : Steps(secondsInState),
        BuddyState.Sit => Sitting(secondsInState),
        BuddyState.Nap when secondsInState >= CurlAfterSeconds => CatPose.Curl,
        BuddyState.Nap => Alternate(secondsInState / BreathSeconds, CatPose.NapA, CatPose.NapB),
        BuddyState.Petted or BuddyState.Celebrate => Alternate(secondsInState * HeartBobsPerSecond, CatPose.PettedA, CatPose.PettedB),
        BuddyState.Scratch => Alternate(secondsInState * ScratchesPerSecond, CatPose.ScratchA, CatPose.ScratchB),
        BuddyState.Look => CatPose.LookUp,
        BuddyState.Doze => CatPose.SitBlink,
        BuddyState.Follow => moving ? Steps(secondsInState) : Sitting(secondsInState),
        BuddyState.Play => !moving ? CatPose.Bat : running ? Gallop(secondsInState) : Steps(secondsInState),
        BuddyState.Groom => Alternate(secondsInState * GroomStrokesPerSecond, CatPose.GroomA, CatPose.GroomB),
        BuddyState.Loaf => secondsInState % SlowBlinkEverySeconds >= SlowBlinkEverySeconds - SlowBlinkSeconds ? CatPose.LoafBlink : CatPose.Loaf,
        BuddyState.BellyUp => Alternate(secondsInState * RollsPerSecond, CatPose.BellyA, CatPose.BellyB),
        BuddyState.Startle => CatPose.Startle,
        BuddyState.AskBelly => Alternate(secondsInState * BegWigglesPerSecond, CatPose.BellyA, CatPose.BellyB),
        BuddyState.Sulk => CatPose.Loaf,
        BuddyState.Squat => secondsInState < SquatLookSeconds ? CatPose.SquatA : CatPose.SquatB,
        BuddyState.Cover => Alternate(secondsInState * ScrapesPerSecond, CatPose.CoverA, CatPose.CoverB),
        BuddyState.Ruffle => secondsInState < RuffleShakeFrom || secondsInState >= RuffleShakeUntil ? CatPose.RuffleA
            : Alternate(secondsInState * RuffleShakesPerSecond, CatPose.RuffleC, CatPose.RuffleB),
        BuddyState.Stalk => Alternate(secondsInState * WigglesPerSecond, CatPose.CrouchA, CatPose.CrouchB),
        BuddyState.Pounce => CatPose.Leap,
        BuddyState.Falling => Alternate(secondsInState * FlailsPerSecond, CatPose.FallA, CatPose.FallB),
        BuddyState.Landing => CatPose.Land,
        BuddyState.WakeUp => secondsInState < DrowsyUntil ? CatPose.Drowsy
            : secondsInState < StretchUntil ? CatPose.Stretch
            : CatPose.Yawn,
        BuddyState.Carry => moving ? Alternate(secondsInState * StepsPerSecond, CatPose.CarryA, CatPose.CarryB) : CatPose.Catch,
        BuddyState.Chew => Alternate(secondsInState * ChewsPerSecond, CatPose.ChewA, CatPose.ChewB),
        BuddyState.BoneToss => secondsInState % TossEverySeconds < TossUntil ? CatPose.Toss : CatPose.Catch,
        BuddyState.PlayBow => CatPose.PlayBow,
        BuddyState.Peck => secondsInState % PeckEverySeconds >= PeckFrom ? CatPose.PeckB : CatPose.PeckA,
        BuddyState.Sing => Alternate(secondsInState * SingNotesPerSecond, CatPose.SingA, CatPose.SingB),
        BuddyState.Flap => Alternate(secondsInState * FlapsPerSecond, CatPose.FlapA, CatPose.FlapB),
        BuddyState.Woken => secondsInState < WokenStartleUntil ? CatPose.Startle
            : secondsInState < WokenGlareUntil ? CatPose.Drowsy
            : CatPose.Yawn,
        _ => grip == DragGrip.Belly ? CatPose.HeldBelly : CatPose.Dangle,
    };

    private static CatPose Steps(double t) => Alternate(t * StepsPerSecond, CatPose.WalkA, CatPose.WalkB);

    // A four-beat gallop: stretched out in the air, front paws land, bunched up in the air, back paws push off.
    private static readonly CatPose[] GallopCycle = { CatPose.RunA, CatPose.RunB, CatPose.RunC, CatPose.RunD };

    private static CatPose Gallop(double t) => GallopCycle[(long)(t * GallopFramesPerSecond) % GallopCycle.Length];

    private static CatPose Sitting(double t)
    {
        if (t % BlinkEverySeconds >= BlinkEverySeconds - BlinkSeconds)
            return CatPose.SitBlink;
        double swish = t % SwishEverySeconds;
        return swish >= SwishFrom && swish < SwishUntil ? Alternate(t * SwishesPerSecond, CatPose.SitTail, CatPose.Sit) : CatPose.Sit;
    }

    private static CatPose Pluck(double t)
    {
        double p = t % PluckEverySeconds;
        return p < NibbleUntil ? Alternate(p * NibblesPerSecond, CatPose.GroomA, CatPose.GroomB)
            : p < TugFrom ? CatPose.GroomA : CatPose.GroomB;
    }

    private static CatPose Alternate(double phase, CatPose even, CatPose odd) => (long)phase % 2 == 0 ? even : odd;
}
