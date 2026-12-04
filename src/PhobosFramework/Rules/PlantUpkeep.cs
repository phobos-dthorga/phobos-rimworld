using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What people carry to a plant and away from it (Framework 0.426.0; docs/development/building-systems.md): how many whole things a store has room for or is ready
/// to give, and when the walk is worth it. Game-free.
/// </summary>
public static class PlantGoodsRule
{
    /// <summary>A hair under a whole thing is a whole thing: the sums never come out even.</summary>
    const double Hair = 1e-6;

    /// <summary>How many things of this weight go into this much room, or can be made of this much.</summary>
    public static int Whole(double kilograms, double each) => each <= 0 || kilograms <= 0 ? 0 : (int)Math.Floor(kilograms / each + Hair);

    /// <summary>
    /// Whether to bring more: the store is down to a share of what it holds when full, and at least one whole thing goes in. An order by hand asks only for the second.
    /// </summary>
    public static bool WorthBringing(double held, double room, double each, double askBelow, bool forced) =>
        Whole(room, each) > 0 && (forced || held <= (held + room) * askBelow);

    /// <summary>Whether to empty it: a load is ready, or the store is nearly full and would hold the plant up.</summary>
    public static bool WorthEmptying(double held, double room, double each, int load, bool forced)
    {
        int ready = Whole(held, each);
        return ready > 0 && (forced || ready >= load || Whole(room, each) == 0);
    }
}

/// <summary>
/// Keeping a plant well set (Framework 0.438.0, CH8): its adjustment is a part whose health is how well it is set, put right by somebody's head and not by materials.
/// Every figure is authored.
/// </summary>
public static class PlantCareRule
{
    /// <summary>How well somebody who knows nothing sets it, what each level of the skill adds, and the least betterment worth the walk.</summary>
    const double Unskilled = 0.75, PerLevel = 0.025, WorthIt = 0.05;
    /// <summary>The setting below which the machine plainly wants somebody.</summary>
    public const double LongLeft = 0.35;

    /// <summary>How well it is set by somebody of this skill: perfectly from level 10.</summary>
    public static double Set(int level) => Math.Min(1, Unskilled + PerLevel * Math.Max(0, level));

    public static double After(double health, int level) => Math.Max(health, Set(level));

    public static bool Betters(double health, int level) => Set(level) - health >= WorthIt;
}

/// <summary>
/// How fast a plant's parts wear and its adjustment drifts, as the player set it (Framework 0.438.0).
/// </summary>
public static class PlantWearRule
{
    public static readonly double[] Paces = { 0.5, 1, 2 };

    public static double Factor(bool on, double pace) => !on ? 0 : pace <= 0 || double.IsNaN(pace) ? 1 : Math.Min(pace, Paces[^1]);
}

/// <summary>
/// Mending a plant's parts (Framework 0.426.0, BS5): a worn part takes the share of its materials it has lost, and a part that is changed whole, such as a catalyst,
/// takes them all and gives some metal back. Every figure is authored.
/// </summary>
public static class PlantMendRule
{
    /// <summary>The least share of a part's work that mending it takes, however little is wrong: it is opened and shut again all the same.</summary>
    public const double LeastWork = 0.2;
    /// <summary>How much of a part's health a blow takes for each share of the building's hit points it takes.</summary>
    public const double HitFactor = 2;

    static double Lost(double health, bool whole) => whole ? 1 : 1 - Math.Clamp(health, 0, 1);

    /// <summary>How many of one material: rounded up, so mending twice at half worn never costs less than once at the end.</summary>
    public static int Needs(int count, double health, bool whole) => count <= 0 ? 0 : (int)Math.Ceiling(count * Lost(health, whole) - 1e-6);

    public static double Work(double work, double health, bool whole) => Math.Max(0, work) * Math.Max(LeastWork, Lost(health, whole));

    /// <summary>What a part changed whole gives back of one material.</summary>
    public static int GivesBack(int count, double share) => count <= 0 || share <= 0 ? 0 : (int)Math.Floor(count * Math.Min(1, share) + 1e-6);

    /// <summary>The health a blow leaves the part it lands on.</summary>
    public static double AfterHit(double health, double damage, double hitPoints) =>
        hitPoints <= 0 || damage <= 0 ? health : Math.Max(0, health - damage / hitPoints * HitFactor);

    /// <summary>
    /// The part to mend next, or -1: those the player asked for first, then the most worn below the level they are kept above. One that cannot be touched now, being too
    /// hot, is passed over, so it holds up no other.
    /// </summary>
    public static int Next(int parts, Func<int, double> health, Func<int, bool> asked, Func<int, bool> left, Func<int, bool> canBeTouched, double keepAbove)
    {
        int best = -1;
        for (int part = 0; part < parts; part++)
        {
            bool wanted = asked(part) ? health(part) < 1 : health(part) < keepAbove && !left(part);
            if (!wanted || !canBeTouched(part)) continue;
            if (best < 0 || (asked(part) && !asked(best)) || (asked(part) == asked(best) && health(part) < health(best))) best = part;
        }
        return best;
    }
}
