using System;
using System.Linq;
using Phobos.Industry.Rules;
using Xunit;

namespace Phobos.Industry.Rules.Tests;

/// <summary>Who gets the hands towns send (world industry, IN61; slice wi-s5.2).</summary>
public class HandsRuleTests
{
    static HandsAsked Place(int number, int wants, params (int Town, double Tiles)[] towns) => new(number, wants, 4, towns.Select(static t => new HandsTown(t.Town, t.Tiles)).ToList());

    [Fact]
    public void OnePlaceGetsSoManyFromEachTownAndNeverMoreThanItWants()
    {
        Assert.Equal(new[] { 0 }, HandsRule.Share(new[] { Place(1, 12) }));
        Assert.Equal(new[] { 8 }, HandsRule.Share(new[] { Place(1, 12, (1, 3), (2, 9)) }));
        Assert.Equal(new[] { 12 }, HandsRule.Share(new[] { Place(1, 12, (1, 3), (2, 9), (3, 9), (4, 9), (5, 10)) }));
        Assert.Equal(new[] { 0 }, HandsRule.Share(new[] { Place(1, 0, (1, 3)) }));
    }

    [Fact]
    public void ATownSendsItsHandsOnceAndTheNearerPlaceIsServedFirst()
    {
        Assert.Equal(new[] { 0, 4 }, HandsRule.Share(new[] { Place(1, 12, (1, 9)), Place(2, 12, (1, 3)) }));
        // What the nearer one does not want goes on to the next.
        Assert.Equal(new[] { 3, 1 }, HandsRule.Share(new[] { Place(1, 12, (1, 9)), Place(2, 1, (1, 3)) }));
        // And a far town makes up for a near one that is busy.
        Assert.Equal(new[] { 4, 4 }, HandsRule.Share(new[] { Place(1, 12, (1, 9), (2, 14)), Place(2, 12, (1, 3)) }));
    }

    [Fact]
    public void AsFarAsEachOtherTheOlderPlaceComesFirstInWhateverOrderTheyAreGiven()
    {
        HandsAsked old = Place(7, 4, (1, 5)), young = Place(9, 4, (1, 5));
        Assert.Equal(new[] { 4, 0 }, HandsRule.Share(new[] { old, young }));
        Assert.Equal(new[] { 0, 4 }, HandsRule.Share(new[] { young, old }));
    }

    [Fact]
    public void NoTownSendsMoreThanItHasHoweverManyAsk()
    {
        HandsAsked[] many = Enumerable.Range(1, 9).Select(i => Place(i, 12, (1, i), (2, 10 - i))).ToArray();
        Assert.Equal(8, HandsRule.Share(many).Sum());
        Assert.Empty(HandsRule.Share(Array.Empty<HandsAsked>()));
    }
}
