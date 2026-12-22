using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class LongLatBoxRuleTests
{
    [Fact]
    public void TheCornersMayBeGivenInAnyOrder()
    {
        LongLatBox box = LongLatBox.Between(10, 5, 30, -15);
        Assert.Equal(new LongLatBox(10, -15, 20, 20), box);
        Assert.Equal(box, LongLatBox.Between(30, -15, 10, 5));
        Assert.Equal(box, LongLatBox.Between(30, 5, 10, -15));
    }

    [Fact]
    public void ItHoldsItsCornersAndWhatLiesBetween()
    {
        LongLatBox box = LongLatBox.Between(10, 5, 30, -15);
        Assert.True(box.Holds(20, 0));
        Assert.True(box.Holds(10, 5));
        Assert.True(box.Holds(30, -15));
        Assert.False(box.Holds(9, 0));
        Assert.False(box.Holds(31, 0));
        Assert.False(box.Holds(20, 6));
        Assert.False(box.Holds(20, -16));
        Assert.False(box.Holds(-160, 0));
    }

    [Fact]
    public void AcrossTheDateLineItTakesTheShorterWay()
    {
        LongLatBox box = LongLatBox.Between(170, 0, -170, 10);
        Assert.Equal(20, box.Wide, 6);
        Assert.True(box.Holds(180, 5));
        Assert.True(box.Holds(-180, 5));
        Assert.True(box.Holds(-175, 5));
        Assert.True(box.Holds(175, 5));
        Assert.False(box.Holds(0, 5));
        (double longitude, double latitude) = box.At(0.75, 0.5);
        Assert.Equal(-175, longitude, 6);
        Assert.Equal(5, latitude, 6);
    }

    [Fact]
    public void OnePlaceIsABoxOfItsOwn()
    {
        LongLatBox box = LongLatBox.Between(42, 7, 42, 7);
        Assert.True(box.Holds(42, 7));
        Assert.False(box.Holds(42.1, 7));
        Assert.Equal((42.0, 7.0), box.At(0.5, 0.5));
    }
}
