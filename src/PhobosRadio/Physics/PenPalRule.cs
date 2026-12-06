using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>How much writing the player wants (Radio 0.225.0; docs/development/radio-care-mail.md, CL36 and the owner's card of 5 Dec 2026: three buttons). Saved by name.</summary>
public enum MailBusy { Quiet, Normal, Lively }

/// <summary>What a letter from a friend brings, besides its words. Read by name in the letters' words.</summary>
public enum PenPalEvent
{
    /// <summary>How they are, and what is said where they live.</summary>
    News,
    /// <summary>They have read of a loss, and write of that.</summary>
    Comfort,
    /// <summary>Something small came with it.</summary>
    Gift,
    /// <summary>They ask to be visited.</summary>
    Invites,
    /// <summary>They are coming to visit.</summary>
    Visits,
    /// <summary>They ask to live here.</summary>
    Joins,
    /// <summary>They write something that hurts.</summary>
    Quarrel,
    /// <summary>They are sorry for what they wrote.</summary>
    MakesUp,
    /// <summary>They write that they will not write again.</summary>
    Parts,
    /// <summary>They were told that they cannot come and live here.</summary>
    Refused,
}

/// <summary>How far two have come who are more than friends. Saved by name.</summary>
public enum PenPalLove { None, Courting, Sweethearts }

/// <summary>Whose turn it is to write. Saved by name.</summary>
public enum PenPalTurn
{
    /// <summary>The colony's one has something to answer, or has not begun.</summary>
    Ours,
    OursOnTheWay,
    /// <summary>The other has read it and will write in a while.</summary>
    Theirs,
    TheirsOnTheWay,
}

/// <summary>How it is between two friends when one sits down to write.</summary>
/// <param name="Stage">How close they are: 0 for new to each other, to <see cref="PenPalRule.Dearest"/>.</param>
/// <param name="Grieves">The other has lost somebody, and has not been written to about it.</param>
/// <param name="Quarrelled">The last letter hurt.</param>
/// <param name="CanMeet">They could go to each other at all: nobody's people are at war, and there is a way by land.</param>
/// <param name="MayJoin">They are somebody who could come to live here: grown up, free to go, and wanted nowhere else.</param>
/// <param name="Compatibility">The game's own figure for how two get on, from about -1 to 1.</param>
/// <param name="DaysSinceGift">Days since the last gift, infinity for never.</param>
/// <param name="DaysSinceVisit">Days since either was asked or came.</param>
/// <param name="DaysSinceAsked">Days since anybody at all asked to live here.</param>
public readonly record struct PenPalNow(int Stage, bool Grieves, bool Quarrelled, bool CanMeet, bool MayJoin, float Compatibility, double DaysSinceGift, double DaysSinceVisit, double DaysSinceAsked);

/// <summary>
/// Friends by letter, game-free (Radio 0.225.0; docs/development/radio-care-mail.md, CL36 to CL39): how often, how many, what a letter brings, and who may be more than friends. Every figure is
/// authored, for the owner's review.
/// </summary>
public static class PenPalRule
{
    /// <summary>The last stage there is.</summary>
    public const int Dearest = 3;
    /// <summary>How old both must be to be anything more than friends. The game asks less; this does not.</summary>
    public const float LoveAge = 18f;
    /// <summary>The fewest days between two gifts, between two visits asked for or made, and between two who ask to live here, in the whole colony.</summary>
    public const double GiftDays = 20.0, VisitDays = 30.0, AskDays = 60.0;
    /// <summary>How many of one home's letters, and of the letters to it, may be under way at once: the rest wait to be written, so a busy colony costs no more than a quiet one.</summary>
    public const int MostUnderWay = 6;
    /// <summary>How many letters of each two are kept; pinned ones always are.</summary>
    public const int LettersKept = 20;
    /// <summary>Days on average until somebody with room for another friend looks for one.</summary>
    public const double SeekDays = 20.0;
    /// <summary>Days after which a letter that has not arrived is given up, and its writer writes again.</summary>
    public const double GiveUpDays = 20.0;
    /// <summary>Days for which two may leave a letter unwritten before they lose touch, and the pair ends (Radio 0.255.0, PG14).</summary>
    public const double QuietDays = 20.0;
    /// <summary>How many of the colony's may write to one person out in the world (Radio 0.255.0, PG14): one far person shared by ten was what the owner's colony showed.</summary>
    public const int MostOursEach = 2;

    /// <summary>Whether one more of ours may begin to write to somebody out in the world, who has so many of ours writing already.</summary>
    public static bool RoomForOneMore(int oursAlready) => oursAlready < MostOursEach;

    /// <summary>The farthest anybody comes by land to visit a friend, in tiles.</summary>
    public const float VisitTiles = 60f;

    /// <summary>The trust a talk of an hour by radio is worth to two who write, and the hours of talk a letter is worth to two who talk.</summary>
    public const float TrustPerHour = 0.01f, HoursPerLetter = 1f;
    /// <summary>The trust a letter that hurt takes, and what seeing each other gives.</summary>
    public const float QuarrelTrust = 0.15f, MeetingTrust = 0.1f;

    /// <summary>How often two who part go on writing all the same, to have the last word.</summary>
    public const float LastWordChance = 0.5f;

    const double QuarrelChance = 0.04, JoinChance = 0.08, VisitChance = 0.07, InviteChance = 0.08, GiftChance = 0.12;

    /// <summary>How many letters and friends there are, as a share of the usual.</summary>
    public static float Share(MailBusy busy) => busy switch { MailBusy.Quiet => 0.5f, MailBusy.Lively => 2f, _ => 1f };

    /// <summary>How many friends by letter one person may have: one more for somebody sociable. 0 is no limit.</summary>
    public static int MostFor(int most, bool sociable) => most > 0 && sociable ? most + 1 : most;

    /// <summary>Days until a letter is answered, for a draw from 0 to 1.</summary>
    public static double AnswerDays(double least, double most, double draw, float share) => (least + (most - least) * Math.Clamp(draw, 0.0, 1.0)) / Math.Max(0.1f, share);

    /// <summary>The chance that somebody at a home looks for a friend in this hour, with so many there who have room for one.</summary>
    public static double SeekChance(int people, float share) => people <= 0 ? 0.0 : Math.Min(1.0, people * share / (SeekDays * 24.0));

    /// <summary>
    /// Whether these two may begin to write to each other at all. Family always may. Otherwise the grown-up write to the grown-up, and the young to the young, and nobody young to a stranger.
    /// </summary>
    /// <param name="family">They are family by blood or by law.</param>
    /// <param name="stranger">They have never met.</param>
    public static bool Fits(float age, float otherAge, bool family, bool stranger)
    {
        bool grown = age >= LoveAge, otherGrown = otherAge >= LoveAge;
        return family || grown == otherGrown && (grown || !stranger);
    }

    /// <summary>A letter has been handed over: it is on its way.</summary>
    public static PenPalTurn Sent(PenPalTurn turn) => turn switch { PenPalTurn.Ours => PenPalTurn.OursOnTheWay, PenPalTurn.Theirs => PenPalTurn.TheirsOnTheWay, _ => turn };

    /// <summary>A letter will not arrive: whoever wrote it writes again.</summary>
    public static PenPalTurn Lost(PenPalTurn turn) => turn switch { PenPalTurn.OursOnTheWay => PenPalTurn.Ours, PenPalTurn.TheirsOnTheWay => PenPalTurn.Theirs, _ => turn };

    /// <summary>A letter has been read: whoever it was for writes next.</summary>
    public static PenPalTurn Read(bool fromOurs) => fromOurs ? PenPalTurn.Theirs : PenPalTurn.Ours;

    /// <summary>Whether these two may be more than friends at all, before the game's own rules are asked: both 18 or more, and never a counsellor and whoever writes to them.</summary>
    public static bool MayLove(float age, float otherAge, bool counsels) => age >= LoveAge && otherAge >= LoveAge && !counsels;

    /// <summary>What comes of one more letter between two who may love: by the game's own chance between them, one step at a time.</summary>
    public static PenPalLove Love(PenPalLove now, bool may, int stage, double chance, double draw) =>
        !may ? PenPalLove.None : stage < 1 || now == PenPalLove.Sweethearts || draw >= chance ? now : now + 1;

    /// <summary>What a letter brings.</summary>
    /// <param name="draw">A draw from 0 to 1.</param>
    public static PenPalEvent Event(PenPalNow now, double draw)
    {
        float fits = Math.Clamp(now.Compatibility, -1f, 1f);
        if (now.Quarrelled) return draw < 0.65 + 0.3 * fits + 0.08 * now.Stage ? PenPalEvent.MakesUp : PenPalEvent.Parts;
        if (now.Grieves) return PenPalEvent.Comfort;
        double quarrel = QuarrelChance * (1.0 - fits) * (now.Stage >= 2 ? 0.5 : 1.0);
        foreach ((PenPalEvent what, double chance) in new[]
        {
            (PenPalEvent.Quarrel, quarrel),
            (PenPalEvent.Joins, now.MayJoin && now.CanMeet && now.Stage >= Dearest && now.DaysSinceAsked >= AskDays ? JoinChance : 0.0),
            (PenPalEvent.Visits, now.CanMeet && now.Stage >= 1 && now.DaysSinceVisit >= VisitDays ? VisitChance : 0.0),
            (PenPalEvent.Invites, now.CanMeet && now.Stage >= 1 && now.DaysSinceVisit >= VisitDays ? InviteChance : 0.0),
            (PenPalEvent.Gift, now.Stage >= 1 && now.DaysSinceGift >= GiftDays ? GiftChance : 0.0),
        })
        {
            if (draw < chance) return what;
            draw -= chance;
        }
        return PenPalEvent.News;
    }

    /// <summary>Which stage the words and the mood speak with: a sweetheart's is above every friend's.</summary>
    public static int MoodStage(int stage, PenPalLove love) => love == PenPalLove.Sweethearts ? Dearest + 1 : Math.Clamp(stage, 0, Dearest);

    /// <summary>The trust two begin with who knew each other already: a radio friend by how far that friendship has come, family and lovers closely, whoever has been here a little.</summary>
    public static float FirstTrust(string how, int radioStage) => how switch
    {
        "partner" => 0.9f,
        "family" => 0.6f,
        "radio" => radioStage switch { 2 => 0.6f, 1 => 0.3f, _ => 0.1f },
        // A copy of somebody they write to already (Radio 0.229.0, DU5): they know the hand, if not the person.
        "visitor" or "ours" or "twice" => 0.3f,
        "healed" or "freed" => 0.15f,
        _ => 0f,
    };
}
