using System;
using System.Collections.Generic;
using Phobos.Framework.Defs;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>One jet of hot exhaust pointing at the ground when it stands on its thrust (JT14): where, how wide, how hot.</summary>
public class ExhaustSpot
{
    /// <summary>Its middle from the vehicle's, cells: x to its right, z ahead of it, as it faces north.</summary>
    public Vector2 at;
    /// <summary>How far it reaches, cells: full heat in the middle, none at the edge.</summary>
    public float radius = 1.5f;
    /// <summary>How hot it is in the middle: 1 for a jet's own exhaust, less for the cool air of a lift fan.</summary>
    public float heat = 1f;
}

/// <summary>A floor that takes a jet's exhaust, or part of it, on the terrain's Def: another author's landing pad may say so in XML.</summary>
public class PhobosHeatProofFloorExtension : DefModExtension
{
    /// <summary>The share of the heat it takes away: 1 for one nothing happens to.</summary>
    public float share = 1f;
}

/// <summary>
/// The floors a jet's exhaust has worn on a map, 0 new to 1 broken up: only those it has stood over, each forgotten once the floor there is another one.
/// Nothing ticks. Safe to lose: worn floors are then new again.
/// </summary>
public sealed class MapComponent_PhobosWornFloors : MapComponent
{
    Dictionary<IntVec3, float> worn = new();
    Dictionary<IntVec3, TerrainDef> floors = new();

    public MapComponent_PhobosWornFloors(Map map) : base(map)
    {
    }

    /// <summary>How worn the floor of a cell is; 0 for one that has been laid afresh.</summary>
    public float Of(IntVec3 cell) => worn.TryGetValue(cell, out float share) && floors.TryGetValue(cell, out TerrainDef? floor) && floor == cell.GetTerrain(map) ? share : 0f;

    public void Set(IntVec3 cell, float share)
    {
        if (share <= 0f || share >= 1f)
        {
            worn.Remove(cell);
            floors.Remove(cell);
            return;
        }
        worn[cell] = share;
        floors[cell] = cell.GetTerrain(map);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            // A floor laid afresh since is not worth a line in the save.
            foreach (IntVec3 cell in new List<IntVec3>(worn.Keys)) if (Of(cell) <= 0f) Set(cell, 0f);
        }
        Scribe_Collections.Look(ref worn, "PhobosWornFloors_Share", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref floors, "PhobosWornFloors_Floor", LookMode.Value, LookMode.Def);
        worn ??= new Dictionary<IntVec3, float>();
        floors ??= new Dictionary<IntVec3, TerrainDef>();
    }
}

/// <summary>
/// What an aircraft standing on its own hot exhaust does to the floor beneath it as it lifts straight up or comes straight down (D'thorga Framework;
/// docs/development/vehicle-f35b.md, JT14). Bare ground takes it. Wood and carpet catch fire. Any other floor is worn each time and breaks up in the
/// end; a heat-proof floor takes none of it. Its Def says where the heat falls (<see cref="CompProperties_PhobosFlight.exhaust"/>); one that names none
/// costs nothing here. HotExhaustRule decides; this reads the ground and applies it. Called by <see cref="LandingSurface"/>, any faction's.
/// </summary>
public static class HotExhaust
{
    /// <summary>The most fires one landing lights: they spread by themselves (authored, for its cost).</summary>
    const int MostFires = 4;

    readonly struct Heated
    {
        public readonly IntVec3 Cell;
        public readonly ExhaustGround Ground;
        public readonly double Reaching;

        public Heated(IntVec3 cell, ExhaustGround ground, double reaching)
        {
            Cell = cell;
            Ground = ground;
            Reaching = reaching;
        }
    }

    static readonly List<Heated> cells = new();

    /// <summary>What the ground of a cell is to the heat.</summary>
    static ExhaustGround GroundOf(Map map, IntVec3 cell, TerrainDef terrain)
    {
        // Only a floor that was laid can be burnt or broken away; smoothed stone and soil are the ground itself.
        if (!map.terrainGrid.CanRemoveTopLayerAt(cell)) return ExhaustGround.Bare;
        return terrain.Flammable() ? ExhaustGround.Burns : ExhaustGround.Floor;
    }

    /// <summary>The cells its exhaust reaches with it standing here, each with what it is and the heat that gets through.</summary>
    static void Read(VehiclePawn vehicle, Map map, IntVec3 position, Rot4 rot)
    {
        cells.Clear();
        if (vehicle.GetComp<CompPhobosFlight>()?.Props.exhaust is not { Count: > 0 } spots) return;
        Vector3 centre = Ext_Vehicles.TrueCenter(position, new Rot8(rot), vehicle.VehicleDef.Size, 0f);
        foreach (ExhaustSpot spot in spots)
        {
            Vector3 middle = centre + new Vector3(spot.at.x, 0f, spot.at.y).RotatedBy(rot);
            int reach = Mathf.CeilToInt(spot.radius);
            IntVec3 from = middle.ToIntVec3();
            for (int dx = -reach; dx <= reach; dx++)
            {
                for (int dz = -reach; dz <= reach; dz++)
                {
                    IntVec3 cell = new(from.x + dx, 0, from.z + dz);
                    if (!cell.InBounds(map)) continue;
                    double heat = HotExhaustRule.HeatAt((cell.ToVector3Shifted() - middle).MagnitudeHorizontal(), spot.radius, spot.heat);
                    if (heat <= 0) continue;
                    TerrainDef terrain = cell.GetTerrain(map);
                    double reaching = HotExhaustRule.Reaching(heat, terrain.GetModExtension<PhobosHeatProofFloorExtension>()?.share ?? 0f);
                    ExhaustGround ground = GroundOf(map, cell, terrain);
                    if (reaching > 0 && ground != ExhaustGround.Bare) cells.Add(new Heated(cell, ground, reaching));
                }
            }
        }
    }

    /// <summary>It lifts straight up, or has come straight down. Rolling, its exhaust points along the ground and past it.</summary>
    internal static void OnEvent(VehiclePawn vehicle, bool rolling, string when)
    {
        if (rolling || vehicle.Map is not { } map) return;
        Read(vehicle, map, vehicle.Position, vehicle.Rotation);
        if (cells.Count == 0) return;
        PhobosLandingSurfaceRulesDef rules = PhobosRulesDef.Current<PhobosLandingSurfaceRulesDef>();
        MapComponent_PhobosWornFloors floors = map.GetComponent<MapComponent_PhobosWornFloors>();
        int lit = 0, broken = 0, wornCells = 0;
        float worst = 0f;
        foreach (Heated heated in cells)
        {
            if (HotExhaustRule.Lights(heated.Ground, heated.Reaching, rules.exhaustLightsAt))
            {
                if (lit < MostFires && FireUtility.TryStartFireIn(heated.Cell, map, rules.exhaustFireSize, vehicle)) lit++;
                continue;
            }
            float now = (float)HotExhaustRule.Worn(heated.Ground, floors.Of(heated.Cell), heated.Reaching, rules.exhaustWearPerEvent);
            if (now <= 0f) continue;
            wornCells++;
            worst = Mathf.Max(worst, now);
            if (now >= 1f)
            {
                broken++;
                map.terrainGrid.Notify_TerrainDestroyed(heated.Cell);
            }
            floors.Set(heated.Cell, now);
        }
        cells.Clear();
        Tell(vehicle, rules, lit, broken, worst);
        string variant = lit > 0 ? "lit" : broken > 0 ? "broke-up" : "worn";
        if ((lit > 0 || wornCells > 0) && Seen.Wants("aircraft.hot-exhaust", vehicle, variant))
        {
            Seen.Note("aircraft.hot-exhaust", vehicle, when, variant, new List<KeyValuePair<string, double>>
            {
                new("fires", lit), new("cells", wornCells), new("worst", worst), new("broken", broken),
            });
        }
    }

    static void Tell(VehiclePawn vehicle, PhobosLandingSurfaceRulesDef rules, int lit, int broken, float worst)
    {
        if (vehicle.Faction != Faction.OfPlayer) return;
        string? key = lit > 0 ? "PhobosExhaust_MsgLit" : broken > 0 ? "PhobosExhaust_MsgBroken" : worst >= rules.exhaustWarnAt ? "PhobosExhaust_MsgWorn" : null;
        if (key == null) return;
        Messages.Message(key.Translate(vehicle.LabelShort.Named("VEHICLE"), worst.ToStringPercent().Named("WORN")).Resolve(), vehicle,
            lit > 0 ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.CautionInput);
    }

    /// <summary>
    /// What its exhaust would do to the floor of a spot, coming straight down or going straight up there: said before it goes, never after. Null when
    /// nothing worth saying.
    /// </summary>
    public static string? WarningAt(VehiclePawn vehicle, Map map, IntVec3 position, Rot4 rot)
    {
        if (VehicleSystemsMod.Settings.showOnly || vehicle.GetComp<CompPhobosFlight>()?.Props.exhaust is not { Count: > 0 }) return null;
        Read(vehicle, map, position, rot);
        if (cells.Count == 0) return null;
        PhobosLandingSurfaceRulesDef rules = PhobosRulesDef.Current<PhobosLandingSurfaceRulesDef>();
        MapComponent_PhobosWornFloors floors = map.GetComponent<MapComponent_PhobosWornFloors>();
        bool lights = false;
        int left = int.MaxValue;
        foreach (Heated heated in cells)
        {
            lights |= HotExhaustRule.Lights(heated.Ground, heated.Reaching, rules.exhaustLightsAt);
            if (heated.Ground != ExhaustGround.Floor) continue;
            int more = HotExhaustRule.EventsLeft(floors.Of(heated.Cell), heated.Reaching, rules.exhaustWearPerEvent);
            if (more > 0) left = Math.Min(left, more);
        }
        cells.Clear();
        if (lights) return "PhobosExhaust_WarnLights".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
        return left == int.MaxValue ? null : "PhobosExhaust_WarnWears".Translate(vehicle.LabelShort.Named("VEHICLE"), left.Named("TIMES")).Resolve();
    }
}
