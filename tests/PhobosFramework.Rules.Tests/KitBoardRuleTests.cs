using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The sums behind the UI kit's board pieces (LC32 to LC36 in docs/development/launch-control.md).</summary>
public class LampRuleTests
{
    const LampState G = LampState.Good, W = LampState.Waiting, B = LampState.Bad, N = LampState.NotModelled;

    [Fact]
    public void TheFirstBadLampIsTheOneAskedFirst()
    {
        Assert.Equal(2, LampRule.FirstBad(new[] { G, W, B, B }));
        Assert.Equal(-1, LampRule.FirstBad(new[] { G, W }));
    }

    [Fact]
    public void TheWordsGoToBadThenWaitingThenNotModelled()
    {
        Assert.Equal(3, LampRule.ToSay(new[] { N, W, G, B }));
        Assert.Equal(1, LampRule.ToSay(new[] { N, W, G }));
        Assert.Equal(0, LampRule.ToSay(new[] { N, G }));
        Assert.Equal(-1, LampRule.ToSay(new[] { G, G }));
    }

    [Fact]
    public void OnlyAllGoodIsGood()
    {
        Assert.Equal(G, LampRule.Worst(new[] { G, G }));
        Assert.Equal(N, LampRule.Worst(new[] { G, N }));
        Assert.Equal(W, LampRule.Worst(new[] { N, W }));
        Assert.Equal(B, LampRule.Worst(new[] { W, B }));
        Assert.Equal(N, LampRule.Worst(System.Array.Empty<LampState>()));
    }

    [Fact]
    public void TheReasonStandsBesideTheLampsWhereItFits()
    {
        var places = new List<LampPlace>();
        var (words, lines) = LampRule.Lay(new[] { 40f, 40f }, 200f, 10f, 100f, places);
        Assert.Equal(new[] { new LampPlace(0f, 0), new LampPlace(50f, 0) }, places);
        Assert.Equal((new LampPlace(100f, 0), 1), (words, lines));
    }

    [Fact]
    public void ANarrowRowPutsTheReasonUnderAndWrapsItsLamps()
    {
        var places = new List<LampPlace>();
        var (words, lines) = LampRule.Lay(new[] { 40f, 40f, 40f }, 95f, 10f, 80f, places);
        Assert.Equal(new LampPlace(0f, 1), places[2]);
        Assert.Equal((new LampPlace(0f, 2), 3), (words, lines));
    }

    [Fact]
    public void NoLampsAndNoWordsTakeNoLine() => Assert.Equal(0, LampRule.Lay(System.Array.Empty<float>(), 100f, 10f, 0f, new List<LampPlace>()).Lines);
}

public class CountdownRuleTests
{
    [Fact]
    public void ItComesThenIsNow()
    {
        Assert.Equal(CountdownState.ToCome, CountdownRule.State(99, 100, held: false));
        Assert.Equal(CountdownState.Now, CountdownRule.State(100, 100, held: false));
    }

    [Fact]
    public void AHoldRunsToItsLimit()
    {
        Assert.Equal(CountdownState.Holding, CountdownRule.State(150, 100, held: true, holdUntil: 200));
        Assert.Equal(CountdownState.PastLimit, CountdownRule.State(200, 100, held: true, holdUntil: 200));
        Assert.Equal(CountdownState.Holding, CountdownRule.State(9999, 100, held: true));
        Assert.Equal(50, CountdownRule.LimitLeft(150, 200));
        Assert.Equal(-1, CountdownRule.LimitLeft(150, -1));
    }

    [Fact]
    public void TicksHeldAndLeftNeverRunBelowNothing()
    {
        Assert.Equal(0, CountdownRule.Left(200, 100));
        Assert.Equal(40, CountdownRule.Held(140, 100));
        Assert.Equal(0, CountdownRule.Held(90, 100));
        Assert.Equal(-1, CountdownRule.Held(140, -1));
        Assert.Equal(int.MaxValue, CountdownRule.Left(-10, int.MaxValue));
    }
}

public class TimeLaneRuleTests
{
    const int Day = TimeLaneRule.TicksPerDay, Hour = TimeLaneRule.TicksPerHour;

    [Fact]
    public void AMomentFallsAtItsShare()
    {
        Assert.Equal(0.25, TimeLaneRule.Share(1000 + Day / 4, 1000, Day), 9);
        Assert.True(TimeLaneRule.InView(1000 + Day, 1000, Day));
        Assert.False(TimeLaneRule.InView(999, 1000, Day));
        Assert.True(TimeLaneRule.InView(int.MaxValue, int.MaxValue - 10, Day));
    }

    [Fact]
    public void AStretchIsClippedToTheStrip()
    {
        Assert.True(TimeLaneRule.Clip(-Day, Day / 2, 0, Day, out double a, out double b));
        Assert.Equal((0.0, 0.5), (a, b));
        Assert.False(TimeLaneRule.Clip(Day, 2 * Day, 0, Day, out _, out _));
        Assert.False(TimeLaneRule.Clip(10, 10, 0, Day, out _, out _));
    }

    [Theory]
    [InlineData(1, 6 * Hour, 3)]
    [InlineData(3, Day, 2)]
    [InlineData(10, 2 * Day, 4)]
    [InlineData(60, 10 * Day, 5)]
    public void EachSpanOfferedGetsRoundDivisions(int days, int step, int inside)
    {
        var at = new List<int>();
        TimeLaneRule.Divisions(days * Day, at);
        Assert.Equal(step, TimeLaneRule.Step(days * Day));
        Assert.Equal(inside, at.Count);
    }

    [Fact]
    public void AVeryLongSpanStillGetsFewDivisions()
    {
        var at = new List<int>();
        TimeLaneRule.Divisions(int.MaxValue, at);
        Assert.InRange(at.Count, 1, TimeLaneRule.MostDivisions);
        TimeLaneRule.Divisions(0, at);
        Assert.Empty(at);
    }
}

public class BoardRuleTests
{
    static readonly int[] Counts = { 5, 0, 2 };

    static BoardPlace Go(int group, int index, BoardStep step) => BoardRule.Move(Counts, 3, new BoardPlace(group, index), step);

    [Fact]
    public void ColumnsAreAsManyAsFit()
    {
        Assert.Equal(1, BoardRule.Columns(100f, 180f, 6f));
        Assert.Equal(1, BoardRule.Columns(365f, 180f, 6f));
        Assert.Equal(2, BoardRule.Columns(366f, 180f, 6f));
    }

    [Fact]
    public void KeysGoAcrossDownAndOverAnEmptyGroup()
    {
        Assert.Equal(new BoardPlace(0, 1), Go(0, 0, BoardStep.Right));
        Assert.Equal(new BoardPlace(2, 0), Go(0, 4, BoardStep.Right));
        Assert.Equal(new BoardPlace(0, 4), Go(2, 0, BoardStep.Left));
        Assert.Equal(new BoardPlace(0, 3), Go(0, 0, BoardStep.Down));
        Assert.Equal(new BoardPlace(0, 4), Go(0, 2, BoardStep.Down));
        Assert.Equal(new BoardPlace(2, 1), Go(0, 4, BoardStep.Down));
        Assert.Equal(new BoardPlace(0, 4), Go(2, 1, BoardStep.Up));
        Assert.Equal(new BoardPlace(0, 1), Go(0, 4, BoardStep.Up));
    }

    [Fact]
    public void TheEndsHoldAndNothingSelectedStartsAtTheFirst()
    {
        Assert.Equal(new BoardPlace(0, 0), Go(0, 0, BoardStep.Left));
        Assert.Equal(new BoardPlace(0, 1), Go(0, 1, BoardStep.Up));
        Assert.Equal(new BoardPlace(2, 1), Go(2, 1, BoardStep.Right));
        Assert.Equal(new BoardPlace(2, 0), Go(2, 0, BoardStep.Down));
        Assert.Equal(new BoardPlace(0, 0), BoardRule.Move(Counts, 3, BoardPlace.None, BoardStep.Down));
        Assert.False(BoardRule.Move(new[] { 0 }, 3, BoardPlace.None, BoardStep.Down).Any);
    }

    [Fact]
    public void NumbersCountThroughTheGroups()
    {
        Assert.Equal(new BoardPlace(2, 1), BoardRule.Numbered(Counts, 6));
        Assert.False(BoardRule.Numbered(Counts, 7).Any);
    }

    [Fact]
    public void OnlyRowsInViewAreDrawn()
    {
        Assert.Equal((0, 2), BoardRule.RowsInView(30f, 100f, 9, 0f, 200f));
        Assert.Equal((2, 5), BoardRule.RowsInView(30f, 100f, 9, 250f, 450f));
        Assert.Equal((9, 9), BoardRule.RowsInView(30f, 100f, 9, 5000f, 5200f));
    }

    [Fact]
    public void ItScrollsNoMoreThanItMust()
    {
        Assert.Equal(50f, BoardRule.ScrollTo(100f, 40f, 50f, 200f));
        Assert.Equal(20f, BoardRule.ScrollTo(20f, 40f, 50f, 200f));
        Assert.Equal(240f, BoardRule.ScrollTo(400f, 40f, 50f, 200f));
    }
}

public class EdgePanelRuleTests
{
    static readonly ScreenKept Kept = new(154f, 250f, 800f, 35f);

    [Fact]
    public void OnTheRightItClearsTheAlertsAndTheClock()
    {
        var at = EdgePanelRule.Place(1920f, 1080f, 420f, right: true, Kept);
        Assert.Equal(1920f - 154f, at.X + at.Width);
        Assert.Equal((420f, 0f, 800f), (at.Width, at.Y, at.Height));
    }

    [Fact]
    public void ATallOneStandsBesideTheClockAndRunsToTheBar()
    {
        var at = EdgePanelRule.Place(1920f, 1080f, 640f, right: true, Kept, tall: true);
        Assert.Equal(1920f - 250f, at.X + at.Width);
        Assert.Equal((640f, 0f, 1045f), (at.Width, at.Y, at.Height));
    }

    [Fact]
    public void OnTheLeftItRunsToTheBar() => Assert.Equal((0f, 0f, 420f, 1045f), EdgePanelRule.Place(1920f, 1080f, 420f, right: false, Kept));

    [Fact]
    public void ANarrowScreenGivesItAShare() => Assert.Equal(400f, EdgePanelRule.Place(1000f, 700f, 420f, right: true, Kept with { FootTop = 500f }).Width);

    [Fact]
    public void ItKeepsALeastHeight() => Assert.Equal(EdgePanelRule.LeastHeight, EdgePanelRule.Place(1000f, 300f, 420f, right: true, Kept with { FootTop = 20f }).Height);
}
