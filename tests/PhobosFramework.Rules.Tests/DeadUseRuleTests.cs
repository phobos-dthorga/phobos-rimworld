using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class DeadUseRuleTests
{
    [Fact]
    public void A_bill_takes_only_enemies_and_nobodys_dead()
    {
        Assert.True(DeadUseRule.ByBill(DeadUseRule.Side(ours: false, guest: false, anySide: true, atWar: true)));
        Assert.True(DeadUseRule.ByBill(DeadUseRule.Side(false, false, anySide: false, atWar: false)));
        Assert.False(DeadUseRule.ByBill(DeadUseRule.Side(ours: true, false, true, false)));
        Assert.False(DeadUseRule.ByBill(DeadUseRule.Side(false, guest: true, true, atWar: true)));
        Assert.False(DeadUseRule.ByBill(DeadUseRule.Side(false, false, anySide: true, atWar: false)));
    }

    [Fact]
    public void Who_was_awake_and_could_see_it_saw_it()
    {
        Assert.True(DeadUseRule.Sees(true, true, sameRoom: true, cells: 60, clear: false));
        Assert.True(DeadUseRule.Sees(true, true, false, DeadUseRule.SightCells, clear: true));
        Assert.False(DeadUseRule.Sees(true, true, false, DeadUseRule.SightCells + 1, true));
        Assert.False(DeadUseRule.Sees(true, true, false, 5, clear: false));
        Assert.False(DeadUseRule.Sees(awake: false, true, true, 1, true));
        Assert.False(DeadUseRule.Sees(true, canSee: false, true, 1, true));
    }

    [Fact]
    public void Who_knew_them_takes_it_worst_whoever_loaded_them()
    {
        Assert.Equal(DeadUseFelt.Saw, DeadUseRule.Felt(loader: false, knew: false));
        Assert.Equal(DeadUseFelt.Loaded, DeadUseRule.Felt(true, false));
        Assert.Equal(DeadUseFelt.Knew, DeadUseRule.Felt(true, true));
        Assert.True(DeadUseRule.Knew(family: true, opinion: -80));
        Assert.True(DeadUseRule.Knew(false, DeadUseRule.LikedFrom));
        Assert.False(DeadUseRule.Knew(false, DeadUseRule.LikedFrom - 1));
    }

    [Fact]
    public void A_side_minds_its_own_dead_more_than_anybody_elses() => Assert.True(DeadUseRule.Goodwill(ownDead: true) < DeadUseRule.Goodwill(false) && DeadUseRule.Goodwill(false) < 0);
}
