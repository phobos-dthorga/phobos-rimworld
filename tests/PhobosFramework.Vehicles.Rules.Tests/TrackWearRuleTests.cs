using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class TrackWearRuleTests
{
    [Fact]
    public void AParkedVehicleCoversNoGround() => Assert.Equal(0, TrackWearRule.Travel(moving: false, carried: false, 10, 10));

    [Fact]
    public void ACarriedVehicleCoversNoGroundOfItsOwn() => Assert.Equal(0, TrackWearRule.Travel(moving: true, carried: true, 10, 10));

    [Fact]
    public void AtItsDesignSpeedAnHourIsAnHour() => Assert.Equal(1, TrackWearRule.Travel(true, false, 8, 8), 6);

    [Fact]
    public void HalfItsSpeedIsHalfTheDistance() => Assert.Equal(0.5, TrackWearRule.Travel(true, false, 4, 8), 6);

    [Fact]
    public void ACrawlStillCountsAtTheFloor() => Assert.Equal(TrackWearRule.LeastPace, TrackWearRule.Travel(true, false, 0.1, 8), 6);

    [Fact]
    public void FlatOutIsCapped() => Assert.Equal(TrackWearRule.MostPace, TrackWearRule.Travel(true, false, 40, 8), 6);

    [Fact]
    public void AnUnmeasuredSpeedCountsAsItsOwnPace() => Assert.Equal(1, TrackWearRule.Travel(true, false, 0, 8), 6);

    [Fact]
    public void OffTheMapAndOutOfACaravanIsCarried() => Assert.True(TrackWearRule.Carried(spawned: false, inCaravan: false));

    [Fact]
    public void InACaravanIsNotCarried() => Assert.False(TrackWearRule.Carried(spawned: false, inCaravan: true));

    [Fact]
    public void OnAMapIsNotCarried() => Assert.False(TrackWearRule.Carried(spawned: true, inCaravan: false));

    [Fact]
    public void AWarVehicleWearsAtAThird() => Assert.Equal(1.0 / 3.0, TrackWearRule.ClassShare(war: true), 6);

    [Fact]
    public void AnyOtherVehicleWearsInFull() => Assert.Equal(1, TrackWearRule.ClassShare(war: false));
}
