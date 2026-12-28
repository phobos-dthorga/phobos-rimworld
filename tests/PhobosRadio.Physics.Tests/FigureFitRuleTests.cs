using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Radio 0.586.0 (RW19): a paper may only say what its figures did.</summary>
public class FigureFitRuleTests
{
    static List<(float, float)> Of(int count, Func<double, double> height, double scatter = 0, int seed = 1)
    {
        var random = new Random(seed);
        return Enumerable.Range(0, count).Select(i =>
        {
            double t = i / (double)(count - 1);
            return ((float)(3 + 17 * t), (float)(40 + 25 * height(t) + 25 * scatter * (random.NextDouble() * 2 - 1)));
        }).ToList();
    }

    static JointShape Shape(int count, Func<double, double> height, double scatter = 0.03) => FigureFitRule.Fit(Of(count, height, scatter)).Shape;

    [Fact]
    public void ReadsWhatTheMeasurementsDid()
    {
        Assert.Equal(JointShape.Climbs, Shape(8, t => t));
        Assert.Equal(JointShape.Falls, Shape(8, t => -t));
        Assert.Equal(JointShape.Peaks, Shape(12, t => -4 * (t - .5) * (t - .5)));
        Assert.Equal(JointShape.Dips, Shape(12, t => 4 * (t - .5) * (t - .5)));
        Assert.Equal(JointShape.Levels, Shape(12, t => 1 - Math.Exp(-4.5 * t)));
        // Falling steeply and then more kindly is still a fall, and a climb that grows steeper a climb.
        Assert.Equal(JointShape.Falls, Shape(12, t => Math.Exp(-3 * t)));
        Assert.Equal(JointShape.Climbs, Shape(12, t => t * t));
    }

    [Fact]
    public void SaysNothingOfWhatIsAllAlike()
    {
        FigureFit fit = FigureFitRule.Fit(Of(9, _ => 0.3));
        Assert.Equal(JointShape.NoRule, fit.Shape);
        Assert.Equal(0.5, fit.At(0.7), 6);
    }

    /// <summary>Chance alone passes for a rule about as seldom as the test promises: one in twenty for the line, and as many again for the curve.</summary>
    [Theory]
    [InlineData(5)]
    [InlineData(8)]
    [InlineData(24)]
    public void ChanceSeldomPassesForARule(int count)
    {
        int found = 0;
        const int Tries = 4000;
        var random = new Random(77);
        for (int i = 0; i < Tries; i++)
        {
            // Sums of twelve, near enough a bell curve.
            var points = Enumerable.Range(0, count).Select(at => ((float)at, (float)Enumerable.Range(0, 12).Sum(_ => random.NextDouble()))).ToList();
            if (FigureFitRule.Fit(points).Shape != JointShape.NoRule) found++;
        }
        Assert.InRange(found / (double)Tries, 0.05, 0.13);
    }

    [Fact]
    public void FewMustAgreeCloselyAndManyMayScatter()
    {
        int Found(int count) => Enumerable.Range(0, 200).Count(seed => FigureFitRule.Fit(Of(count, t => t, 0.9, seed)).Shape == JointShape.Climbs);
        Assert.True(Found(24) > Found(5) + 80, Found(24) + " of 24, " + Found(5) + " of 5");
    }

    /// <summary>The 5% points of Student's t, from the printed tables.</summary>
    [Theory]
    [InlineData(1, 12.706)]
    [InlineData(2, 4.303)]
    [InlineData(3, 3.182)]
    [InlineData(4, 2.776)]
    [InlineData(6, 2.447)]
    [InlineData(10, 2.228)]
    [InlineData(20, 2.086)]
    public void TheTestIsStudents(int degrees, double table) => Assert.InRange(FigureFitRule.Critical(degrees), table * 0.97, table * 1.03);

    [Fact]
    public void TheLineIsTheLeastSquaresOne()
    {
        // y = t exactly: a line with nothing left over.
        FigureFit fit = FigureFitRule.Fit(Of(6, t => t));
        Assert.Equal(JointShape.Climbs, fit.Shape);
        Assert.Equal(0, fit.A, 5);
        Assert.Equal(1, fit.B, 5);
        Assert.Equal(1, fit.Fits, 5);
        FigureFit bent = FigureFitRule.Fit(Of(11, t => 4 * t * (1 - t)));
        Assert.Equal(JointShape.Peaks, bent.Shape);
        Assert.Equal(1, bent.At(0.5), 3);
        Assert.Equal(0, bent.At(0), 3);
    }

    [Fact]
    public void ThinsEvenlyAndKeepsBothEnds()
    {
        List<(float Along, float Height)> kept = FigureFitRule.Thin(Of(300, t => t).AsEnumerable().Reverse());
        Assert.Equal(FigureFitRule.Most, kept.Count);
        Assert.Equal(3f, kept[0].Along);
        Assert.Equal(20f, kept[^1].Along);
        Assert.Equal(kept.OrderBy(each => each.Along), kept);
        Assert.Equal(2, FigureFitRule.Thin(new[] { (1f, float.NaN), (2f, 3f), (float.PositiveInfinity, 1f), (0f, 1f) }).Count);
    }

    [Fact]
    public void NeedsEnoughAndNotAllAtOnePlace()
    {
        Assert.False(FigureFitRule.Enough(Of(4, t => t)));
        Assert.True(FigureFitRule.Enough(Of(5, t => t)));
        Assert.False(FigureFitRule.Enough(Enumerable.Range(0, 9).Select(i => (4f, (float)i)).ToList()));
        Assert.False(FigureFitRule.Enough(new List<(float, float)>()));
    }
}

/// <summary>Radio 0.586.0 (RW22): the question a paper leaves open is a real one.</summary>
public class OpenQuestionRuleTests
{
    static readonly PlaceClimate Home = new(12, 300, 900), Town = new(4, 1210, 1450);
    static readonly OpenQuestion[] All = { OpenQuestion.Colder, OpenQuestion.Hotter, OpenQuestion.Higher, OpenQuestion.Wetter };

    [Fact]
    public void NeitherPlaceAnswersItsOwnQuestion()
    {
        foreach (OpenQuestion question in All)
        {
            double limit = OpenQuestionRule.Limit(question, Home, Town);
            Assert.False(OpenQuestionRule.Answers(question, limit, Home));
            Assert.False(OpenQuestionRule.Answers(question, limit, Town));
        }
    }

    [Fact]
    public void AsksForMuchMoreThanTheFurtherOfTheTwo()
    {
        Assert.Equal(-11, OpenQuestionRule.Limit(OpenQuestion.Colder, Home, Town));
        Assert.Equal(27, OpenQuestionRule.Limit(OpenQuestion.Hotter, Home, Town));
        Assert.Equal(2050, OpenQuestionRule.Limit(OpenQuestion.Higher, Home, Town));
        Assert.Equal(2500, OpenQuestionRule.Limit(OpenQuestion.Wetter, Home, Town));
    }

    [Fact]
    public void APlaceBeyondTheLimitAnswersIt()
    {
        Assert.True(OpenQuestionRule.Answers(OpenQuestion.Colder, -11, new(-11, 0, 0)));
        Assert.False(OpenQuestionRule.Answers(OpenQuestion.Colder, -11, new(-10.9, 9000, 9000)));
        Assert.True(OpenQuestionRule.Answers(OpenQuestion.Hotter, 27, new(27.2, 0, 0)));
        Assert.True(OpenQuestionRule.Answers(OpenQuestion.Higher, 2050, new(0, 2050, 0)));
        Assert.True(OpenQuestionRule.Answers(OpenQuestion.Wetter, 2500, new(0, 0, 2600)));
        Assert.False(OpenQuestionRule.Answers(OpenQuestion.None, 0, new(-99, 9999, 9999)));
    }

    [Fact]
    public void EveryPaperPutsAllFourInAnOrderOfItsOwn()
    {
        foreach (int seed in new[] { 0, 1, 2, 3, -1, int.MinValue, 987654321 }) Assert.Equal(All, OpenQuestionRule.Order(seed).OrderBy(each => each));
        Assert.Equal(4, Enumerable.Range(0, 4).Select(seed => OpenQuestionRule.Order(seed).First()).Distinct().Count());
    }
}
