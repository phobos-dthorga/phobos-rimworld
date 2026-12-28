using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class RoomRoundTripRuleTests
{
    static PrintedThing Bed(int id = 1, int x = 2, int z = 3) => new(id, "Bed", x, z, 0, 1, 100, 2, false);

    [Fact]
    public void ARoomThatCameBackExactlyHasNoDifferences()
    {
        var room = new[] { Bed(), new PrintedThing(2, "MealSimple", 4, 4, 0, 7, 50, -1, false), new PrintedThing(3, "Human", 5, 5, 2, 1, 0, -1, true) };
        Assert.Empty(RoomRoundTripRule.Compare(room, room.Reverse()));
    }

    [Fact]
    public void ALostAThingFoundAndAMovedOneAreEachNamed()
    {
        var before = new[] { Bed(1), new PrintedThing(2, "MealSimple", 4, 4, 0, 7, 50, -1, false) };
        var after = new[] { Bed(1, x: 9), new PrintedThing(5, "Steel", 1, 1, 0, 10, 100, -1, false) };
        var differences = RoomRoundTripRule.Compare(before, after);
        Assert.Equal(new[] { RoundTripChange.Moved, RoundTripChange.Missing, RoundTripChange.Extra }, differences.Select(d => d.Change));
        Assert.Equal(new[] { 1, 2, 5 }, differences.Select(d => d.Id));
    }

    [Fact]
    public void AChangedStackOrQualityIsAChangeEvenWhereItAlsoMoved()
    {
        var before = new[] { new PrintedThing(2, "MealSimple", 4, 4, 0, 7, 50, -1, false) };
        var after = new[] { new PrintedThing(2, "MealSimple", 5, 4, 0, 6, 50, -1, false) };
        Assert.Equal(RoundTripChange.Changed, Assert.Single(RoomRoundTripRule.Compare(before, after)).Change);
    }

    [Fact]
    public void ATurnedThingHasMoved()
    {
        Assert.Equal(RoundTripChange.Moved, Assert.Single(RoomRoundTripRule.Compare(new[] { Bed() }, new[] { Bed() with { Rotation = 1 } })).Change);
    }

    [Fact]
    public void APrintIsOneLineOfThePlaceTripsFormat()
    {
        string line = RoomRoundTripRule.PrintLine("cabins: cabin of \"Osprey\"", 3, RoomRoundTripRule.Before, 120000,
            new[] { Bed(), new PrintedThing(9, "Human", 1, 1, 2, 1, 80, -1, true) });
        Assert.Equal("{\"format\": 1, \"place\": \"cabins: cabin of \\\"Osprey\\\"\", \"trip\": 3, \"taken\": \"before\", \"tick\": 120000, \"things\": ["
                     + "{\"id\": 1, \"def\": \"Bed\", \"cell\": [2, 3], \"turn\": 0, \"stack\": 1, \"hitPoints\": 100, \"quality\": 2, \"person\": false}, "
                     + "{\"id\": 9, \"def\": \"Human\", \"cell\": [1, 1], \"turn\": 2, \"stack\": 1, \"hitPoints\": 80, \"quality\": -1, \"person\": true}]}", line);
    }

    [Fact]
    public void APersonWhoCameBackWithoutTheirCoatOrWithNewHealthHasChanged()
    {
        var person = new PrintedThing(3, "Human", 5, 5, 2, 1, 0, -1, true, "Apparel_Parka#7 x1 hp 90", "drafted; needs Food 0.5");
        Assert.Empty(RoomRoundTripRule.Compare(new[] { person }, new[] { person }));
        Assert.Contains("Parka", Assert.Single(RoomRoundTripRule.Compare(new[] { person }, new[] { person with { Holds = "" } })).Detail);
        var undrafted = Assert.Single(RoomRoundTripRule.Compare(new[] { person }, new[] { person with { State = "needs Food 0.5" } }));
        Assert.Equal(RoundTripChange.Changed, undrafted.Change);
        Assert.Contains("drafted", undrafted.Detail);
    }

    [Fact]
    public void WhatAThingHoldsItsStateAndTheLayersAreWrittenWhereThereAreAny()
    {
        string line = RoomRoundTripRule.PrintLine("deck", 1, RoomRoundTripRule.After, 0,
            new[] { new PrintedThing(3, "Human", 5, 5, 2, 1, 0, -1, true, "Gun#7", "drafted") },
            layers: new[] { new KeyValuePair<string, string>("roofs", "-*4"), new KeyValuePair<string, string>("zones", "") });
        Assert.EndsWith("\"person\": true, \"holds\": \"Gun#7\", \"state\": \"drafted\"}], \"layers\": {\"roofs\": \"-*4\", \"zones\": \"\"}}", line);
    }

    [Fact]
    public void ALayerSharesOneWordAcrossCellsInARowAndKeepsTheirOrder()
    {
        Assert.Equal("Wood*3 Steel Wood", RoomRoundTripRule.Runs(new[] { "Wood", "Wood", "Wood", "Steel", "Wood" }));
        Assert.Equal("", RoomRoundTripRule.Runs(new string[0]));
        Assert.NotEqual(RoomRoundTripRule.Runs(new[] { "Wood", "Steel", "Wood" }), RoomRoundTripRule.Runs(new[] { "Wood", "Wood", "Steel" }));
    }

    [Fact]
    public void ARefusedPrintSaysWhyInPlaceOfItsThings()
    {
        Assert.Equal("{\"format\": 1, \"place\": \"deck\", \"trip\": 1, \"taken\": \"after\", \"tick\": 0, \"refused\": \"a fire\"}",
            RoomRoundTripRule.PrintLine("deck", 1, RoomRoundTripRule.After, 0, null, "a fire"));
        Assert.EndsWith("\"things\": []}", RoomRoundTripRule.PrintLine("deck", 1, RoomRoundTripRule.After, 0, null));
    }
}
