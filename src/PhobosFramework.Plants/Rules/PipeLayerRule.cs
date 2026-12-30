using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One good whose pipe lies beside a holder: its order among goods, how many substances it covers, and what the holder makes of it.</summary>
/// <param name="Order">Its place among the goods of its kind, the order Defs load in.</param>
/// <param name="Substances">How many substances it may have in it: fewer is narrower, rocket kerosene before chemfuel.</param>
/// <param name="Takes">Whether the holder may take it now: its plant knows it, and its player has not switched it off at the hatch.</param>
/// <param name="Covers">Whether all the holder holds is of it.</param>
/// <param name="Gives">Whether a store that makes or sends it joins its pipes anywhere on the map: a tie-break, since runs are not yet found when a holder chooses.</param>
public readonly record struct PipeGoodBeside(int Order, int Substances, bool Takes, bool Covers, bool Gives);

/// <summary>
/// The choices of a network with a layer for each good (Framework 0.805.0; the owner's direction of 20 Dec 2026, a pipe "for every kind of liquid, every kind
/// of gas", docs/development/chemistry.md, CH2). Game-free.
/// </summary>
public static class PipeLayerRule
{
    /// <summary>
    /// Which good a holder that takes whatever comes joins, of those whose pipes lie beside it; -1 for none. Holding something, the narrowest good that covers all
    /// of it, so a tank of kerosene beside a rocket kerosene pipe and a chemfuel pipe joins rocket kerosene. Empty, the first good with something to give, else
    /// the first. Never one it may not take.
    /// </summary>
    public static int HolderJoins(IReadOnlyList<PipeGoodBeside> beside, bool holds)
    {
        int best = -1;
        for (int i = 0; i < beside.Count; i++)
        {
            PipeGoodBeside good = beside[i];
            if (!good.Takes || (holds && !good.Covers)) continue;
            if (best < 0) { best = i; continue; }
            PipeGoodBeside chosen = beside[best];
            bool better = holds
                ? good.Substances < chosen.Substances || (good.Substances == chosen.Substances && good.Order < chosen.Order)
                : (good.Gives && !chosen.Gives) || (good.Gives == chosen.Gives && good.Order < chosen.Order);
            if (better) best = i;
        }
        return best;
    }

    /// <summary>How many goods of one kind of pipe get a height of their own before two share one: more than any kind has (five gases, four liquids, three grades of heat).</summary>
    public const int GoodsPerKind = 8;
    /// <summary>
    /// How far one good's height is above the next, in the game's altitude steps. Four kinds of eight goods stay inside a single step, so every pipe stays
    /// on the conduits' layer, under the things above it.
    /// </summary>
    public const float LiftStep = 0.03f;
    /// <summary>How far apart, in cells, two goods' pipes are drawn under one machine: the pipe picture is about a third of a cell wide.</summary>
    public const float LaneSpacing = 0.22f;
    /// <summary>The widest the lanes under one machine may spread, centre to centre, in cells, so they stay inside the cell.</summary>
    public const float LanesWidest = 0.6f;

    /// <summary>
    /// How high a good's pipe is drawn above the conduits' layer, in the game's altitude steps (Framework 0.806.1; the owner's report of 20 Dec 2026: kerosene and
    /// liquid oxygen pipes on the same cells showed some cells of one and some of the other). Every good of every kind has a height of its own, so pipes of two
    /// goods on one cell always draw in the same order instead of fighting cell by cell. <paramref name="kind"/> is the pipe's kind, <paramref name="good"/> the
    /// good's place among the goods of its kind; a pipe that names no good (a single pipe of before) is drawn at the layer itself.
    /// </summary>
    public static float Lift(int kind, int? good)
    {
        if (good is not { } index) return 0f;
        int slot = kind * GoodsPerKind + ((index % GoodsPerKind) + GoodsPerKind) % GoodsPerKind + 1;
        return slot * LiftStep;
    }

    /// <summary>
    /// How far a good's lane is from the middle of the cell, in cells, under a machine that shows <paramref name="lanes"/> goods of one kind at once: side by
    /// side, as on a pipe rack, so each good's pipe can be seen (Framework 0.806.1). One lane is the middle, where the pipes laid beside the machine are.
    /// </summary>
    public static float LaneOffset(int lane, int lanes)
    {
        if (lanes <= 1) return 0f;
        float spacing = System.Math.Min(LaneSpacing, LanesWidest / (lanes - 1));
        return (lane - (lanes - 1) / 2f) * spacing;
    }

    /// <summary>
    /// The one good a run of the single pipes of before carried: the good its stores named, or, where none named one, the good its holders held. Null where it
    /// carried nothing or two goods, so nothing flowed along it then.
    /// </summary>
    public static T? OldRunCarried<T>(IReadOnlyCollection<T> named, IReadOnlyCollection<T> held) where T : class
    {
        IReadOnlyCollection<T> goods = named.Count > 0 ? named : held;
        if (goods.Count != 1) return null;
        foreach (T good in goods) return good;
        return null;
    }
}
