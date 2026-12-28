using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class FlightSightRuleTests
{
    [Theory]
    [InlineData(true, false, true, false, true)]      // a truck's gun: the ground's own answer, whatever else
    [InlineData(false, false, false, false, false)]   // a truck behind a wall sees nothing over it
    [InlineData(false, true, false, false, true)]     // a circling gunship sees over the wall
    [InlineData(false, true, true, false, false)]     // but not through a roof
    [InlineData(false, true, false, true, false)]     // nor through smoke a gun cannot see through
    [InlineData(true, true, true, false, true)]       // and what the ground's line shows it still sees
    public void FromTheAirOnlyARoofOrSmokeHides(bool ground, bool airborne, bool roofed, bool obscured, bool seen) =>
        Assert.Equal(seen, FlightSightRule.Sees(ground, airborne, roofed, obscured));

    [Theory]
    [InlineData(12)]
    [InlineData(18)]
    public void AShotClearsAWallTwoCellsShortOfItsTarget(float distance)
    {
        float height = FlightSightRule.ShotHeight(1.5f, 40f, distance, targetRoofed: false);
        float overTheWall = FlightSightRule.AimedAt + (height - FlightSightRule.AimedAt) * FlightSightRule.ClearsWallWithin / distance;
        Assert.True(overTheWall >= FlightSightRule.WallHeight - 0.001f);
        Assert.True(height <= FlightSightRule.MostHeight);
    }

    [Fact]
    public void AFarShotStopsAtTheMostThatDrawsWell() => Assert.Equal(FlightSightRule.MostHeight, FlightSightRule.ShotHeight(1.5f, 40f, 60f, false));

    [Fact]
    public void AnAircraftLowerThanThatShootsFromWhereItIs() => Assert.Equal(4f, FlightSightRule.ShotHeight(1.5f, 4f, 30f, false));

    [Fact]
    public void NeverLowerThanTheGunItself()
    {
        Assert.Equal(1.5f, FlightSightRule.ShotHeight(1.5f, 0.2f, 30f, false));
        Assert.Equal(1.5f, FlightSightRule.ShotHeight(1.5f, 40f, 30f, targetRoofed: true));
    }

    [Theory]
    [InlineData(0, -1, 0, -90)]     // flying north, something to the west: on its left
    [InlineData(90, 0, 1, -90)]     // flying east, something to the north: on its left
    [InlineData(180, -1, 0, 90)]    // flying south, something to the west: on its right
    [InlineData(350, 0, 1, 10)]     // across north
    public void LeftOfTheNoseIsBelowNought(double heading, double dx, double dz, double off) =>
        Assert.Equal(off, FlightSightRule.OffNose(heading, dx, dz), 3);
}
