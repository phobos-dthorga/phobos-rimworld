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
    /// <summary>What this pass was planned to fire and the length it is spread over (the plan, so it is drawn as ordered).</summary>
    public int rounds;
    public float length;
    /// <summary>For things she lets go of (Framework 0.919.0): each as planned, and what the plan fixed for them all.</summary>
    public List<PlannedDrop> drops = new();
    public bool falls, duds;
    public float stripShare = 1f;
    /// <summary>How far from its mark each may land, for the dark this pass was planned in (Framework 0.947.0, AR48).</summary>
    public float wide;
    /// <summary>A heavy bomb's: whether it bursts on the ground, and how far the wind the crew last read carries it, cells east and north (Framework 0.962.0).</summary>
    public bool onGround;
    public float windX, windZ;
    /// <summary>The targets it was laid on, one for each guided thing, and how far each way the player stretched a stick.</summary>
    public List<LocalTargetInfo> aims = new();
    public float stretch;
    /// <summary>The tick the last one left.</summary>
    public int lastLeft = -9999;
    /// <summary>Fired or let go, and held back because she was outside the kind's limits (they stay aboard).</summary>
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
    /// <summary>A run laid on a target (AR14): the target, and whether its place is fixed yet; for a heavy bomb, whether the wind has been read for the last time.</summary>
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

    // Not saved: the plan put together from the figures above, made again when they change.
    RunPlan? plan;
    public RunPlan Plan => plan ??= new RunPlan(kind!, drops.Count > 0 ? default : new GunLinePlan(rounds, length), drops, falls, duds, stripShare, wide)
    {
        OnGround = onGround, WindX = windX, WindZ = windZ,
    };

    public void SetPlan(RunPlan laid)
    {
        (rounds, length, drops, falls, duds, stripShare, wide) = (laid.Count, (float)laid.Length, laid.Drops, laid.Falls, laid.Duds, laid.StripShare, laid.Wide);
        (onGround, windX, windZ) = (laid.OnGround, laid.WindX, laid.WindZ);
        plan = laid;
    }

    /// <summary>What it was laid on, for laying it out again. Worked out from the saved targets each time it is asked for.</summary>
    public RunAims Aims
    {
        get
        {
            var copy = new RunAims { Stretch = stretch };
            copy.Targets.AddRange(aims);
            return copy;
        }
    }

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
        Scribe_Collections.Look(ref drops, "drops", LookMode.Deep);
        Scribe_Values.Look(ref falls, "falls");
        Scribe_Values.Look(ref duds, "duds");
        Scribe_Values.Look(ref stripShare, "stripShare", 1f);
        Scribe_Values.Look(ref wide, "wide");
        Scribe_Values.Look(ref onGround, "onGround");
        Scribe_Values.Look(ref windX, "windX");
        Scribe_Values.Look(ref windZ, "windZ");
        Scribe_Collections.Look(ref aims, "aims", LookMode.LocalTargetInfo);
        Scribe_Values.Look(ref stretch, "stretch");
        Scribe_Values.Look(ref lastLeft, "lastLeft", -9999);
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
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            // A run saved before 0.919.0 has neither list.
            drops ??= new List<PlannedDrop>();
            aims ??= new List<LocalTargetInfo>();
        }
    }
}

/// <summary>A way onto a line and how far along it she is, saved with whatever flies it (Framework 0.879.0: a drop pass).</summary>
public sealed class FlownWay : IExposable
{
    public float x, z, heading, radius = 1f, first, straight, last, along;
    public int firstTurn, lastTurn;
    /// <summary>Whether it came out of a save; never saved itself.</summary>
    public bool loaded;

    public FlownWay()
    {
    }

    public FlownWay(RunPath path)
    {
        (x, z, heading, radius) = ((float)path.Start.X, (float)path.Start.Z, (float)path.Start.Heading, (float)path.Radius);
        (firstTurn, first, straight, lastTurn, last) = (path.FirstTurn, (float)path.First, (float)path.Straight, path.LastTurn, (float)path.Last);
    }

    public RunPath Path => new(new FlightPose(x, z, heading), radius, firstTurn, first, straight, lastTurn, last);

    public void ExposeData()
    {
        Scribe_Values.Look(ref x, "x");
        Scribe_Values.Look(ref z, "z");
        Scribe_Values.Look(ref heading, "heading");
        Scribe_Values.Look(ref radius, "radius", 1f);
        Scribe_Values.Look(ref first, "first");
        Scribe_Values.Look(ref straight, "straight");
        Scribe_Values.Look(ref last, "last");
        Scribe_Values.Look(ref firstTurn, "firstTurn");
        Scribe_Values.Look(ref lastTurn, "lastTurn");
        Scribe_Values.Look(ref along, "along");
        if (Scribe.mode == LoadSaveMode.LoadingVars) loaded = true;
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
    /// <summary>It is dark, and her pilot is not shown the ground (Framework 0.942.0, JS16).</summary>
    Dark,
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
    bool runDense = true, runAgain, burstOnGround;
    // How much each kind of store lets go in a pass, where the player chose other than the kind's first.
    Dictionary<PhobosAttackRunKindDef, ReleaseSalvo> runSalvoes = new();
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
    /// <summary>Whether her heavy bombs burst on the ground, not above it (RB19).</summary>
    public bool BurstOnGround => burstOnGround;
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
        Scribe_Values.Look(ref burstOnGround, "PhobosFlight_BurstOnGround", false);
        Scribe_Values.Look(ref practiceGun, "PhobosFlight_PracticeGun", false);
        Scribe_Values.Look(ref practiceRounds, "PhobosFlight_PracticeRounds", 0);
        Scribe_Collections.Look(ref runSalvoes, "PhobosFlight_RunSalvoes", LookMode.Def, LookMode.Value);
        ExposeTestStores();
        ExposeCircle();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        runSalvoes ??= new Dictionary<PhobosAttackRunKindDef, ReleaseSalvo>();
        if (run is { kind: null }) run = null;
    }

    // ---- The player's choices ----

    public void SetRunDense(bool dense) => runDense = dense;
    public void SetRunAgain(bool again) => runAgain = again;
    public void SetBurstOnGround(bool onGround) => burstOnGround = onGround;

    /// <summary>How much of a kind of store one pass lets go: the player's choice, else the first the kind offers, else one.</summary>
    public ReleaseSalvo SalvoFor(PhobosAttackRunKindDef kind) =>
        runSalvoes.TryGetValue(kind, out ReleaseSalvo chosen) && kind.salvoes.Contains(chosen) ? chosen : kind.salvoes.Count > 0 ? kind.salvoes[0] : ReleaseSalvo.One;

    public void SetSalvo(PhobosAttackRunKindDef kind, ReleaseSalvo salvo) => runSalvoes[kind] = salvo;

    /// <summary>Fits the practice gun with so many rounds, or takes it off with none (a dev action's; see the kit's guide).</summary>
    public void FitPracticeGun(int rounds)
    {
        practiceGun = rounds > 0;
        practiceRounds = Math.Max(0, rounds);
        if (!practiceGun && run is { weaponKey: RunGun.PracticeKey }) EndRun(RunEnd.Empty);
    }

    public void TakePracticeRound() => practiceRounds = Math.Max(0, practiceRounds - 1);

    // ---- Figures the layout and the flight share ----

    /// <summary>Her speed on a run of this kind, cells a second, under her load.</summary>
    public double RunSpeed(PhobosAttackRunKindDef kind) => Props.speedCellsPerSecond * kind.speedShare * LoadSpeedShare;

    /// <summary>The radius she joins a line at.</summary>
    public double RunRadius(PhobosAttackRunKindDef kind) => AttackRunRule.JoinRadius(RunSpeed(kind), JoinTurnDegrees);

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
        double forward = ForwardFuelPerSecond();
        double onRun = Profile?.Phase(kind.fuelPhase) != null ? train!.MapFuelPerSecond(v, kind.fuelPhase) : forward;
        return new RunFuelFigures(onRun, forward * kind.fuelReserveSeconds, fuel.Fuel);
    }

    // ---- Refusals ----

    /// <summary>Why she may not fly a run with this weapon now, before any line is laid, or null (AR1: the button is greyed with this).</summary>
    public string? RunRefusal(RunWeapon weapon) => AloftRefusal() ?? PilotView.NightRunRefusal(Vehicle) ?? weapon.Refusal();

    /// <summary>Why she may let nothing go now, whatever it is, or null: not flying steadily, busy, or short of crew.</summary>
    string? AloftRefusal()
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (!Airborne) return "PhobosAttackRun_RefuseOnGround".Translate(who).Resolve();
        if (LinesOutRefusal() is { } lines) return lines;
        if (!FlightStates.Steady(state)) return "PhobosFlight_RefuseNotFlying".Translate(who).Resolve();
        if (Dropping) return "PhobosAirdrop_RefuseBusy".Translate(who).Resolve();
        if (!v.HasEnoughOperators) return "PhobosFlight_RefuseCrew".Translate(who).Resolve();
        if (v.GetComp<CompPhobosSling>() is { Load: { } load }) return "PhobosAttackRun_RefuseLoad".Translate(who, load.LabelShort.Named("LOAD")).Resolve();
        return null;
    }

    // ---- Orders ----

    /// <summary>
    /// Orders a run along a line (AR7: with no question, whoever of ours is in it). <paramref name="aims"/> is what it was laid on, if anything
    /// (AR14, AR24), and how far a stick was stretched; <paramref name="ahead"/> the aircraft that flies the same run before her (AR8). False, with
    /// the reason said, where refused.
    /// </summary>
    public bool OrderRun(RunWeapon weapon, FlightPose line, RunAims? aims = null, VehiclePawn? ahead = null)
    {
        VehiclePawn v = Vehicle;
        string? refused = RunRefusal(weapon);
        RunLayout? layout = refused == null ? RunLayout.Build(this, weapon, line, runDense, Pose, aims) : null;
        refused ??= layout!.Refusal;
        if (refused != null)
        {
            Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        CancelDeparture();
        if (run != null) EndRun(RunEnd.Order);
        // A guided run strikes the places it was laid on; a line laid on a thing moves with it until her last turn.
        Thing? target = weapon.Kind.Targeted ? null : aims?.Thing;
        run = new AttackRun
        {
            weaponKey = weapon.Key, kind = weapon.Kind, lineX = (float)line.X, lineZ = (float)line.Z, lineHeading = (float)line.Heading,
            friendsAtOrder = layout!.Friends.Count, target = target, targetFixed = target == null && weapon.Kind.shape != RunShape.Heavy, ahead = ahead, waiting = ahead != null,
            stretch = (float)(aims?.Stretch ?? 0),
        };
        run.SetPlan(layout.Plan);
        for (int i = 0; i < layout.Landings.Count && weapon.Kind.Targeted; i++) run.aims.Add(layout.Landings[i].Target.IsValid ? layout.Landings[i].Target : aims!.Targets[0]);
        if (state == FlightState.Orbit) (run.homeX, run.homeZ) = (orbitX, orbitZ);
        run.SetPath(layout.Path);
        runLayout = null;
        if (!run.waiting) BeginRunFlight();
        if (PilotView.Needed(v) && PilotView.Dark(v.Map) && Seen.Wants("aircraft.night-run", v)) Seen.Note("aircraft.night-run", v, weapon.Kind.defName);
        if (Seen.Wants("aircraft.attack-run-ordered", v, run.waiting ? "waiting" : "first"))
        {
            Seen.Note("aircraft.attack-run-ordered", v, variant: run.waiting ? "waiting" : "first",
                values: new List<KeyValuePair<string, double>> { new("rounds", run.rounds), new("cells", run.length), new("friends", run.friendsAtOrder) });
        }
        if (v.Faction == Faction.OfPlayer)
        {
            NamedArgument who = v.LabelShort.Named("VEHICLE"), with = weapon.Label.Named("WEAPON"), count = run.rounds.Named("ROUNDS"), units = weapon.Kind.unitsLabel.Named("UNITS");
            string text = run.waiting ? "PhobosAttackRun_MsgOrderedAfter".Translate(who, with, ahead!.LabelShort.Named("AHEAD")).Resolve()
                : run.length >= 1f ? "PhobosAttackRun_MsgOrdered".Translate(who, with, count, units, Mathf.RoundToInt(run.length).Named("CELLS")).Resolve()
                : "PhobosAttackRun_MsgOrderedOn".Translate(who, with, count, units).Resolve();
            Messages.Message(text, v, MessageTypeDefOf.SilentInput, historical: false);
        }
        return true;
    }

    /// <summary>She leaves what she was doing and flies the way onto the line.</summary>
    void BeginRunFlight()
    {
        NoLanding();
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
        GunPassOver(ended);
        if (AttackRunWeapons.Find(this, ended.weaponKey)?.Turret is { } gun) RunGuns.Release(gun);
        run = null;
        runLayout = null;
        RunWantsAfterburner = false;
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
                RunEnd.Dark => "PhobosAttackRun_MsgDark".Translate(who, (PilotView.WhyNoNightRun(v) ?? "").Named("WHY")).Resolve(),
                _ => "PhobosAttackRun_MsgDone".Translate(who, ended.fired.Named("FIRED"), ended.held.Named("HELD"), ended.kind!.unitsLabel.Named("UNITS"),
                    ended.kind.goneLabel.Named("GONE")).Resolve(),
            };
            Messages.Message(text, v, why is RunEnd.Bingo or RunEnd.Dark ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.SilentInput, historical: false);
        }
        if (!flying || state != FlightState.Moving) return;
        if (!float.IsNaN(ended.homeX))
        {
            BeginOrbit(ended.homeX, ended.homeZ);
            return;
        }
        if (hold != FlightHold.Hover && InsideBounds(x, z)) return;    // one that cannot hover circles on from her course
        FlyOn(speed * speed / (2 * Props.accelerationCellsPerSecond));
    }

    /// <summary>Sends her so many cells on, straight ahead (as near as the map's edge allows), to hold there.</summary>
    void FlyOn(double cells)
    {
        double rad = heading * Math.PI / 180;
        (targetX, targetZ) = Clamped((float)(x + Math.Sin(rad) * cells), (float)(z + Math.Cos(rad) * cells));
    }

    // ---- Each tick on a run ----

    /// <summary>One tick along a laid way, over the map's edge where it goes: her speed, her turn within what she can, and the move. Returns how
    /// far along she is.</summary>
    double FollowWay(RunPath path, ref float along, double wantedSpeed, float dt)
    {
        // Framework 0.967.0 (PF1, PF2): one that cannot stop follows it with its eased turn.
        if (KeepsFlying) return FollowWayOnWings(path, ref along, wantedSpeed, dt);
        speed = (float)FlightPathRule.NextSpeed(speed, 1e6, wantedSpeed, Props.accelerationCellsPerSecond, dt);
        (double now, double turned) = AttackRunRule.Steer(path, along, Pose, speed, TurnRate * dt);
        along = (float)now;
        heading = (float)turned;
        double rad = heading * Math.PI / 180;
        x += (float)Math.Sin(rad) * speed * dt;
        z += (float)Math.Cos(rad) * speed * dt;
        return now;
    }

    /// <summary>One tick along the run's path: steer, move (over the map's edge where the path goes), come down to the run's height and climb
    /// back after, and fire what is due.</summary>
    void RunStep(float dt)
    {
        AttackRun r = run!;
        PhobosAttackRunKindDef kind = r.kind!;
        RunPath path = r.Path;
        double along = FollowWay(path, ref r.along, RunSpeed(kind), dt);

        RunPlan plan = r.Plan;
        double open = path.Length + kind.leadInCells, close = open + plan.LastAt - plan.FirstAt;
        // Down to the run's height in time for the line, and up again once she is past its end.
        float low = Mathf.Clamp01(kind.heightMetres / Props.flightHeightMetres);
        double descent = speed * Props.descentSeconds * (1f - low), runOut = kind.RunOutAt(RunSpeed(kind));
        if (low < 1f && along >= path.Length - descent && along < close + plan.PastEnd) climb = Mathf.Max(low, climb - dt / Props.descentSeconds);
        else if (climb < 1f) climb = Mathf.Min(1f, climb + ClimbStep(dt));

        if (!r.targetFixed && along >= path.First + path.Straight - HeavyRun.ReadsBefore(kind, path)) FixRunTarget(r, kind);
        if (!r.onLine && along >= path.Length)
        {
            r.onLine = true;
            RecountFriends(r);
        }
        HoldGun(r, AttackRunRule.GunHeld(r.Path, r.along, close));
        // Framework 0.923.0 (JT10): shot at on her way out, she asks for all the thrust there is.
        RunWantsAfterburner = along >= close && UnderFire;
        if (r.fired + r.held < r.rounds)
        {
            if (plan.Stores) ReleaseDue(r, kind, open, close);
            else if (r.onLine) FireDue(r, kind);
        }
        SyncPosition();
        if (BeyondEdge && Seen.Wants("aircraft.attack-run-beyond-edge", Vehicle)) Seen.Note("aircraft.attack-run-beyond-edge", Vehicle);
        // Firing may have ended the run (the weapon out of action); only a run still hers is flown out.
        if (run == r && along >= close + runOut) PassFlown(r);
    }

    /// <summary>Holds the run's gun ahead of her from her last turn until the last round is due, and gives it back after (AR42). A gun fixed ahead,
    /// and the practice gun, need no holding.</summary>
    void HoldGun(AttackRun r, bool held)
    {
        if (AttackRunWeapons.Find(this, r.weaponKey)?.Turret is not { IsTargetable: true } gun) return;
        if (!held)
        {
            RunGuns.Release(gun);
            return;
        }
        bool ahead = RunGuns.PointsAhead(gun, heading, r.kind!.maxDegreesOff);
        RunGuns.Hold(gun, heading);
        if (!ahead && RunGuns.PointsAhead(gun, heading, r.kind.maxDegreesOff) && Seen.Wants("aircraft.attack-run-gun-ahead", Vehicle, gun.key))
        {
            Seen.Note("aircraft.attack-run-gun-ahead", Vehicle, variant: gun.key,
                values: new List<KeyValuePair<string, double>> { new("degreesOff", Math.Abs(FlightPathRule.Turn(gun.TurretRotation, heading))) });
        }
    }

    /// <summary>Fires every round now due (AR10, AR19): each lands where the plan puts it, if she is inside the kind's limits; else it is held.</summary>
    void FireDue(AttackRun r, PhobosAttackRunKindDef kind)
    {
        FlightPose line = r.Line;
        GunLinePlan plan = r.Plan.Gun;
        int due = plan.Due(AttackRunRule.OnLine(line, x, z).Along + kind.aimAheadCells);
        if (r.fired + r.held >= due) return;
        VehiclePawn v = Vehicle;
        if (AttackRunWeapons.Find(this, r.weaponKey) is not RunGun weapon || weapon.Refusal() != null)
        {
            EndRun(RunEnd.Empty);
            return;
        }
        // A gun that turns fires only once it points ahead of her, and no gun fires while it is being reloaded (Framework 0.879.0).
        bool may = AttackRunRule.MayFire(line, SwungPose, kind.maxDegreesOff, kind.maxCellsAside)
            && (weapon.Turret is not { } gun || (gun.ReloadTicks <= 0 && RunGuns.PointsAhead(gun, heading, kind.maxDegreesOff)));
        float height = GunLineLanding.HeightCells(this, kind);
        int countBefore = weapon.Rounds, firedBefore = r.fired;
        if (r.fired == 0 && may && weapon.Rounds > 0)
        {
            WatchGunPass(r, kind, line, plan, height);
            if (plan.Wide > 0 && Seen.Wants("aircraft.run-dark-wide", v, kind.shape.ToString()))
                Seen.Note("aircraft.run-dark-wide", v, weapon.Label, kind.shape.ToString(), new List<KeyValuePair<string, double>> { new("wide", plan.Wide), new("strayed", Math.Abs(plan.RoundAside(0))) });
        }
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
            if (r.fired % AttackRunFigures.SoundEveryRounds == 0) GunLineLanding.SoundAndFlash(v, weapon, MuzzlePoint(weapon));
            r.fired++;
        }
        if (Seen.Wants("aircraft.attack-run-fired", v, variant: may ? "fired" : "held"))
        {
            Seen.Note("aircraft.attack-run-fired", v, variant: may ? "fired" : "held",
                values: new List<KeyValuePair<string, double>> { new("degreesOff", Math.Abs(FlightPathRule.Turn(heading, line.Heading))),
                    // What the gun's own count went down by, against what was fired: none for a gun fed from nothing.
                    new("countOff", weapon.Gun.ammunition == null ? 0 : countBefore - weapon.Rounds - (r.fired - firedBefore)) });
        }
        // The same by gun, so an aircraft with two of them shows each (Framework 0.879.1): the note above is written once for the aircraft.
        if (may && Seen.Wants("aircraft.attack-run-gun-fired", v, variant: weapon.Key))
        {
            Seen.Note("aircraft.attack-run-gun-fired", v, variant: weapon.Key,
                values: new List<KeyValuePair<string, double>> { new("rounds", r.fired - firedBefore), new("planned", r.rounds), new("aboard", weapon.Rounds),
                    new("countOff", weapon.Gun.ammunition == null ? 0 : countBefore - weapon.Rounds - (r.fired - firedBefore)) });
        }
    }

    /// <summary>Where a gun's flash shows: at the muzzle of one fixed ahead, where it is drawn (her picture is longer than the cells she takes,
    /// Framework 0.879.1), at her nose for one with no picture, before the pod it is in, and beneath her middle for one in a turret.</summary>
    Vector3 MuzzlePoint(RunGun weapon)
    {
        if (weapon.Muzzle is { } pod)
        {
            FlightPose muzzle = ReleaseLanding.Point(Pose, pod.Along, pod.Aside);
            return new Vector3((float)muzzle.X, 0f, (float)muzzle.Z);
        }
        double ahead = 0;
        if (weapon.Turret is { IsTargetable: false } gun)
        {
            ahead = gun.def.graphicData is { } drawn ? gun.renderProperties.OffsetFor(Rot8.North).y + drawn.drawSize.y / 2.0 : Vehicle.VehicleDef.Size.z / 2.0;
        }
        FlightPose at = Pose.Ahead(ahead);
        return new Vector3((float)at.X, 0f, (float)at.Z);
    }

    /// <summary>A run laid on a target is fixed as she starts her last turn (AR14): the line is moved to where the target is now, if she can
    /// still roll out on it without a longer way round; else it stays where it was laid. For a heavy bomb the crew read the wind for the last time then,
    /// and move over for it in the same way (RB17).</summary>
    void FixRunTarget(AttackRun r, PhobosAttackRunKindDef kind)
    {
        r.targetFixed = true;
        FlightPose line = r.Line;
        bool moved = false;
        if (r.target is { Spawned: true } target && target.Map == Vehicle.Map)
        {
            Vector3 at = target.DrawPos;
            FlightPose there = new FlightPose(at.x, at.z, r.lineHeading).Ahead(-r.Plan.Middle);
            if (GunLineLanding.CellAt(there.X, there.Z).InBounds(Vehicle.Map)) (line, moved) = (there, true);
        }
        RunPlan plan = r.Plan;
        if (kind.shape == RunShape.Heavy && AttackRunWeapons.Find(this, r.weaponKey) is RunStore heavy) plan = HeavyRun.ReadAgain(this, heavy, plan, line.Heading);
        else if (!moved) return;
        RunPath old = r.Path;
        RunPath path = AttackRunRule.Join(Pose, RunLayout.JoinPoint(line, plan), old.Radius, RunBounds());
        // A fresh way from here that is no longer than what was left of the old one, give or take her own width of error.
        if (path.Length > old.Length - r.along + AttackRunRule.HeadingStep) return;
        (r.lineX, r.lineZ) = ((float)line.X, (float)line.Z);
        if (plan != r.Plan) r.SetPlan(plan);
        r.SetPath(path);
        runLayout = null;
        if (moved) Seen.Note("aircraft.attack-run-target-fixed", Vehicle);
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
        GunPassOver(r);
        if (MissionOver)
        {
            // That was the last one its fuel allowed (Framework 0.922.0, AR32).
            EndRun(RunEnd.Bingo);
            return;
        }
        RunWeapon? weapon = AttackRunWeapons.Find(this, r.weaponKey);
        if (!runAgain || weapon == null || weapon.Refusal() != null)
        {
            EndRun(weapon != null && weapon.Rounds <= 0 ? RunEnd.Empty : RunEnd.Done);
            return;
        }
        if (PilotView.WhyNoNightRun(Vehicle) != null)
        {
            EndRun(RunEnd.Dark);
            return;
        }
        RunLayout again = RunLayout.Build(this, weapon, r.Line, runDense, Pose, r.Aims);
        if (again.Refusal != null)
        {
            EndRun(RunEnd.Done);
            return;
        }
        r.SetPlan(again.Plan);
        (r.fired, r.held) = (0, 0);
        if (again.Plan.Heavy) r.targetFixed = false;    // the wind is read again for every pass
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
        // Night fell, or the display went, before she let anything go; a pass already begun is flown out.
        if (r.fired == 0 && PilotView.WhyNoNightRun(v) != null)
        {
            EndRun(RunEnd.Dark);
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
            RunPlan plan = theirs.Plan;
            double clear = path.Length + otherKind.leadInCells + plan.LastAt - plan.FirstAt + plan.PastEnd;
            aheadClears = Math.Max(0, clear - theirs.along) / Math.Max(0.1, their.RunSpeed(otherKind));
        }
        else if (r.ahead is { Spawned: true } still && FlightRegistry.Get(still) is { run.waiting: true }) return;    // the one ahead still waits her own turn
        RunPath mine = AttackRunRule.Join(Pose, RunLayout.JoinPoint(r.Line, r.Plan), RunRadius(kind), RunBounds());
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
        return runLayout = RunLayout.Build(this, weapon, r.Line, runDense, Pose, r.Aims, r.Plan, r.Path, judge: false);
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
        else line = "PhobosAttackRun_InspectFiring".Translate(weapon.Named("WEAPON"), r.fired.Named("FIRED"), r.rounds.Named("ROUNDS"), r.held.Named("HELD"),
            kind.unitsLabel.Named("UNITS"), kind.goneLabel.Named("GONE")).Resolve();
        // Framework 0.923.0 (AR39): swinging too far to fire, said while it is so.
        if (r.along >= path.Length && r.fired + r.held < r.rounds && OffTheLine(kind)) line += "\n" + "PhobosAttackRun_InspectOffLine".Translate().Resolve();
        return BeyondEdge ? line + "\n" + "PhobosAttackRun_InspectBeyondEdge".Translate().Resolve() : line;
    }
}
