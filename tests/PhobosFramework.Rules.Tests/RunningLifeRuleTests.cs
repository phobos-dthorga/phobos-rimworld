using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

public class RunningLifeRuleTests
{
    const double Average = RunningLifeRule.AverageTicks;

    [Fact]
    public void Lives_lie_between_a_quarter_and_one_and_three_quarters_and_average_the_games()
    {
        double[] lives = Enumerable.Range(1, 5000).Select(id => RunningLifeRule.Life(id, 0) / Average).ToArray();
        Assert.All(lives, life => Assert.InRange(life, 0.25, 1.75));
        Assert.InRange(lives.Average(), 0.98, 1.02);
        Assert.InRange(lives.Count(life => life < 0.625) / 5000.0, 0.22, 0.28);
    }

    [Fact]
    public void One_buildings_lives_differ_and_are_the_same_each_time_they_are_asked()
    {
        double[] lives = Enumerable.Range(0, 200).Select(n => RunningLifeRule.Life(4711, n)).ToArray();
        Assert.Equal(200, lives.Distinct().Count());
        Assert.InRange(lives.Average() / Average, 0.9, 1.1);
        Assert.Equal(lives[7], RunningLifeRule.Life(4711, 7));
    }

    [Fact]
    public void A_building_from_before_starts_anywhere_in_its_life()
    {
        double[] shares = Enumerable.Range(1, 5000).Select(id => RunningLifeRule.StartsAt(id, 100) / 100).ToArray();
        Assert.All(shares, share => Assert.InRange(share, 0, 0.9999999));
        Assert.InRange(shares.Average(), 0.48, 0.52);
    }

    [Theory]
    [InlineData(21, 1041)]
    [InlineData(40, 1041)]
    [InlineData(41, 1561.5)]
    public void A_hot_room_ages_it_half_as_fast_again(double degrees, double aged) => Assert.Equal(aged, RunningLifeRule.Aged(1041, degrees));

    [Theory]
    [InlineData(89, false, false)]
    [InlineData(90, true, false)]
    [InlineData(99.9, true, false)]
    [InlineData(100, false, true)]
    public void It_says_so_in_the_last_tenth_and_fails_at_the_end(double run, bool service, bool fails)
    {
        Assert.Equal(service, RunningLifeRule.WantsService(run, 100));
        Assert.Equal(fails, RunningLifeRule.Fails(run, 100));
    }

    [Fact]
    public void Many_buildings_kept_running_and_put_right_fail_as_often_as_by_the_games_dice()
    {
        // 400 buildings from before, run for ten averages each: ten failures a building in the long run, a little over at first.
        int failures = 0;
        for (int id = 1; id <= 400; id++)
        {
            double life = RunningLifeRule.Life(id, 0), left = 10 * Average + RunningLifeRule.StartsAt(id, life);
            for (int lives = 0; left >= life; life = RunningLifeRule.Life(id, lives))
            {
                left -= life;
                lives++;
                failures++;
            }
        }
        Assert.InRange(failures / 400.0, 9.6, 10.6);
    }
}
