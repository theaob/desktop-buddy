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
    Shiba, Poodle, GreyTabby, Budgie, OrangeTabby,
}

/// <summary>What kind of animal a buddy is, which decides what it gets up to and what it says.</summary>
public enum Species { Cat, Dog, Bird }

public static class Buddies
{
    private static readonly HashSet<CatBreed> Dogs = new()
    {
        CatBreed.Mocha, CatBreed.Juniper, CatBreed.Domino, CatBreed.Pip, CatBreed.Toast,
        CatBreed.Clover, CatBreed.Waffles, CatBreed.Hazel, CatBreed.Peaches, CatBreed.Shiba,
        CatBreed.Poodle,
    };

    private static readonly HashSet<CatBreed> Birds = new()
    {
        CatBreed.Ember, CatBreed.Blueberry, CatBreed.Acorn, CatBreed.Sunny, CatBreed.Kiwi,
        CatBreed.Skye, CatBreed.Inky, CatBreed.Slate, CatBreed.Nugget, CatBreed.Rosehip,
        CatBreed.Budgie,
    };

    public static Species SpeciesOf(CatBreed breed) =>
        Dogs.Contains(breed) ? Species.Dog : Birds.Contains(breed) ? Species.Bird : Species.Cat;
}

/// <summary>How the cat looks. The default is the original cat as a blue-grey tabby, with no hat on.</summary>
public readonly record struct CatLook(FurColor Fur, CatPattern Pattern, CatBreed Breed = CatBreed.Original, bool ChristmasHat = false);

/// <summary>
/// One colour of the original cat: a coat role (f fur, d tabby marking, s sock, a patch, b patch over a marking,
/// c cream) and the light, shade and outline steps the art scripts applied to it. <see cref="CatPixels.ColorsFor"/>
/// works it out for the fur colour and pattern picked in Settings, the same way tools/art/hires.py does.
/// </summary>
internal sealed class Recipe
{
    private readonly (bool Shade, uint To, double T)[] _steps;

    public Recipe(char role, params (bool Shade, uint To, double T)[] steps)
    {
        Role = role;
        _steps = steps;
    }

    public char Role { get; }

    /// <summary>Moves the colour <paramref name="t"/> of the way to a fixed colour.</summary>
    public static (bool, uint, double) Mix(uint to, double t) => (false, to, t);

    /// <summary>Moves the colour <paramref name="t"/> of the way to its own deep shade.</summary>
    public static (bool, uint, double) Shade(double t) => (true, 0, t);

    public uint ColorFor(uint start)
    {
        var c = (R: (int)((start >> 16) & 255), G: (int)((start >> 8) & 255), B: (int)(start & 255));
        foreach (var (shade, to, t) in _steps)
            c = shade ? MixWith(c, DarkOf(c), t) : MixWith(c, ((int)((to >> 16) & 255), (int)((to >> 8) & 255), (int)(to & 255)), t);
        return 0xFF000000 | ((uint)c.R << 16) | ((uint)c.G << 8) | (uint)c.B;
    }

    private static (int R, int G, int B) MixWith((int R, int G, int B) c, (int R, int G, int B) to, double t) =>
        ((int)Math.Round(c.R + (to.R - c.R) * t), (int)Math.Round(c.G + (to.G - c.G) * t), (int)Math.Round(c.B + (to.B - c.B) * t));

    private static (int R, int G, int B) DarkOf((int R, int G, int B) c)
    {
        double k = c.R + c.G + c.B < 560 ? 0.62 : 0.8;
        return MixWith(((int)(c.R * k), (int)(c.G * k), (int)(c.B * k)), (60, 30, 90), 0.2);
    }
}

/// <summary>
/// A buddy's art: its colours, a grid 48 wide and <see cref="FrameHeight"/> tall for every pose (one string, row after
/// row), where a sweat drop fits beside the head, where a snot bubble hangs off the nose, where the Christmas hat's top-left corner goes (poses with the head upside
/// down have none), and where the tray icon is cut from the sitting frame. The original cat's colours are recipes instead,
/// worked out for its fur colour and pattern.
/// </summary>
internal sealed record BreedFrames(
    Dictionary<char, uint> Colors,
    Dictionary<CatPose, string> Frames,
    Dictionary<CatPose, (int X, int Y)> Sweat,
    Dictionary<CatPose, (int X, int Y)> Nose,
    Dictionary<CatPose, (int X, int Y)> Hat,
    int IconLeft,
    int IconTop,
    Dictionary<char, Recipe>? Recipes = null,
    int FrameHeight = CatPixels.Height);

/// <summary>
/// The buddies' pixel art, facing right, as character grids 48 wide and 32 tall (a few taller buddies are up to
/// <see cref="MaxHeight"/> tall, see <see cref="HeightOf"/>) drawn by the scripts in tools/art
/// (<see cref="CatBreedArt"/>). The original cat is a round-faced cat with a cream chest, green eyes and a red collar
/// with a gold bell; its coat takes the fur colour and pattern picked in Settings.
/// The sweat drop, snot bubble and Christmas hat are drawn on top here.
/// </summary>
public static class CatPixels
{
    public const int Width = 48;

    /// <summary>The usual frame height. Taller buddies have their own; see <see cref="HeightOf"/>.</summary>
    public const int Height = 32;

    /// <summary>The tallest frame any buddy has.</summary>
    public const int MaxHeight = 40;

    /// <summary>How many rows tall a buddy's frames are. Its feet are on the bottom row, whatever the height.</summary>
    public static int HeightOf(CatBreed breed) => ArtFor(breed).FrameHeight;

    /// <summary>The tray icon is the buddy's head, cut from the sitting frame.</summary>
    public const int IconSize = 24;

    private const uint White = 0xFFFFFFFF;
    private const uint Cream = 0xFFF4EADD;
    private const uint GingerPatch = 0xFFE8964A;

    /// <summary>Fur and darker marking colours for each fur choice.</summary>
    private static readonly Dictionary<FurColor, (uint Fur, uint Dark)> Furs = new()
    {
        [FurColor.BlueGrey] = (0xFF8E9AB4, 0xFF6A7492),
        [FurColor.Ginger] = (0xFFE8964A, 0xFFC2692B),
        [FurColor.Charcoal] = (0xFF55525F, 0xFF3A3844),
        [FurColor.Cocoa] = (0xFF8C6046, 0xFF6B4433),
        [FurColor.Cream] = (0xFFE6D2AE, 0xFFC4AA80),
        [FurColor.Snow] = (0xFFE9EAF0, 0xFFB3B8CA),
    };

    private static BreedFrames Original => CatBreedArt.All[CatBreed.Original];

    /// <summary>ARGB colours for each pixel character of the original cat in the default look; anything else is transparent.</summary>
    public static IReadOnlyDictionary<char, uint> Palette { get; } = ColorsFor(default);

    /// <summary>The colour of each coat role of the original cat for a fur colour and pattern.</summary>
    public static Dictionary<char, uint> RoleColors(CatLook look)
    {
        var (fur, dark) = Furs.TryGetValue(look.Fur, out var f) ? f : Furs[FurColor.BlueGrey];
        bool lightFur = look.Fur is FurColor.Cream or FurColor.Snow;
        uint marking = look.Pattern == CatPattern.Tabby ? dark : fur;
        uint sock = look.Pattern != CatPattern.Socks ? fur : look.Fur == FurColor.Snow ? dark : White;
        uint patch = lightFur ? GingerPatch : Cream;
        return new Dictionary<char, uint>
        {
            ['f'] = fur,
            ['d'] = marking,
            ['s'] = sock,
            ['a'] = look.Pattern == CatPattern.Patches ? patch : fur,
            ['b'] = look.Pattern == CatPattern.Patches ? patch : marking,
            ['c'] = Cream,
        };
    }

    /// <summary>The original cat's palette for a fur colour and pattern.</summary>
    public static Dictionary<char, uint> ColorsFor(CatLook look)
    {
        var roles = RoleColors(look);
        var colors = new Dictionary<char, uint>(Original.Colors);
        foreach (var (ch, recipe) in Original.Recipes!)
            colors[ch] = recipe.ColorFor(roles[recipe.Role]);
        return colors;
    }

    private static readonly Dictionary<BreedFrames, Dictionary<CatPose, string[]>> Split = new();

    private static string[] RowsOf(BreedFrames art, CatPose pose)
    {
        lock (Split)
        {
            if (!Split.TryGetValue(art, out var rows))
                Split[art] = rows = new Dictionary<CatPose, string[]>();
            if (!rows.TryGetValue(pose, out var grid))
            {
                var all = art.Frames[pose];
                rows[pose] = grid = Enumerable.Range(0, art.FrameHeight).Select(y => all.Substring(y * Width, Width)).ToArray();
            }
            return grid;
        }
    }

    /// <summary>The original cat's grid for a pose.</summary>
    public static IReadOnlyList<string> Rows(CatPose pose) => Rows(CatBreed.Original, pose);

    /// <summary>A buddy's grid for a pose.</summary>
    public static IReadOnlyList<string> Rows(CatBreed breed, CatPose pose)
    {
        var art = ArtFor(breed);
        return RowsOf(art, Drawn(art.Frames, pose));
    }

    /// <summary>True when the buddy has its own art for the pose, rather than a stand-in.</summary>
    public static bool HasOwnArt(CatBreed breed, CatPose pose) => ArtFor(breed).Frames.ContainsKey(pose);

    private static BreedFrames ArtFor(CatBreed breed) => CatBreedArt.All.TryGetValue(breed, out var art) ? art : Original;

    /// <summary>
    /// The nearest pose a buddy has art for. Only dogs have the bone poses and only birds peck, sing and flap; anyone else
    /// asked for one shows the plain pose it is built on, so nothing ever goes blank.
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
            CatPose.CoverA => CatPose.CrouchA,
            CatPose.CoverB => CatPose.CrouchB,
            CatPose.RuffleA or CatPose.RuffleB or CatPose.RuffleC => CatPose.Sit,
            _ => CatPose.Sit,
        };

    /// <summary>A designed buddy's colours; the original cat's come from <see cref="ColorsFor"/>.</summary>
    public static IReadOnlyDictionary<char, uint> BreedColors(CatBreed breed) =>
        breed == CatBreed.Original ? Palette : CatBreedArt.All[breed].Colors;

    /// <summary>Bubble size meaning "bursting".</summary>
    public const int BubblePop = -1;

    /// <summary>Where the hat goes on a buddy in a pose, if it wears one there, and which hat.</summary>
    public static (int X, int Y, IReadOnlyList<string> Art)? HatSpot(CatBreed breed, CatPose pose)
    {
        var art = ArtFor(breed);
        pose = Drawn(art.Frames, pose);
        return art.Hat.TryGetValue(pose, out var at)
            ? (at.X, at.Y, Buddies.SpeciesOf(breed) == Species.Bird ? CatBreedArt.SmallHat : CatBreedArt.BigHat)
            : null;
    }

    private static void Stamp(uint[] pixels, int height, IReadOnlyList<string> art, IReadOnlyDictionary<char, uint> colors, int left, int top, bool upwards = false)
    {
        for (int y = 0; y < art.Count; y++)
            for (int x = 0; x < art[y].Length; x++)
            {
                int px = left + x, py = upwards ? top - y : top + y;
                if (px is >= 0 and < Width && py >= 0 && py < height && colors.TryGetValue(art[y][x], out var c))
                    pixels[py * Width + px] = c;
            }
    }

    /// <summary>The frame as ARGB pixels, row by row: <see cref="Width"/> wide and <see cref="HeightOf"/> the buddy tall.</summary>
    /// <param name="bubble">Snot bubble size from <see cref="CatAnimation.SnotBubble"/>; ignored on poses with open eyes.</param>
    public static uint[] Argb(CatPose pose, CatLook look = default, bool sweaty = false, int bubble = 0)
    {
        var art = ArtFor(look.Breed);
        var colors = look.Breed == CatBreed.Original || !CatBreedArt.All.ContainsKey(look.Breed) ? ColorsFor(look) : art.Colors;
        pose = Drawn(art.Frames, pose);
        var rows = RowsOf(art, pose);
        int height = art.FrameHeight;
        var pixels = new uint[Width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < Width; x++)
                pixels[y * Width + x] = colors.TryGetValue(rows[y][x], out var c) ? c : 0u;
        if (sweaty && art.Sweat.TryGetValue(pose, out var drop))
            Stamp(pixels, height, CatBreedArt.SweatDrop, CatBreedArt.SweatColors, drop.X, drop.Y);
        if (art.Nose.TryGetValue(pose, out var nose) && CatBreedArt.Bubbles.TryGetValue(bubble, out var shape))
            Stamp(pixels, height, shape, CatBreedArt.BubbleColors, nose.X, nose.Y, upwards: true);
        if (look.ChristmasHat && HatSpot(look.Breed, pose) is { } hat)
            Stamp(pixels, height, hat.Art, CatBreedArt.HatColors, hat.X, hat.Y);
        return pixels;
    }

    /// <summary>A 24x24 icon: the head from the sitting frame (hat and all).</summary>
    public static uint[] IconArgb(CatLook look = default)
    {
        var art = ArtFor(look.Breed);
        int left = art.IconLeft, top = art.IconTop;
        if (look.ChristmasHat && HatSpot(look.Breed, CatPose.Sit) is { } hat)
            top = Math.Clamp(hat.Y, 0, top);   // take the top of the hat in too
        var frame = Argb(CatPose.Sit, look);
        var icon = new uint[IconSize * IconSize];
        for (int y = 0; y < IconSize && top + y < art.FrameHeight; y++)
            Array.Copy(frame, (top + y) * Width + left, icon, y * IconSize, IconSize);
        return icon;
    }
}
