using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Power lines across the world map (Framework 0.450.0): what is lost, who gets what on a network, towns' contracts, and the way a line takes.</summary>
public class PowerLineRuleTests
{
    const double Volts = 12700, Steel = 11;

    static readonly double Tile = PowerLineRule.TileOhms(Steel);

    [Fact]
    public void Little_power_goes_far_and_much_does_not()
    {
        // Ten tiles of steel wire, 300 km: 3,300 ohms.
        Assert.Equal(3300, 10 * Tile, 6);
        Assert.InRange(1 - PowerLineRule.Arrives(500, 10 * Tile, Volts) / 500, 0.009, 0.011);
        Assert.InRange(1 - PowerLineRule.Arrives(3600, 10 * Tile, Volts) / 3600, 0.06, 0.08);
        Assert.InRange(1 - PowerLineRule.Arrives(20000, 10 * Tile, Volts) / 20000, 0.27, 0.31);
    }

    [Fact]
    public void Sending_and_arriving_are_one_sum_read_both_ways()
    {
        foreach (double watts in new[] { 100.0, 3600, 20000 })
            Assert.Equal(watts, PowerLineRule.Arrives(PowerLineRule.MustSend(watts, 3300, Volts), 3300, Volts), 3);
        // Two halves of a line lose what the whole does.
        Assert.Equal(PowerLineRule.Arrives(5000, 2000, Volts), PowerLineRule.Arrives(PowerLineRule.Arrives(5000, 1000, Volts), 1000, Volts), 6);
        Assert.Equal(double.PositiveInfinity, PowerLineRule.MustSend(60000, 3300, Volts));
        Assert.Equal(0, PowerLineRule.Arrives(-5, 3300, Volts));
    }

    static List<FlowSpan> Chain(int tiles, double ohms) => Enumerable.Range(0, tiles).Select(i => new FlowSpan { A = i, B = i + 1, Ohms = ohms }).ToList();

    [Fact]
    public void One_line_gives_its_user_what_it_wants_and_the_feeder_pays_the_loss()
    {
        List<FlowSpan> line = Chain(10, Tile);
        var feeder = new FlowFeeder { Node = 0, Most = 10000 };
        var user = new FlowUser { Node = 10, Wants = 3600 };
        PowerFlowRule.Solve(line, new[] { feeder }, new[] { user }, Volts);
        Assert.Equal(3600, user.Gets, 1);
        Assert.Equal(PowerLineRule.MustSend(3600, 10 * Tile, Volts), feeder.Sent, 1);
        Assert.Equal(feeder.Sent - user.Gets, line.Sum(span => span.Lost), 3);
        Assert.True(line[0].Flow > line[9].Flow);
    }

    [Fact]
    public void A_feeder_at_its_limit_shares_by_rank()
    {
        var feeder = new FlowFeeder { Node = 1, Most = 3000 };
        var town = new FlowUser { Node = 0, Wants = 2000, Rank = 0 };
        var home = new FlowUser { Node = 2, Wants = 5000, Rank = 2 };
        PowerFlowRule.Solve(Chain(2, Tile), new[] { feeder }, new[] { home, town }, Volts);
        Assert.Equal(2000, town.Gets, 1);
        Assert.InRange(home.Gets, 900, 1000);
        Assert.InRange(feeder.Sent, 2990, 3000.01);
    }

    [Fact]
    public void Users_of_one_rank_go_short_together()
    {
        var feeder = new FlowFeeder { Node = 1, Most = 2000 };
        var left = new FlowUser { Node = 0, Wants = 2000 };
        var right = new FlowUser { Node = 2, Wants = 2000 };
        PowerFlowRule.Solve(Chain(2, Tile), new[] { feeder }, new[] { left, right }, Volts);
        Assert.Equal(left.Gets, right.Gets, 1);
        Assert.InRange(left.Gets + right.Gets, 1950, 2000);
    }

    [Fact]
    public void A_far_user_that_asks_too_much_of_the_wire_does_not_starve_a_near_one()
    {
        var feeder = new FlowFeeder { Node = 0, Most = 1000000 };
        var near = new FlowUser { Node = 1, Wants = 2000 };
        var far = new FlowUser { Node = 40, Wants = 50000 };
        PowerFlowRule.Solve(Chain(40, Tile), new[] { feeder }, new[] { far, near }, Volts);
        Assert.Equal(2000, near.Gets, 1);
        Assert.Equal(PowerLineRule.Carries(40 * Tile, Volts), far.Gets, 1);
        Assert.InRange(far.Gets, 6000, 6200);
    }

    [Fact]
    public void The_nearer_feeder_is_asked_first_and_the_other_gives_the_rest()
    {
        var near = new FlowFeeder { Node = 0, Most = 1000 };
        var far = new FlowFeeder { Node = 5, Most = 5000 };
        var user = new FlowUser { Node = 1, Wants = 3000 };
        PowerFlowRule.Solve(Chain(5, Tile), new[] { far, near }, new[] { user }, Volts);
        Assert.Equal(3000, user.Gets, 1);
        Assert.InRange(near.Sent, 990, 1000.01);
        Assert.InRange(far.Sent, 2000, 2200);
    }

    [Fact]
    public void Nobody_gets_anything_where_no_wire_goes()
    {
        var feeder = new FlowFeeder { Node = 0, Most = 1000 };
        var user = new FlowUser { Node = 9, Wants = 500 };
        PowerFlowRule.Solve(Chain(2, Tile), new[] { feeder }, new[] { user }, Volts);
        Assert.False(user.Reached);
        Assert.Equal(0, user.Gets);
        Assert.Equal(0, feeder.Sent);
        PowerFlowRule.Solve(Chain(2, Tile), Array.Empty<FlowFeeder>(), new[] { user }, Volts);
        Assert.False(user.Reached);
    }

    [Fact]
    public void A_ring_feeds_by_its_shorter_side_only()
    {
        // Four places in a ring; the user is one stretch away on one side and three on the other.
        var ring = new List<FlowSpan> { new() { A = 0, B = 1, Ohms = Tile }, new() { A = 1, B = 2, Ohms = Tile }, new() { A = 2, B = 3, Ohms = Tile }, new() { A = 3, B = 0, Ohms = Tile } };
        var feeder = new FlowFeeder { Node = 0, Most = 5000 };
        var user = new FlowUser { Node = 3, Wants = 1000 };
        PowerFlowRule.Solve(ring, new[] { feeder }, new[] { user }, Volts);
        Assert.Equal(0, ring[0].Flow);
        Assert.True(ring[3].Flow > 1000);
    }

    [Fact]
    public void Age_rain_and_trees_bring_a_stretch_down_sooner()
    {
        double fresh = PowerLineRule.FallChance(0.0004, 0, 1000, false);
        Assert.Equal(0.0004, fresh, 9);
        Assert.True(PowerLineRule.FallChance(0.0004, 2, 1000, false) > fresh);
        Assert.True(PowerLineRule.FallChance(0.0004, 0, 3000, false) > fresh);
        Assert.Equal(2 * fresh, PowerLineRule.FallChance(0.0004, 0, 1000, true), 9);
        Assert.Equal(0, PowerLineRule.FallChance(0, 5, 3000, true));
        Assert.InRange(PowerLineRule.FallChance(5, 5, 9000, true), 1, 1);
    }

    [Fact]
    public void A_town_wants_by_its_people_pays_by_the_day_and_minds_by_how_long_it_relied_on_it()
    {
        Assert.Equal(3000, PowerContractRule.Wants(150, 20, 1000, 20000));
        Assert.Equal(1000, PowerContractRule.Wants(3, 20, 1000, 20000));
        Assert.Equal(20000, PowerContractRule.Wants(90000, 20, 1000, 20000));
        Assert.Equal(24, PowerContractRule.Pay(3000, 1, 8), 6);
        Assert.False(PowerContractRule.Dark(1500, 3000));
        Assert.True(PowerContractRule.Dark(1499, 3000));
        Assert.Equal(6, PowerContractRule.Anger(0, 6, 10, 20));
        Assert.Equal(9, PowerContractRule.Anger(35, 6, 10, 20));
        Assert.Equal(20, PowerContractRule.Anger(900, 6, 10, 20));
    }

    static IEnumerable<int> Beside(int place)
    {
        int x = place % 10, y = place / 10;
        if (x > 0) yield return place - 1;
        if (x < 9) yield return place + 1;
        if (y > 0) yield return place - 10;
        if (y < 9) yield return place + 10;
    }

    [Fact]
    public void A_route_goes_straight_round_what_is_shut_and_by_the_cheaper_ground()
    {
        static double Guess(int at, int to) => Math.Abs(at % 10 - to % 10) + Math.Abs(at / 10 - to / 10);
        Assert.Equal(10, TileRouteRule.Find(0, 9, Beside, _ => 1, at => Guess(at, 9))!.Count);
        // A wall down the fifth column, open at the bottom only.
        List<int> round = TileRouteRule.Find(0, 9, Beside, at => at % 10 == 5 && at / 10 < 9 ? double.PositiveInfinity : 1, at => Guess(at, 9))!;
        Assert.Contains(95, round);
        Assert.Equal(0, round[0]);
        Assert.Equal(9, round[round.Count - 1]);
        Assert.Null(TileRouteRule.Find(0, 9, Beside, at => at % 10 == 5 ? double.PositiveInfinity : 1, at => Guess(at, 9)));
        // Dear ground on the first row: it steps down and back.
        Assert.DoesNotContain(4, TileRouteRule.Find(0, 9, Beside, at => at is > 1 and < 8 ? 5 : 1, at => Guess(at, 9))!);
        Assert.Equal(new[] { 7 }, TileRouteRule.Find(7, 7, Beside, _ => 1, _ => 0)!);
    }
}
