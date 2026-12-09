using System;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Wind and waves over the globe, worked out and never saved (working boats, WB1).</summary>
public class SeaRuleTests
{
    static double Waves(SeaWindPattern sea, double lat, double lon, double hour, double winter = 0) => SeaRule.WaveHeight(
        sea.At(lat, lon, hour, winter).Speed, sea.At(lat, lon, hour - SeaRule.FirstLookBack, winter).Speed,
        sea.At(lat, lon, hour - SeaRule.SecondLookBack, winter).Speed, false, false);

    /// <summary>Places spread evenly over the globe between the polar ice, over some years, for several worlds.</summary>
    static double[] Heights(int worlds = 12)
    {
        var random = new Random(4);
        return Enumerable.Range(0, worlds).SelectMany(world =>
        {
            var sea = new SeaWindPattern(world * 1000 + 17);
            return Enumerable.Range(0, 4000).Select(_ =>
            {
                double lat;
                do lat = Math.Asin(random.NextDouble() * 2 - 1) * 180 / Math.PI;
                while (Math.Abs(lat) > 70);
                return Waves(sea, lat, random.NextDouble() * 360, random.NextDouble() * 24 * 180);
            });
        }).ToArray();
    }

    [Fact]
    public void TheSameQuestionAlwaysHasTheSameAnswer()
    {
        Assert.Equal(new SeaWindPattern(5).At(-38, 146, 1234, 0.3), new SeaWindPattern(5).At(-38, 146, 1234, 0.3));
        Assert.NotEqual(new SeaWindPattern(5).At(-38, 146, 1234, 0.3), new SeaWindPattern(6).At(-38, 146, 1234, 0.3));
    }

    [Fact]
    public void EachStepHasAFairShareOfTheHours()
    {
        // The design's shares: 20, 30, 28, 15, 6 and 1 in a hundred.
        double[] heights = Heights();
        double Share(double from, double to) => heights.Count(h => h > from && h <= to) / (double)heights.Length;
        Assert.InRange(Share(-1, 0.5), 0.14, 0.26);
        Assert.InRange(Share(0.5, 1.25), 0.24, 0.36);
        Assert.InRange(Share(1.25, 2.5), 0.22, 0.34);
        Assert.InRange(Share(2.5, 4), 0.10, 0.20);
        Assert.InRange(Share(4, 6), 0.03, 0.09);
        Assert.InRange(Share(6, 99), 0.002, 0.03);
    }

    [Fact]
    public void TheMiddleLatitudesAreRougherAndWinterMoreSo()
    {
        var sea = Enumerable.Range(0, 20).Select(i => new SeaWindPattern(i)).ToArray();
        double Mean(double lat, double winter) => sea.Average(s => Enumerable.Range(0, 400).Average(i => Waves(s, lat, i * 37 % 360, i * 53, winter)));
        double tropics = Mean(5, 0), middle = Mean(50, 0), winter = Mean(50, 1), summer = Mean(50, -1);
        Assert.True(middle > tropics * 1.3, $"{middle} against {tropics}");
        Assert.True(winter > middle && middle > summer);
        Assert.Equal(Mean(5, 1), tropics, 1);
    }

    [Fact]
    public void TheSeaChangesSlowlyFromHourToHourAndTileToTile()
    {
        var sea = new SeaWindPattern(99);
        for (int hour = 0; hour < 24 * 60; hour++)
        {
            Assert.InRange(Math.Abs(sea.At(-45, 10, hour + 1, 0).Speed - sea.At(-45, 10, hour, 0).Speed), 0, 1.5);
            // A world tile is about a quarter of a degree.
            Assert.InRange(Math.Abs(sea.At(-45, 10.3, hour, 0).Speed - sea.At(-45, 10, hour, 0).Speed), 0, 0.6);
        }
    }

    [Fact]
    public void AStormPassesWithinDays()
    {
        // From the calmest hour to the roughest of any fortnight, in a stormy latitude, the sea is never stuck.
        var sea = new SeaWindPattern(3);
        for (int start = 0; start < 24 * 180; start += 24 * 15)
        {
            double[] fortnight = Enumerable.Range(0, 24 * 15).Select(h => Waves(sea, 48, 200, start + h)).ToArray();
            Assert.True(fortnight.Max() - fortnight.Min() > 0.75, $"day {start / 24}: {fortnight.Min()} to {fortnight.Max()}");
        }
    }

    [Fact]
    public void WavesFollowTheWindLate()
    {
        Assert.Equal(0.22 * 100 / 9.81, SeaRule.WaveHeight(10, 10, 10, false, false), 6);
        double risen = SeaRule.WaveHeight(15, 5, 5, false, false), steady = SeaRule.WaveHeight(15, 15, 15, false, false);
        Assert.True(risen < steady);
        Assert.True(SeaRule.WaveHeight(0, 15, 15, false, false) > 0.5);
        Assert.Equal(1, SeaRule.NowShare + SeaRule.SixHoursShare + SeaRule.TwelveHoursShare, 9);
    }

    [Fact]
    public void LandToWindwardSheltersAndALakeStaysLow()
    {
        Assert.Equal(SeaRule.WaveHeight(12, 12, 12, false, false) / 2, SeaRule.WaveHeight(12, 12, 12, true, false), 9);
        Assert.Equal(SeaRule.LakeHighest, SeaRule.WaveHeight(25, 25, 25, false, true), 9);
        Assert.True(SeaRule.Sheltered(350, new[] { 10.0 }));
        Assert.True(SeaRule.Sheltered(270, new[] { 90.0, 285.0 }));
        Assert.False(SeaRule.Sheltered(270, new[] { 90.0, 310.0 }));
        Assert.False(SeaRule.Sheltered(0, Array.Empty<double>()));
    }

    [Theory]
    [InlineData(0, SeaState.Glassy)]
    [InlineData(0.5, SeaState.Smooth)]
    [InlineData(1.25, SeaState.Slight)]
    [InlineData(1.3, SeaState.Moderate)]
    [InlineData(4, SeaState.Rough)]
    [InlineData(5.9, SeaState.VeryRough)]
    [InlineData(20, SeaState.Phenomenal)]
    public void TheSailorsWords(double metres, SeaState state) => Assert.Equal(state, SeaRule.State(metres));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(6.7, 4)]
    [InlineData(12.3, 6)]
    [InlineData(19, 8)]
    [InlineData(40, 12)]
    public void TheBeaufortScale(double speed, int force) => Assert.Equal(force, SeaRule.Beaufort(speed));

    static readonly SeaPlace Open = new(-38, 146, 0.2, Array.Empty<double>(), false);

    [Fact]
    public void AnHourAtAPlaceIsTheSumsTogether()
    {
        var sea = new SeaWindPattern(11);
        SeaHour hour = SeaRule.At(sea, Open, 500);
        Assert.Equal(sea.At(-38, 146, 500, 0.2), hour.Wind);
        Assert.Equal(SeaRule.WaveHeight(sea.At(-38, 146, 500, 0.2).Speed, sea.At(-38, 146, 494, 0.2).Speed, sea.At(-38, 146, 488, 0.2).Speed, false, false), hour.Waves, 9);
        Assert.Equal(SeaRule.State(hour.Waves), hour.State);
        Assert.Equal(SeaRule.Beaufort(hour.Wind.Speed), hour.Force);
    }

    [Fact]
    public void LandAllRoundAndALakeKeepTheWavesDown()
    {
        var sea = new SeaWindPattern(11);
        var ringed = Open with { LandBearings = Enumerable.Range(0, 6).Select(i => i * 60.0).ToArray() };
        for (int hour = 0; hour < 24 * 30; hour += 7)
        {
            Assert.Equal(SeaRule.At(sea, Open, hour).Waves * SeaRule.ShelteredShare, SeaRule.At(sea, ringed, hour).Waves, 9);
            Assert.True(SeaRule.At(sea, Open with { Lake = true }, hour).Waves <= SeaRule.LakeHighest);
        }
    }

    [Fact]
    public void TheWorstAheadIsTheRoughestHourLookedAt()
    {
        var sea = new SeaWindPattern(23);
        for (int start = 0; start < 24 * 60; start += 31)
        {
            SeaHour worst = SeaRule.Worst(sea, Open, start, 24, 3);
            double roughest = Enumerable.Range(0, 9).Max(i => SeaRule.At(sea, Open, start + i * 3).Waves);
            Assert.Equal(roughest, worst.Waves, 9);
            Assert.InRange(worst.Hour, start, start + 24);
        }
        // The last hour counts even when the step does not land on it, and nothing ahead is the hour now.
        Assert.True(SeaRule.Worst(sea, Open, 100, 10, 4).Waves >= SeaRule.At(sea, Open, 110).Waves);
        Assert.Equal(SeaRule.At(sea, Open, 100), SeaRule.Worst(sea, Open, 100, 0, 3));
    }
}
