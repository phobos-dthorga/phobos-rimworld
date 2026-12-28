using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace PhobosFramework.Vehicles.Rules.Tests;

/// <summary>A very large bomb built in a hold (RB23 to RB29; docs/development/ramp-bombs.md).</summary>
public class BombFillingRuleTests
{
    [Fact]
    public void Its_share_counts_every_kind_of_filling_and_never_more_than_it_wants()
    {
        Assert.Equal(0, BombFillingRule.Share(new[] { (0, 800), (0, 300) }));
        Assert.Equal(0.5, BombFillingRule.Share(new[] { (550, 800), (0, 300) }), 6);
        Assert.Equal(800 / 1100.0, BombFillingRule.Share(new[] { (2000, 800), (0, 300) }), 6);
        Assert.Equal(1, BombFillingRule.Share(new[] { (800, 800), (300, 300) }));
        Assert.Equal(1, BombFillingRule.Share(System.Array.Empty<(int, int)>()));
    }

    [Theory]
    [InlineData(0, 1370)]
    [InlineData(0.5, 5610)]
    [InlineData(1, 9850)]
    [InlineData(2, 9850)]
    public void It_weighs_its_case_and_the_rest_in_step_with_its_filling(double share, double kilograms) =>
        Assert.Equal(kilograms, BombFillingRule.Kilograms(1370, 9850, share), 6);

    [Fact]
    public void It_is_ready_only_once_its_fuze_is_set()
    {
        Assert.Equal(BombStage.Filling, BombFillingRule.Stage(0.99, false));
        Assert.Equal(BombStage.Fuzing, BombFillingRule.Stage(1, false));
        Assert.Equal(BombStage.Ready, BombFillingRule.Stage(1, true));
        // A game that asks for another filling than the one it was finished with leaves it finished.
        Assert.Equal(BombStage.Ready, BombFillingRule.Stage(0, true));
    }

    [Fact]
    public void A_fire_warns_first_and_sets_it_off_after_twenty_seconds()
    {
        int since = -1;
        Assert.Equal(BombFire.Nothing, BombFillingRule.Fire(false, 1, 100, ref since));
        Assert.Equal(BombFire.Warn, BombFillingRule.Fire(true, 1, 250, ref since));
        Assert.Equal(BombFire.Nothing, BombFillingRule.Fire(true, 1, 250 + BombFillingRule.FireTicks - 1, ref since));
        Assert.Equal(BombFire.Burst, BombFillingRule.Fire(true, 1, 250 + BombFillingRule.FireTicks, ref since));
        Assert.Equal(20, BombFillingRule.FireTicks / 60.0);
    }

    [Fact]
    public void Put_out_in_time_it_is_safe_and_a_new_fire_warns_again()
    {
        int since = -1;
        BombFillingRule.Fire(true, 1, 0, ref since);
        Assert.Equal(BombFire.Safe, BombFillingRule.Fire(false, 1, 1000, ref since));
        Assert.Equal(BombFire.Nothing, BombFillingRule.Fire(false, 1, 1250, ref since));
        Assert.Equal(BombFire.Warn, BombFillingRule.Fire(true, 1, 5000, ref since));
    }

    [Fact]
    public void An_empty_case_has_nothing_to_set_off()
    {
        int since = -1;
        Assert.Equal(BombFire.Nothing, BombFillingRule.Fire(true, 0, 0, ref since));
        Assert.Equal(-1, since);
    }

    [Theory]
    [InlineData(800, 0.5, 400)]
    [InlineData(801, 0.5, 400)]
    [InlineData(800, 0, 800)]
    [InlineData(0, 0.5, 0)]
    public void A_wreck_leaves_part_of_its_filling(int count, double lost, int kept) => Assert.Equal(kept, BombFillingRule.Kept(count, lost));
}
