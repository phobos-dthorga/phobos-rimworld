using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class GameMeterRuleTests
{
    [Theory]
    [InlineData(1000, 1003, 3)]
    [InlineData(1000, 1000, 0)]                 // paused: no ticks
    [InlineData(1000, 900, 0)]                  // another save loaded, further back
    [InlineData(1000, 1000 + 2500, 2500)]       // the most one frame counts
    [InlineData(1000, 1000 + 2501, 0)]          // a jump: time advanced, or a load
    public void TicksCountOnlyAsTheSimulationMovesForward(int before, int now, int counted) =>
        Assert.Equal(counted, GameMeterRule.TicksAdvanced(before, now));

    [Fact]
    public void MillisecondsFromAStopwatch()
    {
        Assert.Equal(16.5, GameMeterRule.Milliseconds(165_000, 10_000_000), 6);
        Assert.Equal(0.0, GameMeterRule.Milliseconds(5, 0));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(GameMeterRule.ThingSampleEvery, true)]
    [InlineData(GameMeterRule.ThingSampleEvery * 7 + 3, false)]
    public void ThingsAreTimedOnOneTickInSome(int tick, bool timed) => Assert.Equal(timed, GameMeterRule.IsThingSampleTick(tick));

    [Theory]
    [InlineData(false, 1, GameMeterRule.ThingTiming.None)]        // nobody listens: nothing is put into the game
    [InlineData(false, 3, GameMeterRule.ThingTiming.None)]
    [InlineData(true, 0, GameMeterRule.ThingTiming.None)]
    [InlineData(true, 1, GameMeterRule.ThingTiming.Lists)]        // one map: nothing to share out, so the lists are timed whole
    [InlineData(true, 2, GameMeterRule.ThingTiming.EachThing)]    // a pocket map counts: the time is shared thing by thing
    [InlineData(true, 5, GameMeterRule.ThingTiming.EachThing)]
    public void ThingsAreTimedByTheListsWithOneMap(bool listening, int maps, GameMeterRule.ThingTiming timing) =>
        Assert.Equal(timing, GameMeterRule.TimingOfThings(listening, maps));

    [Theory]
    [InlineData(1, 7)]
    [InlineData(2, 7)]      // the owner's choice
    [InlineData(3, 13)]     // fewer ticks for each map more
    [InlineData(4, 19)]
    [InlineData(5, 31)]
    [InlineData(40, 31)]    // up to a limit
    public void FewerTicksAreTimedAsMoreMapsAreOpen(int maps, int every) => Assert.Equal(every, GameMeterRule.ThingSampleFor(maps));

    [Fact]
    public void EverySampleFigureReachesEveryTurnOfTheRareAndLongLists()
    {
        static int Shared(int a, int b) => b == 0 ? a : Shared(b, a % b);
        for (int maps = 2; maps <= 8; maps++)
        {
            int every = GameMeterRule.ThingSampleFor(maps);
            Assert.Equal(1, Shared(every, GameMeterRule.RareTickTurns));
            Assert.Equal(1, Shared(every, GameMeterRule.LongTickTurns));
        }
    }

    [Theory]
    [InlineData(39, 13, true)]
    [InlineData(40, 13, false)]
    [InlineData(42, 7, true)]
    [InlineData(5, 0, false)]
    public void ASampleTickFollowsItsFigure(int tick, int every, bool timed) => Assert.Equal(timed, GameMeterRule.IsThingSampleTick(tick, every));

    [Fact]
    public void ThingsAreScaledByTheFigureTheyWereTimedAt()
    {
        Assert.Equal(19, GameMeterRule.ThingScale(GameMeterRule.ThingTiming.EachThing, 19));
        Assert.Equal(1, GameMeterRule.ThingScale(GameMeterRule.ThingTiming.Lists, 19));
    }

    [Fact]
    public void OnlyThingByThingTimingIsScaledUp()
    {
        Assert.Equal(1, GameMeterRule.ThingScale(GameMeterRule.ThingTiming.Lists));
        Assert.Equal(1, GameMeterRule.ThingScale(GameMeterRule.ThingTiming.None));
        Assert.Equal(GameMeterRule.ThingSampleEvery, GameMeterRule.ThingScale(GameMeterRule.ThingTiming.EachThing));
    }

    [Fact]
    public void ASampledSumStandsForTheWhole()
    {
        Assert.Equal(12.0, GameMeterRule.Scaled(3.0, 4), 6);
        Assert.Equal(0.0, GameMeterRule.Scaled(3.0, 0));
    }

    [Theory]
    [InlineData(3, "Ashfall", "map 3: Ashfall")]
    [InlineData(3, "  Ashfall ", "map 3: Ashfall")]
    [InlineData(7, null, "map 7")]
    [InlineData(7, " ", "map 7")]
    public void AMapIsNamedByItsIdThenItsPlace(int id, string? place, string tag) => Assert.Equal(tag, GameMeterRule.MapTag(id, place));

    [Theory]
    [InlineData(true, true, true, GameMeterRule.KindResting)]       // resting is what its figures show, whatever else it is
    [InlineData(false, true, true, GameMeterRule.KindPocket)]
    [InlineData(false, false, true, GameMeterRule.KindHome)]
    [InlineData(false, false, false, GameMeterRule.KindOther)]
    public void AMapSaysWhatItIs(bool resting, bool pocket, bool home, string kind) =>
        Assert.Equal(kind, GameMeterRule.MapKind(resting, pocket, home));

    [Theory]
    [InlineData("cabin", "Osprey", "cabin of Osprey")]
    [InlineData(" cabin ", " Osprey ", "cabin of Osprey")]
    [InlineData("cabin", null, "cabin")]
    [InlineData(null, "Osprey", "Osprey")]
    [InlineData(" ", null, null)]
    public void APocketMapIsNamedByWhatHoldsIt(string? what, string? holder, string? place) =>
        Assert.Equal(place, GameMeterRule.PocketPlace(what, holder));
}
