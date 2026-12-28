using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Rooms;

/// <summary>
/// A room's print for the round trip (RL8 in docs/development/rooms-that-close.md): every thing closing would lift, with what it holds and the
/// state it is in (Framework 0.878.0), and the room's layers that are no thing (RL3). Two prints of one room at one tick must be the same.
/// <para><b>Not printed</b>: the air's temperature, which a host sets again by its own rule at opening (a cabin takes its vehicle's).</para>
/// </summary>
public static class RoomPrints
{
    /// <summary>Every thing closing would lift, as the round trip compares it.</summary>
    public static List<PrintedThing> Things(Map map) =>
        map.listerThings.AllThings.Where(static thing => RoomLedgers.Choose(thing) == LiftChoice.Lift).Select(static thing => new PrintedThing(
            thing.thingIDNumber, thing.def.defName, thing.Position.x, thing.Position.z, thing.Rotation.AsInt, thing.stackCount,
            thing.HitPoints, thing.TryGetQuality(out QualityCategory quality) ? (int)quality : -1, thing is Pawn, Holds(thing), State(thing))).ToList();

    /// <summary>What a thing holds, at any depth, by id: a person's clothes, weapons and pack, a packed building, a container's goods.</summary>
    static string Holds(Thing thing)
    {
        if (thing is not IThingHolder holder) return "";
        var inside = new List<Thing>();
        ThingOwnerUtility.GetAllThingsRecursively(holder, inside);
        return string.Join(", ", inside.Where(held => held != thing).OrderBy(static held => held.thingIDNumber)
            .Select(static held => $"{held.def.defName}#{held.thingIDNumber} x{held.stackCount} hp {held.HitPoints}"));
    }

    /// <summary>The state a thing is in that its print does not otherwise show; a person's health, needs, memories and whether they are drafted.</summary>
    static string State(Thing thing)
    {
        var state = new List<string>();
        if (thing.Faction != null) state.Add("faction " + thing.Faction.loadID);
        if (thing.TryGetComp<CompForbiddable>() is { Forbidden: true }) state.Add("forbidden");
        if (thing.TryGetComp<CompRottable>() is { } rot) state.Add("rot " + Text(rot.RotProgress));
        if (thing.TryGetComp<CompRefuelable>() is { } fuel) state.Add("fuel " + Text(fuel.Fuel));
        if (thing.TryGetComp<CompPowerBattery>() is { } battery) state.Add("charge " + Text(battery.StoredEnergy));
        if (thing is Pawn pawn)
        {
            if (pawn.Drafted) state.Add("drafted");
            if (pawn.Downed) state.Add("downed");
            if (pawn.CurrentBed() is { } bed) state.Add("in bed " + bed.thingIDNumber);
            if (pawn.health?.hediffSet is { } health)
                state.Add("health " + string.Join(", ", health.hediffs.Select(static h => $"{h.def.defName}@{h.Part?.def.defName ?? "body"} {Text(h.Severity)}")
                    .OrderBy(static text => text, StringComparer.Ordinal)));
            if (pawn.needs != null)
                state.Add("needs " + string.Join(", ", pawn.needs.AllNeeds.Select(static n => $"{n.def.defName} {Text(n.CurLevel)}").OrderBy(static text => text, StringComparer.Ordinal)));
            if (pawn.needs?.mood?.thoughts?.memories is { } memories) state.Add("memories " + memories.Memories.Count);
        }
        return string.Join("; ", state);
    }

    /// <summary>
    /// What the room holds that is no thing (RL3), each as one text: floors, foundations, colours, roofs and gases cell by cell, then its zones,
    /// areas and designations.
    /// </summary>
    public static Dictionary<string, string> Layers(Map map)
    {
        List<IntVec3> cells = map.AllCells.OrderBy(static c => RoomLedgerRule.Pack(c.x, c.z)).ToList();
        string PerCell(Func<IntVec3, string?> of) => RoomRoundTripRule.Runs(cells.Select(cell => of(cell) ?? "-"));
        string Cells(IEnumerable<IntVec3> some) => string.Join(" ", some.Select(static c => RoomLedgerRule.Pack(c.x, c.z)).OrderBy(static c => c));
        string Sorted(IEnumerable<string> texts) => string.Join("; ", texts.OrderBy(static text => text, StringComparer.Ordinal));
        return new Dictionary<string, string>
        {
            ["floors"] = PerCell(cell => map.terrainGrid.TopTerrainAt(cell)?.defName),
            ["foundations"] = PerCell(cell => map.terrainGrid.FoundationAt(cell)?.defName),
            ["colours"] = PerCell(cell => map.terrainGrid.ColorAt(cell)?.defName),
            ["roofs"] = PerCell(cell => map.roofGrid.RoofAt(cell)?.defName),
            ["gases"] = PerCell(cell => map.gasGrid.GetDirect(cell).ToString(CultureInfo.InvariantCulture)),
            ["zones"] = Sorted(map.zoneManager.AllZones.Select(zone => $"{zone.GetType().Name} {zone.label}"
                + (zone is Zone_Stockpile stockpile ? $" {stockpile.settings.Priority}, {stockpile.settings.filter.AllowedDefCount} kinds" : "") + ": " + Cells(zone.Cells))),
            ["areas"] = Sorted(map.areaManager.AllAreas.Where(static area => area.TrueCount > 0).Select(area => $"{area.GetType().Name} {area.Label}: " + Cells(area.ActiveCells))),
            ["designations"] = Sorted(map.designationManager.AllDesignations.Select(static mark => mark.def.defName + " on "
                + (mark.target.HasThing ? "#" + mark.target.Thing.thingIDNumber : RoomLedgerRule.Pack(mark.target.Cell.x, mark.target.Cell.z).ToString(CultureInfo.InvariantCulture)))),
        };
    }

    static string Text(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
