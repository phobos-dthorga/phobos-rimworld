using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a side knows of the missiles aboard a thing that can launch them. Saved as a number: never renumber one.</summary>
public enum LoadsKnown
{
    /// <summary>Nothing learned: a side then takes it for armed (the owner's card wm-empty-boat).</summary>
    Unknown = 0,
    /// <summary>No strike load aboard.</summary>
    None = 1,
    /// <summary>Strike loads, none of them nuclear.</summary>
    Plain = 2,
    /// <summary>At least one nuclear strike load.</summary>
    Nuclear = 3,
}

/// <summary>
/// A side's lasting word of one thing that launches missiles, a boat or a silo (WM1 in docs/development/strategic-submarine-world.md): how many launchers it
/// has and what they hold, as far as that side knows, and when it learned the last. The second three are the part of it the other side can tell they know, so
/// a list of that part never says more (WM5).
/// </summary>
public readonly record struct ArmsWord(int Launchers, LoadsKnown Loads, int LoadsTick, int ToldTick, int ToldLaunchers, LoadsKnown ToldLoads)
{
    /// <summary>A count or a tick nobody knows.</summary>
    public const int NotKnown = -1;

    /// <summary>That it exists, and no more.</summary>
    public static ArmsWord Bare => new(NotKnown, LoadsKnown.Unknown, NotKnown, NotKnown, NotKnown, LoadsKnown.Unknown);

    /// <summary>What a side takes to be aboard (Framework 0.981.0): what it learned of the loads, or nothing at all where it knows that every bay is sealed.</summary>
    public LoadsKnown Armed => Launchers == 0 ? LoadsKnown.None : Loads;

    /// <summary>Whether its owner can tell that this side knows of it.</summary>
    public bool Told => ToldTick != NotKnown;
}

/// <summary>
/// What a side knows of a thing that launches missiles, game-free (Framework 0.970.0; WM1 to WM5 in docs/development/strategic-submarine-world.md): that it exists, which
/// lasts, and where it is, which does not. Any side's boat and any side's silo alike (WM7).
/// </summary>
public static class ArmsKnowledgeRule
{
    /// <summary>
    /// A side's word after it learns something more: a count or a load learned now replaces the older, one not learned now stands. <paramref name="told"/>:
    /// the owner can tell that they learned it, so its part of the word grows by what was learned now and by nothing they knew in silence.
    /// </summary>
    public static ArmsWord Learn(ArmsWord before, int now, int launchers, LoadsKnown loads, bool told)
    {
        ArmsWord after = before;
        if (launchers != ArmsWord.NotKnown) after = after with { Launchers = launchers };
        if (loads != LoadsKnown.Unknown) after = after with { Loads = loads, LoadsTick = now };
        if (!told) return after;
        after = after with { ToldTick = now };
        if (launchers != ArmsWord.NotKnown) after = after with { ToldLaunchers = launchers };
        if (loads != LoadsKnown.Unknown) after = after with { ToldLoads = loads };
        return after;
    }

    /// <summary>
    /// A side's word as it stands now (Framework 0.974.0): what it learned of the loads is worth nothing once a boat has lain at her own home since, for they may have been
    /// changed there. <paramref name="lastAtHome"/>: the last tick she did, or <see cref="ArmsWord.NotKnown"/>.
    /// </summary>
    public static ArmsWord AsOf(ArmsWord word, int lastAtHome) =>
        word.LoadsTick == ArmsWord.NotKnown || lastAtHome <= word.LoadsTick ? word : word with { Loads = LoadsKnown.Unknown, LoadsTick = ArmsWord.NotKnown, ToldLoads = LoadsKnown.Unknown };

    /// <summary>
    /// Whether a side has found it (WM4; the owner's card of 15 Dec 2026, "Only at sea and unfound"): it holds a fact of where it is, or it knows of it while it lies
    /// at its own home, since a berth and a silo do not move.
    /// </summary>
    public static bool Found(bool knows, bool knowsWhere, bool liesAtHome) => knowsWhere || knows && liesAtHome;

    /// <summary>The word as the plain numbers a fact of the knowledge kit saves.</summary>
    public static int[] Detail(ArmsWord word) => new[] { word.Launchers, (int)word.Loads, word.LoadsTick, word.ToldTick, word.ToldLaunchers, (int)word.ToldLoads };

    /// <summary>The word in a fact's numbers; one with fewer says nothing of the rest.</summary>
    public static ArmsWord Read(IReadOnlyList<int> detail)
    {
        int At(int i) => i < detail.Count ? detail[i] : ArmsWord.NotKnown;
        return new ArmsWord(At(0), Loads(At(1)), At(2), At(3), At(4), Loads(At(5)));
    }

    static LoadsKnown Loads(int saved) => saved is >= (int)LoadsKnown.None and <= (int)LoadsKnown.Nuclear ? (LoadsKnown)saved : LoadsKnown.Unknown;
}
