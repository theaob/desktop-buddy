namespace DesktopBuddy.Core;

/// <summary>The cat's fur colour, picked in Settings.</summary>
public enum FurColor { BlueGrey, Ginger, Charcoal, Cocoa, Cream, Snow }

/// <summary>The cat's coat pattern, picked in Settings.</summary>
public enum CatPattern { Tabby, Solid, Socks, Patches }

/// <summary>
/// Which buddy it is, picked in Settings: one of the cats, dogs or birds. The original cat takes the fur colour and pattern;
/// the others have their own coats. <see cref="Buddies.SpeciesOf"/> says which kind of animal each one is.
/// </summary>
public enum CatBreed
{
    Original,
    BeanCartoon, WispCartoon, PuffCartoon, PebbleCartoon, SproutCartoon,
    BeanRealistic, WispRealistic, PuffRealistic, PebbleRealistic, SproutRealistic,
    Mocha, Juniper, Domino, Pip, Toast, Clover, Waffles, Hazel, Peaches,
    Ember, Blueberry, Acorn, Sunny, Kiwi, Skye, Inky, Slate, Nugget, Rosehip,
}

/// <summary>What kind of animal a buddy is, which decides what it gets up to and what it says.</summary>
public enum Species { Cat, Dog, Bird }

public static class Buddies
{
    private static readonly HashSet<CatBreed> Dogs = new()
    {
        CatBreed.Mocha, CatBreed.Juniper, CatBreed.Domino, CatBreed.Pip, CatBreed.Toast,
        CatBreed.Clover, CatBreed.Waffles, CatBreed.Hazel, CatBreed.Peaches,
    };

    private static readonly HashSet<CatBreed> Birds = new()
    {
        CatBreed.Ember, CatBreed.Blueberry, CatBreed.Acorn, CatBreed.Sunny, CatBreed.Kiwi,
        CatBreed.Skye, CatBreed.Inky, CatBreed.Slate, CatBreed.Nugget, CatBreed.Rosehip,
    };

    public static Species SpeciesOf(CatBreed breed) =>
        Dogs.Contains(breed) ? Species.Dog : Birds.Contains(breed) ? Species.Bird : Species.Cat;
}

/// <summary>How the cat looks. The default is the original cat as a blue-grey tabby, with no hat on.</summary>
public readonly record struct CatLook(FurColor Fur, CatPattern Pattern, CatBreed Breed = CatBreed.Original, bool ChristmasHat = false);

/// <summary>
/// A designed cat's art: its colours, a 30x20 grid for every pose, where a sweat drop fits beside the head,
/// where a snot bubble hangs off the nose, where the Christmas hat's top-left corner goes (poses with the head upside down have none),
/// and where the head sits in the sitting frame for the tray icon.
/// </summary>
internal sealed record BreedFrames(
    Dictionary<char, uint> Colors,
    Dictionary<CatPose, string[]> Frames,
    Dictionary<CatPose, (int X, int Y)> Sweat,
    Dictionary<CatPose, (int X, int Y)> Nose,
    Dictionary<CatPose, (int X, int Y)> Hat,
    int IconLeft,
    int IconTop);

/// <summary>
/// The pixel cat, facing right, as 30x20 character grids (with room beside it for a snot bubble). Drawn for this project: a round-headed
/// cat with a cream chest, green eyes and a red collar with a gold bell.
/// Coat pixels are marked by the role they play in each pattern, and <see cref="ColorsFor"/> colours them:
/// f = plain fur, d = tabby marking, t = tabby stripe, s = sock, a = patch, b = patch over a tabby marking.
/// Fixed colours: k = outline, l = fur highlight, c = cream, p = pink (ears, nose), g = green eye,
/// w = eye shine, r = collar, y = bell, h = heart, z = sleep mark, q = sweat drop, . = transparent.
/// The snot bubble is drawn on top at the nose, in its own colours.
/// </summary>
public static class CatPixels
{
    public const int Width = 30;
    public const int Height = 20;

    /// <summary>The tray icon is the cat's head and collar, cut from the sitting frame.</summary>
    public const int IconSize = 16;

    private const uint White = 0xFFFFFFFF;
    private const uint Cream = 0xFFF6F2EA;
    private const uint GingerPatch = 0xFFE8964A;

    /// <summary>Fur, darker marking and highlight colours for each fur choice.</summary>
    private static readonly Dictionary<FurColor, (uint Fur, uint Dark, uint Light)> Furs = new()
    {
        [FurColor.BlueGrey] = (0xFF8E9AB4, 0xFF6A7492, 0xFFB9C3DA),
        [FurColor.Ginger] = (0xFFE8964A, 0xFFC2692B, 0xFFF5BE86),
        [FurColor.Charcoal] = (0xFF55525F, 0xFF3A3844, 0xFF77748A),
        [FurColor.Cocoa] = (0xFF8C6046, 0xFF6B4433, 0xFFAE8168),
        [FurColor.Cream] = (0xFFE6D2AE, 0xFFC4AA80, 0xFFF5E8CF),
        [FurColor.Snow] = (0xFFE9EAF0, 0xFFB3B8CA, 0xFFFFFFFF),
    };

    /// <summary>ARGB colours for each pixel character in the default look; anything else is transparent.</summary>
    public static IReadOnlyDictionary<char, uint> Palette { get; } = ColorsFor(default);

    /// <summary>The palette for a fur colour and pattern.</summary>
    public static Dictionary<char, uint> ColorsFor(CatLook look)
    {
        var (fur, dark, light) = Furs.TryGetValue(look.Fur, out var f) ? f : Furs[FurColor.BlueGrey];
        bool lightFur = look.Fur is FurColor.Cream or FurColor.Snow;
        uint marking = look.Pattern == CatPattern.Tabby ? dark : fur;
        uint sock = look.Pattern != CatPattern.Socks ? fur : look.Fur == FurColor.Snow ? dark : White;
        uint patch = lightFur ? GingerPatch : Cream;

        return new Dictionary<char, uint>
        {
            ['k'] = 0xFF2A2433,
            ['f'] = fur,
            ['d'] = marking,
            ['t'] = marking,
            ['s'] = sock,
            ['a'] = look.Pattern == CatPattern.Patches ? patch : fur,
            ['b'] = look.Pattern == CatPattern.Patches ? patch : marking,
            ['l'] = light,
            ['c'] = 0xFFF4EADD,
            ['p'] = 0xFFF2A0B2,
            ['g'] = 0xFF6CD09A,
            ['w'] = White,
            ['r'] = 0xFFE0564F,
            ['y'] = 0xFFF5C542,
            ['h'] = 0xFFE5484D,
            ['z'] = 0xFF7FB2F0,
            ['q'] = 0xFF8FD0F5,
        };
    }

    private static readonly Dictionary<CatPose, string[]> Frames = new()
    {
        [CatPose.WalkA] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            "....kk.......kfbabfffffk......",
            "...kddk.....kfllaaffffffk.....",
            "...kdk......kflaaaffffffk.....",
            "...ktk......kfffffffkgwkfk....",
            "....kfk.....kfffffffkggkfk....",
            "....kfk.....kffffffffccccpk...",
            ".....ktk....kfffffffcccckk....",
            ".....kfk..kkffffaaafccck......",
            ".....kfdkkbffftfakrrryrk......",
            "......kaabbbftffakrykffk......",
            "......kaabaaftddftffffk.......",
            "......kabaaatffftfffffk.......",
            "......kfbaaftcccccccffk.......",
            ".......kkfffkkkkkkkffkk.......",
            ".......ksk.ksk...ksk.ksk......",
            ".......ksk.ksk...ksk.ksk......",
            ".......kck.kck...kck.kck......",
        },
        [CatPose.WalkB] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            "....kk.......kfbabfffffk......",
            "...kddk.....kfllaaffffffk.....",
            "...kdk......kflaaaffffffk.....",
            "...ktk......kfffffffkgwkfk....",
            "....kfk.....kfffffffkggkfk....",
            "....kfk.....kffffffffccccpk...",
            ".....ktk....kfffffffcccckk....",
            ".....kfk..kkffffaaafccck......",
            ".....kfdkkbffftfakrrryrk......",
            "......kaabbbftffakrykffk......",
            "......kaabaaftddftffffk.......",
            "......kabaaatffftfffffk.......",
            "......kfbaaftcccccccffk.......",
            ".......kkfffkkkkkkkffkk.......",
            "......ksk..ksk....ksk.ksk.....",
            ".....ksk....ksk..ksk...ksk....",
            ".....kck....kck..kck...kck....",
        },
        [CatPose.Sit] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkgwkfk....",
            "............kfffffffkggkfk....",
            "............kffffffffccccpk...",
            ".............kffffffcccckk....",
            ".............kaaakrrryrrk.....",
            "............kfbaaftkykccck....",
            "...........kftaaatfffkcccck...",
            "..........kfbbafftffffkccck...",
            ".........kfabbbatffffkfccck...",
            ".........kfabaaatfffksskssk...",
            ".........kfbaaabffftksskssk...",
            "....kk...kftaaatfffkfskssk....",
            "...kddkkkkffffffffkcckcck.....",
            "....kkdddddkkkkkkkkkkkkkk.....",
        },
        [CatPose.SitBlink] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkffkfk....",
            "............kfffffffkkkkfk....",
            "............kffffffffccccpk...",
            ".............kffffffcccckk....",
            ".............kaaakrrryrrk.....",
            "............kfbaaftkykccck....",
            "...........kftaaatfffkcccck...",
            "..........kfbbafftffffkccck...",
            ".........kfabbbatffffkfccck...",
            ".........kfabaaatfffksskssk...",
            ".........kfbaaabffftksskssk...",
            "....kk...kftaaatfffkfskssk....",
            "...kddkkkkffffffffkcckcck.....",
            "....kkdddddkkkkkkkkkkkkkk.....",
        },
        [CatPose.NapA] = new[]
        {
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            ".....zzzz.....................",
            ".......z......................",
            "......z.......................",
            ".....zzzz.....................",
            "..............................",
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".....kkkkkkkkkfdabaffffk......",
            "....ktfbbbfdftllaaafffffk.....",
            "...ktfaabaaftflfaaafffffk.....",
            "...ktfaabaaftfffffffkffkfk....",
            "...kffabaaatafffffffkkkkfk....",
            "...kfffbaafbaafffffffccccpk...",
            "...kddddfftfaffffkkkcckcck....",
            "....kkkkkkkkkkkkkkkkkkkkkk....",
        },
        [CatPose.NapB] = new[]
        {
            "..............................",
            "..............................",
            ".....zzzz.....................",
            ".......z......................",
            "......z.......................",
            ".....zzzz.....................",
            "..............................",
            "..............................",
            "..............................",
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".....kkkkkkkkkfdabaffffk......",
            "....ktfbbbfdftllaaafffffk.....",
            "...ktfaabaaftflfaaafffffk.....",
            "...ktfaabaaftfffffffkffkfk....",
            "...kffabaaatafffffffkkkkfk....",
            "...kfffbaafbaafffffffccccpk...",
            "...kddddfftfaffffkkkcckcck....",
            "....kkkkkkkkkkkkkkkkkkkkkk....",
        },
        [CatPose.PettedA] = new[]
        {
            "...............k....k.........",
            ".....hh.hh....kpk..kpk........",
            "....hhhhhhh...kppkkkppk.......",
            ".....hhhhh...kfbabfffffk......",
            "......hhh...kfllaaffffffk.....",
            ".......h....kflaaaffffffk.....",
            "............kffffffffkkffk....",
            "............kfffffffkffkfk....",
            "............kffffffffccccpk...",
            ".............kffffffcccckk....",
            ".............kaaakrrryrrk.....",
            "............kfbaaftkykccck....",
            "...........kftaaatfffkcccck...",
            "..........kfbbafftffffkccck...",
            ".........kfabbbatffffkfccck...",
            ".........kfabaaatfffksskssk...",
            ".........kfbaaabffftksskssk...",
            "....kk...kftaaatfffkfskssk....",
            "...kddkkkkffffffffkcckcck.....",
            "....kkdddddkkkkkkkkkkkkkk.....",
        },
        [CatPose.PettedB] = new[]
        {
            ".....hh.hh.....k....k.........",
            "....hhhhhhh...kpk..kpk........",
            ".....hhhhh....kppkkkppk.......",
            "......hhh....kfbabfffffk......",
            ".......h....kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kffffffffkkffk....",
            "............kfffffffkffkfk....",
            "............kffffffffccccpk...",
            ".............kffffffcccckk....",
            ".............kaaakrrryrrk.....",
            "............kfbaaftkykccck....",
            "...........kftaaatfffkcccck...",
            "..........kfbbafftffffkccck...",
            ".........kfabbbatffffkfccck...",
            ".........kfabaaatfffksskssk...",
            ".........kfbaaabffftksskssk...",
            "....kk...kftaaatfffkfskssk....",
            "...kddkkkkffffffffkcckcck.....",
            "....kkdddddkkkkkkkkkkkkkk.....",
        },
        [CatPose.Dangle] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkgwkfk....",
            "............kfffffffkggkfk....",
            "............kffffffffccccpk...",
            ".............kffffffcccckk....",
            ".............kfffkrrryrrk.....",
            "..............kffftffccck.....",
            ".............kffabaffccck.....",
            ".............kfaabaafccck.....",
            ".............kfbbaaatfffk.....",
            ".............kfabaaatfffk.....",
            ".............kftaaatfffk......",
            "............kfkkffftsfksk.....",
            "............kfkkckckckkck.....",
            "............kdk.k.k.k..k......",
        },
        [CatPose.HeldBelly] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkgwkfk....",
            "............kfffffffkggkfk....",
            "............kffffffffccccpk...",
            "............kfffffffcccckk....",
            "..........kkffffaaafccck......",
            ".......kkkbffftfakrrryrk......",
            "......kaabbbftffakrykffk......",
            "......kaabaaftddftffffk.......",
            "......kabaaatffftfffffk.......",
            ".....kffbaaftcccccccffk.......",
            ".....kffkfffkkkkkkkffkk.......",
            ".....kskskkksk...kskkksk......",
            ".....kdksk.ksk...ksk.ksk......",
            "......kkck.kck...kck.kck......",
        },
        [CatPose.Leap] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            ".....k......kflaaaffffffk.....",
            "....kdk.....kfffffffkgwkfk....",
            "....kdk.....kfffffffkggkfk....",
            ".....kfk....kffffffffccccpk...",
            ".....kfk....kfffffffcccckk....",
            "......kfk.kkffffaaafccck......",
            ".......kfkbafftfakrrryrk......",
            "......kfabbbatffabryfffkkkk...",
            "...kkkkfabaaatddftfffffsssc...",
            "...cssffbaaabffftffffffsssc...",
            "...cssfftaaatcccccffffkkkkk...",
            "...kkkkkkkkkkkkkkkkkkk........",
            "..............................",
            "..............................",
            "..............................",
        },
        [CatPose.CrouchA] = new[]
        {
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".....kkkkkkkkkfdabaffffk......",
            "....ktfbbbfdftllaaafffffk.....",
            "...ktfaabaaftflfaaafffffk.....",
            "...ktfaabaaftfffffffkgwkfk....",
            "...kffabaaatafffffffkggkfk....",
            "...kfffbaafbaafffffffccccpk...",
            "...kddddfftfaffffkkkcckcck....",
            "....kkkkkkkkkkkkkkkkkkkkkk....",
        },
        [CatPose.CrouchB] = new[]
        {
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "...............k....k.........",
            "..............kpk..kpk........",
            ".....kkkkkkk..kppkkkppk.......",
            "....kffdddfdkkfdabaffffk......",
            "...kftfabbffftllaaafffffk.....",
            "...ktfaabaaftflfaaafffffk.....",
            "...ktfabbaaftfffffffkgwkfk....",
            "...kffabaaadafffffffkggkfk....",
            "...kdddbaafbaafffffffccccpk...",
            "....kkkkkkkkaffffkkkcckcck....",
            "....kkkkkkkkkkkkkkkkkkkkkk....",
        },
        [CatPose.ScratchA] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkffkfk....",
            "............kfffffffkkkkfk....",
            ".........cc.kffffffffccccpk...",
            "........kssk.kffffffcccckk....",
            "........kssk.kaaakrrryrrk.....",
            "........ksskkfbaaftkykccck....",
            ".......kffkkftaaatfffkcccck...",
            ".......kffkfbbafftffffkccck...",
            ".......kffkabbbatffffkfccck...",
            ".......kffkabaaatfffksskssk...",
            "........kkfbaaabffftksskssk...",
            "....kk...kftaaatfffkfskssk....",
            "...kddkkkkffffffffkcckcck.....",
            "....kkdddddkkkkkkkkkkkkkk.....",
        },
        [CatPose.ScratchB] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkffkfk....",
            "............kfffffffkkkkfk....",
            "............kffffffffccccpk...",
            ".........cc..kffffffcccckk....",
            "........kssk.kaaakrrryrrk.....",
            "........ksskkfbaaftkykccck....",
            ".......kffkkftaaatfffkcccck...",
            ".......kffkfbbafftffffkccck...",
            ".......kffkabbbatffffkfccck...",
            ".......kffkabaaatfffksskssk...",
            "........kkfbaaabffftksskssk...",
            "....kk...kftaaatfffkfskssk....",
            "...kddkkkkffffffffkcckcck.....",
            "....kkdddddkkkkkkkkkkkkkk.....",
        },
        [CatPose.Bat] = new[]
        {
            ".............k....k...........",
            "............kpk..kpk..........",
            "............kppkkkppk.........",
            "...........kfbabfffffk........",
            "..........kfllaaffffffk.......",
            "..........kflaaaffffffk.......",
            "..........kfffffffkgwkfk......",
            "..........kfffffffkggkfk......",
            "..........kffffffffccccpk.....",
            "...........kffffffcccckk......",
            "...........kaaakrrryrrk..k....",
            "..........kfbabffkykccckkck...",
            ".........kffabafftfkcckssck...",
            "........ktbbatffftffkkfskk....",
            ".......ktabbbafftffkkffkk.....",
            ".......ktababafftfksskk.......",
            ".......kfbababftffkssk........",
            "...k...kffabafftfkfskk........",
            "...dkkkkffffffffkcckk.........",
            "...kdddddkkkkkkkkkkkkkk.......",
        },
        [CatPose.LookUp] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffkgwkk.....",
            "............kfffffffkggkfk....",
            "............kffffffffffffk....",
            "............kffffffffccccpk...",
            ".............kffffffcccckk....",
            ".............kaaakrrryrrk.....",
            "............kfbaaftkykccck....",
            "...........kftaaatfffkcccck...",
            "..........kfbbafftffffkccck...",
            ".........kfabbbatffffkfccck...",
            ".........kfabaaatfffksskssk...",
            ".........kfbaaabffftksskssk...",
            "....kk...kftaaatfffkfskssk....",
            "...kddkkkkffffffffkcckcck.....",
            "....kkdddddkkkkkkkkkkkkkk.....",
        },
        [CatPose.FallA] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            "....kk.......kfbabfffffk......",
            "...kddk.....kfllaaffffffk.....",
            "...kdk......kflaaaffffffk.....",
            "...kfk......kfffffffkgwkfk....",
            "....kfk.....kfffffffkggkfk....",
            "....kfk.....kffffffffccccpk...",
            ".....kfk....kfffffffcccckk....",
            ".....kfk..kkffffaaafccck......",
            ".....kfdkkbffftfakrrryrk......",
            "......kaabbbftffakrykffk......",
            "......kaabaaftddftffffk.......",
            "......kabaaatffftfffffk.......",
            "......kfbaaftcccccccffk.......",
            ".......kkffffccccfffkk........",
            ".........ksssskksskssk........",
            ".......kkssksskksskkssk.......",
            "......kckkk.kckckk..kkck......",
        },
        [CatPose.FallB] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            "....kk.......kfbabfffffk......",
            "...kddk.....kfllaaffffffk.....",
            "...kdk......kflaaaffffffk.....",
            "...kfk......kfffffffkgwkfk....",
            "....kfk.....kfffffffkggkfk....",
            "....kfk.....kffffffffccccpk...",
            ".....kfk....kfffffffcccckk....",
            ".....kfk..kkffffaaafccck......",
            ".....kfdkkbffftfakrrryrk......",
            "......kaabbbftffakrykffk......",
            "......kaabaaftddftffffk.......",
            "......kabaaatffftfffffk.......",
            "......kfbaaftcccccccffk.......",
            ".......kkffffccccfffkkkk......",
            ".....kkssssksskkksskssssk.....",
            "....kckkkkkssk..ksskkkkkck....",
            ".....k....kck....kck....k.....",
        },
        [CatPose.Land] = new[]
        {
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".....kkkkkkkkkfdabaffffk......",
            "....ktfbbbfdftllaaafffffk.....",
            "...ktfaabaaftflfaaafffffk.....",
            "...ktfaabaaftfffffffkffkfk....",
            "...kffabaaatafffffffkkkkfk....",
            "...kfffbaafbaafffffffccccpk...",
            "...kddddfftfaffffkkkcckcck....",
            "....kkkkkkkkkkkkkkkkkkkkkk....",
        },
        [CatPose.Drowsy] = new[]
        {
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".....kkkkkkkkkfdabaffffk......",
            "....ktfbbbfdftllaaafffffk.....",
            "...ktfaabaaftflfaaafffffk.....",
            "...ktfaabaaftfffffffkkkkfk....",
            "...kffabaaatafffffffkggkfk....",
            "...kfffbaafbaafffffffccccpk...",
            "...kddddfftfaffffkkkcckcck....",
            "....kkkkkkkkkkkkkkkkkkkkkk....",
        },
        [CatPose.Stretch] = new[]
        {
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            ".....k........................",
            "....kfkk.......k....k.........",
            "...kfffdkkk...kpk..kpk........",
            "...kffffddfkk.kppkkkppk.......",
            "...kffffdffdfkfdabaffffk......",
            "...kftfbbbffftllaaafffffk.....",
            "...kddabbaaftflfaaafffffk.....",
            "....kkbbbaaftfffffffkffkfk....",
            "......kkaaadafffffffkkkkfk....",
            "........kkkbaafffffffccccpk...",
            "...........kkffffkkkcccccc....",
            ".............kkkkkkkkkkkkk....",
        },
        [CatPose.Yawn] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkffkfk....",
            "............kfffffffkkkkfk....",
            "............kffffffffccckpk...",
            ".............kffffffccckpk....",
            ".............kaaakrrryrrk.....",
            "............kfbaaftkykccck....",
            "...........kftaaatfffkcccck...",
            "..........kfbbafftffffkccck...",
            ".........kfabbbatffffkfccck...",
            ".........kfabaaatfffksskssk...",
            ".........kfbaaabffftksskssk...",
            "....kk...kftaaatfffkfskssk....",
            "...kddkkkkffffffffkcckcck.....",
            "....kkdddddkkkkkkkkkkkkkk.....",
        },
        [CatPose.SitTail] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkgwkfk....",
            "............kfffffffkggkfk....",
            "............kffffffffccccpk...",
            ".............kffffffcccckk....",
            ".............kaaakrrryrrk.....",
            "............kfbaaftkykccck....",
            "...........kftaaatfffkcccck...",
            "..........kfbbafftffffkccck...",
            ".....k...kfabbbatffffkfccck...",
            "....kdk..kfabaaatfffksskssk...",
            "...kdk...kfbaaabffftksskssk...",
            "...kdkk..kftaaatfffkfskssk....",
            "....kddkkkffffffffkcckcck.....",
            ".....kdddddkkkkkkkkkkkkkk.....",
        },
        [CatPose.GroomA] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkffkfk....",
            "............kfffffffkkkkfk....",
            "............kffffffffccccpk...",
            ".............kffffffcccckpk...",
            ".............kaaakrrryrkcck...",
            "............kfbaaftkykcssk....",
            "...........kftaaatfffkcssck...",
            "..........kfbbafftffffkssck...",
            ".........kfabbbatffffkfccck...",
            ".........kfabaaatfffksskcck...",
            ".........kfbaaabffftksskcck...",
            "....kk...kftaaatfffkfskcck....",
            "...kddkkkkffffffffkcckkkk.....",
            "....kkdddddkkkkkkkkkkkkkk.....",
        },
        [CatPose.GroomB] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffkkkk....",
            "............kfffffffkkccck....",
            "............kfffffffkkccck....",
            "............kffffffffckssk....",
            ".............kffffffcckssk....",
            ".............kaaakrrrkssk.....",
            "............kfbaaftkykssck....",
            "...........kftaaatfffksscck...",
            "..........kfbbafftfffksscck...",
            ".........kfabbbatffffkfccck...",
            ".........kfabaaatfffksskcck...",
            ".........kfbaaabffftksskcck...",
            "....kk...kftaaatfffkfskcck....",
            "...kddkkkkffffffffkcckkkk.....",
            "....kkdddddkkkkkkkkkkkkkk.....",
        },
        [CatPose.Loaf] = new[]
        {
            "..............................",
            "..............................",
            "..............................",
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkgwkfk....",
            "............kfffffffkggkfk....",
            "............kffffffffccccpk...",
            ".....kkkkkkkfkffffffcccckk....",
            "....ktfbbbfdfkaaakrrryrrk.....",
            "...ktfaabaafffffffffffffk.....",
            "...ktfaabaafffffffffcccck.....",
            "...kffabaaatffffffffcccck.....",
            "...kfffbaafbffffffffcccck.....",
            "...kddddfftfffffffffcccck.....",
            "...kkkkkkkkkkkkkkkkkkkkkkk....",
        },
        [CatPose.LoafBlink] = new[]
        {
            "..............................",
            "..............................",
            "..............................",
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkffkfk....",
            "............kfffffffkkkkfk....",
            "............kffffffffccccpk...",
            ".....kkkkkkkfkffffffcccckk....",
            "....ktfbbbfdfkaaakrrryrrk.....",
            "...ktfaabaafffffffffffffk.....",
            "...ktfaabaafffffffffcccck.....",
            "...kffabaaatffffffffcccck.....",
            "...kfffbaafbffffffffcccck.....",
            "...kddddfftfffffffffcccck.....",
            "...kkkkkkkkkkkkkkkkkkkkkkk....",
        },
        [CatPose.BellyA] = new[]
        {
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "........kk..kk................",
            ".....kkkcckkcckk....k.........",
            "....kcckffkkffkpk..kpk........",
            "....kffkffkffkkppkkkppk.......",
            "....kffkffkffkfdabaffffk......",
            ".....kkkkkfkkkllaaafffffk.....",
            "....kffccccccfffaaafffffk.....",
            "...kfccccccccccfffffkgwkfk....",
            "...kffftffftffffffffkggkfk....",
            "...dffftffftfffffffffccccpk...",
            "...dkftffftffffffkkkcckcck....",
            "...kkkkkkkkkkkkkkkkkkkkkkk....",
        },
        [CatPose.BellyB] = new[]
        {
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "....kk........................",
            "...kcck.kk..kk.k....k.........",
            "...kffkkcckkcckpk..kpk........",
            "...kffkkffkkffkppkkkppk.......",
            "....kffkffkffkfdabaffffk......",
            ".....kkkkkfkkkllaaafffffk.....",
            "....kffccccccfffaaafffffk.....",
            "...kfccccccccccfffffkgwkfk....",
            "...kffftffftffffffffkggkfk....",
            "...kffftffftfffffffffccccpk...",
            "...dkftffftffffffkkkcckcck....",
            "...dkkkkkkkkkkkkkkkkkkkkkk....",
        },
        [CatPose.Startle] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".....k.......kfbabfffffk......",
            "....kfk.....kfllaaffffffk.....",
            "...kfffk....kflaaaffffffk.....",
            "...kfdffk...kfffffffkwwkfk....",
            "...kfdfk....kfffffffkwgkfk....",
            "...kffffk...kffffffffccccpk...",
            "...kfdfk.....kffffffcccckk....",
            "...kfdffk....kaaakrrryrrk.....",
            "...kfffk....kfbaaftkykccck....",
            "...kfdffk..kftaaatfffkcccck...",
            "...kfdfk..kfbbafftffffkccck...",
            "...kffffkkfabbbatffffkfccck...",
            "...kfdfk.kfabaaatfffksskssk...",
            "...kfdffkkfbaaabffftksskssk...",
            "...kfffkkkftaaatfffkfskssk....",
            "...kfffffkffffffffkcckcck.....",
            "....kkkkkkkkkkkkkkkkkkkkk.....",
        },
        [CatPose.Curl] = new[]
        {
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..............................",
            "..................k...k.......",
            ".................kfk.kfk......",
            "...........kkkkkkkpk.kpk......",
            "........kkkffftffffkkkkk......",
            ".......kfbaaftffftffffffk.....",
            "......kfabaaatffftffffffk.....",
            ".....kffbaaabffftffkkfkkfk....",
            ".....kffbaaabffftffffffffk....",
            ".....kftfaabffftfffffccfp.....",
            "....kdftffftffftfffffcffk.....",
            "....kddffftffftffffffffk......",
            ".....kddddddddddddddddk.......",
        },
        [CatPose.RunA] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkgwkfk....",
            "...k........kfffffffkggkfk....",
            "..kdkk......kffffffffccccpk...",
            "...kdfkk....kfffffffcccckk....",
            "....kkffk.kkffffaaafccck......",
            "......kkfkbffftfakrrryrk......",
            ".......kkkbbftffakrykffk......",
            "......kaabaaftddftffffk.......",
            "......kabaaatffftfffffk.......",
            "......kfbaaftcccccccffk.......",
            ".....kksssskkkkkkksssskk......",
            "...kksskssk.......kssksskk....",
            "..kcckkcck.........kcckkcck...",
            "...kk..kk...........kk..kk....",
        },
        [CatPose.RunB] = new[]
        {
            "..............................",
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkgwkfk....",
            "...k........kfffffffkggkfk....",
            "..kdkk......kffffffffccccpk...",
            "...kdfkk....kfffffffcccckk....",
            "....kkffk.kkffffaaafccck......",
            "......kkfkbffftfakrrryrk......",
            ".......kkkbbftffakrykffk......",
            "......kaabaaftddftffffk.......",
            "......kabaaatffftfffffk.......",
            "......kfbaaftcccccccffk.......",
            ".......ksssskkkkkssssk........",
            "........kkcccckksskssk........",
            "..........kkkkkcckkcck........",
        },
        [CatPose.RunC] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkgwkfk....",
            "...k........kfffffffkggkfk....",
            "..kdkk......kffffffffccccpk...",
            "...kdfkk....kfffffffcccckk....",
            "....kkffk.kkffffaaafccck......",
            "......kkfkbffftfakrrryrk......",
            ".......kkkbbftffakrykffk......",
            "......kaabaaftddftffffk.......",
            "......kabaaatffftfffffk.......",
            "......kfbaaftcccccccffk.......",
            ".......ksssskkkkkkssssk.......",
            "........kssssk..kssssk........",
            ".........kcccckkcccck.........",
            "..........kkkk..kkkk..........",
        },
        [CatPose.RunD] = new[]
        {
            "..............................",
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkgwkfk....",
            "...k........kfffffffkggkfk....",
            "..kdkk......kffffffffccccpk...",
            "...kdfkk....kfffffffcccckk....",
            "....kkffk.kkffffaaafccck......",
            "......kkfkbffftfakrrryrk......",
            ".......kkkbbftffakrykffk......",
            "......kaabaaftddftffffk.......",
            "......kabaaatffftfffffkkk.....",
            "......kfbaaftcccccccfsssskk...",
            "......kssksskkkkkkksssskkcck..",
            "......kssssk.......kkkkcckk...",
            ".....kcccck............kk.....",
        },
        [CatPose.SquatA] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkgwkfk....",
            ".....kk.....kfffffffkggkfk....",
            "....kddk....kffffffffccccpk...",
            "....kdtk.....kffffffcccckk....",
            ".....kddk....kaaakrrryrrk.....",
            ".....ktdk...kfbaaftkykccck....",
            "......kddk.kftaaatfffkcccck...",
            "......kdtdffbbafftffffkccck...",
            ".......kddfabbbatffffkfccck...",
            "........kdfabaaatfffksskssk...",
            ".........kfbaaabffftksskssk...",
            ".........kftaaatfffkfskssk....",
            "..........kkkkkssckcckcck.....",
            "..............kkkkkkkkkkk.....",
        },
        [CatPose.SquatB] = new[]
        {
            "...............k....k.........",
            "..............kpk..kpk........",
            "..............kppkkkppk.......",
            ".............kfbabfffffk......",
            "............kfllaaffffffk.....",
            "............kflaaaffffffk.....",
            "............kfffffffkffkfk....",
            "...kk.......kfffffffkkkkfk....",
            "...kddk.....kffffffffccccpk...",
            "....kdtk.....kffffffcccckk....",
            ".....kddk....kaaakrrryrrk.....",
            ".....ktdk...kfbaaftkykccck....",
            "......kddk.kftaaatfffkcccck...",
            "......kdtdffbbafftffffkccck...",
            ".......kddfabbbatffffkfccck...",
            "........kdfabaaatfffksskssk...",
            ".........kfbaaabffftksskssk...",
            ".........kftaaatfffkfskssk....",
            "..........kkkkkssckcckcck.....",
            "..............kkkkkkkkkkk.....",
        },
    };

    public static IReadOnlyList<string> Rows(CatPose pose) => Frames[Drawn(Frames, pose)];

    /// <summary>A designed buddy's grid for a pose; the original cat's grids are <see cref="Rows(CatPose)"/>.</summary>
    public static IReadOnlyList<string> Rows(CatBreed breed, CatPose pose)
    {
        if (breed == CatBreed.Original)
            return Rows(pose);
        var frames = CatBreedArt.All[breed].Frames;
        return frames[Drawn(frames, pose)];
    }

    /// <summary>
    /// The nearest pose a buddy has art for. Only dogs have the bone poses; a cat asked for one shows the plain pose it is
    /// built on, so nothing ever goes blank.
    /// </summary>
    private static CatPose Drawn<T>(IReadOnlyDictionary<CatPose, T> frames, CatPose pose) =>
        frames.ContainsKey(pose) ? pose : pose switch
        {
            CatPose.CarryA => CatPose.WalkA,
            CatPose.CarryB => CatPose.WalkB,
            CatPose.ChewA => CatPose.NapA,
            CatPose.ChewB => CatPose.Drowsy,
            CatPose.Toss => CatPose.LookUp,
            CatPose.PlayBow => CatPose.Stretch,
            CatPose.PeckA => CatPose.CrouchA,
            CatPose.PeckB => CatPose.CrouchB,
            CatPose.SingA => CatPose.Yawn,
            CatPose.SingB => CatPose.LookUp,
            CatPose.FlapA => CatPose.Stretch,
            _ => CatPose.Sit,
        };

    /// <summary>A designed cat's colours; the original cat's come from <see cref="ColorsFor"/>.</summary>
    public static IReadOnlyDictionary<char, uint> BreedColors(CatBreed breed) => CatBreedArt.All[breed].Colors;

    /// <summary>A sweat drop beside the head, shown when the PC is busy. Only poses with the head in the usual place get one.</summary>
    private static readonly (int X, int Y)[] SweatDrop = { (11, 1), (10, 2), (11, 2), (12, 2), (10, 3), (11, 3), (12, 3), (11, 4) };

    /// <summary>Top-left of the drop's box; a designed cat's sweat spot says where that corner goes.</summary>
    private const int SweatLeft = 10, SweatTop = 1;

    private static readonly HashSet<CatPose> SweatPoses = new()
    {
        CatPose.WalkA, CatPose.WalkB, CatPose.Sit, CatPose.SitBlink, CatPose.LookUp,
        CatPose.SitTail, CatPose.RunA, CatPose.RunB, CatPose.RunC, CatPose.RunD,
    };

    /// <summary>Bubble size meaning "bursting".</summary>
    public const int BubblePop = -1;

    private const uint BubbleEdge = 0xFF8FC9EE;
    private const uint BubbleFill = 0xFFC9E9FA;
    private const uint BubbleShine = 0xFFF2FBFF;

    /// <summary>Just past the nose tip, where a snot bubble hangs, for poses with the eyes shut.</summary>
    private static readonly Dictionary<CatPose, (int X, int Y)> Nose = new()
    {
        [CatPose.SitBlink] = (27, 8),
        [CatPose.NapA] = (27, 17),
        [CatPose.NapB] = (27, 17),
        [CatPose.Drowsy] = (27, 17),
        [CatPose.Curl] = (26, 16),
    };

    /// <summary>Bubble pixels by size, as offsets from the nose spot (x right, y up).</summary>
    private static readonly Dictionary<int, (int Dx, int Dy, uint Color)[]> Bubbles = new()
    {
        [1] = new[] { (0, 0, BubbleFill) },
        [2] = new[] { (0, 1, BubbleShine), (1, 1, BubbleEdge), (0, 0, BubbleEdge), (1, 0, BubbleFill) },
        [3] = new[]
        {
            (1, 2, BubbleEdge),
            (0, 1, BubbleEdge), (1, 1, BubbleShine), (2, 1, BubbleEdge),
            (1, 0, BubbleEdge), (0, 0, BubbleFill), (2, 0, BubbleFill),
        },
        [BubblePop] = new[] { (0, 2, BubbleEdge), (2, 2, BubbleEdge), (1, 1, BubbleShine), (0, 0, BubbleEdge), (2, 0, BubbleEdge) },
    };

    /// <summary>
    /// The Christmas hat, facing right with the tip flopped back over the head and a bobble at the back, drawn over the ears.
    /// The same art is in tools/cat-art/hat.py, which works out where it sits on the designed buddies. Birds wear a smaller one.
    /// k = outline, r = red, R = red shade, w = white, W = white shade.
    /// </summary>
    private static readonly string[] BigHat =
    {
        "....kkkkk...",
        "kkkkrrrrrRk.",
        "kwwkrrrrrrRk",
        "kwWkwwwwwwwk",
    };

    private static readonly string[] SmallHat =
    {
        "...kkkkk..",
        "kkkkrrrrRk",
        "kwWkwwwwwk",
    };

    private static readonly Dictionary<char, uint> HatColors = new()
    {
        ['k'] = 0xFF5A1F24,
        ['r'] = 0xFFD93B3B,
        ['R'] = 0xFFA8272E,
        ['w'] = 0xFFFBF8F2,
        ['W'] = 0xFFD9D6DE,
    };

    /// <summary>
    /// Top-left of the hat on the original cat: the brim over the top of the head, between the ears. A row of -1 lets the hat's
    /// top outline go past the frame edge when there is no room above the head.
    /// </summary>
    private static readonly Dictionary<CatPose, (int X, int Y)> Hat = new()
    {
        [CatPose.WalkA] = (10, 0),
        [CatPose.WalkB] = (10, 0),
        [CatPose.Sit] = (10, 0),
        [CatPose.SitBlink] = (10, 0),
        [CatPose.NapA] = (10, 9),
        [CatPose.NapB] = (10, 9),
        [CatPose.PettedA] = (10, 0),
        [CatPose.PettedB] = (10, 0),
        [CatPose.Dangle] = (10, 0),
        [CatPose.HeldBelly] = (10, 0),
        [CatPose.Leap] = (10, 0),
        [CatPose.CrouchA] = (10, 9),
        [CatPose.CrouchB] = (10, 9),
        [CatPose.ScratchA] = (10, 0),
        [CatPose.ScratchB] = (10, 0),
        [CatPose.Bat] = (8, 0),
        [CatPose.LookUp] = (10, 0),
        [CatPose.FallA] = (10, 0),
        [CatPose.FallB] = (10, 0),
        [CatPose.Land] = (10, 9),
        [CatPose.Drowsy] = (10, 9),
        [CatPose.Stretch] = (10, 9),
        [CatPose.Yawn] = (10, 0),
        [CatPose.SitTail] = (10, 0),
        [CatPose.GroomA] = (10, 0),
        [CatPose.GroomB] = (10, 0),
        [CatPose.Loaf] = (10, 3),
        [CatPose.LoafBlink] = (10, 3),
        [CatPose.BellyA] = (10, 9),
        [CatPose.BellyB] = (10, 9),
        [CatPose.Startle] = (10, 0),
        [CatPose.Curl] = (13, 9),
        [CatPose.RunA] = (10, 0),
        [CatPose.RunB] = (10, 1),
        [CatPose.RunC] = (10, 0),
        [CatPose.RunD] = (10, 1),
        [CatPose.SquatA] = (10, 0),
        [CatPose.SquatB] = (10, 0),
    };

    /// <summary>Where the hat goes on a buddy in a pose, if it wears one there, and which hat.</summary>
    public static (int X, int Y, IReadOnlyList<string> Art)? HatSpot(CatBreed breed, CatPose pose)
    {
        if (breed == CatBreed.Original)
        {
            pose = Drawn(Frames, pose);
            return Hat.TryGetValue(pose, out var spot) ? (spot.X, spot.Y, BigHat) : null;
        }
        if (!CatBreedArt.All.TryGetValue(breed, out var art))
            return null;
        pose = Drawn(art.Frames, pose);
        return art.Hat.TryGetValue(pose, out var at) ? (at.X, at.Y, Buddies.SpeciesOf(breed) == Species.Bird ? SmallHat : BigHat) : null;
    }

    private static void AddHat(uint[] pixels, CatLook look, CatPose pose)
    {
        if (!look.ChristmasHat || HatSpot(look.Breed, pose) is not { } hat)
            return;
        for (int y = 0; y < hat.Art.Count; y++)
            for (int x = 0; x < hat.Art[y].Length; x++)
            {
                int px = hat.X + x, py = hat.Y + y;
                if (px is >= 0 and < Width && py is >= 0 and < Height && HatColors.TryGetValue(hat.Art[y][x], out var c))
                    pixels[py * Width + px] = c;
            }
    }

    /// <summary>The frame as ARGB pixels, row by row.</summary>
    /// <param name="bubble">Snot bubble size from <see cref="CatAnimation.SnotBubble"/>; ignored on poses with open eyes.</param>
    public static uint[] Argb(CatPose pose, CatLook look = default, bool sweaty = false, int bubble = 0)
    {
        if (look.Breed != CatBreed.Original && CatBreedArt.All.TryGetValue(look.Breed, out var art))
        {
            var drawn = BreedArgb(art, pose, sweaty, bubble);
            AddHat(drawn, look, pose);
            return drawn;
        }

        var colors = ColorsFor(look);
        pose = Drawn(Frames, pose);
        var pixels = ToArgb(Frames[pose], colors, 0, 0, Width, Height);
        if (sweaty && SweatPoses.Contains(pose))
            foreach (var (x, y) in SweatDrop)
                pixels[y * Width + x] = colors['q'];
        AddBubble(pixels, bubble, Nose.TryGetValue(pose, out var nose) ? nose : null);
        AddHat(pixels, look, pose);
        return pixels;
    }

    private static uint[] BreedArgb(BreedFrames art, CatPose pose, bool sweaty, int bubble)
    {
        pose = Drawn(art.Frames, pose);
        var pixels = ToArgb(art.Frames[pose], art.Colors, 0, 0, Width, Height);
        if (sweaty && art.Sweat.TryGetValue(pose, out var spot))
            foreach (var (x, y) in SweatDrop)
                pixels[(spot.Y + y - SweatTop) * Width + spot.X + x - SweatLeft] = Palette['q'];
        AddBubble(pixels, bubble, art.Nose.TryGetValue(pose, out var nose) ? nose : null);
        return pixels;
    }

    private static void AddBubble(uint[] pixels, int bubble, (int X, int Y)? spot)
    {
        if (spot is { } nose && Bubbles.TryGetValue(bubble, out var dots))
            foreach (var (dx, dy, color) in dots)
                pixels[(nose.Y - dy) * Width + nose.X + dx] = color;
    }

    /// <summary>A 16x16 icon: the head from the sitting frame (hat and all), centred vertically.</summary>
    public static uint[] IconArgb(CatLook look = default)
    {
        const int rows = 12;
        var (left, headTop) = look.Breed != CatBreed.Original && CatBreedArt.All.TryGetValue(look.Breed, out var art)
            ? (art.IconLeft, art.IconTop)
            : (11, 0);
        if (look.ChristmasHat && HatSpot(look.Breed, CatPose.Sit) is { } hat)
            headTop = Math.Clamp(hat.Y, 0, headTop);   // take the top of the hat in too
        var frame = Argb(CatPose.Sit, look);
        var icon = new uint[IconSize * IconSize];
        int top = (IconSize - rows) / 2;
        for (int y = 0; y < rows; y++)
            Array.Copy(frame, (headTop + y) * Width + left, icon, (top + y) * IconSize, IconSize);
        return icon;
    }

    private static uint[] ToArgb(string[] rows, IReadOnlyDictionary<char, uint> colors, int left, int top, int width, int height)
    {
        var pixels = new uint[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = colors.TryGetValue(rows[top + y][left + x], out var c) ? c : 0u;
        return pixels;
    }
}
