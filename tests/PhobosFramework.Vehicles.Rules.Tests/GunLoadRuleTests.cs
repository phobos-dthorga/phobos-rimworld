using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class GunLoadRuleTests
{
    // The belly gun: 1,500 rounds, a twentieth of a steel each, or one cartridge each with Combat Extended.
    [Theory]
    [InlineData(1500, 0, 0.05, 75)]
    [InlineData(1500, 1380, 0.05, 6)]
    [InlineData(1500, 1481, 0.05, 0)]
    [InlineData(1500, 1500, 0.05, 0)]
    [InlineData(1500, 1600, 0.05, 0)]
    [InlineData(1500, 1380, 1, 120)]
    [InlineData(200, 0, 0.25, 50)]
    [InlineData(200, 0, 0, 0)]
    public void AGunTakesOnlyWholeGoodsThatFit(int magazine, int loaded, double perRound, int goods) =>
        Assert.Equal(goods, GunLoadRule.GoodsFor(magazine, loaded, perRound));

    [Theory]
    [InlineData(1500, 0, 75, 0.05, 1500, 75)]
    [InlineData(1500, 0, 10, 0.05, 200, 10)]
    [InlineData(1500, 1380, 75, 0.05, 120, 6)]
    [InlineData(1500, 1490, 5, 0.05, 10, 1)]    // the last few rounds cost a whole steel
    [InlineData(1500, 0, 400, 1, 400, 400)]
    [InlineData(10, 0, 1, 2, 0, 0)]             // too little for a round stays where it is
    [InlineData(1500, 1500, 5, 0.05, 0, 0)]
    [InlineData(1500, 0, 0, 0.05, 0, 0)]
    public void GoodsBecomeRounds(int magazine, int loaded, int goods, double perRound, int rounds, int used) =>
        Assert.Equal((rounds, used), GunLoadRule.Load(magazine, loaded, goods, perRound));

    [Theory]
    [InlineData(0.05)]
    [InlineData(0.25)]
    [InlineData(1)]
    [InlineData(3)]
    public void ManyHandsFillItAsOneWouldAndWasteNothing(double perRound)
    {
        const int magazine = 1500;
        int loaded = 0, brought = 0, waiting = 0;
        for (int trip = 0; trip < 10000 && GunLoadRule.GoodsFor(magazine, loaded, perRound) - waiting > 0; trip++)
        {
            int carried = System.Math.Min(7, GunLoadRule.GoodsFor(magazine, loaded, perRound) - waiting);
            brought += carried;
            waiting += carried;
            (int rounds, int used) = GunLoadRule.Load(magazine, loaded, waiting, perRound);
            loaded += rounds;
            waiting -= used;
            Assert.InRange(loaded, 0, magazine);
            Assert.True(waiting >= 0);
        }
        Assert.Equal(magazine, loaded);
        Assert.Equal(GunLoadRule.GoodsFor(magazine, 0, perRound), brought);
        Assert.Equal(0, waiting);
    }

    [Theory]
    [InlineData(1500, 0.05, 0.1, 8)]
    [InlineData(1500, 1, 0.1, 150)]
    [InlineData(200, 0.05, 0.1, 1)]
    [InlineData(5, 0.05, 0.1, 1)]
    public void AWalkIsWorthATenthOfTheGun(int magazine, double perRound, double share, int least) =>
        Assert.Equal(least, GunLoadRule.LeastWalk(magazine, perRound, share));
}
