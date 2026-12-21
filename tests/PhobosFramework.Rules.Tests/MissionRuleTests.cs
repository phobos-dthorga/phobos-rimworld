using Phobos.Framework.Space;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>When a mission goes, holds or gives up, its pad and its load (LC10 to LC12 in docs/development/launch-control.md). Times are in hours here.</summary>
public class MissionRuleTests
{
    const long Day = 24;

    [Fact]
    public void ItWaitsForItsTimeThenLaunchesFromAReadyPad()
    {
        Assert.Equal((MissionStep.Wait, 100L, -1L), MissionRule.Look(99, 100, true, true, -1, 6, Day));
        Assert.Equal(MissionStep.Launch, MissionRule.Look(100, 100, true, true, -1, 6, Day).Step);
    }

    [Fact]
    public void WithNoOrderItsTimePassesByToTheNextDay() =>
        Assert.Equal((MissionStep.PassBy, 124L, -1L), MissionRule.Look(100, 100, false, true, -1, 6, Day));

    [Fact]
    public void AHoldBeginsOnceAndGoesWhenItClears()
    {
        Assert.Equal((MissionStep.BeginHold, 100L, 100L), MissionRule.Look(100, 100, true, false, -1, 6, Day));
        Assert.Equal((MissionStep.Hold, 100L, 100L), MissionRule.Look(103, 100, true, false, 100, 6, Day));
        Assert.Equal((MissionStep.Launch, 100L, 100L), MissionRule.Look(105, 100, true, true, 100, 6, Day));
    }

    [Fact]
    public void PastItsLimitItWaitsForTheSameTimeTheNextDay() =>
        Assert.Equal((MissionStep.GiveUp, 124L, -1L), MissionRule.Look(106, 100, true, false, 100, 6, Day));

    [Fact]
    public void WithNoLimitToHoldItGivesUpAtOnce() =>
        Assert.Equal((MissionStep.GiveUp, 124L, -1L), MissionRule.Look(100, 100, true, false, -1, 0, Day));

    [Fact]
    public void ADaysLimitHoldsStraightOnIntoTheNextDay()
    {
        Assert.Equal(MissionStep.Hold, MissionRule.Look(123, 100, true, false, 100, 24, Day).Step);
        Assert.Equal((MissionStep.HoldAnotherDay, 124L, 100L), MissionRule.Look(124, 100, true, false, 100, 24, Day));
        Assert.Equal(MissionStep.Hold, MissionRule.Look(125, 124, true, false, 100, 24, Day).Step);
    }

    [Fact]
    public void ATimeLongPastMovesToTheNextOneToCome() =>
        Assert.Equal((MissionStep.PassBy, 196L, -1L), MissionRule.Look(180, 100, false, false, -1, 6, Day));

    [Fact]
    public void TheDefaultLimitIsOneThePlayerMayChoose() => Assert.Contains(MissionRule.DefaultHoldHours, MissionRule.HoldLimits);

    [Fact]
    public void TheLowestNumberedReadyPadHoldingThePackageServes()
    {
        var pads = new[]
        {
            new PadView(4, PackageFit.Fits, true), new PadView(1, PackageFit.OtherItem, false), new PadView(2, PackageFit.Fits, false), new PadView(3, PackageFit.Fits, true),
        };
        Assert.Equal(3, MissionRule.Choose(pads));
        Assert.Equal(2, MissionRule.Holding(pads));
        Assert.Equal(-1, MissionRule.Choose(new[] { pads[1], pads[2] }));
        Assert.Equal(-1, MissionRule.Holding(new[] { pads[1] }));
    }

    static PadLoadView Pad(int number, PackageFit fit = PackageFit.Empty, bool takes = false, bool free = false, bool spoken = false, bool asked = false) =>
        new(number, fit, takes, free, spoken, asked);

    [Fact]
    public void ItAsksTheLowestFreePadOnlyWhenNoneHoldsOrAwaitsItsLoad()
    {
        Assert.Equal((LoadStep.Held, 1), MissionRule.Load(new[] { Pad(1, free: true), Pad(2, PackageFit.Fits) }));
        Assert.Equal((LoadStep.Coming, 1), MissionRule.Load(new[] { Pad(1, free: true), Pad(2, takes: true) }));
        Assert.Equal((LoadStep.Ask, 1), MissionRule.Load(new[] { Pad(5, free: true), Pad(2, free: true), Pad(1, PackageFit.OtherItem) }));
        Assert.Equal((LoadStep.NoneFree, -1), MissionRule.Load(new[] { Pad(1), Pad(2, PackageFit.OtherItem) }));
    }

    [Fact]
    public void TwoMissionsNeverCountOnOnePad() =>
        Assert.Equal((LoadStep.Ask, 1), MissionRule.Load(new[] { Pad(1, PackageFit.Fits, spoken: true), Pad(2, free: true) }));

    [Fact]
    public void OtherPartsInThePadItAskedDoNotFillEveryPad() =>
        Assert.Equal((LoadStep.AskedAlready, 0), MissionRule.Load(new[] { Pad(1, PackageFit.OtherParts, takes: true, asked: true), Pad(2, free: true) }));

    [Fact]
    public void APadThePlayerSetBackIsNotAskedAgain()
    {
        Assert.Equal((LoadStep.NoneFree, -1), MissionRule.Load(new[] { Pad(1, free: true, asked: true) }));
        Assert.Equal((LoadStep.Ask, 1), MissionRule.Load(new[] { Pad(1, free: true, asked: true), Pad(2, free: true) }));
    }
}
