using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>So many of one good lying in a hall. Saved.</summary>
public sealed class HallPile : IExposable
{
    public ThingDef good = null!;
    /// <summary>What it is made of, for a good that can be made of several things.</summary>
    public ThingDef? stuff;
    public int count;

    public HallPile() { }
    public HallPile(ThingDef good, ThingDef? stuff, int count) => (this.good, this.stuff, this.count) = (good, stuff, count);

    public double Kilograms => count * (double)HallGoods.Mass(good, stuff);
    public double Worth => count * HallGoods.Worth(good, stuff);
    /// <summary>"steel" or "steel flak helmet", as the game names it.</summary>
    public string Name => GenLabel.ThingLabel(good, stuff);

    public void ExposeData()
    {
        Scribe_Defs.Look(ref good, "PhobosHall_PileGood");
        Scribe_Defs.Look(ref stuff, "PhobosHall_PileStuff");
        Scribe_Values.Look(ref count, "PhobosHall_PileCount");
    }
}

/// <summary>
/// What lies in a hall (D'thorga Industry 0.27.0; IN55, IN63, IN64): counted goods, not things, so a hall costs nothing while nobody looks. What is brought is plain goods only, and what is taken out is made anew,
/// whole and of normal quality. Nothing spoils there (simplified, as in a pit's larder).
/// </summary>
public sealed class HallStore
{
    List<HallPile> piles = new();

    public IReadOnlyList<HallPile> Piles => piles;
    public double Kilograms => piles.Sum(static pile => pile.Kilograms);

    HallPile? Find(ThingDef good, ThingDef? stuff) => piles.FirstOrDefault(pile => pile.good == good && pile.stuff == stuff);

    public int Count(ThingDef good, ThingDef? stuff = null) => Find(good, stuff)?.count ?? 0;
    /// <summary>How many of a good there are, whatever they are made of.</summary>
    public int CountAll(ThingDef good) => piles.Where(pile => pile.good == good).Sum(static pile => pile.count);
    public int Count(string good) => DefDatabase<ThingDef>.GetNamedSilentFail(good) is { } def ? Count(def) : 0;

    public void Put(ThingDef good, ThingDef? stuff, int count)
    {
        if (count <= 0) return;
        if (Find(good, stuff) is { } pile) pile.count += count;
        else piles.Add(new HallPile(good, stuff, count));
    }

    /// <summary>Takes so many, or as many as there are; returns how many.</summary>
    public int Take(ThingDef good, ThingDef? stuff, int count)
    {
        if (Find(good, stuff) is not { } pile) return 0;
        count = Math.Clamp(count, 0, pile.count);
        if ((pile.count -= count) == 0) piles.Remove(pile);
        return count;
    }

    /// <summary>Hands a caravan so many of a pile. Returns how many.</summary>
    public int Load(Caravan caravan, HallPile pile, int count)
    {
        (ThingDef good, ThingDef? stuff) = (pile.good, pile.stuff);
        int given = Take(good, stuff, count);
        for (int more = given; more > 0;)
        {
            Thing made = ThingMaker.MakeThing(good, stuff);
            made.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, ArtGenerationContext.Outsider);
            made.stackCount = Math.Min(more, Math.Max(1, good.stackLimit));
            more -= made.stackCount;
            CaravanInventoryUtility.GiveThing(caravan, good.Minifiable ? made.MakeMinified() : made);
        }
        return given;
    }

    /// <summary>A copy, for what is remembered of it from afar.</summary>
    public HallStore Copy() => new() { piles = piles.Select(static pile => new HallPile(pile.good, pile.stuff, pile.count)).ToList() };

    public void ExposeData(string key)
    {
        Scribe_Collections.Look(ref piles, key, LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        piles ??= new List<HallPile>();
        // Goods of a mod that is gone cannot be fetched by anybody.
        piles.RemoveAll(static pile => pile?.good == null || pile.count <= 0);
    }
}

/// <summary>What a hall did in one quadrum, in silver of worth where nothing else is said (IN55). Saved.</summary>
public sealed class HallQuadrum : IExposable
{
    /// <summary>Which quadrum since the world's first.</summary>
    public int quadrum;
    /// <summary>How many of what it makes, and on how many days there was work.</summary>
    public int pieces, days;
    /// <summary>What was made, what it was made from, and what the hired hands were paid.</summary>
    public double made, used;
    public int paid;
    /// <summary>How many were sold to towns and what that brought, carriage paid; what was paid for goods it lacked, carriage and all; and what went to an account (0.28.0).</summary>
    public int sold, soldFor, bought, sentHome;
    /// <summary>The town's share of it, for a hall in a town (0.29.0).</summary>
    public int share;

    /// <summary>What its work added, once the hired hands are paid.</summary>
    public double Left => made - used - paid;

    public void ExposeData()
    {
        Scribe_Values.Look(ref quadrum, "PhobosHall_Quadrum");
        Scribe_Values.Look(ref pieces, "PhobosHall_QuadrumPieces");
        Scribe_Values.Look(ref days, "PhobosHall_QuadrumDays");
        Scribe_Values.Look(ref made, "PhobosHall_QuadrumMade");
        Scribe_Values.Look(ref used, "PhobosHall_QuadrumUsed");
        Scribe_Values.Look(ref paid, "PhobosHall_QuadrumPaid");
        Scribe_Values.Look(ref sold, "PhobosHall_QuadrumSold");
        Scribe_Values.Look(ref soldFor, "PhobosHall_QuadrumSoldFor");
        Scribe_Values.Look(ref bought, "PhobosHall_QuadrumBought");
        Scribe_Values.Look(ref sentHome, "PhobosHall_QuadrumSentHome");
        Scribe_Values.Look(ref share, "PhobosHall_QuadrumShare");
    }
}
