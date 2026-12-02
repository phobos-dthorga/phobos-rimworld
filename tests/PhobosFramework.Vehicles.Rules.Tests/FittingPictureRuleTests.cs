using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Where a fitting's picture sits on a vehicle that turns (Framework 0.418.0).</summary>
public class FittingPictureRuleTests
{
    [Theory]
    [InlineData(0, 0.5f, 2f)]
    [InlineData(1, 2f, -0.5f)]
    [InlineData(2, -0.5f, -2f)]
    [InlineData(3, -2f, 0.5f)]
    public void APlaceNearTheFrontRightStaysThereHoweverTheVehicleFaces(int facing, float x, float z) =>
        Assert.Equal((x, z), FittingPictureRule.Turned(0.5f, 2f, facing));

    [Fact]
    public void WhereNobodyPlacedItTheFrontIsTakenAndBehindTheTurretOnAGunCarrier()
    {
        Assert.True(FittingPictureRule.DefaultFront(6, hasTurret: false) > 0);
        Assert.Equal(-FittingPictureRule.DefaultFront(6, hasTurret: false), FittingPictureRule.DefaultFront(6, hasTurret: true));
        // Never off the vehicle's end.
        Assert.True(FittingPictureRule.DefaultFront(4, hasTurret: false) < 2f);
    }
}
