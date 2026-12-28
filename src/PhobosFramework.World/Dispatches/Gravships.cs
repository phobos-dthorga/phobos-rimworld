using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>
/// The player's gravships that cannot lift off, by what the game looks at before a launch (Building_GravEngine.CanLaunch): a pilot console and a thruster that work, and fuel. A part that stops
/// none of them is left out, and so is a ship that is only cooling down. (Framework 0.449.0.)
/// </summary>
public sealed class DispatchTroubleSource_Gravship : DispatchTroubleSource
{
    /// <summary>A flight's least cost in the game, in tiles of the plain fuel use (GravshipUtility.TryGetPathFuelCost: 50 at 10 a tile): under it a ship is stuck.</summary>
    const float LeastTiles = 5f;

    /// <summary>What they bring it up to: enough for a short flight, or down from orbit (authored).</summary>
    const float BringTiles = 15f;

    /// <summary>A repair can fail and use up its component, so with any breakdown one more comes (authored).</summary>
    const int SpareComponents = 1;

    public override IEnumerable<DispatchTrouble> Find()
    {
        if (!ModsConfig.OdysseyActive) yield break;
        foreach (Map map in Verse.Find.Maps)
            foreach (Building_GravEngine engine in map.listerBuildings.AllBuildingsColonistOfClass<Building_GravEngine>())
                if (On(engine) is { } trouble) yield return trouble;
    }

    static DispatchTrouble? On(Building_GravEngine engine)
    {
        Map map = engine.Map;
        // Read from what stands on the deck: a blocked thruster has lost its link to the engine, and is not in the engine's own list.
        List<Building> parts = map.listerBuildings.allBuildingsColonist.Where(b => OnShip(engine, b)).ToList();
        List<Building> consoles = parts.Where(b => b.DefComp<CompPilotConsole>() != null).ToList();
        List<Building> thrusters = parts.Where(b => b.DefComp<CompGravshipThruster>() != null).ToList();
        // A deck with none of either is a ship still being built, and nobody is called out for that.
        if (consoles.Count == 0 || thrusters.Count == 0) return null;

        var causes = new List<string>();
        var beyond = new List<string>();
        var needs = new List<ThingDefCountClass>();
        List<Building> broken = new();
        if (!consoles.Any(Works)) broken.AddRange(consoles.Where(Broken));
        if (!thrusters.Any(t => Works(t) && !Blocked(t)))
        {
            broken.AddRange(thrusters.Where(Broken));
            foreach (Building blocked in thrusters.Where(Blocked)) beyond.Add("PhobosDispatch_GravshipBlocked".Translate(blocked.LabelNoCount.Named("PART")).Resolve());
        }
        foreach (Building part in broken) causes.Add("PhobosDispatch_GravshipBroken".Translate(part.LabelNoCount.Named("PART")).Resolve());
        if (broken.Count > 0) needs.Add(new ThingDefCountClass(ThingDefOf.ComponentIndustrial, broken.Count + SpareComponents));
        var tasks = new List<DispatchTask>();
        (ThingDef Fuel, int Count)? fuel = Fuel(engine, parts, causes, needs);
        if (fuel is { } wanted) tasks.Add(new DispatchTask_GravshipFuel(engine, wanted.Fuel, wanted.Count));
        tasks.AddRange(broken.Select(b => new DispatchTask_Breakdown(b)));
        foreach (Thing part in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial))
        {
            if (part.Faction != Faction.OfPlayer && OnShip(engine, part))
                beyond.Add("PhobosDispatch_GravshipUnclaimed".Translate(part.LabelNoCount.Named("PART")).Resolve());
        }
        if (causes.Count == 0) return null;
        return new DispatchTrouble(engine, DispatchTarget_Thing.NameOf(engine), causes, DispatchTroubles.Lacking(map, needs), beyond)
        {
            Tasks = tasks,
            // Somebody who knows the work needs no component to spare.
            WorkGoods = needs.Select(n => n.thingDef == ThingDefOf.ComponentIndustrial && broken.Count > 0 ? new ThingDefCountClass(n.thingDef, broken.Count) : new ThingDefCountClass(n.thingDef, n.count)).ToList(),
        };
    }

    /// <summary>Whether it is a ship's part on this ship, by the game's own rule: some need only a deck that reaches the engine's.</summary>
    internal static bool OnShip(Building_GravEngine engine, Thing part) =>
        part.DefComp<CompGravshipFacility>() is { } facility
        && (engine.OnValidSubstructure(part) || facility.Props.onlyRequiresLooseConnection && engine.LooselyConnectedToGravEngine(part));

    static bool Broken(Building part) => part.DefComp<CompBreakdownable>() is { BrokenDown: true };

    static bool Works(Building part) => !Broken(part);

    static bool Blocked(Building part) => part.DefComp<CompGravshipThruster>() is { Blocked: true };

    /// <summary>Fuel for a ship with less than any flight costs: what brings its tanks up to a short flight, and no more than goes into them.</summary>
    static (ThingDef Fuel, int Count)? Fuel(Building_GravEngine engine, List<Building> parts, List<string> causes, List<ThingDefCountClass> needs)
    {
        List<GravshipTank> tanks = parts.Select(GravshipTank.Of).Where(t => t != null).Select(t => t!.Value).ToList();
        if (tanks.Count == 0) return null;
        float use = engine.FuelUseageFactor;
        float tiles = tanks.Sum(t => t.Held / (t.PerTile * use));
        if (tiles >= LeastTiles) return null;
        // A ship with tanks of more than one fuel is brought the one it has most room for.
        IGrouping<ThingDef, GravshipTank> kind = tanks.GroupBy(t => t.Fuel).MaxBy(g => g.Sum(t => t.Room / t.PerTile))!;
        float units = Mathf.Min((BringTiles - tiles) * kind.First().PerTile * use, kind.Sum(t => t.Room));
        int count = Mathf.CeilToInt(units / kind.First().PerItem);
        causes.Add("PhobosDispatch_GravshipFuel".Translate(Mathf.FloorToInt(tiles).Named("TILES"), kind.Key.label.Named("FUEL")).Resolve());
        if (count <= 0) return null;
        needs.Add(new ThingDefCountClass(kind.Key, count));
        return (kind.Key, count);
    }
}

/// <summary>A building that broke down is put right with a component (Framework 0.454.0), as the game's own repair does, without its chance to fail.</summary>
public sealed class DispatchTask_Breakdown : DispatchTask
{
    public DispatchTask_Breakdown() { }

    public DispatchTask_Breakdown(Thing part) => thing = part;

    CompBreakdownable? Comp => thing is ThingWithComps with ? with.DefComp<CompBreakdownable>() : null;

    public override string Label => "PhobosDispatch_TaskBreakdown".Translate((thing?.LabelNoCount ?? "").Named("PART")).Resolve();

    public override bool Wanted => thing is { Spawned: true } && Comp is { BrokenDown: true };

    public override bool Do(DispatchVisit visit)
    {
        if (!visit.Use(ThingDefOf.ComponentIndustrial, 1)) return false;
        Comp!.Notify_Repaired();
        return true;
    }
}

/// <summary>Fuel they brought goes into a gravship's tanks (Framework 0.454.0).</summary>
public sealed class DispatchTask_GravshipFuel : DispatchTask
{
    ThingDef? fuel;
    int count;

    public DispatchTask_GravshipFuel() { }

    public DispatchTask_GravshipFuel(Building_GravEngine engine, ThingDef fuel, int count)
    {
        thing = engine;
        this.fuel = fuel;
        this.count = count;
    }

    public override string Label => "PhobosDispatch_TaskFuel".Translate((fuel?.label ?? "").Named("FUEL")).Resolve();

    public override bool Wanted => thing is { Spawned: true } && fuel != null && Tanks().Any();

    IEnumerable<(ThingWithComps Thing, GravshipTank Tank)> Tanks()
    {
        if (thing is not Building_GravEngine { Map: { } map } engine) yield break;
        foreach (Building building in map.listerBuildings.allBuildingsColonist)
            if (DispatchTroubleSource_Gravship.OnShip(engine, building) && GravshipTank.Of(building) is { Room: >= 1f } tank && tank.Fuel == fuel) yield return (building, tank);
    }

    /// <summary>As much as was brought and goes in: what the tanks took meanwhile from somebody else stays over, and is put down.</summary>
    public override bool Do(DispatchVisit visit)
    {
        int left = Mathf.Min(count, visit.Goods.Where(g => g.thingDef == fuel).Sum(g => g.count)), poured = 0;
        foreach ((ThingWithComps at, GravshipTank tank) in Tanks().ToList())
        {
            int items = Mathf.Min(left - poured, Mathf.CeilToInt(tank.Room / tank.PerItem));
            if (items <= 0) continue;
            GravshipTank.Fill(at, Mathf.Min(tank.Room, items * tank.PerItem));
            poured += items;
        }
        return poured > 0 && visit.Use(fuel!, poured);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref fuel, "fuel");
        Scribe_Values.Look(ref count, "count");
    }
}
