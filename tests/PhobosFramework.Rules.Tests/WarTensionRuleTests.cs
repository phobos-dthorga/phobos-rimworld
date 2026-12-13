using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class WarTensionRuleTests
{
    static readonly WarFigures F = new();
    const int TicksPerDay = 60000;

    [Fact]
    public void TheBorderCountsFacingTownsUpToItsFull()
    {
        Assert.Equal(0.0, WarTensionRule.Border(0, F));
        Assert.Equal(0.5, WarTensionRule.Border(F.borderFull / 2, F), 6);
        Assert.Equal(1.0, WarTensionRule.Border(F.borderFull, F));
        Assert.Equal(1.0, WarTensionRule.Border(F.borderFull * 3, F));
    }

    [Fact]
    public void HungerIsOneSideInHardTimesBesideTheOtherNot()
    {
        Assert.Equal(1.0, WarTensionRule.Hunger(1.0, 0.0));
        Assert.Equal(1.0, WarTensionRule.Hunger(0.0, 1.0));
        Assert.Equal(0.0, WarTensionRule.Hunger(1.0, 1.0));
        Assert.Equal(0.0, WarTensionRule.Hunger(0.0, 0.0));
        Assert.Equal(0.25, WarTensionRule.Hunger(0.5, 0.5), 6);
    }

    [Fact]
    public void ALossFadesEvenlyAndIsForgottenAfterThreeYears()
    {
        int fade = F.lossFadeDays * TicksPerDay;
        Assert.Equal(1.0, WarTensionRule.LossLeft(0, TicksPerDay, F));
        Assert.Equal(0.5, WarTensionRule.LossLeft(fade / 2, TicksPerDay, F), 6);
        Assert.Equal(0.0, WarTensionRule.LossLeft(fade, TicksPerDay, F));
        Assert.False(WarTensionRule.LossForgotten(fade - 1, TicksPerDay, F));
        Assert.True(WarTensionRule.LossForgotten(fade, TicksPerDay, F));
    }

    [Fact]
    public void LossesAreFullAtFourTowns()
    {
        Assert.Equal(0.5, WarTensionRule.Losses(2.0, F), 6);
        Assert.Equal(1.0, WarTensionRule.Losses(4.0, F));
        Assert.Equal(1.0, WarTensionRule.Losses(17.0, F));
    }

    [Fact]
    public void FaithCountsOnlyWithAFaithOfConquest()
    {
        Assert.Equal(1.0, WarTensionRule.Faith(true, true));
        Assert.Equal(0.0, WarTensionRule.Faith(true, false));
        Assert.Equal(0.0, WarTensionRule.Faith(false, true));
    }

    [Fact]
    public void HostileGoodwillAddsAndAlliedTakesAway()
    {
        Assert.Equal(1.0, WarTensionRule.Goodwill(-100));
        Assert.Equal(-1.0, WarTensionRule.Goodwill(100));
        Assert.Equal(0.0, WarTensionRule.Goodwill(0));
    }

    [Fact]
    public void TensionNeverFallsBelowNothing()
    {
        TensionParts parts = WarTensionRule.Parts(0, 0, 0, 0, false, false, 100, F);
        Assert.True(parts.Goodwill < 0);
        Assert.Equal(0.0, parts.Total);
    }

    [Fact]
    public void EveryPartFullIsATensionOfOne() =>
        Assert.Equal(1.0, WarTensionRule.Parts(F.borderFull, 1.0, 0.0, F.lossFull, true, true, -100, F).Total, 6);

    [Fact]
    public void TheCauseIsTheLargestPart()
    {
        Assert.Equal(TensionCause.Losses, new TensionParts(0.1, 0.0, 0.3, 0.1, 0.0).Cause);
        Assert.Equal(TensionCause.Hunger, new TensionParts(0.1, 0.2, 0.0, 0.1, 0.0).Cause);
        // A tie goes to the border, then to old losses.
        Assert.Equal(TensionCause.Border, new TensionParts(0.3, 0.0, 0.3, 0.1, 0.1).Cause);
    }

    [Fact]
    public void PastHalfIsAtHalf()
    {
        Assert.True(WarTensionRule.PastHalf(0.5, F));
        Assert.False(WarTensionRule.PastHalf(0.49, F));
    }

    // ---- The scratch run on the owner's PG22, 13 Dec 2026 (K:/phobos-rimworld/scratch/tension_run.py, tension_pairs.json) ----
    // Each case gives the run's facts for one pair and its tension; hunger is given as the share that makes the run's hunger part.

    [Theory]
    // Esdio and Moinmoil: 18 facing, 11 lost, faiths at odds, goodwill -80, hunger part 0.02.
    [InlineData(18, 0.1, 11, true, -80, 0.800)]
    // The Cannibal Lineup and the Ryumon Protectorate: 14 facing, 17 lost, goodwill 0, hunger part 0.049.
    [InlineData(14, 0.245, 17, true, 0, 0.749)]
    // Anlium and the colony: 11 facing, 8 lost, goodwill -2, hunger part 0.029.
    [InlineData(11, 0.145, 8, true, -2, 0.706)]
    // Anlium and the Ryumon Protectorate: 9 facing, 3 lost, hunger part 0.033.
    [InlineData(9, 0.165, 3, true, 0, 0.583)]
    // Anlium and Hinistia: 9 facing, 6 lost, no faith of conquest between them.
    [InlineData(9, 0.0, 6, false, 0, 0.525)]
    // The colony and the Red Expanse Pact: 2 facing, 4 lost, goodwill +12 takes a little away.
    [InlineData(2, 0.0, 4, true, 12, 0.438)]
    public void TheRuleGivesTheScratchRunsTension(int facing, double hunger, double lost, bool faith, int goodwill, double tension) =>
        Assert.Equal(tension, WarTensionRule.Parts(facing, hunger, 0.0, lost, faith, faith, goodwill, F).Total, 3);
}
