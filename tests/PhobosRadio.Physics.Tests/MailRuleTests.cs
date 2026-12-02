using System;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Store and forward by satellite (Radio 0.144.0; docs/development/radio-data-links.md, DL3 and DL13).</summary>
public class MailRuleTests
{
    const double Earth = 6_371_000, Low = 400_000;
    const int Lap = 15_000;
    const double Launched = 1_000_000;

    sealed class Piece : IMailPiece
    {
        public double RequestBits { get; init; } = 16_000;
        public double ReplyBits { get; init; } = 16_000;
        public double AnswerTicks { get; init; } = 10_000;
        public MailStage Stage { get; set; }
        public double Done { get; set; }
        public double At { get; set; } = Launched;
    }

    static SkyFigures Over(double alongRadians)
    {
        var place = new Vec3(Math.Cos(alongRadians), Math.Sin(alongRadians), 0);
        SkyTrack track = SkyTrack.Circling(place, new Vec3(1, 0, 0), new Vec3(0, 1, 0), Lap, Earth, Low, 5 * Math.PI / 180)!;
        var modem = new ModemFigures(12_500, 0, 6, 48_000, 9_600, new[] { new ModemStep(0, 2_400) });
        return new SkyFigures(track, new SkyLink(new[] { new SkyModem(modem, 30, 30) }, 146, 7_670, 10, Tracks: true), DataSpeedChoice.Shannon);
    }

    static void Run(Piece piece, SkyFigures? home, SkyFigures? town, double ticks, Func<double, bool>? room = null)
    {
        double end = piece.At + ticks, homeBusy = 0, townBusy = 0;
        while (piece.At < end && piece.Stage != MailStage.Home)
        {
            var h = new MailLink { Sky = home, BusyUntil = homeBusy };
            var t = new MailLink { Sky = town, BusyUntil = townBusy };
            MailRule.Advance(piece, piece.At + 250 - piece.At % 250, Launched, h, t, room ?? (_ => true));
            homeBusy = h.BusyUntil;
            townBusy = t.BusyUntil;
        }
    }

    [Fact]
    public void ALetterGoesThereAndBackInTheTimeItSaidItWould()
    {
        SkyFigures home = Over(0), town = Over(2);
        var piece = new Piece();
        double said = MailRule.Finish(piece, Launched, home, town)!.Value;
        Run(piece, home, town, 10 * Lap);
        Assert.Equal(MailStage.Home, piece.Stage);
        Assert.InRange(piece.At - said, -5, 255);
        // Up over home, a third of a lap round to the town, the answer written, and back on a later pass: more than one lap, less than three.
        Assert.InRange(said - Launched, Lap, 3 * Lap);
    }

    [Fact]
    public void ABigOnePausesWhenTheSatelliteSetsAndGoesOnAtTheNextPass()
    {
        SkyFigures home = Over(0), town = Over(2);
        var piece = new Piece { Stage = MailStage.DownToHome, ReplyBits = home.DownBits * 2.5 };
        double said = MailRule.Finish(piece, Launched, home, town)!.Value;
        Run(piece, home, town, Lap / 2.0);
        double afterOne = piece.Done;
        Assert.True(afterOne > 0);
        Run(piece, home, town, 250);
        Assert.Equal(afterOne, piece.Done);
        Run(piece, home, town, 10 * Lap);
        Assert.Equal(MailStage.Home, piece.Stage);
        Assert.InRange(piece.At - said, -5, 255);
    }

    [Fact]
    public void WithNoLinkOrNoRoomItWaitsAndLosesNothing()
    {
        SkyFigures home = Over(0), town = Over(2);
        var piece = new Piece();
        Run(piece, null, town, Lap);
        Assert.Equal((MailStage.UpFromHome, 0.0), (piece.Stage, piece.Done));
        Run(piece, home, town, Lap, _ => false);
        Assert.Equal((MailStage.UpFromHome, 0.0), (piece.Stage, piece.Done));
        Assert.False(MailRule.Aboard(piece));
        Run(piece, home, town, 1_000);
        Assert.Equal(MailStage.DownToTown, piece.Stage);
        Assert.True(MailRule.Aboard(piece));
    }

    [Fact]
    public void TwoPiecesTakeTheLinkInTurn()
    {
        SkyFigures home = Over(0);
        var first = new Piece { Stage = MailStage.DownToHome, ReplyBits = home.DownBits / 4 };
        var second = new Piece { Stage = MailStage.DownToHome, ReplyBits = home.DownBits / 4 };
        var link = new MailLink { Sky = home };
        var town = new MailLink();
        for (double to = Launched + 250; to <= Launched + 2 * Lap; to += 250)
        {
            MailRule.Advance(first, to, Launched, link, town, _ => true);
            MailRule.Advance(second, to, Launched, link, town, _ => true);
            if (first.Stage != MailStage.Home) Assert.Equal(0, second.Done);
        }
        Assert.Equal(MailStage.Home, second.Stage);
        // Alone, the second takes the same pass from its start; behind the first it starts where the first ended.
        double alone = home.FinishAfter(0, second.ReplyBits, down: true)!.Value, behind = home.FinishAfter(0, second.ReplyBits * 2, down: true)!.Value;
        Assert.True(behind > alone);
    }
}
