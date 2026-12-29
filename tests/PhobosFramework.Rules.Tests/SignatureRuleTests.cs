using System;
using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

/// <summary>How plainly an aircraft shows (SignatureRule, Framework 0.931.0): the figures of docs/development/vehicle-f35b-signature-sensors.md, JS1 to JS6.</summary>
public class SignatureRuleTests
{
    const double Clean = 0.01, Pylon = 0.10, Heavy = 0.20, Satellite = 0.14, Laser = 0.10, Doors = 1.0;
    /// <summary>A town's radar station, tiles (Skies.xml), and the height she cruises at.</summary>
    const double Station = 10, Cruise = 9000;

    static double SeenKm(RadarSize size) => SkyRule.SeesTiles(Station, Cruise, size.SquareMetres) * WorldScaleRule.KilometresPerTile;

    [Fact]
    public void EveryPartIsCountedOnceAndByName()
    {
        RadarSize size = SignatureRule.Sum(Clean, 0.25, Doors, 0.5, 0.5, 5);
        Assert.Equal(new RadarSize(Clean, 0.25, Doors, 0.25, 5), size);
        Assert.Equal(6.51, size.SquareMetres, 6);
        Assert.True(size.More);
        Assert.False(SignatureRule.Sum(Clean, 0, 0).More);
    }

    [Theory]
    [InlineData(0, 53)]
    [InlineData(Pylon + Satellite, 119)]
    [InlineData(2 * (Pylon + Satellite) + 2 * (Pylon + Laser), 164)]
    [InlineData(4 * (Pylon + Heavy), 177)]
    public void ATownsRadarStationSeesHerAsTheRecordSays(double outside, double kilometres) =>
        Assert.Equal(kilometres, SeenKm(SignatureRule.Sum(Clean, outside, 0)), 0);

    /// <summary>The loads of the stores record's table of cases, with the bays shut and open.</summary>
    [Theory]
    [InlineData(0, 0.01, 53.3)]
    [InlineData(0.24, 0.25, 119.3)]
    [InlineData(0.40, 0.41, 135.0)]
    [InlineData(0.88, 0.89, 163.9)]
    [InlineData(1.26, 1.27, 179.1)]
    [InlineData(1.58, 1.59, 189.4)]
    public void TheRecordsCasesHold(double outside, double shut, double kilometres)
    {
        Assert.Equal(shut, SignatureRule.Sum(Clean, outside, 0).SquareMetres, 6);
        Assert.Equal(shut + 1, SignatureRule.Sum(Clean, outside, Doors).SquareMetres, 6);
        Assert.Equal(kilometres, SeenKm(SignatureRule.Sum(Clean, outside, 0)), 1);
    }

    /// <summary>With the owner's smaller sizes each store counts: every one hung outside takes her further into sight, the first the most.</summary>
    [Fact]
    public void EachStoreOutsideCosts()
    {
        double before = SeenKm(SignatureRule.Sum(Clean, 0, 0)), step = double.MaxValue;
        for (int n = 1; n <= 4; n++)
        {
            double now = SeenKm(SignatureRule.Sum(Clean, n * (Pylon + Satellite), 0));
            Assert.InRange(now - before, 5, step);
            (step, before) = (now - before, now);
        }
    }

    [Fact]
    public void ASkinWearsByItsShareAndNeverPastAll()
    {
        Assert.Equal(0.25, SignatureRule.Sum(Clean, 0, 0, 0.5, 0.5).Skin, 6);
        Assert.Equal(0.5, SignatureRule.Sum(Clean, 0, 0, 3, 0.5).Skin, 6);
        Assert.Equal(0, SignatureRule.Sum(Clean, 0, 0, -1, 0.5).Skin, 6);
    }

    [Fact]
    public void NothingIsEverNegativeOrNothingAtAll() => Assert.True(SignatureRule.Sum(0, -1, -1, 0, 0, -1).SquareMetres > 0);

    // ---- The other mod's scale ----

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.4)]
    [InlineData(2.0)]
    [InlineData(4.0)]
    public void AnAircraftOnTheOtherScaleComesBackTheSame(double size) =>
        Assert.Equal(size, SignatureRule.DistanceLevel(SignatureRule.FighterSquareMetres * Math.Pow(size / SignatureRule.FighterLevel, 4)), 6);

    [Theory]
    [InlineData(4, 0)]
    [InlineData(0.89, 0)]
    [InlineData(0.25, 1)]
    [InlineData(0.01, 2)]
    public void StealthIsByWholeLevels(double squareMetres, int level) => Assert.Equal(level, SignatureRule.StealthLevel(squareMetres));

    /// <summary>The mod's own sum: reach by her size there, more for each level a radar is better than she is, little left once she is better than it.</summary>
    static double TheirReach(double squareMetres, int radar)
    {
        const double bonus = 0.25, most = 1.5, behind = 0.4;
        int level = SignatureRule.StealthLevel(squareMetres), better = radar - level;
        return SignatureRule.DistanceLevel(squareMetres, level, 2, bonus, most, behind) * (better < 0 ? behind : Math.Min(1 + bonus * better, most));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(0.89)]
    [InlineData(0.25)]
    [InlineData(0.01)]
    public void TheirUsualRadarSeesHerAsFarAsOursWould(double squareMetres) =>
        Assert.Equal(SignatureRule.ReachShare(squareMetres, SignatureRule.FighterSquareMetres), TheirReach(squareMetres, 2) / TheirReach(SignatureRule.FighterSquareMetres, 2), 6);

    [Fact]
    public void AWeakerRadarSeesALittleOfHerAndABetterOneMore()
    {
        double Share(int radar) => TheirReach(0.01, radar) / TheirReach(SignatureRule.FighterSquareMetres, radar);
        Assert.True(Share(1) < Share(2) && Share(2) < Share(3));
    }

    // ---- Heat ----

    [Fact]
    public void OnlyTheAfterburnerOutshinesAFlare()
    {
        double cruise = SignatureRule.Heat(0.65, false), full = SignatureRule.Heat(1, false), hover = SignatureRule.Heat(1.05, false), burner = SignatureRule.Heat(3.0, true);
        Assert.True(cruise < full && full < hover && hover < burner);
        Assert.Equal(1, SignatureRule.FlareWorth(cruise));
        Assert.Equal(1, SignatureRule.FlareWorth(hover));
        Assert.InRange(SignatureRule.FlareWorth(burner), 0.15, 0.35);
        Assert.Equal(1, SignatureRule.FlareWorth(0));
    }

    [Fact]
    public void AHotterEngineIsHarderToCoverWithFlares()
    {
        double At(double heat) => LureRule.Chance(SeekerKind.Heat, 6, 0, true, 0.35, 0.3, 0.5, heat);
        Assert.Equal(LureRule.Chance(SeekerKind.Heat, 6, 0, true, 0.35, 0.3, 0.5), At(1));
        Assert.True(At(9) < At(3) && At(3) < At(1));
        // Chaff is against radar: heat has no say in it.
        Assert.Equal(LureRule.Chance(SeekerKind.Radar, 0, 6, true, 0.35, 0.3, 0.5), LureRule.Chance(SeekerKind.Radar, 0, 6, true, 0.35, 0.3, 0.5, 9));
    }

    [Fact]
    public void ShieldsThatHideAThirdOfTheHeatMakeAFlareWorthHalfAsMuchAgain()
    {
        Assert.Equal(1, SignatureRule.FlareWorth(0.7, 0));
        Assert.Equal(1.5, SignatureRule.FlareWorth(0.7, 1.0 / 3), 9);
        Assert.Equal(1.5, SignatureRule.FlareWorth(9, 1.0 / 3) / SignatureRule.FlareWorth(9), 9);
        Assert.Equal(0.6, SignatureRule.Shown(0.9, 1.0 / 3), 9);
        // Never all of it, whatever a stat says; and never less than none.
        Assert.Equal(10, SignatureRule.FlareWorth(1, 5), 6);
        Assert.Equal(1, SignatureRule.FlareWorth(1, -1));
        Assert.Equal(0.1, SignatureRule.Shown(1, 5), 9);
    }

    [Fact]
    public void ALargeTransportsSalvoLetsFewerMissilesThroughWithShields()
    {
        // The long programme's six flares, cued: about seven in a hundred get past without shields and one with them.
        double Past(double hidden) => 1 - LureRule.Chance(SeekerKind.Heat, 6, 2, true, 0.35, 0.3, 0.5, 0.7, hidden);
        Assert.InRange(Past(0), 0.07, 0.08);
        Assert.InRange(Past(0.33), 0.01, 0.015);
        // Chaff and an open rocket know nothing of heat.
        Assert.Equal(LureRule.Chance(SeekerKind.Radar, 6, 2, true, 0.35, 0.3, 0.5), LureRule.Chance(SeekerKind.Radar, 6, 2, true, 0.35, 0.3, 0.5, 0.7, 0.33));
    }
}
