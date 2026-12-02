using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A copy of a book this home owns, printed at the other (Radio 0.153.0): the book itself stays where it is.</summary>
public sealed class HomeDataBook : SatelliteMailWorker
{
    public override List<SatelliteMailChoice> Choices(Map home) =>
        home.listerThings.ThingsInGroup(ThingRequestGroup.Book).Concat(home.listerThings.GetThingsOfType<Building_Bookcase>().SelectMany(bookcase => bookcase.HeldBooks))
            .OfType<Book>().Where(book => BookCopy.CanCopy(book) && !(book.Spawned && book.IsForbidden(Faction.OfPlayer)) && !book.PositionHeld.Fogged(home))
            .OrderBy(book => book.Title).Select(book => new SatelliteMailChoice(book.LabelCap, book)).ToList();

    public override string NothingToSend => "PhobosRadioHomes_NoBook".Translate().Resolve();

    public override Thing? Pack(Thing chosen, Map home) => chosen is Book { Destroyed: false } book && book.MapHeld == home ? BookCopy.Of(book) : null;

    public override void Reached(SatelliteMailItem item, Map there) => HomePrinting.Take(item, there);
}

/// <summary>A copy of a lesson recorded at a station; the tape stays.</summary>
public sealed class HomeDataLesson : SatelliteMailWorker
{
    public override List<SatelliteMailChoice> Choices(Map home) =>
        home.listerThings.ThingsOfDef(HomeDataDefOf.PhobosRadio_RecordedLesson).Concat(home.listerThings.GetThingsOfType<Building_Bookcase>().SelectMany(bookcase => bookcase.HeldBooks))
            .OfType<RecordedLesson>().Where(lesson => lesson.Skill != null && !(lesson.Spawned && lesson.IsForbidden(Faction.OfPlayer))).GroupBy(lesson => lesson.Key).Select(same => same.First())
            .OrderBy(lesson => lesson.Title).Select(lesson => new SatelliteMailChoice(lesson.LabelCap, lesson)).ToList();

    public override string NothingToSend => "PhobosRadioHomes_NoLesson".Translate().Resolve();

    public override Thing? Pack(Thing chosen, Map home) => chosen is RecordedLesson { Destroyed: false } lesson && lesson.MapHeld == home ? lesson.Copy() : null;

    public override void Reached(SatelliteMailItem item, Map there) => HomePrinting.Take(item, there);
}

/// <summary>Drawings worked up from a masterwork: the set itself goes, so that one piece drawn helps with one piece made.</summary>
public sealed class HomeDataDrawings : SatelliteMailWorker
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

    public override void Reached(SatelliteMailItem item, Map there) => HomePrinting.Take(item, there);
}

/// <summary>A letter to the people of another home and their answer: everyone there hears the news, and those with family or a friend here most of all.</summary>
public sealed class HomeDataLetter : SatelliteMailWorker
{
    public override void Reached(SatelliteMailItem item, Map there)
    {
        if (item.HomeMap is not { } home) return;
        int glad = News(there, home);
        Messages.Message("PhobosRadioHomes_LetterThere".Translate(home.Parent.LabelCap.Named("FROM"), there.Parent.LabelCap.Named("HOME"), glad.Named("COUNT")), there.Parent,
            MessageTypeDefOf.PositiveEvent, historical: false);
    }

    public override void AnsweredHome(Map home, Map there)
    {
        News(home, there);
        string text = "PhobosRadioHomes_LetterBack".Translate(there.Parent.LabelCap.Named("FROM"), Reply(home, there.Parent).Named("REPLY")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadioHomes_LetterBackLabel".Translate(there.Parent.LabelCap.Named("FROM")), text, LetterDefOf.PositiveEvent, new GlobalTargetInfo(there.Parent));
        RadioLog.Add(RadioLogKind.Talk, "PhobosRadioHomes_LetterLog".Translate(there.Parent.LabelCap.Named("FROM")).Resolve());
    }

    /// <summary>Everyone at one home hears from another; how many have someone there.</summary>
    static int News(Map at, Map from)
    {
        List<Pawn> there = from.mapPawns.FreeColonists;
        int close = 0;
        foreach (Pawn pawn in at.mapPawns.FreeColonistsSpawned)
        {
            if (pawn.needs?.mood?.thoughts?.memories is not { } memories) continue;
            bool known = there.Any(other => pawn.GetMostImportantRelation(other) != null || pawn.relations != null && pawn.relations.OpinionOf(other) >= Pawn_RelationsTracker.FriendOpinionThreshold);
            memories.TryGainMemory((Thought_Memory)ThoughtMaker.MakeThought(HomeDataDefOf.PhobosRadio_NewsFromHome, known ? 1 : 0));
            if (known) close++;
            if (Seen.Wants("radio.home-letter", pawn, known ? "close" : "other")) Seen.Note("radio.home-letter", pawn, "from " + from.Parent.Label, known ? "close" : "other");
        }
        return close;
    }
}

/// <summary>Views of two homes swapped: both go in the picture album, theirs clean, as data is.</summary>
public sealed class HomeDataPicture : SatelliteMailWorker
{
    public override void SentHome(Map home, Map there) => RadioSstv.MailedOut(home);

    public override void AnsweredHome(Map home, Map there)
    {
        RadioSstv.MailedFrom(there);
        string text = "PhobosRadioHomes_PictureBack".Translate(there.Parent.LabelCap.Named("FROM")).Resolve();
        RadioLog.Add(RadioLogKind.Talk, text);
        Messages.Message(text, there.Parent, MessageTypeDefOf.PositiveEvent, historical: false);
    }
}

[DefOf]
public static class HomeDataDefOf
{
    public static ThingDef PhobosRadio_BookCopy = null!;
    public static ThingDef PhobosRadio_RecordedLesson = null!;
    public static ThingDef PhobosRadio_WorkedDrawings = null!;
    public static ThoughtDef PhobosRadio_NewsFromHome = null!;
    public static JobDef PhobosRadio_RecordLesson = null!;
    public static JobDef PhobosRadio_DrawMasterwork = null!;
    public static JobDef PhobosRadio_PrintHomeData = null!;

    static HomeDataDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(HomeDataDefOf));
}
