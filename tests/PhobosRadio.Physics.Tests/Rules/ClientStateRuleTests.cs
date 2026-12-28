using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class ClientStateRuleTests
{
    static readonly ClientFigures C = new();

    static LoyaltyFacts Facts(double asked = 0, double output = 1000, int towns = 1, int boom = 0, int hard = 0, bool sameIdeo = false, int? social = null,
        int goodwill = 0, int razed = 0, double years = 0, int answered = 0, int ignored = 0) =>
        new(asked, output, towns, boom, hard, sameIdeo, social, goodwill, razed, years, answered, ignored);

    [Fact]
    public void ANewClientWithNothingForOrAgainstItStartsAtTheBase() => Assert.Equal(C.loyaltyBase, ClientStateRule.Loyalty(ClientStateRule.Parts(Facts(), C), C));

    [Fact]
    public void AskingAYearsWholeOutputCostsTheWholeBurden() => Assert.Equal(-C.burdenAtWholeOutput, ClientStateRule.Parts(Facts(asked: 1000), C).Burden, 3);

    [Fact]
    public void TheBurdenStopsAtTwiceAYearsOutput() => Assert.Equal(-2f * C.burdenAtWholeOutput, ClientStateRule.Parts(Facts(asked: 5000), C).Burden, 3);

    [Fact]
    public void AskingOfAClientThatMakesNothingIsTheWholeBurdenTwice() =>
        Assert.Equal(-2f * C.burdenAtWholeOutput, ClientStateRule.Parts(Facts(asked: 10, output: 0), C).Burden, 3);

    [Fact]
    public void ProsperityIsAShareOfItsTowns()
    {
        // One town of two in hard times: half the hard-times part.
        Assert.Equal(C.prosperityHard / 2f, ClientStateRule.Parts(Facts(towns: 2, hard: 1), C).Prosperity, 3);
        Assert.Equal(C.prosperityBoom, ClientStateRule.Parts(Facts(towns: 3, boom: 3), C).Prosperity, 3);
    }

    [Fact]
    public void AColonistGovernorsSocialAndASharedIdeologyAreKinship() =>
        Assert.Equal(C.kinshipSameIdeo + 12 * C.kinshipPerSocial, ClientStateRule.Parts(Facts(sameIdeo: true, social: 12), C).Kinship, 3);

    [Fact]
    public void ALocalLeaderAddsNoKinshipOfTheirOwn() => Assert.Equal(0f, ClientStateRule.Parts(Facts(social: null), C).Kinship);

    [Fact]
    public void RazedTownsCostNoMoreThanTheMost() => Assert.Equal(C.nameRazedMost, ClientStateRule.Parts(Facts(razed: 30), C).Name, 3);

    [Fact]
    public void GoodwillIsPartOfTheColonysName() => Assert.Equal(100 * C.nameGoodwill, ClientStateRule.Parts(Facts(goodwill: 100), C).Name, 3);

    [Fact]
    public void TimeAddsUpToItsMost()
    {
        Assert.Equal(2 * C.timePerYear, ClientStateRule.Parts(Facts(years: 2), C).Time, 3);
        Assert.Equal(C.timeMost, ClientStateRule.Parts(Facts(years: 40), C).Time, 3);
    }

    [Fact]
    public void LoyaltyStaysBetweenNoughtAndAHundred()
    {
        Assert.Equal(0f, ClientStateRule.Loyalty(ClientStateRule.Parts(Facts(asked: 5000, towns: 1, hard: 1, goodwill: -100, razed: 9, ignored: 5), C), C));
        Assert.Equal(100f, ClientStateRule.Loyalty(ClientStateRule.Parts(Facts(boom: 1, sameIdeo: true, social: 20, goodwill: 100, years: 10, answered: 5), C), C));
    }

    [Theory]
    [InlineData(20f, 0f)]
    [InlineData(10f, 0f)]
    [InlineData(60f, 0.5f)]
    [InlineData(100f, 1f)]
    public void AsksGrowWithLoyaltyFromItsLeast(float loyalty, float share) => Assert.Equal(share, ClientStateRule.AskShare(loyalty, C), 3);

    [Fact]
    public void GoodsAlreadyAskedForComeOffTheYearsShare() =>
        // Full loyalty, 1000 a year: half of it, 500, less 200 asked.
        Assert.Equal(300.0, ClientStateRule.GoodsLeft(100f, 1000, 200, C), 3);

    [Fact]
    public void NoGoodsAreLeftOnceTheShareIsAsked() => Assert.Equal(0.0, ClientStateRule.GoodsLeft(100f, 1000, 900, C));

    [Fact]
    public void PeopleLentComeOffThoseItWillLend()
    {
        // 100 people at full loyalty: a tenth, 10; four already lent.
        Assert.Equal(6, ClientStateRule.PeopleLendable(100f, 100, 4, C));
        Assert.Equal(0, ClientStateRule.PeopleLendable(100f, 100, 40, C));
    }

    [Theory]
    [InlineData(1, 102.0)]
    [InlineData(0, 101.0)]
    [InlineData(-1, 100.0)]
    public void PeopleGrowByTheirTimes(int verdict, double expected) => Assert.Equal(expected, ClientStateRule.Grown(100, verdict, C), 6);

    [Fact]
    public void TeachingGrowsWithIntellectual() => Assert.Equal(C.teachBase + 10 * C.teachPerIntellectual, ClientStateRule.TeachPerDay(10, C), 3);

    [Fact]
    public void ATierNeedsEverythingItAsksFor()
    {
        static bool All(string _) => true;
        static bool None(string _) => false;
        ClientTierFigures medieval = C.tiers[1];
        Assert.Equal(1, ClientStateRule.TierReached(0, medieval.towns, medieval.people, medieval.taught, All, C));
        Assert.Equal(0, ClientStateRule.TierReached(0, medieval.towns, medieval.people, medieval.taught, None, C));
        Assert.Equal(0, ClientStateRule.TierReached(0, medieval.towns, medieval.people - 1, medieval.taught, All, C));
        Assert.Equal(0, ClientStateRule.TierReached(0, medieval.towns, medieval.people, medieval.taught - 1f, All, C));
    }

    [Fact]
    public void TiersClimbAsFarAsTheyAreMetAndAreNeverLost()
    {
        static bool All(string _) => true;
        Assert.Equal(C.tiers.Count - 1, ClientStateRule.TierReached(0, 99, 99999, 99999f, All, C));
        // A client that lost its towns keeps what it learned.
        Assert.Equal(3, ClientStateRule.TierReached(3, 0, 0, 0f, All, C));
    }

    [Fact]
    public void AFoundingNeedsPeopleFoodAndStuff()
    {
        float food = ClientStateRule.FoodNeeded(3, C);
        Assert.Equal(FoundingShort.None, ClientStateRule.Short(3, food, C.foundingMaterialLeast, C));
        Assert.Equal(FoundingShort.People, ClientStateRule.Short(1, food, C.foundingMaterialLeast, C));
        Assert.Equal(FoundingShort.Food | FoundingShort.Material, ClientStateRule.Short(3, food - 1f, C.foundingMaterialLeast - 1, C));
    }

    [Fact]
    public void FoodIsAQuadrumsForEachWhoStays() => Assert.Equal(3 * C.foundingFoodDays * C.nutritionPerDay, ClientStateRule.FoodNeeded(3, C), 3);

    [Fact]
    public void GoodsShareTheWorthEvenlyByValue()
    {
        // 300 silver over the two kinds with a price: 150 each, as whole pieces; the kind with no price gets none.
        Assert.Equal(new[] { 75, 15, 0 }, ClientStateRule.Split(300, new[] { 2f, 10f, 0f }));
    }

    [Fact]
    public void NothingSplitsIntoNothing()
    {
        Assert.Equal(new[] { 0, 0 }, ClientStateRule.Split(500, new[] { 0f, 0f }));
        Assert.Equal(new[] { 0, 0 }, ClientStateRule.Split(0, new[] { 2f, 3f }));
        Assert.Equal(new[] { 33, 0 }, ClientStateRule.Split(100, new[] { 3f, 0f }));
    }
    [Fact]
    public void AStruckTownCallsForMedicineByItsPeople()
    {
        var c = new ClientFigures();
        Assert.Equal(3, ClientStateRule.CallMedicine(10, c));
        Assert.Equal(5, ClientStateRule.CallMedicine(100, c));
    }

    [Fact]
    public void HardTimesCallForDaysOfFood()
    {
        var c = new ClientFigures();
        Assert.Equal(40 * 5 * 1.6f, ClientStateRule.CallFood(40, c), 3);
        Assert.Equal(0f, ClientStateRule.CallFood(-3, c));
    }

    [Fact]
    public void ProtectionCountsOnlyTheYearsRemembered()
    {
        var c = new ClientFigures();
        const int year = 3600000;
        var calls = new List<(int, float)> { (0, 1f), (5 * year, 1f), (5 * year + 10, 0.5f), (5 * year + 20, -1f) };
        (double answered, double ignored) = ClientStateRule.Protection(calls, 6 * year, year, c);
        Assert.Equal(1.5, answered, 6);
        Assert.Equal(1.0, ignored, 6);
    }

    [Fact]
    public void AnsweredAndIgnoredCallsMoveProtection()
    {
        var c = new ClientFigures();
        var facts = new LoyaltyFacts(0, 0, 1, 0, 0, false, null, 0, 0, 0, 1.5, 1);
        Assert.Equal(1.5f * c.protectionAnswered + c.protectionIgnored, ClientStateRule.Parts(facts, c).Protection, 3);
    }

    [Fact]
    public void ARiderIsFasterOnRoads()
    {
        var c = new ClientFigures();
        Assert.Equal(10 * c.riderTicksPerTile, ClientStateRule.RiderTicks(10, 1f, c));
        Assert.True(ClientStateRule.RiderTicks(10, 0.75f, c) < ClientStateRule.RiderTicks(10, 1f, c));
        Assert.Equal(0, ClientStateRule.RiderTicks(-1, 1f, c));
    }

    [Fact]
    public void AWorkIsBuiltAtItsTownsPace()
    {
        var c = new ClientFigures();
        Assert.Equal(10.0, ClientStateRule.WorkDaysLeft(100, 0, 100, c), 6);
        Assert.Equal(5.0, ClientStateRule.WorkDaysLeft(100, 50, 100, c), 6);
        Assert.Equal(0.0, ClientStateRule.WorkDaysLeft(100, 120, 100, c), 6);
        Assert.True(double.IsPositiveInfinity(ClientStateRule.WorkDaysLeft(100, 0, 0, c)));
    }

    [Fact]
    public void BarracksAndImmigrationAddToTheShare()
    {
        var c = new ClientFigures();
        Assert.Equal(10, ClientStateRule.PeopleLendable(100f, 100, 0, c));
        Assert.Equal(15, ClientStateRule.PeopleLendable(100f, 100, 0, c, extra: 5));
        Assert.Equal(103.0, ClientStateRule.Grown(100, 0, c, extra: 0.02f), 6);
    }
}
