using System;
using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Health;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>What stands between a neutron source and a place, read off the map.</summary>
public static class NeutronScreens
{
    /// <summary>The share of a source's neutrons that gets from one cell to another past every wall between, the source's own building aside.</summary>
    public static double Through(Map map, IntVec3 from, IntVec3 to, Thing? source)
    {
        double share = 1;
        foreach (IntVec3 cell in GenSight.PointsOnLineOfSight(from, to))
        {
            if (cell == to || !cell.InBounds(map) || cell.GetEdifice(map) is not { } wall || wall == source || wall.def.Fillage != FillCategory.Full) continue;
            share *= NeutronDoseRule.Passes(Of(wall));
        }
        return share;
    }

    static NeutronScreen Of(Building wall)
    {
        if (wall.def.building is { isNaturalRock: true }) return NeutronScreen.Stone;
        if (wall.Stuff?.stuffProps?.categories is not { } kinds) return NeutronScreen.Other;
        return kinds.Contains(StuffCategoryDefOf.Stony) ? NeutronScreen.Stone : kinds.Contains(StuffCategoryDefOf.Woody) ? NeutronScreen.Wood
            : kinds.Contains(StuffCategoryDefOf.Metallic) ? NeutronScreen.Metal : NeutronScreen.Other;
    }

    /// <summary>Whether its neutrons get out some way with too little between: looked at in the eight directions.</summary>
    public static bool Open(Thing source)
    {
        Map map = source.Map;
        foreach (IntVec3 way in GenAdj.AdjacentCells)
        {
            IntVec3 end = source.Position + way * (NeutronDoseRule.LookedAt + Math.Max(source.def.size.x, source.def.size.z) / 2);
            if (end.InBounds(map) && Through(map, source.Position, end, source) > NeutronDoseRule.Shielded) return true;
        }
        return false;
    }
}

/// <summary>
/// The dose near a neutron source (Framework 0.1069.0; docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC58), on the hot dust's pattern: four times an hour it asks
/// which sources send any, a packed one and one in somebody's arms too, and gives everybody near them a dose through the one door (<see cref="RadiationDoses"/>). On a map with no source
/// that is a look at three short lists. Nothing is saved.
/// </summary>
public sealed class MapComponent_PhobosNeutronDose : MapComponent
{
    const int PassTicks = 625;

    readonly List<(IntVec3 at, Thing? building, double graysPerHour)> shining = new();

    public MapComponent_PhobosNeutronDose(Map map) : base(map) { }

    public override void MapComponentTick()
    {
        if ((Find.TickManager.TicksGame + map.uniqueID) % PassTicks != 0) return;
        if (!FrameworkMod.Settings.neutronDose || !RadiationDoses.Active) return;
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        Gather(pawns);
        if (shining.Count == 0) return;
        double hours = PassTicks / (double)GenDate.TicksPerHour;
        // Somebody may die of it and leave the list, so it is walked from its end.
        for (int p = pawns.Count - 1; p >= 0; p--)
        {
            Pawn pawn = pawns[p];
            if (pawn.Dead || !pawn.RaceProps.IsFlesh) continue;
            double grays = 0;
            foreach ((IntVec3 at, Thing? building, double graysPerHour) in shining)
            {
                float cells = pawn.Position.DistanceTo(at);
                if (cells > NeutronDoseRule.Reach) continue;
                grays += NeutronDoseRule.Grays(graysPerHour, cells, NeutronScreens.Through(map, at, pawn.Position, building), hours);
            }
            if (grays <= 0 || !RadiationDoses.Give(pawn, (float)grays, "neutron source")) continue;
            if (Seen.Wants("chemistry.neutron-dose", pawn)) Seen.Note("chemistry.neutron-dose", pawn, null, null, new[] { new KeyValuePair<string, double>("milligrays", grays * 1000) });
        }
        shining.Clear();
    }

    void Gather(IReadOnlyList<Pawn> pawns)
    {
        shining.Clear();
        IReadOnlyList<CompPhobosNeutronSource> sources = MapRegistry<CompPhobosNeutronSource>.On(map);
        for (int i = 0; i < sources.Count; i++)
        {
            CompPhobosNeutronSource source = sources[i];
            double full = source.Props.graysPerHour, share = full > 0 ? source.Strength / source.Props.neutronsPerHour : 0;
            if (share > 0) shining.Add((source.parent.Position, source.parent, full * share));
        }
        List<Thing> packed = map.listerThings.ThingsInGroup(ThingRequestGroup.MinifiedThing);
        for (int i = 0; i < packed.Count; i++) Add(packed[i], packed[i].Position);
        for (int i = 0; i < pawns.Count; i++) Add(pawns[i].carryTracker?.CarriedThing, pawns[i].Position);
    }

    /// <summary>Packed up, one that needs no power goes on shining.</summary>
    void Add(Thing? thing, IntVec3 at)
    {
        if (thing is MinifiedThing { InnerThing: { } inner } && inner.TryGetComp<CompPhobosNeutronSource>() is { Props.devices.Count: 0, Props.graysPerHour: > 0 } source && inner.TryGetComp<CompPowerTrader>() == null)
            shining.Add((at, null, source.Props.graysPerHour));
    }
}
