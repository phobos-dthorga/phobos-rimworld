using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The ELF line's sums (Radio 0.508.0; docs/development/submarine-signals.md, VL14 to VL16).</summary>
public class ElfRuleTests
{
    static readonly double Loss = VlfRule.LossDbPerMetre(76, 4);

    [Fact]
    public void ALineOverAllGraniteIsHeardToItsFullDepth()
    {
        // The owner's card: about 300 m over the best rock. At 76 Hz the sea loses about 0.30 dB a metre, so the budget is about 90 dB.
        double share = ElfRule.LineShare(new[] { 1.0, 1.0, 1.0 });
        double budget = ElfRule.BudgetDb(share, 300, Loss);
        Assert.Equal(90.3, budget, 1);
        Assert.Equal(300, ElfRule.ReachMetres(budget, Loss), 6);
    }

    [Fact]
    public void PoorerRockReachesLess()
    {
        // A tile of granite and sandstone scores their mean; a line of that and a granite tile, the mean of the two.
        double mixed = ElfRule.TileShare(new[] { 1.0, 0.3 });
        Assert.Equal(0.65, mixed, 6);
        double share = ElfRule.LineShare(new[] { 1.0, mixed });
        Assert.Equal(0.825, share, 6);
        Assert.Equal(247.5, ElfRule.ReachMetres(ElfRule.BudgetDb(share, 300, Loss), Loss), 6);
    }

    [Theory]
    // A hut too hot to send at full power sends at a quarter, 6 dB down: at 76 Hz, about 20 m less of the best line's 300 m (Radio 0.559.0).
    [InlineData(1.0, 300)]
    [InlineData(0.25, 280)]
    [InlineData(2.0, 310)]
    [InlineData(0.0, 0)]
    public void LessPowerReachesLessDeep(double share, double metres) =>
        Assert.Equal(metres, ElfRule.ReachMetres(ElfRule.BudgetAtPower(ElfRule.BudgetDb(1.0, 300, Loss), share), Loss), 0);

    [Fact]
    public void WeightsAreHeldBetweenNoughtAndOne()
    {
        Assert.Equal(1.0, ElfRule.TileShare(new[] { 3.0 }), 6);
        Assert.Equal(0.0, ElfRule.TileShare(new[] { -1.0 }), 6);
        Assert.Equal(0.0, ElfRule.TileShare(System.Array.Empty<double>()), 6);
        Assert.Equal(0.0, ElfRule.LineShare(System.Array.Empty<double>()), 6);
    }

    [Theory]
    // The record's ladder against a granite line of about 300 m: launch depth and her working depth hear it, her hull's limit does not.
    [InlineData(50, true)]
    [InlineData(200, true)]
    [InlineData(300, true)]
    [InlineData(400, false)]
    public void TheBellAgainstTheLadder(double depth, bool heard) => Assert.Equal(heard, ElfRule.Hears(depth, 300));

    [Theory]
    // About 12 letters an hour (the record's arithmetic from 15 minutes for three): 24 letters take two hours, three take 15 minutes.
    [InlineData(24, 120)]
    [InlineData(3, 15)]
    [InlineData(1, 5)]
    [InlineData(0, 0)]
    public void ALetterTakesItsLettersAtTwelveAnHour(int letters, int minutes) => Assert.Equal(minutes, ElfRule.LetterMinutes(letters, 12));

    [Fact]
    public void OnlyLettersAndFiguresCount() => Assert.Equal(13, ElfRule.Letters("Come home, 2 June!"));

    [Fact]
    public void HomeIsSilentOnlyAfterTheWholeTime()
    {
        const long hour = 2500;
        Assert.False(ElfRule.Silent(lastHeardTick: 0, sinceTick: 0, nowTick: 47 * hour, hours: 48, hour));
        Assert.True(ElfRule.Silent(lastHeardTick: 0, sinceTick: 0, nowTick: 48 * hour, hours: 48, hour));
        // Never heard: counted from when she began listening, not from the start of the game.
        Assert.False(ElfRule.Silent(lastHeardTick: -1, sinceTick: 100 * hour, nowTick: 120 * hour, hours: 48, hour));
        Assert.False(ElfRule.Silent(lastHeardTick: 0, sinceTick: 0, nowTick: 1000 * hour, hours: 0, hour));
    }
}
