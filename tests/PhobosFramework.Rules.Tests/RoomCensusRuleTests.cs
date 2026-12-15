using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class RoomCensusRuleTests
{
    [Fact]
    public void TheCensusCountsByEffectAndWeighsEverything()
    {
        RoomCensus census = RoomCensusRule.Sum(new[]
        {
            new CensusPart(Berths: 2, MassKg: 40f),                       // a double bed, any mod's
            new CensusPart(Bench: true, Cooking: true, WattsUsed: 350f, MassKg: 80f),
            new CensusPart(StoreCells: 2, MassKg: 30f),                   // a shelf
            new CensusPart(WattsMade: 1000f, Noise: 3f, MassKg: 200f),    // a generator
            new CensusPart(Person: true, MassKg: 60f),
            new CensusPart(MassKg: 5f),                                   // a sculpture: no figure
        });
        Assert.Equal(2, census.Berths);
        Assert.Equal(1, census.Benches);
        Assert.Equal(1, census.CookingBenches);
        Assert.Equal(2, census.StoreCells);
        Assert.Equal(1000f, census.WattsMade);
        Assert.Equal(350f, census.WattsUsed);
        Assert.Equal(650f, census.WattsSpare);
        Assert.Equal(3f, census.Noise);
        Assert.Equal(1, census.People);
        Assert.Equal(1, census.NoFigure);
        Assert.Equal(415f, census.MassKg);
    }

    [Fact]
    public void TheCensusCountsFoodAndWhoEatsIt()
    {
        RoomCensus census = RoomCensusRule.Sum(new[]
        {
            new CensusPart(Nutrition: 9f, MassKg: 4f),                    // ten meals
            new CensusPart(Feed: 6f, MassKg: 15f),                        // hay
            new CensusPart(Person: true, FoodPerDay: 1.6f, MassKg: 60f),
            new CensusPart(Person: true, FoodPerDay: 1.4f, MassKg: 55f),
            new CensusPart(Animal: true, FoodPerDay: 3f, MassKg: 300f),   // a cow
        });
        Assert.Equal(9f, census.Nutrition);
        Assert.Equal(6f, census.Feed);
        Assert.Equal(2, census.People);
        Assert.Equal(1, census.Animals);
        Assert.Equal(3.0, census.DaysOfFood!.Value, 4);
        Assert.Equal(2.0, census.DaysOfFeed!.Value, 4);
        Assert.Equal(0, census.NoFigure);
        Assert.Null(RoomCensusRule.Sum(new[] { new CensusPart(Nutrition: 5f) }).DaysOfFood);
    }

    [Fact]
    public void AnEmptyRoomCountsNothing()
    {
        Assert.Equal(default(RoomCensus), RoomCensusRule.Sum(new CensusPart[0]));
    }

    [Fact]
    public void ANegativeFigureIsLeftOut()
    {
        RoomCensus census = RoomCensusRule.Sum(new[] { new CensusPart(Berths: -1, StoreCells: 3, MassKg: -2f) });
        Assert.Equal(0, census.Berths);
        Assert.Equal(3, census.StoreCells);
        Assert.Equal(0f, census.MassKg);
    }

    [Fact]
    public void APowerCompsNegativeDrawIsWattsMade()
    {
        Assert.Equal((1000f, 0f), RoomCensusRule.Watts(-1000f));
        Assert.Equal((0f, 250f), RoomCensusRule.Watts(250f));
        Assert.Equal((0f, 0f), RoomCensusRule.Watts(0f));
    }
}
