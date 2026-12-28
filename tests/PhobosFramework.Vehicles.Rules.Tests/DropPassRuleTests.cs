using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class DropPassRuleTests
{
    [Fact]
    public void TheMainKindIsCentredOnTheReleasePointAndTheRestFollow()
    {
        List<DropStick> sticks = DropPassRule.Sticks(5, 0.5, 3, 1, 2, 2, 6);
        Assert.Equal(new[] { ParachuteLoad.Person, ParachuteLoad.Bundle, ParachuteLoad.Vehicle }, sticks.ConvertAll(s => s.Kind));
        Assert.Equal(0, sticks[0].Middle, 9);
        Assert.Equal(12, sticks[0].Last - sticks[0].First, 9);    // four gaps of half a second at six cells a second
        Assert.Equal(12, sticks[1].Last - sticks[1].First, 9);
        Assert.Equal(12, sticks[2].Last - sticks[2].First, 9);
        Assert.Equal(sticks[0].Last, sticks[1].First, 9);
        Assert.Equal(sticks[1].Last, sticks[2].First, 9);
    }

    [Fact]
    public void WithoutPeopleTheNextKindIsTheMainOne()
    {
        List<DropStick> sticks = DropPassRule.Sticks(0, 0.5, 4, 0.5, 1, 2, 8);
        Assert.Equal(ParachuteLoad.Bundle, sticks[0].Kind);
        Assert.Equal(0, sticks[0].Middle, 9);
        Assert.Equal(sticks[0].Last, sticks[1].Last, 9);
    }

    [Fact]
    public void NothingAboardIsNoStick() => Assert.Empty(DropPassRule.Sticks(0, 1, 0, 1, 0, 1, 6));

    [Fact]
    public void OneOfAKindLeavesOverThePoint()
    {
        DropStick only = Assert.Single(DropPassRule.Sticks(1, 0.5, 0, 1, 0, 1, 6));
        Assert.Equal((0.0, 0.0), (only.First, only.Last));
    }

    /// <summary>What the preview draws is where the ramp is: the lead-in ends with her ramp, not her middle, over the first load's place.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    [InlineData(215)]
    public void HerRampIsOverTheFirstLoadsPlaceAsTheLeadInEnds(double heading)
    {
        var bounds = new FlightBounds(8, 242, 8, 242);
        var release = new FlightPose(120, 130, heading);
        const double first = -6, ramp = 5;
        RunPath path = AttackRunRule.Join(new FlightPose(60, 60, 20), DropPassRule.JoinPoint(release, first, ramp), 12, bounds);
        double opens = path.Length + DropPassRule.LeadInCells;
        Assert.Equal(first, DropPassRule.RampAlong(path, opens, first), 9);
        FlightPose rampAt = path.At(opens).Ahead(-ramp), place = release.Ahead(first);
        Assert.InRange(Math.Abs(rampAt.X - place.X) + Math.Abs(rampAt.Z - place.Z), 0, 1e-6);
        Assert.True(DropPassRule.RampAlong(path, opens - 1, first) < first);
    }
}
