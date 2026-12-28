using System;
using System.Collections.Generic;
using System.Text;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The heavy bomb run (Framework 0.962.0, slice rb-s2; docs/development/ramp-bombs.md, RB14 to RB22): one bomb of tonnes let go from the ramp, falling from
/// its real height by the wind it really meets. What is laid, what is flown and what falls all ask here.
/// </summary>
public static class HeavyRun
{
    /// <summary>One on its way down meets the wind again as often as a guided bomb looks for its light.</summary>
    const int FallEveryTicks = MapComponent_PhobosAttackRuns.GuideEveryTicks;
    /// <summary>How long before her last turn the crew read the wind for the last time, cells: room to move over for what it has done since (authored).</summary>
    const double ReadsBeforeCells = 12;
    /// <summary>How fast one that steers itself can come back onto its mark, cells a second (authored).</summary>
    const double SteersCellsPerSecond = 3;

    /// <summary>How far, and which way, the wind over this map would carry one of this kind over its whole fall, cells east and north.</summary>
    public static Vector3 Drift(Map map, PhobosAttackRunKindDef kind) => PhobosWind.Downwind(map)
        * (float)HeavyDropRule.DriftCells(PhobosWind.Knots(map), kind.realFallSeconds, kind.windTaken, FlightRules.MetresPerCell);

    /// <summary>Whether one steers itself onto its mark now (RB18): it is guided by the navigation signal, and there is one.</summary>
    public static bool Steers(PhobosStoreExtension figures, Map map) => figures.guidance == StoreGuidance.Satellite && NavigationSignal.On(map);

    /// <summary>How far before her last turn the wind is read for the last time, cells; 0 for every other kind of run, and where no straight leads to that turn.</summary>
    public static double ReadsBefore(PhobosAttackRunKindDef kind, RunPath path) => kind.shape == RunShape.Heavy ? Math.Min(ReadsBeforeCells, path.Straight) : 0;

    /// <summary>The plan of a pass: one bomb onto the mark at the line's pose, let go for the wind there is now, by an aircraft flying this way.</summary>
    public static RunPlan Plan(CompPhobosFlight flight, RunStore store, List<RunStation> stations, bool onGround, double heading)
    {
        PhobosAttackRunKindDef kind = store.Kind;
        Map map = flight.Vehicle.Map;
        Vector3 drift = Drift(map, kind);
        var drops = new List<PlannedDrop>(1);
        for (int i = 0; i < stations.Count && drops.Count == 0; i++)
        {
            if (stations[i].Count <= 0) continue;
            double leaves = HeavyDropRule.Leaves(HeavyDropRule.FromLine(drift.x, drift.z, heading).Along, stations[i].Along);
            drops.Add(new PlannedDrop(new ReleaseDrop(0, 0, leaves, 0), stations[i].Id));
        }
        bool falls = store.Figures.guidance == StoreGuidance.Satellite && !Steers(store.Figures, map);
        return new RunPlan(kind, default, drops, falls, false, 1f, 0f) { OnGround = onGround, WindX = drift.x, WindZ = drift.z };
    }

    /// <summary>The same pass for the wind there is now (RB17): its burst stays as it was ordered.</summary>
    public static RunPlan ReadAgain(CompPhobosFlight flight, RunStore store, RunPlan plan, double heading)
    {
        var stations = new List<RunStation>();
        store.Holder.Stations(store.Def, stations);
        RunPlan again = Plan(flight, store, stations, plan.OnGround, heading);
        return again.Drops.Count == plan.Drops.Count ? again : plan;
    }

    /// <summary>A while of its fall: carried off by however much the wind is not the one the crew read (RB17), or steering itself back while it hears the
    /// navigation signal (RB18).</summary>
    public static void Fall(StoreInAir store, PhobosStoreExtension figures, Map map, int now)
    {
        if (figures.guidance == StoreGuidance.Satellite)
        {
            if (NavigationSignal.On(map))
            {
                store.blindSince = -1;
                (double sx, double sz) = HeavyDropRule.Steered(store.toX, store.toZ, store.markX, store.markZ, SteersCellsPerSecond * FallEveryTicks / 60.0);
                (store.toX, store.toZ) = ((float)sx, (float)sz);
                return;
            }
            if (store.blindSince < 0)
            {
                store.blindSince = now;
                if (Seen.Wants("aircraft.run-guidance", store.from, "lost")) Seen.Note("aircraft.run-guidance", store.from, store.store?.label, "lost");
            }
        }
        Vector3 wind = Drift(map, figures.kind!);
        (double x, double z) = HeavyDropRule.Blown(store.toX, store.toZ, wind.x, wind.z, store.windX, store.windZ, FallEveryTicks, store.landTick - store.leftTick);
        (store.toX, store.toZ) = ((float)x, (float)z);
    }

    /// <summary>It goes off, above the ground or on it as it was set (RB19), and is noted: how far off its mark, how far a turning wind could have taken it, and how far off
    /// she was.</summary>
    public static void Burst(StoreInAir store, PhobosStoreExtension figures, PhobosLargeBurst burst, Map map, IntVec3 cell)
    {
        LargeBursts.Burst(map, cell, burst, store.onGround, store.from, store.store);
        string variant = Steers(figures, map) ? "Guided" : "Free";
        if (Seen.Wants("aircraft.large-bomb-fell", store.from, variant)) Seen.Note("aircraft.large-bomb-fell", store.from, store.store?.label, variant, Fell(store, burst, map, cell));
    }

    /// <summary>The figures its note carries, in cells and seconds: off its mark, the drift the crew read, its fall, how far off she was, and the second zone's reach.</summary>
    static List<KeyValuePair<string, double>> Fell(StoreInAir store, PhobosLargeBurst burst, Map map, IntVec3 cell)
    {
        double dx = store.toX - store.markX, dz = store.toZ - store.markZ;
        double read = Math.Sqrt(store.windX * store.windX + store.windZ * store.windZ);
        double her = FlightRegistry.Get(store.from) is { } flight && store.from!.Map == map
            ? LargeBurstRule.AirDistance(Math.Sqrt(Math.Pow(flight.Pose.X - cell.x - 0.5, 2) + Math.Pow(flight.Pose.Z - cell.z - 0.5, 2)), flight.HeightMetresNow / FlightRules.MetresPerCell)
            : 0;
        return new List<KeyValuePair<string, double>>
        {
            new("miss", Math.Sqrt(dx * dx + dz * dz)), new("drift", read), new("seconds", (store.landTick - store.leftTick) / 60.0), new("her", her),
            new("hurt", burst.Reach(store.onGround).Hurt),
        };
    }
}

/// <summary>What a very large burst laid on the map would do, for its preview (RB16, RB20): its zones, who of ours is in each, how far the wind may take it, and where she
/// will be as it goes off. Worked out by the rules the burst itself runs on. Never saved.</summary>
public sealed class LargeBurstPreview
{
    public LargeBurstReach Reach;
    public IntVec3 At;
    /// <summary>Our people, animals and vehicles in each zone, by <see cref="LargeBurstZone"/>, and our buildings in the first two.</summary>
    public readonly int[] Ours = new int[4];
    public int Buildings;
    /// <summary>How far a turning wind may take it from its mark, cells; 0 for one that steers itself.</summary>
    public double Stray;
    /// <summary>The wind it is let go for, knots, and how far upwind of the mark that is, cells.</summary>
    public double Knots, Upwind;
    public double FallSeconds;
    /// <summary>Where she is as it goes off, how far away through the air, and what that does to her.</summary>
    public FlightPose HerPlace;
    public double HerCells;
    public LargeBurstZone HerZone;

    public bool AnyOurs => Ours[(int)LargeBurstZone.Flattened] + Ours[(int)LargeBurstZone.Hurt] + Ours[(int)LargeBurstZone.Heard] + Buildings > 0;

    /// <summary>Lays it out, and adds who of ours it touches to <paramref name="friends"/>.</summary>
    public static LargeBurstPreview Build(CompPhobosFlight flight, RunLayout layout, PhobosLargeBurst burst, bool steers, List<Thing> friends)
    {
        VehiclePawn vehicle = flight.Vehicle;
        Map map = vehicle.Map;
        RunPlan plan = layout.Plan;
        PhobosAttackRunKindDef kind = layout.Kind;
        IntVec3 at = layout.Landings[0].Cell;
        var made = new LargeBurstPreview { Reach = burst.Reach(plan.OnGround), At = at, FallSeconds = kind.MapFallSeconds, Knots = PhobosWind.Knots(map) };
        made.Upwind = Math.Sqrt(plan.WindX * plan.WindX + plan.WindZ * plan.WindZ);
        // They read the wind for the last time a little before her last turn, so it may turn from then on.
        double since = layout.Speed <= 0 ? 0 : (HeavyRun.ReadsBefore(kind, layout.Path) + layout.Path.Last + kind.leadInCells) / layout.Speed;
        if (!steers) made.Stray = HeavyDropRule.MostStray(made.Upwind, since + made.FallSeconds, WindRule.WanderStepDegrees, WindRule.WanderStepTicks / 60.0);

        made.HerPlace = plan.Flown(layout.Line).Ahead(plan.LastAt + layout.Speed * made.FallSeconds);
        double dx = made.HerPlace.X - at.x - 0.5, dz = made.HerPlace.Z - at.z - 0.5;
        made.HerCells = LargeBurstRule.AirDistance(Math.Sqrt(dx * dx + dz * dz), RunPlan.HeightMetres(flight, kind) / FlightRules.MetresPerCell);
        made.HerZone = LargeBurstRule.Zone(made.HerCells, made.Reach);

        Faction ours = Faction.OfPlayer;
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            if (pawn == vehicle || (pawn.Faction != ours && pawn.HostFaction != ours)) continue;
            LargeBurstTouch touch = LargeBurstTouch.Of(pawn, map, at, made.Reach);
            // Beneath a mountain it is only heard; what has no ears hears nothing.
            LargeBurstZone zone = touch.UnderMountain && touch.Zone != LargeBurstZone.None ? LargeBurstZone.Heard : touch.Zone;
            if (zone == LargeBurstZone.None || (zone == LargeBurstZone.Heard && !pawn.RaceProps.IsFlesh)) continue;
            made.Ours[(int)zone]++;
            friends.Add(pawn);
        }
        List<Building> buildings = map.listerBuildings.allBuildingsColonist;
        for (int i = 0; i < buildings.Count; i++)
        {
            Building building = buildings[i];
            if (building.def.altitudeLayer <= AltitudeLayer.Conduits || building.Position.GetRoof(map) is { isThickRoof: true }) continue;
            if ((building.Position - at).LengthHorizontal <= made.Reach.Hurt) made.Buildings++;
        }
        return made;
    }
}

/// <summary>Draws and words a very large burst laid on the map (RB16): three rings, each told apart by its line as well as its colour, and its name beside it.</summary>
public static class LargeBurstDrawing
{
    static float Y => AltitudeLayer.MetaOverlays.AltitudeFor();

    /// <summary>The first zone's ring is whole and thick, the second's dashed, the third's dotted.</summary>
    public static void Draw(RunLayout layout, LargeBurstPreview burst, bool refused, bool gone)
    {
        Vector3 at = burst.At.ToVector3Shifted();
        Ring(at, burst.Reach.Flattened, 1, 1, refused ? SimpleColor.Red : SimpleColor.Orange, 0.45f);
        Ring(at, burst.Reach.Hurt, 4, 3, refused ? SimpleColor.Red : SimpleColor.Yellow, 0.3f);
        Ring(at, burst.Reach.Heard, 1, 3, refused ? SimpleColor.Red : SimpleColor.White, 0.25f);
        at.y = Y;
        GenDraw.DrawCircleOutline(at, 0.9f, refused ? SimpleColor.Red : SimpleColor.White);
        if (burst.Stray >= 0.5) GenDraw.DrawCircleOutline(at, (float)burst.Stray, SimpleColor.Cyan);
        if (layout.Plan.Drops.Count == 0) return;
        // From where it leaves, down the wind, to its mark.
        if (!gone)
        {
            Vector3 mark = at;
            var leaves = new Vector3(mark.x - layout.Plan.WindX, Y, mark.z - layout.Plan.WindZ);
            GenDraw.DrawLineBetween(leaves, mark, SimpleColor.Cyan, 0.15f);
        }
        // Where she is as it goes off: an arrowhead across her way.
        FlightPose her = burst.HerPlace;
        for (int side = -1; side <= 1; side += 2)
        {
            FlightPose wing = new FlightPose(her.X, her.Z, her.Heading + side * 150).Ahead(3);
            GenDraw.DrawLineBetween(new Vector3((float)her.X, Y, (float)her.Z), new Vector3((float)wing.X, Y, (float)wing.Z), refused ? SimpleColor.Red : SimpleColor.White, 0.4f);
        }
    }

    /// <summary>A ring of strokes so many cells long with gaps so many cells wide; a whole one where stroke and gap are the same.</summary>
    static void Ring(Vector3 at, double radius, double stroke, double gap, SimpleColor colour, float width)
    {
        if (radius <= 0) return;
        bool whole = stroke == gap;
        double round = 2 * Math.PI * radius, step = whole ? 3 : stroke + gap;
        int count = Math.Max(12, (int)Math.Round(round / step));
        double part = 2 * Math.PI / count, drawn = whole ? part : part * stroke / step;
        for (int i = 0; i < count; i++)
        {
            double a = i * part;
            GenDraw.DrawLineBetween(On(at, radius, a), On(at, radius, a + drawn), colour, width);
        }
    }

    static Vector3 On(Vector3 at, double radius, double angle) => new(at.x + (float)(Math.Sin(angle) * radius), Y, at.z + (float)(Math.Cos(angle) * radius));

    /// <summary>Each ring's name with who of ours is in it, at its top, and where she will be.</summary>
    public static void Word(LargeBurstPreview burst, Color colour)
    {
        Name(burst, LargeBurstZone.Flattened, burst.Reach.Flattened, colour);
        Name(burst, LargeBurstZone.Hurt, burst.Reach.Hurt, colour);
        Name(burst, LargeBurstZone.Heard, burst.Reach.Heard, colour);
        GenMapUI.DrawText(new Vector2((float)burst.HerPlace.X, (float)burst.HerPlace.Z - 3f), "PhobosBurst_HereThen".Translate().Resolve(), colour);
    }

    static void Name(LargeBurstPreview burst, LargeBurstZone zone, double radius, Color colour)
    {
        int ours = burst.Ours[(int)zone];
        string name = zone switch
        {
            LargeBurstZone.Flattened => "PhobosBurst_ZoneFlattened".Translate().Resolve(),
            LargeBurstZone.Hurt => "PhobosBurst_ZoneHurt".Translate().Resolve(),
            _ => "PhobosBurst_ZoneHeard".Translate().Resolve(),
        };
        string text = ours > 0 ? "PhobosBurst_RingOurs".Translate(name.Named("ZONE"), ours.Named("COUNT")).Resolve() : name;
        Vector3 at = burst.At.ToVector3Shifted();
        GenMapUI.DrawText(new Vector2(at.x, at.z + (float)radius + 1f), text, colour);
    }

    /// <summary>What the label by the mouse says of it, line by line (RB16 to RB20).</summary>
    public static void Describe(StringBuilder text, RunLayout layout, LargeBurstPreview burst, CompPhobosFlight flight)
    {
        NamedArgument who = flight.Vehicle.LabelShort.Named("VEHICLE");
        text.AppendLine((layout.Plan.OnGround ? "PhobosBurst_LabelGround" : "PhobosBurst_LabelAbove").Translate(
            Mathf.RoundToInt((float)burst.Reach.Flattened).Named("FLATTENED"), Mathf.RoundToInt((float)burst.Reach.Hurt).Named("HURT"),
            Mathf.RoundToInt((float)burst.Reach.Heard).Named("HEARD")).Resolve());
        text.AppendLine("PhobosBurst_LabelFall".Translate(who, burst.FallSeconds.ToString("0").Named("SECONDS"), Mathf.RoundToInt((float)burst.HerCells).Named("CELLS")).Resolve());
        if (burst.Stray <= 0 && burst.Upwind >= 0.5) text.AppendLine("PhobosBurst_LabelSteers".Translate().Resolve());
        else if (burst.Stray >= 0.5)
            text.AppendLine("PhobosBurst_LabelWind".Translate(Mathf.RoundToInt((float)burst.Upwind).Named("UPWIND"), Mathf.RoundToInt((float)burst.Knots).Named("KNOTS"),
                Mathf.CeilToInt((float)burst.Stray).Named("STRAY")).Resolve());
        text.AppendLine(!burst.AnyOurs ? "PhobosBurst_LabelNoneOurs".Translate().Resolve() : "PhobosBurst_LabelOurs".Translate(
            burst.Ours[(int)LargeBurstZone.Flattened].Named("FLATTENED"), burst.Ours[(int)LargeBurstZone.Hurt].Named("HURT"),
            burst.Ours[(int)LargeBurstZone.Heard].Named("DEAFENED"), burst.Buildings.Named("BUILDINGS")).Resolve());
    }
}
