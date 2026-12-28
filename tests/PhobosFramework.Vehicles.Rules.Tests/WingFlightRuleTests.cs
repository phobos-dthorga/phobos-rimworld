using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>
/// Flight on wings (docs/development/aeroplane-flight.md, PF1 to PF10): the C-27J's figures flown over made-up trips, as the comparison
/// page's own check flies them. What must never happen: a slide, a jump of her nose, a speed under the one she flies at, a landing out of line.
/// </summary>
public class WingFlightRuleTests
{
    // The C-27J's figures (Flight_C27J.xml), on a 250-cell map held 8 cells in, as the comparison page flew her.
    static readonly WingFigures Spartan = new(Speed: 9, TurnSpeed: 7, LeastSpeed: 5.4, Acceleration: 0.8, TurnRate: 17, EaseSeconds: 1.2);
    static readonly FlightBounds Box = new(8, 242, 8, 242);
    const double Dt = 1 / 60.0, ClimbSeconds = 12, Circle = 28, Roll = 24;

    /// <summary>What a trip showed at its worst.</summary>
    sealed class Seen
    {
        public double Slide, Jump, RateJump, Least = 99, Outside, FarOutside;
    }

    /// <summary>
    /// A stand-in for the flight comp's own sequence (CompPhobosFlight.Wings.cs): a roll, a straight climb, then a way laid when she first may
    /// turn, a circle, a way to a point or onto a line. Every step of flight is the rule's.
    /// </summary>
    sealed class Pilot
    {
        public WingFlight At;
        public double Climb, Along;
        public RunPath? Way;
        public double WayEnds;
        public (double X, double Z)? Centre;
        public bool Clockwise = true, StraightOut, Rolling, Arrived;
        public double Radius = Circle;
        readonly WingFigures f;
        readonly FlightPose strip;
        double rolled;

        public Pilot(FlightPose from, WingFigures figures)
        {
            (strip, f) = (from, figures);
            At = new WingFlight(from.X, from.Z, from.Heading, 0, 0);
            Rolling = true;
        }

        public void CircleRound(double x, double z)
        {
            (double cx, double cz) = OrbitRule.FitCentre(x, z, Radius, Box.MinX, Box.MaxX, Box.MinZ, Box.MaxZ);
            Centre = (cx, cz);
            Arrived = false;
            // As the comp does when a circle is ordered: a way onto it, unless she is on it already.
            Way = WingFlightRule.OnCircle(At.Pose, cx, cz, Radius, Clockwise) ? null
                : WingFlightRule.OntoCircle(At.Pose, cx, cz, Radius, Clockwise, f.TurnRadius, Box);
            (Along, WayEnds) = (0, Way?.Length ?? 0);
        }

        public void Onto(FlightPose line, double then = 0)
        {
            Centre = null;
            Way = AttackRunRule.Join(At.Pose, line, f.TurnRadius, Box);
            (Along, WayEnds, Arrived) = (0, Way.Value.Length + then, false);
        }

        /// <summary>As the comp lands her (PF7, PF8): onto the strip's line a final's length before it, and round again if she is out of line close in.</summary>
        public void Land(FlightPose at, double final)
        {
            Centre = null;
            (landing, Final) = (at, final);
            Way = WingFlightRule.Approach(At.Pose, at, final, f.TurnRadius, Box);
            (Along, WayEnds, Arrived) = (0, Way.Value.Length + final, false);
        }

        FlightPose? landing;
        public double Final;
        public int WentRound;

        // A whole landing (PF7 to PF9), as the comp flies it: the final fitted to the map, her height and speed coming down along the way in,
        // and the roll after her wheels touch.
        public const double ApproachSpeed = 6, Descent = 75, LandRoll = 25;
        public bool Descends, RollingOut, Stopped;
        public double TouchAside, TouchOff, TouchClimb, TouchSpeed, EndAside, EndOff, EndSpeed, SpeedHalfWay = -1, Rolled;

        public void LandWhole(FlightPose at)
        {
            Land(at, WingFlightRule.FinalCells(at, 45, 20, Box));
            Descends = true;
        }

        void Approach(RunPath way, FlightPose to)
        {
            (double along, double aside, double wish) = WingFlightRule.Follow(way, Along, At);
            Along = along;
            double left = WayEnds - along, wanted = WingFlightRule.Pace(way, along, At.Speed, f);
            if (left < Descent) wanted = Math.Min(wanted, WingFlightRule.FinalSpeed(left, ApproachSpeed, f.LeastSpeed));
            Climb = WingFlightRule.HeightToward(Climb, WingFlightRule.ApproachHeight(left, Descent), ClimbSeconds, Dt);
            if (along >= way.Length && (WingFlightRule.GoesRound(left, aside, FlightPathRule.Turn(At.Heading, to.Heading)) || WingFlightRule.TooHigh(left, Climb, Descent)))
            {
                WentRound++;
                LandWhole(to);
                return;
            }
            At = WingFlightRule.Step(At, wish, wanted, f, Dt);
            if (along < WayEnds) return;
            (TouchAside, TouchOff, TouchClimb, TouchSpeed) = (AttackRunRule.OnLine(to, At.X, At.Z).Aside, FlightPathRule.Turn(At.Heading, to.Heading), Climb, At.Speed);
            (RollingOut, Way) = (true, null);
        }

        void RollOut(FlightPose to)
        {
            FlightPose end = to.Ahead(LandRoll);
            (double past, double aside) = AttackRunRule.OnLine(end, At.X, At.Z);
            double left = Math.Max(0, -past);
            WingFlight before = At;
            At = WingFlightRule.Rollout(At, WingFlightRule.RolloutHeading(end.Heading, aside), left, LandRoll, Dt);
            Rolled += Math.Sqrt((At.X - before.X) * (At.X - before.X) + (At.Z - before.Z) * (At.Z - before.Z));
            Climb = WingFlightRule.HeightToward(Climb, 0, ClimbSeconds, Dt);
            if (SpeedHalfWay < 0 && left <= LandRoll / 2) SpeedHalfWay = At.Speed;
            if (left - At.Speed * Dt > 0.05) return;
            (Stopped, EndAside, EndOff, EndSpeed) = (true, aside, FlightPathRule.Turn(At.Heading, end.Heading), At.Speed);
        }

        public void ToPoint(double x, double z)
        {
            Centre = null;
            Way = WingFlightRule.ToPoint(At.Pose, x, z, f.TurnRadius, Box);
            (Along, WayEnds, Arrived) = (0, Way.Value.Length, false);
        }

        public Action? WhenUp;

        public void Step()
        {
            if (Stopped) return;
            if (RollingOut)
            {
                RollOut(landing!.Value);
                return;
            }
            if (Rolling)
            {
                // The roll is the comp's own, unchanged: an even push to her flying speed along the strip.
                double speed = Math.Min(f.LeastSpeed, At.Speed + f.LeastSpeed * f.LeastSpeed / (2 * Roll) * Dt);
                rolled += speed * Dt;
                At = strip.Ahead(rolled) is var p ? new WingFlight(p.X, p.Z, p.Heading, 0, speed) : At;
                if (rolled < Roll) return;
                (Rolling, StraightOut, Climb) = (false, true, 0.01);
                return;
            }
            if (Descends && Way is { } wayIn && landing is { } to && Centre == null)
            {
                Approach(wayIn, to);
                return;
            }
            Climb = Math.Min(1, Climb + WingFlightRule.ClimbShare(Climb, ClimbSeconds, Dt));
            if (StraightOut)
            {
                At = WingFlightRule.Step(At, WingFlightRule.WishToFace(At.Heading, strip.Heading), f.Speed, f, Dt);
                if (!WingFlightRule.MayTurnAfterTakeOff(At.Pose, Climb, WingFlightRule.StraightClimbShare, Box)) return;
                StraightOut = false;
                if (WhenUp != null) WhenUp();
                else
                {
                    (double cx, double cz) = OrbitRule.CentreFrom(At.X, At.Z, At.Heading, Radius, Clockwise);
                    CircleRound(cx, cz);
                }
                return;
            }
            if (Centre is { } c)
            {
                if (Way is { } onto)
                {
                    Fly(onto);
                    if (Along >= WayEnds - 0.5) Way = null;
                    return;
                }
                At = WingFlightRule.Step(At, WingFlightRule.CircleWish(At, c.X, c.Z, Radius, Clockwise), f.TurnSpeed, f, Dt);
                return;
            }
            if (Way is { } way)
            {
                Fly(way);
                if (Along >= WayEnds) Arrived = true;
                else if (landing is { } strip && Along >= way.Length)
                {
                    double aside = AttackRunRule.OnLine(strip, At.X, At.Z).Aside;
                    if (!WingFlightRule.GoesRound(WayEnds - Along, aside, FlightPathRule.Turn(At.Heading, strip.Heading))) return;
                    WentRound++;
                    Land(strip, Final);
                }
            }
        }

        void Fly(RunPath way)
        {
            (double along, _, double wish) = WingFlightRule.Follow(way, Along, At);
            Along = along;
            At = WingFlightRule.Step(At, wish, WingFlightRule.Pace(way, Along, At.Speed, f), f, Dt);
        }
    }

    static void Watch(Pilot pilot, Seen seen, Action step)
    {
        WingFlight before = pilot.At;
        bool flying = pilot.Climb > 0;
        step();
        WingFlight after = pilot.At;
        double dx = after.X - before.X, dz = after.Z - before.Z, moved = Math.Sqrt(dx * dx + dz * dz);
        if (moved > 1e-4 && flying) seen.Slide = Math.Max(seen.Slide, Math.Abs(FlightPathRule.Turn(after.Heading, Math.Atan2(dx, dz) * 180 / Math.PI)));
        seen.Jump = Math.Max(seen.Jump, Math.Abs(FlightPathRule.Turn(before.Heading, after.Heading)));
        seen.RateJump = Math.Max(seen.RateJump, Math.Abs(after.TurnRate - before.TurnRate));
        if (pilot.Climb > 0.05) seen.Least = Math.Min(seen.Least, after.Speed);
        double outside = Math.Max(Math.Max(-after.X, -after.Z), Math.Max(after.X - 250, after.Z - 250));
        if (outside > 0) (seen.Outside, seen.FarOutside) = (seen.Outside + Dt, Math.Max(seen.FarOutside, outside));
    }

    static Func<double> Dice(int seed)
    {
        long s = seed;
        return () => (s = s * 16807 % 2147483647) / 2147483647.0;
    }

    // ---- Turning ----

    [Fact]
    public void ATurnEasesInAndOut_AndNeverPassesHerFastest()
    {
        (double heading, double rate) = (0.0, 0.0);
        var rates = new List<double>();
        for (int i = 0; i < 180; i++)
        {
            (heading, rate) = WingFlightRule.Turned(heading, rate, 1000, Spartan.TurnRate, Spartan.EaseSeconds, Dt);
            rates.Add(rate);
        }
        // Half way through the ease she turns at half her rate; from 1.2 seconds on, at all of it and no more.
        Assert.InRange(rates[35], 8.4, 8.6);
        Assert.Equal(17, rates[100], 6);
        Assert.Equal(17, rates[179], 6);
        // And out again as gently.
        for (int i = 0; i < 36; i++) (heading, rate) = WingFlightRule.Turned(heading, rate, 0, Spartan.TurnRate, Spartan.EaseSeconds, Dt);
        Assert.InRange(rate, 8.4, 8.6);
    }

    [Fact]
    public void WithNoEasing_TheRateIsTheWish()
    {
        (_, double rate) = WingFlightRule.Turned(90, 0, -30, 24, 0, Dt);
        Assert.Equal(-24, rate, 9);
    }

    [Fact]
    public void SheMovesOnlyWhereHerNosePoints()
    {
        var now = new WingFlight(100, 100, 90, 0, 7);
        WingFlight next = WingFlightRule.Step(now, 1000, 9, Spartan, Dt);
        double course = Math.Atan2(next.X - now.X, next.Z - now.Z) * 180 / Math.PI;
        Assert.Equal(0, FlightPathRule.Turn(next.Heading, course), 6);
    }

    [Fact]
    public void ASpeedUnderHerLeastIsNeverWanted()
    {
        var now = new WingFlight(100, 100, 0, 0, 5.4);
        for (int i = 0; i < 600; i++) now = WingFlightRule.Step(now, 0, 1, Spartan, Dt);
        Assert.Equal(5.4, now.Speed, 9);
    }

    // ---- Ways ----

    [Theory]
    [InlineData(100, 100, 0, 100, 180)]      // dead ahead
    [InlineData(100, 100, 0, 100, 40)]       // dead astern
    [InlineData(100, 100, 0, 110, 100)]      // close abeam, inside the turn to that side
    [InlineData(100, 100, 135, 60, 200)]
    public void TheWayToAPointEndsOnIt_PointingAlongItsLastStretch(double x, double z, double heading, double tx, double tz)
    {
        var from = new FlightPose(x, z, heading);
        RunPath way = WingFlightRule.ToPoint(from, tx, tz, Spartan.TurnRadius, Box);
        FlightPose end = way.At(way.Length);
        Assert.Equal(tx, end.X, 6);
        Assert.Equal(tz, end.Z, 6);
        FlightPose before = way.At(way.Length - 0.01);
        Assert.Equal(0, FlightPathRule.Turn(end.Heading, FlightPathRule.HeadingTo(end.X - before.X, end.Z - before.Z, 0)), 3);
    }

    [Fact]
    public void TheWayToAPointDeadAheadIsStraight()
    {
        RunPath way = WingFlightRule.ToPoint(new FlightPose(100, 100, 90), 160, 100, Spartan.TurnRadius, Box);
        Assert.Equal(60, way.Length, 6);
        Assert.Equal(0, way.First, 6);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheWayOntoACircleEndsOnItsEdge_GoingTheWayRoundItGoes(bool clockwise)
    {
        RunPath way = WingFlightRule.OntoCircle(new FlightPose(60, 60, 45), 150, 150, Circle, clockwise, Spartan.TurnRadius, Box);
        FlightPose end = way.At(way.Length);
        Assert.True(WingFlightRule.OnCircle(end, 150, 150, Circle, clockwise));
        (double cells, double degrees) = WingFlightRule.OffCircle(end, 150, 150, Circle, clockwise);
        Assert.Equal(0, cells, 6);
        Assert.Equal(0, degrees, 6);
        // It joins along the edge, its last turn the way the circle goes: at no point does it come near the centre.
        Assert.Equal(clockwise ? 1 : -1, way.LastTurn);
        for (double s = 0; s <= way.Length; s += 0.5)
        {
            FlightPose p = way.At(s);
            Assert.True(Math.Sqrt((p.X - 150) * (p.X - 150) + (p.Z - 150) * (p.Z - 150)) > Circle - 2);
        }
    }

    [Fact]
    public void AWayOntoACircleOverTheMapComesFirst()
    {
        // Against a map with no edge to speak of, the shortest way of all is found; where that one leaves the real map, another is chosen.
        var open = new FlightBounds(-1e6, 1e6, -1e6, 1e6);
        Func<double> dice = Dice(5);
        int changed = 0;
        for (int i = 0; i < 400; i++)
        {
            var from = new FlightPose(40 + dice() * 170, 40 + dice() * 170, dice() * 360);
            (double cx, double cz) = OrbitRule.FitCentre(dice() * 250, dice() * 250, Circle, Box.MinX, Box.MaxX, Box.MinZ, Box.MaxZ);
            RunPath shortest = WingFlightRule.OntoCircle(from, cx, cz, Circle, true, Spartan.TurnRadius, open);
            RunPath chosen = WingFlightRule.OntoCircle(from, cx, cz, Circle, true, Spartan.TurnRadius, Box);
            if (shortest.Inside(Box))
            {
                Assert.Equal(shortest.Length, chosen.Length, 6);
                continue;
            }
            if (!chosen.Inside(Box)) continue;
            changed++;
            Assert.True(chosen.Length >= shortest.Length);
        }
        Assert.True(changed > 10, $"only {changed} cases chose a way over the map");
    }

    // ---- After take-off ----

    [Fact]
    public void SheClimbsStraightOutUntilAThirdOfHerHeight_SoonerAtTheMapsEdge()
    {
        var mid = new FlightPose(125, 125, 0);
        Assert.False(WingFlightRule.MayTurnAfterTakeOff(mid, 0.2, WingFlightRule.StraightClimbShare, Box));
        Assert.True(WingFlightRule.MayTurnAfterTakeOff(mid, 0.35, WingFlightRule.StraightClimbShare, Box));
        var edge = new FlightPose(125, 215, 0);
        Assert.False(WingFlightRule.MayTurnAfterTakeOff(edge, 0.1, WingFlightRule.StraightClimbShare, Box));
        Assert.True(WingFlightRule.MayTurnAfterTakeOff(edge, 0.12, WingFlightRule.StraightClimbShare, Box));
    }

    [Fact]
    public void TheClimbStartsGently()
    {
        Assert.Equal(0.35 * Dt / ClimbSeconds, WingFlightRule.ClimbShare(0, ClimbSeconds, Dt), 9);
        Assert.Equal(Dt / ClimbSeconds, WingFlightRule.ClimbShare(0.2, ClimbSeconds, Dt), 9);
    }

    // ---- Whole trips ----

    [Fact]
    public void ACircleIsHeld_WithNoWayLaidAgain()
    {
        var pilot = new Pilot(new FlightPose(90, 100, 90), Spartan);
        var seen = new Seen();
        int laid = 0;
        double worst = 0;
        for (int i = 0; i < 60 * 240; i++)
        {
            RunPath? before = pilot.Way;
            Watch(pilot, seen, pilot.Step);
            if (pilot.Way != null && before == null) laid++;
            if (i > 60 * 60 && pilot.Centre is { } c) worst = Math.Max(worst, WingFlightRule.OffCircle(pilot.At.Pose, c.X, c.Z, Circle, true).Cells);
        }
        // Left alone after take-off she circles beside her course; she is on it from the start, so no way is ever laid.
        Assert.Equal(0, laid);
        Assert.True(worst < 0.5, $"{worst:0.00} cells off her circle");
        Assert.True(seen.Slide < 1e-6);
    }

    [Theory]
    [InlineData(0, 28.0)]
    [InlineData(1, 36.0)]
    [InlineData(2, 45.0)]
    public void EachOfHerThreeCirclesIsHeld_EitherWayRound(int size, double radius)
    {
        foreach (bool clockwise in new[] { true, false })
        {
            var pilot = new Pilot(new FlightPose(90, 60, 90), Spartan) { Radius = radius, Clockwise = clockwise };
            pilot.WhenUp = () => pilot.CircleRound(125, 125);
            var seen = new Seen();
            double worst = 0;
            for (int i = 0; i < 60 * 300; i++)
            {
                Watch(pilot, seen, pilot.Step);
                if (i > 60 * 150 && pilot.Centre is { } c) worst = Math.Max(worst, WingFlightRule.OffCircle(pilot.At.Pose, c.X, c.Z, radius, clockwise).Cells);
            }
            Assert.True(worst < 0.5, $"size {size}, clockwise {clockwise}: {worst:0.00} cells off");
            Assert.True(seen.Slide < 1e-6 && seen.Jump < 0.4 && seen.Least >= 5.4 - 1e-9);
        }
    }

    [Fact]
    public void ThreeHundredTrips_NoSlide_NoJumpOfHerNose_NeverUnderFlyingSpeed_OnTheLineAtTheEnd()
    {
        Func<double> dice = Dice(7);
        var worst = new Seen();
        double worstAside = 0, worstOff = 0, worstShort = 0;
        int wentRound = 0;
        for (int trip = 0; trip < 300; trip++)
        {
            var strip = new FlightPose(40 + dice() * 170, 40 + dice() * 170, Math.Floor(dice() * 4) * 90);
            var line = new FlightPose(40 + dice() * 170, 40 + dice() * 170, Math.Floor(dice() * 4) * 90);
            (double px, double pz) = (dice() * 250, dice() * 250);
            int landAt = (int)((30 + dice() * 60) * 60);
            var pilot = new Pilot(strip, Spartan);
            pilot.WhenUp = () => pilot.CircleRound(px, pz);
            var seen = new Seen();
            bool told = false;
            for (int i = 0; i < 60 * 400 && !pilot.Arrived; i++)
            {
                if (i >= landAt && !told && !pilot.Rolling && !pilot.StraightOut)
                {
                    told = true;
                    // Onto a strip's line 20 cells before its start, a landing's shortest approach, and along it to the start.
                    pilot.Land(line, 20);
                }
                Watch(pilot, seen, pilot.Step);
            }
            Assert.True(pilot.Arrived, $"trip {trip} never came onto its line");
            (double along, double aside) = AttackRunRule.OnLine(line, pilot.At.X, pilot.At.Z);
            double off = Math.Abs(FlightPathRule.Turn(pilot.At.Heading, line.Heading));
            Assert.True(seen.Slide < 0.6, $"trip {trip} slides {seen.Slide:0.0} degrees");
            Assert.True(seen.Jump < 0.4, $"trip {trip}: her nose jumps {seen.Jump:0.00} degrees in a tick");
            Assert.True(seen.Least >= 5.4 - 1e-9, $"trip {trip} flies at {seen.Least:0.00}");
            Assert.True(Math.Abs(aside) <= 0.8 && off <= 4 && Math.Abs(along) < 1.5, $"trip {trip} ends {aside:0.00} aside, {off:0.0} degrees off, {along:0.00} along");
            Assert.True(pilot.WentRound <= 2, $"trip {trip} goes round {pilot.WentRound} times");
            wentRound += pilot.WentRound;
            (worst.Slide, worst.Jump, worst.RateJump) = (Math.Max(worst.Slide, seen.Slide), Math.Max(worst.Jump, seen.Jump), Math.Max(worst.RateJump, seen.RateJump));
            (worstAside, worstOff, worstShort) = (Math.Max(worstAside, Math.Abs(aside)), Math.Max(worstOff, off), Math.Max(worstShort, Math.Abs(along)));
        }
        // Her turn rate never changes quicker than her easing allows: 17 degrees a second over 1.2 seconds, a tick at a time.
        Assert.True(worst.RateJump <= 17 / 1.2 / 60 + 1e-9);
        // Going round is the exception: from the shortest approach there is, fewer than one trip in five.
        Assert.True(wentRound < 60, $"{wentRound} go-rounds in 300 trips; worst end {worstAside:0.00} aside, {worstOff:0.0} degrees off");
    }

    // ---- Landing (PF7 to PF9) ----

    [Fact]
    public void TheFinalIsTheOneWanted_ShorterNearTheMapsEdge_NeverUnderTheLeast()
    {
        // A strip pointing north: its final lies south of its start.
        Assert.Equal(45, WingFlightRule.FinalCells(new FlightPose(120, 120, 0), 45, 20, Box));
        Assert.Equal(30, WingFlightRule.FinalCells(new FlightPose(120, 38, 0), 45, 20, Box));
        Assert.Equal(20, WingFlightRule.FinalCells(new FlightPose(120, 15, 0), 45, 20, Box));
    }

    [Fact]
    public void HerHeightFallsAlongTheApproach_FlattensOverTheLastCells_AndComesDownNoQuickerThanSixSeconds()
    {
        Assert.Equal(1, WingFlightRule.ApproachHeight(90, 75));
        Assert.Equal(0, WingFlightRule.ApproachHeight(0, 75));
        double last = 1;
        for (double left = 80; left >= 0; left -= 0.5)
        {
            double height = WingFlightRule.ApproachHeight(left, 75);
            Assert.True(height <= last + 1e-12, $"her height rises at {left} cells");
            last = height;
        }
        // Over the last cells she is under the straight line down: she flattens out.
        Assert.True(WingFlightRule.ApproachHeight(6, 75) < 6.0 / 75);
        // From full height with nothing left she is still a second's sink lower, no more; told to climb, she climbs at her own rate.
        Assert.Equal(1 - 1 / WingFlightRule.SinkSeconds, WingFlightRule.HeightToward(1, 0, ClimbSeconds, 1), 9);
        Assert.Equal(0.5 + 1 / ClimbSeconds, WingFlightRule.HeightToward(0.5, 1, ClimbSeconds, 1), 9);
        Assert.Equal(0.2, WingFlightRule.HeightToward(0.25, 0.2, ClimbSeconds, 1), 9);
    }

    [Fact]
    public void OnFinalSheFliesHerApproachSpeed_ALittleSlowerCloseIn_NeverUnderHerLeast()
    {
        Assert.Equal(6, WingFlightRule.FinalSpeed(40, 6, 5.4));
        Assert.Equal(5.4, WingFlightRule.FinalSpeed(10, 6, 5.4), 9);
        Assert.Equal(5.4, WingFlightRule.FinalSpeed(10, 5.5, 5.4), 9);
        Assert.Equal(5.4, WingFlightRule.FinalSpeed(40, 5, 5.4), 9);
    }

    [Fact]
    public void OutOfLineCloseInSheGoesRound_FurtherOutSheFliesOn_AndSheGivesUpAfterThreeBlockedOrSixInAll()
    {
        Assert.False(WingFlightRule.GoesRound(13, 0.7, 3.5));
        Assert.True(WingFlightRule.GoesRound(13, 0.9, 0));
        Assert.True(WingFlightRule.GoesRound(13, -0.9, 0));
        Assert.True(WingFlightRule.GoesRound(13, 0, -4.5));
        Assert.False(WingFlightRule.GoesRound(15, 3, 20));
        Assert.False(WingFlightRule.GivesUp(2, 2));
        Assert.True(WingFlightRule.GivesUp(3, 3));
        Assert.False(WingFlightRule.GivesUp(5, 0));
        Assert.True(WingFlightRule.GivesUp(6, 0));
    }

    [Fact]
    public void ToldToLandFromTheFinalsStartAtFullHeight_SheGoesRoundOnce_AndIsLowTheSecondTime()
    {
        // Twenty cells are too few to come down over: at her quickest she would still be at two fifths of her height over the strip's start.
        var strip = new FlightPose(125, 125, 0);
        var pilot = new Pilot(strip.Ahead(-20), Spartan) { Rolling = false, Climb = 1 };
        pilot.At = new WingFlight(125, 105, 0, 0, 7);
        // A final of 20 cells, as a map's edge close behind the strip would give her; the way round after it is laid as the comp lays it.
        pilot.Land(strip, 20);
        pilot.Descends = true;
        for (int i = 0; i < 60 * 300 && !pilot.Stopped; i++) pilot.Step();
        Assert.True(pilot.Stopped);
        Assert.Equal(1, pilot.WentRound);
        Assert.True(pilot.TouchClimb <= 0.05, $"still at {pilot.TouchClimb:0.00} of her height over the strip's start");
        Assert.False(WingFlightRule.TooHigh(13, 13.0 / 75 + 0.1, 75));
        Assert.True(WingFlightRule.TooHigh(13, 13.0 / 75 + 0.2, 75));
        Assert.False(WingFlightRule.TooHigh(20, 1, 75));
    }

    [Fact]
    public void OnTheStripHerNosePointsBackTowardItsLine_ByAFewDegreesAtMost()
    {
        Assert.Equal(90, WingFlightRule.RolloutHeading(90, 0));
        // Right of the line she points left of it, and the other way; never by more than the most.
        Assert.Equal(90 - 0.5 * WingFlightRule.RolloutAsideDegreesPerCell, WingFlightRule.RolloutHeading(90, 0.5), 9);
        Assert.Equal(90 + WingFlightRule.RolloutMostAsideDegrees, WingFlightRule.RolloutHeading(90, -3), 9);
    }

    [Fact]
    public void TwoHundredLandings_WheelsDownInLineAtTheStripsStart_LowAndSlow_StoppedOnTheLineAtItsEnd()
    {
        Func<double> dice = Dice(13);
        double worstClimb = 0, worstEndAside = 0, worstEndOff = 0;
        int wentRound = 0;
        for (int trip = 0; trip < 200; trip++)
        {
            var strip = new FlightPose(40 + dice() * 170, 40 + dice() * 170, Math.Floor(dice() * 4) * 90);
            var line = new FlightPose(40 + dice() * 170, 40 + dice() * 170, Math.Floor(dice() * 4) * 90);
            (double px, double pz) = (dice() * 250, dice() * 250);
            int landAt = (int)((30 + dice() * 60) * 60);
            var pilot = new Pilot(strip, Spartan);
            pilot.WhenUp = () => pilot.CircleRound(px, pz);
            double jump = 0, slide = 0, least = 99, fastestOnStrip = 0;
            bool told = false;
            for (int i = 0; i < 60 * 600 && !pilot.Stopped; i++)
            {
                if (i >= landAt && !told && !pilot.Rolling && !pilot.StraightOut)
                {
                    told = true;
                    pilot.LandWhole(line);
                }
                WingFlight before = pilot.At;
                bool rollingOut = pilot.RollingOut;
                pilot.Step();
                WingFlight after = pilot.At;
                double dx = after.X - before.X, dz = after.Z - before.Z;
                if (dx * dx + dz * dz > 1e-8 && !pilot.Rolling) slide = Math.Max(slide, Math.Abs(FlightPathRule.Turn(after.Heading, Math.Atan2(dx, dz) * 180 / Math.PI)));
                jump = Math.Max(jump, Math.Abs(FlightPathRule.Turn(before.Heading, after.Heading)));
                if (!pilot.Rolling && !pilot.RollingOut && pilot.Climb > 0.05) least = Math.Min(least, after.Speed);
                if (rollingOut)
                {
                    // On the strip she only ever slows.
                    Assert.True(after.Speed <= before.Speed + 1e-9, $"trip {trip} speeds up on the strip");
                    fastestOnStrip = Math.Max(fastestOnStrip, after.Speed);
                }
            }
            Assert.True(pilot.Stopped, $"trip {trip} never stopped on its strip");
            Assert.True(slide < 0.6, $"trip {trip} slides {slide:0.0} degrees");
            Assert.True(jump < 0.4, $"trip {trip}: her nose jumps {jump:0.00} degrees in a tick");
            Assert.True(least >= 5.4 - 1e-9, $"trip {trip} flies at {least:0.00}");
            // Wheels down: inside the limits she goes round for, at no more than her approach speed and a little, and low.
            Assert.True(Math.Abs(pilot.TouchAside) <= 0.8 && Math.Abs(pilot.TouchOff) <= 4, $"trip {trip} touches {pilot.TouchAside:0.00} aside, {pilot.TouchOff:0.0} degrees off");
            Assert.InRange(pilot.TouchSpeed, 5.4 - 1e-9, Pilot.ApproachSpeed + 0.3);
            Assert.True(pilot.TouchClimb <= 0.05, $"trip {trip} is still at {pilot.TouchClimb:0.00} of her height over the strip's start");
            // The roll: its whole length and no more, lighter braking first, stopped on the line.
            Assert.InRange(pilot.Rolled, Pilot.LandRoll - 1.0, Pilot.LandRoll + 0.2);
            Assert.True(pilot.SpeedHalfWay > pilot.TouchSpeed * Math.Sqrt(0.5) + 0.2, $"trip {trip} brakes as hard early as late: {pilot.SpeedHalfWay:0.00} half way from {pilot.TouchSpeed:0.00}");
            Assert.True(pilot.EndSpeed <= 1.0, $"trip {trip} reaches the strip's end at {pilot.EndSpeed:0.00}");
            Assert.True(Math.Abs(pilot.EndAside) <= 0.3 && Math.Abs(pilot.EndOff) <= 2, $"trip {trip} stops {pilot.EndAside:0.00} aside, {pilot.EndOff:0.0} degrees off");
            Assert.True(pilot.WentRound <= 2, $"trip {trip} goes round {pilot.WentRound} times");
            wentRound += pilot.WentRound;
            (worstClimb, worstEndAside, worstEndOff) = (Math.Max(worstClimb, pilot.TouchClimb), Math.Max(worstEndAside, Math.Abs(pilot.EndAside)), Math.Max(worstEndOff, Math.Abs(pilot.EndOff)));
        }
        Assert.True(wentRound < 40, $"{wentRound} go-rounds in 200 landings; worst height at the strip {worstClimb:0.00}, worst stop {worstEndAside:0.00} aside, {worstEndOff:0.0} degrees off");
    }

    [Fact]
    public void WellInsideTheMapSheNeverLeavesIt()
    {
        Func<double> dice = Dice(11);
        for (int trip = 0; trip < 60; trip++)
        {
            var strip = new FlightPose(80 + dice() * 90, 80 + dice() * 90, Math.Floor(dice() * 4) * 90);
            (double px, double pz) = (dice() * 250, dice() * 250);
            var pilot = new Pilot(strip, Spartan);
            pilot.WhenUp = () => pilot.CircleRound(px, pz);
            var seen = new Seen();
            for (int i = 0; i < 60 * 150; i++) Watch(pilot, seen, pilot.Step);
            Assert.True(seen.Outside == 0, $"trip {trip} is outside for {seen.Outside:0.0} s, by up to {seen.FarOutside:0.0} cells");
        }
    }

    [Fact]
    public void AWayToAPointIsFlownThroughIt()
    {
        var pilot = new Pilot(new FlightPose(60, 60, 0), Spartan);
        pilot.WhenUp = () => pilot.ToPoint(200, 90);
        var seen = new Seen();
        for (int i = 0; i < 60 * 120 && !pilot.Arrived; i++) Watch(pilot, seen, pilot.Step);
        Assert.True(pilot.Arrived);
        Assert.InRange(Math.Sqrt((pilot.At.X - 200) * (pilot.At.X - 200) + (pilot.At.Z - 90) * (pilot.At.Z - 90)), 0, 0.5);
        Assert.True(seen.Slide < 1e-6 && seen.Jump < 0.4);
    }

    // ---- An attack run's line, joined on wings ----

    [Fact]
    public void AnAttackRunsLineIsJoinedInsideEveryWeaponsLimits()
    {
        // Her run speed is four fifths of her own; the run's radius is the attack runs' own, a fifth wider than her tightest at that speed.
        var run = Spartan with { Speed = 7.2, TurnSpeed = 7.2 };
        double radius = AttackRunRule.JoinRadius(7.2, 17);
        Func<double> dice = Dice(3);
        for (int trip = 0; trip < 120; trip++)
        {
            var from = new FlightPose(40 + dice() * 170, 40 + dice() * 170, dice() * 360);
            var line = new FlightPose(40 + dice() * 170, 40 + dice() * 170, Math.Floor(dice() * 24) * 15);
            // The shortest lead-in any kind gives is 10 cells: she must be inside 3 degrees and a cell by its end.
            RunPath way = AttackRunRule.Join(from, line.Ahead(-10), radius, Box);
            var at = new WingFlight(from.X, from.Z, from.Heading, 0, 7);
            double along = 0;
            for (int i = 0; i < 60 * 300 && along < way.Length + 10; i++)
            {
                (along, _, double wish) = WingFlightRule.Follow(way, along, at);
                at = WingFlightRule.Step(at, wish, run.Speed, run, Dt);
            }
            Assert.True(along >= way.Length + 10, $"trip {trip} never reached its line");
            Assert.True(AttackRunRule.MayFire(line, at.Pose, 3, 1), $"trip {trip}: {AttackRunRule.OnLine(line, at.X, at.Z).Aside:0.00} aside, "
                + $"{FlightPathRule.Turn(at.Heading, line.Heading):0.0} degrees off");
        }
    }

    // ---- How she looks from above (PF11) ----

    [Fact]
    public void HerLeanFollowsHerTurnAndNeverJumps()
    {
        double bank = 0, most = 0;
        // Her turn goes from none to her fastest at once (it cannot, but the lean must not jump even then), then back to none.
        for (int i = 0; i < 180; i++)
        {
            double next = WingFlightRule.BankToward(bank, i < 90 ? 17 : 0, 17, Dt);
            most = Math.Max(most, Math.Abs(next - bank));
            bank = next;
            if (i == 89) Assert.InRange(bank, 0.95, 1);
        }
        Assert.InRange(bank, 0, 0.05);
        Assert.InRange(most, 0, WingFlightRule.BankEasePerSecond * Dt + 1e-9);
        // To the left it leans the other way, and a turn faster than her fastest leans her no further.
        Assert.True(WingFlightRule.BankToward(0, -17, 17, Dt) < 0);
        Assert.Equal(WingFlightRule.BankToward(0, 17, 17, Dt), WingFlightRule.BankToward(0, 40, 17, Dt), 9);
        Assert.Equal(0, WingFlightRule.BankToward(0, 5, 0, Dt));
    }

    [Fact]
    public void LeaningNarrowsHerAndHeightGrowsHer()
    {
        Assert.Equal(1, WingFlightRule.LeanWidth(0, 35));
        Assert.Equal(Math.Cos(35 * Math.PI / 180), WingFlightRule.LeanWidth(1, 35), 9);
        Assert.Equal(WingFlightRule.LeanWidth(0.6, 35), WingFlightRule.LeanWidth(-0.6, 35), 9);
        Assert.Equal(WingFlightRule.LeanWidth(1, 35), WingFlightRule.LeanWidth(3, 35), 9);
        // No Def's figure can turn her picture inside out or edge on.
        Assert.True(WingFlightRule.LeanWidth(1, 500) > 0.15);
        Assert.Equal(1, WingFlightRule.LeanWidth(1, -20));
        Assert.Equal(1, WingFlightRule.Grow(0, 0.12));
        Assert.Equal(1.12, WingFlightRule.Grow(1, 0.12), 9);
        Assert.Equal(1.06, WingFlightRule.Grow(0.5, 0.12), 9);
        Assert.Equal(1.12, WingFlightRule.Grow(4, 0.12), 9);
        Assert.Equal(1, WingFlightRule.Grow(1, -1));
    }

    [Fact]
    public void HerLookNarrowsAcrossHerNoseOnlyAndKeepsHerCentre()
    {
        Func<double> dice = Dice(11);
        for (int trip = 0; trip < 200; trip++)
        {
            double heading = dice() * 360, width = 0.8 + dice() * 0.2, grow = 1 + dice() * 0.12, cx = dice() * 250, cz = dice() * 250;
            WingLook look = WingFlightRule.Look(heading, width, grow);
            var centre = new FlightPose(cx, cz, heading);
            (double x, double z) = look.Point(cx, cz, cx, cz);
            Assert.Equal(cx, x, 9);
            Assert.Equal(cz, z, 9);
            // A point on her nose, 8 cells ahead, moves by her growth alone; her right wing tip, 11 cells out, by her growth and her lean.
            FlightPose nose = centre.Ahead(8), tip = (centre with { Heading = heading + 90 }).Ahead(11);
            (x, z) = look.Point(nose.X, nose.Z, cx, cz);
            (double along, double aside) = AttackRunRule.OnLine(centre, x, z);
            Assert.Equal(8 * grow, along, 6);
            Assert.Equal(0, aside, 6);
            (x, z) = look.Point(tip.X, tip.Z, cx, cz);
            (along, aside) = AttackRunRule.OnLine(centre, x, z);
            Assert.Equal(0, along, 6);
            Assert.Equal(11 * width * grow, Math.Abs(aside), 6);
        }
        // Level and on the ground, nothing moves at all.
        WingLook plain = WingFlightRule.Look(73, 1, 1);
        Assert.Equal((12.5, -4), plain.Point(12.5, -4, 3, 3));
    }
}
