using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Marks an aircraft on our own flight that raiders may come in (Framework 0.157.0), put on its VehicleDef in XML: the least tech level a
/// faction needs to field it, and how often it is picked among others.
/// </summary>
public class PhobosRaiderAircraftExtension : DefModExtension
{
    public TechLevel minTechLevel = TechLevel.Industrial;
    public float weight = 1f;
}

/// <summary>
/// A raid that arrives by aircraft (D'thorga Framework 0.157.0; docs/development/vehicle-flight-over-the-map.md, slice 6's raider half; the
/// owner's answers of 19 Nov 2026): one of the game's own ways for raiders to arrive, as drop pods are, so raid points are unchanged. Each
/// aircraft of ours fit for the faction comes in over the edge with the raiders aboard, puts them down by one of three ways chosen by chance,
/// and leaves the way it came. Whoever does not fit walks in from that edge. Off with the player's setting.
/// <para>By air only from a town with aircraft in reach (Framework 0.801.0; FA46 in docs/development/faction-attacks.md, slice fa-s4): with raids'
/// means from their towns (<see cref="MotorPoolPicks.On"/>), a raid whose home town is known comes this way only when that town has a raider
/// aircraft at home within strike reach of the colony, and it brings those, no more. A raid with no home known is as before.</para>
/// </summary>
public class PawnsArrivalModeWorker_PhobosAirAssault : PawnsArrivalModeWorker
{
    /// <summary>The most aircraft one raid brings (authored, as VTOL Raids' own limit of three).</summary>
    const int MostAircraft = 3;

    public override bool CanUseWith(IncidentParms parms) =>
        VehicleSystemsMod.Settings.raidersArriveByAir && !VehicleSystemsMod.Settings.showOnly && base.CanUseWith(parms)
        && parms.faction is { def.humanlikeFaction: true } faction && RaiderFlight.AircraftFor(faction) != null
        && (RaiderFlight.PoolHome(parms) is not { } home || RaiderFlight.HomeAircraft(home, parms.target as Map).Count > 0);

    public override bool TryResolveRaidSpawnCenter(IncidentParms parms) =>
        new PawnsArrivalModeWorker_EdgeWalkIn { def = def }.TryResolveRaidSpawnCenter(parms);

    public override void Arrive(List<Pawn> pawns, IncidentParms parms)
    {
        Map map = (Map)parms.target;
        var left = pawns.ToList();
        // FA46: from a known home, only the aircraft it has at home in reach, each once.
        Settlement? home = RaiderFlight.PoolHome(parms);
        List<VehicleDef>? kept = home != null ? RaiderFlight.HomeAircraft(home, map) : null;
        int flown = 0;
        for (int i = 0; i < MostAircraft && left.Count > 0; i++)
        {
            VehicleDef? pick = kept == null ? null : i < kept.Count ? kept[i] : null;
            if (kept != null && pick == null) break;
            if (!RaiderFlight.Launch(parms, map, left, i, pick, home)) break;
            flown++;
        }
        if (home != null && Seen.Wants("world.motor-pool-sent", null, "air"))
            Seen.Note("world.motor-pool-sent", null, home.LabelCap + ": " + flown + " of " + kept!.Count + " aircraft in reach", "air",
                new[] { new KeyValuePair<string, double>("sent", flown) });
        // Whoever did not fit walks in from the edge the aircraft came over, as the game's own walk-in puts them.
        foreach (Pawn pawn in left)
        {
            GenSpawn.Spawn(pawn, CellFinder.RandomClosewalkCellNear(parms.spawnCenter, map, 8), map, parms.spawnRotation);
        }
    }
}

/// <summary>
/// The raider aircraft a town keeps in its motor pool (Framework 0.799.0; FA37, FA46 in docs/development/faction-attacks.md, slice fa-s4): as many as
/// the core's rule gives for its people, each of the kinds fit for its faction (<see cref="RaiderFlight.Fit"/>), picked by weight with the town's own
/// seed, once, when the pool is first made. None for a faction whose tech fits none.
/// </summary>
[StaticConstructorOnStartup]
public static class RaiderAircraftPools
{
    static RaiderAircraftPools()
    {
        Phobos.Framework.WorldMap.MotorPools.AircraftMade = Made;
        Phobos.Framework.WorldMap.MotorPools.AircraftKinds = Kinds;
    }

    /// <summary>The kinds fit for the town's faction today, with their weights (Framework 0.856.0).</summary>
    static IEnumerable<KeyValuePair<ThingDef, float>> Kinds(RimWorld.Planet.Settlement town)
    {
        if (town.Faction is not { def.humanlikeFaction: true } faction) yield break;
        foreach (VehicleDef def in RaiderFlight.Fit(faction))
            yield return new KeyValuePair<ThingDef, float>(def, def.GetModExtension<PhobosRaiderAircraftExtension>()!.weight);
    }

    static IEnumerable<ThingDef> Made(RimWorld.Planet.Settlement town, int count)
    {
        if (town.Faction is not { def.humanlikeFaction: true } faction || RaiderFlight.Fit(faction) is not { Count: > 0 } fit) yield break;
        for (int i = 0; i < count; i++)
        {
            Rand.PushState(Gen.HashCombineInt(town.ID, 31 + i));
            VehicleDef pick;
            try { pick = fit.RandomElementByWeight(d => d.GetModExtension<PhobosRaiderAircraftExtension>()!.weight); }
            finally { Rand.PopState(); }
            yield return pick;
        }
    }
}

/// <summary>The raiders' aircraft: which to send, how to crew and fill it, and where it puts its people down.</summary>
public static class RaiderFlight
{
    /// <summary>Our aircraft fit for this faction's raids (Framework 0.799.0, for the towns' pools), by tech and by being able to put people
    /// down; <paramref name="landing"/> for only those that can set down on a spot.</summary>
    public static List<VehicleDef> Fit(Faction faction, bool landing = false) =>
        DefDatabase<VehicleDef>.AllDefsListForReading
            .Where(d => d.GetModExtension<PhobosRaiderAircraftExtension>() is { } ext && faction.def.techLevel >= ext.minTechLevel
                && d.comps.FirstOrDefault(c => c is CompProperties_PhobosFlight) is CompProperties_PhobosFlight props
                && (props.canHover || !landing && d.GetModExtension<PhobosAirdropExtension>() is { onlyWithStockSetting: false }))
            .ToList();

    /// <summary>A raid's home town when its means come from its town's pool (FA46), else null: the old way, any fit aircraft.</summary>
    public static Settlement? PoolHome(IncidentParms parms) => MotorPoolPicks.On ? RaidHomes.For(parms) : null;

    /// <summary>
    /// The raider aircraft a town has at home that could reach the map's tile and come back (Framework 0.801.0; FA46): of the kinds fit for its
    /// faction, each counted as many times as it has, within half a full tank's flight (<see cref="StrikeReachOf"/>). Empty with no map.
    /// </summary>
    public static List<VehicleDef> HomeAircraft(Settlement town, Map? map)
    {
        var found = new List<VehicleDef>();
        if (map == null || town.Faction is not { } faction) return found;
        List<VehicleDef> fit = Fit(faction);
        if (fit.Count == 0) return found;
        double tiles = WorldPlaces.TilesApart(town.Tile, map.Tile);
        foreach (ThingDef def in MotorPools.AtHome(town))
        {
            if (def is VehicleDef aircraft && fit.Contains(aircraft) && MotorPoolRule.InReach(tiles, StrikeReachOf(aircraft, faction))) found.Add(aircraft);
        }
        return found;
    }

    /// <summary>Each kind's strike reach, measured once (derived, never saved).</summary>
    static readonly Dictionary<VehicleDef, double> strikeReach = new();

    /// <summary>
    /// How far, in tiles, a raider aircraft of this kind may come from (Framework 0.801.0; FA46): half its full tank's flight by Vehicle Framework's own
    /// launch figures (<see cref="ReachRule.FlightTiles"/>), so it can go home, and within half its fixed launch limit if it has one
    /// (<see cref="MotorPoolRule.StrikeReach"/>). Measured once a kind on a vehicle made for the purpose and thrown away. One that burns nothing it can
    /// measure reaches anywhere its limit allows.
    /// </summary>
    public static double StrikeReachOf(VehicleDef def, Faction faction)
    {
        if (strikeReach.TryGetValue(def, out double reach)) return reach;
        reach = double.PositiveInfinity;
        VehiclePawn? vehicle = null;
        try
        {
            vehicle = VehicleSpawner.GenerateVehicle(def, faction);
            if (vehicle?.CompVehicleLauncher is { } launcher)
            {
                double full = vehicle.CompFueledTravel is { } fuel
                    ? WorldRange.Tiles(vehicle, ReachRule.FlightTiles(fuel.FuelCapacity, launcher.FlightSpeed, fuel.ConsumptionRatePerTickRaw,
                        launcher.FuelConsumptionWorldMultiplier), fuel.FuelCapacity)
                    : 0;
                int limit = launcher.FixedMaxDistance;
                reach = MotorPoolRule.StrikeReach(full > 0 ? full : double.PositiveInfinity, limit > 0 && limit < int.MaxValue ? limit : 0);
            }
        }
        finally
        {
            if (vehicle is { Destroyed: false }) vehicle.Destroy();
        }
        strikeReach[def] = reach;
        return reach;
    }

    /// <summary>Degrees between the bearings of a raid's aircraft, so they come in side by side (authored).</summary>
    const float SpreadDegrees = 12f;

    /// <summary>Candidate spots looked at for a landing (authored: enough to find open ground on a crowded map, once a raid).</summary>
    const int Candidates = 400;

    /// <summary>A raiders' aircraft for this faction, by weight, or null where none of ours suits it. An aeroplane that cannot drop is never
    /// one (Framework 0.316.0; docs/development/vehicle-c27j.md): it could neither land on a raid's spot nor hover for ropes.</summary>
    /// <param name="landing">Only one that can set down on a spot (Framework 0.454.0).</param>
    public static VehicleDef? AircraftFor(Faction faction, bool landing = false)
    {
        List<VehicleDef> fit = Fit(faction, landing);
        return fit.Count == 0 ? null : fit.RandomElementByWeight(d => d.GetModExtension<PhobosRaiderAircraftExtension>()!.weight);
    }

    /// <summary>
    /// Makes one aircraft for the raid, crews it with two of the faction's people, seats as many of <paramref name="left"/> as fit (taking
    /// them out of it), and brings it in over the edge, flying. False when it could not, with nobody taken. <paramref name="pick"/> is a kind its
    /// <paramref name="home"/> town has at home (FA46), which it remembers, so losing it counts against that town; without one, any fit kind.
    /// </summary>
    public static bool Launch(IncidentParms parms, Map map, List<Pawn> left, int index, VehicleDef? pick = null, Settlement? home = null)
    {
        Faction faction = parms.faction;
        if ((pick ?? AircraftFor(faction)) is not { } def) return false;
        VehiclePawn vehicle = VehicleSpawner.GenerateVehicle(def, faction);
        if (vehicle?.GetComp<CompPhobosFlight>() is not { } flight)
        {
            vehicle?.Destroy();
            return false;
        }
        FuelAndCrew(vehicle, faction, map);
        var seated = new List<Pawn>();
        foreach (Pawn pawn in left)
        {
            // Fault-read R2 and R4 (Framework 0.163.0): people only, awake; animals would go to the hold and never come out.
            if (pawn.RaceProps.Humanlike && !pawn.Downed && vehicle.TryAddPawn(pawn)) seated.Add(pawn);
        }
        if (seated.Count == 0 || !vehicle.HasEnoughOperators)
        {
            Unseat(vehicle, seated);
            vehicle.Destroy();
            return false;
        }
        Vector3 middle = map.Center.ToVector3Shifted();
        double bearing = FlightPathRule.HeadingTo(parms.spawnCenter.x + 0.5f - middle.x, parms.spawnCenter.z + 0.5f - middle.z, 0)
            + (index == 0 ? 0 : (index % 2 == 1 ? 1 : -1) * SpreadDegrees * ((index + 1) / 2));
        if (!FlightArrival.EnterAt(vehicle, map, bearing))
        {
            Unseat(vehicle, seated);
            if (!vehicle.Destroyed) vehicle.Destroy();
            return false;
        }
        left.RemoveAll(seated.Contains);
        // Framework 0.288.0 (docs/development/airdrop.md; the owner's card of 25 Nov 2026): an aircraft that can drop brings some raids in
        // by parachute, with a packed parachute for each of its raiders. An aeroplane always does (Framework 0.316.0; vehicle-c27j.md): it cannot
        // hover for ropes, and a raid's landing spot is a footprint, not the strip it would need.
        bool chutes = vehicle.def.GetModExtension<PhobosAirdropExtension>() is { onlyWithStockSetting: false } drops
            && (FlightRules.NeverHovers(vehicle) || Rand.Chance((float)RaidLandingRule.ParachuteShare));
        if (chutes)
        {
            if (FlightRules.NeverHovers(vehicle)) Seen.Note("aircraft.aeroplane-raid", vehicle);
            Thing packed = ThingMaker.MakeThing(AirdropDefOf.Phobos_PersonnelParachute);
            packed.stackCount = seated.Count + vehicle.def.GetModExtension<PhobosAirdropExtension>()!.raiderSpareChutes;
            vehicle.inventory.innerContainer.TryAdd(packed);
        }
        flight.BeginRaid(chutes ? RaidLanding.Parachute : RaidLandingRule.Choose(Rand.Value), pick != null ? home : null);
        return true;
    }

    /// <summary>Fills a faction's aircraft with fuel and its flight crew: the faction's own people, not part of any raid, who leave with it
    /// (Framework 0.306.0: shared by raids and allies' supply drops).</summary>
    public static void FuelAndCrew(VehiclePawn vehicle, Faction faction, Map map)
    {
        if (vehicle.CompFueledTravel is { } fuel) fuel.Refuel(fuel.FuelCapacity);
        PawnKindDef crewKind = faction.def.basicMemberKind ?? PawnKindDefOf.Villager;
        foreach (VehicleRoleHandler handler in vehicle.handlers.Where(h => (h.role.HandlingTypes & HandlingType.Movement) != 0))
        {
            while (handler.AreSlotsAvailable)
            {
                Pawn crew = PawnGenerator.GeneratePawn(new PawnGenerationRequest(crewKind, faction, PawnGenerationContext.NonPlayer, map.Tile,
                    forceGenerateNewPawn: true, mustBeCapableOfViolence: false));
                if (!vehicle.TryAddPawn(crew, handler)) break;
            }
        }
    }

    static void Unseat(VehiclePawn vehicle, List<Pawn> seated)
    {
        foreach (Pawn pawn in vehicle.AllPawnsAboard.ToList())
        {
            vehicle.RemovePawn(pawn);
            if (!seated.Contains(pawn) && !pawn.Destroyed) pawn.Destroy();
        }
    }

    /// <summary>Open ground for ropes (fault-read H3): at least eight standable, unroofed cells within four of the hover point (authored), so
    /// its people come down outside, not on a roof or into a room.</summary>
    static bool OpenAround(Map map, IntVec3 c)
    {
        int open = 0;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(c, 4f, useCenter: true))
        {
            if (cell.InBounds(map) && cell.Standable(map) && !cell.Roofed(map) && ++open >= 8) return true;
        }
        return false;
    }

    /// <summary>The middle of the colony: its buildings' mean position, else its people's, else the map's middle.</summary>
    public static IntVec3 ColonyMiddle(Map map)
    {
        List<Building> buildings = map.listerBuildings.allBuildingsColonist;
        IEnumerable<IntVec3> cells = buildings.Count > 0 ? buildings.Select(b => b.Position) : map.mapPawns.FreeColonistsSpawned.Select(p => p.Position);
        int n = 0;
        float sx = 0f, sz = 0f;
        foreach (IntVec3 c in cells)
        {
            sx += c.x;
            sz += c.z;
            n++;
        }
        return n == 0 ? map.Center : new IntVec3(Mathf.RoundToInt(sx / n), 0, Mathf.RoundToInt(sz / n));
    }

    /// <summary>The colony's turrets and how far each reaches, cells (a turret whose weapon cannot be read is given 25, authored).</summary>
    static List<(IntVec3 At, float Reach)> Turrets(Map map)
    {
        var found = new List<(IntVec3, float)>();
        foreach (Building building in map.listerBuildings.allBuildingsColonist)
        {
            if (building is not Building_Turret turret) continue;
            float reach = 25f;
            try
            {
                if (turret.AttackVerb?.verbProps is { } props && props.range > 0f) reach = props.range;
            }
            catch (Exception)
            {
                // A turret of another mod that cannot say: the default stands.
            }
            found.Add((turret.Position, reach));
        }
        return found;
    }

    /// <summary>
    /// The best spot for this way of putting people down (RaidLandingRule): a landing spot the aircraft's footprint takes, facing the colony,
    /// or, for the ropes, a point over open ground. Raiders know the ground, so unseen ground is no bar. False when none was found.
    /// </summary>
    public static bool FindZone(VehiclePawn vehicle, RaidLanding mode, out IntVec3 cell, out Rot4 rot, List<IntVec3>? taken = null)
    {
        float spacing = SpotSpacing(vehicle);
        cell = IntVec3.Invalid;
        rot = Rot4.North;
        Map map = vehicle.Map;
        IntVec3 middle = ColonyMiddle(map);
        List<(IntVec3 At, float Reach)> turrets = Turrets(map);
        double best = double.PositiveInfinity;
        for (int i = 0; i < Candidates; i++)
        {
            Vector2 offset = Rand.InsideUnitCircle * (float)RaidLandingRule.FarthestCells;
            var c = new IntVec3(middle.x + Mathf.RoundToInt(offset.x), 0, middle.z + Mathf.RoundToInt(offset.y));
            if (!c.InBounds(map)) continue;
            // Framework 0.174.0: never on top of a spot another aircraft of the raid holds.
            if (taken != null && taken.Any(s => s.InHorDistOf(c, spacing))) continue;
            bool covered = turrets.Any(t => t.At.InHorDistOf(c, t.Reach + (float)RaidLandingRule.TurretMarginCells));
            double score = RaidLandingRule.Score(mode, (c - middle).LengthHorizontal, covered);
            if (score >= best) continue;
            Rot4 facing = Rot4.FromAngleFlat((middle - c).AngleFlat);
            bool fits = mode is RaidLanding.RopeClose or RaidLanding.Parachute
                ? OpenAround(map, c)
                : FlightRules.SpotRefusal(vehicle, c, facing, forced: false, knowsGround: true) == null;
            if (!fits) continue;
            best = score;
            cell = c;
            rot = facing;
        }
        return cell.IsValid;
    }

    /// <summary>
    /// The spots the other raiders' aircraft on this map hold (Framework 0.174.0; the audit of 19 Nov 2026, finding 6: every aircraft of a
    /// raid made for the same best spot and fell back on retries). Read once as an aircraft plans its approach: a raid's few aircraft.
    /// </summary>
    public static List<IntVec3> SpotsTaken(VehiclePawn vehicle)
    {
        var spots = new List<IntVec3>();
        Map? map = vehicle.Map;
        if (map == null) return spots;
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
        {
            if (pawn == vehicle || pawn is not VehiclePawn other || other.GetComp<CompPhobosFlight>() is not { IsRaider: true } flight) continue;
            IntVec3 spot = flight.RaidSpot;
            if (spot.IsValid) spots.Add(spot);
        }
        return spots;
    }

    /// <summary>How far apart two raiders' spots stay, cells: two of this aircraft's longest sides and a margin (authored), so footprints and
    /// their rotor wash never overlap.</summary>
    static float SpotSpacing(VehiclePawn vehicle)
    {
        IntVec2 size = vehicle.VehicleDef.Size;
        return 2f * Mathf.Max(size.x, size.z) + SpotMarginCells;
    }

    const float SpotMarginCells = 4f;
}

/// <summary>Where a raiders' aircraft is in its raid.</summary>
public enum RaiderStage
{
    Inbound,
    Unloading,
    Leaving,
    /// <summary>On the ground until whoever it brought comes back (Framework 0.454.0).</summary>
    Waiting,
}

/// <summary>A raiders' aircraft's plan (Framework 0.157.0), saved on its flight comp.</summary>
public class RaiderPlan : IExposable
{
    public RaidLanding mode;
    public RaiderStage stage;
    public int tries;
    public float exitX, exitZ;
    /// <summary>It brings somebody to work, not a raid (Framework 0.454.0): where.</summary>
    public bool visit;
    public IntVec3 near = IntVec3.Invalid;
    /// <summary>The town it came from, by its world-object ID, when it is one its town keeps (Framework 0.801.0; FA46): -1 for any other.</summary>
    public int home = -1;
    /// <summary>It is being delivered to whoever bought it: its order's number in <see cref="GameComponent_PhobosAircraftSales"/>, or 0 for any other.</summary>
    public int order;

    public void ExposeData()
    {
        Scribe_Values.Look(ref mode, "mode");
        Scribe_Values.Look(ref stage, "stage");
        Scribe_Values.Look(ref tries, "tries");
        Scribe_Values.Look(ref exitX, "exitX");
        Scribe_Values.Look(ref exitZ, "exitZ");
        Scribe_Values.Look(ref visit, "visit");
        Scribe_Values.Look(ref near, "near", IntVec3.Invalid);
        Scribe_Values.Look(ref home, "PhobosRaiderHome", -1);
        Scribe_Values.Look(ref order, "PhobosDeliveryOrder", 0);
    }
}
