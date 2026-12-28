using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Emitters;
using Phobos.Framework.Kit;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Skies;

/// <summary>
/// A faction's radar station on the world map, once the player knows of it (Framework 0.458.0): the game's own guarded outpost with a radar beside it. What counts is the radar: destroyed, the station is
/// gone for good; left standing, the place is there again after the fight.
/// </summary>
public sealed class WorldObject_PhobosWatchStation : Site
{
    public int stationId;

    public SkyStation? Station => WorldComponent_PhobosSkies.Current?.StationOf(stationId);

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        if (Station is not { } station) return text;
        string line = (station.Stands ? "PhobosSky_StationInspect" : "PhobosSky_StationInspectDown").Translate(station.faction.Name.Named("FACTION"),
            WorldPlaces.DistanceText(station.def.warnsTiles).Named("DISTANCE")).Resolve();
        // Framework 0.939.0: how the colony came to know of it, where the knowledge kit holds it (an aircraft that listened, JS11).
        if (GameComponent_PhobosKnowledge.Current is { } known)
            foreach (PhobosKnownFact fact in known.About(Known.Of(this)))
                if (Known.FactionOf(fact) is { IsPlayer: true } && PhobosWayOfLearningDef.Named(fact.way) is { } way)
                    line += "\n" + "PhobosSky_KnownBy".Translate(way.LabelCap.Named("WAY"), (Find.TickManager.TicksGame - fact.learned).ToStringTicksToPeriod().Named("AGO"),
                        fact.sure.ToStringPercent().Named("SURE")).Resolve();
        return text.NullOrEmpty() ? line : text + "\n" + line;
    }

    public override void DrawExtraSelectionOverlays()
    {
        base.DrawExtraSelectionOverlays();
        if (Station is { Stands: true } station) KitGlobe.TileRing(Tile, UnityEngine.Mathf.RoundToInt(station.def.warnsTiles));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref stationId, "PhobosSky_Station");
    }
}

/// <summary>On the building that is a radar station's radar (Framework 0.458.0): destroyed, the station is gone.</summary>
public class CompProperties_PhobosWatchRadar : CompProperties
{
    /// <summary>Its peak power and its antenna's gain (Framework 0.944.0), for who listens for it: authored, as D'thorga Signals and Society's long-range warning radar.</summary>
    public float peakPowerWatts = 1000000f;
    public float antennaGainDbi = 38f;

    public CompProperties_PhobosWatchRadar() => compClass = typeof(CompPhobosWatchRadar);
}

/// <summary>
/// The radar that makes a place a station: without it, it is only an outpost. It looks out as long as it stands, by the station's own power, so it sends all that
/// time (Framework 0.944.0): an anti-radar missile homes on it, and a direction-finding set hears it. It works on the frequency its kind of station names.
/// </summary>
public sealed class CompPhobosWatchRadar : ThingComp, IPhobosSendingBuilding
{
    IReadOnlyList<FloatRange>? mhz;

    CompProperties_PhobosWatchRadar Props => (CompProperties_PhobosWatchRadar)props;

    Emitter IPhobosSendingBuilding.AsEmitter()
    {
        if (mhz == null && (parent.Map.Parent as WorldObject_PhobosWatchStation)?.Station?.def.radarMegahertz is { } megahertz) mhz = new[] { new FloatRange(megahertz, megahertz) };
        return new Emitter(parent.TrueCenter(), PlanetTile.Invalid, 0.0, parent.Faction, parent, EmitterUse.Radar, 0f, Props.peakPowerWatts, mhz, Props.antennaGainDbi, true);
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        SendingBuildings.Join(parent, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        SendingBuildings.Leave(this, map);
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        // Vanish is the map going away round it.
        if (mode != DestroyMode.Vanish && previousMap?.Parent is WorldObject_PhobosWatchStation { Station: { } station }) WorldComponent_PhobosSkies.Current?.Down(station);
    }
}

/// <summary>Puts the radar on open, firm ground as near to the outpost as there is room.</summary>
public class GenStep_PhobosWatchRadar : GenStep
{
    /// <summary>How far from the outpost's middle it may stand, cells (authored; the game's own table of cells ends at 56).</summary>
    const float ReachCells = 50f;

    public ThingDef radar = null!;

    public override int SeedPart => 730214551;

    public override void Generate(Map map, GenStepParams parms)
    {
        IntVec3 near = MapGenerator.TryGetVar("UsedRects", out List<CellRect> used) && used.Count > 0 ? used[used.Count - 1].CenterCell : map.Center;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(near, ReachCells, useCenter: true))
        {
            CellRect rect = GenAdj.OccupiedRect(cell, Rot4.South, radar.size);
            if (!rect.InBounds(map) || !rect.ExpandedBy(1).ClipInsideMap(map).All(c => Open(c, map))) continue;
            Place(cell, map);
            return;
        }
        // A map with no such room: in the middle of whatever is there.
        Place(near, map);
    }

    static bool Open(IntVec3 cell, Map map) =>
        cell.GetEdifice(map) == null && !cell.Roofed(map) && cell.Standable(map) && cell.SupportsStructureType(map, TerrainAffordanceDefOf.Medium) && cell.GetFirstPawn(map) == null;

    void Place(IntVec3 cell, Map map)
    {
        Thing thing = ThingMaker.MakeThing(radar, GenStuff.DefaultStuffFor(radar));
        if (map.ParentFaction is { IsPlayer: false } faction) thing.SetFaction(faction);
        GenSpawn.Spawn(thing, cell, map, Rot4.South, WipeMode.FullRefund);
        if (Seen.Wants("sky.station-map", thing)) Seen.Note("sky.station-map", thing, map.Parent.Label);
    }
}

/// <summary>On every sort of town, added as the game starts (Framework 0.458.0): what the player knows of its missiles.</summary>
public class WorldObjectCompProperties_PhobosSkies : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosSkies() => compClass = typeof(WorldObjectComp_PhobosSkies);
}

/// <summary>Says what the player knows of a town's missiles, and shows how far they reach. It saves nothing and does nothing each tick.</summary>
public sealed class WorldObjectComp_PhobosSkies : WorldObjectComp
{
    PhobosSkySiteDef? Known => WorldComponent_PhobosSkies.InUse && parent is Settlement { Faction: { IsPlayer: false } } town && WorldComponent_PhobosSkies.Current?.Knows(town) == true ? SkyTowns.Of(town) : null;

    public override string CompInspectStringExtra() =>
        Known is { } def ? "PhobosSky_TownInspect".Translate(def.LabelCap.Named("SITE"), WorldPlaces.DistanceText(def.missileTiles).Named("DISTANCE")).Resolve() : "";

    public override void PostDrawExtraSelectionOverlays()
    {
        if (Known is { } def) KitGlobe.TileRing(parent.Tile, UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(def.missileTiles)));
    }
}

/// <summary>Puts that text on every sort of town there is. Once, at start-up.</summary>
[StaticConstructorOnStartup]
public static class SkiesStartup
{
    static SkiesStartup()
    {
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
            if (def.worldObjectClass != null && typeof(Settlement).IsAssignableFrom(def.worldObjectClass) && !def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosSkies))
                def.comps.Add(new WorldObjectCompProperties_PhobosSkies());
    }
}
