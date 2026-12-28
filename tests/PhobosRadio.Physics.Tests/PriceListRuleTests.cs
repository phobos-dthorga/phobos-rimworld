using System;
using System.Collections.Generic;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>A town's list of what it sells, with a stack in its shop that cannot be read.</summary>
public class PriceListRuleTests
{
    /// <summary>A stack: what it is and what is asked for it, either of them null where asking throws, as an empty crate throws at what is in it.</summary>
    sealed record Stack(string Id, string? Good, float? Asks, int Count);

    static readonly Stack Steel = new("steel1", "steel", 2, 75), MoreSteel = new("steel2", "steel", 2, 50), Rifle = new("rifle1", "rifle", 300, 1),
        WornRifle = new("rifle2", "rifle", 180, 1), EmptyCrate = new("crate", null, 900, 1), NoPrice = new("rifle3", "rifle", null, 1);

    static (List<(string Good, float Price, int Count)> Lines, List<string> Unreadable) List(int most, params Stack[] shop)
    {
        var unreadable = new List<string>();
        List<(string, float, int)> lines = PriceListRule.Sells(shop, most, static stack => stack.Good ?? throw new InvalidOperationException(),
            static stack => stack.Asks ?? throw new NullReferenceException(), static stack => stack.Count, (stack, _) => unreadable.Add(stack.Id));
        return (lines, unreadable);
    }

    [Fact]
    public void AGoodIsOneLineAtItsLeastPrice()
    {
        var (lines, unreadable) = List(10, Steel, Rifle, MoreSteel, WornRifle);
        // Two rifles at 180 are worth 360 together, 125 steel at 2 are worth 250.
        Assert.Equal(new[] { ("rifle", 180f, 2), ("steel", 2f, 125) }, lines);
        Assert.Empty(unreadable);
    }

    [Fact]
    public void AnEmptyCrateCostsOnlyItself()
    {
        var (lines, unreadable) = List(10, EmptyCrate, Steel);
        Assert.Equal(new[] { ("steel", 2f, 75) }, lines);
        Assert.Equal(new[] { "crate" }, unreadable);
    }

    [Fact]
    public void AGoodKeepsItsLineWhenOneOfItsStacksHasNoPrice()
    {
        var (lines, unreadable) = List(10, NoPrice, Rifle);
        Assert.Equal(new[] { ("rifle", 300f, 1) }, lines);
        Assert.Equal(new[] { "rifle3" }, unreadable);
    }

    [Fact]
    public void OnlySoManyLinesAreKept() => Assert.Equal(new[] { ("rifle", 300f, 1) }, List(1, Steel, Rifle).Lines);

    [Fact]
    public void AShopOfNothingReadableHasNoLines() => Assert.Empty(List(10, EmptyCrate, NoPrice).Lines);
}
