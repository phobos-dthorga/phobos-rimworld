using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class AutonomousFlightRuleTests
{
    const int Delay = 600, Loiter = 2500;

    [Fact]
    public void ALinkHeldKeepsItOnItsLeg() =>
        Assert.Equal(FlightLink.Linked, AutonomousFlightRule.Next(FlightLink.Linked, true, 0, Delay, Loiter));

    [Fact]
    public void ALostLinkWaitsThenLoitersThenGoesHome()
    {
        Assert.Equal(FlightLink.Waiting, AutonomousFlightRule.Next(FlightLink.Linked, false, 0, Delay, Loiter));
        Assert.Equal(FlightLink.Waiting, AutonomousFlightRule.Next(FlightLink.Waiting, false, Delay - 1, Delay, Loiter));
        Assert.Equal(FlightLink.Loitering, AutonomousFlightRule.Next(FlightLink.Waiting, false, Delay, Delay, Loiter));
        Assert.Equal(FlightLink.Loitering, AutonomousFlightRule.Next(FlightLink.Loitering, false, Delay + Loiter - 1, Delay, Loiter));
        Assert.Equal(FlightLink.GoingHome, AutonomousFlightRule.Next(FlightLink.Loitering, false, Delay + Loiter, Delay, Loiter));
        Assert.Equal(FlightLink.GoingHome, AutonomousFlightRule.Next(FlightLink.GoingHome, false, 99999, Delay, Loiter));
    }

    [Fact]
    public void ALookLateStillSkipsStraightToWhereItShouldBe() =>
        Assert.Equal(FlightLink.GoingHome, AutonomousFlightRule.Next(FlightLink.Waiting, false, Delay + Loiter, Delay, Loiter));

    [Fact]
    public void TheLinkBackTakesItBackToItsLeg()
    {
        Assert.Equal(FlightLink.Linked, AutonomousFlightRule.Next(FlightLink.GoingHome, true, 0, Delay, Loiter));
        Assert.True(AutonomousFlightRule.Resumes(FlightLink.Loitering, FlightLink.Linked));
        Assert.True(AutonomousFlightRule.Resumes(FlightLink.GoingHome, FlightLink.Linked));
        Assert.False(AutonomousFlightRule.Resumes(FlightLink.Waiting, FlightLink.Linked));
    }
}
