using System;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Flights and exchanges of other factions (Radio 0.213.0).</summary>
public class SkyTrafficRuleTests
{
    [Fact]
    public void None_means_none()
    {
        Assert.Equal(0, SkyTrafficRule.Regulars(SkyTraffic.None));
        Assert.Equal(0.0, SkyTrafficRule.SinglesADay(SkyTraffic.None));
    }

    [Fact]
    public void More_is_more()
    {
        foreach ((SkyTraffic less, SkyTraffic more) in new[] { (SkyTraffic.None, SkyTraffic.Few), (SkyTraffic.Few, SkyTraffic.Some), (SkyTraffic.Some, SkyTraffic.Many) })
        {
            Assert.True(SkyTrafficRule.Regulars(less) < SkyTrafficRule.Regulars(more));
            Assert.True(SkyTrafficRule.SinglesADay(less) < SkyTrafficRule.SinglesADay(more));
        }
    }

    [Fact]
    public void A_flight_is_somewhere_between_its_two_ends()
    {
        Assert.Equal(0.0, SkyTrafficRule.Share(50, 100, 200));
        Assert.Equal(0.25, SkyTrafficRule.Share(125, 100, 200));
        Assert.Equal(1.0, SkyTrafficRule.Share(900, 100, 200));
        Assert.Equal(1.0, SkyTrafficRule.Share(100, 100, 100));
    }

    [Theory]
    [InlineData(SkyPath.Level, 0.0, 0.0)]
    [InlineData(SkyPath.Level, 0.05, 2000.0)]
    [InlineData(SkyPath.Level, 0.5, 4000.0)]
    [InlineData(SkyPath.Level, 1.0, 0.0)]
    [InlineData(SkyPath.Arc, 0.5, 4000.0)]
    [InlineData(SkyPath.Arc, 1.0, 0.0)]
    [InlineData(SkyPath.Rise, 0.5, 2000.0)]
    [InlineData(SkyPath.Rise, 1.0, 4000.0)]
    public void Its_height_goes_with_its_way(SkyPath path, double share, double metres) => Assert.Equal(metres, SkyTrafficRule.Metres(4000.0, share, path), 3);

    [Fact]
    public void A_short_way_still_takes_long_enough_to_be_seen()
    {
        Assert.Equal(600, SkyTrafficRule.Ticks(2.0, 25.0, 600));
        Assert.Equal(1000, SkyTrafficRule.Ticks(40.0, 25.0, 600));
    }

    [Fact]
    public void A_regular_flight_keeps_its_hour()
    {
        Assert.Equal(60000 * 2, SkyTrafficRule.Next(0, 2, 0.5, 60000, 2500));
        Assert.InRange(SkyTrafficRule.Next(0, 1, 1.0, 60000, 2500), 60001, 60000 + 625);
        Assert.Equal(60000, SkyTrafficRule.Next(0, 0, 0.5, 60000, 2500));
    }

    [Fact]
    public void Who_is_ahead_stops_more_and_who_has_no_missiles_stops_none()
    {
        Assert.Equal(0.0, SkyExchangeRule.StopChance(3, 4));
        Assert.Equal(0.45, SkyExchangeRule.StopChance(4, 4), 6);
        Assert.True(SkyExchangeRule.StopChance(6, 4) > SkyExchangeRule.StopChance(5, 4));
        Assert.InRange(SkyExchangeRule.StopChance(4, 9), 0.1, 0.1);
    }

    [Fact]
    public void The_two_sides_never_agree_while_anything_was_sent()
    {
        for (int sent = 1; sent <= 4; sent++)
            for (int hits = 0; hits <= sent; hits++)
            {
                int boast = SkyExchangeRule.AttackerSays(sent, hits), denial = SkyExchangeRule.DefenderSays(hits);
                Assert.InRange(boast, hits, sent);
                Assert.InRange(denial, 0, hits);
                Assert.True(boast > denial);
            }
    }
}
