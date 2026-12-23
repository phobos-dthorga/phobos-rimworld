using System;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class AttackRunRuleTests
{
    static readonly FlightBounds Map = new(8, 242, 8, 242);

    static void Near(FlightPose expected, FlightPose actual, double within = 1e-6)
    {
        Assert.InRange(actual.X, expected.X - within, expected.X + within);
        Assert.InRange(actual.Z, expected.Z - within, expected.Z + within);
        Assert.InRange(Math.Abs(FlightPathRule.Turn(actual.Heading, expected.Heading)), 0, within * 60);
    }

    [Fact]
    public void EveryWayEndsOnTheLinePointingAlongIt()
    {
        var random = new Random(7);
        for (int i = 0; i < 500; i++)
        {
            var from = new FlightPose(random.NextDouble() * 200, random.NextDouble() * 200, random.NextDouble() * 360);
            var onto = new FlightPose(random.NextDouble() * 200, random.NextDouble() * 200, random.NextDouble() * 360);
            RunPath[] ways = AttackRunRule.Ways(from, onto, 12).ToArray();
            Assert.True(ways.Length >= 2);
            foreach (RunPath way in ways)
            {
                Near(from, way.At(0));
                Near(onto, way.At(way.Length));
                Near(onto.Ahead(10), way.At(way.Length + 10));
            }
        }
    }

    [Fact]
    public void ThePathHasNoJumps()
    {
        foreach (RunPath way in AttackRunRule.Ways(new FlightPose(100, 100, 30), new FlightPose(60, 140, 200), 12))
        {
            for (double s = 0; s < way.Length + 5; s += 0.1)
            {
                FlightPose a = way.At(s), b = way.At(s + 0.1);
                Assert.InRange(Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z)), 0.0999, 0.1001);
            }
        }
    }

    [Fact]
    public void AlreadyOnTheLineSheGoesStraight()
    {
        RunPath path = AttackRunRule.Join(new FlightPose(100, 50, 0), new FlightPose(100, 90, 0), 12, Map);
        Assert.Equal(40, path.Length, 6);
    }

    [Fact]
    public void WithRoomSheStaysOverTheMapAndWithoutItSheCrossesTheEdge()
    {
        var bounds = new FlightBounds(8, 242, 8, 242);
        Assert.True(AttackRunRule.Join(new FlightPose(120, 120, 90), new FlightPose(120, 90, 270), 12, bounds).Inside(bounds));
        // A jet whose tightest circle is 30 cells, against something 10 cells from the edge, coming in over it: the lead-in is off the map.
        RunPath jet = AttackRunRule.Join(new FlightPose(100, 60, 0), new FlightPose(100, -20, 0), 36, bounds);
        Assert.False(jet.Inside(bounds));
        Near(new FlightPose(100, -20, 0), jet.At(jet.Length));
    }

    [Fact]
    public void AGunThatTurnsIsHeldFromTheLastTurnToTheLastRound()
    {
        RunPath path = AttackRunRule.Join(new FlightPose(60, 60, 20), new FlightPose(120, 130, 90), 12, Map);
        double close = path.Length + 34;
        Assert.False(AttackRunRule.GunHeld(path, 0, close));
        Assert.True(AttackRunRule.GunHeld(path, path.Length, close));
        Assert.True(AttackRunRule.GunHeld(path, close - 0.1, close));
        Assert.False(AttackRunRule.GunHeld(path, close + 0.1, close));
    }

    [Theory]
    [InlineData(0, 358, 4, true)]
    [InlineData(356, 0, 4, true)]
    [InlineData(5, 0, 4, false)]
    [InlineData(180, 0, 4, false)]
    public void AGunPointsAheadOnlyWithinTheKindsLimit(double gun, double heading, double limit, bool ahead) =>
        Assert.Equal(ahead, AttackRunRule.GunAhead(gun, heading, limit));

    [Fact]
    public void TheSoonestDirectionIsStraightAheadWhenTheTargetIs()
    {
        Assert.Equal(90, AttackRunRule.SoonestHeading(new FlightPose(60, 100, 90), 130, 100, 30, 12, Map));
        Assert.Equal(0, AttackRunRule.SoonestHeading(new FlightPose(100, 40, 0), 100, 120, 30, 12, Map));
    }

    /// <summary>Each aircraft on our flight, and a fast jet, flown tick by tick as the aircraft does: on the line, inside its limits, before
    /// the first round is due, from any place and heading.</summary>
    [Theory]
    [InlineData(7, 35, 1.5)]    // the Osprey
    [InlineData(9, 24, 1.5)]    // the C-27J
    [InlineData(6, 45, 1.5)]    // the flight's defaults
    [InlineData(16, 30, 3)]     // a fast jet's tight circle of about 30 cells
    public void SheIsOnTheLineBeforeTheGunsOpen(double top, double turn, double acceleration)
    {
        const double lead = 12, ahead = 18, tick = 1 / 60.0;
        double speed = top * 0.8, radius = AttackRunRule.JoinRadius(speed, turn);
        var random = new Random(3);
        for (int i = 0; i < 60; i++)
        {
            var now = new FlightPose(20 + random.NextDouble() * 210, 20 + random.NextDouble() * 210, random.NextDouble() * 360);
            var line = new FlightPose(20 + random.NextDouble() * 210, 20 + random.NextDouble() * 210, random.NextDouble() * 360);
            RunPath path = AttackRunRule.Join(now, line.Ahead(-lead - ahead), radius, Map);
            double along = 0, flying = i % 2 == 0 ? 0 : top;
            int ticks = 0;
            while (AttackRunRule.OnLine(line, now.X, now.Z).Along < -ahead || along < path.Length)
            {
                flying = FlightPathRule.NextSpeed(flying, 1e6, speed, acceleration, tick);
                (along, double heading) = AttackRunRule.Steer(path, along, now, flying, turn * tick);
                now = new FlightPose(now.X, now.Z, heading).Ahead(flying * tick);
                Assert.True(++ticks < 60 * 240, "never came onto the line");
            }
            // Down the whole of the longest line.
            for (int t = 0; t < 60 * 6; t++)
            {
                Assert.True(AttackRunRule.MayFire(line, now, 4, 1), $"off the line: {now} against {line}");
                (along, double heading) = AttackRunRule.Steer(path, along, now, flying, turn * tick);
                now = new FlightPose(now.X, now.Z, heading).Ahead(flying * tick);
            }
        }
    }

    [Fact]
    public void OffHerHeadingOrOffTheLineSheHoldsFire()
    {
        var line = new FlightPose(100, 100, 90);
        Assert.True(AttackRunRule.MayFire(line, new FlightPose(80, 100.5, 91), 4, 1));
        Assert.False(AttackRunRule.MayFire(line, new FlightPose(80, 101.5, 90), 4, 1));
        Assert.False(AttackRunRule.MayFire(line, new FlightPose(80, 100, 95), 4, 1));
        Assert.False(AttackRunRule.MayFire(line, new FlightPose(80, 100, 270), 4, 1));
    }

    [Fact]
    public void TheNextAircraftWaitsUntilTheLineIsClear()
    {
        Assert.False(AttackRunRule.MayFollow(aheadClearsInSeconds: 20, onLineInSeconds: 12, gapSeconds: 2));
        Assert.True(AttackRunRule.MayFollow(aheadClearsInSeconds: 10, onLineInSeconds: 12, gapSeconds: 2));
    }

    [Fact]
    public void FuelFollowsTheWayFlown()
    {
        Assert.Equal(5, AttackRunRule.Fuel(100, 10, 0.5), 6);
        Assert.Equal(0, AttackRunRule.Fuel(100, 0, 0.5));
    }
}

public class GunLineRuleTests
{
    [Fact]
    public void A_line_with_less_than_a_cell_of_room_fires_nothing()
    {
        GunLinePlan plan = GunLineRule.Plan(aboard: 500, roundsAPass: 120, roundsPerCell: 6, roundsPerSecond: 30, speed: 5, longest: 0.5);
        Assert.Equal(0, plan.Rounds);
        Assert.Equal(0, plan.Length);
    }

    [Fact]
    public void DenseIsShortAndThinIsLong()
    {
        GunLinePlan dense = GunLineRule.Plan(1500, 120, 10, 60, 5.6, 40), thin = GunLineRule.Plan(1500, 120, 4, 60, 5.6, 40);
        Assert.Equal(new GunLinePlan(120, 12), dense);
        Assert.Equal(new GunLinePlan(120, 30), thin);
    }

    [Fact]
    public void TheGunsRateTheRoundsAboardAndTheLongestLineAllLimitIt()
    {
        // 10 rounds a second at 5 cells a second is 2 to a cell, however dense it is asked.
        Assert.Equal(new GunLinePlan(60, 30), GunLineRule.Plan(500, 60, 10, 10, 5, 40));
        // Longer than allowed: the rest stay aboard.
        Assert.Equal(new GunLinePlan(80, 40), GunLineRule.Plan(500, 200, 10, 10, 5, 40));
        Assert.Equal(7, GunLineRule.Plan(7, 120, 10, 60, 5, 40).Rounds);
        Assert.Equal(0, GunLineRule.Plan(0, 120, 10, 60, 5, 40).Rounds);
    }

    [Theory]
    [InlineData(120, 10, 60)]
    [InlineData(120, 4, 60)]
    [InlineData(30, 10, 3.5)]
    public void EveryRoundPreviewedIsFiredOnceAndNeverFasterThanTheGunFires(int pass, double perCell, double perSecond)
    {
        const double speed = 5.6;
        GunLinePlan plan = GunLineRule.Plan(1500, pass, perCell, perSecond, speed, 40);
        int fired = 0;
        for (int tick = 0; tick < 60 * 12; tick++)
        {
            double aim = tick * speed / 60 - 2;
            int due = plan.Due(aim);
            Assert.True(due >= fired);
            for (; fired < due; fired++) Assert.InRange(plan.RoundAt(fired), aim - speed / 60 - 1e-9, aim + 1e-9);
            double open = Math.Max(0, aim) / speed;
            Assert.True(fired <= open * perSecond + 1.5);
        }
        Assert.Equal(plan.Rounds, fired);
        Assert.InRange(plan.RoundAt(0), 0, plan.Length);
        Assert.InRange(plan.RoundAt(plan.Rounds - 1), 0, plan.Length);
    }

    [Fact]
    public void AWallShadesTheGroundBehindItByItsHeightAndTheSlope()
    {
        // 10 cells up, aimed 18 ahead: 29 degrees down. A wall 2 cells high shades 3.6 cells.
        Assert.Equal(29.05, GunLineRule.DiveDegrees(10, 18), 2);
        double shade = GunLineRule.ShadeCells(2, 10, 18);
        Assert.Equal(3.6, shade, 6);
        Assert.InRange(GunLineRule.StoppedShort(shade, back => back is >= 2 and < 3), 2, 3);
        Assert.Equal(0, GunLineRule.StoppedShort(shade, back => back >= 4));
        // Two walls in the way: the one nearer her stops it.
        Assert.True(GunLineRule.StoppedShort(shade, back => back >= 3 || back < 1) >= 3);
    }

    [Theory]
    [InlineData(156, 20, 10)]
    [InlineData(60, 18, 10)]
    [InlineData(20, 18, 10)]
    public void TheShotAngleLandsTheShellWhereItIsAimed(double speed, double distance, double height)
    {
        const double gravity = 1.96;
        double angle = GunLineRule.ShotAngle(distance, height, speed, gravity);
        double seconds = distance / (speed * Math.Cos(angle));
        Assert.Equal(0, height + speed * Math.Sin(angle) * seconds - gravity * seconds * seconds / 2, 3);
    }
}
