using System;
using Phobos.Radio.Physics;
using Xunit;
using Phobos.Framework.Space;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The channels calls leave for data, and a modem held to them (Radio 0.150.0; docs/development/radio-data-links.md, DL7).</summary>
public class DataRoomTests
{
    const double Channel = 25_000;
    static readonly KindShape Voice = new(1, 5);
    static readonly ModemFigures Wide = new(100_000, 0, 6, 400_000, 64_000, new[] { new ModemStep(0, 16_000), new ModemStep(12, 64_000) });
    static readonly ModemFigures Narrow = new(12_500, 0, 6, 48_000, 9_600, new[] { new ModemStep(0, 2_400), new ModemStep(12, 9_600) });

    static DataRoom Room(DataSpeedChoice choice, int channels, int calls, int data = 0, bool pausesTaken = false, double quietest = 0) =>
        DataRoomRule.Of(choice, channels, calls, data, pausesTaken, quietest);

    [Fact]
    public void DataHasTheChannelsNoCallHolds()
    {
        Assert.Equal(new DataRoom(4, 1), Room(DataSpeedChoice.Shannon, 4, 0));
        Assert.Equal(new DataRoom(1, 1), Room(DataSpeedChoice.Shannon, 4, 2, data: 1));
        Assert.Equal(new DataRoom(1, 1), Room(DataSpeedChoice.Steps, 4, 0));
        Assert.Equal(DataRoom.Unlimited, Room(DataSpeedChoice.Fixed, 1, 1));
        Assert.False(Room(DataSpeedChoice.Fixed, 0, 0).Any);
    }

    [Fact]
    public void WithNoneFreeItRunsInThePausesOfTheQuietestChannel()
    {
        Assert.Equal(0.6, DataRoomRule.Quietest(2, Voice), 9);
        Assert.Equal(0.0, DataRoomRule.Quietest(5, Voice), 9);
        // Six share two channels: the second is one radio's alone.
        Assert.Equal(0.8, DataRoomRule.Quietest(6, Voice), 9);
        Assert.Equal(0.0, DataRoomRule.Quietest(0, Voice), 9);
        DataRoom pauses = Room(DataSpeedChoice.Shannon, 1, 1, quietest: 0.6);
        Assert.True(pauses.Pauses);
        Assert.Equal(new DataRoom(1, 0.6), pauses);
        Assert.Equal(DataRoom.None, Room(DataSpeedChoice.Shannon, 1, 1, quietest: 0));
        // A second transfer finds the pauses taken; and data leaves none of its own.
        Assert.Equal(DataRoom.None, Room(DataSpeedChoice.Shannon, 1, 1, pausesTaken: true, quietest: 0.6));
        Assert.Equal(DataRoom.None, Room(DataSpeedChoice.Shannon, 1, 0, data: 1));
    }

    [Fact]
    public void ATransferHoldsWhatItsModemNeedsOfTheRoom()
    {
        Assert.Equal(4, DataRoomRule.Takes(DataSpeedChoice.Shannon, 100_000, Channel, new DataRoom(6, 1)));
        Assert.Equal(2, DataRoomRule.Takes(DataSpeedChoice.Shannon, 100_000, Channel, new DataRoom(2, 1)));
        Assert.Equal(1, DataRoomRule.Takes(DataSpeedChoice.Shannon, 12_500, Channel, new DataRoom(6, 1)));
        Assert.Equal(1, DataRoomRule.Takes(DataSpeedChoice.Steps, 100_000, Channel, new DataRoom(1, 1)));
        Assert.Equal(0, DataRoomRule.Takes(DataSpeedChoice.Shannon, 100_000, Channel, new DataRoom(1, 0.6)));
        Assert.Equal(0, DataRoomRule.Takes(DataSpeedChoice.Fixed, 100_000, Channel, DataRoom.Unlimited));
    }

    [Fact]
    public void ANarrowedModemIsSlowerButNeverBeatsTheLimitInItsNewWidth()
    {
        foreach (double snr in new[] { 0.0, 5, 10, 20, 40 })
        {
            double before = double.PositiveInfinity;
            foreach (int channels in new[] { 4, 3, 2, 1 })
            {
                ModemFigures held = Wide.Within(channels * Channel, out double gain);
                double speed = DataSpeed.Bps(held, snr + gain, DataSpeedChoice.Shannon);
                Assert.True(speed > 0 && speed <= before);
                Assert.True(speed <= DataSpeed.LimitBps(channels * Channel, snr + gain));
                before = speed;
            }
        }
        Assert.Same(Wide, Wide.Within(100_000, out double none));
        Assert.Equal(0, none);
        Assert.Equal(100_000, Wide.Within(25_000, out double quarter).TopBps, 6);
        Assert.Equal(6.02, quarter, 2);
    }

    [Fact]
    public void ALinkInLessRoomCarriesLess()
    {
        SkyTrack track = SkyTrack.Fixed(0.3, 6_371_000, 35_786_000, 0.1)!;
        var link = new SkyLink(new[] { new SkyModem(Narrow, 24, 24), new SkyModem(Wide, 15, 15) }, 435, 0, 10, true);
        double Speed(DataRoom room, DataSpeedChoice choice) => link.Within(room, Channel, choice).SpeedAt(track, 0, choice).Down;
        double whole = Speed(new DataRoom(4, 1), DataSpeedChoice.Shannon), half = Speed(new DataRoom(2, 1), DataSpeedChoice.Shannon), one = Speed(new DataRoom(1, 1), DataSpeedChoice.Shannon);
        Assert.True(whole > half && half > one && one > 0);
        Assert.Equal(0.6 * one, Speed(new DataRoom(1, 0.6), DataSpeedChoice.Shannon), 6);
        Assert.Same(link, link.Within(new DataRoom(4, 1), Channel, DataSpeedChoice.Shannon));
        Assert.Same(link, link.Within(DataRoom.Unlimited, Channel, DataSpeedChoice.Fixed));
        // In steps the modem keeps its own figures on its one channel.
        Assert.Equal(Speed(new DataRoom(4, 1), DataSpeedChoice.Steps), Speed(new DataRoom(1, 1), DataSpeedChoice.Steps), 6);
        Assert.Equal(100_000, link.WidthAt(track, 0, DataSpeedChoice.Shannon));
        Assert.Equal(0, Speed(DataRoom.None, DataSpeedChoice.Shannon));
        Assert.False(link.SameAs(link.Within(new DataRoom(1, 0.6), Channel, DataSpeedChoice.Steps)));
    }
}
