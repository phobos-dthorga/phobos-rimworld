using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The ground an aircraft slides over after an emergency landing (Framework 0.923.0; docs/development/aircraft-attack-runs.md, AR37), looked at row
/// by row as its front reaches it: what the ground does to it, and what stands in the way. The picture drawn while it comes down, the choice of where
/// to put down and the slide itself all read this one look, so they agree. Each cell is met once.
/// </summary>
sealed class SlideGround
{
    // What the ground does to it, against its own brakes on a strip (authored): earth drags a little more, sand and mud a good deal, shallow water
    // most; ice hardly at all.
    const double FloorDrags = 0.8, SoilDrags = 1.2, SoftDrags = 1.8, WaterDrags = 2.5, IceDrags = 0.5, EdgeStops = 1e6;
    /// <summary>The share of a tree's hit points it takes to break one off (authored: a trunk snaps long before it is chopped through).</summary>
    const double TreeStands = 0.25;
    /// <summary>What a cell of thin roof takes to come down, hit points (authored).</summary>
    const double RoofStands = 5;
    /// <summary>What never gives: a mountain's roof, another vehicle.</summary>
    const double NeverGives = 1e9;

    readonly Map map;
    readonly VehiclePawn who;
    readonly FlightPose down;
    readonly double half, halfWide;
    readonly VehiclePositionManager claims;
    readonly HashSet<IntVec3> seen = new();

    /// <summary>The cells its front met at the last look, and what stands on them.</summary>
    public readonly List<IntVec3> Row = new();
    public readonly List<Thing> Standing = new();
    /// <summary>The other vehicle among them, if any.</summary>
    public VehiclePawn? Other;
    /// <summary>What it has broken through so far.</summary>
    public readonly HashSet<Thing> Broken = new();

    /// <param name="down">Where it touches down, pointing the way it slides.</param>
    public SlideGround(VehiclePawn who, FlightPose down)
    {
        this.who = who;
        this.down = down;
        map = who.Map;
        IntVec2 size = who.VehicleDef.Size;
        half = Math.Max(size.x, size.z) / 2.0;
        halfWide = Math.Min(size.x, size.z) / 2.0;
        claims = map.GetDetachedMapComponent<VehiclePositionManager>();
    }

    /// <summary>What it meets as it slides from so many cells on to one further: at 0 everything beneath it too. Asked in order, from 0.</summary>
    public SlideCell Look(int step)
    {
        GaveWay();    // it slid on, so what stood in the last row broke
        Row.Clear();
        Other = null;
        double drag = 0, stands = 0;
        int cells = 0, off = 0, swallows = 0;
        double rad = down.Heading * Math.PI / 180, sin = Math.Sin(rad), cos = Math.Cos(rad);
        for (double ahead = step == 0 ? -half + 0.25 : half + step + 0.25; ahead < half + step + 1; ahead += 0.5)
        {
            for (double aside = -halfWide + 0.25; aside < halfWide; aside += 0.5)
            {
                var cell = new IntVec3((int)Math.Floor(down.X + sin * ahead + cos * aside), 0, (int)Math.Floor(down.Z + cos * ahead - sin * aside));
                if (!seen.Add(cell)) continue;
                cells++;
                if (!cell.InBounds(map))
                {
                    off++;
                    continue;
                }
                Row.Add(cell);
                TerrainDef ground = cell.GetTerrain(map);
                if (ground.passability == Traversability.Impassable) swallows++;
                drag += Drags(cell, ground);
                stands += Stands(cell);
            }
        }
        if (cells == 0) return new SlideCell(SoilDrags, 0, false);
        if (off * 2 > cells) return new SlideCell(EdgeStops, 0, false);    // held at the map's edge, it goes no further
        return new SlideCell(drag / Math.Max(1, cells - off), stands, swallows * 2 > cells);
    }

    /// <summary>What stood in the last row broke, and is no longer in its way.</summary>
    public void GaveWay()
    {
        Broken.UnionWith(Standing);
        Standing.Clear();
    }

    double Drags(IntVec3 cell, TerrainDef ground)
    {
        double drags = ground.IsWater ? WaterDrags : ground.IsIce ? IceDrags
            : ground.pathCost >= SoftPathCost ? SoftDrags : ground.layerable || ground.IsRoad ? FloorDrags : SoilDrags;
        return drags + cell.GetSnowDepth(map);
    }

    /// <summary>Ground that slows a person by this much is soft: sand, mud, marsh.</summary>
    const int SoftPathCost = 4;

    double Stands(IntVec3 cell)
    {
        double stands = 0;
        if (cell.GetRoof(map) is { } roof) stands += roof.isThickRoof ? NeverGives : RoofStands;
        if (claims.ClaimedBy(cell) is { } other && other != who && !FlightRegistry.InAir(other))
        {
            Other = other;
            return NeverGives;
        }
        if (cell.GetEdifice(map) is { } edifice && Solid(edifice) && !Standing.Contains(edifice) && !Broken.Contains(edifice))
        {
            Standing.Add(edifice);
            stands += edifice.def.useHitPoints ? edifice.HitPoints : NeverGives;
        }
        if (cell.GetPlant(map) is { def.plant.IsTree: true } tree && !Standing.Contains(tree))
        {
            Standing.Add(tree);
            stands += tree.HitPoints * TreeStands;
        }
        return stands;
    }

    /// <summary>Whether a building stands in the way of something sliding over the ground: not a trap or a mat, which lie on it.</summary>
    static bool Solid(Building building) => building is not Building_Trap && (building.def.passability != Traversability.Standable || building.def.fillPercent >= 0.2f);

    /// <summary>
    /// Where it comes to rest from a pose: turned to the nearest of four headings, on the first spot at or a little behind it that takes it. What
    /// it broke through is out of the way.
    /// </summary>
    public (IntVec3 Cell, Rot4 Rot, string? Blocked) Rest(FlightPose at)
    {
        Rot4 rot = FlightRules.Rot4For((float)at.Heading);
        string? blocked = null;
        IntVec3 first = IntVec3.Invalid;
        for (int back = 0; back <= BackCells; back++)
        {
            FlightPose there = at.Ahead(-back);
            IntVec3 cell = FlightRules.CellFor(who, (float)there.X, (float)there.Z, new Rot8(rot));
            string? why = Blocked(cell, rot);
            if (why == null) return (cell, rot, null);
            if (back > 0) continue;
            blocked = why;
            first = cell;
        }
        return (first, rot, blocked);
    }

    /// <summary>How far back along its slide it may be found standing, cells: turning square, a long nose would else stand in the wall that stopped it.</summary>
    const int BackCells = 3;

    string? Blocked(IntVec3 cell, Rot4 rot)
    {
        foreach (IntVec3 c in who.VehicleRect(cell, rot))
        {
            if (!c.InBounds(map)) return "PhobosFlight_SpotEdge".Translate().Resolve();
            if (c.GetRoof(map) is { isThickRoof: true }) return "PhobosFlight_SpotRoof".Translate().Resolve();
            if (c.GetEdifice(map) is { } edifice && Solid(edifice) && !Broken.Contains(edifice)) return "PhobosFlight_SpotBuilding".Translate().Resolve();
            if (claims.ClaimedBy(c) is { } other && other != who && !FlightRegistry.InAir(other)) return "PhobosFlight_SpotVehicle".Translate().Resolve();
            if (c.GetTerrain(map).passability == Traversability.Impassable) return "PhobosFlight_SpotGround".Translate().Resolve();
        }
        return null;
    }
}

/// <summary>A way down worked out to its end (AR37): the glide, the slide, where it comes to rest, who is in its way and what it costs. What the
/// player is shown while it comes down, and what the crew choose by.</summary>
sealed class DownLayout
{
    public RunPath Glide;
    public FlightPose Touch;
    public Slide Slide;
    public double TouchEnergy;
    public IntVec3 RestCell;
    public Rot4 RestRot;
    /// <summary>Why it would be wrecked there, as words finishing "it would be wrecked:", or null where it can be mended.</summary>
    public string? Wreck;
    /// <summary>Our own people and animals it would slide into.</summary>
    public readonly List<Pawn> InTheWay = new();
    public readonly List<IntVec3> TouchCells = new(), RestCells = new();
    double friends;

    /// <summary>Works out a way down for an aircraft that touches down with this much energy.</summary>
    public static DownLayout Build(CompPhobosFlight flight, RunPath glide, double touchEnergy, double massKg)
    {
        VehiclePawn v = flight.Vehicle;
        FlightPose touch = glide.At(glide.Length);
        var ground = new SlideGround(v, touch);
        var layout = new DownLayout
        {
            Glide = glide, Touch = touch, TouchEnergy = touchEnergy,
            Slide = ForcedLandingRule.Run(touchEnergy, flight.Props.LandingRollCells, massKg, ground.Look),
        };
        // It stopped by itself on what it had already broken.
        if (layout.Slide.End == SlideEnd.Stopped) ground.GaveWay();
        (layout.RestCell, layout.RestRot, string? blocked) = ground.Rest(touch.Ahead(layout.Slide.Cells));
        layout.Wreck = layout.Slide.End == SlideEnd.Swallowed ? "PhobosFlight_SpotGround".Translate().Resolve()
            : layout.Slide.IntoWalls > ForcedLandingRule.WreckedAbove ? "PhobosFlight_DownTooHard".Translate().Resolve() : blocked;
        return layout;
    }

    /// <summary>The people it would slide into, and the cells it is drawn by.</summary>
    public void Fill(VehiclePawn v, List<Pawn> people)
    {
        TouchCells.Clear();
        RestCells.Clear();
        InTheWay.Clear();
        friends = 0;
        CountPeople(v, people, InTheWay);
        Map map = v.Map;
        IntVec3 touch = FlightRules.CellFor(v, (float)Touch.X, (float)Touch.Z, new Rot8(FlightRules.Rot4For((float)Touch.Heading)));
        foreach (IntVec3 c in v.VehicleRect(touch, FlightRules.Rot4For((float)Touch.Heading)))
        {
            if (c.InBounds(map)) TouchCells.Add(c);
        }
        foreach (IntVec3 c in v.VehicleRect(RestCell, RestRot))
        {
            if (c.InBounds(map)) RestCells.Add(c);
        }
    }

    void CountPeople(VehiclePawn v, List<Pawn> people, List<Pawn>? found)
    {
        IntVec2 size = v.VehicleDef.Size;
        double half = Math.Max(size.x, size.z) / 2.0, halfWide = Math.Min(size.x, size.z) / 2.0 + 0.5;
        for (int i = 0; i < people.Count; i++)
        {
            Pawn pawn = people[i];
            if (!pawn.Spawned) continue;
            (double along, double aside) = AttackRunRule.OnLine(Touch, pawn.Position.x + 0.5, pawn.Position.z + 0.5);
            if (along < -half || along > half + Slide.Cells + 1 || Math.Abs(aside) > halfWide) continue;
            friends++;
            found?.Add(pawn);
        }
    }

    /// <summary>How bad it would be, for choosing between ways down (authored): a wreck far worse than anything, then our people in the way, then what
    /// it hits, then the turn and a slide through the home area.</summary>
    public double Score(VehiclePawn v, List<Pawn> people)
    {
        friends = 0;
        CountPeople(v, people, null);
        double score = Wreck != null ? 1000 : 0;
        score += 300 * Slide.IntoWalls + 80 * friends + 4 * Slide.Broke + Math.Abs(FlightPathRule.Turn(Glide.Start.Heading, Touch.Heading)) / 18;
        if (v.Faction == Faction.OfPlayer && RestCell.InBounds(v.Map) && v.Map.areaManager.Home[RestCell]) score += 15;
        return score;
    }
}
