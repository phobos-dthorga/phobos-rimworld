using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Tapes;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A copy of a book this home owns, printed at the other (Radio 0.153.0): the book itself stays where it is.</summary>
public class HomeDataBook : SatelliteMailWorker
{
    public override List<SatelliteMailChoice> Choices(Map home) =>
        home.listerThings.ThingsInGroup(ThingRequestGroup.Book).Concat(home.listerThings.GetThingsOfType<Building_Bookcase>().SelectMany(bookcase => bookcase.HeldBooks))
            .OfType<Book>().Where(book => BookCopy.CanCopy(book) && !(book.Spawned && book.IsForbidden(Faction.OfPlayer)) && !book.PositionHeld.Fogged(home))
            .OrderBy(book => book.Title).Select(book => new SatelliteMailChoice(book.LabelCap, book)).ToList();

    public override string NothingToSend => "PhobosRadioHomes_NoBook".Translate().Resolve();

    public override Thing? Pack(Thing chosen, Map home) => chosen is Book { Destroyed: false } book && book.MapHeld == home ? BookCopy.Of(book) : null;

    public override void Reached(SatelliteMailItem item, Map there) => HomePrinting.Take(item, there, Covering(item, there));
}

/// <summary>A copy of a lesson recorded at a station; the tape stays.</summary>
public class HomeDataLesson : SatelliteMailWorker
{
    public override List<SatelliteMailChoice> Choices(Map home) =>
        home.listerThings.ThingsOfDef(HomeDataDefOf.PhobosRadio_RecordedLesson).Concat(home.listerThings.GetThingsOfType<Building_Bookcase>().SelectMany(bookcase => bookcase.HeldBooks))
            .OfType<RecordedLesson>().Where(lesson => lesson.Skill != null && !(lesson.Spawned && lesson.IsForbidden(Faction.OfPlayer))).GroupBy(lesson => lesson.Key).Select(same => same.First())
            .OrderBy(lesson => lesson.Title).Select(lesson => new SatelliteMailChoice(lesson.LabelCap, lesson)).ToList();

    public override string NothingToSend => "PhobosRadioHomes_NoLesson".Translate().Resolve();

    public override Thing? Pack(Thing chosen, Map home) => chosen is RecordedLesson { Destroyed: false } lesson && lesson.MapHeld == home ? lesson.Copy() : null;

    public override void Reached(SatelliteMailItem item, Map there) => HomePrinting.Take(item, there, Covering(item, there));
}

/// <summary>Drawings worked up from a masterwork: the set itself goes, so that one piece drawn helps with one piece made.</summary>
public class HomeDataDrawings : SatelliteMailWorker
{
    public override List<SatelliteMailChoice> Choices(Map home) =>
        home.listerThings.ThingsOfDef(HomeDataDefOf.PhobosRadio_WorkedDrawings).OfType<WorkedDrawings>().Where(drawings => drawings.Piece != null && !drawings.IsForbidden(Faction.OfPlayer))
            .OrderBy(drawings => drawings.LabelNoCount).Select(drawings => new SatelliteMailChoice(drawings.LabelCapNoCount, drawings)).ToList();

    public override string NothingToSend => "PhobosRadioHomes_NoDrawings".Translate().Resolve();

    public override Thing? Pack(Thing chosen, Map home)
    {
        if (chosen is not WorkedDrawings { Destroyed: false, Spawned: true } || chosen.Map != home) return null;
        chosen.DeSpawn();
        return chosen;
    }

    public override void Reached(SatelliteMailItem item, Map there) => HomePrinting.Take(item, there, Covering(item, there));
}

/// <summary>A letter to the people of another home and their answer: everyone there hears the news, and those with family or a friend here most of all.</summary>
public class HomeDataLetter : SatelliteMailWorker
{
    public override void Reached(SatelliteMailItem item, Map there)
    {
        if (item.HomeMap is not { } home) return;
        RadioMail.HomeLetter(item, home, there, Writes(home, there), News(there, home), answer: false);
    }

    public override void AnsweredHome(SatelliteMailItem item, Map home, Map there)
    {
        RadioMail.HomeLetter(item, there, home, Reply(home, there.Parent), News(home, there), answer: true);
        RadioLog.Add(RadioLogKind.Talk, "PhobosRadioHomes_LetterLog".Translate(there.Parent.LabelCap.Named("FROM")).Resolve());
    }

    /// <summary>The stage of a tie between two homes from which everyone feels a letter as dearly as those with someone there (MA15) [A].</summary>
    public const int DearFrom = 3;

    /// <summary>Everyone at one home hears from another; how many have someone there, and how many others heard it. Between homes close by their letters, everyone does.</summary>
    static (int Close, int Others) News(Map at, Map from)
    {
        List<Pawn> there = from.mapPawns.FreeColonists;
        int close = 0, others = 0;
        bool dear = MailTies.Stage(at.Parent, from.Parent) >= DearFrom;
        foreach (Pawn pawn in at.mapPawns.FreeColonistsSpawned)
        {
            if (pawn.needs?.mood?.thoughts?.memories is not { } memories) continue;
            bool known = dear || there.Any(other => pawn.GetMostImportantRelation(other) != null || pawn.relations != null && pawn.relations.OpinionOf(other) >= Pawn_RelationsTracker.FriendOpinionThreshold);
            memories.TryGainMemory((Thought_Memory)ThoughtMaker.MakeThought(HomeDataDefOf.PhobosRadio_NewsFromHome, known ? 1 : 0));
            if (known) close++;
            else others++;
            if (Seen.Wants("radio.home-letter", pawn, known ? "close" : "other")) Seen.Note("radio.home-letter", pawn, "from " + from.Parent.Label, known ? "close" : "other");
        }
        return (close, others);
    }
}

/// <summary>Views of two homes swapped: both go in the picture album, theirs clean, as data is.</summary>
public class HomeDataPicture : SatelliteMailWorker
{
    public override void SentHome(Map home, Map there) => RadioSstv.MailedOut(home);

    public override void AnsweredHome(SatelliteMailItem item, Map home, Map there)
    {
        RadioMail.Picture(item, home, there.Parent, RadioSstv.MailedFrom(there, item.quality));
        RadioLog.Add(RadioLogKind.Talk, "PhobosRadioHomes_PictureBack".Translate(there.Parent.LabelCap.Named("FROM")).Resolve());
    }
}

[DefOf]
public static class HomeDataDefOf
{
    public static ThingDef PhobosRadio_BookCopy = null!;
    public static ThingDef PhobosRadio_RecordedLesson = null!;
    public static ThingDef PhobosRadio_WorkedDrawings = null!;
    public static ThoughtDef PhobosRadio_NewsFromHome = null!;
    public static ThoughtDef PhobosRadio_ThankedForLesson = null!;
    public static ThoughtDef PhobosRadio_ToldNotNow = null!;
    public static JobDef PhobosRadio_RecordLesson = null!;
    public static JobDef PhobosRadio_DrawMasterwork = null!;
    public static JobDef PhobosRadio_PrintHomeData = null!;

    static HomeDataDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(HomeDataDefOf));
}

/// <summary>A copy of a tape to another home (Radio 0.221.0; docs/development/radio-care-mail.md, CL22): a voice, for whoever it was recorded for. The copy shares the tape's wear.</summary>
public class HomeDataTape : SatelliteMailWorker
{
    /// <summary>Which tapes it sends: those with pictures are far larger, so they are a kind of mail by themselves.</summary>
    protected virtual bool Pictures => false;

    public override List<SatelliteMailChoice> Choices(Map home) => TapeArchive.At(home).Where(place => place.Tape.Pictures == Pictures && !(place.Tape.Spawned && place.Tape.IsForbidden(Faction.OfPlayer)))
        .GroupBy(static place => place.Tape.Key).Select(static same => same.First().Tape).OrderBy(static tape => tape.ListenerName).ThenBy(static tape => tape.Title)
        .Select(static tape => new SatelliteMailChoice(tape.Title, tape)).ToList();

    public override string NothingToSend => "PhobosRadioTapes_NoTape".Translate().Resolve();

    public override Thing? Pack(Thing chosen, Map home) => chosen is PhobosTape { Destroyed: false } tape && tape.MapHeld == home ? tape.Copy() : null;

    public override void Reached(SatelliteMailItem item, Map there)
    {
        string title = (item.content as PhobosTape)?.Title ?? "?";
        // Radio 0.635.0 (DF6): a small copy does less for whoever hears it. The tape it was copied from is as good as it was.
        (item.content as PhobosTape)?.Weaken(item.Worth);
        HomePrinting.Take(item, there, Covering(item, there));
        if (Seen.Wants("radio.tape-sent-home")) Seen.Note("radio.tape-sent-home", null, title + " to " + there.Parent.Label);
    }
}

/// <summary>The same for a tape with pictures (Radio 0.222.0): a counsellor's video, sent on to wherever its listener is now.</summary>
public sealed class HomeDataVideo : HomeDataTape
{
    protected override bool Pictures => true;
    public override string NothingToSend => "PhobosRadioTapes_NoVideo".Translate().Resolve();
}
