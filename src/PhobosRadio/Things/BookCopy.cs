using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Items;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A printed copy of one of the game's books (Radio 0.153.0; docs/development/radio-data-links.md, "What your own colonies send each other"): the same title,
/// words and lessons, one quality lower, worth no more than the paper, and never copied again. It looks and reads as its original's kind of book does:
/// it takes that kind's figures for its own, so another mod's book copies as well as the game's.
/// </summary>
public class BookCopy : Book, IPhobosStudyWork
{
    /// <summary>The research projects a schematic's part gives to, and how much: the game keeps them to itself.</summary>
    static readonly AccessTools.FieldRef<ReadingOutcomeDoerGainResearch, Dictionary<ResearchProjectDef, float>> ResearchValues =
        AccessTools.FieldRefAccess<ReadingOutcomeDoerGainResearch, Dictionary<ResearchProjectDef, float>>("values");

    ThingDef? original;

    /// <summary>
    /// Read as research work too (Radio 0.471.0; the owner's cards of 14 Dec 2026: a setting, off, "for those who really want it", and limited): a copy that gives
    /// research, while the setting is on and one of the projects it gives to is the research in hand. Read for recreation, it is the game's own book as before.
    /// </summary>
    public bool StudiedAs(WorkTypeDef work) =>
        work == WorkTypeDefOf.Research && RadioMod.Settings.studyCopiedSchematics && Find.ResearchManager.GetProject() is { } inHand
        && BookComp.Doers.OfType<ReadingOutcomeDoerGainResearch>().Any(doer => ResearchValues(doer)?.ContainsKey(inHand) == true);

    /// <summary>What its original was: a novel, a textbook, a schematic, another mod's kind.</summary>
    public ThingDef? Original => original;

    public override Graphic Graphic => original?.graphicData?.Graphic ?? base.Graphic;

    /// <summary>
    /// Whether a book can be scanned: a plain book with something in it to read. Not a copy, nor a book that is more than its pages (another mod's own
    /// class, or one whose reading harms the mind), nor one whose only worth is the one secret it holds.
    /// </summary>
    public static bool CanCopy(Book book) =>
        book.GetType() == typeof(Book) && book.BookComp?.Props.doers is { Count: > 0 } && book.MentalBreakChancePerHour <= 0f && book.IsReadable
        && book.BookComp.Doers.Any(doer => doer is not BookOutcomeDoer_GiveQuest);

    public static BookCopy Of(Book book)
    {
        var copy = (BookCopy)ThingMaker.MakeThing(HomeDataDefOf.PhobosRadio_BookCopy);
        copy.original = book.def;
        copy.BookComp.Initialize(book.BookComp.Props);
        QualityCategory was = book.TryGetQuality(out QualityCategory quality) ? quality : QualityCategory.Normal;
        var now = (QualityCategory)Math.Max((int)QualityCategory.Awful, (int)was - 1);
        copy.GetComp<CompQuality>().SetQuality(now, ArtGenerationContext.Colony);
        foreach (BookOutcomeDoer doer in copy.BookComp.Doers)
        {
            // The secret a book may hold is told once, by the book itself.
            if (doer is BookOutcomeDoer_GiveQuest) continue;
            if (book.BookComp.Doers.FirstOrDefault(theirs => theirs.GetType() == doer.GetType()) is { } from) CopyFields(from, doer, Share(doer, was, now));
        }
        copy.SetJoyFactor(book.JoyFactor * BookUtility.GetNovelJoyFactorForQuality(now) / BookUtility.GetNovelJoyFactorForQuality(was));
        BookWords.Set(copy, "PhobosRadioHomes_CopyTitle".Translate(book.Title.Named("TITLE")).Resolve(), book.FlavorUI);
        return copy;
    }

    /// <summary>What a lower quality leaves of what a book teaches, by the game's own figures.</summary>
    static float Share(BookOutcomeDoer doer, QualityCategory was, QualityCategory now) => doer switch
    {
        ReadingOutcomeDoerGainAnomalyResearch => BookUtility.GetAnomalyExpForQuality(now) / BookUtility.GetAnomalyExpForQuality(was),
        ReadingOutcomeDoerGainResearch => BookUtility.GetResearchExpForQuality(now) / BookUtility.GetResearchExpForQuality(was),
        BookOutcomeDoerGainSkillExp => BookUtility.GetSkillExpForQuality(now) / BookUtility.GetSkillExpForQuality(was),
        _ => 1f,
    };

    /// <summary>Copies what one book's part holds of its own into another's: lists and tables as new ones, and figures in a table by the share left.</summary>
    static void CopyFields(BookOutcomeDoer from, BookOutcomeDoer to, float share)
    {
        for (Type? type = from.GetType(); type != null && type != typeof(BookOutcomeDoer) && type != typeof(ReadingOutcomeDoer); type = type.BaseType)
            foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (field.IsInitOnly) continue;
                object? value = field.GetValue(from);
                if (value is IDictionary or IList && value is not Array) value = Activator.CreateInstance(value.GetType(), value);
                if (share != 1f && value is IDictionary table)
                    foreach (object key in table.Keys.Cast<object>().ToList())
                        if (table[key] is float figure) table[key] = figure * share;
                field.SetValue(to, value);
            }
    }

    /// <summary>A copy's words are its original's, never the game's book namer's.</summary>
    public override void GenerateBook(Pawn? author = null, long? fixedDate = null) { }

    public override void ExposeData()
    {
        // Before the comps, which need their original's figures to load what they hold.
        Scribe_Defs.Look(ref original, "PhobosCopyOf");
        base.ExposeData();
    }
}

/// <summary>A book copy's reading: with its original's figures, from the first moment it is loaded.</summary>
public class CompBookCopy : CompBook
{
    public override void PostExposeData()
    {
        if (Scribe.mode == LoadSaveMode.LoadingVars && (parent as BookCopy)?.Original?.GetCompProperties<CompProperties_Book>() is { } theirs) props = theirs;
        base.PostExposeData();
    }
}
