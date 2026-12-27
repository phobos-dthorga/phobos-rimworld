using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The launch kit's sums (Framework 0.634.0; docs/development/launch-kit.md) and the anti-satellite missile's chance (RS23).</summary>
public class LaunchRuleTests
{
    [Theory]
    [InlineData(LaunchSmoke.Low, 3, 1500)]
    [InlineData(LaunchSmoke.Normal, 6, 3000)]
    [InlineData(LaunchSmoke.High, 10, 5000)]
    public void TheSettingSetsTheBudget(LaunchSmoke level, int perTick, int cap)
    {
        Assert.Equal(perTick, LaunchRule.PuffsPerTick(level));
        Assert.Equal(cap, LaunchRule.MapCap(level));
    }

    [Fact]
    public void TheBudgetPressesFromSevenTenthsAndHoldsAtTheCap()
    {
        Assert.Equal(0, LaunchRule.Pressure(2099, LaunchSmoke.Normal));
        Assert.Equal(1, LaunchRule.Pressure(2100, LaunchSmoke.Normal));
        Assert.Equal(2, LaunchRule.Pressure(3000, LaunchSmoke.Normal));
        Assert.Equal(1, LaunchRule.PuffsNow(3000, LaunchSmoke.Normal));
        Assert.Equal(6, LaunchRule.PuffsNow(2500, LaunchSmoke.Normal));
    }

    [Fact]
    public void ABurstShrinksAtTheCapButNeverVanishes()
    {
        Assert.Equal(14, LaunchRule.BurstCount(14, 0, LaunchSmoke.Normal));
        Assert.Equal(7, LaunchRule.BurstCount(14, 0, LaunchSmoke.Low));
        Assert.Equal(3, LaunchRule.BurstCount(14, 3000, LaunchSmoke.Normal));
        Assert.Equal(1, LaunchRule.BurstCount(1, 5000, LaunchSmoke.Low));
        Assert.Equal(0, LaunchRule.BurstCount(0, 0, LaunchSmoke.High));
    }

    [Fact]
    public void ThrustRampsThenFallsToSustainAfterTheBooster()
    {
        Assert.Equal(0f, LaunchRule.Thrust(-1, 4, 0, 1f));
        Assert.Equal(0.25f, LaunchRule.Thrust(0, 4, 0, 1f), 3);
        Assert.Equal(1f, LaunchRule.Thrust(10, 4, 0, 1f), 3);
        Assert.Equal(1f, LaunchRule.Thrust(39, 4, 40, 0.5f), 3);
        Assert.Equal(0.5f, LaunchRule.Thrust(60, 4, 40, 0.5f), 3);
        Assert.True(LaunchRule.BoosterGone(40, 40));
        Assert.False(LaunchRule.BoosterGone(40, 0));
    }

    [Fact]
    public void AColdLaunchIsThrownSlowingThenClimbs()
    {
        Assert.Equal(0f, LaunchRule.Height(0, 0.01f, 24, 0.09f));
        float atLight = LaunchRule.Height(24, 0.01f, 24, 0.09f);
        Assert.True(atLight > 0f && atLight < 0.09f * 24, "thrown, slowing");
        Assert.True(LaunchRule.Height(120, 0.01f, 24, 0.09f) > atLight + 0.5f * 0.01f * 96f * 96f, "once lit it climbs under its motor, from the throw's speed");
        Assert.Equal(0.5f * 0.01f * 100f * 100f, LaunchRule.Height(100, 0.01f), 3);
    }

    [Fact]
    public void TheBackblastFallsWithDistanceAndLightsOnlyTheInnerHalf()
    {
        Assert.Equal(1f, LaunchRule.BlastShare(0f, 5f), 3);
        Assert.Equal(0.5f, LaunchRule.BlastShare(2.5f, 5f), 3);
        Assert.Equal(0f, LaunchRule.BlastShare(5f, 5f));
        Assert.True(LaunchRule.BlastLights(2.5f, 5f));
        Assert.False(LaunchRule.BlastLights(2.6f, 5f));
    }

    [Fact]
    public void PuffsLieFurtherApartWhileTheBudgetPresses() =>
        Assert.Equal(2f * LaunchRule.Spacing(1.2f, 0.25f, 0), LaunchRule.Spacing(1.2f, 0.25f, 1), 3);

    [Fact]
    public void AMissileFiresOnlyWithTheFlightsTimeLeftInThePass()
    {
        Assert.Equal(InterceptChance.Now, InterceptRule.Chance(true, true, false, clock: 100, rises: 50, sets: 800, flightTicks: 600));
        Assert.Equal(InterceptChance.Later, InterceptRule.Chance(true, true, false, clock: 300, rises: 50, sets: 800, flightTicks: 600));
        Assert.Equal(InterceptChance.Later, InterceptRule.Chance(true, true, false, clock: 10, rises: 50, sets: 800, flightTicks: 600));
        Assert.Equal(InterceptChance.Now, InterceptRule.Chance(true, true, true, 0, 0, 0, 600));
        Assert.Equal(InterceptChance.TooHigh, InterceptRule.Chance(false, true, false, 100, 50, 800, 600));
        Assert.Equal(InterceptChance.NeverOver, InterceptRule.Chance(true, false, false, 100, 50, 800, 600));
    }

    [Fact]
    public void ReachIsByOrbitHeight()
    {
        Assert.True(InterceptRule.InReach(865_000, 1_000_000));
        Assert.False(InterceptRule.InReach(35_786_000, 1_000_000));
        Assert.False(InterceptRule.InReach(0, 1_000_000));
    }

    [Fact]
    public void HumidityIsTheWettestOfClimateRainAndGround()
    {
        Assert.Equal(0f, LaunchRule.Humidity(0f, 0f, 0f));
        Assert.Equal(0.5f, LaunchRule.Humidity(1250f, 0f, 0f), 3);
        Assert.Equal(1f, LaunchRule.Humidity(9000f, 0f, 0f), 3);
        Assert.Equal(0.7f, LaunchRule.Humidity(100f, 0.01f, 0f), 2);
        Assert.Equal(1f, LaunchRule.Humidity(100f, 1f, 0f), 3);
        Assert.Equal(0.8f, LaunchRule.Humidity(100f, 0f, 1f), 3);
    }

    [Fact]
    public void HumidAirThickensOnlyASmokeThatTakesWater()
    {
        Assert.Equal(1f, LaunchRule.Thickening(1f, 0f));
        Assert.Equal(1f, LaunchRule.Thickening(0f, 0.5f));
        Assert.Equal(1.5f, LaunchRule.Thickening(1f, 0.5f), 3);
        Assert.Equal(1.5f, LaunchRule.Thickening(3f, 0.5f), 3);
    }

    [Fact]
    public void AnIgnitionColourFadesOverItsTicks()
    {
        Assert.Equal(1f, LaunchRule.IgnitionShare(0, 30));
        Assert.Equal(0.5f, LaunchRule.IgnitionShare(15, 30), 3);
        Assert.Equal(0f, LaunchRule.IgnitionShare(30, 30));
        Assert.Equal(0f, LaunchRule.IgnitionShare(0, 0));
    }

    [Fact]
    public void TheGroundIsLitOnlyInTheDark()
    {
        Assert.True(LaunchRule.DarkEnough(0.1f));
        Assert.False(LaunchRule.DarkEnough(0.8f));
    }

    [Fact]
    public void ALaunchLightFadesInTwoSteps()
    {
        Assert.Equal(1f, LaunchRule.LightShare(0, 120));
        Assert.Equal(1f, LaunchRule.LightShare(59, 120));
        Assert.Equal(0.6f, LaunchRule.LightShare(60, 120));
        Assert.Equal(0f, LaunchRule.LightShare(120, 120));
        Assert.Equal(0f, LaunchRule.LightShare(10, 0));
    }

    [Fact]
    public void TrailsLingerInColdWetAirOnly()
    {
        Assert.Equal(1f, LaunchRule.TrailPersistence(25f, 1f, 0.7f));
        Assert.Equal(1f, LaunchRule.TrailPersistence(-30f, 0f, 0.7f));
        Assert.Equal(1f, LaunchRule.TrailPersistence(-30f, 1f, 0f));
        Assert.Equal(2.05f, LaunchRule.TrailPersistence(-20f, 1f, 0.7f), 3);
        Assert.Equal(2.05f, LaunchRule.TrailPersistence(-40f, 1f, 0.7f), 3);
        Assert.Equal(1.375f, LaunchRule.TrailPersistence(-5f, 1f, 0.5f), 3);
    }

    [Fact]
    public void LightningHoldsFirstAndForHalfAnHour()
    {
        Assert.Equal(LaunchHold.Lightning, LaunchRule.Hold(true, 0, 50, 30, -40, -10));
        Assert.Equal(LaunchHold.Lightning, LaunchRule.Hold(true, 29.9, 0, 30, 10, -10));
        Assert.Equal(LaunchHold.None, LaunchRule.Hold(true, 30, 0, 30, 10, -10));
        Assert.Equal(LaunchHold.None, LaunchRule.Hold(false, 0, 0, 30, 10, -10));
        Assert.Equal(LaunchHold.None, LaunchRule.Hold(true, double.PositiveInfinity, 0, 30, 10, -10));
    }

    [Fact]
    public void AFlashstormHoldsForHalfAnHourAfterItEnds()
    {
        // It ended at tick 100,000, so the game lets no rain fall until 130,000; an hour is 2,500 ticks.
        Assert.Equal(0.0, LaunchRule.MinutesSinceFlashstorm(100_000, 130_000, 2500));
        Assert.Equal(29.4, LaunchRule.MinutesSinceFlashstorm(101_225, 130_000, 2500), 3);
        Assert.Equal(LaunchHold.Lightning, LaunchRule.Hold(true, LaunchRule.MinutesSinceFlashstorm(101_225, 130_000, 2500), 0, 30, 10, -10));
        Assert.Equal(LaunchHold.None, LaunchRule.Hold(true, LaunchRule.MinutesSinceFlashstorm(101_250, 130_000, 2500), 0, 30, 10, -10));
    }

    [Fact]
    public void NoFlashstormNeverHolds()
    {
        Assert.Equal(double.PositiveInfinity, LaunchRule.MinutesSinceFlashstorm(500, 0, 2500));
        // Something else keeps the rain off for longer than a flashstorm does.
        Assert.Equal(double.PositiveInfinity, LaunchRule.MinutesSinceFlashstorm(100_000, 900_000, 2500));
    }

    [Fact]
    public void WindThenColdHold()
    {
        Assert.Equal(LaunchHold.Wind, LaunchRule.Hold(true, double.PositiveInfinity, 31, 30, -40, -10));
        Assert.Equal(LaunchHold.None, LaunchRule.Hold(true, double.PositiveInfinity, 30, 30, 0, -10));
        Assert.Equal(LaunchHold.None, LaunchRule.Hold(true, double.PositiveInfinity, 80, 0, 0, -10));
        Assert.Equal(LaunchHold.Cold, LaunchRule.Hold(true, double.PositiveInfinity, 5, 30, -10.5, -10));
        Assert.Equal(LaunchHold.None, LaunchRule.Hold(true, double.PositiveInfinity, 5, 30, -10, -10));
    }

    [Fact]
    public void MinutesLeftAfterLightningRoundUp()
    {
        Assert.Equal(30, LaunchRule.LightningMinutesLeft(0));
        Assert.Equal(1, LaunchRule.LightningMinutesLeft(29.95));
        Assert.Equal(11, LaunchRule.LightningMinutesLeft(19.5));
        Assert.Equal(0, LaunchRule.LightningMinutesLeft(30));
        Assert.Equal(0, LaunchRule.LightningMinutesLeft(double.PositiveInfinity));
    }
}
