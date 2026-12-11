using System.Collections.Generic;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Buildings;

/// <summary>
/// A drying rack (Framework 0.619.0; docs/development/colony-gazette.md, GZ24, the owner's card of 12 Dec 2026: "Press, then a drying rack"). It is a storage
/// building that takes only wet things (<see cref="CompPhobosDries"/>), so haulers fill it by the game's own hauling, as many at once as there are, with no job of
/// its own. At each look the things on it dry by the warmth there (<see cref="DryingRule"/>); a stack that is dry becomes what it dries into, on the same spot,
/// and since the rack does not take that, haulers carry it to storage. Rain or snow on an unroofed rack keeps everything wet.
/// <para>Cost: a look every 250 ticks over its own few cells; nothing while it holds nothing.</para>
/// </summary>
public class Building_PhobosDryingRack : Building_Storage
{
    static readonly List<Thing> Wet = new();

    /// <summary>How fast things dry on it now, against a mild room.</summary>
    public double Pace => Spawned ? DryingRule.Pace(Position.GetTemperature(Map), Wetted) : 0.0;

    /// <summary>Whether rain or snow falls on it.</summary>
    public bool Wetted => Spawned && !Map.roofGrid.Roofed(Position) && (Map.weatherManager.RainRate > 0f || Map.weatherManager.SnowRate > 0f);

    public override void TickRare()
    {
        base.TickRare();
        if (!Spawned) return;
        Wet.Clear();
        foreach (IntVec3 cell in AllSlotCellsList())
        {
            foreach (Thing thing in cell.GetThingList(Map))
            {
                if (thing.def.category == ThingCategory.Item && thing.TryGetComp<CompPhobosDries>() != null) Wet.Add(thing);
            }
        }
        if (Wet.Count == 0) return;
        double pace = Pace;
        if (pace <= 0.0) return;
        double hours = (double)GenTicks.TickRareInterval / GenDate.TicksPerHour;
        foreach (Thing wet in Wet)
        {
            if (wet.TryGetComp<CompPhobosDries>() is { } dries && dries.Dry(hours, pace)) Finish(wet, dries, pace);
        }
        Wet.Clear();
    }

    void Finish(Thing wet, CompPhobosDries dries, double pace)
    {
        if (dries.Props.driesInto is not { } into) return;
        int count = wet.stackCount;
        IntVec3 cell = wet.Position;
        Map map = Map;
        wet.Destroy();
        while (count > 0)
        {
            Thing dry = ThingMaker.MakeThing(into);
            dry.stackCount = System.Math.Min(count, System.Math.Max(1, into.stackLimit));
            count -= dry.stackCount;
            GenPlace.TryPlaceThing(dry, cell, map, ThingPlaceMode.Near);
        }
        if (Seen.Wants("framework.dried-on-rack", this))
        {
            string band = pace >= 1.5 ? "warm" : pace >= 0.75 ? "mild" : "cold";
            Seen.Note("framework.dried-on-rack", this, into.label, band, new[] { new KeyValuePair<string, double>("pace", pace) });
        }
    }

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        string line = Wetted
            ? "PhobosFramework_RackWetted".Translate().Resolve()
            : "PhobosFramework_RackPace".Translate(((float)Pace).ToStringPercent().Named("PACE")).Resolve();
        return text.NullOrEmpty() ? line : text + "\n" + line;
    }
}
