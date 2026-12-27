using System;
using System.Collections.Generic;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>What a settlement names on the trade net, with a stack in its shop that cannot be read (test row 916's fault of 27 Dec 2026).</summary>
public class TradeNetRuleTests
{
    /// <summary>A stack: its name and worth, either of them null where asking for it throws, as an empty crate's name does.</summary>
    sealed record Stack(string Id, float? Worth, string? Name);

    static readonly Stack Steel = new("steel", 200, "steel"), Rifle = new("rifle", 900, "rifle"), Cloth = new("cloth", 60, "cloth"), Corn = new("corn", 60, "corn"),
        EmptyCrate = new("crate", 1200, null), NoPrice = new("relic", null, "relic");

    static (List<string> Names, List<string> Unreadable) Ask(int most, params Stack[] shop)
    {
        var unreadable = new List<string>();
        List<string> names = TradeNetRule.Costliest(shop, most, static stack => stack.Worth ?? throw new NullReferenceException(),
            static stack => stack.Name ?? throw new NullReferenceException(), (stack, _) => unreadable.Add(stack.Id));
        return (names, unreadable);
    }

    [Fact]
    public void TheCostliestAreNamedFirst()
    {
        (List<string> names, List<string> unreadable) = Ask(2, Cloth, Steel, Rifle);
        Assert.Equal(new[] { "rifle", "steel" }, names);
        Assert.Empty(unreadable);
    }

    [Fact]
    public void EqualsKeepTheShopsOrder() => Assert.Equal(new[] { "cloth", "corn" }, Ask(3, Cloth, Corn).Names);

    [Fact]
    public void ACrateWithNoNameGivesItsPlaceToTheNext()
    {
        (List<string> names, List<string> unreadable) = Ask(2, Cloth, EmptyCrate, Steel, Rifle);
        Assert.Equal(new[] { "rifle", "steel" }, names);
        Assert.Equal(new[] { "crate" }, unreadable);
    }

    [Fact]
    public void AStackWithNoPriceIsPassedOver()
    {
        (List<string> names, List<string> unreadable) = Ask(3, NoPrice, Steel);
        Assert.Equal(new[] { "steel" }, names);
        Assert.Equal(new[] { "relic" }, unreadable);
    }

    [Fact]
    public void AShopOfNothingReadableNamesNothing()
    {
        (List<string> names, List<string> unreadable) = Ask(3, EmptyCrate, NoPrice);
        Assert.Empty(names);
        Assert.Equal(new[] { "relic", "crate" }, unreadable);
    }

    [Fact]
    public void NoNameIsAskedForThatIsNotNeeded()
    {
        // The crate is worth least here, so the two others are named and it is never asked.
        (List<string> names, List<string> unreadable) = Ask(2, Steel, Rifle, EmptyCrate with { Worth = 1 });
        Assert.Equal(new[] { "rifle", "steel" }, names);
        Assert.Empty(unreadable);
        Assert.Empty(Ask(0, Steel, NoPrice).Unreadable);
    }
}
