using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class ContractRuleTests
{
    [Theory]
    [InlineData(0, 0.6f)]
    [InlineData(10, 1.0f)]
    [InlineData(20, 1.4f)]
    [InlineData(25, 1.4f)]
    [InlineData(-3, 0.6f)]
    public void ThePaceFollowsTheBestHandsSkill(int level, float expected) =>
        Assert.Equal(expected, ContractRule.Pace(level), 3);

    [Theory]
    [InlineData(1230f, 3000f, 50f, 1200f)]
    [InlineData(1230f, 800f, 50f, 800f)]
    [InlineData(1230f, 820f, 50f, 800f)]
    [InlineData(1230f, 40f, 50f, 0f)]
    [InlineData(37f, 100f, 1f, 37f)]
    [InlineData(0f, 100f, 1f, 0f)]
    public void TheAmountIsRoundAndFitsTheTruck(float wanted, float most, float step, float expected) =>
        Assert.Equal(expected, ContractRule.Amount(wanted, most, step), 3);

    [Theory]
    [InlineData(600f, 2.3f, 1380f)]
    [InlineData(0f, 2.3f, 0f)]
    [InlineData(10f, 0f, 0f)]
    public void TheValueIsTheUnitsAtTheirWorth(float units, float perUnit, float expected) =>
        Assert.Equal(expected, ContractRule.Value(units, perUnit), 3);

    [Theory]
    [InlineData(18f, false, 2)]
    [InlineData(9f, false, 1)]
    [InlineData(48f, true, 4)]
    [InlineData(0f, false, 0)]
    public void TheTimeLimitAllowsTheWorkAtTheSlowestPace(float hours, bool worksAtNight, int expected) =>
        Assert.Equal(expected, ContractRule.WorkDays(hours, worksAtNight));

    [Theory]
    [InlineData(1000f, 1200f, 1000f)]
    [InlineData(1000f, 1000f, 1000f)]
    [InlineData(1000f, 612.7f, 612f)]
    [InlineData(1000f, 0.4f, 0f)]
    [InlineData(388f, 388f, 388f)]
    public void AllThatIsLeftIsHandedOverOrWhatThereIsInWholeUnits(float left, float have, float expected) =>
        Assert.Equal(expected, ContractRule.HandOver(left, have), 3);

    [Fact]
    public void PartsAddUpToTheWhole()
    {
        float given = 0f;
        foreach (float load in new[] { 333.3f, 333.3f, 400f }) given += ContractRule.HandOver(ContractRule.Left(1000f, given), load);
        Assert.Equal(0f, ContractRule.Left(1000f, given));
        Assert.Equal(1000f, given, 2);
    }

    [Theory]
    [InlineData(0f, 1000f, 0)]
    [InlineData(10f, 1000f, 1)]
    [InlineData(500f, 1000f, 6)]
    [InlineData(999f, 1000f, 11)]
    [InlineData(1f, 3f, 4)]
    public void APartEarnsItsPartOfTheGoodwill(float given, float asked, int expected) =>
        Assert.Equal(expected, ContractRule.PartThanks(given, asked, 12));

    [Theory]
    [InlineData(1.1f, 3f, 1.0f)]
    [InlineData(1.13f, 3f, 1.25f)]
    [InlineData(0.1f, 3f, 0f)]
    [InlineData(3.4f, 3f, 3f)]
    public void TheFrequencyMovesInQuarters(float value, float most, float expected) =>
        Assert.Equal(expected, ContractRule.Frequency(value, most), 3);
}
