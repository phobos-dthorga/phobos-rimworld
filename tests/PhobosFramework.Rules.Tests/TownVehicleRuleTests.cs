using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>How many vehicles a town keeps against VehicleRaid's budget (Framework 0.543.0, VR12 and VR13).</summary>
public class TownVehicleRuleTests
{
    [Fact]
    public void An_ordinary_town_keeps_the_budget_as_it_is()
    {
        Assert.Equal(1.0, TownVehicleRule.Size(TownVehicleRule.OrdinaryPeople), 6);
        Assert.Equal(1.0, TownVehicleRule.Share(TownVehicleRule.OrdinaryPeople, 1.0, 1.0), 6);
    }

    [Fact]
    public void Size_follows_the_people_within_its_bounds()
    {
        Assert.Equal(TownVehicleRule.LeastSize, TownVehicleRule.Size(20), 6);
        Assert.Equal(TownVehicleRule.MostSize, TownVehicleRule.Size(4000), 6);
        Assert.True(TownVehicleRule.Size(180) < TownVehicleRule.Size(900));
        Assert.Equal(1.0, TownVehicleRule.Size(0), 6);
    }

    [Fact]
    public void The_storyteller_only_ever_softens()
    {
        Assert.Equal(TownVehicleRule.LeastMercy, TownVehicleRule.Mercy(0), 6);
        Assert.Equal(1.0, TownVehicleRule.Mercy(1), 6);
        Assert.Equal(1.0, TownVehicleRule.Mercy(1.4), 6);
        Assert.Equal(1.0, TownVehicleRule.Mercy(double.NaN), 6);
    }

    [Fact]
    public void A_beaten_town_keeps_fewer_but_never_none()
    {
        Assert.Equal(0.5, TownVehicleRule.Share(TownVehicleRule.OrdinaryPeople, 0.5, 1.0), 6);
        Assert.Equal(TownVehicleRule.LeastShare, TownVehicleRule.Share(20, 0.1, 0.0), 6);
        Assert.Equal(TownVehicleRule.MostSize, TownVehicleRule.Share(100000, 1.0, 1.0), 6);
    }
}
