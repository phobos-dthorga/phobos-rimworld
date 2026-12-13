using Phobos.Framework.Computing;
using Xunit;

namespace PhobosFramework.Rules.Tests;

/// <summary>A computer's jobs (Framework 0.649.0; docs/development/computers-kit.md, CK4, CK10, CK29).</summary>
public class ComputerJobRuleTests
{
    [Fact]
    public void Each_machine_sharing_a_job_adds_nine_tenths_of_its_speed()
    {
        Assert.Equal(100, ComputerJobRule.Shared(100, 0), 6);
        Assert.Equal(190, ComputerJobRule.Shared(100, 100), 6);
        Assert.Equal(370, ComputerJobRule.Shared(100, 300), 6);
        // Its own machine at nought leaves the sharers' share (the kit gathers none then), and a share never takes speed away.
        Assert.Equal(90, ComputerJobRule.Shared(0, 100), 6);
        Assert.Equal(100, ComputerJobRule.Shared(100, -5), 6);
    }

    [Fact]
    public void A_plain_processor_does_a_wide_look_in_half_an_hour()
    {
        // CK10: a recon wide look is 50 units and 2 GB; a plain processor 100 units an hour; 8 GB of memory.
        double rate = ComputerJobRule.UnitsPerHour(100, 1, wide: false, 2, 8, 1);
        Assert.Equal(100, rate);
        var progress = new JobProgress(0, 0);
        Assert.False(ComputerJobRule.Settle(ref progress, 50, 1000, rate));
        Assert.True(ComputerJobRule.Settle(ref progress, 50, 1000 + 1250, rate));
        Assert.Equal(50, progress.Done);
    }

    [Fact]
    public void Short_of_memory_a_job_runs_at_a_quarter_and_a_wide_one_takes_the_graphics()
    {
        Assert.Equal(25, ComputerJobRule.UnitsPerHour(100, 4, wide: false, 16, 8, 1));
        Assert.Equal(400, ComputerJobRule.UnitsPerHour(100, 4, wide: true, 8, 8, 1));
        Assert.Equal(100, ComputerJobRule.UnitsPerHour(100, 4, wide: true, 16, 8, 1));
        Assert.Equal(0, ComputerJobRule.UnitsPerHour(100, 4, wide: true, 8, 8, 0));
        Assert.Equal(50, ComputerJobRule.UnitsPerHour(100, 1, wide: false, 1, 8, 0.5));
    }

    [Fact]
    public void A_job_not_started_starts_when_first_settled()
    {
        var progress = new JobProgress(0, 0);
        ComputerJobRule.Settle(ref progress, 500, 90000, 100);
        Assert.Equal(0, progress.Done);
        Assert.Equal(90000, progress.At);
        Assert.Equal(5, ComputerJobRule.HoursLeft(500, 0, 100));
        Assert.True(double.IsPositiveInfinity(ComputerJobRule.HoursLeft(500, 0, 0)));
    }

    [Fact]
    public void Research_help_is_five_points_a_hundred_units_and_a_quarter_at_most()
    {
        Assert.Equal(5, ComputerJobRule.Points(100, 1, 1, false), 9);
        Assert.Equal(2.5, ComputerJobRule.Points(100, 1, 2, false), 9);
        Assert.Equal(0, ComputerJobRule.Points(100, 1, 0, false));
        Assert.Equal(250, ComputerJobRule.ResearchRoom(1000, 0));
        Assert.Equal(50, ComputerJobRule.ResearchRoom(1000, 200));
        Assert.Equal(0, ComputerJobRule.ResearchRoom(1000, 300));
    }

    [Fact]
    public void A_running_job_makes_the_computer_busy()
    {
        Assert.Equal(1, ComputerJobRule.BusyShare(true));
        Assert.Equal(0, ComputerJobRule.BusyShare(false));
    }

    [Fact]
    public void A_mind_speeds_only_the_work_a_mind_helps()
    {
        // 250 work an hour, x4 wide, a mind x10 (Framework 0.653.0 [authored]).
        Assert.Equal(10000, ComputerJobRule.UnitsPerHour(250, 4, true, 2, 16, 1, mind: true, mindMultiplier: 10), 6);
        Assert.Equal(1000, ComputerJobRule.UnitsPerHour(250, 4, true, 2, 16, 1, mind: false, mindMultiplier: 10), 6);
        // No mind fitted: the multiplier is whole.
        Assert.Equal(1000, ComputerJobRule.UnitsPerHour(250, 4, true, 2, 16, 1, mind: true, mindMultiplier: 1), 6);
    }
}
