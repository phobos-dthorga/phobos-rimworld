using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>MA65 of radio-mail-answers.md: two columns joined by bands.</summary>
public class BandLayoutRuleTests
{
    [Fact]
    public void BoxesAreAsTallAsTheirBandsAndStackWithAGap()
    {
        // Two on the left (3 and 1), one on the right (4); 100 high, a gap of 10: the left column's 90 shared 3 to 1.
        BandLayout lay = BandLayoutRule.Lay(2, 1, new[] { (0, 0, 3.0), (1, 0, 1.0) }, 100, 10);
        Assert.Equal(67.5, lay.LeftHigh[0], 9);
        Assert.Equal(22.5, lay.LeftHigh[1], 9);
        Assert.Equal(0.0, lay.LeftTop[0], 9);
        Assert.Equal(77.5, lay.LeftTop[1], 9);
        Assert.Equal(90.0, lay.RightHigh[0], 9);
    }

    [Fact]
    public void BandsStackInTheOrderOfTheOtherColumn()
    {
        BandLayout lay = BandLayoutRule.Lay(2, 2, new[] { (1, 0, 1.0), (0, 1, 1.0), (0, 0, 2.0) }, 40, 0);
        // At the right box 0: left 0's band first, then left 1's.
        Assert.Equal(0.0, lay.Bands[2].RightY, 9);
        Assert.Equal(20.0, lay.Bands[0].RightY, 9);
        // At the left box 0: its band to right 0 first, then to right 1.
        Assert.Equal(0.0, lay.Bands[2].LeftY, 9);
        Assert.Equal(20.0, lay.Bands[1].LeftY, 9);
        Assert.Equal(10.0, lay.Bands[1].Thick, 9);
    }

    [Fact]
    public void NothingToShowHasNoThickness()
    {
        BandLayout lay = BandLayoutRule.Lay(1, 1, new[] { (0, 0, 0.0), (5, 0, 3.0) }, 50, 4);
        Assert.Equal(0.0, lay.Bands[0].Thick, 9);
        Assert.Equal(0.0, lay.Bands[1].Thick, 9);
        Assert.Equal(0.0, lay.LeftHigh[0], 9);
    }
}
