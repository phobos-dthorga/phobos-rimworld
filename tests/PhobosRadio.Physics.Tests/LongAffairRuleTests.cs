using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Letters that come to something long after (Radio 0.588.0, RW39 to RW41, RW43, RW48, RW50).</summary>
public class LongAffairRuleTests
{
    static LongWait[] Waiting(int count, params int[] past) => Enumerable.Range(1, count).Select(id => new LongWait(id, 1000 - id, !past.Contains(id))).ToArray();

    [Fact]
    public void With_room_nothing_makes_way() => Assert.Null(LongAffairRule.MakesWay(Waiting(LongAffairRule.Most - 1, 3)));

    [Fact]
    public void Full_the_oldest_that_can_never_come_true_goes() => Assert.Equal(9, LongAffairRule.MakesWay(Waiting(LongAffairRule.Most, 3, 9, 5)));

    [Fact]
    public void Full_of_what_can_still_come_true_nothing_is_pushed_out() => Assert.Equal(-1, LongAffairRule.MakesWay(Waiting(LongAffairRule.Most)));

    [Theory]
    [InlineData(500, 100, 0.5, 0, 250)]
    [InlineData(0, 100, 0.5, 0, 50)]
    [InlineData(0, 100, 0.5, 30, 80)]
    [InlineData(-5, -5, 0.5, 0, 0)]
    public void Unfinished_work_is_what_they_had_at_the_share_they_added(double away, double least, double share, double held, double worth) =>
        Assert.Equal(worth, LongAffairRule.Unfinished(away, least, share, held), 6);

    [Theory]
    [InlineData(5, 3, 1.5)]
    [InlineData(1, 3, 0.5)]
    [InlineData(0, 3, 0)]
    public void An_envelope_opened_too_soon_costs_half_their_trust(double sent, double most, double left) => Assert.Equal(left, LongAffairRule.AfterOpened(sent, most), 6);

    [Theory]
    [InlineData(10, true, null, 200, true)]
    [InlineData(10, true, 250.0, 200, true)]
    [InlineData(10, true, 100.0, 200, false)]
    [InlineData(10, false, 900.0, 200, false)]
    [InlineData(61, true, 900.0, 200, false)]
    public void The_next_to_pay_is_near_doing_well_and_has_it(double tiles, bool good, double? purse, int lost, bool pays) => Assert.Equal(pays, LongAffairRule.Pays(tiles, good, purse, lost));

    [Fact]
    public void A_watch_finds_half_and_only_where_there_is_one()
    {
        Assert.Equal(110, LongAffairRule.Found(220));
        Assert.Equal(0, LongAffairRule.Found(0));
        Assert.False(LongAffairRule.HasWatch(0, false));
        Assert.False(LongAffairRule.HasWatch(3, true));
        Assert.True(LongAffairRule.HasWatch(1, false));
    }

    [Theory]
    [InlineData(59, 20, 3, true, false)]
    [InlineData(60, 5, 3, true, false)]
    [InlineData(60, 6, 1, true, false)]
    [InlineData(60, 6, 2, true, true)]
    [InlineData(60, 6, 0, false, true)]
    public void Two_who_have_written_for_a_year(double days, int letters, int stage, bool friends, bool lasting) => Assert.Equal(lasting, LongAffairRule.Lasting(days, letters, stage, friends));

    [Fact]
    public void They_turn_to_whoever_is_better_with_people_than_the_one_they_would_have()
    {
        Assert.Equal(1, LongAffairRule.Rises(new[] { 9, 12, 12 }, 8));
        Assert.Equal(-1, LongAffairRule.Rises(new[] { 8, 3 }, 8));
        Assert.Equal(-1, LongAffairRule.Rises(System.Array.Empty<int>(), 0));
    }
}
