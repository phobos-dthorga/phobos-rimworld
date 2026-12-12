using Phobos.Framework.WorldMap;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What the radio puts in the colony's mail (Radio 0.184.0; docs/development/radio-mail.md, slice 1): the answer to a letter, a picture, a book, what another home has sent, and
/// all that a town's researcher writes. Each was one of the game's own letters or a line at the top of the screen before. <b>What it does has happened already</b>: goodwill,
/// mood, notes and books come whether or not the letter is kept, so a sender the player has blocked costs nothing but their words.
/// <para>Cost: one message made for each letter that comes. The letters a researcher wrote before there was mail are made into rows once a window is open on them.</para>
/// </summary>
public static class RadioMail
{
    /// <summary>The colony has written to a place: it may write back.</summary>
    internal static void Know(MapParent place) => PhobosMail.Know(PhobosMail.KeyOf(place), place.LabelCap);

    /// <summary>A message that a piece of mail has brought, with the postmarks of its way.</summary>
    public static PhobosMessage Brought(SatelliteMailItem item, PhobosMailKindDef kind, MapParent from, MapParent to, double bits, string subject, string words)
    {
        var message = new PhobosMessage(kind, item.grade, subject, words) { kilobytes = (float)(bits / 8000.0), marks = item.marks.ToList(), isSealed = CodeBooks.Between(from, to), piece = item.id };
        // Radio 0.266.0 (MA11): what came of it so far stands under it.
        message.results.AddRange(item.results);
        return message.From(from).To(to);
    }

    /// <summary>A town's answer to a letter of the colony's.</summary>
    public static void Letter(SatelliteMailItem item, Map home, Settlement town, string words)
    {
        // Radio 0.266.0 (MA11): the goodwill it brought stands under it as a result, no longer as a note.
        PhobosMail.Deliver(Brought(item, RadioMailDefOf.PhobosRadio_Letter, town, home.Parent, item.ReplyBits, "PhobosRadioPost_SubjectAnswer".Translate().Resolve(), words));
    }

    /// <summary>An empty message has come back: the way it took each way, and how long it was away.</summary>
    internal static void Echo(SatelliteMailItem item, Map home, MapParent from)
    {
        string away = ((int)(item.At - item.sentAt)).ToStringTicksToPeriod(), back = MailRoutes.Text(item.marks);
        PhobosMail.Deliver(Brought(item, RadioMailDefOf.PhobosRadio_Letter, from, home.Parent, item.ReplyBits, "PhobosRadioSteps_EchoSubject".Translate(from.LabelCap.Named("PLACE")).Resolve(),
            "PhobosRadioSteps_EchoWords".Translate(item.wayThere.Named("THERE"), back.Named("BACK"), away.Named("TIME")).Resolve()));
        RadioLog.Add(SatelliteMail.LogKind(item), "PhobosRadioSteps_EchoLog".Translate(from.LabelCap.Named("PLACE"), away.Named("TIME")).Resolve());
        if (Seen.Wants("radio.mail-echo")) Seen.Note("radio.mail-echo", null, item.wayThere + " / " + back, null, new[] { new KeyValuePair<string, double>("hours", (item.At - item.sentAt) / GenDate.TicksPerHour) });
    }

    /// <summary>A picture that has come from a town or another home, and is in the album.</summary>
    public static void Picture(SatelliteMailItem item, Map home, MapParent from, SstvPicture picture)
    {
        PhobosMessage message = Brought(item, RadioMailDefOf.PhobosRadio_Picture, from, home.Parent, item.ReplyBits, "PhobosRadioPost_SubjectPicture".Translate(from.LabelCap.Named("PLACE")).Resolve(), "");
        message.data = picture.Id.ToString();
        message.note = "PhobosRadioPost_InAlbum".Translate().Resolve();
        PhobosMail.Deliver(message);
    }

    /// <summary>A book a town has scanned, printed and bound already.</summary>
    public static void Book(SatelliteMailItem item, Map home, Settlement town, Book book, string words)
    {
        PhobosMessage message = Brought(item, RadioMailDefOf.PhobosRadio_Book, town, home.Parent, item.ReplyBits, book.LabelCap, words);
        message.thing = book;
        message.note = "PhobosRadioPost_BookNote".Translate(town.Label.Named("TOWN"), book.LabelCap.Named("BOOK")).Resolve();
        PhobosMail.Deliver(message);
    }

    /// <summary>A letter between two of the colony's homes: the first, which reaches the other home, or the answer to it.</summary>
    /// <summary>A letter between two homes, read out to everyone at the one it comes to; what it did to their mood stands under it (Radio 0.266.0, MA11).</summary>
    public static void HomeLetter(SatelliteMailItem item, Map from, Map to, string words, (int Close, int Others) glad, bool answer)
    {
        PhobosMessage message = WithNote(Brought(item, RadioMailDefOf.PhobosRadio_Letter, from.Parent, to.Parent, answer ? item.ReplyBits : item.RequestBits,
            (answer ? "PhobosRadioPost_SubjectAnswer" : "PhobosRadioPost_SubjectNews").Translate().Resolve(), words), "PhobosRadioPost_ReadOut".Translate(to.Parent.LabelCap.Named("HOME")).Resolve());
        ThoughtDef thought = HomeDataDefOf.PhobosRadio_NewsFromHome;
        void Mood(int count, int stage, string who)
        {
            if (count > 0 && thought.stages.Count > stage)
                message.results.Add(new MailResult(PhobosMailResultDefOf.PhobosMailResult_Mood, thought.stages[stage].baseMoodEffect, who, to.Parent, count, thought.durationDays));
        }
        Mood(glad.Close, 1, "PhobosRadioPost_ResultDear".Translate(glad.Close.Named("COUNT"), to.Parent.LabelCap.Named("HOME"), from.Parent.LabelCap.Named("FROM")).Resolve());
        Mood(glad.Others, 0, "PhobosRadioPost_ResultOthers".Translate(glad.Others.Named("COUNT"), to.Parent.LabelCap.Named("HOME")).Resolve());
        // What ours did there goes home with the piece: its answer, and Sent, show both ends.
        if (!answer) item.results.AddRange(message.results.Skip(item.results.Count));
        PhobosMail.Deliver(message);
        // Radio 0.268.0 (MA13, MA15): the promises it carries are read out there, and an answered exchange brings the two homes closer.
        RadioPromises.ReadOut(item);
        if (answer) MailTies.Closer(from.Parent, to.Parent, PhobosMailTieStagesDef.Only.exchangePoints, message);
    }

    /// <summary>Something another home has sent as data: a copy of a book, a lesson, a set of drawings. <paramref name="text"/> says what it is and what it needs now.</summary>
    public static void Parcel(SatelliteMailItem item, Map to, Thing content, string words, string text)
    {
        if (item.HomeMap is not { } from) return;
        PhobosMessage message = Brought(item, RadioMailDefOf.PhobosRadio_ToPrint, from.Parent, to.Parent, item.RequestBits, content.LabelNoCount.CapitalizeFirst(), words);
        message.note = text;
        // Radio 0.429.0 (computers kit, CK13): what it brought waits to be printed as a file of its own, counted there.
        message.sizeKeptApart = !content.Spawned;
        // Radio 0.271.0: a lesson's teacher, for "Thank the teacher".
        MailAnswers.NoteTeacher(message, content);
        // One that waits to be printed is no thing on any map yet; once it is, the game saves it there.
        if (content.Spawned) message.thing = content;
        PhobosMail.Deliver(message);
    }

    static PhobosMessage WithNote(PhobosMessage message, string note)
    {
        message.note = note;
        return message;
    }

    // ---- Researchers ----

    /// <summary>A town's researcher writes in their own name: what is settled about them is not about the town.</summary>
    public static string KeyOf(Settlement town) => "PhobosResearcher_" + town.ID;

    internal static void Know(JointPartner partner)
    {
        if (partner.town is { } town) PhobosMail.Know(KeyOf(town), partner.researcher);
    }

    /// <summary>Whether a town's researcher writes to a box nobody opens: then they do not write of their own accord.</summary>
    internal static bool Blocked(Settlement town) => PhobosMail.Blocked(KeyOf(town));

    /// <summary>A letter from a town's researcher. <paramref name="item"/> is what carried it, where that was mail; else it came by <paramref name="way"/>, having left at <paramref name="left"/>.</summary>
    internal static void Research(JointPartner partner, Map home, MailGrade grade, string subject, string words, string note, SatelliteMailItem? item, JointWay way, long left, bool offer = false)
    {
        if (partner.town is not { } town) return;
        long now = Find.TickManager.TicksAbs;
        // Somebody the colony has worked with, perhaps since before there was mail, is no stranger; one who writes out of the blue is.
        if (PhobosMail.SenderOf(KeyOf(town)) == null && (partner.sent > 0f || partner.ask is not { first: true })) Know(partner);
        PhobosMessage message = new PhobosMessage(offer ? RadioMailDefOf.PhobosRadio_ResearchOffer : RadioMailDefOf.PhobosRadio_Research, grade, subject, words)
        {
            note = note, signed = partner.researcher, data = offer ? OfferData(partner) : partner.id.ToString(),
            // A letter with no papers is as small as any other.
            kilobytes = item != null ? (float)(item.ReplyBits / 8000.0) : way == JointWay.Mail ? LetterKilobytes : 0f,
        }.From(town, partner.researcher).To(home.Parent);
        message.sender = KeyOf(town);
        message.marks = item != null ? item.marks.ToList() : MailRoutes.Straight(town, home.Parent, WayOf(way, home, town), left, now);
        PhobosMail.Deliver(message, offer ? () => JointInitiative.OfferLetter(partner, subject, note + (words.Length > 0 ? "\n\n" + words : "")) : null);
    }

    const float LetterKilobytes = 2f;

    static PhobosMailWayDef WayOf(JointWay way, Map home, Settlement town) => way switch
    {
        JointWay.Road => RadioMailDefOf.PhobosRadio_ByHand,
        JointWay.Voice => RadioMailDefOf.PhobosRadio_ByVoice,
        _ => SatelliteMail.RadioWay(home, town) != null ? RadioMailDefOf.PhobosRadio_ByDataRadio : WireWays.Joins(home, town) ? RadioMailDefOf.PhobosRadio_ByWire : RadioMailDefOf.PhobosRadio_BySatellite,
    };

    static string OfferData(JointPartner partner) => partner.id + ":" + (partner.ask?.until ?? 0);

    /// <summary>Whoever a letter puts a question from, while it is still that question and has no answer yet.</summary>
    public static JointPartner? Asking(PhobosMessage message) =>
        message.data.Split(':') is [{ } who, { } until] && int.TryParse(who, out int id) && JointResearch.ById(id) is { ask: { offered: true } ask } partner && ask.until.ToString() == until ? partner : null;

    /// <summary>The question has its answer, wherever it was given: its letter has nothing more to ask, and is read.</summary>
    internal static void Settled(JointPartner partner)
    {
        string data = OfferData(partner);
        foreach (PhobosMessage message in PhobosMail.Messages.Where(message => message.kind == RadioMailDefOf.PhobosRadio_ResearchOffer && message.data == data).ToList()) PhobosMail.SetRead(message);
    }

    /// <summary>
    /// What researchers wrote before there was mail, as read messages (the record: "shown there without being moved"). They are kept with the researcher, forty of each, as
    /// before; the way they came was not noted. Made afresh at every call: for a window, when it reads its rows.
    /// </summary>
    public static IEnumerable<PhobosMessage> OldLetters()
    {
        foreach (JointPartner partner in JointResearch.Partners)
        {
            if (partner.town is not { } town || partner.HomeMap is not { } home) continue;
            for (int i = 0; i < partner.letters.Count; i++)
            {
                JointLetter letter = partner.letters[i];
                if (letter.mailed) continue;
                PhobosMessage message = new PhobosMessage(RadioMailDefOf.PhobosRadio_Research, MailGrade.Routine, letter.about, letter.text)
                {
                    id = -1 - (Gen.HashCombineInt(partner.id, (int)letter.at) & int.MaxValue), arrivedAt = letter.at, read = true, signed = partner.researcher, data = partner.id.ToString(), told = MailTelling.InboxOnly,
                }.From(town, partner.researcher).To(home.Parent);
                message.sender = KeyOf(town);
                yield return message;
            }
        }
    }

    /// <summary>Whether a message is one of those: it is not the mail's own, so it can be neither pinned nor thrown away here.</summary>
    public static bool IsOld(PhobosMessage message) => message.id < 0;

    /// <summary>Whether a home's station shows the mail: something can be sent, or something has come (Radio 0.184.0).</summary>
    public static bool Offered => SatelliteMail.Offered || PhobosMail.Messages.Count > 0;

    // ---- Testing ----

    /// <summary>For testing: one letter of each grade, each by another way, from the towns nearest a home; the last from somebody the colony does not know. How many came.</summary>
    internal static int PostSamples(Map home)
    {
        List<Settlement> towns = Find.WorldObjects.Settlements.Where(town => town.Faction is { IsPlayer: false, Hidden: false })
            .OrderBy(town => WorldPlaces.TilesApart(home.Tile, town.Tile)).Take(5).ToList();
        PhobosMailWayDef[] ways = { RadioMailDefOf.PhobosRadio_BySatellite, RadioMailDefOf.PhobosRadio_ByDataRadio, RadioMailDefOf.PhobosRadio_ByMicrowave, RadioMailDefOf.PhobosRadio_ByHand, RadioMailDefOf.PhobosRadio_BySatellite };
        int came = 0;
        for (int i = 0; i < towns.Count; i++)
        {
            // Routine, Priority, Immediate, Flash, and then a Flash that counts as routine, as nobody knows whom it is from.
            var grade = (MailGrade)System.Math.Min(i, (int)MailGrade.Flash);
            if (i < 4) Know(towns[i]);
            if (PhobosMail.Deliver(Sample(home, towns[i], grade, ways[i], i))) came++;
        }
        return came;
    }

    /// <summary>For testing: letters, every second one read, until the box is as full as it may be. How many it took.</summary>
    internal static int FillBox(Map home)
    {
        if (Find.WorldObjects.Settlements.Where(town => town.Faction is { IsPlayer: false }).ToList() is not { Count: > 0 } towns) return 0;
        int posted = 0;
        for (int i = PhobosMail.Messages.Count; i < Phobos.Framework.FrameworkMod.Settings.mostMailKept; i++)
        {
            PhobosMessage message = Sample(home, towns[i % towns.Count], MailGrade.Routine, RadioMailDefOf.PhobosRadio_ByDataRadio, i);
            if (!PhobosMail.Deliver(message)) break;
            posted++;
            if (i % 2 == 0) PhobosMail.SetRead(message);
        }
        return posted;
    }

    static PhobosMessage Sample(Map home, Settlement town, MailGrade grade, PhobosMailWayDef way, int number)
    {
        List<string> lines = DefDatabase<SatelliteMailDef>.AllDefsListForReading.Where(def => !def.betweenHomes).SelectMany(def => def.replies).ToList();
        string words = lines.Count == 0 ? "..." : lines[number % lines.Count].Formatted(town.Label.Named("TOWN"), home.Parent.Label.Named("HOME"), (town.Faction?.Name ?? "").Named("FACTION")).Resolve();
        long now = Find.TickManager.TicksAbs, left = now - 9 * GenDate.TicksPerHour;
        var message = new PhobosMessage(RadioMailDefOf.PhobosRadio_Letter, grade, "Test " + (number + 1), words) { kilobytes = 2f, signed = JointResearchers.Of(town).Name }.From(town).To(home.Parent);
        message.marks = MailRoutes.Straight(town, home.Parent, way, left, now);
        if (way.high) message.marks.Insert(1, new MailPostmark("TEST-1", PlanetTile.Invalid, left + 2 * GenDate.TicksPerHour, way));
        return message;
    }
}

[DefOf]
public static class RadioMailDefOf
{
    public static PhobosMailWayDef PhobosRadio_BySatellite = null!;
    public static PhobosMailWayDef PhobosRadio_ByMicrowave = null!;
    public static PhobosMailWayDef PhobosRadio_ByDataRadio = null!;
    public static PhobosMailWayDef PhobosRadio_ByHF = null!;
    public static PhobosMailWayDef PhobosRadio_ByWire = null!;
    public static PhobosMailWayDef PhobosRadio_ByVoice = null!;
    public static PhobosMailWayDef PhobosRadio_ByHand = null!;

    public static PhobosMailKindDef PhobosRadio_Letter = null!;
    public static PhobosMailKindDef PhobosRadio_Picture = null!;
    public static PhobosMailKindDef PhobosRadio_Book = null!;
    public static PhobosMailKindDef PhobosRadio_ToPrint = null!;
    public static PhobosMailKindDef PhobosRadio_Research = null!;
    public static PhobosMailKindDef PhobosRadio_ResearchOffer = null!;

    /// <summary>The modem mail crosses HF by, and what it needs (Radio 0.188.0).</summary>
    public static ModeDef PhobosRadio_DataHf = null!;
    public static ResearchProjectDef PhobosRadio_HfData = null!;

    static RadioMailDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioMailDefOf));
}
