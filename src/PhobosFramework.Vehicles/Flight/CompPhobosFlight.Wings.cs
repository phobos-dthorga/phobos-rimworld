using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Flight on wings over a map (D'thorga Framework 0.967.0; docs/development/aeroplane-flight.md, PF1 to PF6 and PF10): an aircraft that must keep
/// moving to stay up goes only where its nose points, and its nose turns at a rate that eases in and out (<see cref="WingFlightRule"/>). It is
/// every aircraft while it cannot hover (the owner's card pf-which, 29 Dec 2026): an aeroplane always, a tiltrotor too heavy for the air, a jet
/// on its wings, and raiders' ones. A helicopter that can hover keeps the flight it had. A target becomes a way to it (one turn, then straight);
/// a circle becomes a way onto its edge; after a roll it climbs straight ahead before its first turn. Its centre may pass over the map's edge
/// for some seconds, as on an attack run (AR9); its body stays on the map.
/// </summary>
public partial class CompPhobosFlight
{
    // Its turn rate now, degrees a second, clockwise above 0.
    float wingTurn;
    // The way it is flying, to its target or onto its circle, with how far along it is; and how far along the way ends.
    FlownWay? wingWay;
    float wingEnds;
    // What that way was laid for: a target (radius 0), or a circle's centre, radius and way round. It is laid again when that changes.
    float wingForX = float.NaN, wingForZ = float.NaN, wingForRadius;
    bool wingForClockwise;
    // Off a strip and still climbing straight ahead (PF6).
    bool straightOut;

    /// <summary>The approach a landing on wings joins its strip's line at, cells before the strip (authored).</summary>
    const float FinalCells = 20f;

    /// <summary>The second of each minute's sixty ticks at which its speed on wings is looked at.</summary>
    const int WingLookOffset = 20;

    void ExposeWings()
    {
        Scribe_Values.Look(ref wingTurn, "PhobosFlight_WingTurn");
        Scribe_Deep.Look(ref wingWay, "PhobosFlight_WingWay");
        Scribe_Values.Look(ref wingEnds, "PhobosFlight_WingEnds");
        Scribe_Values.Look(ref wingForX, "PhobosFlight_WingForX", float.NaN);
        Scribe_Values.Look(ref wingForZ, "PhobosFlight_WingForZ", float.NaN);
        Scribe_Values.Look(ref wingForRadius, "PhobosFlight_WingForRadius");
        Scribe_Values.Look(ref wingForClockwise, "PhobosFlight_WingForClockwise");
        Scribe_Values.Look(ref straightOut, "PhobosFlight_StraightOut");
    }

    /// <summary>Whether it flies as an aeroplane now: in the air, flying or circling, and unable to stop where it is.</summary>
    public bool OnWingsNow => state is FlightState.Moving or FlightState.Orbit && KeepsFlying;

    /// <summary>Whether it is still climbing straight ahead after a take-off roll (PF6).</summary>
    public bool ClimbingOut => straightOut && OnWingsNow;

    /// <summary>How fast it is turning now, degrees a second, clockwise above 0; 0 off its wings.</summary>
    public float WingTurnNow => OnWingsNow ? wingTurn : 0f;

    /// <summary>The turn rate its ways onto a line are laid for, degrees a second: its wings' while it cannot hover, else its own.</summary>
    float JoinTurnDegrees => KeepsFlying ? Props.WingTurnDegrees : Props.turnDegreesPerSecond;

    WingFlight Wing => new(x, z, heading, wingTurn, speed);

    /// <summary>Its figures on wings now, under its load and with the engines it has: never slower than it leaves a strip at.</summary>
    WingFigures WingFiguresNow
    {
        get
        {
            float share = LoadSpeedShare, least = LiftOffSpeed;
            float turning = Mathf.Max(least, Props.OrbitSpeed * share);
            return new WingFigures(Mathf.Max(turning, Props.speedCellsPerSecond * share), turning, least, Props.accelerationCellsPerSecond,
                Props.WingTurnDegrees * EngineShare, Props.turnEaseSeconds);
        }
    }

    /// <summary>Nothing of its flight on wings is under way: on the ground, or flying as one that can hover.</summary>
    void WingsOff()
    {
        wingTurn = 0f;
        wingWay = null;
        wingForX = wingForZ = float.NaN;
        straightOut = false;
    }

    /// <summary>One step where its nose points: its turn eased toward the one wished for, its speed toward the one wanted.</summary>
    void WingFly(double wish, double wantedSpeed, in WingFigures figures, float dt)
    {
        WingFlight next = WingFlightRule.Step(Wing, wish, wantedSpeed, figures, dt);
        (x, z, heading, wingTurn, speed) = ((float)next.X, (float)next.Z, (float)next.Heading, (float)next.TurnRate, (float)next.Speed);
        SyncPosition();
        VehiclePawn v = Vehicle;
        if ((Find.TickManager.TicksGame + v.thingIDNumber) % JudgeEveryTicks != WingLookOffset || climb < 0.05f) return;
        // Read back once a second: it never flies slower than it leaves a strip at (PF3).
        bool fast = speed >= figures.LeastSpeed - 0.01;
        if (Seen.WantsResult("aircraft.wing-speed", fast, v))
        {
            Seen.Result("aircraft.wing-speed", fast, v, values: new List<KeyValuePair<string, double>> { new("speed", speed), new("least", figures.LeastSpeed) });
        }
    }

    /// <summary>Whether its straight climb after a roll is over (PF6): high enough, or the map's edge close ahead. Said once, with its height.</summary>
    bool ClimbedOut()
    {
        if (!straightOut) return true;
        if (!WingFlightRule.MayTurnAfterTakeOff(Pose, climb, Props.straightClimbShare, RunBounds())) return false;
        straightOut = false;
        VehiclePawn v = Vehicle;
        if (Seen.Wants("aircraft.wing-flight", v, "first-turn"))
        {
            Seen.Note("aircraft.wing-flight", v, variant: "first-turn", values: new List<KeyValuePair<string, double>>
            {
                new("climb", climb), new("metres", HeightMetresNow),
            });
        }
        return true;
    }

    void SetWay(RunPath path, double ends, float forX, float forZ, float forRadius, bool forClockwise)
    {
        wingWay = new FlownWay(path);
        wingEnds = (float)ends;
        (wingForX, wingForZ, wingForRadius, wingForClockwise) = (forX, forZ, forRadius, forClockwise);
    }

    /// <summary>
    /// One tick of flight on wings toward its target (state Moving): straight ahead while it climbs out; with nowhere to go, onto a circle beside
    /// its course; else along the way to its target, laid when the target is new: onto a strip's line for a landing that rolls, or one turn and
    /// then straight at a point. At the way's end it arrives.
    /// </summary>
    void WingStep(float dt)
    {
        WingFigures figures = WingFiguresNow;
        if (!ClimbedOut())
        {
            WingFly(0, figures.Speed, figures, dt);
            return;
        }
        if (!HasTarget)
        {
            // Nowhere to go and unable to stop: it circles on from its course (Framework 0.153.0), on the circle from the start.
            wingWay = null;
            (double cx, double cz) = OrbitRule.CentreFrom(x, z, heading, OrbitRadiusNow(), OrbitClockwise);
            BeginOrbit((float)cx, (float)cz);
            Seen.Note("aircraft.flight-orbit", Vehicle, variant: "holding");
            return;
        }
        if (wingWay == null || wingForRadius != 0f || wingForX != targetX || wingForZ != targetZ) LayWayToTarget(figures);
        FlownWay way = wingWay!;
        RunPath path = way.Path;
        (double along, _, double wish) = WingFlightRule.Follow(path, way.along, Wing);
        way.along = (float)along;
        WingFly(wish, WingFlightRule.Pace(path, along, speed, figures), figures, dt);
        if (along < wingEnds) return;
        wingWay = null;
        Arrive();
    }

    /// <summary>The way to its target from where it is: onto the line of a strip it will land rolling on, or one turn and then straight.</summary>
    void LayWayToTarget(in WingFigures figures)
    {
        FlightBounds bounds = RunBounds();
        if (landCell.IsValid && (landRolling || hold == FlightHold.ForwardOnly) && CanRoll)
        {
            var strip = new FlightPose(targetX, targetZ, landRot.AsAngle);
            RunPath approach = WingFlightRule.Approach(Pose, strip, FinalCells, figures.TurnRadius, bounds);
            SetWay(approach, approach.Length + FinalCells, targetX, targetZ, 0f, false);
            return;
        }
        RunPath path = WingFlightRule.ToPoint(Pose, targetX, targetZ, figures.TurnRadius, bounds);
        SetWay(path, path.Length, targetX, targetZ, 0f, false);
    }

    /// <summary>
    /// One tick round its circle on wings (state Orbit; PF4): straight ahead while it climbs out; along a way onto the circle's edge, laid when
    /// the circle is new to it (ordered, widened, tightened or turned round) and it is not on it already; then round it, by the steady turn the
    /// circle needs and a pull toward its line. A circle tighter than it can fly is widened to the tightest it can.
    /// </summary>
    void WingOrbitStep(float dt)
    {
        WingFigures figures = WingFiguresNow;
        if (climb < 1f) climb = Mathf.Min(1f, climb + ClimbStep(dt));
        if (!ClimbedOut())
        {
            WingFly(0, figures.Speed, figures, dt);
            return;
        }
        bool clockwise = OrbitClockwise;
        orbitRadius = Mathf.Max(orbitRadius, (float)figures.LeastCircle);
        if (wingForRadius != orbitRadius || wingForX != orbitX || wingForZ != orbitZ || wingForClockwise != clockwise)
        {
            wingWay = null;
            (wingForX, wingForZ, wingForRadius, wingForClockwise) = (orbitX, orbitZ, orbitRadius, clockwise);
            if (!WingFlightRule.OnCircle(Pose, orbitX, orbitZ, orbitRadius, clockwise))
            {
                RunPath onto = WingFlightRule.OntoCircle(Pose, orbitX, orbitZ, orbitRadius, clockwise, figures.TurnRadius, RunBounds());
                SetWay(onto, onto.Length, orbitX, orbitZ, orbitRadius, clockwise);
                VehiclePawn v = Vehicle;
                if (Seen.Wants("aircraft.wing-flight", v, "onto-circle"))
                {
                    Seen.Note("aircraft.wing-flight", v, variant: "onto-circle", values: new List<KeyValuePair<string, double>>
                    {
                        new("cells", onto.Length), new("radius", orbitRadius), new("inside", onto.Inside(RunBounds()) ? 1 : 0),
                    });
                }
            }
        }
        if (wingWay is { } way)
        {
            RunPath path = way.Path;
            (double along, _, double wish) = WingFlightRule.Follow(path, way.along, Wing);
            way.along = (float)along;
            WingFly(wish, WingFlightRule.Pace(path, along, speed, figures), figures, dt);
            // Half a cell short of its end the circle's own steering takes over, so the two meet without a step.
            if (along >= wingEnds - 0.5f) wingWay = null;
            return;
        }
        WingFly(WingFlightRule.CircleWish(Wing, orbitX, orbitZ, orbitRadius, clockwise), figures.TurnSpeed, figures, dt);
        VehiclePawn flown = Vehicle;
        if ((Find.TickManager.TicksGame + flown.thingIDNumber) % JudgeEveryTicks != WingLookOffset) return;
        // Read back once a second, and noted once for each size: how far from the centre it really flies.
        string size = CircleSizeNames[OrbitSize];
        if (!Seen.Wants("aircraft.wing-circle", flown, size)) return;
        double from = Math.Sqrt((x - orbitX) * (x - orbitX) + (z - orbitZ) * (z - orbitZ));
        Seen.Note("aircraft.wing-circle", flown, flown.def.defName, size, new List<KeyValuePair<string, double>> { new("fromCentre", from), new("radius", orbitRadius) });
    }

    /// <summary>The three circle sizes as the seen-in-play notes name them; never shown to a player.</summary>
    static readonly string[] CircleSizeNames = { "tight", "wide", "very-wide" };

    /// <summary>One tick along a laid way on wings (an attack run's, a drop pass's): the eased turn, never slower than it flies. A way under
    /// its own orders ends here, and so does a straight climb after take-off: the way was laid from where it is.</summary>
    double FollowWayOnWings(RunPath path, ref float along, double wantedSpeed, float dt)
    {
        wingWay = null;
        straightOut = false;
        WingFigures figures = WingFiguresNow;
        (double now, _, double wish) = WingFlightRule.Follow(path, along, Wing);
        along = (float)now;
        WingFlight next = WingFlightRule.Step(Wing, wish, wantedSpeed, figures, dt);
        (x, z, heading, wingTurn, speed) = ((float)next.X, (float)next.Z, (float)next.Heading, (float)next.TurnRate, (float)next.Speed);
        return now;
    }

    // ---- Passes along a line, on wings ----

    /// <summary>
    /// Sends it onto a line some way before a point on it, on wings: a way that turns onto the line and ends there, pointing along it.
    /// Gives the point it is sent to.
    /// </summary>
    (float X, float Z) AimOntoLine(FlightPose joins)
    {
        WingFigures figures = WingFiguresNow;
        RunPath path = AttackRunRule.Join(Pose, joins, figures.TurnRadius, RunBounds());
        (targetX, targetZ) = ((float)joins.X, (float)joins.Z);
        straightOut = false;
        SetWay(path, path.Length, targetX, targetZ, 0f, false);
        return (targetX, targetZ);
    }

    /// <summary>Sends it straight along a line it is on or near, on wings, to a point so many cells from the line's start. Gives that point.</summary>
    (float X, float Z) AimAlongLine(FlightPose line, double to)
    {
        FlightPose end = line.Ahead(to);
        (targetX, targetZ) = ((float)end.X, (float)end.Z);
        straightOut = false;
        SetWay(new RunPath(line, WingFiguresNow.TurnRadius, 0, 0, 0, 0, 0), to, targetX, targetZ, 0f, false);
        wingWay!.along = (float)Math.Max(0, AttackRunRule.OnLine(line, x, z).Along);
        return (targetX, targetZ);
    }

    /// <summary>
    /// Sends it through a point and so many cells straight on, on wings: one turn, then straight through the point. Gives the heading it flies
    /// through the point at, and the point it is sent to.
    /// </summary>
    (float Heading, float X, float Z) AimThrough(float px, float pz, double then)
    {
        WingFigures figures = WingFiguresNow;
        RunPath path = WingFlightRule.ToPoint(Pose, px, pz, figures.TurnRadius, RunBounds());
        FlightPose over = path.At(path.Length), end = over.Ahead(then);
        (targetX, targetZ) = ((float)end.X, (float)end.Z);
        straightOut = false;
        SetWay(path, path.Length + then, targetX, targetZ, 0f, false);
        return ((float)over.Heading, targetX, targetZ);
    }
}
