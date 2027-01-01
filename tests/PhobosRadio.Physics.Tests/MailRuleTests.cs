using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using Xunit;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Store and forward by satellite (Radio 0.144.0; docs/development/radio-data-links.md, DL3 and DL13).</summary>
public class MailRuleTests
{
    const double Earth = 6_371_000, Low = 400_000;
    const int Lap = 15_000;
    const double Launched = 1_000_000;

    [Theory]
    [InlineData(10_000, 11_000, true)]
    [InlineData(5_000, 10_000, true)]
    [InlineData(4_999, 10_000, false)]
    [InlineData(1_249, 1_249, false)]
    public void TheAnswerIsNamedWhenItIsHalfTheWaitOrMore(double answer, double left, bool named) => Assert.Equal(named, MailRule.AnswerIsTheLongPart(answer, left));

    sealed class Piece : IMailPiece
    {
        public double RequestBits { get; init; } = 16_000;
        public double ReplyBits { get; init; } = 16_000;
        public double AnswerTicks { get; init; } = 10_000;
        public MailStage Stage { get; set; }
        public double Done { get; set; }
        public double At { get; set; } = Launched;
        public bool OneWay { get; init; }
        public List<(MailStage Leg, MailStage Now, double At)> Marks { get; } = new();
        public void Crossed(MailStage leg) => Marks.Add((leg, Stage, At));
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
    public void ACopyForAnotherHomeIsDoneOnceItIsThere()
    {
        SkyFigures home = Over(0), other = Over(2);
        var piece = new Piece { OneWay = true };
        double said = MailRule.Finish(piece, Launched, home, other)!.Value;
        Run(piece, home, other, 10 * Lap);
        Assert.Equal(MailStage.Home, piece.Stage);
        // Up over home and down a third of a lap on: never an answer, so never the second way.
        Assert.InRange(piece.At - said, -5, 255);
        Assert.InRange(said - Launched, 0, Lap);
    }

    [Fact]
    public void EveryLegIsMarkedOnceInOrderAndAtItsOwnTime()
    {
        SkyFigures home = Over(0), town = Over(2);
        var piece = new Piece();
        Assert.NotNull(MailRule.Finish(piece, Launched, home, town));
        // Asking how long it would take marks nothing.
        Assert.Empty(piece.Marks);
        Run(piece, home, town, 10 * Lap);
        Assert.Equal(new[] { MailStage.UpFromHome, MailStage.DownToTown, MailStage.Answering, MailStage.UpFromTown, MailStage.DownToHome }, piece.Marks.Select(mark => mark.Leg));
        Assert.Equal(new[] { MailStage.DownToTown, MailStage.Answering, MailStage.UpFromTown, MailStage.DownToHome, MailStage.Home }, piece.Marks.Select(mark => mark.Now));
        for (int i = 1; i < piece.Marks.Count; i++) Assert.True(piece.Marks[i].At > piece.Marks[i - 1].At);
        Assert.Equal(piece.AnswerTicks, piece.Marks[2].At - piece.Marks[1].At, 3);
        // The mark is the moment itself; the piece's own clock has gone on to the end of the step it came home in.
        Assert.InRange(piece.At - piece.Marks[^1].At, 0, 250);
    }

    [Fact]
    public void ByRadioAndOneWayTheLegsAreMarkedToo()
    {
        var there = new Piece { OneWay = true };
        MailRule.AdvanceDirect(there, Launched + 10 * Lap, 4);
        Assert.Equal(MailStage.Home, there.Stage);
        Assert.Equal(MailStage.Home, there.Marks[^1].Now);
        Assert.DoesNotContain(there.Marks, mark => mark.Leg == MailStage.Answering);
        var back = new Piece();
        MailRule.AdvanceDirect(back, Launched + 10 * Lap, 4);
        Assert.Single(back.Marks, mark => mark.Leg == MailStage.Answering);
        Assert.Equal(back.Marks.OrderBy(mark => mark.At), back.Marks);
    }

    [Fact]
    public void ASecondGroundFarOffBringsItHomeSooner()
    {
        // The far station stands just past the town along the orbit, so the answer need not wait most of a lap for home.
        SkyFigures home = Over(0), town = Over(2), station = Over(3.5);
        var piece = new Piece();
        double alone = MailRule.Finish(piece, Launched, home, town)!.Value;
        double helped = MailRule.Finish(piece, Launched, new[] { home, station }, new[] { town })!.Value;
        Assert.True(helped < alone - Lap / 4.0);
        Assert.Equal(alone, MailRule.Finish(piece, Launched, new[] { home }, new[] { town })!.Value);
        Assert.Null(MailRule.Finish(piece, Launched, Array.Empty<SkyFigures>(), new[] { town }));
    }

    [Fact]
    public void AFarStationPassesOnNoMoreThanItsWayHomeCarries()
    {
        SkyFigures whole = Over(0);
        (double down, double up) = whole.SpeedAt(whole.Track.HighestTick);
        var capped = new SkyFigures(whole.Track, whole.Link with { CapBps = down / 2 }, DataSpeedChoice.Shannon);
        Assert.Equal((down / 2, Math.Min(up, down / 2)), capped.SpeedAt(whole.Track.HighestTick));
        Assert.True(capped.DownBits < whole.DownBits);
        Assert.False(capped.Link.SameAs(whole.Link));
    }

    [Fact]
    public void BetweenPlacesJoinedDirectlyALegIsAcrossOnceItHasLeft()
    {
        // 8 Mbit/s is 11.52 million bits a tick: a 60 MB lesson takes 42 ticks.
        const double BitsPerTick = 8e6 * SkyFigures.SecondsPerTick;
        var lesson = new Piece { OneWay = true, RequestBits = 60_000 * 8000.0 };
        Assert.Equal(41.7, MailRule.FinishDirect(lesson, BitsPerTick) - Launched, 1);
        MailRule.AdvanceDirect(lesson, Launched + 20, BitsPerTick);
        Assert.Equal(MailStage.UpFromHome, lesson.Stage);
        Assert.Equal(20 * BitsPerTick, lesson.Done, 0);
        MailRule.AdvanceDirect(lesson, Launched + 250, BitsPerTick);
        Assert.Equal(MailStage.Home, lesson.Stage);

        // A letter is there at once, and its answer back once it is written.
        var letter = new Piece();
        double said = MailRule.FinishDirect(letter, BitsPerTick);
        Assert.Equal(10_000, said - Launched, 0);
        MailRule.AdvanceDirect(letter, Launched + 250, BitsPerTick);
        Assert.Equal(MailStage.Answering, letter.Stage);
        MailRule.AdvanceDirect(letter, Launched + 10_250, BitsPerTick);
        Assert.Equal(MailStage.Home, letter.Stage);
    }

    [Fact]
    public void WhatIsAboardASatelliteIsLeftToItByADirectLink()
    {
        var piece = new Piece { Stage = MailStage.DownToTown, OneWay = true, Done = 5 };
        MailRule.AdvanceDirect(piece, Launched + 250, 1e6);
        Assert.Equal((MailStage.DownToTown, 5.0), (piece.Stage, piece.Done));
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

    [Fact]
    public void WhatIsHomeIsTakenOnceHoweverLongItWaited()
    {
        // The owner's save of 5 Dec 2026: one letter failed to open at 75 looks, and those behind it were noted as home again at each of them.
        var first = new Piece { Stage = MailStage.Home };
        var second = new Piece { Stage = MailStage.DownToHome };
        var third = new Piece { Stage = MailStage.Home };
        var underWay = new List<Piece> { first, second, third };
        for (int look = 1; look <= 75; look++) MailRule.AdvanceDirect(first, Launched + 250 * look, 1e6);
        Assert.Equal(new[] { first, third }, MailRule.TakeHome(underWay));
        Assert.Equal(new[] { second }, underWay);
        Assert.Empty(MailRule.TakeHome(underWay));
    }
}
