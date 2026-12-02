using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>The player's own order to a convoy with nobody aboard (Framework 0.407.0).</summary>
public class RoadOrderRuleTests
{
    [Theory]
    // In reach it drives, whatever the settings.
    [InlineData(false, false, true, true, false, false, RoadOrderStep.Drive)]
    [InlineData(false, false, true, true, true, false, RoadOrderStep.Drive)]
    // Out of reach, by the lost-link setting.
    [InlineData(false, false, false, true, false, false, RoadOrderStep.Hold)]
    [InlineData(false, false, false, true, true, false, RoadOrderStep.TurnBack)]
    [InlineData(false, false, false, true, false, true, RoadOrderStep.CarryOn)]
    // Reach asked only to set off, or it already goes alone: it drives on.
    [InlineData(false, false, false, false, false, false, RoadOrderStep.Drive)]
    [InlineData(false, true, false, true, false, false, RoadOrderStep.Drive)]
    // Held: stays until reach comes back, or the setting no longer asks for it.
    [InlineData(true, false, false, true, false, false, RoadOrderStep.StayHeld)]
    [InlineData(true, false, false, true, true, false, RoadOrderStep.StayHeld)]
    [InlineData(true, false, true, true, false, false, RoadOrderStep.DriveAgain)]
    [InlineData(true, false, false, false, false, false, RoadOrderStep.DriveAgain)]
    public void AnswersToReachAsTheSettingsSay(bool held, bool goesAlone, bool inTouch, bool allTheWay, bool turnBack, bool carryOn, RoadOrderStep expected) =>
        Assert.Equal(expected, RoadOrderRule.Next(held, goesAlone, inTouch, allTheWay, turnBack, carryOn));

    [Theory]
    [InlineData(true, true, true, true)]
    [InlineData(true, true, false, false)]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, true, false)]
    public void ANewOrderIsHeardAtOnceOnlyOnTheMoveAndInReach(bool sent, bool wasMoving, bool inTouch, bool expected) =>
        Assert.Equal(expected, RoadOrderRule.HeardOnTheMove(sent, wasMoving, inTouch));
}
