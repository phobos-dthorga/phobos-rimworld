using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Heat as a ledger (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM104 to HM107, HM117 and HM118): who is served, from where, and that the sum is whole.</summary>
public class HeatLedgerRuleTests
{
    const double High = 250, Low = 130, Warm = 60;

    /// <summary>A map's mains, made up as a test needs them.</summary>
    sealed class Mains
    {
        public readonly List<HeatNet> Nets = new();
        public readonly List<HeatGiver> Givers = new();
        public readonly List<HeatTaker> Takers = new();
        public readonly List<HeatStep> Steps = new();

        public int Net(double celsius, double loses = 0)
        {
            Nets.Add(new HeatNet { Kelvin = PlantSpec.Kelvin(celsius), Loses = loses });
            return Nets.Count - 1;
        }

        public HeatGiver Waste(int net, double offers) => Giver(net, offers, burns: false);
        public HeatGiver Fire(int net, double offers) => Giver(net, offers, burns: true);

        HeatGiver Giver(int net, double offers, bool burns)
        {
            Givers.Add(new HeatGiver { Net = net, Offers = offers, Burns = burns });
            return Givers[^1];
        }

        public HeatTaker Taker(int net, double asks, int rank = HeatTaker.UsualRank)
        {
            Takers.Add(new HeatTaker { Net = net, Asks = asks, Rank = rank });
            return Takers[^1];
        }

        public HeatStep Valve(int from, int to)
        {
            Steps.Add(new HeatStep { From = from, To = to });
            return Steps[^1];
        }

        public void Settle() => HeatLedgerRule.Settle(Nets, Givers, Takers, Steps);
    }

    [Fact]
    public void A_mains_own_givers_serve_it_before_anything_goes_down_a_valve()
    {
        var mains = new Mains();
        int high = mains.Net(High), low = mains.Net(Low);
        HeatGiver above = mains.Waste(high, 10), own = mains.Waste(low, 5);
        HeatTaker first = mains.Taker(high, 8), second = mains.Taker(low, 5);
        HeatStep valve = mains.Valve(high, low);
        mains.Settle();
        Assert.Equal((8, 5), (above.Gave, own.Gave));
        Assert.Equal(0, valve.Passed);
        // Asking for more, the cooler main gets what the hotter has over, and no more than that.
        second.Asks = 9;
        mains.Settle();
        Assert.Equal(8, first.Got, 9);
        Assert.Equal(7, second.Got, 9);
        Assert.Equal(2, valve.Passed, 9);
        Assert.Equal((10, 5), (above.Gave, own.Gave));
    }

    /// <summary>Of the mains a heated line is wrapped with, one that has heat serves it, though a cooler one with none crosses it (HM111).</summary>
    [Fact]
    public void A_main_with_heat_serves_a_line_before_a_cooler_one_that_has_none()
    {
        var mains = new Mains();
        int dead = mains.Net(Low), high = mains.Net(High), low = mains.Net(Low);
        HeatGiver boiler = mains.Fire(high, 0);
        boiler.Able = true;
        int[] both = { dead, high, low };
        Assert.Equal(new[] { false, true, false }, HeatLedgerRule.Fed(mains.Nets, mains.Givers, mains.Steps));
        Assert.Equal(high, HeatLedgerRule.Best(both, mains.Nets, HeatLedgerRule.Fed(mains.Nets, mains.Givers, mains.Steps)));
        // A valve brings the cooler one heat, and it is the better use of it; with none anywhere, the coolest it is.
        mains.Valve(high, low);
        Assert.Equal(low, HeatLedgerRule.Best(both, mains.Nets, HeatLedgerRule.Fed(mains.Nets, mains.Givers, mains.Steps)));
        Assert.Equal(dead, HeatLedgerRule.Best(both, mains.Nets, new bool[3]));
    }

    /// <summary>A cooling tower (HM123): it gets what everybody else leaves, a machine's own waste before what would have warmed its room, and no fire ever burns for it.</summary>
    [Fact]
    public void A_taker_of_spare_heat_comes_last_and_never_wakes_a_fire()
    {
        var mains = new Mains();
        int low = mains.Net(Low), warm = mains.Net(Warm);
        HeatGiver turbine = mains.Waste(warm, 50), losses = mains.Waste(warm, 10), boiler = mains.Fire(low, 100);
        losses.Loose = true;
        boiler.Able = true;
        mains.Valve(low, warm);
        HeatTaker rooms = mains.Taker(warm, 20, HeatTaker.LastRank), tower = mains.Taker(warm, 35, HeatTaker.FirstRank);
        tower.Spare = true;
        mains.Settle();
        Assert.Equal(20, rooms.Got, 9);
        Assert.Equal(35, tower.Got, 9);
        Assert.Equal((0, false), (boiler.Gave, boiler.Wanted));
        Assert.Equal(55, turbine.Gave + losses.Gave, 9);
        Assert.Equal(55, mains.Nets[warm].Asked, 9);
        // Wanting more than there is, it still leaves the fire alone; the rooms, wanting more, do not.
        tower.Asks = 500;
        mains.Settle();
        Assert.Equal((20, 40), (Math.Round(rooms.Got, 9), Math.Round(tower.Got, 9)));
        Assert.Equal((0, false), (boiler.Gave, boiler.Wanted));
        rooms.Asks = 90;
        mains.Settle();
        Assert.Equal((90, 0), (Math.Round(rooms.Got, 9), Math.Round(tower.Got, 9)));
        Assert.True(boiler is { Gave: > 29.99, Wanted: true });
    }

    [Fact]
    public void Heat_goes_only_down()
    {
        var mains = new Mains();
        int high = mains.Net(High), low = mains.Net(Low), other = mains.Net(Low);
        HeatGiver giver = mains.Waste(low, 10);
        HeatTaker up = mains.Taker(high, 4), beside = mains.Taker(other, 4);
        // A way up, and one between two mains equally hot.
        mains.Valve(low, high);
        mains.Valve(low, other);
        mains.Settle();
        Assert.Equal((0, 0, 0), (up.Got, beside.Got, giver.Gave));
        Assert.All(mains.Steps, step => Assert.Equal(0, step.Passed));
    }

    [Fact]
    public void Two_valves_in_a_row_carry_heat_down_and_each_pipe_on_the_way_loses_its_own()
    {
        var mains = new Mains();
        // The coolest is named first, so nothing leans on the order they come in.
        int warm = mains.Net(Warm, loses: 0.2), high = mains.Net(High, loses: 1), low = mains.Net(Low, loses: 0.5);
        HeatGiver giver = mains.Waste(high, 20);
        HeatTaker taker = mains.Taker(warm, 4);
        HeatStep lower = mains.Valve(low, warm), upper = mains.Valve(high, low);
        mains.Settle();
        Assert.Equal(4, taker.Got, 9);
        Assert.Equal(4 + 0.2 + 0.5 + 1, giver.Gave, 9);
        Assert.Equal(4.7, upper.Passed, 9);
        Assert.Equal(4.2, lower.Passed, 9);
        Assert.Equal(new[] { 0.2, 1, 0.5 }, mains.Nets.Select(net => net.Lost));
        Assert.Equal(5.7, mains.Nets[high].Given, 9);
        // One valve of the two taken away, nothing arrives and nothing is spent.
        mains.Steps.Remove(lower);
        mains.Settle();
        Assert.Equal((0, 0), (taker.Got, giver.Gave));
    }

    [Fact]
    public void The_nearest_hotter_main_serves_first()
    {
        var mains = new Mains();
        int high = mains.Net(High), low = mains.Net(Low), warm = mains.Net(Warm);
        HeatGiver far = mains.Waste(high, 10), near = mains.Waste(low, 3);
        HeatTaker taker = mains.Taker(warm, 3);
        HeatStep past = mains.Valve(high, warm), down = mains.Valve(low, warm);
        mains.Settle();
        Assert.Equal((3, 0), (near.Gave, far.Gave));
        taker.Asks = 5;
        mains.Settle();
        Assert.Equal(3, near.Gave, 9);
        Assert.Equal(2, far.Gave, 9);
        Assert.Equal((3, 2), (down.Passed, past.Passed));
    }

    [Fact]
    public void The_first_ranks_are_served_first_and_one_rank_shares_alike()
    {
        var mains = new Mains();
        int net = mains.Net(Low);
        HeatTaker last = mains.Taker(net, 5, HeatTaker.LastRank), big = mains.Taker(net, 6), small = mains.Taker(net, 2), first = mains.Taker(net, 3, HeatTaker.FirstRank);
        HeatGiver giver = mains.Waste(net, 7);
        mains.Settle();
        Assert.Equal(3, first.Got, 9);
        // Four are left for the eight the usual rank asks: half to each.
        Assert.Equal(3, big.Got, 9);
        Assert.Equal(1, small.Got, 9);
        Assert.Equal(0, last.Got, 9);
        giver.Offers = 13;
        mains.Settle();
        Assert.Equal(new[] { 3.0, 6, 2, 2 }, new[] { first.Got, big.Got, small.Got, last.Got }.Select(got => Math.Round(got, 9)));
    }

    [Fact]
    public void Two_sources_one_after_the_other_still_share_alike_and_keep_the_ranks()
    {
        var mains = new Mains();
        int high = mains.Net(High), low = mains.Net(Low);
        mains.Waste(low, 2);
        mains.Waste(high, 3);
        mains.Fire(low, 1);
        HeatTaker last = mains.Taker(low, 5, HeatTaker.LastRank), big = mains.Taker(low, 8), small = mains.Taker(low, 4);
        mains.Valve(high, low);
        mains.Settle();
        Assert.Equal(4, big.Got, 9);
        Assert.Equal(2, small.Got, 9);
        Assert.Equal(0, last.Got, 9);
    }

    [Fact]
    public void The_pipes_loss_comes_first_and_only_while_something_is_asked()
    {
        var mains = new Mains();
        int net = mains.Net(Low, loses: 1.5);
        HeatGiver giver = mains.Waste(net, 4);
        HeatTaker taker = mains.Taker(net, 10);
        mains.Settle();
        Assert.Equal(2.5, taker.Got, 9);
        Assert.Equal((1.5, 4), (mains.Nets[net].Lost, giver.Gave));
        // Less than the pipes lose: all of it goes that way and nothing arrives.
        giver.Offers = 1;
        mains.Settle();
        Assert.Equal((0, 1, 1), (taker.Got, mains.Nets[net].Lost, giver.Gave));
        // Asked for nothing, a main stands cold: no loss.
        taker.Asks = 0;
        mains.Settle();
        Assert.Equal((0, 0, 0), (taker.Got, mains.Nets[net].Lost, giver.Gave));
    }

    [Fact]
    public void Nothing_is_given_or_lost_with_no_takers()
    {
        var mains = new Mains();
        int high = mains.Net(High, loses: 2), low = mains.Net(Low, loses: 1);
        HeatGiver waste = mains.Waste(high, 10), fire = mains.Fire(high, 10);
        mains.Valve(high, low);
        mains.Settle();
        Assert.Equal((0, 0), (waste.Gave, fire.Gave));
        Assert.False(fire.Wanted);
        Assert.All(mains.Nets, net => Assert.Equal((0, 0, 0, 0), (net.Lost, net.Asked, net.Granted, net.Given)));
        Assert.Equal(20, mains.Nets[high].Offered);
        // With nothing on the map at all, there is nothing to settle.
        new Mains().Settle();
    }

    [Fact]
    public void Waste_heat_is_used_before_any_fire_even_when_it_comes_from_further()
    {
        var mains = new Mains();
        int high = mains.Net(High), low = mains.Net(Low);
        HeatGiver waste = mains.Waste(high, 10), fire = mains.Fire(low, 10);
        HeatTaker taker = mains.Taker(low, 8);
        mains.Valve(high, low);
        mains.Settle();
        Assert.Equal((8, 0), (waste.Gave, fire.Gave));
        Assert.False(fire.Wanted);
        taker.Asks = 13;
        mains.Settle();
        Assert.Equal(10, waste.Gave, 9);
        Assert.Equal(3, fire.Gave, 9);
        Assert.True(fire.Wanted);
    }

    [Fact]
    public void A_fire_is_wanted_while_waste_leaves_takers_short_though_it_is_still_too_cold_to_give()
    {
        var mains = new Mains();
        int high = mains.Net(High), low = mains.Net(Low), warm = mains.Net(Warm), apart = mains.Net(High);
        HeatGiver waste = mains.Waste(low, 2), above = mains.Fire(high, 0), below = mains.Fire(warm, 0), elsewhere = mains.Fire(apart, 0);
        HeatTaker taker = mains.Taker(low, 5);
        mains.Valve(high, low);
        mains.Valve(low, warm);
        mains.Settle();
        Assert.Equal(2, taker.Got, 9);
        Assert.True(above.Wanted, "a fire on the main above it is wanted");
        Assert.False(below.Wanted, "a fire on a cooler main could never serve it");
        Assert.False(elsewhere.Wanted, "nor one on a main it is not joined to");
        Assert.False(waste.Wanted, "waste heat has no fire to light");
        // Once waste serves it, the fire may rest.
        waste.Offers = 5;
        mains.Settle();
        Assert.False(above.Wanted);
    }

    [Fact]
    public void Givers_of_one_main_give_by_what_they_offer()
    {
        var mains = new Mains();
        int net = mains.Net(Low);
        HeatGiver big = mains.Waste(net, 9), small = mains.Waste(net, 3), wrong = mains.Waste(net, -5);
        HeatTaker taker = mains.Taker(net, 4), none = mains.Taker(net, -2);
        mains.Settle();
        Assert.Equal(3, big.Gave, 9);
        Assert.Equal(1, small.Gave, 9);
        Assert.Equal((0, 0), (wrong.Gave, none.Got));
        Assert.Equal(4, taker.Got, 9);
    }

    [Fact]
    public void A_look_settled_twice_comes_out_the_same()
    {
        var mains = new Mains();
        int high = mains.Net(High, loses: 1), low = mains.Net(Low, loses: 0.5);
        mains.Waste(high, 6);
        mains.Fire(low, 2);
        mains.Taker(low, 9);
        mains.Valve(high, low);
        mains.Settle();
        double[] once = Figures(mains);
        mains.Settle();
        Assert.Equal(once, Figures(mains));
    }

    static double[] Figures(Mains mains) => mains.Givers.Select(giver => giver.Gave).Concat(mains.Takers.Select(taker => taker.Got)).Concat(mains.Steps.Select(step => step.Passed))
        .Concat(mains.Nets.SelectMany(net => new[] { net.Lost, net.Asked, net.Granted, net.Offered, net.Given })).ToArray();

    /// <summary>However many mains, valves, givers and takers there are, and however they are joined: the books balance, and nobody goes short beside heat that could reach them.</summary>
    [Fact]
    public void Whatever_the_works_the_sum_balances_and_nobody_gives_or_gets_too_much()
    {
        const double Close = 1e-6;
        var random = new Random(20261230);
        double[] grades = { High, Low, Warm };
        for (int round = 0; round < 3000; round++)
        {
            var mains = new Mains();
            int nets = random.Next(1, 7);
            for (int n = 0; n < nets; n++) mains.Net(grades[random.Next(3)], random.Next(3) == 0 ? 0 : 3 * random.NextDouble());
            for (int g = random.Next(7); g > 0; g--)
            {
                double offers = random.Next(5) == 0 ? 0 : 20 * random.NextDouble();
                if (random.Next(2) == 0) mains.Fire(random.Next(nets), offers);
                else mains.Waste(random.Next(nets), offers);
            }
            for (int t = random.Next(8); t > 0; t--) mains.Taker(random.Next(nets), random.Next(5) == 0 ? 0 : 12 * random.NextDouble(), random.Next(HeatTaker.LastRank, HeatTaker.FirstRank + 1));
            for (int s = random.Next(8); s > 0; s--) mains.Valve(random.Next(nets), random.Next(nets));
            mains.Settle();
            string who = "round " + round;

            Assert.True(Math.Abs(mains.Nets.Sum(net => net.Given) - mains.Nets.Sum(net => net.Granted + net.Lost)) < Close, who + ": what was given is not what was granted and lost");
            Assert.All(mains.Givers, giver => Assert.True(giver.Gave >= 0 && giver.Gave <= giver.Offers + Close, who + ": a giver gave over its offer"));
            Assert.All(mains.Takers, taker => Assert.True(taker.Got >= 0 && taker.Got <= taker.Asks + Close, who + ": a taker got over its asking"));
            Assert.All(mains.Steps, step => Assert.True(step.Passed >= 0 && (step.Passed == 0 || mains.Nets[step.From].Kelvin > mains.Nets[step.To].Kelvin), who + ": heat went up"));
            Assert.All(mains.Givers, giver => Assert.True(giver.Gave < Close || !giver.Burns || giver.Wanted, who + ": a fire gave that nobody wanted"));
            for (int n = 0; n < nets; n++)
            {
                HeatNet net = mains.Nets[n];
                List<HeatGiver> givers = mains.Givers.FindAll(giver => giver.Net == n);
                List<HeatTaker> takers = mains.Takers.FindAll(taker => taker.Net == n);
                Assert.Equal(givers.Sum(giver => giver.Gave), net.Given, Close);
                Assert.Equal(givers.Sum(giver => giver.Offers), net.Offered, Close);
                Assert.Equal(takers.Sum(taker => taker.Got), net.Granted, Close);
                Assert.Equal(takers.Sum(taker => taker.Asks), net.Asked, Close);
                Assert.True(net.Lost <= net.Loses + Close, who + ": a main lost more than its pipes lose");
                // What came into each main by its givers and its valves went out by its takers, its pipes and its valves.
                double into = net.Given + mains.Steps.Where(step => step.To == n).Sum(step => step.Passed), from = net.Granted + net.Lost + mains.Steps.Where(step => step.From == n).Sum(step => step.Passed);
                Assert.True(Math.Abs(into - from) < Close, who + ": main " + n + " took in " + into + " and gave out " + from);

                foreach (HeatTaker one in takers)
                {
                    foreach (HeatTaker other in takers)
                    {
                        if (one.Rank > other.Rank) Assert.True(one.Got > one.Asks - Close || other.Got < Close, who + ": a later rank was served while an earlier went short");
                        else if (one.Rank == other.Rank) Assert.Equal(one.Got * other.Asks, other.Got * one.Asks, Close * 100);
                    }
                }
                if (net.Granted > net.Asked - Close) continue;
                HashSet<int> reach = Above(mains, n);
                Assert.All(mains.Givers, giver => Assert.True(!reach.Contains(giver.Net) || giver.Gave > giver.Offers - Close, who + ": main " + n + " went short beside heat that could reach it"));
                Assert.All(mains.Givers, giver => Assert.True(!giver.Burns || !reach.Contains(giver.Net) || giver.Wanted, who + ": a fire that could serve was not wanted"));
            }
        }
    }

    /// <summary>A main and every hotter one that valves lead down to it from, found by looking again until nothing more is.</summary>
    static HashSet<int> Above(Mains mains, int net)
    {
        var found = new HashSet<int> { net };
        while (mains.Steps.Any(step => found.Contains(step.To) && mains.Nets[step.From].Kelvin > mains.Nets[step.To].Kelvin && found.Add(step.From)))
        {
        }
        return found;
    }
}

/// <summary>What a vessel can give to a grade of heat and take from it (works-heat.md, HM102, HM103, HM109, HM111 and HM120).</summary>
public class HeatMainRuleTests
{
    const double Capacity = 400_000, Conductance = 0.5, Look = 360;

    static double K(double celsius) => PlantSpec.Kelvin(celsius);

    static double Gives(double celsius, double grade, double set = double.NaN, double seconds = Look) =>
        HeatMainRule.Gives(Capacity, K(celsius), K(grade), double.IsNaN(set) ? 0 : K(set), Conductance, seconds);

    static double Takes(double celsius, double grade, double set = double.NaN, double seconds = Look) =>
        HeatMainRule.Takes(Capacity, K(celsius), K(grade), double.IsNaN(set) ? 0 : K(set), Conductance, seconds);

    [Fact]
    public void A_vessel_gives_only_above_the_approach_and_above_its_own_setting()
    {
        Assert.Equal(0, Gives(250, 250));
        Assert.Equal(0, Gives(270, 250));
        Assert.True(Gives(270.1, 250) > 0);
        Assert.Equal(0, Gives(290, 250, set: 290));
        Assert.True(Gives(290.1, 250, set: 290) > 0);
        // A setting under the approach changes nothing.
        Assert.Equal(Gives(280, 250), Gives(280, 250, set: 100));
    }

    [Fact]
    public void It_gives_by_the_difference_and_never_past_what_it_keeps_for_itself()
    {
        // For a second it is the plain product: 0.5 kW a kelvin over 50 kelvin.
        Assert.Equal(25_000, Gives(300, 250, seconds: 1), 25_000 * 1e-3);
        // For ever it is all the heat above the approach, or above the setting.
        Assert.Equal(Capacity * 30, Gives(300, 250, seconds: 1e9), 1e-3);
        Assert.Equal(Capacity * 10, Gives(300, 250, set: 290, seconds: 1e9), 1e-3);
        Assert.Equal(0, HeatMainRule.Gives(0, K(300), K(250), 0, Conductance, Look));
        Assert.Equal(0, HeatMainRule.Gives(Capacity, K(300), K(250), 0, 0, Look));
    }

    [Fact]
    public void A_vessel_takes_up_to_the_grade_or_to_its_setting_where_that_is_cooler()
    {
        Assert.Equal(0, Takes(130, 130));
        Assert.Equal(0, Takes(140, 130));
        Assert.True(Takes(129.9, 130) > 0);
        Assert.Equal(0, Takes(100, 130, set: 100));
        Assert.Equal(Capacity * 20, Takes(80, 130, set: 100, seconds: 1e9), 1e-3);
        // Set hotter than the grade, it gets no hotter than the grade.
        Assert.Equal(Capacity * 50, Takes(80, 130, set: 200, seconds: 1e9), 1e-3);
        Assert.Equal(25_000, Takes(80, 130, seconds: 1), 25_000 * 1e-3);
    }

    [Fact]
    public void One_long_look_and_many_short_ones_agree()
    {
        double gives = Gives(300, 250, set: 275, seconds: 3600), takes = Takes(20, 130, set: 100, seconds: 3600), gave = 0, took = 0, hot = K(300), cold = K(20);
        for (int i = 0; i < 100; i++)
        {
            double each = HeatMainRule.Gives(Capacity, hot, K(250), K(275), Conductance, 36);
            gave += each;
            hot -= each / Capacity;
            each = HeatMainRule.Takes(Capacity, cold, K(130), K(100), Conductance, 36);
            took += each;
            cold += each / Capacity;
        }
        Assert.Equal(gives, gave, 1e-2);
        Assert.Equal(takes, took, 1e-2);
    }

    [Fact]
    public void No_vessel_can_both_give_to_a_grade_and_take_from_it()
    {
        for (double celsius = 0; celsius <= 400; celsius += 5) Assert.True(Gives(celsius, 130) == 0 || Takes(celsius, 130) == 0, celsius + " C does both");
    }

    [Fact]
    public void A_main_holds_what_it_warms_at_its_setting_or_the_approach_under_the_grade()
    {
        Assert.Equal(K(110), HeatMainRule.Holds(K(130), K(150)));
        Assert.Equal(K(110), HeatMainRule.Holds(K(130), double.PositiveInfinity));
        Assert.Equal(K(150), HeatMainRule.Holds(K(250), K(150)));
        Assert.Equal(K(230), HeatMainRule.Holds(K(250), K(230)));
    }

    [Fact]
    public void A_radiator_gives_all_it_has_at_twenty_degrees_and_none_as_hot_as_its_water()
    {
        Assert.Equal(1, HeatMainRule.RadiatorShare(20, 60));
        Assert.Equal(1, HeatMainRule.RadiatorShare(-40, 60));
        Assert.Equal(0.5, HeatMainRule.RadiatorShare(40, 60), 9);
        Assert.Equal(0, HeatMainRule.RadiatorShare(60, 60));
        Assert.Equal(0, HeatMainRule.RadiatorShare(80, 60));
        // Water no warmer than the room it is judged by warms nothing.
        Assert.Equal(0, HeatMainRule.RadiatorShare(0, 20));
        Assert.Equal(0, HeatMainRule.RadiatorShare(0, 10));
    }

    [Fact]
    public void Waste_is_a_share_of_what_is_lost_less_what_heated_pipes_took()
    {
        Assert.Equal(1.5, HeatMainRule.Waste(K(360), K(130), 0.3, 5000, 0), 9);
        Assert.Equal(1, HeatMainRule.Waste(K(360), K(130), 0.3, 5000, 500), 9);
        Assert.Equal(0, HeatMainRule.Waste(K(360), K(130), 0.3, 5000, 2000));
        // From the approach on, not under it; and a plant that takes heat from its room has none to give.
        Assert.Equal(1.5, HeatMainRule.Waste(K(130) + HeatMainRule.Approach, K(130), 0.3, 5000, 0), 9);
        Assert.Equal(0, HeatMainRule.Waste(K(149.9), K(130), 0.3, 5000, 0));
        Assert.Equal(0, HeatMainRule.Waste(K(360), K(130), 0.3, -5000, 0));
        Assert.Equal(1.5, HeatMainRule.Waste(K(360), K(130), 0.3, 5000, -500), 9);
    }
}

/// <summary>
/// A plant on a heat main (works-heat.md, HM102, HM108, HM110, HM115 and HM117), on a made-up boiler: a wood fire under a drum, water that goes with the steam, a
/// lining that loses a little, and a blow-off that lets out what gets too hot. Every figure of it is made up for the test.
/// </summary>
public class HeatPlantTests
{
    const string Wood = "PhobosMatter_Wood", Water = "PhobosMatter_Water";
    const double Look = 0.1, Seconds = Look * 3600, High = 250, Air = 15, Set = 275, Rest = 290, Full = 320, BlowsOff = 330, WaterPerKwh = 0.1;

    static SubstanceFigures? Substance(string key) => ShippedPlants.Substances.GetValueOrDefault(key);
    static ReactionFigures? Reaction(string key) => ShippedPlants.Reactions.GetValueOrDefault(key);
    static double K(double celsius) => PlantSpec.Kelvin(celsius);

    static PlantSpec Boiler() => new()
    {
        substances = { "PhobosMatter_Nitrogen", "PhobosMatter_Oxygen", "PhobosMatter_CarbonDioxide", "PhobosMatter_Steam", Water, Wood },
        reactions = { "PhobosReaction_WoodBurning" },
        vessels =
        {
            new VesselSpec { key = "wood", store = true, room = 3000 }, new VesselSpec { key = "water", store = true, room = 5000 }, new VesselSpec { key = "drum", litres = 500, wallKj = 400 },
        },
        devices =
        {
            new DeviceSpec { key = "burner", kind = ProcessDeviceKind.Burner, from = "wood", to = "drum", rating = 40, reaction = "PhobosReaction_WoodBurning", watch = "drum", watchBelow = Full, follows = "steam", restBelow = Rest },
            new DeviceSpec { key = "steam", kind = ProcessDeviceKind.Main, from = "drum", rating = 0.5, setCelsius = Set, feed = "water", feedPerKwh = WaterPerKwh },
            new DeviceSpec { key = "lining", kind = ProcessDeviceKind.Wall, from = "drum", rating = 0.02 },
            new DeviceSpec { key = "blowoff", kind = ProcessDeviceKind.Wall, from = "drum", rating = 1, setCelsius = BlowsOff, outdoors = true },
        },
        readings = { new ReadingSpec { key = "steam", label = "steam", kind = PlantReadingKind.Kilowatts, device = "steam" } },
    };

    /// <summary>A pot warmed by a main, to 80 °C.</summary>
    static PlantSpec Pot() => new()
    {
        substances = { Water },
        vessels = { new VesselSpec { key = "pot", litres = 100, wallKj = 200, holds = { new SubstanceAmount { substance = Water, amount = 1000 } } } },
        devices =
        {
            new DeviceSpec { key = "jacket", kind = ProcessDeviceKind.Main, from = "pot", rating = 0.2, setCelsius = 80 }, new DeviceSpec { key = "side", kind = ProcessDeviceKind.Wall, from = "pot", rating = 0.01 },
        },
    };

    static PlantRun Make(PlantSpec spec)
    {
        PlantRun? run = PlantRun.Make(spec, Substance, Reaction, K(Air), out string error);
        Assert.Equal("", error);
        run!.Book.Turn(0, 0, 0);
        return run;
    }

    static void Fill(PlantRun run, string vessel, string substance, double moles)
    {
        run.VesselOf(vessel).Moles[run.SubstanceOf(substance)] = moles;
        run.Touch();
    }

    static PlantRun Fuelled(PlantSpec? spec = null)
    {
        PlantRun run = Make(spec ?? Boiler());
        Fill(run, "wood", Wood, 3000);
        Fill(run, "water", Water, 5000);
        run.Light();
        return run;
    }

    /// <summary>The plant works and then the ledger settles its main, look by look, as the game does; somebody asks for so many kilowatts. Returns how it stood at the last look.</summary>
    static PlantStanding Run(PlantRun run, double hours, double asks, bool power = true)
    {
        int main = run.Spec.Device("steam");
        var standing = new PlantStanding(PlantCause.None);
        for (int i = 0; i < Math.Round(hours / Look); i++)
        {
            run.Advance(Look, K(Air), power);
            standing = PlantStandingRule.Of(run, Look, power, false);
            var giver = new HeatGiver { Offers = run.HeatOffer(main, K(High), Seconds), Burns = run.Fired(main) };
            HeatLedgerRule.Settle(new[] { new HeatNet { Kelvin = K(High) } }, new[] { giver }, new[] { new HeatTaker { Asks = asks } }, Array.Empty<HeatStep>());
            run.SettleHeat(main, giver.Gave, giver.Wanted, Seconds);
        }
        return standing;
    }

    static double Drum(PlantRun run) => run.VesselOf("drum").Kelvin - PlantSpec.ZeroCelsius;
    static double Burns(PlantRun run) => PlantReading.BurnedKilowatts(run.Plant, run.DeviceOf("burner"));
    static double WaterHeld(PlantRun run) => run.Held(run.Spec.Vessel("water"));

    [Fact]
    public void The_made_up_boiler_and_pot_have_nothing_wrong_with_them()
    {
        Assert.Empty(PlantCheck.Problems(Boiler(), Substance, Reaction));
        Assert.Empty(PlantCheck.Problems(Pot(), Substance, Reaction));
    }

    [Fact]
    public void A_boiler_makes_heat_and_a_plant_that_makes_goods_or_has_no_fire_does_not()
    {
        PlantRun boiler = Fuelled(), pot = Make(Pot());
        Assert.Equal(boiler.Spec.Device("steam"), boiler.HeatProduct);
        Assert.True(boiler.Fired(boiler.HeatProduct));
        Assert.False(boiler.Fired(boiler.Spec.Device("burner")));
        Assert.Empty(boiler.Products);
        Assert.Contains(boiler.Spec.Vessel("water"), boiler.Feeds);
        Assert.Contains(boiler.Spec.Vessel("wood"), boiler.Feeds);
        Assert.Equal(-1, pot.HeatProduct);
        PlantSpec works = Boiler();
        works.vessels.Add(new VesselSpec { key = "tank", store = true, room = 100 });
        works.devices.Add(new DeviceSpec { key = "pump", kind = ProcessDeviceKind.Mover, from = "water", to = "tank", rating = 1, only = { Water } });
        PlantRun both = Make(works);
        Assert.Equal(-1, both.HeatProduct);
        Assert.True(both.Fired(both.Spec.Device("steam")));
    }

    [Fact]
    public void What_it_offers_is_no_more_than_the_water_that_goes_with_it()
    {
        PlantRun run = Fuelled();
        int main = run.Spec.Device("steam");
        Assert.Equal(0, run.HeatOffer(main, K(High), Seconds));
        run.VesselOf("drum").Kelvin = K(310);
        double plenty = run.HeatOffer(main, K(High), Seconds);
        Assert.InRange(plenty, 20, 30);
        // A fifth of a kilogram goes with two kilowatt-hours: twenty kilowatts over a tenth of an hour.
        Fill(run, "water", Water, run.Plant.Substances[run.SubstanceOf(Water)].MolesIn(0.2));
        Assert.Equal(20, run.HeatOffer(main, K(High), Seconds), 9);
        Fill(run, "water", Water, 0);
        Assert.Equal(0, run.HeatOffer(main, K(High), Seconds));
        Assert.Equal(0, run.HeatOffer(main, K(High), 0));
        Assert.Equal(0, run.HeatAsk(main, K(High), Seconds));
    }

    [Fact]
    public void Its_feed_pump_needs_electricity_and_a_main_with_no_pump_does_not()
    {
        PlantRun run = Fuelled();
        Assert.Equal(PlantCause.Working, Run(run, 4, asks: 10).Cause);
        Assert.Equal(PlantCause.NoPower, Run(run, 0.2, asks: 10, power: false).Cause);
        Assert.Equal(0, run.HeatOffer(run.Spec.Device("steam"), K(High), Seconds));
        Assert.True(PlantRun.NeedsPower(run.Spec.devices[run.Spec.Device("steam")]));
        Assert.False(PlantRun.NeedsPower(Pot().devices[0]));
    }

    [Fact]
    public void What_is_settled_takes_heat_and_water_and_is_written_in_the_book()
    {
        PlantRun run = Fuelled();
        int main = run.Spec.Device("steam");
        run.VesselOf("drum").Kelvin = K(310);
        double heat = run.VesselOf("drum").HeatContent(), water = WaterHeld(run);
        run.SettleHeat(main, 18, true, Seconds);
        Assert.Equal(18 * Seconds * 1000, heat - run.VesselOf("drum").HeatContent(), 1);
        Assert.Equal(18 * Seconds * 1000, run.Plant.MainJoules, 1);
        Assert.Equal(1.8 * WaterPerKwh, water - WaterHeld(run), 9);
        BookPage page = run.Book.Pages[^1];
        Assert.Equal(1.8, page.ToMains, 9);
        Assert.Equal(1.8 * WaterPerKwh, page.Out[Water], 9);
        Assert.Equal((0, 0), (page.FromMains, page.Lost));
        PlantStream stream = Assert.Single(run.Book.Streams);
        Assert.Equal((false, StreamRoute.Used, "water"), (stream.In, stream.Route, stream.Vessel));
        Assert.Equal(18, PlantReading.Read(run, run.Spec.readings[0]), 9);
        // A save's lines bring it back.
        List<string> lines = run.Book.Write();
        var back = new PlantBook();
        back.Read(lines);
        Assert.Equal(1.8, back.Pages[^1].ToMains, 6);
        Assert.Equal(lines, back.Write());
        // The next look says what was given since the last, once.
        run.Advance(Look, K(Air), true);
        Assert.Equal(1.8, run.HeatGiven, 9);
        run.Advance(Look, K(Air), true);
        Assert.Equal(0, run.HeatGiven);
    }

    [Fact]
    public void Heat_that_goes_to_a_main_is_counted_so_no_energy_is_made_or_lost()
    {
        PlantRun run = Fuelled();
        double before = run.Plant.Energy(), water = WaterHeld(run);
        Run(run, 24, asks: 12);
        Assert.True(run.Plant.MainJoules > 12 * 20 * 3.6e6, "it gave less than twenty hours of twelve kilowatts");
        Assert.Equal(run.Plant.MainJoules / 3.6e6, run.Book.Pages[^1].ToMains, 1e-6);
        // The water that went with the steam left the plant as goods carried out do, with the heat it was made with.
        int at = run.SubstanceOf(Water);
        double gone = run.Plant.Substances[at].MolesIn(water - WaterHeld(run)) * run.Plant.Substances[at].Enthalpy(K(Air));
        Assert.Equal(before, run.Plant.Energy() + gone, run.Plant.MainJoules * 1e-4);

        PlantSpec dry = Boiler();
        dry.devices[1].feed = "";
        PlantRun closed = Fuelled(dry);
        before = closed.Plant.Energy();
        Run(closed, 24, asks: 12);
        Assert.Equal(before, closed.Plant.Energy(), closed.Plant.MainJoules * 1e-4);
    }

    [Fact]
    public void A_pot_on_a_main_warms_to_its_setting_and_asks_for_no_more()
    {
        PlantRun run = Make(Pot());
        double before = run.Plant.Energy();
        int main = run.Spec.Device("jacket");
        double first = run.HeatAsk(main, K(130), Seconds);
        Assert.True(first > 10, "a cold pot asks for " + first + " kW");
        Assert.Equal(0, run.HeatOffer(main, K(130), Seconds));
        for (int i = 0; i < 240; i++)
        {
            run.Advance(Look, K(Air), false);
            run.SettleHeat(main, -run.HeatAsk(main, K(130), Seconds), false, Seconds);
        }
        Assert.Equal(80, run.VesselOf("pot").Kelvin - PlantSpec.ZeroCelsius, 1);
        // Warm, it asks for what its side loses: ten watts for each of its 65 kelvin.
        run.Advance(Look, K(Air), false);
        Assert.Equal(0.65, run.HeatAsk(main, K(130), Seconds), 1);
        BookPage page = run.Book.Pages[^1];
        Assert.Equal(-run.Plant.MainJoules / 3.6e6, page.FromMains, 6);
        Assert.Equal((0, 0), (page.ToMains, run.HeatGiven));
        Assert.Equal(before, run.Plant.Energy(), page.FromMains * 3.6e6 * 1e-4);
    }

    [Fact]
    public void With_nobody_asking_the_fire_is_only_kept_in_and_it_climbs_when_it_is_wanted()
    {
        PlantRun run = Fuelled();
        PlantStanding standing = Run(run, 24, asks: 0);
        double resting = Drum(run), banked = Burns(run);
        Assert.InRange(resting, Rest - ProcessDevice.WatchBand, Rest);
        Assert.Equal(PlantCause.NoTakers, standing.Cause);
        Assert.True(run.DeviceOf("burner").Lit);
        standing = Run(run, 12, asks: 12);
        Assert.InRange(Drum(run), Rest + 10, Full);
        Assert.True(Burns(run) > banked + 10, $"burning {Burns(run):F1} kW against {banked:F1} kW kept in");
        Assert.Equal(PlantCause.Working, standing.Cause);
        // Left alone again, it falls back to where it rested.
        Assert.Equal(PlantCause.NoTakers, Run(run, 24, asks: 0).Cause);
        Assert.Equal(resting, Drum(run), 0);
    }

    [Fact]
    public void A_boiler_too_cold_to_give_climbs_all_the_same_when_it_is_wanted()
    {
        // Set to give only above what its fire rests at: were it asked by what it offers, it would rest for ever.
        PlantSpec spec = Boiler();
        spec.devices[1].setCelsius = 300;
        PlantRun run = Fuelled(spec);
        Assert.Equal(PlantCause.NoTakers, Run(run, 24, asks: 0).Cause);
        Assert.True(Drum(run) < 300);
        Assert.Equal(0, run.HeatOffer(run.Spec.Device("steam"), K(High), Seconds));
        Assert.Equal(PlantCause.Working, Run(run, 6, asks: 5).Cause);
        Assert.True(Drum(run) >= 300 - 1e-6);
    }

    [Fact]
    public void A_fire_with_a_least_keeps_burning_and_what_nobody_takes_blows_off_outdoors()
    {
        PlantSpec spec = Boiler();
        spec.devices[0].least = 0.3;
        PlantRun run = Fuelled(spec);
        Run(run, 24, asks: 0);
        Assert.Equal(0.3 * 40, Burns(run), 6);
        Assert.Equal(0.3, run.Duty(run.Spec.Device("burner")), 6);
        Assert.InRange(Drum(run), BlowsOff - 1, BlowsOff + 10);
        Assert.True(run.DeviceOf("blowoff").HeatKilowatts > 0.5);
        // The room gets what the lining loses and none of the steam.
        Assert.Equal(run.DeviceOf("lining").HeatKilowatts, run.GivenOff / 1000 / Seconds, 6);
        // Put out, it burns nothing, least or no least.
        run.Fit(new[] { new PlantChange { at = "burner", figure = PlantFigure.Working, set = 0 } });
        run.Advance(Look, K(Air), true);
        Assert.Equal(0, Burns(run));
        Assert.False(run.DeviceOf("burner").Lit);
    }

    [Fact]
    public void It_says_whether_it_lacks_fire_fuel_or_water()
    {
        PlantRun run = Make(Boiler());
        Fill(run, "wood", Wood, 3000);
        Fill(run, "water", Water, 5000);
        Assert.Equal(PlantCause.Hands, Run(run, 1, asks: 10).Cause);
        run.Light();
        Assert.Equal(PlantCause.Warming, Run(run, 0.3, asks: 10).Cause);
        Assert.Equal(PlantCause.Working, Run(run, 6, asks: 10).Cause);
        Fill(run, "water", Water, 0);
        Assert.Equal(new PlantStanding(PlantCause.NoFeed, run.Spec.Vessel("water")), Run(run, 1, asks: 10));
        Fill(run, "water", Water, 5000);
        Assert.Equal(PlantCause.Working, Run(run, 1, asks: 10).Cause);
        // Without wood it gives what its drum still holds, and then says so.
        Fill(run, "wood", Wood, 0);
        Assert.Equal(new PlantStanding(PlantCause.NoFeed, run.Spec.Vessel("wood")), Run(run, 12, asks: 10));
    }

    [Fact]
    public void An_upgrade_or_a_control_can_change_what_a_fire_rests_at_and_the_least_it_burns()
    {
        PlantRun run = Fuelled();
        ProcessDevice burner = run.DeviceOf("burner");
        Assert.Equal((K(Rest), 0), (burner.RestBelow, burner.Least));
        run.Fit(new[] { new PlantChange { at = "burner", figure = PlantFigure.RestBelow, set = 200 }, new PlantChange { at = "burner", figure = PlantFigure.Least, set = 0.2 } });
        Assert.Equal((K(200), 0.2), (burner.RestBelow, burner.Least));
        run.Fit(Array.Empty<PlantChange>());
        Assert.Equal((K(Rest), 0), (burner.RestBelow, burner.Least));
        // One that says nothing of resting follows only what it watches.
        PlantSpec plain = Boiler();
        plain.devices[0].restBelow = double.NaN;
        run = Fuelled(plain);
        Run(run, 24, asks: 0);
        Assert.InRange(Drum(run), Full - ProcessDevice.WatchBand, Full);
        run.Fit(new[] { new PlantChange { at = "burner", figure = PlantFigure.RestBelow, times = 1 } });
        Assert.Equal(double.PositiveInfinity, run.DeviceOf("burner").RestBelow);
    }

    [Fact]
    public void Wrong_uses_of_a_main_are_named()
    {
        static void Wrong(string says, Action<PlantSpec> change)
        {
            PlantSpec spec = Boiler();
            change(spec);
            Assert.Contains(says, Assert.Single(PlantCheck.Problems(spec, Substance, Reaction)));
        }
        Wrong("joins a heat main to no vessel that keeps its own heat", spec => spec.devices[1].from = "water");
        Wrong("joins a heat main to no vessel that keeps its own heat", spec => spec.devices[1].from = "");
        Wrong("goes to no other vessel", spec => spec.devices[1].to = "wood");
        Wrong("draws on no store of the plant", spec => spec.devices[1].feed = "drum");
        Wrong("draws on no store of the plant", spec => spec.devices[1].feed = "well");
        Wrong("draws nothing", spec => spec.devices[1].feedPerKwh = 0);
        Wrong("has no rating", spec => spec.devices[1].rating = 0);
        // One that a control's option rates rests until it is chosen, and nothing is wrong with it.
        PlantSpec chosen = Boiler();
        chosen.devices[1].rating = 0;
        chosen.controls.Add(new ControlSpec { key = "chosen", options = { new ControlOption { key = "off" }, new ControlOption { key = "on", changes = { new PlantChange { at = chosen.devices[1].key, figure = PlantFigure.Rating, set = 5 } } } } });
        Assert.DoesNotContain(PlantCheck.Problems(chosen, Substance, Reaction), one => one.Contains("rating"));
        Wrong("follows no heat main", spec => spec.devices[0].follows = "lining");
        Wrong("follows no heat main", spec => spec.devices[0].follows = "stem");
        Wrong("is no burner that watches a vessel", spec => spec.devices[0].watch = "");
        Wrong("is no burner that watches a vessel", spec => spec.devices[2].follows = "steam");
        Wrong("least share that is not between 0 and 1", spec => spec.devices[0].least = 1.5);
        Wrong("least share that is not between 0 and 1", spec => spec.devices[0].least = -0.1);
    }

    /// <summary>One that needs nothing still hears whether there is heat for it, and nobody's fire is stirred for that.</summary>
    [Fact]
    public void One_that_asks_nothing_hears_of_heat_and_stirs_no_fire()
    {
        foreach ((double offers, bool able, bool there) in new[] { (5d, false, true), (0d, true, true), (0d, false, false) })
        {
            var giver = new HeatGiver { Net = 0, Offers = offers, Burns = true, Able = able };
            var taker = new HeatTaker { Net = 1 };
            HeatNet[] nets = { new() { Kelvin = K(High), Loses = 0.1 }, new() { Kelvin = K(130), Loses = 0.1 } };
            HeatLedgerRule.Settle(nets, new[] { giver }, new[] { taker }, new[] { new HeatStep { From = 0, To = 1 } });
            Assert.Equal(there, taker.There);
            Assert.False(giver.Wanted);
            Assert.Equal((0, 0, 0), (giver.Gave, nets[0].Lost, nets[1].Lost));
        }
    }

    static PlantSpec Banked()
    {
        PlantSpec spec = Boiler();
        spec.devices[0].restBelow = 200;
        return spec;
    }

    /// <summary>A banked boiler nobody asks has nobody to serve, though it stands below the heat it gives at; asked, it is only warming up.</summary>
    [Fact]
    public void A_banked_boiler_waits_for_takers_and_says_so()
    {
        PlantRun run = Fuelled(Banked());
        Assert.Equal(PlantCause.NoTakers, Run(run, 48, 0).Cause);
        Assert.InRange(run.VesselOf("drum").Kelvin, K(185), K(201));
        Assert.True(run.FireIn(run.Spec.Device("steam")));
        Assert.Equal(PlantCause.Warming, Run(run, 0.2, 5).Cause);
        Assert.Equal(PlantCause.Working, Run(run, 12, 5).Cause);
        Fill(run, "water", Water, 0);
        Assert.False(run.FireIn(run.Spec.Device("steam")));
    }

    /// <summary>
    /// A heated tank beside a banked boiler (HM111 and HM117): it lets its goods cool to what steam can hold, wakes the fire, and is then held by steam alone; its
    /// electric heater keeps it running while the fire comes up.
    /// </summary>
    [Fact]
    public void A_heated_tank_wakes_a_banked_boiler_and_is_held_by_it()
    {
        PlantRun run = Fuelled(Banked());
        Run(run, 24, 0);
        int main = run.Spec.Device("steam");
        const double Capacity = 2e6, Loss = 12, Coil = 3000;
        double tank = K(150), set = HeatMainRule.Holds(K(130), K(150)), coldest = tank, electric = 0;
        for (int look = 0; look < 1200; look++)
        {
            run.Advance(Look, K(Air), true);
            var giver = new HeatGiver { Offers = run.HeatOffer(main, K(High), Seconds), Burns = true, Able = run.FireIn(main) };
            double asks = HeatedStoreRule.AsksMain(tank, K(Air), Coil, Loss, set) / 1000;
            var taker = new HeatTaker { Net = 1, Asks = asks };
            HeatLedgerRule.Settle(new[] { new HeatNet { Kelvin = K(High) }, new HeatNet { Kelvin = K(130) } }, new[] { giver }, new[] { taker }, new[] { new HeatStep { From = 0, To = 1 } });
            run.SettleHeat(main, giver.Gave, giver.Wanted, Seconds);
            Assert.True(taker.There, "no steam to come at look " + look);
            double share = asks <= 0 ? 0 : taker.Got / asks;
            tank = HeatedStoreRule.Step(tank, K(Air), Capacity, Coil, Loss, set, Seconds, out _);
            if (look >= 1100) electric += (1 - share) * asks / 100;
            coldest = Math.Min(coldest, tank);
        }
        Assert.InRange(coldest, set - 3, set + 1);
        Assert.InRange(electric, 0, 0.01);
    }

    /// <summary>With two fuels, an empty store is no reason while the other fire burns.</summary>
    [Fact]
    public void An_empty_fuel_store_is_no_cause_while_another_fire_burns()
    {
        PlantSpec spec = Boiler();
        spec.vessels.Add(new VesselSpec { key = "logs", store = true, room = 3000 });
        spec.devices.Insert(1, new DeviceSpec { key = "second", kind = ProcessDeviceKind.Burner, from = "logs", to = "drum", rating = 40, reaction = "PhobosReaction_WoodBurning", watch = "drum", watchBelow = Full, follows = "steam", restBelow = Rest });
        PlantRun run = Fuelled(spec);
        Assert.Equal(PlantCause.NoTakers, Run(run, 24, 0).Cause);
        Fill(run, "wood", Wood, 0);
        Assert.Equal(PlantCause.NoFeed, Run(run, 24, 0).Cause);
    }
}
