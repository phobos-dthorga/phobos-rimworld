using System.Collections.Generic;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>The small mark a kind of result is drawn with (Framework 0.505.0; docs/development/radio-mail-answers.md, MA67): shapes drawn in code, no pictures.</summary>
public enum MailResultMark
{
    Dot,
    Diamond,
    Square,
    Ring,
}

/// <summary>
/// A kind of result a letter can have (Framework 0.505.0; docs/development/radio-mail-answers.md, MA11): goodwill, a mood, silver, a favour. Data, so another mod adds its own
/// kinds in XML. Its line is written from <see cref="line"/>, with {WHO}, {AMOUNT} (signed), {COUNT} and {DAYS}; <see cref="lineForDays"/> is used instead when the result lasts.
/// </summary>
public class PhobosMailResultDef : Def
{
    /// <summary>"{WHO}: goodwill {AMOUNT}".</summary>
    [MustTranslate] public string line = "{WHO}: {AMOUNT}";
    /// <summary>"{COUNT} people at {WHO}: {AMOUNT} mood for {DAYS} days"; empty for the same as <see cref="line"/>.</summary>
    [MustTranslate] public string lineForDays = "";
    public MailResultMark mark = MailResultMark.Dot;
    public Color colour = new(0.75f, 0.75f, 0.75f);
    /// <summary>Where it stands in a letter's list, lowest first.</summary>
    public int order;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (line.NullOrEmpty()) yield return "line is empty";
    }
}

/// <summary>
/// What came of a letter, kept as data (Framework 0.505.0; MA11): a kind, an amount, who or where, and when. Saved with the letter or the sent piece it belongs to. Its words for
/// who are kept as they were, so it reads the same when the place is no more.
/// </summary>
public sealed class MailResult : IExposable
{
    public PhobosMailResultDef? kind;
    /// <summary>How much: +2 goodwill, -40 silver, +6 mood.</summary>
    public float amount;
    /// <summary>How many it touched, such as the people at a home; nought for none to count.</summary>
    public int count;
    /// <summary>How long it lasts, in days; nought for something done once.</summary>
    public float days;
    /// <summary>Who or where, in words.</summary>
    public string who = "";
    /// <summary>The place it is about, while it stands.</summary>
    public WorldObject? place;
    /// <summary>When it happened, in ticks since the year nought.</summary>
    public long at;

    public MailResult() { }

    public MailResult(PhobosMailResultDef kind, float amount, string who, WorldObject? place = null, int count = 0, float days = 0f)
    {
        this.kind = kind;
        this.amount = amount;
        this.who = who;
        this.place = place;
        this.count = count;
        this.days = days;
        at = GameNow.TicksAbs();
    }

    /// <summary>The line it is shown as.</summary>
    public string Line
    {
        get
        {
            if (kind == null) return who;
            string format = days > 0f && !kind.lineForDays.NullOrEmpty() ? kind.lineForDays : kind.line;
            string signed = (amount > 0f ? "+" : "") + amount.ToString("0.#");
            return format.Formatted(who.Named("WHO"), signed.Named("AMOUNT"), count.Named("COUNT"), days.ToString("0.#").Named("DAYS")).Resolve();
        }
    }

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving && place is { Destroyed: true }) place = null;
        Scribe_Defs.Look(ref kind, "PhobosKind");
        Scribe_Values.Look(ref amount, "PhobosAmount");
        Scribe_Values.Look(ref count, "PhobosCount");
        Scribe_Values.Look(ref days, "PhobosDays");
        Scribe_Values.Look(ref who, "PhobosWho", "");
        Scribe_References.Look(ref place, "PhobosPlace");
        Scribe_Values.Look(ref at, "PhobosAt");
    }
}

/// <summary>How a piece the colony sent ended (Framework 0.505.0; MA40). Saved by name.</summary>
public enum MailSentState
{
    /// <summary>It came there; nothing came back, as for a piece that needs no answer.</summary>
    Arrived,
    /// <summary>An answer came.</summary>
    Answered,
    /// <summary>It was lost on the way, or the place was gone.</summary>
    Lost,
    /// <summary>The colony called it back before it left.</summary>
    CalledBack,
}

/// <summary>
/// A piece the colony sent, kept once it is done (Framework 0.505.0; MA40 to MA44): to whom, what, when it went and by which way, how it ended, the letter that answered it,
/// and what came of it. Small: about a third of a letter. Whoever carries mail makes one when a piece is let go (<see cref="PhobosMail.KeepSent"/>).
/// </summary>
public sealed class MailSent : IExposable
{
    /// <summary>The piece's own number, as its carrier knows it; the answer letter carries the same (<see cref="PhobosMessage.piece"/>).</summary>
    public int piece;
    /// <summary>What it was, in words, and its kind as the carrier names it, for its picture.</summary>
    public string what = "";
    public string kindName = "";
    public string to = "";
    public WorldObject? place;
    public MapParent? home;
    public long sentAt, endedAt;
    public string way = "";
    public MailSentState state;
    /// <summary>How big it was, there and back, in kilobytes (Framework 0.1064.0; files-and-sizes.md, DF1): nought for what was not sent, or was sent before that.</summary>
    public float kilobytesThere, kilobytesBack;
    /// <summary>The letter of ours it answered, by its number; nought for none (MA41: threads).</summary>
    public int answers;
    public List<MailResult> results = new();

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving && place is { Destroyed: true }) place = null;
        if (Scribe.mode == LoadSaveMode.Saving && home is { Destroyed: true }) home = null;
        Scribe_Values.Look(ref piece, "PhobosPiece");
        Scribe_Values.Look(ref what, "PhobosWhat", "");
        Scribe_Values.Look(ref kindName, "PhobosKindName", "");
        Scribe_Values.Look(ref to, "PhobosTo", "");
        Scribe_References.Look(ref place, "PhobosPlace");
        Scribe_References.Look(ref home, "PhobosHome");
        Scribe_Values.Look(ref sentAt, "PhobosSentAt");
        Scribe_Values.Look(ref endedAt, "PhobosEndedAt");
        Scribe_Values.Look(ref way, "PhobosWay", "");
        Scribe_Values.Look(ref state, "PhobosState");
        Scribe_Values.Look(ref answers, "PhobosAnswers");
        Scribe_Values.Look(ref kilobytesThere, "PhobosKilobytesThere");
        Scribe_Values.Look(ref kilobytesBack, "PhobosKilobytesBack");
        Scribe_Collections.Look(ref results, "PhobosResults", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        results ??= new List<MailResult>();
        results.RemoveAll(static result => result == null);
    }
}

/// <summary>The kinds of result the Framework's own mail and its users write most (Framework 0.505.0).</summary>
[RimWorld.DefOf]
public static class PhobosMailResultDefOf
{
    public static PhobosMailResultDef PhobosMailResult_Goodwill = null!;
    public static PhobosMailResultDef PhobosMailResult_Favour = null!;
    public static PhobosMailResultDef PhobosMailResult_Mood = null!;
    public static PhobosMailResultDef PhobosMailResult_Opinion = null!;
    public static PhobosMailResultDef PhobosMailResult_Silver = null!;
    public static PhobosMailResultDef PhobosMailResult_Trust = null!;

    static PhobosMailResultDefOf() => RimWorld.DefOfHelper.EnsureInitializedInCtor(typeof(PhobosMailResultDefOf));
}
