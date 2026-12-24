using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The order upgrades are done in (docs/development/upgrade-queues.md, UQ2 to UQ7).</summary>
public class UpgradeQueueRuleTests
{
    [Theory]
    [InlineData(new UpgradeWait[0], -1)]
    [InlineData(new[] { UpgradeWait.None, UpgradeWait.None }, 0)]
    // The first is stuck: the next that can be done goes ahead.
    [InlineData(new[] { UpgradeWait.Materials, UpgradeWait.Research, UpgradeWait.None }, 2)]
    // None can be done: the first that goods or a builder would settle stands ready.
    [InlineData(new[] { UpgradeWait.Research, UpgradeWait.Builder, UpgradeWait.Materials }, 1)]
    [InlineData(new[] { UpgradeWait.Research, UpgradeWait.NeedsFirst, UpgradeWait.Other }, -1)]
    public void Next_takes_the_first_that_can_be_done(UpgradeWait[] waits, int expected) => Assert.Equal(expected, UpgradeQueueRule.Next(waits));

    [Theory]
    [InlineData(UpgradeWait.Materials, UpgradeQueueRule.PatienceTicks, true, true)]
    [InlineData(UpgradeWait.Builder, UpgradeQueueRule.PatienceTicks, true, true)]
    [InlineData(UpgradeWait.Materials, UpgradeQueueRule.PatienceTicks - 1, true, false)]
    [InlineData(UpgradeWait.Materials, UpgradeQueueRule.PatienceTicks * 10, false, false)]
    [InlineData(UpgradeWait.None, UpgradeQueueRule.PatienceTicks * 10, true, false)]
    public void A_job_gives_way_only_after_its_hour_and_only_to_one_that_can_be_done(UpgradeWait wait, int stuck, bool another, bool expected) =>
        Assert.Equal(expected, UpgradeQueueRule.GivesWay(wait, stuck, another));

    [Fact]
    public void Fitting_joins_unless_done_queued_or_kept_out_by_a_rival()
    {
        Assert.Equal(UpgradeQueueRefusal.None, UpgradeQueueRule.CanQueueFitting(false, false, false, false, false));
        Assert.Equal(UpgradeQueueRefusal.Done, UpgradeQueueRule.CanQueueFitting(true, false, false, false, false));
        Assert.Equal(UpgradeQueueRefusal.Queued, UpgradeQueueRule.CanQueueFitting(false, true, false, false, false));
        Assert.Equal(UpgradeQueueRefusal.RivalFitted, UpgradeQueueRule.CanQueueFitting(false, false, true, false, false));
        Assert.Equal(UpgradeQueueRefusal.None, UpgradeQueueRule.CanQueueFitting(false, false, true, true, false));
        Assert.Equal(UpgradeQueueRefusal.RivalQueued, UpgradeQueueRule.CanQueueFitting(false, false, true, true, true));
    }

    [Fact]
    public void Taking_off_joins_unless_another_builds_on_it_and_stays()
    {
        Assert.Equal(UpgradeQueueRefusal.None, UpgradeQueueRule.CanQueueRemoval(true, false, false, false));
        Assert.Equal(UpgradeQueueRefusal.Done, UpgradeQueueRule.CanQueueRemoval(false, false, false, false));
        Assert.Equal(UpgradeQueueRefusal.Queued, UpgradeQueueRule.CanQueueRemoval(true, true, false, false));
        Assert.Equal(UpgradeQueueRefusal.Needed, UpgradeQueueRule.CanQueueRemoval(true, false, true, false));
        Assert.Equal(UpgradeQueueRefusal.None, UpgradeQueueRule.CanQueueRemoval(true, false, true, true));
    }

    [Fact]
    public void Moving_keeps_every_job_and_stops_at_the_ends()
    {
        var jobs = new List<string> { "a", "b", "c" };
        Assert.True(UpgradeQueueRule.Move(jobs, 2, -1));
        Assert.Equal(new[] { "a", "c", "b" }, jobs);
        Assert.False(UpgradeQueueRule.Move(jobs, 0, -1));
        Assert.True(UpgradeQueueRule.Move(jobs, 0, 9));
        Assert.Equal(new[] { "c", "b", "a" }, jobs);
        Assert.False(UpgradeQueueRule.Move(jobs, 5, -1));
    }

    [Fact]
    public void Short_lists_only_what_is_missing()
    {
        var have = new Dictionary<string, int> { ["steel"] = 60, ["gold"] = 1 };
        var missing = UpgradeQueueRule.Short(new[] { ("steel", 50), ("gold", 5), ("component", 2) }, what => have.TryGetValue(what, out int n) ? n : 0);
        Assert.Equal(new[] { ("gold", 4), ("component", 2) }, missing);
    }
}
