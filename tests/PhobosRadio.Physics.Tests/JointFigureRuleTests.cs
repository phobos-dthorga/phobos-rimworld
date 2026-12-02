using System;
using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class JointFigureRuleTests
{
    static readonly JointFigure[] Figures = Enum.GetValues<JointFigure>();

    [Fact]
    public void TheSamePaperDrawsTheSameFigure()
    {
        foreach (JointFigure figure in Figures) Assert.Equal(JointFigureRule.Points(figure, 4242), JointFigureRule.Points(figure, 4242));
    }

    [Fact]
    public void EveryMeasurementIsInsideTheFigureAndInOrder()
    {
        for (int seed = 0; seed < 400; seed++)
            foreach (JointFigure figure in Figures)
            {
                var points = JointFigureRule.Points(figure, seed);
                Assert.All(points, point => Assert.InRange(point.Along, 0f, 1f));
                Assert.All(points, point => Assert.InRange(point.Height, 0.03f, 0.97f));
                Assert.Equal(points.OrderBy(point => point.Along), points);
            }
    }

    [Fact]
    public void EveryShapeComesUp() => Assert.Equal(5, Enumerable.Range(0, 200).Select(JointFigureRule.Shape).Distinct().Count());

    /// <summary>The words say what the line did, so the line must do it.</summary>
    [Fact]
    public void TheLineDoesWhatTheWordsSay()
    {
        for (int seed = 0; seed < 300; seed++)
        {
            float At(JointShape shape, float along) => JointFigureRule.Line(shape, seed, along);
            Assert.True(At(JointShape.Climbs, 1f) > At(JointShape.Climbs, 0f) + 0.5f);
            Assert.True(At(JointShape.Levels, 0.5f) > At(JointShape.Levels, 0f) + 0.4f && Math.Abs(At(JointShape.Levels, 1f) - At(JointShape.Levels, 0.7f)) < 0.06f);
            Assert.True(At(JointShape.Falls, 1f) < At(JointShape.Falls, 0f) - 0.5f);
            float top = Enumerable.Range(0, 101).Max(i => At(JointShape.Peaks, i / 100f));
            Assert.True(top > At(JointShape.Peaks, 0f) + 0.3f && top > At(JointShape.Peaks, 1f) + 0.3f);
            float low = Enumerable.Range(0, 101).Min(i => At(JointShape.Dips, i / 100f));
            Assert.True(low < At(JointShape.Dips, 0f) - 0.3f && low < At(JointShape.Dips, 1f) - 0.3f);
        }
    }
}
