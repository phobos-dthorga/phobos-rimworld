using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A round letter (Radio 0.304.0; docs/development/radio-mail-answers.md, MA54): once a season, with two or more of the colony's homes on the air, the home the others report to
/// starts one letter that goes from home to home through the colony's own post. At each, somebody there adds a line about the place, from its own news, and everybody there reads
/// what the others wrote; it comes back whole to where it began, a picture of the colony in its own words. Nothing to press: it rides each home's "Who writes".
/// <para>Cost: once a game day, a look at whether a round is due (the kept letters, newest first, until one older than a season); then once a home, when the letter comes, a few
/// lines of its news. Nothing is saved beyond the letter itself.</para>
/// </summary>
public static class RoundLetters
{
    /// <summary>How often a round starts: a season [A].</summary>
    public const int EveryDays = 15;

    const string FactFrom = "roundFrom", FactNext = "roundNext", FactSentAt = "roundAt";
    /// <summary>The thought's stages: the letter passed through, and it came back whole.</summary>
    const int StagePassed = 0, StageBack = 1;

    static long Now => Find.TickManager.TicksAbs;
    static long Every => (long)EveryDays * GenDate.TicksPerDay;

    /// <summary>When the last round began, read from the kept letters once a game, then kept here; for the game it was read in.</summary>
    static long lastStart;
    static Game? lastGame;

    internal static void Daily()
    {
        if (HomeReports.Main is not { Map: { } start } main || !SatelliteMail.HasStation(start)) return;
        if (lastGame != Current.Game) (lastGame, lastStart) = (Current.Game, LastKept());
        if (lastStart > 0 && Now - lastStart < Every) return;
        List<MapParent> others = Reached(start, SatelliteMail.Homes(start));
        if (others.Count == 0) return;
        if (PhobosMail.SenderOf(PhobosMail.KeyOf(main)) is { } sender && OwnPost.Unwanted(sender)) return;
        if (WriterAt(start) is not { } writer) return;
        var letter = new PhobosMessage(RoundDefOf.PhobosRadio_RoundLetter, MailGrade.Routine, "PhobosRadioRound_Subject".Translate(main.LabelCap.Named("HOME")).Resolve(),
            "PhobosRadioRound_Opening".Translate(main.LabelCap.Named("HOME")).Resolve() + "\n\n" + Line(start, writer))
        {
            signed = writer.LabelShort, kilobytes = OwnPost.LetterKilobytes,
        };
        letter.data = MailFactsRule.Set("", FactFrom, new[] { main.ID.ToString(CultureInfo.InvariantCulture) });
        letter.data = MailFactsRule.Set(letter.data, FactSentAt, new[] { Now.ToString(CultureInfo.InvariantCulture) });
        letter.data = MailFactsRule.Set(letter.data, FactNext, others.Skip(1).Select(static home => home.ID.ToString(CultureInfo.InvariantCulture)));
        OwnPost.From(letter, PhobosMail.KeyOf(main), main.LabelCap);
        lastStart = Now;
        SatelliteMail.SendReport(letter, start, others[0]);
        if (Seen.Wants("radio.round-letter", null, "start")) Seen.Note("radio.round-letter", null, main.LabelCap + ", " + (others.Count + 1) + " homes", "start");
    }

    /// <summary>When the last round kept in the mail began; 0 with none in the last season.</summary>
    static long LastKept()
    {
        foreach (PhobosMessage message in PhobosMail.Messages.Reverse())
            if (message.kind == RoundDefOf.PhobosRadio_RoundLetter && MailFactsRule.Get(message.data, FactSentAt).FirstOrDefault() is { } text
                && long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long at)) return at;
        return 0;
    }

    /// <summary>Those of the homes with a station that the colony's post reaches from here now, in their order.</summary>
    static List<MapParent> Reached(Map from, IEnumerable<MapParent> homes) =>
        homes.Where(home => home.Map is { } map && SatelliteMail.HasStation(map) && SatelliteMail.Estimate(RoadDefOf.PhobosRadio_OwnPost, from, home, OwnPost.LetterKilobytes, 0f) != null).ToList();

    static Pawn? WriterAt(Map home) =>
        home.mapPawns.FreeColonistsSpawned.Where(RoadPost.Able).OrderByDescending(static pawn => pawn.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).FirstOrDefault();

    /// <summary>A home's line: its writer, and the first of its standing news, good before bad; or that all is quiet, with how many they are.</summary>
    static string Line(Map home, Pawn writer)
    {
        List<PhobosNews> news = PhobosReports.Standing(home);
        string said = news.OrderBy(static each => each.trouble).Select(static each => each.Line).FirstOrDefault(static line => line.Length > 0)
            ?? "PhobosRadioRound_Quiet".Translate(home.mapPawns.FreeColonistsCount.Named("COUNT")).Resolve();
        return "PhobosRadioRound_Line".Translate(home.Parent.LabelCap.Named("HOME"), writer.LabelShortCap.Named("WRITER"), said.Named("NEWS")).Resolve();
    }

    /// <summary>
    /// It has come to a home. On the way round, somebody there adds a line, everyone there reads it, and it goes on to the next home the post reaches, or back to where it began;
    /// true then, as it is not kept here. Back where it began, false: it is kept and read out.
    /// </summary>
    internal static bool PassOn(PhobosMessage message, Map home)
    {
        if (message.kind != RoundDefOf.PhobosRadio_RoundLetter) return false;
        int from = MailFactsRule.Numbers(message.data, FactFrom).FirstOrDefault();
        if (home.Parent.ID == from)
        {
            Read(message, home, StageBack);
            if (Seen.Wants("radio.round-letter", null, "back"))
                Seen.Note("radio.round-letter", null, home.Parent.LabelCap + ", " + message.marks.Count + " postmarks", "back");
            return false;
        }
        if (WriterAt(home) is { } writer) 
        {
            message.words += "\n\n" + Line(home, writer);
            message.Weigh();
        }
        Read(message, home, StagePassed);
        var next = new HashSet<int>(MailFactsRule.Numbers(message.data, FactNext));
        List<MapParent> ahead = Reached(home, Find.Maps.Select(static map => map.Parent).Where(parent => next.Contains(parent.ID)));
        MapParent? to = ahead.FirstOrDefault() ?? Reached(home, Find.Maps.Select(static map => map.Parent).Where(parent => parent.ID == from)).FirstOrDefault();
        if (to == null)
        {
            // Nothing takes it on or back from here now: it is kept here instead, whole so far.
            message.note = "PhobosRadioRound_Stopped".Translate(home.Parent.LabelCap.Named("HOME")).Resolve();
            return false;
        }
        next.Remove(to.ID);
        message.data = MailFactsRule.Set(message.data, FactNext, next.Select(static id => id.ToString(CultureInfo.InvariantCulture)));
        SatelliteMail.SendReport(message, home, to);
        if (Seen.Wants("radio.round-letter", null, "passed")) Seen.Note("radio.round-letter", null, home.Parent.LabelCap + " to " + to.LabelCap, "passed");
        return true;
    }

    /// <summary>Everyone at the home reads it: a little lift, shown under the letter.</summary>
    static void Read(PhobosMessage message, Map home, int stage)
    {
        ThoughtDef thought = RoundDefOf.PhobosRadio_RoundLetterRead;
        List<Pawn> readers = home.mapPawns.FreeColonistsSpawned.ToList();
        foreach (Pawn reader in readers) reader.needs?.mood?.thoughts?.memories?.TryGainMemory((Thought_Memory)ThoughtMaker.MakeThought(thought, stage));
        if (readers.Count > 0)
            message.results.Add(new MailResult(PhobosMailResultDefOf.PhobosMailResult_Mood, thought.stages[stage].baseMoodEffect,
                "PhobosRadioRound_ResultWho".Translate(readers.Count.Named("COUNT"), home.Parent.LabelCap.Named("HOME")).Resolve(), home.Parent, readers.Count, thought.durationDays));
    }
}

[DefOf]
public static class RoundDefOf
{
    public static PhobosMailKindDef PhobosRadio_RoundLetter = null!;
    public static ThoughtDef PhobosRadio_RoundLetterRead = null!;

    static RoundDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RoundDefOf));
}
