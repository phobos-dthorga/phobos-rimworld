using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Track prediction as numbers (Radio 0.448.0; docs/development/computers-kit.md, "Track prediction").</summary>
public class TrackRuleTests
{
    static readonly Vec3 X = new(1, 0, 0), Y = new(0, 1, 0), Z = new(0, 0, 1);

    [Fact]
    public void Pace_is_tiles_a_day_and_nothing_without_time()
    {
        Assert.Equal(12, TrackRule.Pace(3, 6), 6);
        Assert.Equal(0, TrackRule.Pace(3, 0));
        Assert.True(TrackRule.StandsStill(TrackRule.Pace(0.05, 6)));
        Assert.False(TrackRule.StandsStill(12));
    }

    [Fact]
    public void The_margin_grows_with_the_gap_and_shrinks_with_more_sightings()
    {
        Assert.Equal(0.2, TrackRule.Margin(0, 2), 6);
        Assert.Equal(0.3, TrackRule.Margin(6, 2), 6);
        Assert.True(TrackRule.Margin(12, 2) > TrackRule.Margin(6, 2));
        Assert.Equal(0.3 / Math.Sqrt(4), TrackRule.Margin(6, 5), 6);
        Assert.True(TrackRule.Margin(6, 5) < TrackRule.Margin(6, 2));
    }

    [Fact]
    public void It_goes_on_along_its_great_circle()
    {
        Vec3 next = TrackRule.Beyond(X, Y, Math.PI / 2);
        Assert.Equal(-1, next.X, 6);
        Assert.Equal(0, next.Y, 6);
        Assert.Equal(Y, TrackRule.Beyond(Y, Y, 1));
    }

    [Fact]
    public void A_place_ahead_within_the_margin_is_headed_for_and_one_behind_or_aside_is_not()
    {
        Assert.True(TrackRule.HeadsFor(X, Y, new Vec3(-1, 0, 0), 0.2, 0.01, out double ahead));
        Assert.Equal(Math.PI / 2, ahead, 6);
        Assert.False(TrackRule.HeadsFor(X, Y, X, 0.2, 0.01, out _));
        // Well off the line: a quarter turn ahead, but nearly a quarter turn aside.
        Assert.False(TrackRule.HeadsFor(X, Y, new Vec3(-1, 0, 1), 0.2, 0.01, out _));
        Assert.False(TrackRule.HeadsFor(X, X, Y, 0.2, 0.01, out _));
        Assert.False(TrackRule.HeadsFor(X, Y, Z, 0.2, 0.01, out _));
    }

    [Fact]
    public void The_patch_widens_with_time_and_fades_until_it_is_over()
    {
        Assert.Equal(TrackRule.LeastWidthTiles, TrackRule.Width(0.2, 0), 6);
        Assert.Equal(4, TrackRule.Width(0.2, 10), 6);
        Assert.Equal(1, TrackRule.Strength(0, 24), 6);
        Assert.Equal(0.25, TrackRule.Strength(24, 24), 6);
        Assert.False(TrackRule.Over(24, 24));
        Assert.True(TrackRule.Over(30, 24));
        Assert.True(TrackRule.Over(49, double.PositiveInfinity));
        Assert.Equal(double.PositiveInfinity, TrackRule.HoursTo(10, 0));
        Assert.Equal(20, TrackRule.HoursTo(10, 12), 6);
        Assert.Equal(5, TrackRule.Gone(12, 10), 6);
    }
}
