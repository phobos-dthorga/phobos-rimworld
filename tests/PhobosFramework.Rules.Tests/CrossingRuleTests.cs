using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class CrossingRuleTests
{
    [Fact]
    public void FreeLandCostsNothingMore() => Assert.Equal(1000, CrossingRule.Ticks(1000, CrossingRule.Land.Free, entering: true, 0.2f, 5000));

    [Fact]
    public void ChargedLandIsSlowerByTheShare() => Assert.Equal(1200, CrossingRule.Ticks(1000, CrossingRule.Land.Charged, entering: false, 0.2f, 5000));

    [Fact]
    public void EnteringChargedLandWaitsAtTheBorderToo() => Assert.Equal(6200, CrossingRule.Ticks(1000, CrossingRule.Land.Charged, entering: true, 0.2f, 5000));

    [Fact]
    public void NoStepAndNegativeFiguresChangeNothing()
    {
        Assert.Equal(0, CrossingRule.Ticks(0, CrossingRule.Land.Charged, entering: true, 0.2f, 5000));
        Assert.Equal(1000, CrossingRule.Ticks(1000, CrossingRule.Land.Charged, entering: true, -1f, -5));
    }

    [Theory]
    [InlineData(1, -1, false, CrossingRule.Land.Free)]
    [InlineData(1, 1, false, CrossingRule.Land.Free)]
    [InlineData(1, 2, true, CrossingRule.Land.Free)]
    [InlineData(1, 2, false, CrossingRule.Land.Charged)]
    public void LandIsChargedOnlyWhereAnotherHoldsItWithoutPassage(int traveller, int holder, bool passage, CrossingRule.Land land) =>
        Assert.Equal(land, CrossingRule.Of(traveller, holder, passage));

    [Theory]
    [InlineData(-1, 2, true)]
    [InlineData(3, 2, true)]
    [InlineData(2, 2, false)]
    public void ABorderIsWhereTheHolderChanges(int start, int end, bool entering) => Assert.Equal(entering, CrossingRule.Entering(start, end));
}
