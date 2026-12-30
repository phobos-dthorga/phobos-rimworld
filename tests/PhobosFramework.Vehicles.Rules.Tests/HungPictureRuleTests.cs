using System.Linq;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Where the pictures of what hangs on an aircraft sit (Framework 0.1003.0).</summary>
public class HungPictureRuleTests
{
    [Fact]
    public void OneHangsRightAtItsStation() =>
        Assert.Equal(new[] { (4.2f, -0.7f) }, HungPictureRule.Places(4.2f, -0.7f, 1, 1f));

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void MoreHangSideBySideEvenlyAboutIt(int count)
    {
        var places = HungPictureRule.Places(-2.8f, 0.5f, count, 0.7f);
        Assert.Equal(count, places.Count);
        Assert.Equal(-2.8f, places.Average(p => p.Right), 4);
        Assert.All(places, p => Assert.Equal(0.5f, p.Front));
        // They touch and never lie over one another.
        for (int i = 1; i < count; i++) Assert.Equal(0.7f, places[i].Right - places[i - 1].Right, 4);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    [InlineData(28, HungPictureRule.MostSideBySide)]
    public void AnEmptyStationShowsNothingAndAFullRackItsWidth(int count, int shown) =>
        Assert.Equal(shown, HungPictureRule.Places(1f, 0f, count, 0.7f).Count);

    [Fact]
    public void WhatLiesInABayIsUnderTheAircraft()
    {
        Assert.False(HungPictureRule.Seen(outside: false, count: 1));
        Assert.False(HungPictureRule.Seen(outside: true, count: 0));
        Assert.True(HungPictureRule.Seen(outside: true, count: 1));
    }
}
