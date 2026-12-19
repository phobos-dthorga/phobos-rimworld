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
