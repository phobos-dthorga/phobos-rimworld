using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class AuthorDropRuleTests
{
    [Theory]
    [InlineData("Pawns", ParachuteLoad.Person)]
    [InlineData("Cargo", ParachuteLoad.Bundle)]
    [InlineData("Vehicle", ParachuteLoad.Vehicle)]
    public void WhatFallsUnderACanopyIsOneOfOurLoads(string kind, ParachuteLoad load) => Assert.Equal(load, AuthorDropRule.Load(kind, parachutes: true));

    [Theory]
    [InlineData("Flares", true)]
    [InlineData("DisruptorFlares", true)]
    [InlineData("SomethingNew", true)]
    [InlineData(null, true)]
    [InlineData("Cargo", false)]
    [InlineData("Pawns", false)]
    public void FlaresFreeFallsAndUnknownKindsAreLeftAlone(string? kind, bool parachutes) => Assert.Null(AuthorDropRule.Load(kind, parachutes));

    [Fact]
    public void StillAirLeavesHisScatterAsItIs() => Assert.Equal(0, AuthorDropRule.MoreScatter(driftCells: 0, markerShare: 1, hisCells: 2));

    [Fact]
    public void WindWidensHisScatterToOurs()
    {
        // A jumper from 1,000 ft in 13 kt drifts 390 m, 52 cells on the map; the crew aims for that, and 6.7 cells of scatter are left.
        double drift = ParachuteRule.DriftMetres(ParachuteRule.Person.DriftConstant, ParachuteRule.Person.PlannedFeet, 13) * ParachuteRule.MapDriftShare / 1.5;
        Assert.Equal(52, drift, 6);
        double more = AuthorDropRule.MoreScatter(drift, 1, 2);
        Assert.Equal(4.7, more, 6);
        Assert.Equal(ParachuteRule.ScatterCells(drift), 2 + more, 6);
    }

    [Fact]
    public void AMarkerNarrowsIt()
    {
        Assert.Equal(6.7 * 0.5 - 2, AuthorDropRule.MoreScatter(52, 0.5, 2), 6);
        Assert.Equal(0, AuthorDropRule.MoreScatter(10, 0.5, 2));
    }
}
