using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A year's almanac, printed (Radio 0.380.0; docs/development/living-economy-next.md, AL3; the owner's answer "a Ledger page and a book"): the game's own book,
/// so it stands on a shelf and is read for its pleasure. It keeps the year as it was when printed, so it reads the same after the Ledger has let that year
/// go (20 kept) or the player has renamed it there; its words are written again from that copy in the language of the day.
/// </summary>
public class AlmanacBook : Book
{
    string yearLine = "", home = "?";

    /// <summary>The year it tells, as printed; null for a book from a broken save line.</summary>
    public AlmanacYear? Year => AlmanacYear.Parse(yearLine);

    public static AlmanacBook Make(AlmanacYear year, string home)
    {
        var book = (AlmanacBook)ThingMaker.MakeThing(AlmanacDefOf.PhobosRadio_AlmanacBook);
        book.yearLine = year.ToLine();
        book.home = home;
        book.Write();
        return book;
    }

    /// <summary>Its words are the year's, never the game's book namer's.</summary>
    public override void GenerateBook(Pawn? author = null, long? fixedDate = null) => Write();

    void Write()
    {
        if (Year is not { } year) return;
        BookWords.Set(this, LivingEconomy.YearTitle(year), "PhobosAlmanac_BookWords".Translate(year.year.Named("YEAR"), home.Named("HOME"),
            string.Join("\n\n", LivingEconomy.AlmanacLines(year)).Named("LINES")).Resolve());
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref yearLine, "PhobosAlmanacYear", "");
        Scribe_Values.Look(ref home, "PhobosAlmanacHome", "?");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) Write();
    }
}
