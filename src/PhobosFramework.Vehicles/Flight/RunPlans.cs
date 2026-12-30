using System;
using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.Vehicles.Rules;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What the player laid a run on, besides its line (AR2, AR14, AR24): the targets, and how far a stick reaches each way of its point.</summary>
public sealed class RunAims
{
    /// <summary>The things or places it was laid on, in the order they are to be struck. A gun line or a stick takes the first alone.</summary>
    public readonly List<LocalTargetInfo> Targets = new();
    /// <summary>How far each way of the point the player stretched a stick, cells; 0 for the kind's own gap.</summary>
    public double Stretch;

    /// <summary>The thing a line moves with, if it was laid on one.</summary>
    public Thing? Thing => Targets.Count > 0 ? Targets[0].Thing : null;

    public RunAims Copy()
    {
        var copy = new RunAims { Stretch = Stretch };
        copy.Targets.AddRange(Targets);
        return copy;
    }
}

/// <summary>One thing a pass lets go, as it was planned: where it comes down from the aim point, where on the line she is as it leaves, the release
/// it belongs to, and the station it hangs on. Saved with its run.</summary>
public sealed class PlannedDrop : IExposable
{
    public float along, aside, leaves;
    public int group, station;

    public PlannedDrop()
    {
    }

    public PlannedDrop(ReleaseDrop drop, int station) =>
        (along, aside, leaves, group, this.station) = ((float)drop.Along, (float)drop.Aside, (float)drop.Leaves, drop.Group, station);

    public void ExposeData()
    {
        Scribe_Values.Look(ref along, "along");
        Scribe_Values.Look(ref aside, "aside");
        Scribe_Values.Look(ref leaves, "leaves");
        Scribe_Values.Look(ref group, "group");
        Scribe_Values.Look(ref station, "station");
    }
}

/// <summary>
/// What one pass fires or lets go of, before it is laid on any line (AR4): the rounds of a gun line, or each thing of a stick, a salvo or a set of
/// targets. The preview, the order and the flight all read this one plan.
/// </summary>
public sealed class RunPlan
{
    static readonly List<RunStation> stations = new();

    public readonly PhobosAttackRunKindDef Kind;
    public readonly GunLinePlan Gun;
    public readonly List<PlannedDrop> Drops;
    /// <summary>A bomb guided by the navigation signal with no signal: one falls as a plain bomb, aimed by her computer (AR24).</summary>
    public readonly bool Falls;
    /// <summary>Whether some bomblets fail and lie waiting (AR23): the player's setting as the run was planned.</summary>
    public readonly bool Duds;
    /// <summary>The share of its dry length a strip of fire covers in the weather it was planned in (AR22).</summary>
    public readonly float StripShare;
    /// <summary>How far from its mark each may land, cells, in the dark it was planned in with no night sight working; 0 otherwise (AR48).</summary>
    public readonly float Wide;
    /// <summary>Whether the dark makes any of that; else all of it is the kind's own.</summary>
    public bool ByDark => Wide > Kind.wideCells + 0.01f;

    public RunPlan(PhobosAttackRunKindDef kind, GunLinePlan gun, List<PlannedDrop> drops, bool falls, bool duds, float stripShare, float wide) =>
        (Kind, Gun, Drops, Falls, Duds, StripShare, Wide) = (kind, gun with { Wide = wide }, drops, falls, duds, stripShare, wide);

    /// <summary>A heavy bomb's (RB17, RB19; Framework 0.962.0): whether it bursts on the ground, and how far the wind the crew read carries it over its whole
    /// fall, cells east and north.</summary>
    public bool OnGround { get; init; }
    public float WindX { get; init; }
    public float WindZ { get; init; }

    public bool Heavy => Kind.shape == RunShape.Heavy;

    /// <summary>How far to the right of the line through the mark she flies, pointing this way: a heavy bomb is let go upwind.</summary>
    public double FliesAside(double heading) => Heavy ? HeavyDropRule.FliesAside(HeavyDropRule.FromLine(WindX, WindZ, heading).Aside) : 0;

    /// <summary>The line she really flies: the one laid, or for a heavy bomb the one beside it, upwind.</summary>
    public FlightPose Flown(FlightPose line) => Heavy ? ReleaseLanding.Point(line, 0, FliesAside(line.Heading)) : line;

    public bool Stores => Kind.shape != RunShape.GunLine;
    /// <summary>Whether each has a target of its own and is guided to it.</summary>
    public bool Targeted => Kind.Targeted && !Falls;
    public int Count => Stores ? Drops.Count : Gun.Rounds;

    /// <summary>Where along the line (from its pose) she is as the first leaves and as the last does.</summary>
    public double FirstAt => Drops.Count > 0 ? Drops[0].leaves : -Kind.aimAheadCells;
    public double LastAt => Drops.Count > 0 ? Drops[Drops.Count - 1].leaves : Gun.Length - Kind.aimAheadCells;

    /// <summary>How far the mark of one lies from the nearest other's, cells; 0 with no other.</summary>
    public double Apart(int index)
    {
        double least = double.PositiveInfinity;
        for (int i = 0; i < Drops.Count; i++)
        {
            if (i == index) continue;
            double along = Drops[i].along - Drops[index].along, aside = Drops[i].aside - Drops[index].aside;
            least = Math.Min(least, Math.Sqrt(along * along + aside * aside));
        }
        return double.IsInfinity(least) ? 0 : least;
    }

    /// <summary>How far on from there the last one lands: she is off the line once she is past it.</summary>
    public double PastEnd => !Stores ? Kind.aimAheadCells : Targeted ? 0 : Math.Max(0, Furthest - LastAt);

    double Furthest
    {
        get
        {
            double most = double.NegativeInfinity;
            for (int i = 0; i < Drops.Count; i++) most = Math.Max(most, Drops[i].along);
            return Drops.Count == 0 ? 0 : most;
        }
    }

    /// <summary>The length of line it covers, cells: a gun line's, or from the first thing's place to the last's.</summary>
    public double Length
    {
        get
        {
            if (!Stores) return Gun.Length;
            if (Targeted || Drops.Count == 0) return 0;
            double least = double.PositiveInfinity;
            for (int i = 0; i < Drops.Count; i++) least = Math.Min(least, Drops[i].along);
            return Furthest - least;
        }
    }

    /// <summary>How far from the line's pose to its middle, cells: a gun line starts at its pose, everything else is centred on it.</summary>
    public double Middle => Stores ? 0 : Gun.Length / 2;

    /// <summary>The height she flies the run at, metres: the kind's, never above her own flight height.</summary>
    public static double HeightMetres(CompPhobosFlight flight, PhobosAttackRunKindDef kind) => Math.Min(kind.heightMetres, flight.Props.flightHeightMetres);

    /// <summary>
    /// The plan of a pass with what is aboard now. <paramref name="longest"/> is the most line a gun has room for (its start and the way it points
    /// decide it); <paramref name="heading"/> is the way she flies it, which a heavy bomb's wind is read from. Nothing else asks where the line lies.
    /// </summary>
    public static RunPlan For(CompPhobosFlight flight, RunWeapon weapon, bool dense, RunAims? aims, double longest, double heading)
    {
        PhobosAttackRunKindDef kind = weapon.Kind;
        double speed = flight.RunSpeed(kind);
        if (weapon is RunGun gun)
        {
            return new RunPlan(kind, GunLineRule.Plan(gun.Rounds, kind.roundsAPass, dense ? kind.denseRoundsPerCell : kind.thinRoundsPerCell,
                gun.RoundsPerSecond, speed, Math.Min(kind.longestCells, longest)), new List<PlannedDrop>(), false, false, 1f, DarkWide(flight, kind));
        }
        var store = (RunStore)weapon;
        Map map = flight.Vehicle.Map;
        stations.Clear();
        store.Holder.Stations(store.Def, stations);
        if (kind.shape == RunShape.Heavy) return HeavyRun.Plan(flight, store, stations, flight.BurstOnGround, heading);
        var held = new List<(int Station, double Lane, int Count)>(stations.Count);
        int aboard = 0;
        for (int i = 0; i < stations.Count; i++)
        {
            held.Add((stations[i].Id, stations[i].Aside, stations[i].Count));
            aboard += stations[i].Count;
        }
        bool falls = store.Figures.guidance == StoreGuidance.Satellite && !kind.guidedOnly && !NavigationSignal.On(map);
        double thrown = ReleaseRule.ThrowCells(speed, HeightMetres(flight, kind));
        int count;
        if (kind.Targeted) count = falls ? Math.Min(1, aboard) : Math.Min(Math.Min(Math.Max(1, aims?.Targets.Count ?? 0), aboard), kind.maxTargets);
        else count = ReleaseRule.Count(flight.SalvoFor(kind), aboard, kind.storesAPass);
        List<(int Station, double Lane)> order = ReleaseRule.InTurn(held, count);
        var drops = new List<PlannedDrop>(order.Count);
        if (kind.Targeted)
        {
            for (int i = 0; i < order.Count; i++)
                drops.Add(new PlannedDrop(new ReleaseDrop(0, 0, falls ? -thrown : -kind.releaseCells + i * kind.secondsBetween * speed, i), order[i].Station));
        }
        else
        {
            var lanes = new List<double>(order.Count);
            for (int i = 0; i < order.Count; i++) lanes.Add(order[i].Lane);
            int groups = ReleaseRule.Groups(lanes, kind.perRelease);
            double gap = ReleaseRule.Gap(aims?.Stretch ?? 0, groups, ReleaseRule.UsualGap(lanes.Count, groups, kind.perRelease, kind.gapCells), kind.leastGapCells, kind.mostGapCells);
            List<ReleaseDrop> stick = ReleaseRule.Stick(lanes, kind.perRelease, gap, kind.releaseCells > 0 ? kind.releaseCells : thrown, kind.keepLanes);
            for (int i = 0; i < stick.Count; i++) drops.Add(new PlannedDrop(stick[i], order[i].Station));
        }
        return new RunPlan(kind, default, drops, falls, kind.shape == RunShape.Bomblets && VehicleSystemsMod.Settings.clusterDuds, WeatherShare(map, kind),
            kind.Targeted && !falls ? 0f : kind.wideCells + DarkWide(flight, kind));
    }

    /// <summary>
    /// How much wider this kind lands now (AR48; owner, 28 Dec 2026, by card): the kind's figure where it is as dark as blunts an aircraft's aim and no
    /// night sight, pilot's display or sensor that guides her guns works aboard; else nothing. The same setting as its guns' aim in ordinary fire (vehicle-avionics.md, A11).
    /// </summary>
    static float DarkWide(CompPhobosFlight flight, PhobosAttackRunKindDef kind)
    {
        VehiclePawn vehicle = flight.Vehicle;
        if (kind.darkWideCells <= 0f || !VehicleSystemsMod.Settings.avionicsAim || AirCombat.Systems(vehicle) is not { Usable: true } || !PilotView.Dark(vehicle.Map))
            return 0f;
        return AirCombat.Works(vehicle, AirCombat.NightSightQuantity) || PilotView.ReachCells(vehicle) > 0 || AircraftSensors.GuidingGuns(vehicle) > 0 ? 0f : kind.darkWideCells;
    }

    /// <summary>What today's weather leaves of a strip of fire: wet ground, rain or snow falling, and snow lying. 1 for every other kind.</summary>
    static float WeatherShare(Map map, PhobosAttackRunKindDef kind)
    {
        if (kind.shape != RunShape.Fire) return 1f;
        // Snow lying is the map's own: the share of its open ground covered.
        double lying = map.snowGrid.TotalDepth / Math.Max(1, map.cellIndices.NumGridCells);
        // The game gives a snowfall a rain rate as well, which puts fires out; here one or the other counts.
        double snow = map.weatherManager.SnowRate;
        return (float)ReleaseRule.StripShare(MapComponent_PhobosGroundWetness.OpenOn(map), snow > 0 ? 0 : map.weatherManager.RainRate, snow, lying);
    }
}

/// <summary>Where one thing of a pass comes down, what it meets there, and everything it reaches (AR4). Never saved.</summary>
public sealed class StoreLanding
{
    /// <summary>Its place in the plan, and the release it belongs to.</summary>
    public int Drop, Group;
    /// <summary>The cell it bursts in, the point itself with the way it was flying, and what it meets.</summary>
    public IntVec3 Cell;
    public FlightPose At;
    public RoundMeets Meets;
    /// <summary>Its own target, where it is guided to one.</summary>
    public LocalTargetInfo Target = LocalTargetInfo.Invalid;
    /// <summary>The cells its burst, its fire or its bomblets reach.</summary>
    public readonly List<IntVec3> Cells = new();
    /// <summary>A cluster bomb's bomblets: where each comes down, whether it fails to go off, and whether a roof stops it.</summary>
    public readonly List<(IntVec3 Cell, bool Fails, bool Stopped)> Bomblets = new();
}

/// <summary>
/// Where the things a pass lets go come down and what they reach (AR20 to AR25). <b>The one set of functions the preview and the burst both
/// call.</b> Simplifications, authored: a thing falls with no drag; a full wall on her side of the point stops it, by the slope it comes down at;
/// it goes through a thin roof, which falls in, and bursts beneath, as the game's own falling shells do; a bomblet is too light for that and is
/// spent on any roof; nothing from the air reaches beneath a mountain.
/// </summary>
public static class ReleaseLanding
{
    static readonly HashSet<IntVec3> seen = new();

    /// <summary>The point of the plan on the ground: along the line and to its side.</summary>
    public static FlightPose Point(FlightPose line, double along, double aside)
    {
        FlightPose on = line.Ahead(along);
        double rad = line.Heading * Math.PI / 180;
        return new FlightPose(on.X + Math.Cos(rad) * aside, on.Z - Math.Sin(rad) * aside, line.Heading);
    }

    /// <summary>Where one thing of the plan comes down on this line, with what it meets: at its mark, or so far from it as it strayed in leaving (AR48).</summary>
    public static StoreLanding Where(Map map, FlightPose line, RunPlan plan, int drop, double heightMetres, double speed, RunAims? aims,
        (double Along, double Aside) strayed = default)
    {
        PlannedDrop planned = plan.Drops[drop];
        PhobosAttackRunKindDef kind = plan.Kind;
        FlightPose at = Point(line, planned.along + strayed.Along, planned.aside + strayed.Aside);
        var landing = new StoreLanding { Drop = drop, Group = planned.group };
        double shade = 0;
        if (plan.Targeted)
        {
            if (aims != null && drop < aims.Targets.Count) landing.Target = aims.Targets[drop];
            if (!landing.Target.IsValid) landing.Target = new LocalTargetInfo(GunLineLanding.CellAt(line.X, line.Z));
            Vector3 there = TargetPoint(landing.Target);
            at = new FlightPose(there.x, there.z, line.Heading);
        }
        else
        {
            double wall = kind.wallHeightMetres / FlightRules.MetresPerCell;
            shade = kind.releaseCells > 0 ? GunLineRule.ShadeCells(wall, heightMetres / FlightRules.MetresPerCell, kind.releaseCells)
                : ReleaseRule.ShadeCells(wall, speed, heightMetres, FlightRules.MetresPerCell);
        }
        // A case opens in the air: its bomblets fall steeply, past any wall on the way. So does a heavy bomb.
        RoundLanding meets = GunLineLanding.Meet(map, at, kind.shape is RunShape.Bomblets or RunShape.Heavy ? 0 : shade);
        landing.Cell = meets.Cell;
        landing.Meets = meets.Meets;
        landing.At = meets.Cell == GunLineLanding.CellAt(at.X, at.Z) ? at : new FlightPose(meets.Cell.x + 0.5, meets.Cell.z + 0.5, at.Heading);
        return landing;
    }

    /// <summary>Where a target is: the thing's own place while it is on a map, else the cell it was last known by.</summary>
    public static Vector3 TargetPoint(LocalTargetInfo target) => target.Thing is { Spawned: true } thing ? thing.DrawPos : target.Cell.ToVector3Shifted();

    /// <summary>Works out everything a thing that comes down here reaches: its burst, its strip of fire, or its bomblets.</summary>
    public static void Reach(Map map, StoreLanding landing, PhobosStoreExtension figures, PhobosAttackRunKindDef kind, float stripShare, bool duds)
    {
        landing.Cells.Clear();
        landing.Bomblets.Clear();
        if (landing.Meets == RoundMeets.OffMap || !landing.Cell.InBounds(map)) return;
        seen.Clear();
        switch (kind.shape)
        {
            case RunShape.Fire:
                Burst(map, landing.Cell, figures, landing.Cells);
                foreach ((IntVec3 cell, double _) in Strip(map, landing.At, figures, stripShare))
                {
                    if (seen.Add(cell)) landing.Cells.Add(cell);
                }
                break;
            case RunShape.Bomblets:
                int index = 0;
                foreach (IntVec3 cell in Bomblets(landing.At, figures))
                {
                    bool fails = ReleaseRule.Fails(index++, figures.dudShare) && duds;
                    if (!cell.InBounds(map)) continue;
                    bool stopped = cell.Roofed(map);
                    landing.Bomblets.Add((cell, fails, stopped));
                    if (!fails && !stopped) Burst(map, cell, figures, landing.Cells);
                }
                break;
            default:
                Burst(map, landing.Cell, figures, landing.Cells);
                break;
        }
        seen.Clear();
    }

    /// <summary>The cells a burst reaches, by the game's own rule for its damage kind: what a wall shields is not reached.</summary>
    static void Burst(Map map, IntVec3 at, PhobosStoreExtension figures, List<IntVec3> into)
    {
        foreach (IntVec3 cell in figures.Damage.Worker.ExplosionCellsToHit(at, map, figures.blastRadius))
        {
            if (cell.InBounds(map) && seen.Add(cell)) into.Add(cell);
        }
    }

    /// <summary>Each bomblet's cell, from where the case was aimed, in the fixed pattern's order (AR23).</summary>
    public static IEnumerable<IntVec3> Bomblets(FlightPose at, PhobosStoreExtension figures)
    {
        foreach ((double along, double aside) in ReleaseRule.Bomblets(figures.bomblets, figures.spreadAlong, figures.spreadAcross))
        {
            FlightPose p = Point(at, along, aside);
            yield return GunLineLanding.CellAt(p.X, p.Z);
        }
    }

    /// <summary>The cells a strip of fire covers, nearest first, each with how far forward of the impact it lies (AR22). Not beneath a roof, and not
    /// on water, where no fuel lies.</summary>
    public static List<(IntVec3 Cell, double Along)> Strip(Map map, FlightPose at, PhobosStoreExtension figures, float share)
    {
        double length = figures.stripCells * share, reach = Math.Max(length, figures.stripShortCells) + figures.stripWidth;
        var cells = new List<(IntVec3, double)>();
        foreach (IntVec3 cell in CellRect.CenteredOn(GunLineLanding.CellAt(at.X, at.Z), Mathf.CeilToInt((float)reach)).ClipInsideMap(map))
        {
            (double along, double aside) = AttackRunRule.OnLine(at, cell.x + 0.5, cell.z + 0.5);
            if (!ReleaseRule.InStrip(along, aside, figures.stripShortCells * share, length, figures.stripWidth)) continue;
            if (cell.Roofed(map) || cell.GetTerrain(map) is { IsWater: true }) continue;
            cells.Add((cell, along));
        }
        cells.Sort((a, b) => a.Item2.CompareTo(b.Item2));
        return cells;
    }
}
