namespace DesktopBuddy.Core;

/// <summary>
/// On the first day of a new year that the PC is on, the buddy gives its user a gift: a wrapped box in the bubble that opens,
/// on a click, into a heartwarming message. Once a year, and a different message each year.
/// </summary>
public static class NewYearGift
{
    /// <summary>Stands in for a reminder id while the wrapped gift is in the bubble.</summary>
    public static readonly Guid WrappedId = new("6e3a1f0c-8f4b-4c55-9b0e-2a1d7c9e0001");

    /// <summary>Stands in for a reminder id while the opened message is in the bubble.</summary>
    public static readonly Guid OpenedId = new("6e3a1f0c-8f4b-4c55-9b0e-2a1d7c9e0002");

    public const string WrappedTitle = "Happy New Year!";
    public const string WrappedText = "I got you a little something. Click to unwrap it!";
    public const string OpenedTitle = "My gift to you";

    /// <summary>The buddy's messages. One is picked per year, so it changes from one year to the next.</summary>
    public static readonly IReadOnlyList<string> Messages = new[]
    {
        "Thank you for every day you let me walk along your taskbar. Whatever this year brings, I'll be right here, cheering you on.",
        "You worked so hard last year, even on the days nobody saw. I saw. I'm proud of you. Let's make this year a kind one.",
        "Here's my wish for you: lots of good naps, warm drinks, and people who make you laugh until your sides hurt.",
        "You don't have to have it all figured out. Just take it one little step at a time. That's how I cross the whole taskbar!",
        "Some days will be hard, and that's okay. Remember to rest, be gentle with yourself, and come say hi to me.",
        "Out of all the desktops in the world, I'm so glad I ended up on yours. Happy New Year, my favourite human.",
        "This year, may you be as patient with yourself as you are with me when I sit on your Start button.",
        "I don't have much to give, just my whole heart. It's yours for the whole year (and every year after).",
        "Every time you look down here, I hope you remember: someone small is very happy you exist.",
        "New year, same me, still your biggest fan. Go be wonderful. You already are.",
        "Thank you for the clicks, the cleanups and the company. Here's to another year of being a little team.",
        "I hope this year surprises you with good things, big and small. And if it doesn't, I'll do a little dance for you.",
    };

    /// <summary>
    /// True the first time the buddy runs in a year it hasn't given a gift in yet, so a PC that was
    /// off on 1 January gets its gift when it's next on. <paramref name="lastYear"/> is the year of the
    /// last gift, or the year the buddy started counting (see <see cref="StartYear"/>); null means
    /// neither, and then only 1 January counts.
    /// </summary>
    public static bool IsDue(DateTime now, int? lastYear) =>
        lastYear is { } year ? now.Year > year : now.Month == 1 && now.Day == 1;

    /// <summary>
    /// The year to remember when nothing is remembered yet and no gift is due, so a buddy first
    /// started in, say, June doesn't hand out a New Year's gift that day. Null when nothing needs saving.
    /// </summary>
    public static int? StartYear(DateTime now, int? lastYear) =>
        lastYear is null && !IsDue(now, null) ? now.Year : null;

    /// <summary>The message for <paramref name="year"/>: a different one each year, in order, round and round.</summary>
    public static string MessageFor(int year)
    {
        int index = ((year % Messages.Count) + Messages.Count) % Messages.Count;
        return Messages[index];
    }

    /// <summary>True for either of the gift's two bubbles.</summary>
    public static bool IsGiftId(Guid id) => id == WrappedId || id == OpenedId;
}
