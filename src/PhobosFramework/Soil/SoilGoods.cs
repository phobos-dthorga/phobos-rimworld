using System;
using System.Collections.Generic;
using Phobos.Framework.Defs;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Soil;

/// <summary>The starting figures for a field's soil (<see cref="SoilFigures"/>; Framework 0.434.0; docs/development/farming-soil.md). One Def; the first loaded wins.</summary>
public class PhobosSoilRulesDef : PhobosRulesDef
{
    public SoilFigures figures = new();
    /// <summary>Rock that sweetens the ground lying over it, by name, so another mod's limestone can join. A name nobody has is passed over.</summary>
    public List<string> sweetRocks = new() { "Limestone", "Marble" };

    public static PhobosSoilRulesDef Current => Current<PhobosSoilRulesDef>();
}

/// <summary>
/// Something that can be spread on a field, and what a kilogram of it gives the soil (Framework 0.434.0). Add it to any mod's fertiliser, manure or lime with one
/// patch. A mod whose own work spreads it says so with <see cref="byHand"/> off and <see cref="SoilGoods.Lay"/>.
/// </summary>
public class PhobosSoilGoodExtension : DefModExtension
{
    public SoilGood gives = new();
    /// <summary>Whether our own colonists spread it. Off for goods another mod's work already spreads.</summary>
    public bool byHand = true;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (!gives.Feeds && !gives.Sweetens && !gives.Covers && gives.carbon <= 0) yield return "a soil good that gives the soil nothing";
        if (gives.nitrogen + gives.slowNitrogen + gives.phosphorus + gives.potassium + gives.carbon > 1) yield return "a soil good that gives more than it weighs";
    }
}

/// <summary>
/// The goods that feed or sweeten a field, and the one place a mod says that something has been laid on the ground (Framework 0.434.0). D'thorga Farming listens;
/// D'thorga Framework's Dubs Bad Hygiene tie-in tells it of biosolids.
/// </summary>
public static class SoilGoods
{
    static List<ThingDef>? byHand;

    /// <summary>What our own colonists can spread, in the order the goods were loaded.</summary>
    public static List<ThingDef> ByHand => byHand ??= DefDatabase<ThingDef>.AllDefsListForReading.FindAll(def => Of(def) is { } && def.GetModExtension<PhobosSoilGoodExtension>().byHand);

    public static SoilGood? Of(ThingDef? def) => def?.GetModExtension<PhobosSoilGoodExtension>()?.gives;

    /// <summary>Somebody laid this on one square of ground: the map, the square, what it is and its weight in kilograms.</summary>
    public static event Action<Map, IntVec3, ThingDef, double>? Laid;

    /// <summary>For another mod's own spreading work: says what was laid on a square. Costs nothing while nobody listens.</summary>
    public static void Lay(Map? map, IntVec3 cell, ThingDef? what, double kilograms)
    {
        if (map == null || what == null || kilograms <= 0 || Laid == null || Of(what) == null) return;
        Laid(map, cell, what, kilograms);
    }
}

[DefOf]
public static class SoilDefOf
{
    public static ThingDef PhobosSoilTestKit = null!;

    static SoilDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SoilDefOf));
}
