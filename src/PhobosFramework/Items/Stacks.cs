using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Phobos.Framework.Items;

/// <summary>
/// Counting and using up goods that lie in several stacks (Framework 0.415.0): one way for silver paid on the road, deliveries, a mast's spare
/// part and a town's fuel, which had each kept its own loop. The caller says which goods count.
/// </summary>
public static class Stacks
{
    /// <summary>How many there are over all the stacks.</summary>
    public static int Count(IEnumerable<Thing> goods) => goods.Sum(thing => thing.stackCount);

    /// <summary>Piles of silver making up so much, each no larger than a stack (Framework 0.676.0, from the power lines' own, now shared).</summary>
    public static List<Thing> Silver(int silver)
    {
        var piles = new List<Thing>();
        while (silver > 0)
        {
            Thing pile = ThingMaker.MakeThing(RimWorld.ThingDefOf.Silver);
            pile.stackCount = Math.Min(silver, RimWorld.ThingDefOf.Silver.stackLimit);
            silver -= pile.stackCount;
            piles.Add(pile);
        }
        return piles;
    }

    /// <summary>
    /// Uses up as many as asked, or as many as there are, stack after stack; returns how many. <paramref name="from"/> is told each stack before any
    /// of it goes.
    /// </summary>
    public static int Spend(IEnumerable<Thing> goods, int most, Action<Thing>? from = null)
    {
        int spent = 0;
        foreach (Thing stack in goods.ToList())
        {
            if (spent >= most) break;
            int take = Math.Min(most - spent, stack.stackCount);
            from?.Invoke(stack);
            stack.SplitOff(take).Destroy();
            spent += take;
        }
        return spent;
    }
}
