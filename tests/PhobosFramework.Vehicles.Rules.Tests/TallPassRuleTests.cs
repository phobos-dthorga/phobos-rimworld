using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Pilots and tall things (docs/development/machines-and-chemistry/tall-things.md, HM417 to HM419): higher over one, no low run through one, and care
/// beside one. What must never happen: an aircraft under the top of a thing it is over, or a run refused for something it passes well above or beside.</summary>
public class TallPassRuleTests
{
    static TallBox Mast(double x, double z, double metres, double size = 2) => new(x, z, x + size, z + size, metres);

    [Theory]
    [InlineData(60, 60, 20)]
    [InlineData(30, 60, 0)]
    [InlineData(40, 60, 0)]
    [InlineData(30, 15, 35)]
    public void It_flies_twenty_metres_over(double tall, double own, double extra) => Assert.Equal(extra, TallPassRule.Extra(tall, own));

    /// <summary>Flown straight at a mast from far off, at three speeds, it is up before it is over it, and back at its height after.</summary>
    [Theory]
    [InlineData(4)]
    [InlineData(9)]
    [InlineData(14)]
    public void It_is_up_before_it_is_over(double speed)
    {
        var things = new List<TallBox> { Mast(-1, 100, 60) };
        const double own = 60, climb = 5, half = 3, dt = 1 / 60.0;
        double over = 0, wanted = 0, z = 0, before = 0;
        bool above = false;
        for (int tick = 0; z < 220; tick++, z += speed * dt)
        {
            var at = new FlightPose(0, z, 0);
            if (tick % 15 == 0) (wanted, above) = TallPassRule.Wanted(things, at, half, own, climb, speed);
            over = TallPassRule.Step(over, wanted, above, climb, dt);
            if (things[0].From(0, z) <= half) Assert.True(own + over >= 60 + TallPassRule.OverMetres - 0.01, $"{own + over} m over a 60 m mast at {z}");
            else if (z < 20) before = Math.Max(before, over);
        }
        Assert.Equal(0, before);
        Assert.Equal(0, over);
    }

    [Fact]
    public void One_turned_onto_a_mast_late_makes_it_up_quickly()
    {
        double over = 0;
        for (int i = 0; i < 180; i++) over = TallPassRule.Step(over, 20, above: true, metresPerSecond: 5, seconds: 1 / 60.0);
        Assert.True(over > 19, $"{over}");
    }

    [Fact]
    public void A_mast_beside_its_way_asks_for_nothing()
    {
        var things = new List<TallBox> { Mast(6, 30, 60) };
        Assert.Equal((0, false), TallPassRule.Wanted(things, new FlightPose(0, 0, 0), 3, 60, 5, 9));
        Assert.True(TallPassRule.Wanted(things, new FlightPose(4, 0, 0), 3, 60, 5, 9).Extra > 0);
    }

    [Fact]
    public void The_tallest_beneath_it_counts()
    {
        var things = new List<TallBox> { Mast(-1, -1, 45), Mast(-1, -1, 60), Mast(-1, -1, 50) };
        Assert.Equal((20, true), TallPassRule.Wanted(things, new FlightPose(0, 0, 0), 3, 60, 5, 9));
    }

    // A gun run: 80 cells of way, low from 80 to 110 at 20 m under a 60 m flight, 30 cells down and 40 up.
    static readonly LowPass Low = new(80, 110, 20, 60, 30, 40);
    static FlightPose Straight(double s) => new(0, s, 0);

    [Fact]
    public void A_run_comes_down_holds_and_climbs()
    {
        Assert.Equal(60, Low.HeightAt(0));
        Assert.Equal(40, Low.HeightAt(65), 6);
        Assert.Equal(20, Low.HeightAt(80));
        Assert.Equal(20, Low.HeightAt(110));
        Assert.Equal(40, Low.HeightAt(130), 6);
        Assert.Equal(60, Low.HeightAt(400));
        Assert.Equal(60, new LowPass(80, 110, 60, 60, 0, 0).HeightAt(90));
    }

    [Theory]
    [InlineData(0, 95, 30, true)]     // on the line
    [InlineData(0, 95, 14, false)]    // under it, by 6 m
    [InlineData(0, 95, 16, true)]     // under it, by too little
    [InlineData(5, 95, 60, false)]    // beside it
    [InlineData(2, 95, 60, true)]     // under a wing
    [InlineData(0, 30, 50, false)]    // before she comes down
    [InlineData(0, 74, 30, true)]     // where she is already too low
    [InlineData(0, 114, 30, true)]    // where she is not up again yet
    [InlineData(0, 140, 30, false)]   // where she is
    public void A_low_run_is_refused_only_where_she_would_meet_it(double x, double z, double metres, bool refused) =>
        Assert.Equal(refused ? 0 : -1, TallPassRule.Meets(Straight, Low, 50, 150, 3, new List<TallBox> { Mast(x, z, metres) }));

    [Fact]
    public void Turning_the_run_a_little_clears_it()
    {
        var things = new List<TallBox> { Mast(-1, 95, 30) };
        Assert.Equal(0, TallPassRule.Meets(Straight, Low, 50, 150, 3, things));
        var turned = new FlightPose(0, 0, 5);
        Assert.Equal(-1, TallPassRule.Meets(s => turned.Ahead(s), Low, 50, 150, 3, things));
    }

    [Fact]
    public void A_landing_is_careful_beside_the_tallest_near_enough()
    {
        var pad = new TallBox(0, 0, 10, 10, 0);
        Assert.Equal(1, TallPassRule.Beside(pad, new List<TallBox> { Mast(20, 0, 30), Mast(0, 24, 60), Mast(26, 0, 90) }));
        Assert.Equal(-1, TallPassRule.Beside(pad, new List<TallBox> { Mast(12, 0, 19), Mast(26, 0, 90) }));
        Assert.Equal(5, TallPassRule.Apart(pad, new TallBox(13, 14, 15, 16, 0)));
    }

    /// <summary>The steeper way down, at each of our aircraft's own descent and speed, is still one it can fly: it never breaks off for being too high.</summary>
    [Theory]
    [InlineData(75, 6.3)]
    [InlineData(85, 7)]
    [InlineData(50, 5)]
    public void The_steeper_approach_can_be_flown(double descentCells, double speed)
    {
        double steep = descentCells * TallPassRule.SteepShare, climb = 1, left = steep + 20;
        double slow = speed * TallPassRule.SlowShare;
        for (; left > 0; left -= slow / 60)
        {
            climb = WingFlightRule.HeightToward(climb, WingFlightRule.ApproachHeight(left, steep), 12, 1 / 60.0);
            Assert.False(WingFlightRule.TooHigh(left, climb, steep));
        }
        Assert.True(climb < 0.05, $"{climb}");
    }
}
