using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A stamp's perforations (Framework 0.472.0, ID10) and the seeded pick that moved with the painter (ID15).</summary>
public class CardPerforationTests
{
    [Fact]
    public void TheMiddleIsNeverCutAway()
    {
        for (int y = 20; y < 156; y++)
            for (int x = 20; x < 236; x++) Assert.False(CardArtRule.Perforated(x, y, 256, 176, 10));
    }

    [Fact]
    public void EveryEdgeHasHoles()
    {
        Assert.Contains(true, Enumerable(x => CardArtRule.Perforated(x, 0, 256, 176, 10), 256));
        Assert.Contains(true, Enumerable(x => CardArtRule.Perforated(x, 175, 256, 176, 10), 256));
        Assert.Contains(true, Enumerable(y => CardArtRule.Perforated(0, y, 256, 176, 10), 176));
        Assert.Contains(true, Enumerable(y => CardArtRule.Perforated(255, y, 256, 176, 10), 176));
    }

    [Fact]
    public void HolesHavePaperBetweenThem() => Assert.Contains(false, Enumerable(x => CardArtRule.Perforated(x, 0, 256, 176, 10), 256));

    [Fact]
    public void NoHolesMeansNoneAreCut() => Assert.False(CardArtRule.Perforated(0, 0, 256, 176, 0));

    [Fact]
    public void ThePickIsTheSameForTheSameSeedAndInRange()
    {
        for (int seed = -50; seed < 50; seed++)
        {
            Assert.Equal(CardArtRule.Pick(seed, 5), CardArtRule.Pick(seed, 5));
            Assert.InRange(CardArtRule.Pick(seed, 5), 0, 4);
        }
        Assert.Equal(0, CardArtRule.Pick(3, 0));
    }

    static bool[] Enumerable(System.Func<int, bool> at, int count)
    {
        var all = new bool[count];
        for (int i = 0; i < count; i++) all[i] = at(i);
        return all;
    }
}
