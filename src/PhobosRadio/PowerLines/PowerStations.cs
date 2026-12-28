using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Seen = Phobos.Radio.Seen;

namespace Phobos.Framework.PowerLines;

/// <summary>
/// Where places that only make power may stand, and what each makes there (Framework 0.457.0; docs/development/remote-power.md, RP11). The ground is the base game's own: rivers, hills, rain. Where a tile has
/// one of the features a Def lists (Odyssey's, or another mod's), it is better ground. Every refusal says why.
/// </summary>
public static class PowerStations
{
    const int LookForHeatTiles = 12;

    static List<WorldObjectDef>? kinds;

    public static List<WorldObjectDef> Kinds => kinds ??= DefDatabase<WorldObjectDef>.AllDefsListForReading
        .Where(static def => def.worldObjectClass != null && typeof(WorldObject_PhobosPowerStation).IsAssignableFrom(def.worldObjectClass) && def.HasModExtension<PhobosPowerStationExtension>())
        .OrderBy(static def => def.GetModExtension<PhobosPowerStationExtension>().order).ToList();

    /// <summary>Whether a caravan is offered to found one at all.</summary>
    public static bool Offered => Kinds.Exists(static def => def.GetModExtension<PhobosPowerStationExtension>().research is not { IsFinished: false });

    // ---- The ground ----

    static readonly Dictionary<(PowerStationKind Kind, PlanetTile Tile), (string? Refusal, float Share)> grounds = new();
    static World? groundsOf;

    /// <summary>Why such a place cannot stand on a tile, or null, and what the ground lets it make of its best. The land does not change: it is kept for as long as the planet is.</summary>
    public static (string? Refusal, float Share) Ground(PhobosPowerStationExtension kind, PlanetTile tile)
    {
        if (groundsOf != Find.World)
        {
            grounds.Clear();
            groundsOf = Find.World;
        }
        if (!grounds.TryGetValue((kind.kind, tile), out (string?, float) known)) grounds[(kind.kind, tile)] = known = LookAt(kind, tile);
        return known;
    }

    static (string?, float) LookAt(PhobosPowerStationExtension kind, PlanetTile tile)
    {
        if (!WorldPlaces.OnSurface(tile) || Find.WorldGrid[tile] is not SurfaceTile { WaterCovered: false } land || land.hilliness == Hilliness.Impassable)
            return ("PhobosPowerStation_NoLand".Translate().Resolve(), 0f);
        (float share, string? good) = kind.BetterAt(land);
        bool hills = land.hilliness is Hilliness.SmallHills or Hilliness.LargeHills or Hilliness.Mountainous;
        switch (kind.kind)
        {
            case PowerStationKind.Dam:
                float river = land.Rivers is { Count: > 0 } rivers ? rivers.Max(link => kind.rivers.FirstOrDefault(one => one.river == link.river.defName)?.share ?? 0.5f) : 0f;
                if (river <= 0f) return ("PhobosPowerStation_NoRiver".Translate().Resolve(), 0f);
                return hills || good != null ? (null, river * share) : ("PhobosPowerStation_NoValley".Translate().Resolve(), 0f);
            case PowerStationKind.Wind:
                if (good != null) return (null, share);
                if (!hills) return ("PhobosPowerStation_NoRidge".Translate().Resolve(), 0f);
                return Beside(tile).Any(static next => Find.WorldGrid[next] is { } beside && (beside.WaterCovered || beside.hilliness == Hilliness.Flat))
                    ? (null, land.hilliness == Hilliness.SmallHills ? 0.75f : 1f) : ("PhobosPowerStation_NoOpenLand".Translate().Resolve(), 0f);
            case PowerStationKind.Heat:
                return Hot(kind, tile, land) ? (null, share) : (NoHeat(kind, tile), 0f);
            default:
                if (good != null) return (null, share);
                return land.hilliness != Hilliness.Flat ? ("PhobosPowerStation_NotFlat".Translate().Resolve(), 0f) : (null, share);
        }
    }

    static List<PlanetTile> Beside(PlanetTile tile)
    {
        var beside = new List<PlanetTile>();
        Find.WorldGrid.GetTileNeighbors(tile, beside);
        return beside;
    }

    static bool Hot(PhobosPowerStationExtension kind, PlanetTile tile, Tile land) => kind.BetterAt(land).Label != null || PowerStationRule.Hot(tile.tileId, Find.World.info.Seed, kind.oneTileIn);

    /// <summary>The refusal, with the nearest place that has heat where one is near enough to know of.</summary>
    static string NoHeat(PhobosPowerStationExtension kind, PlanetTile from)
    {
        var seen = new HashSet<PlanetTile> { from };
        var ring = new List<PlanetTile> { from };
        for (int tiles = 1; tiles <= LookForHeatTiles; tiles++)
        {
            ring = ring.SelectMany(Beside).Where(seen.Add).ToList();
            foreach (PlanetTile tile in ring)
                if (Find.WorldGrid[tile] is { WaterCovered: false, hilliness: not Hilliness.Impassable } land && Hot(kind, tile, land))
                    return "PhobosPowerStation_HeatAt".Translate(tiles.Named("TILES"), Find.WorldGrid.GetDirection8WayFromTo(from, tile).LabelShort().Named("SIDE")).Resolve();
        }
        return "PhobosPowerStation_NoHeat".Translate(LookForHeatTiles.Named("TILES")).Resolve();
    }

    // ---- What it makes ----

    static double Rain(PlanetTile tile) => Find.WorldGrid[tile]?.rainfall ?? 0f;

    /// <summary>The share of the ground's best that a moment allows: the season, the sun, the wind.</summary>
    static double Moment(PhobosPowerStationExtension kind, PlanetTile tile, int ticksAbs) => kind.kind switch
    {
        PowerStationKind.Dam => PowerStationRule.Dam(Rain(tile), GenTemperature.GetTemperatureFromSeasonAtTile(ticksAbs, tile)),
        PowerStationKind.Wind => PowerStationRule.Wind(tile.tileId, ticksAbs / (double)GenDate.TicksPerHour),
        PowerStationKind.Sun => PowerStationRule.Solar(GenCelestial.CelestialSunGlow(tile, ticksAbs), Rain(tile)),
        _ => 1,
    };

    /// <summary>What a finished and sound one makes at a moment, in watts.</summary>
    public static float Makes(PhobosPowerStationExtension kind, PlanetTile tile, int ticksAbs) => kind.fullWatts * Ground(kind, tile).Share * (float)Moment(kind, tile, ticksAbs);

    /// <summary>The most one makes there, at its best hour.</summary>
    public static float Most(PhobosPowerStationExtension kind, PlanetTile tile) => kind.fullWatts * Ground(kind, tile).Share * (float)(kind.kind switch
    {
        PowerStationKind.Dam => PowerStationRule.Dam(Rain(tile), 20),
        PowerStationKind.Sun => PowerStationRule.Solar(1, Rain(tile)),
        _ => 1,
    });

    /// <summary>What one makes there over a year, on average: some hours of some days all round it.</summary>
    public static float Average(PhobosPowerStationExtension kind, PlanetTile tile)
    {
        const int Looks = 240;
        double sum = 0;
        // An odd number of hours between looks, so that they fall at every hour of the day.
        for (int i = 0; i < Looks; i++) sum += Moment(kind, tile, GenTicks.TicksAbs + i * 7 * GenDate.TicksPerHour);
        return kind.fullWatts * Ground(kind, tile).Share * (float)(sum / Looks);
    }

    /// <summary>What decides how much it makes now, in words.</summary>
    public static string WhyNow(PhobosPowerStationExtension kind, PlanetTile tile)
    {
        double moment = Moment(kind, tile, GenTicks.TicksAbs);
        return (kind.kind switch
        {
            PowerStationKind.Dam => GenTemperature.GetTemperatureFromSeasonAtTile(GenTicks.TicksAbs, tile) < -1f ? "PhobosPowerStation_DamFrost" : "PhobosPowerStation_DamNow",
            PowerStationKind.Wind => moment < 0.1 ? "PhobosPowerStation_WindCalm" : moment < 0.5 ? "PhobosPowerStation_WindFair" : "PhobosPowerStation_WindStrong",
            PowerStationKind.Sun => moment <= 0.01 ? "PhobosPowerStation_SunNight" : "PhobosPowerStation_SunNow",
            _ => "PhobosPowerStation_HeatNow",
        }).Translate().Resolve();
    }

    // ---- Founding ----

    public static string? FoundRefusal(Caravan caravan, WorldObjectDef def)
    {
        var kind = def.GetModExtension<PhobosPowerStationExtension>();
        if (kind.research is { IsFinished: false } research) return "PhobosPowerStation_Research".Translate(research.LabelCap.Named("PROJECT")).Resolve();
        if (!CaravanTravel.Halted(caravan)) return "PhobosPowerStation_Moving".Translate().Resolve();
        if (Find.WorldObjects.ObjectsAt(caravan.Tile).Any(static here => here is not Caravan)) return "PhobosPowerStation_Taken".Translate().Resolve();
        if (Ground(kind, caravan.Tile).Refusal is { } ground) return ground;
        return SiteBuild.CanPay(caravan, kind.stages[0]) ? null : "PhobosPowerStation_Short".Translate(kind.stages[0].CostText.Named("COST")).Resolve();
    }

    public static void Found(Caravan caravan, WorldObjectDef def)
    {
        if (FoundRefusal(caravan, def) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        SiteBuild.PayFirst(caravan, def.GetModExtension<PhobosPowerStationExtension>().stages[0]);
        WorldObject_PhobosPowerStation station = WorldObject_PhobosPowerStation.Found(def, caravan.Tile);
        Messages.Message("PhobosPowerStation_Founded".Translate(caravan.LabelCap.Named("CARAVAN"), station.Label.Named("SITE")), station, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("framework.power-station", null, station.Kind.kind + ".founded")) Seen.Note("framework.power-station", null, station.LabelCap, station.Kind.kind + ".founded");
    }

    /// <summary>For trying it: one of a kind, finished, on the nearest ground to a tile that suits it, with no line. Null where there is none near.</summary>
    internal static WorldObject_PhobosPowerStation? DevFound(WorldObjectDef def, PlanetTile near)
    {
        var kind = def.GetModExtension<PhobosPowerStationExtension>();
        var seen = new HashSet<PlanetTile> { near };
        var ring = new List<PlanetTile> { near };
        for (int tiles = 1; tiles <= 25; tiles++)
        {
            ring = ring.SelectMany(Beside).Where(seen.Add).ToList();
            foreach (PlanetTile tile in ring)
            {
                if (Ground(kind, tile).Refusal != null || Find.WorldObjects.AnyWorldObjectAt(tile)) continue;
                WorldObject_PhobosPowerStation station = WorldObject_PhobosPowerStation.Found(def, tile);
                while (!station.Build.Finished) station.FinishStage(quietly: true);
                return station;
            }
        }
        return null;
    }
}
