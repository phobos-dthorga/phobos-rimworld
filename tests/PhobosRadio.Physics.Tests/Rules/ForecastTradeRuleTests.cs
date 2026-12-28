using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class ForecastTradeRuleTests
{
    [Fact]
    public void AFullStationSeesADayAheadNearAndHalfThatFar()
    {
        double[] full = ForecastRule.Skills(barometer: true, screen: 1);
        Assert.Equal(24, ForecastTradeRule.HorizonHours(full));
        Assert.True(ForecastTradeRule.Sees(full, 20, tiles: 8));
        Assert.False(ForecastTradeRule.Sees(full, 20, tiles: 30));
        Assert.True(ForecastTradeRule.Sees(full, 11, tiles: 30));
        // A barometer alone sees only the first hours.
        int glass = ForecastTradeRule.HorizonHours(ForecastRule.Skills(barometer: true, screen: 0));
        Assert.InRange(glass, 6, 9);
    }

    [Fact]
    public void TheFeeIsByPeopleHeldToTheTownsMeans()
    {
        Assert.Equal(120, ForecastTradeRule.Fee(120, savings: 5000));
        Assert.Equal(30, ForecastTradeRule.Fee(120, savings: 300));
        // Under the least, the town pays in goodwill.
        Assert.Equal(0, ForecastTradeRule.Fee(120, savings: 50));
    }

    [Fact]
    public void TheRecordHoldsEachWordToWhatCame()
    {
        var sub = new ForecastSubscription();
        ForecastTradeRule.Record(sub, ForecastTold.Frost, frosted: true);
        ForecastTradeRule.Record(sub, ForecastTold.Frost, frosted: false);
        ForecastTradeRule.Record(sub, ForecastTold.Calm, frosted: true);
        ForecastTradeRule.Record(sub, ForecastTold.Calm, frosted: false);
        ForecastTradeRule.Record(sub, ForecastTold.Silent, frosted: true);
        Assert.Equal(1, sub.hits);
        Assert.Equal(2, sub.misses);
    }

    [Fact]
    public void ATownEndsItForMissesOrForASecondYearOfNothingSaved()
    {
        var sub = new ForecastSubscription { since = 5501, hits = 1, misses = 3 };
        Assert.Equal("misses", ForecastTradeRule.Ends(sub, 5501));
        sub = new ForecastSubscription { since = 5501 };
        Assert.Null(ForecastTradeRule.Ends(sub, 5501));
        Assert.Equal("nothing-saved", ForecastTradeRule.Ends(sub, 5502));
        sub.savedLast = 40;
        Assert.Null(ForecastTradeRule.Ends(sub, 5502));
        ForecastTradeRule.NewYear(sub, 5503, 90);
        Assert.Equal(0, sub.savedLast);
        Assert.Equal(90, sub.fee);
        Assert.Equal(5503, sub.paidFor);
    }

    [Fact]
    public void ASubscriptionIsKeptThroughASave()
    {
        var sub = new ForecastSubscription { town = 42, since = 5501, paidFor = 5502, fee = 75, savedNow = 12.5, savedLast = 30, hits = 4, misses = 1 };
        ForecastSubscription back = ForecastSubscription.Parse(sub.ToLine())!;
        Assert.Equal(sub.ToLine(), back.ToLine());
        Assert.Null(ForecastSubscription.Parse("nonsense"));
    }

    [Fact]
    public void AWarnedFrostCostsHalfAndItsSavingIsMeasuredInSilver()
    {
        var f = new EconomyFigures();
        var warned = new EconomyPlace { key = "t1" };
        var unwarned = new EconomyPlace { key = "t2" };
        for (int day = 0; day < 14; day++)
        {
            warned.now.Day(15f, 15f, f);
            unwarned.now.Day(15f, 15f, f);
        }
        // A hard frost night: -8 by day, -15 at night, half the crop's lines passed.
        float killed = warned.now.Day(15f, -8f, f, warned: true);
        unwarned.now.Day(15f, -8f, f);
        Assert.True(killed > 0.4f);
        Assert.Equal(warned.now.frostLost * 2, unwarned.now.frostLost, 6);
        Assert.Equal(warned.now.frostLost, warned.now.frostSaved, 6);
        warned.now.blight = unwarned.now.blight = 15;
        double a = warned.Turn(100, f, new Dictionary<int, double>());
        double b = unwarned.Turn(100, f, new Dictionary<int, double>());
        Assert.True(a > b);
        Assert.Equal(a - b, warned.frostSavedSilver, 3);
        Assert.Equal(0, unwarned.frostSavedSilver);
    }
}
