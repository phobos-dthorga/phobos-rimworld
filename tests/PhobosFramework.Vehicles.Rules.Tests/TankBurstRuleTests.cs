using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>When a holed fuel tank bursts and when a liner closes the hole (Framework 0.977.0; aircraft-protection.md, GP12 to GP15).</summary>
public class TankBurstRuleTests
{
    static readonly TankRound Bullet = new(explodes: false, burns: false);
    static readonly TankRound Incendiary = new(explodes: false, burns: true);
    static readonly TankRound Shell = new(explodes: true, burns: false);

    static double Needed(double fullness, double warmth = 1) => TankBurstRule.LossToBurst(fullness, warmth, 15, 60);

    [Fact]
    public void APlainBulletNeverLightsFuel()
    {
        Assert.False(TankBurstRule.Lights(Bullet));
        Assert.False(TankBurstRule.WouldBurst(Bullet, 1000, Needed(0)));
    }

    [Fact]
    public void ARoundThatBurnsOrExplodesLightsFuel()
    {
        Assert.True(TankBurstRule.Lights(Incendiary));
        Assert.True(TankBurstRule.Lights(Shell));
    }

    [Theory]
    [InlineData(0, 15)]
    [InlineData(0.5, 37.5)]
    [InlineData(1, 60)]
    [InlineData(-1, 15)]    // never below an empty tank's
    [InlineData(1.4, 60)]    // extra tanks can hold more than the tank says for a moment
    public void TheFullerTheTankTheHarderToBurst(double fullness, double expected) => Assert.Equal(expected, Needed(fullness), 9);

    [Fact]
    public void ColdMakesABurstHarderAndHeatEasier()
    {
        Assert.Equal(45, Needed(0, 3), 9);    // -20 °C: the owner's factor
        Assert.Equal(11.25, Needed(0, 0.75), 9);    // 50 °C
        Assert.True(TankBurstRule.WouldBurst(Incendiary, 20, Needed(0)));
        Assert.False(TankBurstRule.WouldBurst(Incendiary, 20, Needed(0, 3)));
    }

    [Fact]
    public void ItBurstsAtExactlyTheHealthNeeded()
    {
        Assert.True(TankBurstRule.WouldBurst(Shell, 60, Needed(1)));
        Assert.False(TankBurstRule.WouldBurst(Shell, 59.9, Needed(1)));
    }

    [Theory]
    [InlineData(TankGuard.Foam)]
    [InlineData(TankGuard.Inerting)]
    public void FoamAndNitrogenStopEveryBurst(TankGuard guard) => Assert.False(TankBurstRule.Bursts(Shell, 1000, Needed(0), guard));

    [Fact]
    public void ABareTankBursts() => Assert.True(TankBurstRule.Bursts(Shell, 1000, Needed(0), TankGuard.None));

    [Fact]
    public void AHitThatTookNothingDoesNothing()
    {
        Assert.False(TankBurstRule.WouldBurst(Shell, 0, 0));
        Assert.False(TankBurstRule.Seals(Bullet, 0, 25));
    }

    [Fact]
    public void ALinerClosesSmallHolesOnly()
    {
        Assert.True(TankBurstRule.Seals(Bullet, 25, 25));
        Assert.True(TankBurstRule.Seals(Incendiary, 10, 25));
        Assert.False(TankBurstRule.Seals(Bullet, 25.1, 25));
    }

    [Fact]
    public void ALinerNeverClosesWhatAnExplosionTore() => Assert.False(TankBurstRule.Seals(Shell, 1, 25));

    [Fact]
    public void SealedHolesPutTheLeakOff()
    {
        // 120 health, leaking at 80%: 30 sealed leaves it sound down to 55%.
        Assert.Equal(0.55, TankBurstRule.LeaksAtOrBelow(0.8, 30, 120), 9);
        Assert.Equal(0.8, TankBurstRule.LeaksAtOrBelow(0.8, 0, 120), 9);
        Assert.Equal(0, TankBurstRule.LeaksAtOrBelow(0.8, 118, 120), 9);
        Assert.Equal(0.8, TankBurstRule.LeaksAtOrBelow(0.8, 30, 0), 9);
    }

    [Fact]
    public void ARepairTakesTheSealedHolesWithIt()
    {
        Assert.Equal(30, TankBurstRule.SealedAfterRepair(30, 80, 120), 9);
        Assert.Equal(10, TankBurstRule.SealedAfterRepair(30, 110, 120), 9);
        Assert.Equal(0, TankBurstRule.SealedAfterRepair(30, 120, 120), 9);
    }
}
