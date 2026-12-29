using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Notices;

/// <summary>
/// A kind of notice (Framework 0.646.0; docs/development/notices.md, NT1): something that happened, which one of our systems tells the player of, such as a
/// computer's job done or a part failed. It names the system it belongs to (<see cref="group"/>, as the mailbox's Senders page groups it), how loud it is until
/// the player chooses (<see cref="telling"/>, or as its <see cref="grade"/> says), and whether it is kept in the mail to be read again. In XML alone, so another
/// mod adds its own kinds with a Def. The player's choice is made per kind, on the Senders page, where each kind is a sender of the colony's own.
/// </summary>
public class PhobosNoticeKindDef : Def
{
    /// <summary>The system it belongs to, in words, as the Senders page groups the colony's own: "computers".</summary>
    [MustTranslate] public string groupLabel = "";
    /// <summary>How urgent it is: the mail's grades, which say how it tells the player until they choose.</summary>
    public MailGrade grade = MailGrade.Routine;
    /// <summary>How it tells the player until they choose, by name (PopUp, Letter, Lamp, Message, InboxOnly or Off); empty for as its grade says.</summary>
    public string telling = "";
    /// <summary>It is kept in the mail, to be read again and found later; otherwise it is only shown.</summary>
    public bool kept = true;
    /// <summary>Its line is shown as bad news (red) rather than plain.</summary>
    public bool bad;
    /// <summary>The mail kind its kept notices are filed as, by its defName; empty for the Framework's own report kind.</summary>
    public string mailKind = "";

    [Unsaved] MailTelling? usual;
    [Unsaved] bool read;

    /// <summary>How it tells the player until they choose; null for as its grade says.</summary>
    public MailTelling? Usual
    {
        get
        {
            if (read) return usual;
            (read, usual) = (true, NoticeRule.Parse(telling));
            return usual;
        }
    }

    /// <summary>The key of its sender in the mail: one for each kind.</summary>
    public string SenderKey => NoticeRule.SenderPrefix + defName;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (telling.Length > 0 && NoticeRule.Parse(telling) == null) yield return "telling '" + telling + "' is none of PopUp, Letter, Lamp, Message, InboxOnly or Off";
        if (groupLabel.NullOrEmpty()) yield return "a notice kind needs a groupLabel: the system it belongs to, in words";
    }
}

/// <summary>
/// One of the places on the world a gathered notice is about (Framework 0.978.0; docs/development/signals-intelligence.md, SI61): where, and what it was called then. Saved with
/// the report that keeps it, so its jump still works when nothing stands there any more.
/// </summary>
public sealed class NoticePlace : IExposable
{
    public PlanetTile tile = PlanetTile.Invalid;
    public string name = "";

    public NoticePlace() { }

    public NoticePlace(PlanetTile tile, string name) => (this.tile, this.name) = (tile, name);

    public void ExposeData()
    {
        Scribe_Values.Look(ref tile, "PhobosTile", PlanetTile.Invalid);
        Scribe_Values.Look(ref name, "PhobosName", "");
    }
}

/// <summary>One notice, as sent: what it says, about what, and how urgent.</summary>
public sealed class Notice
{
    public PhobosNoticeKindDef kind = null!;
    /// <summary>Its one line: what a quiet message says, and the subject of its letter.</summary>
    public string line = "";
    /// <summary>All it says, where there is more than its line; its line otherwise.</summary>
    public string words = "";
    public MailGrade grade;
    /// <summary>What it is about, for the line's and the letter's jump: a thing, a place on the world, or nothing.</summary>
    public Thing? thing;
    public WorldObject? place;
    /// <summary>A gathered notice's places, where it is about several (Framework 0.978.0).</summary>
    public IReadOnlyList<NoticePlace> places = Array.Empty<NoticePlace>();
    /// <summary>The colony's home it is about, whose mail keeps it; null for the colony's first.</summary>
    public MapParent? home;

    public LookTargets? Target => TargetOf(thing, place, places);

    /// <summary>What a click on a notice, or on what the mail kept of it, jumps to: its thing, else its place, else the first of its several places; null for nothing.</summary>
    public static LookTargets? TargetOf(Thing? thing, WorldObject? place, IReadOnlyList<NoticePlace> places)
    {
        if (thing is { Destroyed: false }) return new LookTargets(thing);
        if (place is { Destroyed: false }) return new LookTargets(place);
        var all = new List<GlobalTargetInfo>();
        foreach (NoticePlace one in places)
            if (one.tile.Valid) all.Add(new GlobalTargetInfo(one.tile));
        return all.Count > 0 ? new LookTargets(all) : null;
    }
}

/// <summary>Who keeps notices to be read again: the mail (<c>Phobos.Framework.Mail</c>), which sets itself here at start. The layer works without one, showing only.</summary>
public interface INoticeKeeper
{
    /// <summary>How the player has chosen this kind tells them; null for its usual way.</summary>
    MailTelling? Chosen(PhobosNoticeKindDef kind);

    /// <summary>Keeps a notice and tells the player, by their choice or else <paramref name="usual"/>. False when it is not kept: the player has turned the kind off, or the mail is full.</summary>
    bool Keep(Notice notice, MailTelling usual);
}

/// <summary>
/// The colony's notices (Framework 0.646.0; docs/development/notices.md): one way for every system of ours to tell the player that something happened, with one
/// loudness the player sets for each kind, on the mailbox's Senders page. The owner's cards of 13 Dec 2026: a layer under the mail; event letters and messages
/// only (a reply to a click, such as "needs fuel", stays as it is, and so do alerts); the computers kit first, and every other system's notices moved the next time
/// it is worked on. Cost: nothing between notices; a look over the mail's senders when one is sent.
/// </summary>
public static class PhobosNotices
{
    /// <summary>Who keeps them: the mail, set at start.</summary>
    public static INoticeKeeper? Keeper { get; set; }

    /// <summary>
    /// Tells the player of something that happened, as the kind's loudness says or as they have chosen. True when it was told or kept; false when the player has
    /// turned the kind off. What it stands for has happened all the same, and is the caller's.
    /// </summary>
    /// <param name="line">Its one line, the subject of its letter.</param>
    /// <param name="words">All it says, where there is more than its line.</param>
    public static bool Send(PhobosNoticeKindDef kind, string line, Thing? thing = null, WorldObject? place = null, string? words = null, MailGrade? grade = null, MapParent? home = null) =>
        Tell(new Notice { kind = kind, line = line, words = words.NullOrEmpty() ? line : words!, grade = grade ?? kind.grade, thing = thing, place = place, home = home ?? thing?.MapHeld?.Parent });

    /// <summary>
    /// Tells the player of many things at once (Framework 0.978.0; docs/development/signals-intelligence.md, SI61): one headline, and one report with a line for each and a jump to each
    /// place. <b>For any system that would otherwise tell one thing after another</b>: gather what is new, say nothing while there is none, and call this once it is settled. What cannot
    /// wait is never gathered; it goes by <see cref="Send"/> at once. True when it was told or kept; with no lines nothing is told and it is false.
    /// </summary>
    /// <param name="headline">Its one line, usually from <see cref="NoticeRule.Headline"/>: what a quiet message says, and the subject of its report.</param>
    /// <param name="lines">What there is to tell, each a line of its own, the weightiest first.</param>
    /// <param name="places">Where on the world it happened, for the report's jump.</param>
    public static bool Gathered(PhobosNoticeKindDef kind, string headline, IReadOnlyList<string> lines, IReadOnlyList<NoticePlace>? places = null, MailGrade? grade = null, MapParent? home = null)
    {
        if (lines.Count == 0) return false;
        bool told = Tell(new Notice { kind = kind, line = headline, words = lines.ToLineList("- "), grade = grade ?? kind.grade, places = places ?? Array.Empty<NoticePlace>(), home = home });
        if (Seen.Wants("framework.notice-gathered", null, kind.defName))
            Seen.Note("framework.notice-gathered", null, headline, kind.defName, new[] { new KeyValuePair<string, double>("lines", lines.Count), new KeyValuePair<string, double>("places", places?.Count ?? 0) });
        return told;
    }

    static bool Tell(Notice notice)
    {
        (PhobosNoticeKindDef kind, string line) = (notice.kind, notice.line);
        MailTelling usual = NoticeRule.Usual(kind.Usual, notice.grade);
        bool told = kind.kept && Keeper != null ? Keeper.Keep(notice, usual) : Show(notice, Keeper?.Chosen(kind) ?? usual);
        if (Seen.Wants("framework.notice", null, kind.defName)) Seen.Note("framework.notice", null, kind.defName + ": " + line + (told ? "" : " (off)"), kind.defName);
        return told;
    }

    /// <summary>Shows a notice that is not kept, as <paramref name="told"/> says. Lamp and inbox-only, which need the mail, show as a quiet line.</summary>
    public static bool Show(Notice notice, MailTelling told)
    {
        switch (told)
        {
            case MailTelling.Off:
                return false;
            case MailTelling.PopUp:
                Find.WindowStack.Add(new Dialog_MessageBox(notice.words, title: notice.kind.LabelCap + ": " + notice.line));
                return true;
            case MailTelling.Letter:
                Find.LetterStack.ReceiveLetter(notice.line, notice.words, notice.kind.bad ? LetterDefOf.NegativeEvent : LetterDefOf.NeutralEvent, notice.Target ?? LookTargets.Invalid);
                return true;
            default:
                Line(notice);
                return true;
        }
    }

    /// <summary>A notice's quiet line at the top of the screen, which does not pause the game.</summary>
    public static void Line(Notice notice) =>
        Messages.Message(notice.line, notice.Target ?? LookTargets.Invalid, notice.kind.bad ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.NeutralEvent);
}
