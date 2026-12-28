using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class MailRangeRuleTests
{
    [Fact]
    public void EndsComeLowerFirst() => Assert.Equal((-4f, -2f), MailRangeRule.Ordered(-2f, -4f));

    [Theory]
    [InlineData(2f, 2f, true)]
    [InlineData(2f, 2.04f, true)]
    [InlineData(2f, 4f, false)]
    public void OneFigureIsOneFigure(float low, float high, bool single) => Assert.Equal(single, MailRangeRule.Single(low, high));

    [Theory]
    [InlineData(2f, "+2")]
    [InlineData(-4f, "-4")]
    [InlineData(0f, "0")]
    [InlineData(2.5f, "+2.5")]
    [InlineData(-0.04f, "0")]
    public void FiguresCarryTheirSign(float value, string text) => Assert.Equal(text, MailRangeRule.Signed(value));
}

public class MailFactsRuleTests
{
    [Fact]
    public void ValuesComeBackByName()
    {
        string data = MailFactsRule.Set(MailFactsRule.Set("", "near", new[] { "12", "40" }), "short", new[] { "MealSurvivalPack" });
        Assert.Equal(new[] { "12", "40" }, MailFactsRule.Get(data, "near"));
        Assert.Equal(new[] { 12, 40 }, MailFactsRule.Numbers(data, "near"));
        Assert.Equal(new[] { "MealSurvivalPack" }, MailFactsRule.Get(data, "short"));
        Assert.Empty(MailFactsRule.Get(data, "weak"));
    }

    [Fact]
    public void SettingAgainReplacesAndNothingTakesOut()
    {
        string data = MailFactsRule.Set("near=1;weak=2", "near", new[] { "3" });
        Assert.Equal(new[] { 3 }, MailFactsRule.Numbers(data, "near"));
        Assert.Equal(new[] { 2 }, MailFactsRule.Numbers(data, "weak"));
        Assert.Empty(MailFactsRule.Get(MailFactsRule.Set(data, "weak", new string[0]), "weak"));
    }

    [Fact]
    public void SeparatorsInValuesAreTakenOut() => Assert.Equal(new[] { "ab" }, MailFactsRule.Get(MailFactsRule.Set("", "x", new[] { "a;=,b" }), "x"));

    [Fact]
    public void OtherWordsLeaveNoNumbers() => Assert.Empty(MailFactsRule.Numbers("near=a,b", "near"));

    [Fact]
    public void ALongNumberKeepsAndClears()
    {
        string data = MailFactsRule.SetLong("x=1", "at", 9_000_000_000L);
        Assert.Equal(9_000_000_000L, MailFactsRule.Long(data, "at"));
        Assert.Equal(0L, MailFactsRule.Long(MailFactsRule.SetLong(data, "at", 0), "at"));
        Assert.Equal(new[] { "1" }, MailFactsRule.Get(data, "x"));
    }
}
