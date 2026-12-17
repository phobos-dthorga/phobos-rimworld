using System.Collections.Generic;
using Phobos.Framework.Environment;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Upgrades;

/// <summary>
/// One piece of builders' work on a standing building (Framework 0.426.0): materials are brought, then it is worked. An upgrade is one, and the mending of a plant's
/// part is another; the jobs in <see cref="JobDriver_PhobosFitBuildingUpgrade"/> do either. A building may have both at once. Each is kept on the map's
/// <see cref="MapRegistry{T}"/> while its building stands there.
/// </summary>
public interface IBuildingWork
{
    ThingWithComps Building { get; }
    /// <summary>What is still to be brought; nothing where there is no work, or it takes no materials.</summary>
    List<(ThingDef what, int count)> Missing();
    /// <summary>There is work, and everything for it is there.</summary>
    bool ReadyForWork { get; }
    /// <summary>The Construction skill it takes.</summary>
    int SkillNeeded { get; }
    /// <summary>How far along it is, 0 to 1.</summary>
    float Progress { get; }
    /// <summary>This many of a material, never more than is missing, were brought and used up.</summary>
    void Brought(ThingDef what, int count);
    /// <summary>A colonist's work on it; true when it is done.</summary>
    bool Work(Pawn pawn, float amount);
}

/// <summary>
/// Building work that wants to see the item brought before it is used up (Framework 0.631.0): a machine's part keeps the wear its item
/// carried in its hit points. Read for each stack handed over, before <see cref="IBuildingWork.Brought"/>.
/// </summary>
public interface IBuildingWorkReadsItem
{
    void Reading(Thing item);
}

/// <summary>
/// Building work that says how many builders may be at it at once (Framework 0.778.0), in place of the building's size alone: a hull in a dry dock
/// has room along both sides for more than a large building's four (YD7 of docs/development/strategic-submarine-yard.md).
/// </summary>
public interface IBuildingWorkHands
{
    int Hands { get; }
}

/// <summary>The buildings' work on a map, as the builders' jobs see it.</summary>
public static class BuildingWorks
{
    /// <summary>The work on a faction's buildings, whether or not there is any to do now.</summary>
    public static IEnumerable<IBuildingWork> On(Map map, Faction faction)
    {
        IReadOnlyList<IBuildingWork> all = MapRegistry<IBuildingWork>.On(map);
        for (int i = 0; i < all.Count; i++)
        {
            if (OwnerOf(all[i].Building) == faction) yield return all[i];
        }
    }

    /// <summary>
    /// Whose a thing taking work is: its own faction; or, for an item, which has none, the player's while it lies on a home of theirs
    /// (Framework 0.617.0, so an item such as a satellite awaiting launch takes upgrades; docs/development/recon-satellites.md, RS2 to RS4).
    /// </summary>
    public static Faction? OwnerOf(Thing thing) =>
        thing.Faction ?? (thing.def.category == ThingCategory.Item && thing.MapHeld is { IsPlayerHome: true } ? Faction.OfPlayer : null);

    /// <summary>The work of this building that wants materials, or that is ready to be done.</summary>
    public static IBuildingWork? At(Thing? building, bool ready)
    {
        if (building == null) return null;
        IReadOnlyList<IBuildingWork> all = MapRegistry<IBuildingWork>.On(building.MapHeld);
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Building == building && (ready ? all[i].ReadyForWork : all[i].Missing().Count > 0)) return all[i];
        }
        return null;
    }

    /// <summary>How many builders may be at a building's work at once: what its work says (<see cref="IBuildingWorkHands"/>), else by its size.</summary>
    public static int HandsAt(Thing building)
    {
        IReadOnlyList<IBuildingWork> all = MapRegistry<IBuildingWork>.On(building.MapHeld);
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Building == building && all[i] is IBuildingWorkHands hands) return System.Math.Max(1, hands.Hands);
        }
        return Phobos.Framework.Rules.ManyHandsRule.BySize(System.Math.Max(1, building.def.size.x * building.def.size.z));
    }

    /// <summary>Puts the carried material into whatever work of the building wants it, no more than is wanted, and drops the rest. Returns how many went in.</summary>
    public static int Deliver(Pawn pawn, Thing building)
    {
        int moved = 0;
        IReadOnlyList<IBuildingWork> all = MapRegistry<IBuildingWork>.On(building.MapHeld);
        for (int i = 0; i < all.Count && pawn.carryTracker.CarriedThing is { } carried; i++)
        {
            if (all[i].Building != building) continue;
            int wanted = 0;
            foreach ((ThingDef what, int count) in all[i].Missing())
            {
                if (what == carried.def) wanted += count;
            }
            int now = Mathf.Min(wanted, carried.stackCount);
            if (now <= 0) continue;
            ThingDef def = carried.def;
            Thing used = carried.SplitOff(now);
            (all[i] as IBuildingWorkReadsItem)?.Reading(used);
            if (!used.Destroyed) used.Destroy();
            all[i].Brought(def, now);
            moved += now;
        }
        if (pawn.carryTracker.CarriedThing != null) pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
        return moved;
    }

    /// <summary>Puts materials down beside a place, as stacks.</summary>
    public static void PutDown(Dictionary<ThingDef, int> materials, IntVec3 at, Map map)
    {
        foreach (KeyValuePair<ThingDef, int> line in materials)
        {
            int left = line.Value;
            while (left > 0)
            {
                Thing thing = ThingMaker.MakeThing(line.Key, GenStuff.DefaultStuffFor(line.Key));
                thing.stackCount = Mathf.Min(left, line.Key.stackLimit);
                left -= thing.stackCount;
                GenPlace.TryPlaceThing(thing, at, map, ThingPlaceMode.Near);
            }
        }
    }
}
