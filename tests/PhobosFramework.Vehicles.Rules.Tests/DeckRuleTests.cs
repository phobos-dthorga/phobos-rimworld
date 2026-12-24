using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>The deck of a low loader (docs/development/vehicle-low-loader.md): the hand work, what stops a load on the ramps, and its way up and down.</summary>
public class DeckRuleTests
{
    const double Ramps = 700, Chain = 1600, Unchain = 800;

    [Theory]
    [InlineData(true, false, false, 1.0, 700)]     // ramps down, nothing aboard
    [InlineData(false, false, false, 1.0, 700)]    // ramps up, nothing aboard
    [InlineData(true, true, false, 1.0, 1500)]     // chains off, then ramps down
    [InlineData(false, true, false, 1.0, 2300)]    // chains on, then ramps up
    [InlineData(false, true, false, 0.5, 1500)]    // load binders halve the chaining only
    [InlineData(false, true, true, 0.5, 800)]      // hydraulics leave the chains to hands
    [InlineData(true, false, true, 1.0, 0)]        // hydraulics and no load: no hands at all
    public void TheWorkIsTheRampsAndTheChains(bool opening, bool loaded, bool hydraulic, double chainFactor, double expected) =>
        Assert.Equal(expected, DeckRule.Work(opening, loaded, Ramps, Chain, Unchain, hydraulic, chainFactor), 6);

    [Fact]
    public void NothingGoesUpOrDownUnlessTheTrailerStandsHeldWithItsRampsDown()
    {
        Assert.Equal(DeckBlock.None, DeckRule.Block(moving: false, heldUp: true, rampsDown: true, climbing: false));
        Assert.Equal(DeckBlock.Moving, DeckRule.Block(moving: true, heldUp: false, rampsDown: false, climbing: true));
        // Told of the tipping before the ramps, so nobody lets them down for nothing.
        Assert.Equal(DeckBlock.WouldTip, DeckRule.Block(moving: false, heldUp: false, rampsDown: false, climbing: false));
        Assert.Equal(DeckBlock.RampsUp, DeckRule.Block(moving: false, heldUp: true, rampsDown: false, climbing: false));
        Assert.Equal(DeckBlock.Climbing, DeckRule.Block(moving: false, heldUp: true, rampsDown: true, climbing: true));
    }

    [Fact]
    public void ALoadClimbsFromTheFootToItsPlaceAndBacksDownTheSameWay()
    {
        double foot = DeckRule.Foot(rampEnd: -4, length: 5);
        Assert.Equal(-6.5, foot, 6);
        Assert.Equal(0, DeckRule.Share(420, 420, goingUp: true), 6);
        Assert.Equal(1, DeckRule.Share(0, 420, goingUp: true), 6);
        Assert.Equal(1, DeckRule.Share(420, 420, goingUp: false), 6);
        Assert.Equal(0, DeckRule.Share(0, 420, goingUp: false), 6);
        double last = foot;
        for (int left = 420; left >= 0; left -= 20)
        {
            double at = DeckRule.Along(DeckRule.Share(left, 420, goingUp: true), foot, 0.4);
            Assert.InRange(at, last - 1e-6, 0.4 + 1e-6);
            Assert.Equal(at, DeckRule.Along(DeckRule.Share(420 - left, 420, goingUp: false), foot, 0.4), 4);
            last = at;
        }
        Assert.Equal(0.4, last, 4);
    }

    [Theory]
    [InlineData(3, 5, 3, 0)]
    [InlineData(3, 1, 1, 2)]
    [InlineData(3, 0, 0, 3)]
    [InlineData(0, 4, 0, 0)]
    public void ItsPeopleTakeTheTrucksFreeSeatsFirst(int aboard, int freeSeats, int riding, int walking) =>
        Assert.Equal((riding, walking), DeckRule.GetDown(aboard, freeSeats));
}
