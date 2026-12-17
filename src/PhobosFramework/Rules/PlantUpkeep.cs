using System;
using System.Collections.Generic;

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
/// A hatch that both takes and gives (Framework 0.741.0; docs/development/tank-farm.md, TF2): haulers bring its goods in while the store is below the player's
/// "fill to" level and more of them than the "keep out" count lie about the map, and take them out again while it is above "keep at least" and fewer than that
/// count are left. The two never both hold at once, so goods are never carried in and straight back out. Game-free.
/// </summary>
public static class TwoWayHatchRule
{
    /// <summary>
    /// How many to bring now: whole things that fit under the fill-to level, of those beyond the keep-out count. An order by hand fills to the top and takes all
    /// that can be had.
    /// </summary>
    public static int ToBring(double held, double room, double each, double fillTo, int outside, int keepOut, bool forced)
    {
        int spare = forced ? outside : outside - keepOut;
        if (spare <= 0) return 0;
        double wanted = forced ? room : Math.Min(room, (held + room) * Math.Clamp(fillTo, 0, 1) - held);
        return Math.Min(spare, PlantGoodsRule.Whole(wanted, each));
    }

    /// <summary>
    /// How many to take out now: whole things above the keep-at-least level, as many as the map is short of its keep-out count. An order by hand takes out what is
    /// there, whatever the levels.
    /// </summary>
    public static int ToGive(double held, double room, double each, double keepAtLeast, int outside, int keepOut, bool forced)
    {
        if (forced) return PlantGoodsRule.Whole(held, each);
        int wanted = keepOut - outside;
        if (wanted <= 0) return 0;
        return Math.Min(wanted, PlantGoodsRule.Whole(held - (held + room) * Math.Clamp(keepAtLeast, 0, 1), each));
    }

    /// <summary>
    /// Whether a store being emptied out is done (Framework 0.746.0): less than one whole thing is left, so no hauler can take more. What is left is drained
    /// away, so the store is empty and free for another good.
    /// </summary>
    public static bool Emptied(double held, double each) => PlantGoodsRule.Whole(held, each) <= 0;
}

/// <summary>
/// A store that holds one good at a time (Framework 0.741.0, TF2), as the gas holder holds one gas: it takes the first good that comes and is then for that good
/// until it is empty. A good is the substances it is made of; the store is for the good that covers all it holds, the narrowest where several do, so a tank of
/// rocket kerosene is not for chemfuel, whose middle cut is kerosene too. Game-free.
/// </summary>
public static class OneGoodRule
{
    /// <summary>The store is empty: any good may come.</summary>
    public const int Any = -1;
    /// <summary>It holds something none of the goods is made of (a heavy cut brought by pipe): none may come or go.</summary>
    public const int None = -2;

    /// <param name="moles">What the store holds of each substance.</param>
    /// <param name="goods">The substances each good is made of, by their place in <paramref name="moles"/>.</param>
    /// <param name="dregs">What is too little to count, moles.</param>
    /// <param name="remembered">
    /// The good the store was last filled with, or <see cref="Any"/> (Framework 0.744.0, TF5): where goods are made of the same substances (limestone as blocks and
    /// as chunks, and marble, all chalk), what is in the store cannot say which it is, so it is the one that went in. Without it, the first of them, never another
    /// at random, so twenty blocks put in never come out as a chunk.
    /// </param>
    public static int For(IReadOnlyList<double> moles, IReadOnlyList<IReadOnlyList<int>> goods, double dregs, int remembered = Any)
    {
        double all = 0;
        for (int i = 0; i < moles.Count; i++) all += Math.Max(0, moles[i]);
        if (all <= dregs) return Any;
        int best = None;
        for (int g = 0; g < goods.Count; g++)
        {
            bool covers = true;
            for (int i = 0; i < moles.Count && covers; i++) covers = moles[i] <= dregs || Contains(goods[g], i);
            if (covers && (best == None || goods[g].Count < goods[best].Count)) best = g;
        }
        // A good made just as the best is, and the one that went in, is the good it holds.
        if (best >= 0 && remembered >= 0 && remembered < goods.Count && remembered != best && Same(goods[remembered], goods[best])) return remembered;
        return best;
    }

    /// <summary>
    /// Which of the goods is made of just these substances, or -1 (Framework 0.746.0): what a pipe brings is one of a hatch's goods when it is made as that good
    /// is, so the still's chemfuel down a pipe is the tank's chemfuel, and its kerosene the tank's rocket kerosene. A pipe's good no hatch good is made as (the
    /// heavy cut) is none of them.
    /// </summary>
    public static int Match(IReadOnlyList<IReadOnlyList<int>> goods, IReadOnlyList<int> piped)
    {
        for (int g = 0; g < goods.Count; g++)
        {
            if (Same(goods[g], piped)) return g;
        }
        return -1;
    }

    /// <summary>Whether two goods are made of the same substances.</summary>
    static bool Same(IReadOnlyList<int> a, IReadOnlyList<int> b)
    {
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (!Contains(b, a[i])) return false;
        }
        return true;
    }

    /// <summary>Whether a good may go into the store now, or come out of it.</summary>
    public static bool Allows(int heldFor, int good) => heldFor == Any || heldFor == good;

    static bool Contains(IReadOnlyList<int> list, int value)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == value) return true;
        }
        return false;
    }
}

/// <summary>
/// What a store loses each day by itself (Framework 0.741.0, TF2): a cold sphere's boil-off, which the heat leaking through its lagging boils away. The share
/// compounds, so a day in two halves loses what a whole day does. Game-free.
/// </summary>
public static class StoreLossRule
{
    /// <summary>The share of what it holds a store loses over these hours, at this share a day.</summary>
    public static double Share(double perDay, double hours) =>
        perDay <= 0 || hours <= 0 ? 0 : perDay >= 1 ? 1 : 1 - Math.Pow(1 - perDay, hours / 24);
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
