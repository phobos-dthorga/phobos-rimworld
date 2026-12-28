using System;
using System.Linq;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>RB1 to RB13 (docs/development/ramp-bombs.md).</summary>
public class LargeBurstRuleTests
{
    static LargeBurstReach M121 => LargeBurstReach.For(15, 26, 39, 3, onGround: false, 0.7);
    static LargeBurstReach Blu82 => LargeBurstReach.For(26, 45, 68, 5, onGround: false, 0.7);
    static LargeBurstReach Moab => LargeBurstReach.For(30, 52, 78, 6, onGround: false, 0.7);

    [Fact]
    public void TheFirstZonesAreTheRealClearingsAndTheThirdBombIsScaledByItsFilling()
    {
        // 150 ft and 260 ft across, at a metre and a half to a cell.
        Assert.Equal(15, Math.Round(150 * 0.3048 / 2 / 1.5));
        Assert.Equal(26, Math.Round(260 * 0.3048 / 2 / 1.5));
        // A blast reaches as far as the cube root of its filling: 8,480 kg against 5,700.
        Assert.Equal(30, Math.Round(26 * Math.Cbrt(8480.0 / 5700)));
    }

    [Theory]
    [InlineData(0, LargeBurstZone.Flattened)]
    [InlineData(26, LargeBurstZone.Flattened)]
    [InlineData(26.1, LargeBurstZone.Hurt)]
    [InlineData(45, LargeBurstZone.Hurt)]
    [InlineData(68, LargeBurstZone.Heard)]
    [InlineData(68.1, LargeBurstZone.None)]
    public void APlaceLiesInOneZone(double cells, LargeBurstZone expected) => Assert.Equal(expected, LargeBurstRule.Zone(cells, Blu82));

    [Fact]
    public void OnTheGroundEachZoneIsNarrowerAndOnlyThenIsThereACrater()
    {
        LargeBurstReach ground = LargeBurstReach.For(26, 45, 68, 5, onGround: true, 0.7);
        Assert.Equal(18.2, ground.Flattened, 9);
        Assert.Equal(31.5, ground.Hurt, 9);
        Assert.Equal(47.6, ground.Heard, 9);
        Assert.Equal(5, ground.Crater);
        Assert.Equal(0, Blu82.Crater);
    }

    [Fact]
    public void ItStrikesEverLessHardOutwardWithNoStepAndNothingBeyondTheSecondZone()
    {
        foreach (LargeBurstReach reach in new[] { M121, Blu82, Moab })
        {
            double before = double.PositiveInfinity;
            for (double d = 0; d <= reach.Heard; d += 0.5)
            {
                double force = LargeBurstRule.Force(d, reach, 160, 70);
                Assert.True(force <= before, $"harder at {d}");
                before = force;
            }
            Assert.Equal(160, LargeBurstRule.Force(0, reach, 160, 70));
            Assert.Equal(70, LargeBurstRule.Force(reach.Flattened, reach, 160, 70), 9);
            Assert.InRange(LargeBurstRule.Force(reach.Flattened + 0.001, reach, 160, 70), 69.9, 70);
            Assert.Equal(0, LargeBurstRule.Force(reach.Hurt, reach, 160, 70));
            Assert.Equal(0, LargeBurstRule.Force(reach.Heard, reach, 160, 70));
        }
    }

    [Theory]
    [InlineData(LargeBurstZone.Flattened, false, true, 1)]
    [InlineData(LargeBurstZone.Hurt, false, true, 0.5)]
    [InlineData(LargeBurstZone.Hurt, false, false, 1)]
    [InlineData(LargeBurstZone.Flattened, true, false, 0)]
    [InlineData(LargeBurstZone.Hurt, true, true, 0)]
    public void AMountainSheltersWhollyAndAWallHalvesItOutsideTheFirstZone(LargeBurstZone zone, bool mountain, bool wall, double expected) =>
        Assert.Equal(expected, LargeBurstRule.Reaches(zone, mountain, wall, 0.5));

    [Fact]
    public void AnAircraftOverItIsAsFarOffAsSheIsHigh()
    {
        // 60 m up is 40 cells: straight above, inside a BLU-82's second zone and out of an M121's.
        Assert.Equal(40, LargeBurstRule.AirDistance(0, 40));
        Assert.Equal(LargeBurstZone.Hurt, LargeBurstRule.Zone(LargeBurstRule.AirDistance(20, 40), Blu82));
        Assert.Equal(LargeBurstZone.Heard, LargeBurstRule.Zone(LargeBurstRule.AirDistance(21, 40), Blu82));
        Assert.Equal(LargeBurstZone.None, LargeBurstRule.Zone(LargeBurstRule.AirDistance(0, 40), M121));
    }

    [Fact]
    public void EarsRingForADayNearItAndSomeHoursFarOff()
    {
        double Days(double cells) => LargeBurstRule.RingingDays(cells, Blu82, 1, 0.6, 0.15);
        Assert.Equal(1, Days(10));
        Assert.Equal(1, Days(26));
        Assert.Equal(0.6, Days(45), 9);
        Assert.Equal(0.15, Days(68), 9);
        Assert.Equal(0, Days(68.1));
        Assert.True(Days(35) > Days(45) && Days(50) > Days(60));
    }

    [Fact]
    public void WhoRunsIsASumAndNothingElse()
    {
        FearFigures f = FearFigures.Design;
        bool Runs(double near, int fallen, double threshold) => LargeBurstRule.Runs(LargeBurstRule.Fear(near, fallen, threshold, f), f);
        // Somebody of ordinary nerve runs from the first zone's edge, but not from the middle of the second with nobody hurt.
        Assert.True(Runs(1, 0, 0.35));
        Assert.False(Runs(0.6, 0, 0.35));
        // Three of their own seen to fall settle it.
        Assert.True(Runs(0.6, 3, 0.35));
        // Far off, five are needed, and no more than five count.
        Assert.False(Runs(0.05, 4, 0.35));
        Assert.True(Runs(0.05, 5, 0.35));
        Assert.Equal(LargeBurstRule.Fear(0, 5, 0.35, f), LargeBurstRule.Fear(0, 50, 0.35, f));
        // An iron-willed one stands where a nervous one runs (the game's thresholds with the traits: 0.17 and 0.5).
        Assert.False(Runs(1, 0, 0.17));
        Assert.True(Runs(0.6, 0, 0.5));
    }

    [Fact]
    public void OneCellInFiftyCatchesAndRainThinsThem()
    {
        int Fires(double falling) => Enumerable.Range(0, 2000).Count(i => LargeBurstRule.Catches(i, 50, falling));
        Assert.Equal(40, Fires(0));
        Assert.Equal(8, Fires(1));
        Assert.InRange(Fires(0.5), 20, 30);
        Assert.False(LargeBurstRule.Catches(25, 0, 0));
    }

    [Theory]
    [InlineData(0, 20, 0)]
    [InlineData(20, 20, 1)]
    [InlineData(70, 20, 4)]
    [InlineData(70, 0, 1)]
    public void HarmIsDealtInBlows(double harm, double most, int expected) => Assert.Equal(expected, LargeBurstRule.Blows(harm, most));

    [Fact]
    public void NoneOfThemReachesAsFarAsANuclearWarhead()
    {
        // The strategic submarine's own missile: blast 45, reach 120 (PhobosNuclearBlast on its Def).
        Assert.True(Moab.Flattened < 45 && Moab.Heard < 120);
    }
}
