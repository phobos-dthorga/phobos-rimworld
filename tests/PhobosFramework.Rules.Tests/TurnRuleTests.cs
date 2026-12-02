using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class TurnRuleTests
{
    [Fact]
    public void ATurnTakesTheSameTimeHoweverManyFramesAreDrawn()
    {
        foreach (int framesPerSecond in new[] { 24, 60, 144 })
        {
            double angle = 10, turned = 0;
            for (int i = 0; i < framesPerSecond * 4; i++)
            {
                double next = TurnRule.Spin(angle, 15, TurnRule.FrameSeconds(1.0 / framesPerSecond, paused: false));
                turned += TurnRule.Off(angle, next);
                angle = next;
            }
            Assert.Equal(360, turned, 6);
        }
    }

    [Fact]
    public void NoFrameMovesItFar()
    {
        // The worst case: a hitch of half a second, at any pace asked for.
        double frame = TurnRule.FrameSeconds(0.5, paused: false);
        Assert.InRange(TurnRule.Spin(0, 1000, frame), 0.1, 12);
        Assert.InRange(TurnRule.Toward(0, 170, 100000, frame), 0.1, 12);
        // A radar at 15 turns a minute and 30 frames a second.
        Assert.InRange(TurnRule.Spin(0, 15, TurnRule.FrameSeconds(1.0 / 30, paused: false)), 2.9, 3.1);
    }

    [Fact]
    public void ItStandsStillWhilePaused()
    {
        Assert.Equal(0, TurnRule.FrameSeconds(0.02, paused: true));
        Assert.Equal(0, TurnRule.FrameSeconds(double.NaN, paused: false));
        Assert.Equal(77, TurnRule.Spin(77, 15, 0), 9);
    }

    [Fact]
    public void ItTurnsTheShortWayAndStopsThere()
    {
        Assert.Equal(359, TurnRule.Toward(1, 350, 100, 0.02), 6);
        Assert.Equal(350, TurnRule.Toward(351, 350, 100, 0.02), 6);
        Assert.Equal(1, TurnRule.Toward(359, 20, 100, 0.02), 6);
        Assert.Equal(-20, TurnRule.Off(10, 350), 6);
    }
}
