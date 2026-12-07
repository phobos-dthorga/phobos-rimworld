using HarmonyLib;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A QSL card you can hold (Radio 0.66.0; docs/development/radio-qsl-in-play.md, part 1, the owner's words of 28 Nov 2026: "every stored
/// record is a truly realized book (or in this case a QSL card) that pawns can interact with, read, etc. for mood benefits"): the game's
/// own book, so colonists read it with the game's reading job, keep it on a shelf or a QSL wall, and the logbook card it confirms rides
/// with it. It arrives by the bureau (<see cref="RadioQsl.Bureau"/>).
/// </summary>
public class QslCardBook : Book
{
    static readonly AccessTools.FieldRef<Book, string> TitleRef = AccessTools.FieldRefAccess<Book, string>("title");
    static readonly AccessTools.FieldRef<Book, string> DescriptionRef = AccessTools.FieldRefAccess<Book, string>("description");

    /// <summary>The logbook card it confirms (kept whole with it, so it reads the same after its settlement is gone).</summary>
    public QslCard? Card;

    /// <summary>Makes the card's item for a logbook card, with its title and words.</summary>
    public static QslCardBook Make(QslCard card)
    {
        var book = (QslCardBook)ThingMaker.MakeThing(RadioQslDefOf.PhobosRadio_QslCard);
        book.Card = card;
        book.Write();
        return book;
    }

    /// <summary>A card's words come from its contact, not the game's book namer.</summary>
    public override void GenerateBook(Pawn? author = null, long? fixedDate = null) => Write();

    void Write()
    {
        if (Card == null) return;
        string call = Card.Call.Length > 0 ? Card.Call : Card.Place;
        TitleRef(this) = "PhobosRadioQsl_ItemTitle".Translate(call.Named("CALL"), Card.Place.Named("PLACE")).Resolve();
        DescriptionRef(this) = "PhobosRadioQsl_ItemDescription".Translate(Card.Operator.Named("OPERATOR"), call.Named("CALL"),
            Card.Place.Named("PLACE"), Card.From.Named("FACTION"), Card.Report.Named("REPORT"), WorldDistance.Text(Card.Kilometres).Named("KM")).Resolve();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref Card, "PhobosQslCard");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) Write();
    }
}

/// <summary>Reading a QSL card leaves a small memory (Radio 0.66.0): more for a contact far away. Figures authored.</summary>
public class BookOutcomeProperties_QslMemory : BookOutcomeProperties
{
    public ThoughtDef? thought;
    /// <summary>A card from this far or further (tiles), and one from a ship in orbit, leaves the memory's second stage.</summary>
    public int farTiles = 50;

    public override System.Type DoerClass => typeof(ReadingOutcomeDoerQslMemory);
}

public class ReadingOutcomeDoerQslMemory : BookOutcomeDoer
{
    public new BookOutcomeProperties_QslMemory Props => (BookOutcomeProperties_QslMemory)props;

    public override bool DoesProvidesOutcome(Pawn reader) => Props.thought != null;

    public override void OnReadingTick(Pawn reader, float factor)
    {
        if (Props.thought is not { } def || reader.needs?.mood?.thoughts?.memories is not { } memories) return;
        if (memories.GetFirstMemoryOfDef(def) != null) return;
        bool far = Book is QslCardBook { Card: { } card } && (card.Tiles >= Props.farTiles || card.Kind is QslContact.Rare or QslContact.Expedition or QslContact.Ship);
        memories.TryGainMemory((Thought_Memory)ThoughtMaker.MakeThought(def, far ? 1 : 0));
        if (Seen.Wants("radio.qsl-card-read", reader)) Seen.Note("radio.qsl-card-read", reader, Book.Label, far ? "far" : "near");
    }

    public override string GetBenefitsString(Pawn? reader = null) =>
        (Book is QslAwardBook ? "PhobosRadioQsl_AwardReadBenefit" : "PhobosRadioQsl_ReadBenefit").Translate().Resolve();
}

/// <summary>
/// An award on paper (the owner's list of 8 Dec 2026: "Our QSL walls don't accept awards"): the bureau's certificate as the game's own
/// book, so a QSL wall holds it beside the cards and colonists take it down to read, as a card. The QSL wall is the game's bookcase,
/// which holds only books; the framed certificate posted before is furniture, and hangs on a wall by itself instead.
/// </summary>
public class QslAwardBook : Book
{
    static readonly AccessTools.FieldRef<Book, string> TitleRef = AccessTools.FieldRefAccess<Book, string>("title");
    static readonly AccessTools.FieldRef<Book, string> DescriptionRef = AccessTools.FieldRefAccess<Book, string>("description");

    /// <summary>The award's name, as the logbook gives it. Saved.</summary>
    public string Award = "";

    /// <summary>Makes the paper for an award.</summary>
    public static QslAwardBook Make(string award)
    {
        var book = (QslAwardBook)ThingMaker.MakeThing(RadioQslDefOf.PhobosRadio_AwardPaper);
        book.Award = award;
        book.Write();
        return book;
    }

    public override void GenerateBook(Pawn? author = null, long? fixedDate = null) => Write();

    void Write()
    {
        if (Award.Length == 0) return;
        TitleRef(this) = Award;
        DescriptionRef(this) = "PhobosRadioQsl_CertificateText".Translate(Award.Named("AWARD"), Faction.OfPlayer.Name.Named("COLONY")).Resolve();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref Award, "PhobosQslAward", "");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) Write();
    }
}

[DefOf]
public static class RadioQslDefOf
{
    public static ThingDef PhobosRadio_QslCard = null!;
    public static ThingDef PhobosRadio_QslCertificate = null!;
    public static ThingDef PhobosRadio_AwardPaper = null!;

    static RadioQslDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioQslDefOf));
}
