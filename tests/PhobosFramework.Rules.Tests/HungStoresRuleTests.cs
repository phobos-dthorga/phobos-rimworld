using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

/// <summary>Stations and stores (HungStoresRule, Framework 0.929.0): the weights and figures are those of docs/development/vehicle-f35b-stores.md.</summary>
public class HungStoresRuleTests
{
    const double Gbu32 = 460, Gbu31 = 925, Gbu12 = 230, Aim120 = 160, Pylon = 120;

    [Theory]
    [InlineData(StationPlace.Bay, 500, true, Gbu32, 1, false, StoreFit.Fits)]
    [InlineData(StationPlace.Bay, 500, true, Gbu32, 2, false, StoreFit.TooHeavy)]
    [InlineData(StationPlace.Bay, 5000, true, Gbu31, 1, true, StoreFit.OutsideOnly)]
    [InlineData(StationPlace.Wing, 2270, true, Gbu31, 1, true, StoreFit.Fits)]
    [InlineData(StationPlace.Wing, 135, true, Aim120, 1, false, StoreFit.TooHeavy)]
    [InlineData(StationPlace.Wing, 2270, false, Gbu12, 1, false, StoreFit.WrongKind)]
    public void AStationTakesWhatItCanHold(StationPlace place, double most, bool kind, double each, int count, bool outsideOnly, StoreFit expected) =>
        Assert.Equal(expected, HungStoresRule.Fit(place, most, kind, each, count, outsideOnly));

    [Theory]
    [InlineData(500, 93, 4, 4)]
    [InlineData(300, 93, 4, 3)]
    [InlineData(500, 460, 1, 1)]
    [InlineData(100, 460, 1, 0)]
    [InlineData(100, 0, 2, 2)]
    public void ARackHoldsAsManyAsTheStationsWeightAllows(double most, double each, int rack, int expected) => Assert.Equal(expected, HungStoresRule.MostThere(most, each, rack));

    [Fact]
    public void AHeavierThingTakesLongerToHang()
    {
        Assert.Equal(595, HungStoresRule.FitTicks(Gbu12));
        Assert.Equal(1638, HungStoresRule.FitTicks(Gbu31));
        Assert.Equal(250, HungStoresRule.FitTicks(-5));
    }

    /// <summary>The record's row "One GBU-32, inner left wing": 580 kg with its pylon, 0.24 m² more to a radar, and 6 % of her reach.</summary>
    [Fact]
    public void OneBombUnderAWingCostsWhatThePageSays()
    {
        StoresSum sum = HungStoresRule.Sum(new[] { new HungStore(StationPlace.Wing, 1, Pylon, 0.10, 0.03), new HungStore(StationPlace.Wing, 1, Gbu32, 0.14, 0.03) });
        Assert.Equal(580, sum.Kilograms, 6);
        Assert.Equal(0.24, sum.OutsideSquareMetres, 6);
        Assert.Equal(0.06, sum.OutsideLoss, 6);
    }

    /// <summary>"2+2": two bombs and two missiles inside weigh 1,240 kg and cost nothing else.</summary>
    [Fact]
    public void WhatIsInsideIsOnlyWeight()
    {
        StoresSum sum = HungStoresRule.Sum(new[] { new HungStore(StationPlace.Bay, 2, Gbu32, 0.14, 0.03), new HungStore(StationPlace.Bay, 2, Aim120, 0.08, 0.015) });
        Assert.Equal(new StoresSum(1240, 0, 0), sum);
        Assert.Equal(new StoresSum(0, 0, 0), HungStoresRule.Sum(new[] { new HungStore(StationPlace.Wing, 0, Gbu32, 0.14, 0.03) }));
    }

    /// <summary>In the open first, the furthest out first, left before right; then the bays.</summary>
    [Fact]
    public void PairsLeaveFromBothSidesAndTheBaysLast()
    {
        var stations = new List<StationSpot>
        {
            new(StationPlace.Bay, 0.4, 0), new(StationPlace.Bay, -0.4, 0), new(StationPlace.Centreline, 0, 0),
            new(StationPlace.Wing, 1.2, 0), new(StationPlace.Wing, -1.2, 0), new(StationPlace.Wing, 2.1, 0), new(StationPlace.Wing, -2.1, 0),
        };
        Assert.Equal(new[] { 6, 5, 4, 3, 2, 1, 0 }, HungStoresRule.EmptyingOrder(stations));
        Assert.Equal(new[] { 0 }, HungStoresRule.EmptyingOrder(stations.Take(1).ToList()));
    }

    [Theory]
    [InlineData(45, 23)]
    [InlineData(460, 53)]
    [InlineData(925, 71)]
    [InlineData(0, 10)]
    public void AThingThatFallsHurtsByItsWeight(double kilograms, int expected) => Assert.Equal(expected, HungStoresRule.FallHarm(kilograms));
}
