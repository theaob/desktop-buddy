namespace DesktopBuddy.Core;

public enum BuddyState
{
    Walk, Sit, Nap, Petted, Dragged, Falling,
    Scratch,    // sits and scratches with a back leg
    Look,       // looks toward a window that just did something
    Follow,     // walks along to stay under the mouse
    Stalk,      // crouches and wiggles, about to pounce on the mouse
    Pounce,     // in the air, leaping at the mouse
    Play,       // chasing the yarn ball
    Celebrate,  // a focus session just ended
    WakeUp,     // slowly waking from a nap: blinks, stretches, yawns
    Landing,    // squashed for a moment after a drop or a pounce
    Doze,       // a short snooze sitting up, snot bubble and all
    Groom,      // licks a paw and wipes its face
    Loaf,       // paws tucked under, content
    BellyUp,    // rolls over to show its belly after a lot of petting
    Startle,    // fur on end for a moment when a window flashes for attention
    Woken,      // clicked awake from a nap or a doze: jumps, glares at you, then yawns
    AskBelly,   // lies on its back on its own, asking for belly scratches
    Sulk,       // nobody scratched its belly; turns its back on you for a moment
    // Dogs only, with their bone:
    PlayBow,    // front down, rump up, bone in mouth: come and get it
    Carry,      // trots about with the bone in its mouth
    Chew,       // lies down and gnaws on the bone
    BoneToss,   // sits and tosses the bone up, catching it each time
    // Birds only:
    Peck,       // pecks at seeds on the taskbar
    Sing,       // throws its head back and sings, notes floating up
    Flap,       // shakes out its wings, standing in place
    Squat,      // doing its business; leaves a little mess behind for you to clean up
    Cover,      // cats only: turns round and scrapes at the ground to cover the pile, not that it ever works
    Ruffle,     // birds with the art for it: puffs up its feathers and gives them a shake
}

/// <summary>Where the user grabbed the cat, which decides how it hangs while carried.</summary>
public enum DragGrip { Scruff, Belly }

/// <summary>
/// Decides what the cat is doing. Pure logic: the caller feeds it elapsed time, the user's idle
/// time and where the mouse is each frame, and reports clicks, drags and window events; the
/// window turns the state into pixels and movement.
/// </summary>
public sealed class BehaviorEngine
{
    public const double PetSeconds = 1.6;
    public const double ScratchSeconds = 2.4;
    public const double LookSeconds = 2;
    public const double StalkSeconds = 1.4;
    public const double CelebrateSeconds = 3;
    public const double WakeUpSeconds = 2.8;
    public const double LandingSeconds = 0.4;
    public const double GroomSeconds = 3.2;
    public const double BellyUpSeconds = 3.2;
    public const double StartleSeconds = 1.2;
    public const double WokenSeconds = 3;
    public const double AskBellySeconds = 15;
    public const double SulkSeconds = 6;
    public const double PlayBowSeconds = 1.4;
    public const double BoneTossSeconds = 3.6;
    public const double SquatSeconds = 3.2;
    public const double CoverSeconds = 2.4;

    // Every so often, while the user is around, the buddy squats and leaves a little pile on the taskbar.
    // Like the belly asks, only time the user is at the PC counts.
    public const double PoopEveryMinSeconds = 25 * 60;
    public const double PoopEveryMaxSeconds = 45 * 60;
    public const double SingSeconds = 4;
    public const double FlapSeconds = 1.2;
    public const double RuffleSeconds = 1.3;

    // Every so often, while the user is around, the cat rolls over and asks for belly scratches.
    // Only time the user is at the PC counts toward the next ask.
    public const double AskEveryMinSeconds = 12 * 60;
    public const double AskEveryMaxSeconds = 25 * 60;
    public const double AskOnlyWhileIdleUnderSeconds = 60;

    // This many clicks within the window rolls the cat onto its back.
    public const int BellyUpPets = 3;
    public const double BellyUpWithinSeconds = 4;

    // Input within this window means the user is back. A napping cat sleeps on for a while
    // after that, so there's time to wake it yourself, then wakes up slowly on its own.
    public const double WakeIdleSeconds = 2;
    public const double SleepInMinSeconds = 20;
    public const double SleepInMaxSeconds = 45;

    // A nearby mouse gets pounced on about once every few seconds, then the cat rests from hunting.
    public const double HuntChancePerSecond = 0.35;
    public const double HuntCooldownSeconds = 40;

    // Window events closer together than this don't turn its head again.
    public const double LookCooldownSeconds = 6;

    private readonly Random _random;
    private double _moodTimeLeft;
    private double _huntCooldown;
    private double _lookCooldown;
    private double _clock;
    private double _sleepInLeft;
    private double _askIn;
    private bool _scratchedOnRequest;
    private double _poopIn;
    private readonly Queue<double> _petTimes = new();

    public BehaviorEngine(Random? random = null)
    {
        _random = random ?? new Random();
        _askIn = Between(AskEveryMinSeconds, AskEveryMaxSeconds);
        _poopIn = Between(PoopEveryMinSeconds, PoopEveryMaxSeconds);
        Enter(BuddyState.Sit);
    }

    public BuddyState State { get; private set; }

    public double TimeInState { get; private set; }

    public DragGrip Grip { get; private set; }

    /// <summary>How long the user must be away from mouse and keyboard before the cat naps.</summary>
    public double NapAfterSeconds { get; set; } = 300;

    /// <summary>False while walking is paused, or when the taskbar is on a side of the screen.</summary>
    public bool WalkingAllowed { get; set; } = true;

    /// <summary>Following and pouncing on the mouse.</summary>
    public bool MouseGamesAllowed { get; set; } = true;

    public bool PlayAllowed { get; set; } = true;

    /// <summary>Playing with a bone: only dogs have one, and only while bone play is on.</summary>
    public bool BoneAllowed { get; set; }

    /// <summary>Scraping to cover the pile after a squat: cats that have the poses for it.</summary>
    public bool CoverAllowed { get; set; }

    /// <summary>Bird things (pecking, singing, flapping): only birds do them.</summary>
    public bool BirdAllowed { get; set; }

    /// <summary>Ruffling its feathers: birds that have the poses for it, as one of their bird things.</summary>
    public bool RuffleAllowed { get; set; }

    /// <summary>Clicked awake, the cat jumps and grumbles; otherwise it just wakes up slowly.</summary>
    public bool GrumbleWhenWoken { get; set; } = true;

    /// <summary>Napping or dozing, so a click or a grab wakes it.</summary>
    public bool Asleep => State is BuddyState.Nap or BuddyState.Doze;
    /// <summary>Now and then rolling over to ask for belly scratches.</summary>
    public bool AskForScratchesAllowed { get; set; } = true;

    /// <summary>Seconds of the user being around until the cat next asks for belly scratches.</summary>
    public double AskInSeconds => _askIn;

    /// <summary>Now and then squatting to leave a pile on the taskbar.</summary>
    public bool PoopAllowed { get; set; } = true;

    /// <summary>False while too many piles are already lying around; then it asks for a cleanup instead.</summary>
    public bool PoopRoom { get; set; } = true;

    /// <summary>Seconds of the user being around until the next squat.</summary>
    public double PoopInSeconds => _poopIn;

    /// <summary>Raised as a squat finishes: time to put a pile behind the buddy.</summary>
    public event Action? Pooped;

    /// <summary>Raised when it was time to go but too many piles were lying around.</summary>
    public event Action? WantsCleanup;

    /// <summary>The mouse is on the cat's monitor, so following it makes sense.</summary>
    public bool CursorOnMonitor { get; set; }

    /// <summary>The mouse is just above the cat, close enough to pounce on.</summary>
    public bool CursorNear { get; set; }

    /// <summary>States the cat picks for itself, which napping, hunting and pausing may interrupt.</summary>
    private bool IsIdleLife => State is BuddyState.Sit or BuddyState.Walk or BuddyState.Scratch
        or BuddyState.Look or BuddyState.Follow or BuddyState.Play or BuddyState.Doze
        or BuddyState.Groom or BuddyState.Loaf or BuddyState.Ruffle || IsBonePlay || IsBirdLife;

    private bool IsMoving => State is BuddyState.Walk or BuddyState.Follow or BuddyState.Play or BuddyState.Carry;

    private bool IsBonePlay => State is BuddyState.PlayBow or BuddyState.Carry or BuddyState.Chew or BuddyState.BoneToss;

    private bool IsBirdLife => State is BuddyState.Peck or BuddyState.Sing or BuddyState.Flap;

    public void Tick(double elapsedSeconds, double userIdleSeconds)
    {
        TimeInState += elapsedSeconds;
        _clock += elapsedSeconds;
        _huntCooldown = Math.Max(0, _huntCooldown - elapsedSeconds);
        _lookCooldown = Math.Max(0, _lookCooldown - elapsedSeconds);

        switch (State)
        {
            case BuddyState.Dragged:
            case BuddyState.Falling:
            case BuddyState.Pounce:
                return;
            case BuddyState.Petted:
                if (TimeInState >= PetSeconds)
                    Enter(BuddyState.Sit);
                return;
            case BuddyState.Celebrate:
                if (TimeInState >= CelebrateSeconds)
                    Enter(BuddyState.Sit);
                return;
            case BuddyState.WakeUp:
                if (TimeInState >= WakeUpSeconds)
                    Enter(BuddyState.Sit);
                return;
            case BuddyState.Landing:
                if (TimeInState >= LandingSeconds)
                    Enter(BuddyState.Sit);
                return;
            case BuddyState.BellyUp:
                if (TimeInState >= BellyUpSeconds)
                    Enter(_scratchedOnRequest ? BuddyState.Petted : BuddyState.Sit);  // asked for it: gets up purring, hearts and all
                return;
            case BuddyState.AskBelly:
                if (!AskForScratchesAllowed)
                    Enter(BuddyState.Sit);
                else if (TimeInState >= AskBellySeconds)
                    Enter(BuddyState.Sulk);
                return;
            case BuddyState.Sulk:
                if (TimeInState >= SulkSeconds)
                    Enter(BuddyState.Sit);
                return;
            case BuddyState.Startle:
                if (TimeInState >= StartleSeconds)
                    Enter(BuddyState.Sit);
                return;
            case BuddyState.Woken:
                if (TimeInState >= WokenSeconds)
                    Enter(BuddyState.Sit);
                return;
            case BuddyState.Squat:
                if (TimeInState >= SquatSeconds)
                {
                    Pooped?.Invoke();
                    if (CoverAllowed)
                        Enter(BuddyState.Cover);
                    else
                        Enter(WalkingAllowed ? BuddyState.Walk : BuddyState.Sit);  // and off it goes, as if nothing happened
                }
                return;
            case BuddyState.Cover:
                if (TimeInState >= CoverSeconds)
                    Enter(WalkingAllowed ? BuddyState.Walk : BuddyState.Sit);  // the pile stays where it is: it only tried
                return;
            case BuddyState.Stalk:
                if (!MouseGamesAllowed || !WalkingAllowed)
                    Enter(BuddyState.Sit);
                else if (TimeInState >= StalkSeconds)
                    Enter(BuddyState.Pounce);
                return;
            case BuddyState.Nap:
                if (userIdleSeconds < WakeIdleSeconds && (_sleepInLeft -= elapsedSeconds) <= 0)
                    Enter(BuddyState.WakeUp);
                return;
        }

        if (userIdleSeconds >= NapAfterSeconds)
        {
            Enter(BuddyState.Nap);
            return;
        }

        if ((IsMoving && !WalkingAllowed)
            || (State == BuddyState.Follow && (!MouseGamesAllowed || !CursorOnMonitor))
            || (State == BuddyState.Play && !PlayAllowed)
            || (IsBonePlay && !BoneAllowed)
            || (IsBirdLife && !BirdAllowed)
            || (State == BuddyState.Ruffle && !(BirdAllowed && RuffleAllowed)))
        {
            Enter(BuddyState.Sit);
            return;
        }

        if (AskForScratchesAllowed && userIdleSeconds < AskOnlyWhileIdleUnderSeconds)
            _askIn -= elapsedSeconds;
        if (_askIn <= 0 && AskForScratchesAllowed && State is BuddyState.Sit or BuddyState.Walk or BuddyState.Loaf)
        {
            AskForScratches();
            return;
        }

        if (PoopAllowed && userIdleSeconds < AskOnlyWhileIdleUnderSeconds)
            _poopIn -= elapsedSeconds;
        if (_poopIn <= 0 && PoopAllowed && State is BuddyState.Sit or BuddyState.Walk or BuddyState.Loaf)
        {
            Poop();
            return;
        }

        if (CanHunt && _random.NextDouble() < HuntChancePerSecond * elapsedSeconds)
        {
            Enter(BuddyState.Stalk);
            return;
        }

        bool done = State switch
        {
            BuddyState.Scratch => TimeInState >= ScratchSeconds,
            BuddyState.Groom => TimeInState >= GroomSeconds,
            BuddyState.Look => TimeInState >= LookSeconds,
            BuddyState.PlayBow => TimeInState >= PlayBowSeconds,
            BuddyState.BoneToss => TimeInState >= BoneTossSeconds,
            BuddyState.Sing => TimeInState >= SingSeconds,
            BuddyState.Flap => TimeInState >= FlapSeconds,
            BuddyState.Ruffle => TimeInState >= RuffleSeconds,
            _ => (_moodTimeLeft -= elapsedSeconds) <= 0,
        };
        if (done)
            Enter(State switch
            {
                BuddyState.Sit => PickActivity(),
                BuddyState.PlayBow when WalkingAllowed => BuddyState.Carry,  // nobody took the bait, so off it trots with the bone
                _ => BuddyState.Sit,
            });
    }

    private bool CanHunt => CursorNear && MouseGamesAllowed && WalkingAllowed && _huntCooldown <= 0
        && State is BuddyState.Sit or BuddyState.Walk or BuddyState.Follow or BuddyState.Look;

    /// <summary>What a sitting cat does next.</summary>
    private BuddyState PickActivity()
    {
        // A dog spends some of its free time with its bone.
        if (BoneAllowed && _random.NextDouble() < BoneChance)
            return PickBonePlay();
        // A bird spends some of its free time pecking, singing and flapping.
        if (BirdAllowed && _random.NextDouble() < BirdChance)
            return PickBirdThing();
        double r = _random.NextDouble();
        if (!WalkingAllowed)
            return r < 0.15 ? BuddyState.Scratch : r < 0.3 ? BuddyState.Groom : r < 0.42 ? BuddyState.Doze
                : r < 0.55 ? BuddyState.Loaf : BuddyState.Sit;
        if (r < 0.36) return BuddyState.Walk;
        if (r < 0.44) return BuddyState.Scratch;
        if (r < 0.52) return BuddyState.Groom;
        if (r < 0.59) return BuddyState.Doze;
        if (r < 0.66) return BuddyState.Loaf;
        if (r < 0.74 && PlayAllowed) return BuddyState.Play;
        if (r < 0.82 && MouseGamesAllowed && CursorOnMonitor) return BuddyState.Follow;
        return BuddyState.Sit;
    }

    /// <summary>How often a dog picks its bone over the cat things it does.</summary>
    public const double BoneChance = 0.3;

    /// <summary>How often a bird picks a bird thing over the cat things it does.</summary>
    public const double BirdChance = 0.35;

    private BuddyState PickBirdThing()
    {
        double r = _random.NextDouble();
        if (RuffleAllowed && r >= 0.9)
            return BuddyState.Ruffle;
        return r < 0.5 ? BuddyState.Peck : r < 0.8 ? BuddyState.Sing : BuddyState.Flap;
    }

    private BuddyState PickBonePlay()
    {
        double r = _random.NextDouble();
        if (r < 0.4) return BuddyState.Chew;
        if (r < 0.7 || !WalkingAllowed) return BuddyState.BoneToss;
        return BuddyState.PlayBow;
    }

    /// <summary>A click on the cat. Wakes it if it's asleep; a few in a row and it rolls over for belly rubs.</summary>
    public void Pet()
    {
        if (State is BuddyState.Dragged or BuddyState.Falling or BuddyState.Pounce)
            return;
        if (Asleep)
        {
            _petTimes.Clear();
            Enter(GrumbleWhenWoken ? BuddyState.Woken : BuddyState.WakeUp);
            return;
        }
        if (State is BuddyState.Woken or BuddyState.Squat or BuddyState.Cover)
            return;  // still grumbling, or busy; no hearts now
        _petTimes.Enqueue(_clock);
        while (_petTimes.Count > 0 && _clock - _petTimes.Peek() > BellyUpWithinSeconds)
            _petTimes.Dequeue();
        if (State == BuddyState.BellyUp)
            return;
        if (State == BuddyState.AskBelly)
        {
            // Just what it asked for.
            _petTimes.Clear();
            Enter(BuddyState.BellyUp);
            _scratchedOnRequest = true;
            return;
        }
        if (_petTimes.Count >= BellyUpPets)
        {
            _petTimes.Clear();
            Enter(BuddyState.BellyUp);
            ResetAsk();  // just had its belly rubbed, so no need to ask for a while
            return;
        }
        Enter(BuddyState.Petted);
    }

    /// <summary>Rolls over and asks for belly scratches now, whatever the timer says.</summary>
    public void AskForScratches()
    {
        ResetAsk();
        if (State is BuddyState.Dragged or BuddyState.Falling or BuddyState.Pounce)
            return;
        Enter(BuddyState.AskBelly);
    }

    /// <summary>
    /// Squats now, whatever the timer says. With no room for another pile it raises
    /// <see cref="WantsCleanup"/> instead and waits for the next time.
    /// </summary>
    public void Poop()
    {
        _poopIn = Between(PoopEveryMinSeconds, PoopEveryMaxSeconds);
        if (State is BuddyState.Dragged or BuddyState.Falling or BuddyState.Pounce)
            return;
        if (!PoopRoom)
        {
            WantsCleanup?.Invoke();
            return;
        }
        Enter(BuddyState.Squat);
    }

    private void ResetAsk() => _askIn = Between(AskEveryMinSeconds, AskEveryMaxSeconds);

    /// <summary>
    /// A window opened, moved or flashed on the cat's monitor. A flash asking for attention
    /// (<paramref name="urgent"/>) startles it; anything else makes it look.
    /// Returns true when the cat reacts, so the caller can face it that way.
    /// </summary>
    public bool Notice(bool urgent = false)
    {
        if (_lookCooldown > 0 || State is not (BuddyState.Sit or BuddyState.Walk or BuddyState.Scratch or BuddyState.Follow
            or BuddyState.Doze or BuddyState.Groom or BuddyState.Loaf or BuddyState.Chew or BuddyState.Carry
            or BuddyState.Peck or BuddyState.Sing))
            return false;
        _lookCooldown = LookCooldownSeconds;
        Enter(urgent ? BuddyState.Startle : BuddyState.Look);
        return true;
    }

    /// <summary>A focus session ended.</summary>
    public void Celebrate()
    {
        if (State is BuddyState.Dragged or BuddyState.Falling or BuddyState.Pounce)
            return;
        Enter(BuddyState.Celebrate);
    }

    public void BeginDrag(DragGrip grip = DragGrip.Scruff)
    {
        Grip = grip;
        Enter(BuddyState.Dragged);
    }

    public void EndDrag()
    {
        if (State == BuddyState.Dragged)
            Enter(BuddyState.Falling);
    }

    /// <summary>Back on its feet after a drop or a pounce.</summary>
    public void Landed()
    {
        if (State == BuddyState.Pounce)
            _huntCooldown = HuntCooldownSeconds;
        if (State is BuddyState.Falling or BuddyState.Pounce)
            Enter(BuddyState.Landing);
    }

    private void Enter(BuddyState state)
    {
        _scratchedOnRequest = false;
        State = state;
        TimeInState = 0;
        _moodTimeLeft = state switch
        {
            BuddyState.Walk => Between(4, 12),
            BuddyState.Sit => Between(3, 8),
            BuddyState.Follow => Between(6, 12),
            BuddyState.Play => Between(10, 20),
            BuddyState.Doze => Between(8, 20),
            BuddyState.Loaf => Between(10, 25),
            BuddyState.Carry => Between(5, 10),
            BuddyState.Chew => Between(8, 18),
            BuddyState.Peck => Between(4, 9),
            _ => 0,
        };
        if (state == BuddyState.Nap)
            _sleepInLeft = Between(SleepInMinSeconds, SleepInMaxSeconds);
    }

    private double Between(double min, double max) => min + _random.NextDouble() * (max - min);
}
