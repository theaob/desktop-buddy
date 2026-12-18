using System.Text;

namespace DesktopBuddy.Core;

/// <summary>
/// The buddy's name. The user can give it one in Settings; without one, a designed buddy goes by its own name
/// (Mocha, Skye, ...) and the original cat by "Buddy".
/// </summary>
public static class BuddyName
{
    public const int MaxLength = 24;
    public const string Fallback = "Buddy";

    /// <summary>Tidies what the user typed: no control characters, single spaces, trimmed and kept short. Empty means no name.</summary>
    public static string Clean(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "";
        var sb = new StringBuilder(name.Length);
        bool space = false;
        foreach (char c in name)
        {
            if (char.IsWhiteSpace(c) || char.IsControl(c))
            {
                space = sb.Length > 0;
                continue;
            }
            if (space)
                sb.Append(' ');
            space = false;
            sb.Append(c);
        }
        string clean = sb.ToString();
        if (clean.Length > MaxLength)
        {
            // Don't cut a surrogate pair (an emoji, say) in half.
            int cut = char.IsHighSurrogate(clean[MaxLength - 1]) ? MaxLength - 1 : MaxLength;
            clean = clean[..cut].TrimEnd();
        }
        return clean;
    }

    /// <summary>The name a buddy goes by when the user hasn't picked one: Bean, Mocha, Skye... or "Buddy" for the original cat.</summary>
    public static string DefaultFor(CatBreed breed)
    {
        if (breed == CatBreed.Original || !Enum.IsDefined(breed))
            return Fallback;
        string name = breed.ToString();
        foreach (string suffix in new[] { "Cartoon", "Realistic" })
            if (name.EndsWith(suffix, StringComparison.Ordinal))
                return name[..^suffix.Length];
        return name;
    }

    /// <summary>What to call the buddy: the user's name for it, or its own.</summary>
    public static string Display(string? name, CatBreed breed)
    {
        string clean = Clean(name);
        return clean.Length > 0 ? clean : DefaultFor(breed);
    }

    /// <summary>What the buddy says when it gets a new name, in its own voice.</summary>
    public static string Greeting(string name, Species species) => species switch
    {
        Species.Dog => $"{name}? That's me! Wuf!",
        Species.Bird => $"Tweet! {name} it is!",
        _ => $"Mrrp! {name}? I love it.",
    };
}
