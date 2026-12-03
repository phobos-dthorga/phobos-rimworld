using System.Collections.Generic;
using DubsBadHygiene;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Hygiene;

/// <summary>Who in a linked bed a bedside device's water reaches.</summary>
public enum BedWaterReach
{
    /// <summary>Everyone lying in a bed it is linked to.</summary>
    Bed,
    /// <summary>Those whose head is on a cell against its side.</summary>
    Beside,
    /// <summary>The one it stands over: on the cell of their head, or the next one down the bed.</summary>
    Above,
}

/// <summary>
/// Gives whoever lies in a bed this building is linked to a drink from Dubs Bad Hygiene's plumbing before they are thirsty (Framework
/// 0.420.0; the owner, 3 Dec 2026, of nutrient paste drippers and feeding tubes; docs/development/bed-water.md). For a building with the
/// game's CompProperties_Facility, linked to beds; with power, if it has any. Pair it with CompProperties_PhobosPipeUnderlay so a pipe joins
/// it. It lives in the Dubs Bad Hygiene assembly: add it in a patch that runs only with that mod.
/// </summary>
public class CompProperties_PhobosBedWater : CompProperties
{
    /// <summary>A drink is given below this thirst, 0 to 1. Authored: Dubs sends someone to drink at 0.3 and has a carer bring water at 0.2, so
    /// nobody here gets that far, and someone who slept the night wakes with at least this much.</summary>
    public float drinkBelow = 0.75f;

    /// <summary>Litres for a drink from parched to full: D'thorga's vehicles' own figure for a drink. At Dubs' usual 1.6 thirsts a day that is
    /// about 2.4 L a day, near what a person drinks.</summary>
    public float litresPerFullThirst = 1.5f;

    /// <summary>Who in a linked bed it reaches: set it to whom the building itself looks after.</summary>
    public BedWaterReach reach = BedWaterReach.Bed;

    public CompProperties_PhobosBedWater() => compClass = typeof(CompPhobosBedWater);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (drinkBelow is <= 0f or > 1f) yield return "PhobosBedWater: drinkBelow must be above 0 and at most 1.";
        if (litresPerFullThirst <= 0f) yield return "PhobosBedWater: litresPerFullThirst must be above 0.";
        if (!parentDef.HasComp(typeof(CompFacility))) yield return "PhobosBedWater: the building needs CompProperties_Facility, which links it to beds.";
    }

    public override IEnumerable<StatDrawEntry> SpecialDisplayStats(StatRequest req)
    {
        foreach (StatDrawEntry entry in base.SpecialDisplayStats(req)) yield return entry;
        if (!DubsBadHygiene.Settings.ThirstNeed) yield break;
        yield return new StatDrawEntry(StatCategoryDefOf.Building, "PhobosBedWater_Stat".Translate(), "PhobosBedWater_StatValue".Translate(),
            "PhobosBedWater_StatDesc".Translate(drinkBelow.ToStringPercent().Named("LEVEL"), litresPerFullThirst.ToString("0.#").Named("LITRES")),
            StatOrder);
    }

    /// <summary>Just below the game's own power line in the same block.</summary>
    const int StatOrder = 4990;
}

/// <summary>The drinks themselves. It looks on the map's own steady round, not on its building's rare tick, which Vanilla Nutrient Paste
/// Expanded's devices pass on only while their paste lasts: water comes with the paste pipe empty too. Nothing is saved.</summary>
public class CompPhobosBedWater : ThingComp, ISteadyLook
{
    readonly PlumbingFeed feed = new();
    CompFacility? facility;
    CompPowerTrader? power;

    CompProperties_PhobosBedWater Props => (CompProperties_PhobosBedWater)props;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        facility = parent.GetComp<CompFacility>();
        power = parent.GetComp<CompPowerTrader>();
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    public void SteadyLook()
    {
        if (!DubsBadHygiene.Settings.ThirstNeed || facility == null || power is { PowerOn: false } || !parent.Spawned) return;
        List<Thing> linked = facility.LinkedBuildings;
        for (int i = 0; i < linked.Count; i++)
        {
            if (linked[i] is not Building_Bed { Spawned: true } bed) continue;
            foreach (Pawn pawn in bed.CurOccupants)
            {
                if (Reaches(bed, pawn)) GiveDrink(pawn);
            }
        }
    }

    bool Reaches(Building_Bed bed, Pawn pawn)
    {
        if (Props.reach == BedWaterReach.Bed) return true;
        CellRect stands = parent.OccupiedRect();
        return Props.reach == BedWaterReach.Beside
            ? stands.ClosestCellTo(pawn.Position).AdjacentToCardinal(pawn.Position)
            : stands.Contains(pawn.Position) || stands.Contains(pawn.Position + bed.Rotation.FacingCell);
    }

    void GiveDrink(Pawn pawn)
    {
        if (pawn.needs?.TryGetNeed<Need_Thirst>() is not { } thirst || thirst.IsFrozen) return;
        // Dubs' lite mode has no plumbing: its basins give water for nothing, and so does this.
        bool free = PlumbingFeed.LiteMode;
        // Asked first without the water's quality, so a bed of people who have had enough never looks at the plumbing.
        float drink = BedWaterRule.Drink(thirst.CurLevel, Props.drinkBelow, contaminated: false);
        if (drink <= 0f) return;
        var quality = ContaminationLevel.Treated;
        if (!free)
        {
            float litres = BedWaterRule.Litres(drink, Props.litresPerFullThirst);
            if (BedWaterRule.Drink(thirst.CurLevel, Props.drinkBelow, feed.Contaminated(parent, litres)) <= 0f) return;
            if (feed.TryPull(parent, litres, out quality) != WaterDraw.Flowing) return;
        }
        float before = thirst.CurLevel;
        thirst.Drink(drink);
        SanitationUtil.ContaminationCheckDrinking(pawn, quality);
        if (Seen.Wants("hygiene.bed-water", parent, Props.reach.ToString()))
        {
            Seen.Note("hygiene.bed-water", parent, pawn.LabelShort + " " + before.ToString("0.00") + " -> " + thirst.CurLevel.ToString("0.00"),
                Props.reach.ToString());
        }
    }

    public override string? CompInspectStringExtra()
    {
        if (!DubsBadHygiene.Settings.ThirstNeed || !parent.Spawned) return null;
        if (PlumbingFeed.LiteMode) return "PhobosBedWater_Connected".Translate().Resolve();
        // Read only while it is selected, so the line is never behind the pipes.
        float litres = Props.litresPerFullThirst;
        return feed.Check(parent, litres) switch
        {
            WaterDraw.NoPlumbing => "PhobosBedWater_NoPlumbing".Translate().Resolve(),
            WaterDraw.TowersEmpty => "PhobosBedWater_TowersEmpty".Translate().Resolve(),
            _ => (feed.Contaminated(parent, litres) ? "PhobosBedWater_Contaminated" : "PhobosBedWater_Connected").Translate().Resolve(),
        };
    }
}
