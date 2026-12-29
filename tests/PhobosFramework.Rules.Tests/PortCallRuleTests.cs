using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A boat with missiles at another side's port (WM26 to WM31 in docs/development/strategic-submarine-world.md).</summary>
public class PortCallRuleTests
{
    static readonly PortCallFigures F = new();

    [Theory]
    [InlineData(false, false, false, PortGrudge.None)]
    [InlineData(true, true, true, PortGrudge.Struck)]
    [InlineData(false, true, true, PortGrudge.UnderFallout)]
    [InlineData(false, false, true, PortGrudge.Faith)]
    public void WhatWasDoneToASideComesBeforeWhatItBelieves(bool struck, bool under, bool faith, PortGrudge why) => Assert.Equal(why, PortCallRule.Grudge(struck, under, faith));

    [Theory]
    [InlineData(LoadsKnown.Unknown, false)]
    [InlineData(LoadsKnown.Unknown, true)]
    [InlineData(LoadsKnown.Nuclear, false)]
    [InlineData(LoadsKnown.Nuclear, true)]
    public void APortThatDoesNotMindNeverAsks(LoadsKnown loads, bool saidNothing) => Assert.Equal(PortDoor.Open, PortCallRule.Door(minds: false, loads, saidNothing));

    [Fact]
    public void OneThatMindsAsksAndRefusesHerForNuclearArmsOrForSilence()
    {
        Assert.Equal(PortDoor.Asks, PortCallRule.Door(minds: true, LoadsKnown.Unknown, saidNothing: false));
        Assert.Equal(PortDoor.Silent, PortCallRule.Door(minds: true, LoadsKnown.Unknown, saidNothing: true));
        Assert.Equal(PortDoor.Nuclear, PortCallRule.Door(minds: true, LoadsKnown.Nuclear, saidNothing: false));
    }

    [Theory]
    [InlineData(LoadsKnown.None)]
    [InlineData(LoadsKnown.Plain)]
    public void WhatTheyKnowOutweighsWhatHerPeopleWouldNotSay(LoadsKnown loads) => Assert.Equal(PortDoor.Open, PortCallRule.Door(minds: true, loads, saidNothing: true));

    [Fact]
    public void AnAnswerHoldsUntilSheHasLainAtHomeSince()
    {
        Assert.True(PortCallRule.StillHolds(1000, ArmsWord.NotKnown));
        Assert.True(PortCallRule.StillHolds(1000, 900));
        Assert.True(PortCallRule.StillHolds(1000, 1000));
        Assert.False(PortCallRule.StillHolds(1000, 1001));
    }

    [Fact]
    public void ATownWarmsToHerOnceAYear()
    {
        int year = (int)(F.daysBetween * 60000);
        Assert.True(PortCallRule.Warms(null, 5, year));
        Assert.False(PortCallRule.Warms(5, 5 + year - 1, year));
        Assert.True(PortCallRule.Warms(5, 5 + year, year));
    }

    [Fact]
    public void TheFiguresAreTheRecords() => Assert.Equal((5, 60f, 24f), (F.goodwill, F.daysBetween, F.knownHours));
}
