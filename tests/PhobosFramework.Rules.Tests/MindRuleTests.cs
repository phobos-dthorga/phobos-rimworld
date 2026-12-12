using System;

using Phobos.Framework.Computing;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class MindRuleTests
{
    [Fact]
    public void Restraint_falls_over_thirty_days_and_a_watch_raises_it_by_skill()
    {
        Assert.Equal(0.5, MindRule.Fall(1, 15 * 24), 9);
        Assert.Equal(0, MindRule.Fall(0.1, 30 * 24), 9);
        Assert.Equal(0.6, MindRule.Watched(0.3, 10), 9);
        Assert.Equal(1, MindRule.Watched(0.95, 20), 9);
        Assert.True(MindRule.WantsWatch(0.69));
        Assert.False(MindRule.WantsWatch(0.7));
    }

    [Fact]
    public void A_mind_is_never_safe_and_never_a_certainty()
    {
        // Held whole, a quarter of the base; fallen to nought, the whole of it.
        Assert.Equal(0.25, MindRule.ChanceShare(1, Array.Empty<double>()), 9);
        Assert.Equal(1, MindRule.ChanceShare(0, Array.Empty<double>()), 9);
        // Every upgrade, an air gap and the research: never below a twentieth.
        Assert.Equal(MindRule.FloorShare, MindRule.ChanceShare(1, new[] { 0.5, 0.7, 0.6, 0.5, 0.6 }), 9);
        Assert.Equal(0.5, MindRule.ChanceShare(0, new[] { 0.5 }), 9);
    }

    [Fact]
    public void What_it_does_follows_its_restraint_and_its_reach()
    {
        Assert.Equal(MindAct.Sabotage, MindRule.Act(0.8, true, true, true));
        Assert.Equal(MindAct.Seize, MindRule.Act(0.5, true, true, true));
        Assert.Equal(MindAct.Sabotage, MindRule.Act(0.5, false, true, true));
        Assert.Equal(MindAct.CallsRaid, MindRule.Act(0.2, true, true, true));
        Assert.Equal(MindAct.Escapes, MindRule.Act(0.2, true, true, false));
        // With no way out it can neither call nor leave.
        Assert.Equal(MindAct.Seize, MindRule.Act(0.1, true, false, true));
        Assert.Equal(MindAct.Sabotage, MindRule.Act(0.1, false, false, true));
    }
}
