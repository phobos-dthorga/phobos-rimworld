using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>A crew that acts on cold fuel (D'thorga Framework 0.988.0; docs/development/airmanship.md, AM5 and AM6).</summary>
public class ColdFuelRuleTests
{
    /// <summary>The C-17's cruising figures (Loadouts_C17.xml) with the fuel system's Mach number and rate (Systems_EngineFeed.xml).</summary>
    static readonly ColdFlyer Transport = new(CruiseLift.Jet, 8534, 0.7, ColdFuelRule.FastShare(CruiseLift.Jet), 0.5);

    static List<ColdTile> Way(double celsius, int tiles = 10, double metres = 300) => Enumerable.Repeat(new ColdTile(celsius, metres), tiles).ToList();

    [Fact]
    public void TheFuelStopsHalfWayFromFreezingToSolid()
    {
        Assert.Equal(-52, ColdFuelRule.StopsCelsius, 9);
        Assert.Equal(EngineFeedRule.FrozenStops, EngineFeedRule.Frozen(ColdFuelRule.StopsCelsius, ColdFuelRule.FreezesCelsius, ColdFuelRule.SolidCelsius), 9);
        Assert.True(ColdFuelRule.NearFreezingCelsius > ColdFuelRule.FreezesCelsius);
    }

    [Fact]
    public void WarmEnoughAirKeepsItsUsualHeight()
    {
        ColdChoice choice = ColdFuelRule.Choose(Way(10), Transport, 8534, 600);
        Assert.Equal(8534, choice.Metres, 6);
        Assert.False(choice.Faster);
        Assert.True(choice.Warm);
    }

    [Fact]
    public void ItComesDownAStepAtATimeUntilTheAirIsWarmEnough()
    {
        // Over ground at -15 °C the air at 8,534 m is about -69 °C, some 20 °C warmer where it meets the aircraft: too cold.
        List<ColdTile> way = Way(-15);
        ColdChoice choice = ColdFuelRule.Choose(way, Transport, 8534, 600);
        Assert.True(choice.Metres < 8534);
        Assert.Equal(0, (8534 - choice.Metres) % ColdFuelRule.StepMetres, 6);
        Assert.False(choice.Faster);
        Assert.True(choice.Warm);
        // A step higher would not do.
        Assert.True(ColdFuelRule.Coldest(way, Transport, choice.Metres + ColdFuelRule.StepMetres, false) < ColdFuelRule.NearFreezingCelsius);
    }

    [Fact]
    public void TwoThousandMetresLowerIsAboutNineDegreesWarmer()
    {
        // The record's sources give about 7 °C for 7,000 ft (2,100 m), indicative only: the air's own fall less the warmth its lower speed no longer gives.
        List<ColdTile> way = Way(-15);
        double warmer = ColdFuelRule.Coldest(way, Transport, 6534, false) - ColdFuelRule.Coldest(way, Transport, 8534, false);
        Assert.InRange(warmer, 8, 11);
    }

    [Fact]
    public void ItFliesFasterOnlyWhereItCanGoNoLower()
    {
        // Bitter cold down to the ground: at the lowest it may fly the air is still too cold, so it is pushed too.
        List<ColdTile> way = Way(-50);
        ColdChoice choice = ColdFuelRule.Choose(way, Transport, 8534, 2000);
        Assert.Equal(2000, choice.Metres, 6);
        Assert.True(choice.Faster);
        Assert.True(choice.ColdestCelsius > ColdFuelRule.Coldest(way, Transport, 2000, false));
        // One that cannot be pushed stays as it is, however cold.
        ColdChoice helicopter = ColdFuelRule.Choose(way, new ColdFlyer(CruiseLift.Rotor, 1000, 0.2, ColdFuelRule.FastShare(CruiseLift.Rotor), 0.5), 1000, 600);
        Assert.False(helicopter.Faster);
        Assert.Equal(600, helicopter.Metres, 6);
        Assert.False(helicopter.Warm);
    }

    [Fact]
    public void ItNeverGoesBelowTheGroundsClearanceNorAboveItsUsualHeight()
    {
        foreach (double celsius in new double[] { -70, -45, -30, -10, 20 })
        {
            ColdChoice choice = ColdFuelRule.Choose(Way(celsius), Transport, 8534, 3100);
            Assert.InRange(choice.Metres, 3100, 8534);
        }
        // Held up by high ground: its usual height is the lowest it may fly.
        Assert.Equal(4000, ColdFuelRule.Choose(Way(-45), Transport, 4000, 4000).Metres, 6);
    }

    [Fact]
    public void TheColdestTileOfTheWayDecides()
    {
        List<ColdTile> way = Way(5);
        double mild = ColdFuelRule.Coldest(way, Transport, 8534, false);
        way.Insert(5, new ColdTile(-40, 300));
        Assert.True(ColdFuelRule.Coldest(way, Transport, 8534, false) < mild - 20);
        Assert.True(double.IsNaN(ColdFuelRule.Coldest(new List<ColdTile>(), Transport, 8534, false)));
    }

    [Fact]
    public void ItGoesDownAtOnceAndUpOnlyWithAMargin()
    {
        var high = new ColdChoice(8534, false, double.NaN);
        List<ColdTile> cold = Way(-15);
        ColdChoice down = ColdFuelRule.Next(cold, Transport, 8534, 600, high);
        Assert.True(down.Metres < 8534);
        // The same air again: it stays where it is.
        Assert.Equal(down.Metres, ColdFuelRule.Next(cold, Transport, 8534, 600, down).Metres, 6);
        // A little milder, less than the margin over what the next step up asks: still no climb.
        double upMet = ColdFuelRule.Coldest(cold, Transport, down.Metres + ColdFuelRule.StepMetres, false);
        double justWarm = ColdFuelRule.NearFreezingCelsius - upMet + 0.3;
        List<ColdTile> milder = Way(-15 + justWarm);
        Assert.True(ColdFuelRule.Coldest(milder, Transport, down.Metres + ColdFuelRule.StepMetres, false) > ColdFuelRule.NearFreezingCelsius);
        Assert.Equal(down.Metres, ColdFuelRule.Next(milder, Transport, 8534, 600, down).Metres, 6);
        // Plainly warm: all the way back up.
        Assert.Equal(8534, ColdFuelRule.Next(Way(20), Transport, 8534, 600, down).Metres, 6);
    }

    [Fact]
    public void ItSlowsAgainOnceTheAirIsWarmWithoutTheSpeed()
    {
        var pushed = new ColdChoice(2000, true, double.NaN);
        Assert.True(ColdFuelRule.Next(Way(-50), Transport, 8534, 2000, pushed).Faster);
        Assert.False(ColdFuelRule.Next(Way(-10), Transport, 8534, 2000, pushed).Faster);
    }

    [Fact]
    public void TheFuelFollowsTheAirSlowly()
    {
        Assert.Equal(-20, ColdFuelRule.After(-20, -60, 0, 0.5), 9);
        // Half an hour's share at 0.5 an hour: 1 - e^-0.25.
        Assert.Equal(-28.85, ColdFuelRule.After(-20, -60, 0.5, 0.5), 2);
        Assert.InRange(ColdFuelRule.After(-20, -60, 24, 0.5), -60, -59.9);
        // The same hours in one step or in many come to the same.
        double fuel = -20;
        for (int i = 0; i < 10; i++) fuel = ColdFuelRule.After(fuel, -60, 0.2, 0.5);
        Assert.Equal(ColdFuelRule.After(-20, -60, 2, 0.5), fuel, 9);
    }

    [Fact]
    public void AForecastSaysWhereTheFuelComesNearFreezingAndWhereItStops()
    {
        var air = Enumerable.Repeat(-60.0, 40).ToList();
        var hours = Enumerable.Repeat(0.25, 40).ToList();
        ColdForecast ahead = ColdFuelRule.Forecast(0, air, hours, 0.5);
        Assert.True(ahead.Stops);
        Assert.True(ahead.NearAt > 0 && ahead.NearAt < ahead.StopsAt);
        // The time to -52 °C from 0 °C in air at -60 °C: 2 ln(60/8) hours.
        Assert.Equal(2 * System.Math.Log(60.0 / 8), ahead.HoursToStop, 1);
        // Too short a way to freeze.
        ColdForecast brief = ColdFuelRule.Forecast(0, air.Take(4).ToList(), hours, 0.5);
        Assert.False(brief.Stops);
        Assert.Equal(-1, brief.NearAt);
        Assert.True(double.IsPositiveInfinity(brief.HoursToStop));
        // Near freezing, or frozen, as it sets out.
        Assert.Equal(0, ColdFuelRule.Forecast(-41, air, hours, 0.5).NearAt);
        Assert.Equal(0, ColdFuelRule.Forecast(-53, air, hours, 0.5).HoursToStop, 9);
        // Air that is cold, but never cold enough.
        Assert.False(ColdFuelRule.Forecast(-41, Enumerable.Repeat(-50.0, 400).ToList(), Enumerable.Repeat(1.0, 400).ToList(), 0.5).Stops);
    }

    [Fact]
    public void APlaceReachedInTimeComesFirstThenHomeThenTheNearest()
    {
        (bool, GlidePlace, double) nearOpen = (true, GlidePlace.Open, 2), farHome = (true, GlidePlace.Home, 12), tooFarHome = (false, GlidePlace.Home, 30),
            nearHarsh = (false, GlidePlace.Harsh, 1);
        Assert.True(ColdFuelRule.Compare(farHome, nearOpen) < 0);
        Assert.True(ColdFuelRule.Compare(nearOpen, tooFarHome) < 0);
        // Nothing in time: whatever it gets nearest to before its engines stop.
        Assert.True(ColdFuelRule.Compare(nearHarsh, tooFarHome) < 0);
        Assert.Equal(0, ColdFuelRule.Compare(farHome, farHome));
    }

    [Fact]
    public void PushingItCostsTheSquareOfTheSpeedOverTheSameGround()
    {
        CruiseLeg plain = CruiseRule.Leg(CruiseLift.Jet, 8534, 13716, 1, 1, double.NaN, 600, warmerMetres: 5534);
        CruiseLeg pushed = CruiseRule.Leg(CruiseLift.Jet, 8534, 13716, 1, 1, double.NaN, 600, warmerMetres: 5534, faster: 1.08);
        Assert.Equal(CruiseLimit.Warmer, plain.Limit);
        Assert.Equal(5534, plain.HeightMetres, 6);
        Assert.Equal(1.08, pushed.SpeedFactor / plain.SpeedFactor, 9);
        Assert.Equal(1.08 * 1.08, pushed.FuelPerDistance / plain.FuelPerDistance, 9);
        // Lower costs fuel, as any low leg does.
        Assert.True(plain.FuelPerDistance > 1);
        Assert.Equal(1, ColdFuelRule.FastFuel(1), 9);
    }

    [Fact]
    public void TheGroundAndTheOxygenLineStillHold()
    {
        // Kept down to a height under the ground's clearance, it flies the clearance; and never higher than somebody aboard can breathe.
        CruiseLeg ground = CruiseRule.Leg(CruiseLift.Jet, 8534, 13716, 1, 1, double.NaN, 4000, warmerMetres: 3000);
        Assert.Equal(4000, ground.HeightMetres, 6);
        Assert.Equal(CruiseLimit.Ground, ground.Limit);
        CruiseLeg oxygen = CruiseRule.Leg(CruiseLift.Jet, 8534, 13716, 1, 1, 3810, 600, warmerMetres: 6000);
        Assert.Equal(3810, oxygen.HeightMetres, 6);
        Assert.Equal(CruiseLimit.Oxygen, oxygen.Limit);
        // A leg nobody keeps low is as it was.
        Assert.Equal(CruiseRule.Leg(CruiseLift.Jet, 8534, 13716, 1, 1, double.NaN, 600), CruiseRule.Leg(CruiseLift.Jet, 8534, 13716, 1, 1, double.NaN, 600, warmerMetres: 9000));
    }
}
