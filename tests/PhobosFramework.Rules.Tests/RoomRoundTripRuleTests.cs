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
}
