using System.Collections.Generic;
using System.Linq;
using Phobos.VehicleSystems;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// A call for a load (Radio 0.83.0; docs/development/radio-life-on-the-air.md, RN18): once a game hour, a colonist on a hand-held in touch,
/// awake and not drafted, with the rules' loose stacks near them that a loop vehicle's "Gather what" would take, far enough from that loop's
/// drop-off, calls the nearest such vehicle, which takes a call-up (D'thorga Framework's <see cref="CompPhobosRoute.CallUp"/>): it goes once
/// done at its stop, lifts what it gathers there, and goes back to its loop. At most once a day each colonist [A]. Behind the setting
/// "Colonists call a loop vehicle for a load", on.
/// <para>Cost: once a game hour for each home map with a loop vehicle that takes call-ups: a look at the colonists on hand-helds (a few) and
/// the cells round each (a few hundred). Nothing on any tick.</para>
/// </summary>
public static class RadioLoadCalls
{
    /// <summary>The day each colonist last called: not saved [A]; a load makes it one more call at most.</summary>
    private static readonly Dictionary<Pawn, int> calledDay = new();

    public static void Look(Map map)
    {
        if (!RadioMod.Settings.callForLoad || !map.IsPlayerHome) return;
        List<CompPhobosRoute> trucks = new();
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            if (pawn is VehiclePawn vehicle && vehicle.Faction == Faction.OfPlayer && vehicle.GetComp<CompPhobosRoute>() is { TakesCallUps: true } route)
                trucks.Add(route);
        if (trucks.Count == 0) return;
        RadioRulesDef rules = RadioRulesDef.Current;
        int day = GenDate.DaysPassed;
        if (calledDay.Count > 64) calledDay.Clear();
        foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned)
        {
            if (trucks.Count == 0) return;
            if (colonist.Drafted || colonist.Downed || !colonist.Awake() || colonist.InMentalState) continue;
            if (calledDay.TryGetValue(colonist, out int last) && last == day) continue;
            if (PawnHandhelds.First(colonist) == null || !RadioAdvice.InTouch(colonist)) continue;
            List<Thing> loose = Loose(colonist, map, rules.liftNearCells);
            if (loose.Count < rules.liftLooseStacks) continue;
            CompPhobosRoute? pick = null;
            float nearest = float.MaxValue;
            foreach (CompPhobosRoute truck in trucks)
            {
                IntVec3 dropOff = truck.DropOff;
                if (!dropOff.IsValid) continue;
                int stacks = loose.Count(truck.Gathers);
                if (!NetworkRule.CallsForLoad(stacks, rules.liftLooseStacks, colonist.Position.DistanceTo(dropOff), rules.liftFarCells)) continue;
                float distance = colonist.Position.DistanceTo(truck.parent.Position);
                if (distance >= nearest) continue;
                nearest = distance;
                pick = truck;
            }
            if (pick == null) continue;
            if (pick.CallUp(colonist.Position, colonist) != null) continue;
            calledDay[colonist] = day;
            trucks.Remove(pick);
            RadioLog.Add(RadioLogKind.Talk, "PhobosRadioLoad_Called".Translate(colonist.LabelShort.Named("CALLER"), pick.parent.LabelShort.Named("VEHICLE")).Resolve());
            if (Seen.Wants("radio.load-call", colonist)) Seen.Note("radio.load-call", colonist, pick.parent.LabelShort + ", " + loose.Count + " stacks");
        }
    }

    /// <summary>Loose stacks near a colonist: items, not forbidden, in no storage, that could be hauled.</summary>
    private static List<Thing> Loose(Pawn colonist, Map map, int cells)
    {
        var found = new List<Thing>();
        foreach (Thing thing in GenRadial.RadialDistinctThingsAround(colonist.Position, map, cells, true))
        {
            if (thing.def.category != ThingCategory.Item || !thing.def.EverHaulable || thing.IsForbidden(Faction.OfPlayer)) continue;
            if (thing.IsInAnyStorage()) continue;
            found.Add(thing);
        }
        return found;
    }
}

/// <summary>Calls for a load, once a game hour on each map (Radio 0.83.0, RN18): offset from the hour's other looks.</summary>
public sealed class MapComponent_PhobosLoadCalls : MapComponent
{
    /// <summary>Where in the hour the look falls (authored), apart from the radio's hourly hub.</summary>
    private const int Offset = 1789;

    public MapComponent_PhobosLoadCalls(Map map) : base(map) { }

    public override void MapComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour != Offset) return;
        RadioLoadCalls.Look(map);
    }
}
