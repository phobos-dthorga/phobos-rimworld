using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>The player's own order to a convoy with nobody aboard (Framework 0.407.0).</summary>
public class RoadOrderRuleTests
{
    const int Soon = RoadOrderRule.ReliefTicks - 1;
    const int Long = RoadOrderRule.ReliefTicks;

    [Theory]
    // Somebody at its controls: it drives, whatever its standing order.
    [InlineData(false, true, 0, LostLinkChoice.Hold, RoadOrderStep.Drive)]
    [InlineData(false, true, 0, LostLinkChoice.ComeBack, RoadOrderStep.Drive)]
    // Nobody for a moment: it stands, and nothing is acted on.
    [InlineData(false, false, 0, LostLinkChoice.Hold, RoadOrderStep.Stand)]
    [InlineData(false, false, Soon, LostLinkChoice.ComeBack, RoadOrderStep.Stand)]
    [InlineData(false, false, Soon, LostLinkChoice.CarryOn, RoadOrderStep.Stand)]
    // Too long: by its standing order.
    [InlineData(false, false, Long, LostLinkChoice.Hold, RoadOrderStep.Hold)]
    [InlineData(false, false, Long, LostLinkChoice.ComeBack, RoadOrderStep.TurnBack)]
    [InlineData(false, false, Long, LostLinkChoice.CarryOn, RoadOrderStep.CarryOn)]
    // Held: until somebody is back.
    [InlineData(true, false, Long, LostLinkChoice.Hold, RoadOrderStep.StayHeld)]
    [InlineData(true, false, Long, LostLinkChoice.ComeBack, RoadOrderStep.StayHeld)]
    [InlineData(true, true, 0, LostLinkChoice.Hold, RoadOrderStep.DriveAgain)]
    public void AnOperatedConvoyFollowsItsStandingOrder(bool held, bool operated, int lostFor, LostLinkChoice choice, RoadOrderStep expected) =>
        Assert.Equal(expected, RoadOrderRule.Next(held, operated, lostFor, choice));

    [Theory]
    [InlineData(RoadOrderStep.Drive, false)]
    [InlineData(RoadOrderStep.DriveAgain, false)]
    [InlineData(RoadOrderStep.TurnBack, false)]
    [InlineData(RoadOrderStep.CarryOn, false)]
    [InlineData(RoadOrderStep.Stand, true)]
    [InlineData(RoadOrderStep.StayHeld, true)]
    [InlineData(RoadOrderStep.Hold, true)]
    public void ItStandsStillOnlyWhileItWaits(RoadOrderStep step, bool expected) => Assert.Equal(expected, RoadOrderRule.Stands(step));

    [Theory]
    // Driven by its route kit: in reach.
    [InlineData(true, true, false, false, true, true)]
    [InlineData(true, true, false, false, false, false)]
    // Driven by an operator: while there is one.
    [InlineData(true, true, true, true, false, true)]
    [InlineData(true, true, true, false, true, false)]
    // Standing still, or never sent: somebody has to tell it.
    [InlineData(true, false, false, false, true, false)]
    [InlineData(false, true, false, false, true, false)]
    public void ANewOrderIsHeardAtOnceOnlyByWhoeverDrivesIt(bool sent, bool wasMoving, bool operatorNeeded, bool operated, bool inTouch, bool expected) =>
        Assert.Equal(expected, RoadOrderRule.HeardOnTheMove(sent, wasMoving, operatorNeeded, operated, inTouch));

    [Theory]
    [InlineData(1, 3, false, 1)]
    [InlineData(1, 3, true, 2)]
    [InlineData(2, 3, true, 0)]
    [InlineData(-1, 3, false, 0)]
    [InlineData(0, 0, true, -1)]
    public void ARunTakesUpWhereItWasInterrupted(int at, int stops, bool stoodAtIt, int expected) =>
        Assert.Equal(expected, RoadOrderRule.StopAfterDetour(at, stops, stoodAtIt));
}
