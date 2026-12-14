using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class TownShopRuleTests
{
    [Fact]
    public void AboutOneTownInThreeKeepsTheShop()
    {
        int kept = 0;
        for (int id = 0; id < 30000; id++)
            if (TownShopRule.Keeps(id, "PhobosTownShop_RadioDealer", 3)) kept++;
        // A third of 30,000, within a few per cent.
        Assert.InRange(kept, 9500, 10500);
    }

    [Fact]
    public void ATownsAnswerNeverChanges()
    {
        for (int id = 0; id < 200; id++)
            Assert.Equal(TownShopRule.Keeps(id, "PhobosTownShop_RadioDealer", 3), TownShopRule.Keeps(id, "PhobosTownShop_RadioDealer", 3));
        // The hash is fixed, not the runtime's string hash: this value must hold on every machine and in every run.
        Assert.Equal(0x811C9DC5u, TownShopRule.StableHash(""));
        Assert.Equal(0xE40C292Cu, TownShopRule.StableHash("a"));
    }

    [Fact]
    public void TwoShopsPickDifferentTowns()
    {
        int same = 0;
        for (int id = 0; id < 3000; id++)
            if (TownShopRule.Keeps(id, "PhobosTownShop_RadioDealer", 3) && TownShopRule.Keeps(id, "PhobosTownShop_Other", 3)) same++;
        // Independent picks share about one town in nine.
        Assert.InRange(same, 250, 420);
    }

    [Fact]
    public void OneInOneIsEveryTown()
    {
        Assert.True(TownShopRule.Keeps(12345, "x", 1));
        Assert.True(TownShopRule.Keeps(-7, "x", 0));
    }
}
