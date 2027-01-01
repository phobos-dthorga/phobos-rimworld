using System;
using System.Collections.Generic;
using Phobos.Industry.Rules;
using Xunit;

namespace Phobos.Industry.Rules.Tests;

/// <summary>What a hall of the colony's own takes from its store: world industry IN55 to IN57 and IN63.</summary>
public class HallStoreRuleTests
{
    static readonly HallNeed Steel = new("Steel", 40, 1.9, 0.5), Plasteel = new("Plasteel", 40, 9.0, 0.25), Cloth = new("Cloth", 10, 1.5, 0.026);

    static Func<string, int> Have(params (string Good, int Count)[] store) => good =>
    {
        foreach ((string each, int count) in store)
            if (each == good) return count;
        return 0;
    };

    [Fact]
    public void It_uses_the_cheapest_it_has_enough_of()
    {
        IReadOnlyList<IReadOnlyList<HallNeed>> helmet = new[] { new[] { Plasteel, Steel } };
        Assert.Equal("Steel", HallStoreRule.Pick(helmet, Have(("Steel", 130), ("Plasteel", 500)))!.Takes[0].Good);
        Assert.Equal(3, HallStoreRule.Pick(helmet, Have(("Steel", 130), ("Plasteel", 500)))!.Fed);
        Assert.Equal("Plasteel", HallStoreRule.Pick(helmet, Have(("Steel", 39), ("Plasteel", 500)))!.Takes[0].Good);
        Assert.Null(HallStoreRule.Pick(helmet, Have(("Steel", 39), ("Plasteel", 39))));
    }

    [Fact]
    public void Two_ingredients_never_take_the_same_pieces_twice()
    {
        HallNeed some = Steel with { Each = 10 };
        IReadOnlyList<IReadOnlyList<HallNeed>> both = new[] { new[] { some, Cloth with { Each = 30 } }, new[] { Steel } };
        HallBatch batch = HallStoreRule.Pick(both, Have(("Steel", 105)))!;
        Assert.Equal(2, batch.Fed);
        Assert.Equal(50 * 1.9, batch.Worth, 6);
        // Forty pieces are enough for either alone, never for both.
        Assert.Null(HallStoreRule.Pick(both, Have(("Steel", 45))));
        Assert.Equal("Cloth", HallStoreRule.Pick(both, Have(("Steel", 45), ("Cloth", 30)))!.Takes[0].Good);
    }

    [Fact]
    public void The_ingredient_with_one_choice_is_served_first()
    {
        IReadOnlyList<IReadOnlyList<HallNeed>> both = new[] { new[] { Cloth, Steel }, new[] { Cloth with { Each = 15 } } };
        HallBatch batch = HallStoreRule.Pick(both, Have(("Cloth", 20), ("Steel", 40)))!;
        Assert.Equal(new[] { "Steel", "Cloth" }, new[] { batch.Takes[0].Good, batch.Takes[1].Good });
    }

    [Fact]
    public void What_it_would_take_asks_no_store()
    {
        Assert.Equal("Steel", HallStoreRule.Cheapest(new[] { new[] { Plasteel, Steel } })!.Takes[0].Good);
        Assert.Null(HallStoreRule.Cheapest(new[] { new[] { Steel }, Array.Empty<HallNeed>() }));
    }

    [Fact]
    public void Goods_that_go_in_make_room_for_what_comes_out()
    {
        Assert.Equal(int.MaxValue, HallStoreRule.Room(0.0, 20.0, 3.0));
        Assert.Equal(4, HallStoreRule.Room(10.0, 1.0, 3.5));
        Assert.Equal(0, HallStoreRule.Room(0.0, 1.0, 3.5));
        Assert.Equal(600.0, HallStoreRule.RoomForInputs(3000.0, 1400.0, 2000.0), 6);
        Assert.Equal(200.0, HallStoreRule.RoomForInputs(3000.0, 1400.0, 2800.0), 6);
        Assert.Equal(0.0, HallStoreRule.RoomForInputs(3000.0, 2100.0, 2100.0), 6);
    }

    [Fact]
    public void It_makes_until_it_has_as_many_as_it_should_keep()
    {
        Assert.Equal(int.MaxValue, HallStoreRule.Until(0, 50, 1));
        Assert.Equal(3, HallStoreRule.Until(10, 1, 4));
        Assert.Equal(0, HallStoreRule.Until(10, 10, 4));
        Assert.Equal(0, HallStoreRule.Until(10, 12, 1));
    }
}
