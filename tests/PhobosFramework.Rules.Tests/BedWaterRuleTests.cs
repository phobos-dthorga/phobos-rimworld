using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class BedWaterRuleTests
{
    const float Below = 0.75f;

    [Theory]
    [InlineData(1f)]
    [InlineData(0.9f)]
    [InlineData(0.75f)]
    public void NobodyAboveTheMarkIsGivenADrink(float level) => Assert.Equal(0f, BedWaterRule.Drink(level, Below, contaminated: false));

    [Theory]
    [InlineData(0.74f, 0.26f)]
    [InlineData(0.2f, 0.8f)]
    [InlineData(0f, 1f)]
    public void ADrinkGoesBackToFull(float level, float drink) => Assert.Equal(drink, BedWaterRule.Drink(level, Below, contaminated: false), 3);

    [Fact]
    public void ContaminatedWaterIsForTheParchedAlone()
    {
        Assert.Equal(0f, BedWaterRule.Drink(0.05f, Below, contaminated: true));
        Assert.Equal(1f, BedWaterRule.Drink(0f, Below, contaminated: true));
    }

    [Fact]
    public void ANightInBedIsAFewDrinksAndUnderTwoLitres()
    {
        // Dubs' usual 1.6 thirsts a day, eight hours of 24, looked at every 250 ticks of 60,000.
        float level = 0.8f, litres = 0f;
        int drinks = 0;
        for (int look = 0; look < 80; look++)
        {
            level -= 1.6f / 240f;
            float drink = BedWaterRule.Drink(level, Below, contaminated: false);
            if (drink <= 0f) continue;
            drinks++;
            level += drink;
            litres += BedWaterRule.Litres(drink, 1.5f);
        }
        Assert.InRange(drinks, 2, 3);
        Assert.InRange(litres, 0.5f, 1.2f);
        Assert.True(level >= Below);
    }

    [Fact]
    public void ADrinkTakesItsShareOfTheLitres() => Assert.Equal(0.375f, BedWaterRule.Litres(0.25f, 1.5f), 4);
}

public class SteadyLookRuleTests
{
    [Fact]
    public void EveryPlaceHasOneTurnARound()
    {
        const int things = 613;
        var turns = new int[things];
        for (int tick = 1000; tick < 1000 + SteadyLookRule.Round; tick++)
        {
            for (int i = SteadyLookRule.First(tick); i < things; i += SteadyLookRule.Round) turns[i]++;
        }
        Assert.All(turns, t => Assert.Equal(1, t));
    }
}
