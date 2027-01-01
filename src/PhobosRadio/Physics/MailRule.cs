using System;
using System.Collections.Generic;
using Phobos.Framework.Computing;

namespace Phobos.Radio.Physics;

/// <summary>Where a piece of satellite mail is on its way there and back (Radio 0.144.0; docs/development/radio-data-links.md, DL13). Saved by name.</summary>
public enum MailStage
{
    /// <summary>Waiting at home, or going up from there.</summary>
    UpFromHome,
    /// <summary>Aboard, waiting to pass over the town, or going down to it.</summary>
    DownToTown,
    /// <summary>The town is writing its answer.</summary>
    Answering,
    /// <summary>The answer waits in the town, or is going up from there.</summary>
    UpFromTown,
    /// <summary>The answer is aboard, waiting to pass over home, or going down.</summary>
    DownToHome,
    /// <summary>The answer is home.</summary>
    Home,
}

/// <summary>What moves with a piece of mail: how big it is each way, how long the town takes, where it is, and how much of this leg is across.</summary>
public interface IMailPiece
{
    double RequestBits { get; }
    double ReplyBits { get; }
    double AnswerTicks { get; }
    MailStage Stage { get; set; }
    /// <summary>Bits of this leg already across; while the town writes, the ticks it has written for.</summary>
    double Done { get; set; }
    /// <summary>The tick (since the year nought) it is settled up to.</summary>
    double At { get; set; }
    /// <summary>Whether it is done once it is there, with no answer coming back (Radio 0.153.0: a copy of something sent to another home).</summary>
    bool OneWay => false;
    /// <summary>A leg of its way is behind it (Radio 0.184.0): it is at <see cref="Stage"/> now, and <see cref="At"/> is when that was.</summary>
    void Crossed(MailStage leg) { }
}

/// <summary>A place and its satellite as the mail uses them: the figures (null: no link there now), and the tick their one link is busy up to.</summary>
public class MailLink
{
    /// <summary>Read only once a piece is at this place, so that one with none there has nothing to work out (Radio 0.150.0).</summary>
    public virtual SkyFigures? Sky { get; init; }
    public double BusyUntil { get; set; }
}

/// <summary>
/// Store and forward (Radio 0.144.0, DL13). Game-free. A piece goes up whole before any of it comes down; what is across stays across, so a satellite
/// setting half-way pauses it and the next pass goes on from there (DL3). A place and a satellite have one link, which its mail takes in turn.
/// </summary>
public static class MailRule
{
    public static bool GoesUp(MailStage stage) => stage is MailStage.UpFromHome or MailStage.UpFromTown;
    public static bool AtHome(MailStage stage) => stage is MailStage.UpFromHome or MailStage.DownToHome;
    public static double Bits(IMailPiece piece, MailStage stage) => stage is MailStage.UpFromHome or MailStage.DownToTown ? piece.RequestBits : piece.ReplyBits;

    /// <summary>Whether any of it is in the satellite's memory: all of it on its way down, or what has gone up so far.</summary>
    public static bool Aboard(IMailPiece piece) =>
        piece.Stage is MailStage.DownToTown or MailStage.DownToHome || GoesUp(piece.Stage) && piece.Done > 0;

    /// <summary>
    /// Moves a piece on to a tick, through as many legs as fit. <paramref name="launched"/> is the tick the satellite was launched; <paramref name="room"/>
    /// says whether its memory has room for so many bits, asked before a piece starts up. A leg with no link, no room or no pass waits.
    /// </summary>
    public static void Advance(IMailPiece piece, double to, double launched, MailLink home, MailLink town, Func<double, bool> room)
    {
        while (piece.At < to && piece.Stage != MailStage.Home)
        {
            if (piece.Stage == MailStage.Answering)
            {
                if (!Answered(piece, to)) break;
                continue;
            }
            double size = Bits(piece, piece.Stage);
            MailLink link = AtHome(piece.Stage) ? home : town;
            if (link.Sky is not { } sky || GoesUp(piece.Stage) && piece.Done <= 0 && !room(size)) break;
            double from = Math.Max(piece.At, link.BusyUntil);
            if (from >= to) break;
            SkyCarried carried = sky.Carry(from - launched, to - launched, size - piece.Done, down: !GoesUp(piece.Stage));
            piece.Done += carried.Bits;
            // A bit's slack: the sum of many passes must not leave a thousandth of a bit waiting for one more.
            if (piece.Done < size - 1.0)
            {
                // Only while it moves does it hold the link: one still waiting for a pass keeps nobody waiting behind it but for that pass.
                if (carried.Bits > 0) link.BusyUntil = to;
                break;
            }
            piece.At = link.BusyUntil = carried.Until + launched;
            Next(piece);
        }
        piece.At = Math.Max(piece.At, to);
    }

    /// <summary>
    /// Moves a piece on between two places joined directly (Radio 0.153.0, by microwave), at so many bits a tick: a leg's bits are across once they have left,
    /// with no second leg down. One already aboard a satellite is left to it.
    /// </summary>
    public static void AdvanceDirect(IMailPiece piece, double to, double bitsPerTick)
    {
        while (piece.At < to && piece.Stage != MailStage.Home)
        {
            if (piece.Stage == MailStage.Answering)
            {
                if (!Answered(piece, to)) break;
                continue;
            }
            if (!GoesUp(piece.Stage) || bitsPerTick <= 0) break;
            // Framework 0.640.0 (computers kit, CK17): the sums are the Framework's TransferRule, shared with the colony's own transfers.
            var leg = new TransferState(piece.Done, piece.At);
            bool across = TransferRule.Settle(ref leg, Bits(piece, piece.Stage), to, bitsPerTick);
            piece.At = leg.At;
            if (!across)
            {
                piece.Done = leg.Done;
                break;
            }
            Next(piece);
            Next(piece);
        }
        piece.At = Math.Max(piece.At, to);
    }

    /// <summary>The tick it would be done by between two places joined directly, were nothing in its way.</summary>
    public static double FinishDirect(IMailPiece piece, double bitsPerTick)
    {
        double at = piece.At, done = piece.Done;
        for (MailStage stage = piece.Stage; stage != MailStage.Home; stage = After(piece, stage), done = 0)
            if (stage == MailStage.Answering) at += piece.AnswerTicks - done;
            else if (GoesUp(stage)) at += TransferRule.TicksLeft(Bits(piece, stage), done, bitsPerTick) ?? double.PositiveInfinity;
        return at;
    }

    /// <summary>
    /// Takes every piece that is home out of those under way, in their order, for each to be opened once (Radio 0.220.1). It goes by where a piece is and nothing else, so a
    /// piece cannot be taken twice: one that was noted as home at every look, while an earlier one failed to open, was once opened 68 times.
    /// </summary>
    public static List<T> TakeHome<T>(List<T> underWay) where T : IMailPiece
    {
        var home = new List<T>();
        foreach (T piece in underWay)
            if (piece.Stage == MailStage.Home) home.Add(piece);
        if (home.Count > 0) underWay.RemoveAll(static piece => piece.Stage == MailStage.Home);
        return home;
    }

    /// <summary>Whether the far end's own work on an answer is at least half of what is left of a wait, and half an hour or more (Radio 0.635.0, DF3): then it is worth saying.</summary>
    public static bool AnswerIsTheLongPart(double answerTicks, double leftTicks) => answerTicks >= LeastLongTicks && answerTicks * 2.0 >= leftTicks;

    /// <summary>Half an hour of the game's, in ticks [A].</summary>
    public const double LeastLongTicks = 1250;

    /// <summary>The leg after this one: an answer only where one is wanted.</summary>
    public static MailStage After(IMailPiece piece, MailStage stage) => piece.OneWay && stage >= MailStage.DownToTown ? MailStage.Home : stage + 1;

    /// <summary>The far end works on its answer up to a tick; whether it is done.</summary>
    static bool Answered(IMailPiece piece, double to)
    {
        double left = piece.AnswerTicks - piece.Done;
        if (left > to - piece.At)
        {
            piece.Done += to - piece.At;
            return false;
        }
        piece.At += Math.Max(0, left);
        Next(piece);
        return true;
    }

    internal static void Next(IMailPiece piece)
    {
        MailStage leg = piece.Stage;
        piece.Stage = After(piece, leg);
        piece.Done = 0;
        piece.Crossed(leg);
    }

    /// <summary>The tick its answer would be home, were nothing in its way, or null when a leg never gets through.</summary>
    public static double? Finish(IMailPiece piece, double launched, SkyFigures? home, SkyFigures? town) =>
        home == null || town == null ? null : Finish(piece, launched, new[] { home }, new[] { town });

    /// <summary>
    /// The same where either end may have several grounds (Radio 0.179.0, DL24: a home's own antennas, and each far station its microwave links join): each leg is
    /// taken at whichever has it across first.
    /// </summary>
    public static double? Finish(IMailPiece piece, double launched, IReadOnlyList<SkyFigures> home, IReadOnlyList<SkyFigures> town)
    {
        double at = piece.At, done = piece.Done;
        for (MailStage stage = piece.Stage; stage != MailStage.Home; stage = After(piece, stage), done = 0)
        {
            if (stage == MailStage.Answering)
            {
                at += piece.AnswerTicks - done;
                continue;
            }
            double? soonest = null;
            foreach (SkyFigures ground in AtHome(stage) ? home : town)
                if (ground.FinishAfter(at - launched, Bits(piece, stage) - done, down: !GoesUp(stage)) is { } finish && (soonest == null || finish < soonest)) soonest = finish;
            if (soonest is not { } across) return null;
            at = across + launched;
        }
        return at;
    }
}
