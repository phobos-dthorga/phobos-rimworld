using System.Collections.Generic;
using Phobos.Medical.BroughtBack.Rules;
using Xunit;

namespace Phobos.Medical.Rules.Tests.BroughtBack;

/// <summary>Bringing the dead back (SV167 to SV175): the stack out, the best body, and what of their life is given back.</summary>
public class ReturnRuleTests
{
    [Theory]
    [InlineData(true, true, 0f, StackWay.WithCare)]
    [InlineData(true, true, 99f, StackWay.WithCare)]
    [InlineData(true, false, 5.9f, StackWay.WaitForDoctor)]
    [InlineData(true, false, 6f, StackWay.Quickly)]
    // No head, or past mending: care would save nothing, and the mind is never kept waiting for it.
    [InlineData(false, true, 0f, StackWay.Quickly)]
    public void TheStackComesOutWithCareWhileTheBodyCanBeMended(bool mendable, bool doctor, float hours, StackWay way) =>
        Assert.Equal(way, ReturnRule.WayOut(mendable, doctor, hours, 6f));

    [Theory]
    [InlineData(true, 1, 3, true, BodyChoice.Own)]
    [InlineData(true, 0, 3, true, BodyChoice.Ready)]
    [InlineData(false, 1, 1, true, BodyChoice.Ready)]
    [InlineData(false, 1, 0, true, BodyChoice.Grown)]
    [InlineData(false, 1, 0, false, BodyChoice.None)]
    [InlineData(true, 0, 0, true, BodyChoice.None)]
    public void TheirOwnBodyComesFirstThenAReadyOneThenANewOne(bool own, int gestators, int ready, bool grown, BodyChoice choice) =>
        Assert.Equal(choice, ReturnRule.Choose(new BodiesAtHand(own, gestators, ready, grown)));

    [Fact]
    public void RaceCountsBeforeSexAndSexBeforeAge()
    {
        var bodies = new List<BodyLikeness> { new(false, true, 0f), new(true, false, 1f), new(true, true, 40f), new(true, true, 2f) };
        bodies.Sort(static (a, b) => ReturnRule.Nearer(a, b));
        Assert.Equal(new BodyLikeness[] { new(true, true, 2f), new(true, true, 40f), new(true, false, 1f), new(false, true, 0f) }, bodies);
    }

    [Fact]
    public void AMemoryIsAsOldAsTheTimeThatPassed()
    {
        Assert.Equal(1500, ReturnRule.AgeOnWaking(1000, 500, 60000, false));
        Assert.Null(ReturnRule.AgeOnWaking(1000, 59000, 60000, false));
        Assert.Equal(1000, ReturnRule.AgeOnWaking(1000, 900000, 60000, true));
        Assert.Null(ReturnRule.AgeOnWaking(int.MaxValue - 5, 100, int.MaxValue, false));
    }

    [Fact]
    public void WhatAGestatorIsShortOfCountsWhatItHoldsAndWhatIsInStore()
    {
        Assert.Equal(0, ReturnRule.ShortOf(25f, 0f, 10f, 15));
        Assert.Equal(4, ReturnRule.ShortOf(25f, 0f, 10f, 11));
        Assert.Equal(0, ReturnRule.ShortOf(25f, 0.9f, 3f, 0));
        Assert.Equal(40, ReturnRule.ShortOf(264f, 0f, 0f, 224));
    }

    [Theory]
    [InlineData(34.7f, 34)]
    [InlineData(15f, 18)]
    public void ANewBodyIsNearTheirAge(float theirs, int grown) => Assert.Equal(grown, ReturnRule.AgeToGrow(theirs, 18));
}
