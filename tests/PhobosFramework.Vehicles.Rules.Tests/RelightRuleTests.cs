using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Relighting an engine that stopped in the air (D'thorga Framework 0.989.0; docs/development/airmanship.md, AM7).</summary>
public class RelightRuleTests
{
    const RelightWait Ready = RelightWait.Ready;

    const double Each = RelightRule.JetHours;

    static RelightWait[] All(int count, RelightWait wait = Ready) => Enumerable.Repeat(wait, count).ToArray();

    [Theory]
    [InlineData(false, 3000, true, RelightWait.Feed)]
    [InlineData(true, 6001, true, RelightWait.Height)]
    [InlineData(true, 6000, true, RelightWait.Ready)]
    [InlineData(true, double.NaN, true, RelightWait.Ready)]
    public void AJetNeedsFuelAndThickerAir(bool fed, double metres, bool airTurns, RelightWait waits) =>
        Assert.Equal(waits, RelightRule.Judge(fed, metres, RelightRule.Metres(CruiseLift.Jet), airTurns, false, 0));

    [Fact]
    public void OnRotorsSomethingHasToTurnIt()
    {
        double below = RelightRule.Metres(CruiseLift.Rotor);
        bool air = RelightRule.AirTurns(CruiseLift.Rotor);
        Assert.Equal(RelightWait.Turn, RelightRule.Judge(true, 4000, below, air, false, RelightRule.LeastStart - 0.01));
        Assert.Equal(RelightWait.Ready, RelightRule.Judge(true, 4000, below, air, false, RelightRule.LeastStart));
        Assert.Equal(RelightWait.Ready, RelightRule.Judge(true, 4000, below, air, true, 0));
        Assert.True(RelightRule.AirTurns(CruiseLift.Jet) && RelightRule.AirTurns(CruiseLift.Propeller));
    }

    [Fact]
    public void OneAfterAnotherAndTheTimeLeftOverGoesToTheNext()
    {
        var done = new List<float> { 0, 0, -1, 0 };
        RelightWait[] waits = All(4);
        Assert.Equal(0, RelightRule.Work(done, waits, Each / 2, Each));
        Assert.Equal(new[] { true, false, false, false }, done.Select(d => d > 0));
        // Three quarters on: the first is lit, and the second has a quarter of its time.
        Assert.Equal(1, RelightRule.Work(done, waits, Each * 0.75, Each));
        Assert.Equal(-1, done[0]);
        Assert.Equal(Each * 0.25, done[1], 5);
        Assert.Equal(2, RelightRule.Work(done, waits, 1, Each));
        Assert.All(done, d => Assert.Equal(-1, d));
        Assert.Equal(0, RelightRule.Work(done, waits, 1, Each));
    }

    [Fact]
    public void AnEngineThatCannotBeRelitIsPassedOver()
    {
        var done = new List<float> { 0.02f, 0, 0.01f };
        var waits = new[] { RelightWait.Feed, Ready, Ready };
        Assert.Equal(2, RelightRule.Next(done, waits));
        Assert.Equal(-1, RelightRule.Next(done, All(3, RelightWait.Height)));
        Assert.Equal(0, RelightRule.Work(done, All(3, RelightWait.Height), 1, Each));
        Assert.Equal(0.02f, done[0]);
    }

    [Fact]
    public void HowLongCountsThoseBeforeIt()
    {
        var done = new List<float> { 0, (float)(Each / 2), 0 };
        RelightWait[] waits = All(3);
        Assert.Equal(Each / 2, RelightRule.HoursLeft(done, waits, 1, Each), 6);
        Assert.Equal(Each * 1.5, RelightRule.HoursLeft(done, waits, 0, Each), 6);
        Assert.Equal(Each * 2.5, RelightRule.HoursLeft(done, waits, 2, Each), 6);
        Assert.True(double.IsNaN(RelightRule.HoursLeft(done, All(3, RelightWait.Turn), 0, Each)));
    }

    /// <summary>The glide is the time a relight has, so it must leave room for each engine: a jet's from the relight height, another's from its cruising
    /// height, to ground 500 m high.</summary>
    [Theory]
    [InlineData("C-17", CruiseLift.Jet, RelightRule.JetMetres, 17, 110, 4)]
    [InlineData("A-10", CruiseLift.Jet, 5000, 11, 80, 2)]
    [InlineData("Prowler", CruiseLift.Jet, RelightRule.JetMetres, 10, 100, 2)]
    [InlineData("Su-25", CruiseLift.Jet, 4000, 9, 95, 1)]
    [InlineData("Harrier", CruiseLift.Jet, RelightRule.JetMetres, 6, 110, 1)]
    [InlineData("Osprey", CruiseLift.Propeller, 4600, 4.5, 85, 2)]
    [InlineData("a helicopter", CruiseLift.Rotor, 1000, GlideRule.RotorFigure, GlideRule.RotorMetresPerSecond, 2)]
    public void TheGlideLeavesTimeForIt(string aircraft, CruiseLift lift, double metres, double figure, double metresPerSecond, int engines)
    {
        double hours = GlideRule.TicksFor(GlideRule.ReachTiles(metres, 500, figure), metresPerSecond) / WorldFlightSpeedRule.TicksPerHour;
        Assert.True(hours >= engines * RelightRule.HoursEach(lift), aircraft + " has " + hours.ToString("0.000") + " h");
    }

    [Fact]
    public void AnAircraftIsKeptWhereItsEnginesCanBeRelit()
    {
        CruiseLeg usual = CruiseRule.Leg(CruiseLift.Jet, 8534, 13716, 0.7, 1, double.NaN, 1000);
        CruiseLeg kept = CruiseRule.Leg(CruiseLift.Jet, 8534, 13716, 0.7, 1, double.NaN, 1000, relightMetres: RelightRule.JetMetres);
        Assert.Equal(CruiseLimit.Design, usual.Limit);
        Assert.Equal((RelightRule.JetMetres, CruiseLimit.Relight), (kept.HeightMetres, kept.Limit));
        // Never into the ground for it.
        Assert.Equal(CruiseLimit.Ground, CruiseRule.Leg(CruiseLift.Jet, 8534, 13716, 0.7, 1, double.NaN, 7000, relightMetres: RelightRule.JetMetres).Limit);
        // Nor any higher than it would fly anyway.
        Assert.Equal(CruiseLimit.Warmer, CruiseRule.Leg(CruiseLift.Jet, 8534, 13716, 0.7, 1, double.NaN, 1000, warmerMetres: 4000, relightMetres: RelightRule.JetMetres).Limit);
    }
}
