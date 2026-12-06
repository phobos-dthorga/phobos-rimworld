using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class SkyRuleTests
{
    static GlobePoint At(double latitude, double longitude)
    {
        double up = latitude * Math.PI / 180.0, round = longitude * Math.PI / 180.0;
        return new GlobePoint(Math.Cos(up) * Math.Cos(round), Math.Sin(up), Math.Cos(up) * Math.Sin(round));
    }

    const double Degree = Math.PI / 180.0;

    [Theory]
    [InlineData(2.0, false, 2.0)]
    [InlineData(2.0, true, SkyRule.WrittenFor)]
    [InlineData(40.0, true, 40.0)]
    [InlineData(40.0, false, 40.0)]
    public void ATransponderAnsweringEveryoneIsFoundAsFarAsTheRadarReaches(double squareMetres, bool everyone, double seen)
    {
        Assert.Equal(seen, SkyRule.AnsweredSquareMetres(squareMetres, everyone), 9);
    }

    [Fact]
    public void ASmallAircraftAnsweringEveryoneIsSeenAtTheWrittenReachButNeverPastTheHorizon()
    {
        double small = SkyRule.SeesTiles(10, 3000, 1.0), answered = SkyRule.SeesTiles(10, 3000, SkyRule.AnsweredSquareMetres(1.0, true));
        Assert.True(answered > small);
        Assert.Equal(SkyRule.SeesTiles(10, 3000, SkyRule.WrittenFor), answered, 9);
        double low = SkyRule.SeesTiles(1000, 30, SkyRule.AnsweredSquareMetres(1.0, true));
        Assert.Equal(SkyRule.SeesTiles(1000, 30, 1e6), low, 9);
    }

    [Fact]
    public void ASiteBesideAWayIsAsFarAsItsOffset()
    {
        double off = SkyRule.FromStretch(At(5, 10), At(0, 0), At(0, 20), out double share);
        Assert.Equal(5 * Degree, off, 6);
        Assert.Equal(0.5, share, 6);
    }

    [Theory]
    [InlineData(-7, 0.0)]
    [InlineData(27, 1.0)]
    public void ASitePastAnEndIsMeasuredFromThatEnd(double longitude, double at)
    {
        Assert.Equal(7 * Degree, SkyRule.FromStretch(At(0, longitude), At(0, 0), At(0, 20), out double share), 6);
        Assert.Equal(at, share);
    }

    [Fact]
    public void TheFarSideOfTheWorldIsNotNear() => Assert.True(SkyRule.FromStretch(At(0, 190), At(0, 0), At(0, 20), out _) > 2.5);

    [Fact]
    public void AWayToWhereItBeganIsOnePlace() => Assert.Equal(3 * Degree, SkyRule.FromStretch(At(3, 0), At(0, 0), At(0, 0), out _), 6);

    [Fact]
    public void AlongGoesByTheShare() => Assert.Equal(5 * Degree, SkyRule.Angle(At(0, 0), SkyRule.Along(At(0, 0), At(0, 20), 0.25)), 6);

    [Theory]
    [InlineData(6)]
    [InlineData(-6)]
    public void APlaceBesideIsThatFarFromTheMiddle(double degrees)
    {
        GlobePoint beside = SkyRule.Beside(At(0, 0), At(0, 20), degrees * Degree);
        Assert.Equal(6 * Degree, SkyRule.Angle(beside, At(0, 10)), 6);
        Assert.Equal(1.0, beside.Length, 6);
        Assert.Equal(SkyRule.Angle(beside, At(0, 0)), SkyRule.Angle(beside, At(0, 20)), 6);
    }

    [Fact]
    public void TheTwoSidesAreNotTheSame() => Assert.Equal(12 * Degree, SkyRule.Angle(SkyRule.Beside(At(0, 0), At(0, 20), 6 * Degree), SkyRule.Beside(At(0, 0), At(0, 20), -6 * Degree)), 6);

    [Fact]
    public void LowFlightIsHiddenByTheHorizon()
    {
        // About 2 tiles (60 km) at 100 m, and the radar's own 8 at 5,000 m.
        Assert.InRange(SkyRule.SeesTiles(8, 100, 10), 1.5, 2.2);
        Assert.Equal(8, SkyRule.SeesTiles(8, 5000, 10), 6);
    }

    [Fact]
    public void ASixteenthOfTheSizeIsSeenHalfAsFar() => Assert.Equal(4, SkyRule.SeesTiles(8, 10000, 10.0 / 16.0), 6);

    [Fact]
    public void AMissileReachesNoFurtherThanItsRadarSees()
    {
        Assert.Equal(3, SkyRule.ReachTiles(3, 6, 5000, 10, warned: true), 6);
        Assert.Equal(2.25, SkyRule.ReachTiles(3, 6, 5000, 10, warned: false), 6);
        Assert.True(SkyRule.ReachTiles(5, 10, 50, 10, warned: true) < 2);
    }

    [Fact]
    public void TheChanceFallsToTheEdgeAndIsNoneBeyondIt()
    {
        Assert.Equal(0.4, SkyRule.Chance(0.4, 0, 3, warned: true), 6);
        Assert.Equal(0.2, SkyRule.Chance(0.4, 3, 3, warned: true), 6);
        Assert.Equal(0.1, SkyRule.Chance(0.4, 3, 3, warned: false), 6);
        Assert.Equal(0.0, SkyRule.Chance(0.4, 3.01, 3, warned: true));
        Assert.Equal(0.0, SkyRule.Chance(0.4, 0, 0, warned: true));
    }

    [Fact]
    public void ChancesTogetherNeverMakeItHopeless()
    {
        Assert.Equal(0.0, SkyRule.Together(Array.Empty<double>()));
        Assert.Equal(0.28, SkyRule.Together(new[] { 0.2, 0.1 }), 6);
        Assert.Equal(SkyRule.MostChance, SkyRule.Together(new[] { 0.9, 0.9, 0.9 }));
    }

    [Theory]
    [InlineData(0.30, 0.05, true)]
    [InlineData(0.30, 0.25, false)]
    [InlineData(0.03, 0.01, false)] // too little to be worth the time
    [InlineData(0.0, 0.0, false)]
    public void GoingRoundIsOfferedWhereItHelps(double straight, double round, bool offered) => Assert.Equal(offered, SkyRule.WorthGoingRound(straight, round));

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(0.001, 1)]
    [InlineData(0.126, 13)]
    public void ASmallChanceIsNeverCalledNone(double chance, int percent) => Assert.Equal(percent, SkyRule.Percent(chance));

    [Fact]
    public void TheStorytellerLetsNothingBeInPeace() => Assert.Equal(0.0, StoryMercyRule.Share(false, 1, 1, 1, double.PositiveInfinity, 2));

    [Fact]
    public void ThereIsAPauseAfterTrouble()
    {
        Assert.Equal(0.0, StoryMercyRule.Share(true, 1, 1, 1, 1.5, 2));
        Assert.Equal(1.0, StoryMercyRule.Share(true, 1, 1, 1, 2, 2));
    }

    [Fact]
    public void ADisasterMakesItKinderAndAPeaceNotHarder()
    {
        Assert.Equal(0.4, StoryMercyRule.Share(true, 1, 0.4, 1, 9, 2), 6);
        Assert.Equal(1.0, StoryMercyRule.Share(true, 1, 1.6, 1, 9, 2), 6);
    }

    [Fact]
    public void AHardDifficultyTakesTheKindnessBack()
    {
        Assert.Equal(0.76, StoryMercyRule.Share(true, 1, 0.4, 0.4, 9, 2), 6);
        Assert.Equal(1.0, StoryMercyRule.Share(true, 1, 0.4, 0, 9, 2), 6);
    }

    [Fact]
    public void AStorytellerWhoKeepsNoDistanceGivesNoPeace() => Assert.Equal(1.0, StoryMercyRule.Share(true, 1, 1, 1, 0, 0));

    /// <summary>Cassandra's cycle, Phoebe's, and one that says nothing and may bring several.</summary>
    [Theory]
    [InlineData(1.9, 6, 2, 1.9)]
    [InlineData(0.0, 8, 1, 8.0)]
    [InlineData(0.0, 6, 2, null)]
    public void ACycleSaysHowLongItsPeaceIs(double least, double quiet, double most, double? days) => Assert.Equal(days, StoryMercyRule.CycleDays(least, quiet, most));

    [Fact]
    public void AnyStorytellerIsKnownByWhatTheyDo()
    {
        Assert.Equal(0.0, StoryMercyRule.SpacingDays(null, [5f, 6f]));
        Assert.Equal(5.0, StoryMercyRule.SpacingDays(null, [5f, 6f, 9f]));
        Assert.Equal(0.5, StoryMercyRule.SpacingDays(1.9, [5f, 0.5f, 9f]));
        Assert.Equal(1.9, StoryMercyRule.SpacingDays(1.9, [5f, 6f, 9f]));
        Assert.Equal(1.9, StoryMercyRule.SpacingDays(1.9, []));
    }

    [Fact]
    public void OneWhoSendsNoLargeThreatsBringsNoneOfThisEither()
    {
        Assert.True(StoryMercyRule.Peaceful(0, 61));
        Assert.False(StoryMercyRule.Peaceful(0, 20));
        Assert.False(StoryMercyRule.Peaceful(1, 500));
    }

    [Fact]
    public void AHardDifficultyRaisesItOnlySoFar()
    {
        Assert.Equal(StoryMercyRule.MostShare, StoryMercyRule.Share(true, 2.2, 1, 1, 9, 2));
        Assert.Equal(0.3, StoryMercyRule.Share(true, 0.3, 1, 1, 9, 2), 6);
    }

    /// <summary>Slice 23 (FDP3): a site's radar is heard before it sees a thing of the size its reach is written for, or smaller, at any height.</summary>
    [Theory]
    [InlineData(4.0, 300.0, 10.0)]
    [InlineData(4.0, 3000.0, 10.0)]
    [InlineData(10.0, 9000.0, 1.0)]
    [InlineData(2.0, 50.0, 0.1)]
    public void ASiteIsHeardBeforeItSees(double radarTiles, double metres, double squareMetres) =>
        Assert.True(SkyRule.HeardTiles(radarTiles, metres) >= SkyRule.SeesTiles(radarTiles, metres, squareMetres));

    [Fact]
    public void HearingStopsAtTheHorizonAndASiteThatDoesNotLookIsNotHeard()
    {
        Assert.Equal(SkyRule.HorizonKilometres(100.0) / WorldScaleRule.KilometresPerTile, SkyRule.HeardTiles(50.0, 100.0), 6);
        Assert.Equal(0.0, SkyRule.HeardTiles(0.0, 9000.0));
        Assert.Equal(1.0 * SkyRule.HeardFactor, SkyRule.HeardTiles(1.0, 9000.0), 6);
    }
}
