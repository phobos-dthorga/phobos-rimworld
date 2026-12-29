using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Whose turn it is on a busy strip (docs/development/aeroplane-flight.md, PF13).</summary>
public class StripQueueRuleTests
{
    static StripClaim Asked(int since, int id = 1) => new(StripStage.Asked, since, id);
    static StripClaim Low(int since, int id = 1) => new(StripStage.LowOnFuel, since, id);

    /// <summary>The order a set of claims would go in, each waiting for all that go before it.</summary>
    static List<int> Order(params StripClaim[] claims)
    {
        var left = claims.ToList();
        var order = new List<int>();
        while (left.Count > 0)
        {
            StripClaim next = left.Single(c => StripQueueRule.Place(c, left.Where(o => o != c).ToList()).Ahead == 0);
            order.Add(next.Id);
            left.Remove(next);
        }
        return order;
    }

    [Fact]
    public void Nobody_else_wants_it_so_it_goes_in()
    {
        Assert.Equal((0, -1), StripQueueRule.Place(Asked(500), new List<StripClaim>()));
    }

    [Fact]
    public void They_go_in_the_order_they_asked()
    {
        Assert.Equal(new[] { 3, 1, 2 }, Order(Asked(200, 1), Asked(300, 2), Asked(100, 3)));
    }

    [Fact]
    public void One_with_no_engine_goes_first_then_one_low_on_fuel_then_the_rest()
    {
        Assert.Equal(new[] { 4, 3, 1, 2 }, Order(Asked(100, 1), Asked(200, 2), Low(300, 3), new StripClaim(StripStage.ComingDown, 400, 4)));
    }

    [Fact]
    public void Low_on_fuel_does_not_send_away_one_on_the_strip_or_on_its_straight_in()
    {
        Assert.Equal(new[] { 1, 2, 3 }, Order(new StripClaim(StripStage.OnIt, 900, 1), new StripClaim(StripStage.Final, 800, 2), Low(100, 3)));
    }

    [Fact]
    public void One_coming_down_sends_away_one_on_its_straight_in()
    {
        var final = new StripClaim(StripStage.Final, 100, 1);
        Assert.Equal(1, StripQueueRule.Place(final, new[] { new StripClaim(StripStage.ComingDown, 900, 2) }).Ahead);
    }

    [Fact]
    public void Two_low_on_fuel_go_in_the_order_they_asked()
    {
        Assert.Equal(new[] { 2, 1 }, Order(Low(300, 1), Low(200, 2)));
    }

    [Fact]
    public void The_place_counts_only_those_ahead_and_names_the_first_of_them()
    {
        var others = new[] { Asked(50, 7), Asked(900, 8), new StripClaim(StripStage.OnIt, 400, 9), Low(800, 10) };
        Assert.Equal((3, 2), StripQueueRule.Place(Asked(500, 1), others));
    }

    [Fact]
    public void Someone_can_always_go_whatever_is_asked()
    {
        // No set of claims, however alike, leaves everybody waiting, or lets two go at once.
        var random = new Random(20261229);
        for (int trip = 0; trip < 2000; trip++)
        {
            int count = random.Next(1, 9);
            var claims = new StripClaim[count];
            for (int i = 0; i < count; i++) claims[i] = new StripClaim((StripStage)random.Next(5), random.Next(3), i);
            List<int> order = Order(claims);
            Assert.Equal(count, order.Count);
            for (int i = 1; i < count; i++) Assert.True(claims[order[i - 1]].Stage <= claims[order[i]].Stage);
        }
    }

    /// <summary>An aircraft in the made-up landings below: the comp's own sequence (CompPhobosFlight.StripTurn.cs) without its flying.</summary>
    sealed class Lander
    {
        public int Id, Asks, WayIn, Fuel, Asked = -1, Given = -1, OnStrip = -1, Off = -1, Waits;
        public bool Low, Waiting;

        public StripClaim? Claim() => Off >= 0 || Asked < 0 ? null : OnStrip >= 0 ? new StripClaim(StripStage.OnIt, 0, Id)
            : new StripClaim(StripQueueRule.Landing(Given >= 0, Low), Given >= 0 ? Given : Asked, Id);
    }

    [Fact]
    public void Made_up_landings_never_put_two_on_the_strip_and_all_come_down()
    {
        var random = new Random(4);
        for (int trip = 0; trip < 300; trip++)
        {
            var fleet = new List<Lander>();
            for (int i = random.Next(2, 7); i > 0; i--) fleet.Add(new Lander { Id = i, Asks = random.Next(200), WayIn = random.Next(20, 200), Fuel = random.Next(100, 900) });
            for (int now = 0; fleet.Any(l => l.Off < 0); now++)
            {
                Assert.True(now < 5000, "somebody never landed");
                foreach (Lander l in fleet.Where(l => l.Off < 0 && l.Asks <= now))
                {
                    if (l.Asked < 0) l.Asked = now;
                    l.Low |= l.Fuel - now < 60;
                    if (l.OnStrip >= 0)
                    {
                        if (now - l.OnStrip > 25) l.Off = now;
                        continue;
                    }
                    // Its way in, flown again from the start when its turn comes; the final is its last 10.
                    if (!l.Waiting) l.WayIn--;
                    bool final = l.WayIn < 10;
                    if (l.Waiting || final)
                    {
                        var others = fleet.Where(o => o != l).Select(o => o.Claim()).OfType<StripClaim>().ToList();
                        bool mustWait = StripQueueRule.Place(l.Claim()!.Value, others).Ahead > 0;
                        if (mustWait && !l.Waiting) (l.Waiting, l.Given, l.Waits) = (true, -1, l.Waits + 1);
                        else if (!mustWait && l.Waiting) (l.Waiting, l.WayIn) = (false, 40);
                        else if (!mustWait && l.Given < 0) l.Given = now;
                    }
                    if (!l.Waiting && l.WayIn <= 0) l.OnStrip = now;
                }
                Assert.True(fleet.Count(l => l.OnStrip >= 0 && l.Off < 0) <= 1, "two on the strip");
                Assert.True(fleet.Count(l => l.Given >= 0 && l.Off < 0) <= 1, "two given their turn");
            }
            Assert.All(fleet, l => Assert.True(l.Waits <= fleet.Count, "sent away again and again"));
        }
    }

    [Fact]
    public void Low_on_fuel_is_the_way_in_and_the_flying_time_every_mission_keeps_in_hand()
    {
        // The C-27J's speed over a map, burning a fifth of a unit a second: 90 cells in are 10 seconds, and 60 are kept.
        var fuel = new MissionRule(0.2, 9);
        Assert.False(StripQueueRule.LowOnFuel(fuel, 14.1, 90));
        Assert.True(StripQueueRule.LowOnFuel(fuel, 13.9, 90));
        Assert.False(StripQueueRule.LowOnFuel(new MissionRule(0, 9), 0, 90));
    }

    [Theory]
    [InlineData(false, false, StripStage.Asked)]
    [InlineData(false, true, StripStage.LowOnFuel)]
    [InlineData(true, false, StripStage.Final)]
    [InlineData(true, true, StripStage.Final)]
    public void What_it_is_to_the_others(bool given, bool low, StripStage stage)
    {
        Assert.Equal(stage, StripQueueRule.Landing(given, low));
    }

    [Fact]
    public void A_strip_stays_busy_until_who_landed_is_off_it_or_has_parked_there()
    {
        Assert.True(StripQueueRule.StillClearing(0, taxiing: false));
        Assert.True(StripQueueRule.StillClearing(StripQueueRule.ClearSeconds, taxiing: false));
        Assert.False(StripQueueRule.StillClearing(StripQueueRule.ClearSeconds + 0.1, taxiing: false));
        Assert.True(StripQueueRule.StillClearing(600, taxiing: true));
        // One that never landed here is not clearing it.
        Assert.False(StripQueueRule.StillClearing(-1, taxiing: false));
        // One that waits all of it on its reserve still has half of that left.
        Assert.Equal(MissionRule.ReserveSeconds / 2, MissionRule.ReserveSeconds - StripQueueRule.ClearSeconds);
    }
}
