using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class BayPackRuleTests
{
    [Fact]
    public void ADesktopFillsThreeShelvesOfThree()
    {
        // Processor, graphics, memory, storage, network, supply, cooler, mind.
        var (places, shelves) = BayPackRule.Pack(new[] { 1, 1, 2, 2, 1, 1, 1, 0 }, 3);
        Assert.Equal(3, shelves);
        Assert.Equal(new[] { 0, 0, 1, 2, 0, 1, 2, -1 }, places.Select(place => place.Shelf));
        Assert.Equal(new[] { 0, 1, 0, 0, 2, 2, 2, 0 }, places.Select(place => place.Column));
        Assert.All(Enumerable.Range(0, shelves), shelf => Assert.Equal(3, places.Where(place => place.Shelf == shelf).Sum(place => place.Columns)));
    }

    [Fact]
    public void ARacksLongRolesHaveShelvesOfTheirOwn()
    {
        var (places, shelves) = BayPackRule.Pack(new[] { 2, 2, 8, 8, 2, 1, 1, 1 }, 3);
        Assert.Equal(5, shelves);
        Assert.Equal(new BayPlace(2, 0, 3, 3), places[2]);
        Assert.Equal(new BayPlace(3, 0, 3, 3), places[3]);
        Assert.Equal(new BayPlace(0, 2, 1, 1), places[5]);
        Assert.Equal(new BayPlace(4, 2, 1, 1), places[7]);
    }

    [Fact]
    public void BaysNeverOverlap()
    {
        var slots = new[] { 1, 3, 2, 1, 1, 5, 2, 2, 1, 4 };
        for (int columns = 1; columns <= 5; columns++)
        {
            var (places, _) = BayPackRule.Pack(slots, columns);
            var taken = places.SelectMany(place => Enumerable.Range(place.Column, place.Columns).Select(column => (place.Shelf, column))).ToList();
            Assert.Equal(taken.Count, taken.Distinct().Count());
            Assert.All(places, place => Assert.True(place.Column + place.Columns <= columns));
            for (int i = 0; i < slots.Length; i++) Assert.True(places[i].Columns * places[i].Rows >= slots[i]);
        }
    }

    [Fact]
    public void NothingNeedsNoShelf() => Assert.Equal(0, BayPackRule.Pack(new[] { 0, 0 }, 3).Shelves);
}
