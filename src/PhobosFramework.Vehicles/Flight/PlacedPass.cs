using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What every pass laid out on the map has (AR42; docs/development/aircraft-attack-runs.md): its line, the way onto it, her speed, and
/// why it may not be flown. An attack run and a drop pass each add what they do along it.</summary>
public abstract class PassLayout
{
    public FlightPose Line;
    public RunPath Path;
    public double Speed;
    /// <summary>Why the pass may not be flown, or null.</summary>
    public string? Refusal;
    /// <summary>How far each way of its point it reaches along the line, cells, where the player may stretch it (AR2).</summary>
    public virtual double ReachEachWay => 0;
}

/// <summary>
/// One kind of pass as the placer lays it (Framework 0.879.0, slice ar-s5): the placer owns the pointing (press, drag, keys), a pass owns what
/// is laid there, how it is drawn and worded, and the order it becomes. Presentation only: each hands its line to one order of the flight.
/// </summary>
public abstract class PlacedPass
{
    public readonly CompPhobosFlight Flight;

    protected PlacedPass(CompPhobosFlight flight) => Flight = flight;

    /// <summary>Whether what it needs is still aboard.</summary>
    public abstract bool Ready { get; }
    /// <summary>Whether several aircraft may be sent on one such pass, one after another; else the first of them flies it.</summary>
    public virtual bool Several => false;
    /// <summary>Whether it can be laid on a target, with Shift and a press.</summary>
    public virtual bool TakesTarget => false;
    /// <summary>How many targets it takes, each its own (AR24); 0 for one that is a line. A press then marks one, and Shift adds the next.</summary>
    public virtual int TargetsMost => 0;
    /// <summary>Whether the drag's length, and the bracket keys, stretch it (AR2).</summary>
    public virtual bool Stretches => false;
    /// <summary>The player's own choices that change it, so that it is laid again when one does.</summary>
    public virtual int Choices => 0;
    /// <summary>How far a rotate key turns it, degrees: a pass's 15, or a strip's quarter turn.</summary>
    public virtual double HeadingStep => AttackRunRule.HeadingStep;

    /// <summary>The direction she can join it soonest from where she is.</summary>
    public abstract double SoonestHeading(IntVec3 cell, RunAims aims);
    public abstract PassLayout? Lay(IntVec3 cell, double heading, RunAims aims);
    public abstract void Draw(PassLayout layout, Map map);
    /// <summary>The words written on the map (while the interface is drawn).</summary>
    public abstract void Word(PassLayout layout);
    /// <summary>The label by the mouse.</summary>
    public abstract string Label(PassLayout layout, RunAims aims, int aircraft);
    /// <summary>The way this aircraft has to a line laid for another, cells: who flies first.</summary>
    public virtual double WayTo(PassLayout layout) => layout.Path.Length;
    /// <summary>Gives the order. False where it was refused (and said so).</summary>
    public abstract bool Order(PassLayout layout, RunAims aims, VehiclePawn? ahead);

    protected static string Keys(string key) => key.Translate(KeyBindingDefOf.Designator_RotateLeft.MainKeyLabel.Named("LEFT"),
        KeyBindingDefOf.Designator_RotateRight.MainKeyLabel.Named("RIGHT")).Resolve();
}

/// <summary>An attack run with one weapon, as the placer lays it (AR2, AR4, AR7, AR8).</summary>
public sealed class PlacedAttackRun : PlacedPass
{
    readonly string weaponKey;

    public PlacedAttackRun(CompPhobosFlight flight, string weaponKey) : base(flight) => this.weaponKey = weaponKey;

    RunWeapon? Weapon => AttackRunWeapons.Find(Flight, weaponKey);

    public override bool Ready => Weapon != null;
    public override bool Several => true;
    public override bool TakesTarget => true;
    public override int TargetsMost => Weapon is { Kind: { Targeted: true } kind } weapon ? Math.Min(kind.maxTargets, Math.Max(1, weapon.Rounds)) : 0;
    public override bool Stretches => Weapon is { Kind.Stretches: true };
    public override int Choices => Weapon is { Kind: { } kind } ? (Flight.RunDense ? 1 : 0) + (Flight.BurstOnGround ? 2 : 0) + 4 * (int)Flight.SalvoFor(kind) : 0;

    public override double SoonestHeading(IntVec3 cell, RunAims aims)
    {
        if (Weapon is not { Kind: { } kind } weapon) return 0;
        Vector3 start = cell.ToVector3Shifted();
        double lead = kind.leadInCells - RunPlan.For(Flight, weapon, Flight.RunDense, aims, kind.longestCells, Flight.Pose.Heading).FirstAt;
        return AttackRunRule.SoonestHeading(Flight.Pose, start.x, start.z, lead, Flight.RunRadius(kind), Flight.RunBounds());
    }

    public override PassLayout? Lay(IntVec3 cell, double heading, RunAims aims)
    {
        if (Weapon is not { } weapon) return null;
        Vector3 start = cell.ToVector3Shifted();
        var line = new FlightPose(start.x, start.z, heading);
        // Each guided one has its own target: the line points at the first of them.
        if (weapon.Kind.Targeted)
        {
            if (aims.Targets.Count == 0) return RunLayout.Build(Flight, weapon, line, Flight.RunDense, Flight.Pose, Mark(aims, cell));
            Vector3 first = ReleaseLanding.TargetPoint(aims.Targets[0]);
            return RunLayout.Build(Flight, weapon, new FlightPose(first.x, first.z, heading), Flight.RunDense, Flight.Pose, aims);
        }
        RunLayout layout = RunLayout.Build(Flight, weapon, line, Flight.RunDense, Flight.Pose, aims);
        if (aims.Thing is not { Spawned: true } target) return layout;
        // Laid on a target: the same line, moved back so that its middle lies on the target.
        Vector3 at = target.DrawPos;
        return RunLayout.Build(Flight, weapon, new FlightPose(at.x, at.z, heading).Ahead(-layout.Plan.Middle), Flight.RunDense, Flight.Pose, aims);
    }

    /// <summary>The same with the cell under the mouse as its target, before anything is marked.</summary>
    RunAims Mark(RunAims aims, IntVec3 cell)
    {
        RunAims marked = aims.Copy();
        marked.Targets.Add(PassTargeter.TargetAt(Flight.Vehicle.Map, cell) is { } thing ? new LocalTargetInfo(thing) : new LocalTargetInfo(cell));
        return marked;
    }

    public override void Draw(PassLayout layout, Map map) => AttackRunDrawing.Draw((RunLayout)layout, map);

    public override void Word(PassLayout layout) => AttackRunDrawing.Word((RunLayout)layout);

    public override double WayTo(PassLayout layout) => Weapon is { Kind: { } kind }
        ? AttackRunRule.Join(Flight.Pose, RunLayout.JoinPoint(layout.Line, ((RunLayout)layout).Plan), Flight.RunRadius(kind), Flight.RunBounds()).Length : double.MaxValue;

    public override bool Order(PassLayout layout, RunAims aims, VehiclePawn? ahead)
    {
        if (Weapon is not { } weapon) return false;
        // What was laid with nothing marked was laid on what lay under it.
        if (weapon.Kind.Targeted && aims.Targets.Count == 0)
        {
            aims = aims.Copy();
            foreach (StoreLanding landing in ((RunLayout)layout).Landings) aims.Targets.Add(landing.Target.IsValid ? landing.Target : new LocalTargetInfo(landing.Cell));
        }
        return Flight.OrderRun(weapon, layout.Line, aims, ahead);
    }

    /// <summary>The label by the mouse (the record's "the placer, held to the seven lines"): the kind and weapon, the run's parts by name,
    /// what stops rounds, the warning or the refusal in words, the whole in one last line, and the keys at its foot.</summary>
    public override string Label(PassLayout layout, RunAims aims, int aircraft)
    {
        if (Weapon is not { } weapon) return "";
        var now = (RunLayout)layout;
        PhobosAttackRunKindDef kind = now.Kind;
        NamedArgument units = kind.unitsLabel.Named("UNITS");
        var text = new StringBuilder();
        text.AppendLine("PhobosAttackRun_PlacerTitle".Translate(kind.LabelCap.Named("KIND"), weapon.Label.Named("WEAPON")).Resolve());
        if (now.Burst is { } burst) LargeBurstDrawing.Describe(text, now, burst, Flight);
        else text.AppendLine((now.Plan.Stores ? "PhobosAttackRun_PlacerPartsStores" : "PhobosAttackRun_PlacerParts").Translate(
            Mathf.RoundToInt(kind.leadInCells).Named("LEADIN"), kind.leavesLabel.Named("LEAVES"), Mathf.RoundToInt((float)now.RunOut).Named("RUNOUT")).Resolve());
        if (now.Walls.Count + now.Roofs.Count > 0)
            text.AppendLine((now.Plan.Stores ? "PhobosAttackRun_PlacerStoppedStores" : "PhobosAttackRun_PlacerStopped").Translate(
                now.Walls.Count.Named("WALLS"), now.Roofs.Count.Named("ROOFS")).Resolve());
        if (now.Landings.Count > 0 && now.Landings[0].Bomblets.Count > 0)
        {
            int all = 0, fail = 0;
            foreach (StoreLanding landing in now.Landings)
            {
                all += landing.Bomblets.Count;
                foreach ((IntVec3 _, bool fails, bool _) in landing.Bomblets) fail += fails ? 1 : 0;
            }
            text.AppendLine((fail > 0 ? "PhobosAttackRun_PlacerBombletsFail" : "PhobosAttackRun_PlacerBomblets").Translate(all.Named("COUNT"), fail.Named("FAIL")).Resolve());
        }
        // Framework 0.923.0 (AR39): what her swing would hold back, by the wind and her controls now.
        double onLine = Flight.ShareOnLine(kind);
        if (!kind.Targeted && onLine < 0.995) text.AppendLine("PhobosAttackRun_PlacerOffLine".Translate(((float)(1 - onLine)).ToStringPercent().Named("SHARE")).Resolve());
        if (now.Plan.Wide > 0f)
            text.AppendLine((!now.Plan.Stores ? "PhobosAttackRun_PlacerDark" : now.Plan.ByDark ? "PhobosAttackRun_PlacerDarkStores" : "PhobosAttackRun_PlacerWideStores").Translate(now.Plan.Wide.ToString("0.#").Named("CELLS"), units).Resolve());
        if (kind.shape == RunShape.Fire && now.Plan.StripShare < 0.995f)
            text.AppendLine("PhobosAttackRun_PlacerWeather".Translate(now.Plan.StripShare.ToStringPercent().Named("SHARE")).Resolve());
        if (!now.Path.Inside(Flight.RunBounds())) text.AppendLine("PhobosAttackRun_PlacerEdge".Translate().Resolve());
        if (kind.Targeted) text.AppendLine("PhobosAttackRun_PlacerTargets".Translate(Math.Max(1, aims.Targets.Count).Named("COUNT"), TargetsMost.Named("MOST")).Resolve());
        else if (aims.Thing is { Spawned: true } target) text.AppendLine("PhobosAttackRun_PlacerTarget".Translate(target.LabelShort.Named("TARGET")).Resolve());
        if (aircraft > 1) text.AppendLine("PhobosAttackRun_PlacerSeveral".Translate(aircraft.Named("COUNT")).Resolve());
        if (now.Friends.Count > 0 && now.Burst == null) text.AppendLine("PhobosAttackRun_PlacerFriends".Translate(now.Friends.Count.Named("COUNT")).Resolve());
        if (now.Notice != null) text.AppendLine(now.Notice);
        if (now.Warning != null) text.AppendLine(now.Warning);
        if (now.Refusal != null) text.AppendLine("PhobosAttackRun_PlacerRefused".Translate(now.Refusal.Named("WHY")).Resolve());
        else if (now.Burst != null)
            text.AppendLine("PhobosBurst_LabelWhole".Translate(kind.leavesLabel.Named("LEAVES"), Mathf.CeilToInt((float)now.SecondsToOpen).Named("SECONDS"),
                Mathf.CeilToInt((float)now.SecondsToEnd).Named("TOTAL")).Resolve());
        else
        {
            text.AppendLine((now.Plan.Length >= 1 ? "PhobosAttackRun_PlacerWhole" : "PhobosAttackRun_PlacerWholeOn").Translate(now.Plan.Count.Named("ROUNDS"), units,
                Mathf.RoundToInt((float)now.Plan.Length).Named("CELLS"), now.Friends.Count.Named("FRIENDS"), kind.leavesLabel.Named("LEAVES"),
                Mathf.CeilToInt((float)now.SecondsToOpen).Named("SECONDS"), Mathf.CeilToInt((float)now.SecondsToEnd).Named("TOTAL")).Resolve());
        }
        text.Append(Keys(kind.Targeted ? "PhobosAttackRun_PlacerKeysTargets" : kind.Stretches ? "PhobosAttackRun_PlacerKeysStretch" : "PhobosAttackRun_PlacerKeys"));
        return text.ToString();
    }
}

/// <summary>Where one kind of load comes down on a drop pass: from the first to the last, and how far any of them may stray.</summary>
public readonly record struct DropLanding(ParachuteLoad Kind, int Count, Vector3 First, Vector3 Last, float Scatter);

/// <summary>
/// A drop pass laid out (Framework 0.879.0, slice ar-s5; AR42): the point, the line over the release point upwind of it, the way onto that
/// line, where each kind of load leaves and where it comes down. Built by one function for the placer, the order and the pass as it is drawn
/// in flight. Holds nothing saved. A guided canopy steers itself onto the point, so it is counted and not given a place of its own.
/// </summary>
public sealed class DropLayout : PassLayout
{
    /// <summary>The point the player chose. The base's line starts at the release point.</summary>
    public IntVec3 Cell;
    public List<DropStick> Sticks = new();
    public readonly List<DropLanding> Landings = new();
    public int Guided;
    /// <summary>How far past the last load's place she flies on before she holds, cells.</summary>
    public double RunOn;

    public double FirstLeaves => Sticks.Count == 0 ? 0 : Sticks[0].First;
    public double LastLeaves => Sticks.Count == 0 ? 0 : Sticks[Sticks.Count - 1].Last;
    public double FirstAlong => Path.Length + DropPassRule.LeadInCells;
    public double LastAlong => FirstAlong + LastLeaves - FirstLeaves;
    public double SecondsToFirst => Speed <= 0 ? 0 : FirstAlong / Speed;
    public double SecondsToLast => Speed <= 0 ? 0 : LastAlong / Speed;

    /// <summary>The sticks her load makes now: only what has a parachute, as the drop itself lets go.</summary>
    public static List<DropStick> SticksOf(CompPhobosFlight flight, double speed, out int guided)
    {
        VehiclePawn v = flight.Vehicle;
        PhobosAirdropExtension ext = Airdrop.Ext(v) ?? new PhobosAirdropExtension();
        int people = Math.Min(Airdrop.Jumpers(v).Count(), Airdrop.Count(v, AirdropDefOf.Phobos_PersonnelParachute));
        int bundles = Math.Min(Airdrop.BundlesNeeded(v), Airdrop.CargoChutes(v));
        int vehicles = Math.Min(Math.Min(Airdrop.HeldVehicles(v).Count(h => Airdrop.MayDrop(h, ext)), ext.platforms), Airdrop.Count(v, AirdropDefOf.Phobos_HeavyDropRig));
        guided = Math.Min(bundles, Airdrop.Count(v, AirdropDefOf.Phobos_GuidedCargoParachute));
        return DropPassRule.Sticks(people, 1.0 / Math.Max(1, ext.jumpDoors), bundles, 1.0 / Math.Max(0.1, ext.bundlesPerSecond), vehicles,
            CompPhobosFlight.SecondsPerPlatform, speed);
    }

    /// <summary>Lays a drop pass out from where she is now. A pass already ordered gives the way it flies.</summary>
    public static DropLayout Build(CompPhobosFlight flight, IntVec3 cell, double heading, RunPath? flown = null)
    {
        VehiclePawn vehicle = flight.Vehicle;
        Map map = vehicle.Map;
        var layout = new DropLayout { Cell = cell, Speed = flight.PassSpeed, RunOn = flight.PassRunOn() };
        layout.Sticks = SticksOf(flight, layout.Speed, out layout.Guided);
        ParachuteLoad main = layout.Sticks.Count == 0 ? ParachuteLoad.Person : layout.Sticks[0].Kind;
        Vector3 release = flight.ReleasePoint(cell, main);
        layout.Line = new FlightPose(release.x, release.z, heading);
        layout.Path = flown ?? AttackRunRule.Join(flight.Pose, DropPassRule.JoinPoint(layout.Line, layout.FirstLeaves, flight.RampBehind), flight.PassRadius, flight.RunBounds());
        Vector3 downwind = PhobosWind.Downwind(map);
        float marked = DropZoneMarkers.ScatterShare(map, cell);
        foreach (DropStick stick in layout.Sticks)
        {
            double first = stick.First;
            int count = stick.Count;
            if (stick.Kind == ParachuteLoad.Bundle && layout.Guided > 0)
            {
                // The guided canopies leave first and come down on the point.
                if (count > layout.Guided) first += (stick.Last - stick.First) * layout.Guided / (count - 1);
                count -= layout.Guided;
                if (count <= 0) continue;
            }
            float drift = PhobosParachuteFaller.DriftCells(map, stick.Kind, (float)ParachuteRule.For(stick.Kind).PlannedFeet);
            Vector3 Down(double along)
            {
                FlightPose at = layout.Line.Ahead(along);
                Vector3 p = new Vector3((float)at.X, 0f, (float)at.Z) + downwind * drift;
                return new Vector3(Mathf.Clamp(p.x, 1f, map.Size.x - 1.01f), 0f, Mathf.Clamp(p.z, 1f, map.Size.z - 1.01f));
            }
            layout.Landings.Add(new DropLanding(stick.Kind, count, Down(first), Down(stick.Last), (float)ParachuteRule.ScatterCells(drift) * marked));
        }
        if (flown == null) layout.Refusal = flight.DropPassRefusal(cell) ?? flight.PassFuelRefusal(layout.LastAlong + layout.RunOn, layout.Speed);
        return layout;
    }
}

/// <summary>A parachute drop pass, as the placer lays it: a point, and the way she flies over it.</summary>
public sealed class PlacedDropPass : PlacedPass
{
    public PlacedDropPass(CompPhobosFlight flight) : base(flight)
    {
    }

    public override bool Ready => Airdrop.Ext(Flight.Vehicle) != null;

    public override double SoonestHeading(IntVec3 cell, RunAims aims)
    {
        List<DropStick> sticks = DropLayout.SticksOf(Flight, Flight.PassSpeed, out _);
        if (sticks.Count == 0) return Flight.Pose.Heading;
        Vector3 release = Flight.ReleasePoint(cell, sticks[0].Kind);
        double lead = DropPassRule.LeadInCells - Flight.RampBehind - sticks[0].First;
        return AttackRunRule.SoonestHeading(Flight.Pose, release.x, release.z, lead, Flight.PassRadius, Flight.RunBounds());
    }

    public override PassLayout? Lay(IntVec3 cell, double heading, RunAims aims) =>
        cell.InBounds(Flight.Vehicle.Map) ? DropLayout.Build(Flight, cell, heading) : null;

    public override void Draw(PassLayout layout, Map map) => AttackRunDrawing.Draw((DropLayout)layout);

    public override void Word(PassLayout layout) => AttackRunDrawing.Word((DropLayout)layout);

    public override bool Order(PassLayout layout, RunAims aims, VehiclePawn? ahead)
    {
        var now = (DropLayout)layout;
        return Flight.DropPass(now.Cell, now.Line.Heading);
    }

    public override string Label(PassLayout layout, RunAims aims, int aircraft)
    {
        var now = (DropLayout)layout;
        VehiclePawn v = Flight.Vehicle;
        var text = new StringBuilder();
        text.AppendLine("PhobosAirdrop_PlacerTitle".Translate(v.LabelShort.Named("VEHICLE")).Resolve());
        if (now.Refusal != null) text.AppendLine("PhobosAttackRun_PlacerRefused".Translate(now.Refusal.Named("WHY")).Resolve());
        else if (now.Sticks.Count > 0)
        {
            ParachuteLoad main = now.Sticks[0].Kind;
            float feet = (float)ParachuteRule.For(main).PlannedFeet;
            Airdrop.Refusal(v, out string summary);
            if (!summary.NullOrEmpty()) text.AppendLine(summary);
            text.AppendLine(AirdropTargeter.WindWords(v.Map, main, feet));
            foreach (string warning in AirdropTargeter.Warnings(v.Map, main, feet)) text.AppendLine(warning);
            if (now.Guided > 0) text.AppendLine("PhobosAirdrop_PlacerGuided".Translate(now.Guided.Named("COUNT")).Resolve());
            if (!now.Path.Inside(Flight.RunBounds())) text.AppendLine("PhobosAttackRun_PlacerEdge".Translate().Resolve());
            text.AppendLine("PhobosAirdrop_PlacerWhole".Translate(Mathf.CeilToInt((float)now.SecondsToFirst).Named("SECONDS"),
                Mathf.CeilToInt((float)now.SecondsToLast).Named("TOTAL"), Mathf.RoundToInt((float)now.RunOn).Named("RUNON")).Resolve());
        }
        text.Append(Keys("PhobosAirdrop_PlacerKeys"));
        return text.ToString();
    }
}

/// <summary>
/// A landing on a strip laid out (Framework 0.968.0; docs/development/aeroplane-flight.md, PF12): the strip's start and line, the straight
/// final before it, the way onto the final from where she is, and the strip's cells. Holds nothing saved.
/// </summary>
public sealed class LandingLayout : PassLayout
{
    public IntVec3 Cell;
    public Rot4 Rot;
    public double FinalCells;
    public int RollCells;
    public readonly List<IntVec3> Strip = new();
    /// <summary>The first cell of the strip that will not do, where one will not.</summary>
    public IntVec3 BlockedAt = IntVec3.Invalid;
    /// <summary>How many aircraft would go before her on it (PF13).</summary>
    public int Ahead;
    /// <summary>Something tall beside it, which makes the landing steeper and slower (HM419).</summary>
    public Thing? Tall;

    public double SecondsToStrip => Speed <= 0 ? 0 : (Path.Length + FinalCells) / Speed;
}

/// <summary>
/// A landing along a strip, as the placer lays it (PF12): for an aircraft that cannot hover, <b>Land here</b> shows the strip and the whole
/// way in to it, green where it may land and red where it may not. A strip faces one of four ways, so the rotate keys turn it a quarter.
/// </summary>
public sealed class PlacedLanding : PlacedPass
{
    public PlacedLanding(CompPhobosFlight flight) : base(flight)
    {
    }

    public override bool Ready => Flight.LandRefusal() == null;
    public override double HeadingStep => 90;

    static Rot4 Facing(double heading) => Rot4.FromAngleFlat((float)heading);

    /// <summary>The way a strip here should face: of the four, one that is clear before one that is not, and then the shortest way in.</summary>
    public override double SoonestHeading(IntVec3 cell, RunAims aims)
    {
        VehiclePawn v = Flight.Vehicle;
        int roll = Flight.Props.LandingRollCells;
        double best = Flight.Pose.Heading, least = double.PositiveInfinity;
        for (int i = 0; i < 4; i++)
        {
            var rot = new Rot4(i);
            bool clear = FlightRules.StripRefusal(v, cell, rot, roll, Flight.Props.needsBuiltFloor, out _, waits: true) == null;
            RunPath way = Flight.ApproachTo(cell, rot, out _, out double final);
            double cost = way.Length + final + (clear ? 0 : 1e6);
            if (cost >= least) continue;
            (best, least) = (rot.AsAngle, cost);
        }
        return best;
    }

    public override PassLayout? Lay(IntVec3 cell, double heading, RunAims aims)
    {
        VehiclePawn v = Flight.Vehicle;
        Map map = v.Map;
        if (!cell.InBounds(map)) return null;
        Rot4 rot = Facing(heading);
        var layout = new LandingLayout { Cell = cell, Rot = rot, RollCells = Flight.Props.LandingRollCells, Speed = Flight.ApproachSpeedAt(cell, rot) };
        layout.Path = Flight.ApproachTo(cell, rot, out layout.Line, out layout.FinalCells);
        foreach (IntVec3 c in FlightRules.StripCells(v, cell, rot, layout.RollCells))
        {
            if (c.InBounds(map)) layout.Strip.Add(c);
        }
        layout.Refusal = Flight.LandRefusal(cell, rot);
        if (layout.Refusal != null) FlightRules.StripRefusal(v, cell, rot, layout.RollCells, Flight.Props.needsBuiltFloor, out layout.BlockedAt, waits: true);
        else layout.Ahead = Flight.AheadIfAsked(cell, rot);
        layout.Tall = Flight.TallBeside(cell, rot);
        return layout;
    }

    public override void Draw(PassLayout layout, Map map) => AttackRunDrawing.Draw((LandingLayout)layout, map);

    public override void Word(PassLayout layout) => AttackRunDrawing.Word((LandingLayout)layout);

    public override bool Order(PassLayout layout, RunAims aims, VehiclePawn? ahead)
    {
        var now = (LandingLayout)layout;
        if (Flight.LandRefusal(now.Cell, now.Rot) != null) return false;
        Flight.Land(now.Cell, now.Rot);
        return true;
    }

    public override string Label(PassLayout layout, RunAims aims, int aircraft)
    {
        var now = (LandingLayout)layout;
        var text = new StringBuilder();
        text.AppendLine("PhobosFlight_PlacerLandTitle".Translate(Flight.Vehicle.LabelShort.Named("VEHICLE")).Resolve());
        if (now.Refusal != null) text.AppendLine(now.Refusal);
        else
        {
            text.AppendLine("PhobosFlight_PlacerLandWay".Translate(Mathf.RoundToInt((float)now.FinalCells).Named("FINAL"), now.RollCells.Named("ROLL"),
                Mathf.CeilToInt((float)now.SecondsToStrip).Named("SECONDS")).Resolve());
            if (now.Ahead > 0) text.AppendLine("PhobosFlight_PlacerLandTurn".Translate((now.Ahead + 1).Named("NUMBER")).Resolve());
            if (!now.Path.Inside(Flight.RunBounds())) text.AppendLine("PhobosFlight_PlacerLandEdge".Translate().Resolve());
            if (now.Tall != null) text.AppendLine(TallNear.BesideWords(now.Tall));
        }
        text.Append(Keys("PhobosFlight_PlacerLandKeys"));
        return text.ToString();
    }
}
