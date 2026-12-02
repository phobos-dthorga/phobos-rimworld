using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What sending and answering a kind of satellite mail do, beyond its Def's goodwill (Radio 0.144.0). On its own, nothing.</summary>
public class SatelliteMailWorker
{
    public SatelliteMailDef Def { get; internal set; } = null!;

    /// <summary>A reason of this kind's own why it cannot go now, or null.</summary>
    public virtual string? Refusal(Map home, Settlement town) => null;

    /// <summary>It was handed to the station.</summary>
    public virtual void Sent(Map home, Settlement town) { }

    /// <summary>Its answer is home.</summary>
    public virtual void Answered(Map home, Settlement town) { }

    /// <summary>A line the town writes back, of its Def's own; empty with none.</summary>
    protected string Reply(Map home, Settlement town) =>
        Def.replies.Count == 0 ? "" : Def.replies.RandomElement().Formatted(town.Label.Named("TOWN"), home.Parent.Label.Named("HOME"),
            (town.Faction?.Name ?? "").Named("FACTION")).Resolve();
}

/// <summary>A letter to a town and its answer: the words come as one of the game's letters, and goodwill with them.</summary>
public sealed class SatelliteMailLetter : SatelliteMailWorker
{
    public override void Answered(Map home, Settlement town)
    {
        string text = "PhobosRadioMail_LetterHome".Translate(town.Label.Named("TOWN"), (town.Faction?.Name ?? "").Named("FACTION"), Reply(home, town).Named("REPLY")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadioMail_LetterHomeLabel".Translate(town.Label.Named("TOWN")), text, LetterDefOf.PositiveEvent, new GlobalTargetInfo(town), town.Faction);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioMail_LetterLog".Translate(town.Label.Named("TOWN")).Resolve());
    }
}

/// <summary>Pictures swapped by satellite: both go in the album, and theirs comes clean, as data does.</summary>
public sealed class SatelliteMailPicture : SatelliteMailWorker
{
    public override void Sent(Map home, Settlement town) => RadioSstv.MailedOut(home);

    public override void Answered(Map home, Settlement town)
    {
        RadioSstv.MailedBack(town);
        string text = "PhobosRadioMail_PictureHome".Translate(town.Label.Named("TOWN")).Resolve();
        RadioLog.Add(RadioLogKind.Friend, text);
        Messages.Message(text, new GlobalTargetInfo(town), MessageTypeDefOf.PositiveEvent, historical: false);
    }
}

/// <summary>A book the town scanned and sent page by page: one of its Def's kinds, printed beside a powered station.</summary>
public sealed class SatelliteMailBook : SatelliteMailWorker
{
    public override void Answered(Map home, Settlement town)
    {
        if (Def.books.Where(book => book != null).RandomElementWithFallback() is not { } kind) return;
        if (BookUtility.MakeBook(kind, ArtGenerationContext.Outsider, QualityGenerator.Trader) is not { } book) return;
        Thing? station = FactionDoctors.StationEnds(home).FirstOrDefault()?.End.Thing;
        GenPlace.TryPlaceThing(book, station?.Position ?? DropCellFinder.TradeDropSpot(home), home, ThingPlaceMode.Near);
        string text = "PhobosRadioMail_BookHome".Translate(town.Label.Named("TOWN"), book.LabelCap.Named("BOOK"), Reply(home, town).Named("REPLY")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadioMail_BookHomeLabel".Translate(), text, LetterDefOf.PositiveEvent, new LookTargets(book), town.Faction);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioMail_BookLog".Translate(town.Label.Named("TOWN"), book.LabelCap.Named("BOOK")).Resolve());
    }
}
