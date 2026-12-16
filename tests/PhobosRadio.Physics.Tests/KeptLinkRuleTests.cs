using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>
/// When the radio net keeps a moving radio's link, and how it shares its time between maps (fault-read 16 Dec 2026, F1), by the shipped figures:
/// a fifth of the link's length, 1 dB to spare, the margins 0, 6 and 15 dB.
/// </summary>
public class KeptLinkRuleTests
{
    static readonly MarginBands Bands = MarginBands.Default;

    static bool Keeps(int moved, double linkCells, double marginDb) => KeptLinkRule.Keeps(moved * moved, linkCells, marginDb, Bands, share: 0.2, edgeDb: 1.0);

    [Fact]
    public void A_radio_that_has_not_moved_keeps_its_link() => Assert.True(Keeps(0, 40, 0.1));

    [Fact]
    public void The_slack_is_a_share_of_the_link_and_at_least_a_cell()
    {
        Assert.Equal(8, KeptLinkRule.SlackCells(40, 0.2));
        Assert.Equal(1, KeptLinkRule.SlackCells(3, 0.2));
        Assert.Equal(0, KeptLinkRule.SlackCells(0, 0.2));
    }

    [Fact]
    public void A_move_within_the_slack_keeps_a_link_far_from_any_threshold()
    {
        Assert.True(Keeps(8, 40, 30.0));
        Assert.True(Keeps(4, 40, 10.5));
    }

    [Fact]
    public void A_move_past_the_slack_works_it_out_again() => Assert.False(Keeps(9, 40, 30.0));

    [Theory]
    [InlineData(0.5)]
    [InlineData(6.4)]
    [InlineData(14.0)]
    public void A_link_near_a_threshold_is_worked_out_again_as_soon_as_it_moves(double marginDb) => Assert.False(Keeps(1, 40, marginDb));

    [Fact]
    public void The_most_change_is_the_walk_straight_toward_the_other_end()
    {
        // A fifth of the way: 20 log10(5/4), just under 2 dB.
        Assert.Equal(1.938, KeptLinkRule.MostChangeDb(40, 8), 3);
        Assert.Equal(0.0, KeptLinkRule.MostChangeDb(40, 0));
        Assert.True(double.IsPositiveInfinity(KeptLinkRule.MostChangeDb(4, 4)));
    }

    [Fact]
    public void A_move_that_could_reach_the_other_end_is_never_kept() => Assert.False(KeptLinkRule.Keeps(1, 1, 40.0, Bands, share: 1.0, edgeDb: 0.0));
}

/// <summary>The radio net's shared time (fault-read 16 Dec 2026, F1): filled by a rate a tick up to a most, spent below nothing within a limit.</summary>
public class SpendingPoolTests
{
    [Fact]
    public void It_starts_full_and_fills_by_its_rate_up_to_the_most()
    {
        var pool = new SpendingPool();
        Assert.Equal(0.5, pool.Fill(100, perSecondMs: 6, mostMs: 0.5), 9);
        pool.Spend(0.5, mostOwedMs: 6);
        Assert.Equal(0.1, pool.Fill(101, 6, 0.5), 9);
        Assert.Equal(0.5, pool.Fill(200, 6, 0.5), 9);
    }

    [Fact]
    public void The_same_tick_adds_nothing()
    {
        var pool = new SpendingPool();
        pool.Fill(10, 6, 0.5);
        pool.Spend(0.3, 6);
        Assert.Equal(0.2, pool.Fill(10, 6, 0.5), 9);
    }

    [Fact]
    public void A_long_piece_of_work_is_paid_back_but_owes_at_most_its_limit()
    {
        var pool = new SpendingPool();
        pool.Fill(0, 6, 0.5);
        pool.Spend(50, mostOwedMs: 6);
        Assert.Equal(-6.0, pool.LeftMs, 9);
        // A game second pays back its rate.
        Assert.Equal(0.0, pool.Fill(60, 6, 0.5), 9);
    }

    [Fact]
    public void A_clock_gone_back_starts_it_full_again()
    {
        var pool = new SpendingPool();
        pool.Fill(500, 6, 0.5);
        pool.Spend(5, 6);
        Assert.Equal(0.5, pool.Fill(10, 6, 0.5), 9);
    }
}

/// <summary>The machines' noise at a link's end as one number (fault-read 16 Dec 2026, F1): the same for a swing under a step, another for a step.</summary>
public class LocalNoisePrintTests
{
    static LocalNoise Hash(double milliwatts) => LocalNoise.None.Plus(NoiseKind.SteadyHash, milliwatts);

    [Fact]
    public void A_swing_under_a_step_keeps_the_print() => Assert.Equal(Hash(1e-9).Print(3.0), Hash(1.1e-9).Print(3.0));

    [Fact]
    public void A_louder_machine_changes_it() => Assert.NotEqual(Hash(1e-9).Print(3.0), Hash(4e-9).Print(3.0));

    [Fact]
    public void Another_kind_of_noise_changes_it() =>
        Assert.NotEqual(Hash(1e-9).Print(3.0), LocalNoise.None.Plus(NoiseKind.Clicks, 1e-9).Print(3.0));

    [Fact]
    public void No_noise_has_a_print_of_its_own() => Assert.NotEqual(LocalNoise.None.Print(3.0), Hash(1e-12).Print(3.0));
}
