using System;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class BarRuleTests
{
    [Theory]
    [InlineData(SwitchesShown.Dashboard, false, BarPlace.Folded)]
    [InlineData(SwitchesShown.Dashboard, true, BarPlace.Pinned)]
    [InlineData(SwitchesShown.List, false, BarPlace.Folded)]
    [InlineData(SwitchesShown.List, true, BarPlace.Pinned)]
    [InlineData(SwitchesShown.SmallIcons, false, BarPlace.Small)]
    [InlineData(SwitchesShown.SmallIcons, true, BarPlace.Small)]
    [InlineData(SwitchesShown.AsBefore, false, BarPlace.AsBefore)]
    [InlineData(SwitchesShown.AsBefore, true, BarPlace.AsBefore)]
    public void SwitchesGoByTheirOwnSettingWhateverTheFamiliesSay(SwitchesShown shown, bool pinned, BarPlace place)
    {
        Assert.Equal(place, BarRule.Place(true, shown, folds: true, pinned));
        Assert.Equal(place, BarRule.Place(true, shown, folds: false, pinned));
    }

    [Fact]
    public void AnotherFamilyFoldsUnlessItIsSwitchedOffOrTheButtonIsPinned()
    {
        foreach (SwitchesShown shown in Enum.GetValues<SwitchesShown>())
        {
            Assert.Equal(BarPlace.Folded, BarRule.Place(false, shown, folds: true, pinned: false));
            Assert.Equal(BarPlace.Pinned, BarRule.Place(false, shown, folds: true, pinned: true));
            Assert.Equal(BarPlace.AsBefore, BarRule.Place(false, shown, folds: false, pinned: false));
            Assert.Equal(BarPlace.AsBefore, BarRule.Place(false, shown, folds: false, pinned: true));
        }
    }

    [Fact]
    public void AllOffReachesSwitchedLoadsOnlyAndLeavesWhatItKeeps()
    {
        string[] none = Array.Empty<string>(), keep = { "load.radio" };
        Assert.False(BarRule.Wanted("load.headlamps", none, none, keep, restOff: true));
        Assert.Null(BarRule.Wanted("load.radio", none, none, keep, restOff: true));
        Assert.Null(BarRule.Wanted("radio.transponder", none, none, keep, restOff: true));
        Assert.Null(BarRule.Wanted("load.headlamps", none, none, keep, restOff: false));
    }

    [Fact]
    public void WhatAPresetNamesComesBeforeEverythingElse()
    {
        string[] on = { "load.nightVision" }, off = { "load.headlamps", "radio.transponder" };
        Assert.True(BarRule.Wanted("load.nightVision", on, off, on, restOff: true));
        Assert.False(BarRule.Wanted("load.headlamps", on, off, off, restOff: false));
        Assert.False(BarRule.Wanted("radio.transponder", on, off, null, restOff: false));
    }

    [Theory]
    [InlineData("load.headlamps", true)]
    [InlineData("radio.transponder", false)]
    [InlineData("odd=name", true)]
    public void ASavedSwitchReadsBackAsItWasWritten(string id, bool on)
    {
        Assert.True(BarRule.TryRead(BarRule.Write(id, on), out string readId, out bool readOn));
        Assert.Equal((id, on), (readId, readOn));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("=1")]
    [InlineData("load.headlamps")]
    [InlineData("load.headlamps=2")]
    public void AnythingElseIsRefused(string? text) => Assert.False(BarRule.TryRead(text, out _, out _));
}
