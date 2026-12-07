using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>MA21 of radio-mail-answers.md: odds over a season, rolled once a day.</summary>
public class DailyChanceRuleTests
{
    [Fact]
    public void DaysOfTheDailyChanceAddUpToTheOdds()
    {
        float day = DailyChanceRule.Daily(0.5f, 15);
        Assert.Equal(0.5, 1 - Math.Pow(1 - day, 15), 5);
    }

    [Fact]
    public void NoOddsOrNoDaysIsNever_AndCertainIsEveryDay()
    {
        Assert.Equal(0f, DailyChanceRule.Daily(0f, 15));
        Assert.Equal(0f, DailyChanceRule.Daily(0.5f, 0));
        Assert.Equal(1f, DailyChanceRule.Daily(1f, 15));
        Assert.Equal(0.3f, DailyChanceRule.Daily(0.3f, 1), 5);
    }
}
