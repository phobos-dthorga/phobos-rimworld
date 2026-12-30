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
/// Flight on wings over a map (D'thorga Framework 0.967.0; docs/development/aeroplane-flight.md, PF1 to PF6 and PF10): an aircraft that must keep
/// moving to stay up goes only where its nose points, and its nose turns at a rate that eases in and out (<see cref="WingFlightRule"/>). It is
/// every aircraft while it cannot hover (the owner's card pf-which, 29 Dec 2026): an aeroplane always, a tiltrotor too heavy for the air, a jet
/// on its wings, and raiders' ones. A helicopter that can hover keeps the flight it had. A target becomes a way to it (one turn, then straight);
/// a circle becomes a way onto its edge; after a roll it climbs straight ahead before its first turn. Its centre may pass over the map's edge
/// for some seconds, as on an attack run (AR9); its body stays on the map.
/// <para>A landing on a strip (Framework 0.968.0; PF7 to PF9) is a way onto the strip's line some way before it and then straight down that
/// line, its height falling as it comes: out of line close in, or the strip blocked, it goes round, says so and tries again.</para>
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
    // A way that is a landing's approach (PF7): how far along it the straight final begins (NaN for any other way), and the final's length.
    float wingFinalFrom = float.NaN, wingFinalCells;
    // How often it has gone round for this landing (PF8), and how often of those for a strip that was blocked.
    int goRounds, blockedRounds;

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
        Scribe_Values.Look(ref wingFinalFrom, "PhobosFlight_WingFinalFrom", float.NaN);
        Scribe_Values.Look(ref wingFinalCells, "PhobosFlight_WingFinalCells");
        Scribe_Values.Look(ref goRounds, "PhobosFlight_GoRounds");
        Scribe_Values.Look(ref blockedRounds, "PhobosFlight_BlockedRounds");
    }

    /// <summary>Whether it flies as an aeroplane now: in the air, flying or circling, and unable to stop where it is.</summary>
    public bool OnWingsNow => state is FlightState.Moving or FlightState.Orbit && KeepsFlying;

    /// <summary>Whether it is still climbing straight ahead after a take-off roll (PF6).</summary>
    public bool ClimbingOut => straightOut && OnWingsNow;

    /// <summary>Whether the landing it is sent to is one along a strip: it cannot hover there, and it can roll.</summary>
    bool LandsRolling => landCell.IsValid && (landRolling || hold == FlightHold.ForwardOnly) && CanRoll;

    /// <summary>Whether it is on its way in to a strip (PF7): on the way onto the strip's line, or on the straight final.</summary>
    public bool OnApproach => state == FlightState.Moving && KeepsFlying && wingWay != null && !float.IsNaN(wingFinalFrom);

    /// <summary>Whether it is going round after a landing it broke off (PF8): on its way back to the start of its final.</summary>
    public bool GoingRound => OnApproach && goRounds > 0 && wingWay!.along < wingFinalFrom;

    /// <summary>Its speed on an approach now, cells a second: never under the speed it leaves a strip at.</summary>
    public float ApproachSpeedNow => Mathf.Max(LiftOffSpeed, Props.ApproachSpeed * LoadSpeedShare);

    /// <summary>How fast it is turning now, degrees a second, clockwise above 0; 0 off its wings.</summary>
    public float WingTurnNow => OnWingsNow ? wingTurn : 0f;

    // Its lean now, -1 all the way left to 1 all the way right (PF11). Not saved: after a load it eases in again from level.
    float bank;

    /// <summary>One tick of its lean (Framework 0.969.0; PF11): toward its turn on its wings, and back to level off them, never at a jump.</summary>
    void LookStep(float dt)
    {
        float turn = WingTurnNow;
        if (bank == 0f && turn == 0f) return;
        bank = (float)WingFlightRule.BankToward(bank, turn, Props.WingTurnDegrees, dt);
        if (turn == 0f && Mathf.Abs(bank) < LevelBelowBank) bank = 0f;
    }

    // A lean smaller than this, with no turn, is level: it changes its picture's width by less than a ten-thousandth.
    const float LevelBelowBank = 0.02f;

    /// <summary>How wide its picture is drawn across its nose's line now, as a share of its own width: under 1 while it leans in a turn.</summary>
    public float LeanWidth => bank != 0f && Airborne ? (float)WingFlightRule.LeanWidth(bank, Props.leanDegrees) : 1f;

    /// <summary>How much larger its picture is drawn now for its height: 1 on the ground, and always for one that hovers.</summary>
    public float Grow => Props.GrowShare > 0f ? (float)WingFlightRule.Grow(Climb, Props.GrowShare) : 1f;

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
        wingForX = wingForZ = wingFinalFrom = float.NaN;
        straightOut = false;
        goRounds = blockedRounds = 0;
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
        wingFinalFrom = float.NaN;
    }

    /// <summary>
    /// One tick of flight on wings toward its target (state Moving): straight ahead while it climbs out; with nowhere to go, onto a circle beside
    /// its course; else along the way to its target, laid when the target is new: onto a strip's line for a landing that rolls, or one turn and
    /// then straight at a point. At the way's end it arrives. A save made on the way in to a strip before Framework 0.968.0 has no final, so its
    /// approach is laid again from where it is.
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
        if (wingWay == null || wingForRadius != 0f || wingForX != targetX || wingForZ != targetZ || (LandsRolling && float.IsNaN(wingFinalFrom)))
            LayWayToTarget(figures);
        FlownWay way = wingWay!;
        RunPath path = way.Path;
        (double along, double aside, double wish) = WingFlightRule.Follow(path, way.along, Wing);
        way.along = (float)along;
        double wanted = WingFlightRule.Pace(path, along, speed, figures);
        if (!float.IsNaN(wingFinalFrom) && ApproachStep(along, aside, ref wanted, figures, dt))
        {
            // Gone round: it flies this tick on as it was steering, and its new way is laid at the next. Waiting or given up, it is circling already.
            if (state == FlightState.Moving) WingFly(wish, figures.Speed, figures, dt);
            return;
        }
        WingFly(wish, wanted, figures, dt);
        if (along < wingEnds) return;
        wingWay = null;
        Arrive();
    }

    /// <summary>The way to its target from where it is: onto the line of a strip it will land rolling on, or one turn and then straight.</summary>
    void LayWayToTarget(in WingFigures figures)
    {
        FlightBounds bounds = RunBounds();
        if (LandsRolling)
        {
            var strip = new FlightPose(targetX, targetZ, landRot.AsAngle);
            double final = WingFlightRule.FinalCells(strip, Props.approachCells, Props.leastApproachCells, bounds);
            RunPath approach = WingFlightRule.Approach(Pose, strip, final, figures.TurnRadius, bounds);
            SetWay(approach, approach.Length + final, targetX, targetZ, 0f, false);
            (wingFinalFrom, wingFinalCells) = ((float)approach.Length, (float)final);
            return;
        }
        RunPath path = WingFlightRule.ToPoint(Pose, targetX, targetZ, figures.TurnRadius, bounds);
        SetWay(path, path.Length, targetX, targetZ, 0f, false);
    }

    // ---- The way in to a strip (PF7, PF8) ----

    /// <summary>The second of each minute's sixty ticks at which an approach is noted, and how often the strip ahead is looked at on final, ticks.</summary>
    const int ApproachLookOffset = 40, StripLookTicks = 30;

    /// <summary>
    /// The way in to a strip from where it is now (PF7, PF12), for the order and for the picture drawn before it: the strip's start and line, the
    /// straight final before it, fitted to the map, and the way onto the final's start.
    /// </summary>
    public RunPath ApproachTo(IntVec3 cell, Rot4 rot, out FlightPose strip, out double finalCells)
    {
        Vector3 c = Ext_Vehicles.TrueCenter(cell, new Rot8(rot), Vehicle.VehicleDef.Size, 0f);
        strip = new FlightPose(c.x, c.z, rot.AsAngle);
        FlightBounds bounds = RunBounds();
        finalCells = WingFlightRule.FinalCells(strip, Props.approachCells, Props.leastApproachCells, bounds);
        return WingFlightRule.Approach(Pose, strip, finalCells, WingFiguresNow.TurnRadius, bounds);
    }

    /// <summary>
    /// One tick of an approach, before it moves: its speed comes back to its approach speed and its height falls toward the strip over the
    /// descent's length. Where the final begins it takes its turn on the strip, or circles until it has it (PF13). On the final and close in, it goes round
    /// if it is out of line, still too high, or the strip is blocked. True where the way ended here: it went round, waits, or gave the landing up and circles.
    /// </summary>
    bool ApproachStep(double along, double aside, ref double wanted, in WingFigures figures, float dt)
    {
        double left = wingEnds - along;
        // Framework 0.1021.0 (HM419): steeper and slower beside something tall.
        float descent = ApproachDescentAt(landCell, landRot);
        if (left < descent) wanted = Math.Min(wanted, WingFlightRule.FinalSpeed(left, ApproachSpeedAt(landCell, landRot), figures.LeastSpeed));
        climb = (float)WingFlightRule.HeightToward(climb, WingFlightRule.ApproachHeight(left, descent), Props.climbSeconds, dt);
        VehiclePawn v = Vehicle;
        int look = Find.TickManager.TicksGame + v.thingIDNumber;
        bool onFinal = along >= wingFinalFrom;
        if (look % StripLookTicks == 0 || (onFinal && landGiven < 0))
        {
            // Before its final it only keeps count, and its fuel; on it, it goes on only while nobody goes before it.
            if (OthersGoFirst(left) && onFinal)
            {
                WaitForStrip();
                return true;
            }
            if (onFinal && landGiven < 0) landGiven = Find.TickManager.TicksGame;
        }
        if (!onFinal) return false;
        if (look % JudgeEveryTicks == ApproachLookOffset && Seen.Wants("aircraft.wing-landing", v, "final"))
        {
            Seen.Note("aircraft.wing-landing", v, v.def.defName, "final", new List<KeyValuePair<string, double>>
            {
                new("finalCells", wingFinalCells), new("left", left), new("climb", climb),
            });
        }
        string? blocked = null;
        bool outOfLine = WingFlightRule.GoesRound(left, aside, FlightPathRule.Turn(heading, landRot.AsAngle));
        bool high = !outOfLine && WingFlightRule.TooHigh(left, climb, descent);
        if (!outOfLine && !high && left < WingFlightRule.GoRoundInsideCells && look % StripLookTicks == 0)
        {
            blocked = FlightRules.StripRefusal(v, landCell, landRot, Props.LandingRollCells, Props.needsBuiltFloor, out _);
        }
        if (!outOfLine && !high && blocked == null) return false;
        if (!GoRound(blocked, high)) GiveLandingUp(blocked);
        return true;
    }

    /// <summary>
    /// It breaks a landing off and goes round (PF8): its way in is laid again from where it is, it climbs as it flies it, and it says why.
    /// False where it has gone round too often for this landing (<see cref="WingFlightRule.GivesUp"/>): the caller gives the landing up.
    /// </summary>
    bool GoRound(string? blocked, bool high = false)
    {
        VehiclePawn v = Vehicle;
        goRounds++;
        if (blocked != null) blockedRounds++;
        if (WingFlightRule.GivesUp(goRounds, blockedRounds)) return false;
        // PF13: it asks for its turn again where its next final begins, in the place it had.
        landGiven = NotYet;
        wingWay = null;
        wingFinalFrom = float.NaN;
        string variant = blocked != null ? "went-round-blocked" : high ? "went-round-high" : "went-round";
        if (Seen.Wants("aircraft.wing-landing", v, variant))
        {
            Seen.Note("aircraft.wing-landing", v, variant: variant, values: new List<KeyValuePair<string, double>> { new("rounds", goRounds), new("climb", climb) });
        }
        if (v.Faction != Faction.OfPlayer) return true;
        string text = blocked != null
            ? "PhobosFlight_MsgGoingRoundBlocked".Translate(v.LabelShort.Named("VEHICLE"), blocked.Named("WHY")).Resolve()
            : high ? "PhobosFlight_MsgGoingRoundHigh".Translate(v.LabelShort.Named("VEHICLE")).Resolve()
            : "PhobosFlight_MsgGoingRound".Translate(v.LabelShort.Named("VEHICLE")).Resolve();
        Messages.Message(text, v, MessageTypeDefOf.CautionInput);
        return true;
    }

    /// <summary>A landing gone round for too often is given up (PF8): it says why and circles beside its course until it is told where to go.</summary>
    void GiveLandingUp(string? blocked)
    {
        VehiclePawn v = Vehicle;
        if (v.Faction == Faction.OfPlayer)
        {
            NamedArgument who = v.LabelShort.Named("VEHICLE"), count = goRounds.Named("COUNT");
            string text = blocked != null
                ? "PhobosFlight_MsgLandingGivenUpBlocked".Translate(who, count, blocked.Named("WHY")).Resolve()
                : "PhobosFlight_MsgLandingGivenUp".Translate(who, count).Resolve();
            Messages.Message(text, v, MessageTypeDefOf.NegativeEvent);
        }
        Seen.Note("aircraft.wing-landing", v, variant: "gave-up");
        NoLanding();
        goRounds = blockedRounds = 0;
        wingWay = null;
        ClearTarget();
        (double cx, double cz) = OrbitRule.CentreFrom(x, z, heading, OrbitRadiusNow(), OrbitClockwise);
        BeginOrbit((float)cx, (float)cz);
        Seen.Note("aircraft.flight-orbit", v, variant: "holding");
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
