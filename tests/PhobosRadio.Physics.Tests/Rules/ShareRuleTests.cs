using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class ShareRuleTests
{
    static readonly ShareFigures F = new();
    static readonly EconomyFigures E = new();

    static ShareListing Steady(double output = 500, int quadrums = 8)
    {
        var listing = new ShareListing { key = "t1" };
        for (int i = 0; i < quadrums; i++) listing.Turn(output, output, 0, F);
        return listing;
    }

    [Fact]
    public void AShareStartsAtItsStartingPriceAndASteadyTownKeepsIt()
    {
        ShareListing listing = Steady();
        Assert.All(listing.prices, price => Assert.Equal(10, price, 3));
        // 500 made, 400 lived on: 100 left over a quadrum, 400 a year, at 4 in 100: 10,000 silver in 1,000 shares.
        Assert.Equal(1000, listing.shares, 3);
    }

    [Theory]
    [InlineData(0.05, 9.4)]  // One strike: 94 of 100 in the record's table.
    [InlineData(0.20, 7.5)]  // Four strikes in one quadrum: 75.
    [InlineData(0.50, 7.5)]  // A nuclear burst: 75, since a quadrum has no more to lose.
    [InlineData(0.30, 7.5)]  // Taken by another faction: 75.
    public void NewsTakesOffWhatTheEconomySaysItCosts(double damage, double price)
    {
        ShareListing listing = Steady();
        double worth = listing.Worth(ShareRule.NewsLoss(damage, 500, F), F);
        Assert.Equal(price, ShareRule.Price(worth, listing.shares), 1);
    }

    [Fact]
    public void ASmallFallInOutputIsALargeFallInWhatIsLeftOver()
    {
        // A tenth less made is half of what is left over: a quadrum's price falls an eighth.
        Assert.Equal(50, ShareRule.Leftover(450, 500, F), 3);
        ShareListing listing = Steady();
        listing.Turn(450, 500, (int)EconomyCause.PoorHarvest, F);
        Assert.Equal(8.75, listing.Last, 3);
        Assert.Equal((int)EconomyCause.PoorHarvest, listing.causes[^1]);
    }

    [Fact]
    public void ATownThatMakesLessThanItLivesOnHasNothingLeftOverNeverLess()
    {
        Assert.Equal(0, ShareRule.Leftover(300, 500, F));
        var listing = new ShareListing { key = "t2" };
        listing.Turn(0, 0, 0, F);
        Assert.Equal(0, listing.shares);
        Assert.Equal(0, listing.Last);
        listing.Turn(500, 500, 0, F);
        Assert.Equal(10, listing.Last, 3);
    }

    [Fact]
    public void BuyingAndSellingAtOnceLosesTheExchangesPart()
    {
        int count = ShareRule.CanBuy(1000, 10, F);
        Assert.Equal(95, count);
        int cost = ShareRule.CostToBuy(count, 10, F);
        Assert.InRange(cost, 1, 1000);
        Assert.True(ShareRule.FromSelling(count, 10, F) < cost);
        Assert.Equal(0, ShareRule.CanBuy(1000, 0, F));
        Assert.Equal(0, ShareRule.CanBuy(-5, 10, F));
    }

    [Fact]
    public void APoorTownBuysBackOnlyWhatItHasSilverFor()
    {
        Assert.Equal(10, ShareRule.CanPayFor(50, 10, 95, F));
        Assert.Equal(50, ShareRule.CanPayFor(50, 10, 10_000, F));
        Assert.Equal(0, ShareRule.CanPayFor(50, 10, 0, F));
        Assert.True(ShareRule.FromSelling(10, 10, F) <= 95);
        // Shares worth nothing cost a town nothing to take back.
        Assert.Equal(50, ShareRule.CanPayFor(50, 0, 0, F));
    }

    [Fact]
    public void AYearsPayoutsOnASteadyTownAreTheYearlyRate()
    {
        ShareListing listing = Steady();
        double year = 4 * ShareRule.Payout(100, listing.Leftover, listing.shares);
        Assert.Equal(0.04 * 100 * listing.Last, year, 3);
        Assert.Equal(0, ShareRule.Payout(100, 50, 0));
    }

    [Fact]
    public void AMarketOpenedInAnOldGameHasAPast()
    {
        var outputs = new List<double> { 500, 500, 450, 500 };
        var causes = new List<EconomyCause> { EconomyCause.None, EconomyCause.None, EconomyCause.Frost, EconomyCause.None };
        var listing = new ShareListing { key = "t3" };
        listing.Open(outputs, causes, E, F);
        Assert.Equal(4, listing.prices.Count);
        Assert.Equal(10, listing.prices[0], 3);
        Assert.True(listing.prices[2] < listing.prices[1]);
        Assert.Equal((int)EconomyCause.Frost, listing.causes[2]);
    }

    [Fact]
    public void AListingComesBackFromItsLineAndABadLineNeverThrows()
    {
        ShareListing listing = Steady(612.5, 30);
        Assert.Equal(F.keepPrices, listing.prices.Count);
        ShareListing read = ShareListing.Parse(listing.ToLine())!;
        Assert.Equal(listing.key, read.key);
        Assert.Equal(listing.shares, read.shares, 2);
        Assert.Equal(listing.prices.Count, read.prices.Count);
        Assert.Equal(listing.prices.Count, read.causes.Count);
        Assert.Null(ShareListing.Parse(null));
        Assert.Null(ShareListing.Parse("nonsense"));
        Assert.NotNull(ShareListing.Parse("t4|x||a,b|"));
    }

    static FateFacts War(bool blood = false, bool canPay = true) => new(ShareFreeze.Hostile, ShareFate.Held, true, false, canPay, blood, 0, false);
    static FateFacts Taken(bool hostile = false, bool raider = false, double damage = 0, bool shortVault = false) =>
        new(ShareFreeze.Taken, ShareFate.Held, hostile, raider, true, false, damage, shortVault);

    static List<ShareFate> All(FateFacts facts) => System.Enum.GetValues<ShareFate>().Where(fate => ShareFates.Possible(fate, facts, F)).ToList();

    [Fact]
    public void AFateIsPossibleOnlyWhileItsFactsHold()
    {
        Assert.Equal(new[] { ShareFate.MayLeave }, All(War()));
        Assert.Empty(All(War(canPay: false)));
        Assert.Equal(new[] { ShareFate.Seized }, All(War(blood: true)));
        Assert.Equal(new[] { ShareFate.HonouredFull }, All(Taken()));
        Assert.Equal(new[] { ShareFate.HonouredFull, ShareFate.HonouredHalf }, All(Taken(damage: 0.5)));
        Assert.Equal(new[] { ShareFate.HonouredFull, ShareFate.HonouredHalf }, All(Taken(shortVault: true)));
        Assert.Equal(new[] { ShareFate.StruckOut }, All(Taken(hostile: true)));
        Assert.Contains(ShareFate.StruckOut, All(Taken(raider: true)));
        // Decided once is decided.
        Assert.Empty(All(War() with { Now = ShareFate.MayLeave }));
    }

    [Fact]
    public void PeaceThawsAndNewOwnersHonourAYearOnUnlessTheyAreTheEnemy()
    {
        Assert.Null(ShareFates.ByItself(War(), 40, F));
        Assert.Equal(ShareFate.HonouredFull, ShareFates.ByItself(War() with { Hostile = false }, 0, F));
        Assert.Null(ShareFates.ByItself(Taken(), 3, F));
        Assert.Equal(ShareFate.HonouredFull, ShareFates.ByItself(Taken(), 4, F));
        Assert.Null(ShareFates.ByItself(Taken(hostile: true), 9, F));
    }
}
