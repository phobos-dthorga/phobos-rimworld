using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The operator's ear, digital's time sync and RF in the radio room (Radio 0.89.0; docs/development/radio-hf-upgrades.md).</summary>
public class StationExtrasRuleTests
{
    [Theory]
    [InlineData(0, 3)]      // a newcomer needs 3 dB more
    [InlineData(0.5, 0)]    // half way, none
    [InlineData(1, -3)]     // the most practised, 3 dB less
    [InlineData(-1, 3)]
    [InlineData(2, -3)]
    public void TheEarShiftsWhatMorseAndVoiceNeedEitherWay(double share, double shift) =>
        Assert.Equal(shift, StationExtrasRule.EarShiftDb(share, 3), 9);

    [Fact]
    public void DigitalNeedsMoreOnlyWithoutItsClockSynced()
    {
        Assert.Equal(3, StationExtrasRule.TimeSyncShiftDb(false, 3));
        Assert.Equal(0, StationExtrasRule.TimeSyncShiftDb(true, 3));
    }

    [Fact]
    public void RfComesBackOnlyFromAStrongSignalIntoANearAntennaWithoutChokes()
    {
        Assert.True(StationExtrasRule.RfInShack(100, 5, false, 100, 10));
        Assert.False(StationExtrasRule.RfInShack(100, 5, true, 100, 10));     // chokes cure it
        Assert.False(StationExtrasRule.RfInShack(25, 5, false, 100, 10));     // the desk's 25 W
        Assert.False(StationExtrasRule.RfInShack(400, 12, false, 100, 10));   // the antenna further away
        Assert.True(StationExtrasRule.RfInShack(400, 10, false, 100, 10));
    }

    [Fact]
    public void DigitalReachesAboutThirtyDecibelsFurtherThanVoice()
    {
        // FT8's -21 dB in 2.5 kHz against SSB's +10 dB in 2.4 kHz, as OtherMode weighs a link in another mode: about 31 dB more margin.
        double more = OtherMode.MarginDb(0, 2400, 10, 2500, -21);
        Assert.InRange(more, 30.5, 31);
    }

    [Fact]
    public void ABandIsHeardTwiceOnlyWithTwoAntennasForIt()
    {
        Assert.Equal(new[] { "40 m", "20 m" }, StationExtrasRule.HeardTwice(new[] { new[] { "80 m", "40 m", "20 m" }, new[] { "40 m" }, new[] { "20 m", "40 m" } }));
        Assert.Empty(StationExtrasRule.HeardTwice(new[] { new[] { "40 m", "40 m" } }));     // one antenna that lists a band twice is still one
        Assert.Empty(StationExtrasRule.HeardTwice(new string[0][]));
    }
}
