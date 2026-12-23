using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// An attack run under way (Framework 0.876.0; docs/development/aircraft-attack-runs.md, AR13): what was ordered and how far it has got,
/// saved with the aircraft. An overlay on ordinary forward flight, as a drop pass is, and never a flight state of its own.
/// </summary>
public class AttackRun : IExposable
{
    /// <summary>The weapon, by its key (a Vehicle Framework turret's, or the practice gun's), and its kind.</summary>
    public string weaponKey = "";
    public PhobosAttackRunKindDef? kind;
    /// <summary>The line on the ground: where it starts and the way it points.</summary>
    public float lineX, lineZ, lineHeading;
    /// <summary>The rounds this pass was planned for and the length they are spread over (the plan, so it is drawn as ordered).</summary>
    public int rounds;
    public float length;
    /// <summary>Rounds fired, and rounds held back because she was outside the kind's limits (they stay aboard).</summary>
    public int fired, held;
    /// <summary>The way onto the line, as it was laid: where it starts, its radius, its two turns and the straight between.</summary>
    public float pathX, pathZ, pathHeading, pathRadius, pathFirst, pathStraight, pathLast;
    public int pathFirstTurn, pathLastTurn;
    /// <summary>How far along the way she is, cells.</summary>
    public float along;
    /// <summary>Whether she is on the line yet (the friends in it are counted once more as she rolls out, AR7).</summary>
    public bool onLine;
    /// <summary>Our own in the shape when it was ordered.</summary>
    public int friendsAtOrder;
    /// <summary>A run laid on a target (AR14): the target, and whether its place is fixed yet.</summary>
    public Thing? target;
    public bool targetFixed;
    /// <summary>The circle she goes back to; none where she was not circling.</summary>
    public float homeX = float.NaN, homeZ = float.NaN;
    /// <summary>Several aircraft on one run (AR8): the one ahead of her, and whether she still waits her turn.</summary>
    public VehiclePawn? ahead;
    public bool waiting;
    /// <summary>Passes flown on this order.</summary>
    public int passes;

    public FlightPose Line => new(lineX, lineZ, lineHeading);
    public GunLinePlan Plan => new(rounds, length);
    public RunPath Path => new(new FlightPose(pathX, pathZ, pathHeading), pathRadius, pathFirstTurn, pathFirst, pathStraight, pathLastTurn, pathLast);

    public void SetPath(RunPath path)
    {
        (pathX, pathZ, pathHeading, pathRadius) = ((float)path.Start.X, (float)path.Start.Z, (float)path.Start.Heading, (float)path.Radius);
        (pathFirstTurn, pathFirst, pathStraight, pathLastTurn, pathLast) = (path.FirstTurn, (float)path.First, (float)path.Straight, path.LastTurn, (float)path.Last);
        along = 0f;
        onLine = false;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref weaponKey, "weaponKey", "");
        Scribe_Defs.Look(ref kind, "kind");
        Scribe_Values.Look(ref lineX, "lineX");
        Scribe_Values.Look(ref lineZ, "lineZ");
        Scribe_Values.Look(ref lineHeading, "lineHeading");
        Scribe_Values.Look(ref rounds, "rounds");
        Scribe_Values.Look(ref length, "length");
        Scribe_Values.Look(ref fired, "fired");
        Scribe_Values.Look(ref held, "held");
        Scribe_Values.Look(ref pathX, "pathX");
        Scribe_Values.Look(ref pathZ, "pathZ");
        Scribe_Values.Look(ref pathHeading, "pathHeading");
        Scribe_Values.Look(ref pathRadius, "pathRadius", 1f);
        Scribe_Values.Look(ref pathFirst, "pathFirst");
        Scribe_Values.Look(ref pathStraight, "pathStraight");
        Scribe_Values.Look(ref pathLast, "pathLast");
        Scribe_Values.Look(ref pathFirstTurn, "pathFirstTurn");
        Scribe_Values.Look(ref pathLastTurn, "pathLastTurn");
        Scribe_Values.Look(ref along, "along");
        Scribe_Values.Look(ref onLine, "onLine");
        Scribe_Values.Look(ref friendsAtOrder, "friendsAtOrder");
        Scribe_References.Look(ref target, "target");
        Scribe_Values.Look(ref targetFixed, "targetFixed");
        Scribe_Values.Look(ref homeX, "homeX", float.NaN);
        Scribe_Values.Look(ref homeZ, "homeZ", float.NaN);
        Scribe_References.Look(ref ahead, "ahead");
        Scribe_Values.Look(ref waiting, "waiting");
        Scribe_Values.Look(ref passes, "passes");
    }
}

/// <summary>Why a run ended.</summary>
public enum RunEnd
{
    /// <summary>Flown to its end.</summary>
    Done,
    /// <summary>The player's Break off.</summary>
    BrokenOff,
    /// <summary>Another order took its place; that order says what she does next.</summary>
    Order,
    /// <summary>Her fuel reached what she keeps back.</summary>
    Bingo,
    /// <summary>The weapon is empty or out of action.</summary>
    Empty,
    /// <summary>She is coming down, landed or gone: nothing to say or do.</summary>
    Quiet,
}

/// <summary>What a run's fuel check reads: what a second of the run burns, what she keeps back, and what is aboard.</summary>
public readonly record struct RunFuelFigures(double RunPerSecond, double Reserve, double Aboard);

/// <summary>
/// Attack runs (Framework 0.876.0, slice ar-s1; docs/development/aircraft-attack-runs.md, AR1 to AR19): an aircraft flies a line the player
/// laid, firing a weapon along it. While a run is flown she is in ordinary forward flight, steered along the run's own path instead of at a
/// point; that path may leave the map (AR9), which nothing else of hers does.
/// </summary>
public partial class CompPhobosFlight
{
    AttackRun? run;
    // The player's choices for her runs, kept between runs.
    bool runDense = true, runAgain;
    // The practice gun a dev action fits: whether it is aboard, and its rounds.
    bool practiceGun;
    int practiceRounds;
    // Derived, not saved: the run laid out for drawing, built when first asked for after an order or a load.
    RunLayout? runLayout;

    public AttackRun? Run => run;
    /// <summary>Whether she is flying a run now (not waiting her turn for one).</summary>
    public bool OnRun => run is { waiting: false };
    public bool RunDense => runDense;
    public bool RunAgain => runAgain;
    public bool PracticeGunFitted => practiceGun;
    public int PracticeRounds => practiceRounds;
    public FlightPose Pose => new(x, z, heading);

    /// <summary>
    /// The flight phase her engines are in on a run, where her flight profile lists the kind's; null otherwise, and she flies it as forward
    /// flight (AR13).
    /// </summary>
    public string? RunFuelPhase => run is { waiting: false, kind: { } kind } && Profile?.Phase(kind.fuelPhase) != null ? kind.fuelPhase : null;

    /// <summary>Whether her true place is beyond the map's edge (AR9): nothing on the map can reach her there.</summary>
    public bool BeyondEdge
    {
        get
        {
            if (!Airborne || Vehicle.Map is not { } map) return false;
            return x < 0f || z < 0f || x >= map.Size.x || z >= map.Size.z;
        }
    }

    void ExposeRun()
    {
        Scribe_Deep.Look(ref run, "PhobosFlight_AttackRun");
        Scribe_Values.Look(ref runDense, "PhobosFlight_RunDense", true);
        Scribe_Values.Look(ref runAgain, "PhobosFlight_RunAgain", false);
        Scribe_Values.Look(ref practiceGun, "PhobosFlight_PracticeGun", false);
        Scribe_Values.Look(ref practiceRounds, "PhobosFlight_PracticeRounds", 0);
        if (Scribe.mode == LoadSaveMode.PostLoadInit && run is { kind: null }) run = null;
    }

    // ---- The player's choices ----

    public void SetRunDense(bool dense) => runDense = dense;
    public void SetRunAgain(bool again) => runAgain = again;

    /// <summary>Fits the practice gun with so many rounds, or takes it off with none (a dev action's; see the kit's guide).</summary>
    public void FitPracticeGun(int rounds)
    {
        practiceGun = rounds > 0;
        practiceRounds = Math.Max(0, rounds);
        if (!practiceGun && run is { weaponKey: RunWeapon.PracticeKey }) EndRun(RunEnd.Empty);
    }

    public void TakePracticeRound() => practiceRounds = Math.Max(0, practiceRounds - 1);

    // ---- Figures the layout and the flight share ----

    /// <summary>Her speed on a run of this kind, cells a second, under her load.</summary>
    public double RunSpeed(PhobosAttackRunKindDef kind) => Props.speedCellsPerSecond * kind.speedShare * LoadSpeedShare;

    /// <summary>The radius she joins a line at.</summary>
    public double RunRadius(PhobosAttackRunKindDef kind) => AttackRunRule.JoinRadius(RunSpeed(kind), Props.turnDegreesPerSecond);

    /// <summary>The part of the map her centre is held inside when nothing takes her over its edge.</summary>
    public FlightBounds RunBounds()
    {
        (float ex, float ez) = EdgeBounds();
        IntVec3 size = Vehicle.Map.Size;
        return new FlightBounds(ex, size.x - ex, ez, size.z - ez);
    }

    bool InsideBounds(float px, float pz) => RunBounds().Contains(px, pz);

    /// <summary>The fuel a run of this kind is judged by; null for an aircraft that burns none.</summary>
    public RunFuelFigures? RunFuel(PhobosAttackRunKindDef kind)
    {
        VehiclePawn v = Vehicle;
        if (v.CompFueledTravel is not { } fuel) return null;
        Powertrain? train = CompPhobosVehicleSystems.Of(v)?.Powertrain;
        double forward = train?.MapFuelPerSecond(v, PhaseReader_OwnFlight.Forward) ?? fuel.ConsumptionRatePerTickRaw * TicksPerSecond;
        double onRun = Profile?.Phase(kind.fuelPhase) != null ? train!.MapFuelPerSecond(v, kind.fuelPhase) : forward;
        return new RunFuelFigures(onRun, forward * kind.fuelReserveSeconds, fuel.Fuel);
    }

    // ---- Refusals ----

    /// <summary>Why she may not fly a run with this weapon now, before any line is laid, or null (AR1: the button is greyed with this).</summary>
    public string? RunRefusal(RunWeapon weapon)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (!Airborne) return "PhobosAttackRun_RefuseOnGround".Translate(who).Resolve();
        if (LinesOutRefusal() is { } lines) return lines;
        if (!FlightStates.Steady(state)) return "PhobosFlight_RefuseNotFlying".Translate(who).Resolve();
        if (Dropping) return "PhobosAirdrop_RefuseBusy".Translate(who).Resolve();
        if (!v.HasEnoughOperators) return "PhobosFlight_RefuseCrew".Translate(who).Resolve();
        if (v.GetComp<CompPhobosSling>() is { Load: { } load }) return "PhobosAttackRun_RefuseLoad".Translate(who, load.LabelShort.Named("LOAD")).Resolve();
        return weapon.Refusal();
    }

    // ---- Orders ----

    /// <summary>
    /// Orders a run along a line (AR7: with no question, whoever of ours is in it). <paramref name="target"/> is the thing it was laid on, if
    /// any (AR14); <paramref name="ahead"/> the aircraft that flies the same run before her (AR8). False, with the reason said, where refused.
    /// </summary>
    public bool OrderRun(RunWeapon weapon, FlightPose line, Thing? target = null, VehiclePawn? ahead = null)
    {
        VehiclePawn v = Vehicle;
        string? refused = RunRefusal(weapon);
        RunLayout? layout = refused == null ? RunLayout.Build(this, weapon, line, runDense, Pose) : null;
        refused ??= layout!.Refusal;
        if (refused != null)
        {
            Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        CancelDeparture();
        if (run != null) EndRun(RunEnd.Order);
        run = new AttackRun
        {
            weaponKey = weapon.Key, kind = weapon.Kind, lineX = (float)line.X, lineZ = (float)line.Z, lineHeading = (float)line.Heading,
            rounds = layout!.Plan.Rounds, length = (float)layout.Plan.Length, friendsAtOrder = layout.Friends.Count, target = target,
            targetFixed = target == null, ahead = ahead, waiting = ahead != null,
        };
        if (state == FlightState.Orbit) (run.homeX, run.homeZ) = (orbitX, orbitZ);
        run.SetPath(layout.Path);
        runLayout = null;
        if (!run.waiting) BeginRunFlight();
        Seen.Note("aircraft.attack-run-ordered", v, variant: run.waiting ? "waiting" : "first",
            values: new List<KeyValuePair<string, double>> { new("rounds", run.rounds), new("cells", run.length), new("friends", run.friendsAtOrder) });
        if (v.Faction == Faction.OfPlayer)
        {
            string key = run.waiting ? "PhobosAttackRun_MsgOrderedAfter" : "PhobosAttackRun_MsgOrdered";
            Messages.Message(key == "PhobosAttackRun_MsgOrderedAfter"
                ? "PhobosAttackRun_MsgOrderedAfter".Translate(v.LabelShort.Named("VEHICLE"), weapon.Label.Named("WEAPON"), ahead!.LabelShort.Named("AHEAD")).Resolve()
                : "PhobosAttackRun_MsgOrdered".Translate(v.LabelShort.Named("VEHICLE"), weapon.Label.Named("WEAPON"), run.rounds.Named("ROUNDS"),
                    Mathf.RoundToInt(run.length).Named("CELLS")).Resolve(), v, MessageTypeDefOf.SilentInput, historical: false);
        }
        return true;
    }

    /// <summary>She leaves what she was doing and flies the way onto the line.</summary>
    void BeginRunFlight()
    {
        landCell = IntVec3.Invalid;
        landRolling = false;
        LeaveOrbit();
        ClearTarget();
        if (state == FlightState.Hover) state = FlightState.Moving;
        run!.waiting = false;
    }

    /// <summary>Why she cannot break off, or null.</summary>
    public string? BreakOffRefusal() => run == null ? "PhobosAttackRun_RefuseNoRun".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve() : null;

    /// <summary>Ends her run at once (AR12); a shell already on its way still lands.</summary>
    public void BreakOff()
    {
        if (BreakOffRefusal() is { } refused)
        {
            Messages.Message(refused, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        EndRun(RunEnd.BrokenOff);
    }

    /// <summary>Ends a run. After one flown out, broken off, out of fuel or out of rounds she goes back to her circle, or holds where she can.</summary>
    void EndRun(RunEnd why)
    {
        if (run is not { } ended) return;
        VehiclePawn v = Vehicle;
        bool flying = !ended.waiting;
        run = null;
        runLayout = null;
        if (why != RunEnd.Quiet && Seen.Wants("aircraft.attack-run-ended", v))
        {
            Seen.Note("aircraft.attack-run-ended", v, variant: why.ToString(),
                values: new List<KeyValuePair<string, double>> { new("fired", ended.fired), new("held", ended.held), new("passes", ended.passes) });
        }
        if (why is RunEnd.Quiet or RunEnd.Order || !v.Spawned || !Airborne) return;
        if (v.Faction == Faction.OfPlayer)
        {
            NamedArgument who = v.LabelShort.Named("VEHICLE");
            string text = why switch
            {
                RunEnd.BrokenOff => "PhobosAttackRun_MsgBrokenOff".Translate(who).Resolve(),
                RunEnd.Bingo => "PhobosAttackRun_MsgBingo".Translate(who).Resolve(),
                RunEnd.Empty => "PhobosAttackRun_MsgEmpty".Translate(who).Resolve(),
                _ => "PhobosAttackRun_MsgDone".Translate(who, ended.fired.Named("FIRED"), ended.held.Named("HELD")).Resolve(),
            };
            Messages.Message(text, v, why == RunEnd.Bingo ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.SilentInput, historical: false);
        }
        if (!flying || state != FlightState.Moving) return;
        if (!float.IsNaN(ended.homeX))
        {
            BeginOrbit(ended.homeX, ended.homeZ);
            return;
        }
        if (hold != FlightHold.Hover && InsideBounds(x, z)) return;    // one that cannot hover circles on from her course
        double stop = speed * speed / (2 * Props.accelerationCellsPerSecond);
        double rad = heading * Math.PI / 180;
        (targetX, targetZ) = Clamped((float)(x + Math.Sin(rad) * stop), (float)(z + Math.Cos(rad) * stop));
    }

    // ---- Each tick on a run ----

    /// <summary>One tick along the run's path: steer, move (over the map's edge where the path goes), come down to the run's height and climb
    /// back after, and fire what is due.</summary>
    void RunStep(float dt)
    {
        AttackRun r = run!;
        PhobosAttackRunKindDef kind = r.kind!;
        RunPath path = r.Path;
        speed = (float)FlightPathRule.NextSpeed(speed, 1e6, RunSpeed(kind), Props.accelerationCellsPerSecond, dt);
        (double along, double turned) = AttackRunRule.Steer(path, r.along, Pose, speed, Props.turnDegreesPerSecond * dt);
        r.along = (float)along;
        heading = (float)turned;
        double rad = heading * Math.PI / 180;
        x += (float)Math.Sin(rad) * speed * dt;
        z += (float)Math.Cos(rad) * speed * dt;

        double open = path.Length + kind.leadInCells, close = open + r.length;
        // Down to the run's height in time for the line, and up again once she is past its end.
        float low = Mathf.Clamp01(kind.heightMetres / Props.flightHeightMetres);
        double descent = speed * Props.descentSeconds * (1f - low);
        if (along >= path.Length - descent && along < close + kind.aimAheadCells) climb = Mathf.Max(low, climb - dt / Props.descentSeconds);
        else if (climb < 1f) climb = Mathf.Min(1f, climb + dt / Props.climbSeconds);

        if (!r.targetFixed && along >= path.First + path.Straight) FixRunTarget(r, kind);
        if (!r.onLine && along >= path.Length)
        {
            r.onLine = true;
            RecountFriends(r);
        }
        if (r.onLine && r.fired + r.held < r.rounds) FireDue(r, kind);
        SyncPosition();
        if (BeyondEdge && Seen.Wants("aircraft.attack-run-beyond-edge", Vehicle)) Seen.Note("aircraft.attack-run-beyond-edge", Vehicle);
        // Firing may have ended the run (the weapon out of action); only a run still hers is flown out.
        if (run == r && along >= close + kind.runOutCells) PassFlown(r);
    }

    /// <summary>Fires every round now due (AR10, AR19): each lands where the plan puts it, if she is inside the kind's limits; else it is held.</summary>
    void FireDue(AttackRun r, PhobosAttackRunKindDef kind)
    {
        FlightPose line = r.Line;
        GunLinePlan plan = r.Plan;
        int due = plan.Due(AttackRunRule.OnLine(line, x, z).Along + kind.aimAheadCells);
        if (r.fired + r.held >= due) return;
        VehiclePawn v = Vehicle;
        RunWeapon? weapon = AttackRunWeapons.Find(this, r.weaponKey);
        if (weapon == null || weapon.Refusal() != null)
        {
            EndRun(RunEnd.Empty);
            return;
        }
        bool may = AttackRunRule.MayFire(line, Pose, kind.maxDegreesOff, kind.maxCellsAside);
        float height = GunLineLanding.HeightCells(this, kind);
        while (r.fired + r.held < due)
        {
            int round = r.fired + r.held;
            if (!may || weapon.Rounds <= 0)
            {
                r.held++;
                continue;
            }
            GunLineLanding.Fire(v, weapon, GunLineLanding.Where(v.Map, line, plan, kind, height, round), line, kind, height);
            weapon.Take();
            if (r.fired % AttackRunFigures.SoundEveryRounds == 0) GunLineLanding.SoundAndFlash(v, weapon, new Vector3(x, 0f, z));
            r.fired++;
        }
        if (Seen.Wants("aircraft.attack-run-fired", v, variant: may ? "fired" : "held"))
        {
            Seen.Note("aircraft.attack-run-fired", v, variant: may ? "fired" : "held",
                values: new List<KeyValuePair<string, double>> { new("degreesOff", Math.Abs(FlightPathRule.Turn(heading, line.Heading))) });
        }
    }

    /// <summary>A run laid on a target is fixed as she starts her last turn (AR14): the line is moved to where the target is now, if she can
    /// still roll out on it without a longer way round; else it stays where it was laid.</summary>
    void FixRunTarget(AttackRun r, PhobosAttackRunKindDef kind)
    {
        r.targetFixed = true;
        if (r.target is not { Spawned: true } target || target.Map != Vehicle.Map) return;
        Vector3 at = target.DrawPos;
        FlightPose line = new FlightPose(at.x, at.z, r.lineHeading).Ahead(-r.length / 2);
        if (!GunLineLanding.CellAt(line.X, line.Z).InBounds(Vehicle.Map)) return;
        RunPath old = r.Path;
        RunPath path = AttackRunRule.Join(Pose, RunLayout.JoinPoint(line, kind), old.Radius, RunBounds());
        // A fresh way from here that is no longer than what was left of the old one, give or take her own width of error.
        if (path.Length > old.Length - r.along + AttackRunRule.HeadingStep) return;
        (r.lineX, r.lineZ) = ((float)line.X, (float)line.Z);
        r.SetPath(path);
        runLayout = null;
        Seen.Note("aircraft.attack-run-target-fixed", Vehicle);
    }

    /// <summary>As she rolls out on the line, our own in the shape are counted again, and she says so if there are more (AR7).</summary>
    void RecountFriends(AttackRun r)
    {
        VehiclePawn v = Vehicle;
        if (v.Faction != Faction.OfPlayer || AttackRunWeapons.Find(this, r.weaponKey) is not { } weapon) return;
        runLayout = null;
        int now = RunLayoutNow(weapon)?.Friends.Count ?? 0;
        if (now <= r.friendsAtOrder) return;
        Messages.Message("PhobosAttackRun_MsgMoreFriends".Translate(v.LabelShort.Named("VEHICLE"), now.Named("NOW"), r.friendsAtOrder.Named("BEFORE")).Resolve(),
            v, MessageTypeDefOf.ThreatSmall, historical: false);
        Seen.Note("aircraft.attack-run-more-friends", v, values: new List<KeyValuePair<string, double>> { new("now", now), new("before", r.friendsAtOrder) });
    }

    /// <summary>The pass is flown out: round again where the player ticked it and she still can (AR11), else done.</summary>
    void PassFlown(AttackRun r)
    {
        r.passes++;
        RunWeapon? weapon = AttackRunWeapons.Find(this, r.weaponKey);
        if (!runAgain || weapon == null || weapon.Refusal() != null)
        {
            EndRun(weapon != null && weapon.Rounds <= 0 ? RunEnd.Empty : RunEnd.Done);
            return;
        }
        RunLayout again = RunLayout.Build(this, weapon, r.Line, runDense, Pose);
        if (again.Refusal != null)
        {
            EndRun(RunEnd.Done);
            return;
        }
        (r.rounds, r.length, r.fired, r.held) = (again.Plan.Rounds, (float)again.Plan.Length, 0, 0);
        r.SetPath(again.Path);
        runLayout = null;
        if (Seen.Wants("aircraft.attack-run-again", Vehicle)) Seen.Note("aircraft.attack-run-again", Vehicle, values: new List<KeyValuePair<string, double>> { new("pass", r.passes) });
    }

    /// <summary>
    /// Once a second with a run ordered: bingo fuel ends it (AR11, AR12); an aircraft waiting her turn starts her way in once the one ahead
    /// will be off the line, and a gap gone, before she reaches it (AR8).
    /// </summary>
    void RunLook()
    {
        AttackRun r = run!;
        PhobosAttackRunKindDef kind = r.kind!;
        VehiclePawn v = Vehicle;
        if (RunFuel(kind) is { } fuel && fuel.Aboard <= fuel.Reserve)
        {
            EndRun(RunEnd.Bingo);
            return;
        }
        if (!r.waiting) return;
        if (!FlightStates.Steady(state) || AttackRunWeapons.Find(this, r.weaponKey) is not { } weapon || weapon.Refusal() != null)
        {
            EndRun(RunEnd.Empty);
            return;
        }
        double aheadClears = 0;
        if (r.ahead is { Spawned: true } other && other.Map == v.Map && FlightRegistry.Get(other) is { run: { waiting: false, kind: { } otherKind } theirs } their)
        {
            RunPath path = theirs.Path;
            double clear = path.Length + otherKind.leadInCells + theirs.length + otherKind.aimAheadCells;
            aheadClears = Math.Max(0, clear - theirs.along) / Math.Max(0.1, their.RunSpeed(otherKind));
        }
        else if (r.ahead is { Spawned: true } still && FlightRegistry.Get(still) is { run.waiting: true }) return;    // the one ahead still waits her own turn
        RunPath mine = AttackRunRule.Join(Pose, RunLayout.JoinPoint(r.Line, kind), RunRadius(kind), RunBounds());
        double onLine = mine.Length / Math.Max(0.1, RunSpeed(kind));
        if (!AttackRunRule.MayFollow(aheadClears, onLine, kind.gapSeconds)) return;
        if (state == FlightState.Orbit) (r.homeX, r.homeZ) = (orbitX, orbitZ);
        r.SetPath(mine);
        runLayout = null;
        BeginRunFlight();
        Seen.Note("aircraft.attack-run-followed", v, values: new List<KeyValuePair<string, double>> { new("aheadClears", aheadClears), new("onLine", onLine) });
    }

    // ---- For drawing and text ----

    /// <summary>The run under way laid out as it was ordered, for drawing (built once after an order, a new pass or a load); null without one.</summary>
    public RunLayout? RunLayoutNow(RunWeapon? weapon = null)
    {
        if (run is not { kind: not null } r) return null;
        if (runLayout != null) return runLayout;
        weapon ??= AttackRunWeapons.Find(this, r.weaponKey);
        if (weapon == null) return null;
        return runLayout = RunLayout.Build(this, weapon, r.Line, runDense, Pose, r.Plan, r.Path, judge: false);
    }

    /// <summary>What she is doing on her run, for her inspect text; null without one.</summary>
    public string? RunInspect()
    {
        if (run is not { kind: { } kind } r) return null;
        string weapon = AttackRunWeapons.Find(this, r.weaponKey)?.Label ?? kind.label;
        if (r.waiting) return "PhobosAttackRun_InspectWaiting".Translate(weapon.Named("WEAPON")).Resolve();
        RunPath path = r.Path;
        double open = path.Length + kind.leadInCells;
        string line;
        if (r.along < open)
        {
            int seconds = Mathf.CeilToInt((float)((open - r.along) / Math.Max(0.1, RunSpeed(kind))));
            line = "PhobosAttackRun_InspectJoining".Translate(weapon.Named("WEAPON"), kind.leavesLabel.Named("LEAVES"), seconds.Named("SECONDS")).Resolve();
        }
        else line = "PhobosAttackRun_InspectFiring".Translate(weapon.Named("WEAPON"), r.fired.Named("FIRED"), r.rounds.Named("ROUNDS"), r.held.Named("HELD")).Resolve();
        return BeyondEdge ? line + "\n" + "PhobosAttackRun_InspectBeyondEdge".Translate().Resolve() : line;
    }
}
