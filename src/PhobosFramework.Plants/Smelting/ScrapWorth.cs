using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// The steel an arc furnace gets out of one of the game's things (HM301 and HM302; the shares are <see cref="ScrapRule"/>'s). It reads what a thing was made of and
/// what the game's smelter would give, so a thing of any mod counts by itself. Slag, dead mechanoids, worn weapons and armour, and plain steel.
/// </summary>
public static class ScrapWorth
{
    static readonly Dictionary<(ThingDef, ThingDef?), double> made = new();
    static ThingFilter? may, usual;

    /// <summary>Kilograms of steel from one of a thing, or 0 where there is none.</summary>
    public static double Kilograms(Thing thing)
    {
        if (thing is Corpse corpse) return corpse.InnerPawn is { } dead ? Kilograms(dead.def) : 0;
        double each = Made(thing.def, thing.Stuff);
        return each <= 0 || !thing.def.useHitPoints || thing.def == ThingDefOf.Steel ? each : ScrapRule.Left(each, thing.HitPoints / (double)thing.MaxHitPoints);
    }

    /// <summary>From a dead one of these: a mechanoid gives nine tenths of the steel it would be broken up for.</summary>
    static double Kilograms(ThingDef race) => race.race is not { IsMechanoid: true } ? 0 : ScrapRule.Kilograms(Steel(race.butcherProducts), Steel(race.butcherProducts));

    static double Made(ThingDef def, ThingDef? stuff)
    {
        if (made.TryGetValue((def, stuff), out double known)) return known;
        double worth;
        if (def == ThingDefOf.Steel) worth = ScrapRule.Kilograms(1, 1);
        else if (!def.smeltable || def.IsCorpse) worth = 0;
        else
        {
            double inIt = def.MadeFromStuff && stuff == null ? 0 : Steel(def.CostListAdjusted(stuff));
            // Slag was made from nothing, and gives what the smelter gets from it.
            worth = ScrapRule.Kilograms(inIt, inIt * ScrapRule.SmelterShare) + Steel(def.smeltProducts) * ScrapRule.KilogramsPerSteel;
        }
        return made[(def, stuff)] = worth;
    }

    static double Steel(List<ThingDefCountClass>? goods) => goods?.Where(good => good.thingDef == ThingDefOf.Steel).Sum(good => (double)good.count) ?? 0;

    /// <summary>Everything the furnace can take: what a player may tick.</summary>
    public static ThingFilter May => may ??= Filter(static _ => true);

    /// <summary>
    /// What it takes until the player says otherwise: slag, dead mechanoids, and weapons and armour of poor quality or worse. Plain steel, and anything whose quality
    /// nobody can read, waits for a tick: a furnace never eats a good rifle by surprise.
    /// </summary>
    public static ThingFilter Usual
    {
        get
        {
            if (usual != null) return usual;
            usual = Filter(static def => def.IsCorpse || !def.smeltProducts.NullOrEmpty() || ((def.IsWeapon || def.IsApparel) && def.HasComp(typeof(CompQuality))));
            usual.AllowedQualityLevels = new QualityRange(QualityCategory.Awful, QualityCategory.Poor);
            return usual;
        }
    }

    static ThingFilter Filter(System.Predicate<ThingDef> with)
    {
        var filter = new ThingFilter();
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (CanHold(def) && with(def)) filter.SetAllow(def, true);
        }
        return filter;
    }

    /// <summary>Whether some of these hold steel: a thing of a chosen stuff may.</summary>
    static bool CanHold(ThingDef def)
    {
        if (def.category != ThingCategory.Item) return false;
        if (def.IsCorpse) return def.ingestible?.sourceDef is { } race && Kilograms(race) > 0;
        return Made(def, null) > 0 || (def.smeltable && def.MadeFromStuff && ThingDefOf.Steel.stuffProps.CanMake(def));
    }
}
