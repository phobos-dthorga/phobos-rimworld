using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One thing that could be sent: how the list names it, and the thing.</summary>
public sealed record SatelliteMailChoice(string Label, Thing Thing);

/// <summary>
/// What sending and answering a kind of mail do, beyond its Def's goodwill (Radio 0.144.0). On its own, nothing. A kind goes to towns, or (Radio 0.153.0, its
/// Def's <see cref="SatelliteMailDef.betweenHomes"/>) to the colony's other homes.
/// </summary>
public class SatelliteMailWorker
{
    public SatelliteMailDef Def { get; internal set; } = null!;

    /// <summary>A reason of this kind's own why it cannot go now, or null: that there is nothing here to send, for one with a choice of things.</summary>
    public virtual string? Refusal(Map home, MapParent far) => Choices(home) is { Count: 0 } ? NothingToSend : null;

    /// <summary>The things at home one of which is sent, for a kind that sends a thing; null for one that does not.</summary>
    public virtual List<SatelliteMailChoice>? Choices(Map home) => null;

    /// <summary>What is said when there is no such thing.</summary>
    public virtual string NothingToSend => "";

    /// <summary>What crosses when this thing is sent: a copy of it, or the thing itself, off the map (its Def says <see cref="SatelliteMailDef.sendingTakesIt"/>). Null when it is gone.</summary>
    public virtual Thing? Pack(Thing chosen, Map home) => null;

    /// <summary>Whoever or whatever was chosen stays at home and only words about them go (Radio 0.189.0: a patient's readings): the piece knows them by <see cref="SatelliteMailItem.about"/>.</summary>
    public virtual bool ChoiceStays => false;

    /// <summary>It was handed to the station.</summary>
    public virtual void Sent(Map home, Settlement town) { }

    /// <summary>
    /// The same, with the piece itself (Radio 0.220.0): for a kind that takes goodwill of its own when sent. Write what was taken in the piece's
    /// <see cref="SatelliteMailItem.goodwillSpent"/>, and it comes back if the piece is called back before it has left.
    /// </summary>
    public virtual void Sent(SatelliteMailItem item, Map home, Settlement town) => Sent(home, town);

    /// <summary>
    /// The town, or the other home, has just finished its answer and is about to send it (Radio 0.222.0): the moment to give it a size of its own, in the piece's
    /// <see cref="SatelliteMailItem.replyKilobytes"/>, by <see cref="SatelliteMail.SizeAnswer"/>.
    /// </summary>
    public virtual void Written(SatelliteMailItem item) { }

    /// <summary>Its answer is home.</summary>
    public virtual void Answered(Map home, Settlement town) { }

    /// <summary>The same with the piece itself, for a kind whose pieces are not all alike (Radio 0.160.0).</summary>
    public virtual void Answered(SatelliteMailItem item, Map home, Settlement town) => Answered(home, town);

    /// <summary>A piece to a town will not be answered after all (Radio 0.160.0): called back, lost with its satellite, or the town is no more or will not talk.</summary>
    public virtual void Lost(SatelliteMailItem item) { }

    /// <summary>What it brought has been printed at a station (Radio 0.161.0).</summary>
    public virtual void Printed(Thing content) { }

    /// <summary>It was handed to the station, for another home.</summary>
    public virtual void SentHome(Map home, Map there) { }

    /// <summary>The same, with the piece itself (Radio 0.222.0).</summary>
    public virtual void SentHome(SatelliteMailItem item, Map home, Map there) => SentHome(home, there);

    /// <summary>The line that goes with a thing sent to another home; "" where whoever sent it is gone.</summary>
    protected string Covering(SatelliteMailItem item, Map there) => item.HomeMap is { } home ? Writes(home, there) : "";

    /// <summary>It has reached the other home whole, with what it brought in <see cref="SatelliteMailItem.content"/>.</summary>
    public virtual void Reached(SatelliteMailItem item, Map there) { }

    /// <summary>The other home's answer is here.</summary>
    public virtual void AnsweredHome(Map home, Map there) { }

    /// <summary>The same with the piece itself (Radio 0.184.0), for what comes in the mail with its postmarks.</summary>
    public virtual void AnsweredHome(SatelliteMailItem item, Map home, Map there) => AnsweredHome(home, there);

    /// <summary>A line they write back, of its Def's own; empty with none. <paramref name="bySatellite"/>: one about the satellite will do as well.</summary>
    protected string Reply(Map home, MapParent town, bool bySatellite = false) => Line(bySatellite ? Def.replies.Concat(Def.repliesBySatellite).ToList() : Def.replies, home, town);

    /// <summary>A line that goes with what a home sends another (Radio 0.184.0), as the other home reads it: {TOWN} is whoever writes, {HOME} whoever reads.</summary>
    protected string Writes(Map from, Map to) => Line(Def.writes, to, from.Parent);

    static string Line(List<string> lines, Map home, MapParent writer) => lines.Count == 0 ? "" : lines.RandomElement()
        .Formatted(writer.Label.Named("TOWN"), home.Parent.Label.Named("HOME"), (writer.Faction?.Name ?? "").Named("FACTION")).Resolve();
}

/// <summary>A letter to a town and its answer: the words come in the mail (Radio 0.184.0), and goodwill with them.</summary>
public sealed class SatelliteMailLetter : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town)
    {
        RadioMail.Letter(item, home, town, Reply(home, town, item.satellite != null));
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioMail_LetterLog".Translate(town.Label.Named("TOWN")).Resolve());
    }
}

/// <summary>
/// An echo (Radio 0.188.0; docs/development/radio-mail.md, ML14): an empty message that comes straight back with the way it took there and the way it took home, so that a player
/// can try a way before they trust a letter to it. To a town or to another home.
/// </summary>
public sealed class SatelliteMailEcho : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => RadioMail.Echo(item, home, town);
    public override void AnsweredHome(SatelliteMailItem item, Map home, Map there) => RadioMail.Echo(item, home, there.Parent);
}

/// <summary>Pictures swapped by satellite: both go in the album, and theirs comes clean, as data does.</summary>
public sealed class SatelliteMailPicture : SatelliteMailWorker
{
    public override void Sent(Map home, Settlement town) => RadioSstv.MailedOut(home);

    public override void Answered(SatelliteMailItem item, Map home, Settlement town)
    {
        RadioMail.Picture(item, home, town, RadioSstv.MailedBack(town));
        RadioLog.Add(RadioLogKind.Friend, "PhobosRadioMail_PictureHome".Translate(town.Label.Named("TOWN")).Resolve());
    }
}

/// <summary>A book the town scanned and sent page by page: one of its Def's kinds, printed beside a powered station.</summary>
public sealed class SatelliteMailBook : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town)
    {
        if (Def.books.Where(book => book != null).RandomElementWithFallback() is not { } kind) return;
        if (BookUtility.MakeBook(kind, ArtGenerationContext.Outsider, QualityGenerator.Trader) is not { } book) return;
        Thing? station = FactionDoctors.StationEnds(home).FirstOrDefault()?.End.Thing;
        GenPlace.TryPlaceThing(book, station?.Position ?? DropCellFinder.TradeDropSpot(home), home, ThingPlaceMode.Near);
        RadioMail.Book(item, home, town, book, Reply(home, town));
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioMail_BookLog".Translate(town.Label.Named("TOWN"), book.LabelCap.Named("BOOK")).Resolve());
    }
}
