using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>A vehicle held by another, and the people in it (Framework 0.898.1; LL17 and LL18 of the low loader's record).</summary>
public class HeldVehicleRulesTests
{
    /// <summary>Vehicle Framework's own wait before an idle crew gets down.</summary>
    const int FiveHours = 12500;

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void PicturesShowOnTheMapOrWhileItsCarrierDrawsIt(bool onMap, bool drawn, bool shown) => Assert.Equal(shown, CarriedRule.Shown(onMap, drawn));

    [Fact]
    public void PicturesAreLaidOnceACarry()
    {
        Assert.True(CarriedRule.LayNow(onMap: false, drawnByCarrier: true, laid: false));
        Assert.False(CarriedRule.LayNow(onMap: false, drawnByCarrier: true, laid: true));
    }

    [Fact]
    public void AVehicleOnTheMapOrOutOfSightLaysNothingForACarry()
    {
        Assert.False(CarriedRule.LayNow(onMap: true, drawnByCarrier: true, laid: false));
        Assert.False(CarriedRule.LayNow(onMap: false, drawnByCarrier: false, laid: false));
    }

    [Fact]
    public void RidersGetDownAfterFiveHoursStandingAndNotBefore()
    {
        int idle = 0;
        for (int tick = 1; tick < FiveHours; tick++) idle = HeldRiderRule.Idle(idle, 1, onMap: true, standing: true);
        Assert.False(HeldRiderRule.GetDown(idle, FiveHours));
        idle = HeldRiderRule.Idle(idle, 1, onMap: true, standing: true);
        Assert.True(HeldRiderRule.GetDown(idle, FiveHours));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void MovingOrLeavingTheMapStartsTheWaitAgain(bool onMap, bool standing)
    {
        Assert.Equal(0, HeldRiderRule.Idle(FiveHours - 1, 1, onMap, standing));
        Assert.False(HeldRiderRule.GetDown(HeldRiderRule.Idle(FiveHours, 1, onMap, standing), FiveHours));
    }

    [Fact]
    public void ABrokenCountOrNoLimitNeverTurnsThemOut()
    {
        Assert.Equal(1, HeldRiderRule.Idle(-50, 1, onMap: true, standing: true));
        Assert.Equal(7, HeldRiderRule.Idle(7, -3, onMap: true, standing: true));
        Assert.False(HeldRiderRule.GetDown(FiveHours, 0));
    }

    [Theory]
    [InlineData(true, true, true, false)]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, true, true)]
    [InlineData(false, false, false, false)]
    public void AConvoyGoesOnWhileAnyoneIsLeftAndTheyComeForwardIfTheyMust(bool ahead, bool held, bool goesOn, bool comeForward)
    {
        Assert.Equal(goesOn, HeldRiderRule.ConvoyGoesOn(ahead, held));
        Assert.Equal(comeForward, HeldRiderRule.ComeForward(ahead, held));
    }
}
