using System.Collections.Generic;
using Phobos.Framework.Notices;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>
/// One postmark: a place a message was at, when, and by which way it came there (Framework 0.439.0; docs/development/radio-mail.md, ML2). The first is where it was
/// written, and came by no way. Its words are saved as they were, so it stays readable when the place or the way is no more.
/// </summary>
public sealed class MailPostmark : IExposable
{
    public string place = "?";
    /// <summary>Where that is; not valid for one that moves, as a satellite does.</summary>
    public PlanetTile tile = PlanetTile.Invalid;
    /// <summary>When it was there, in ticks since the year nought.</summary>
    public long at;
    public PhobosMailWayDef? way;
    string wayLabel = "";
    /// <summary>
    /// How long it waited at the mark before this one, before it left for here, in ticks (Framework 0.512.0; docs/development/radio-mail-answers.md, MA63): for a satellite's pass, or for
    /// an opening on the band. Nought where nothing waited, or where it is not known.
    /// </summary>
    public long waited;
    /// <summary>
    /// How far jamming raised the noise on the hop to here when it arrived, in dB (Framework 0.529.0; docs/development/radio-mail-answers.md, MA26): nought where nothing
    /// jammed it, or where it is not known. A hop so marked was slowed by the jamming, as the band's own figures had it.
    /// </summary>
    public float jammedDb;

    public MailPostmark() { }

    public MailPostmark(string place, PlanetTile tile, double at, PhobosMailWayDef? way = null)
    {
        this.place = place;
        this.tile = tile;
        this.at = (long)at;
        this.way = way;
        wayLabel = way?.label ?? "";
    }

    /// <summary>By which way it came, in words: "satellite"; "" for where it was written.</summary>
    public string WayLabel => way?.label ?? wayLabel;
    /// <summary>The same in a sentence: "by satellite"; "" for where it was written.</summary>
    public string By => way?.By ?? (wayLabel.Length > 0 ? PhobosMailWayDef.ByWords(wayLabel) : "");

    public void ExposeData()
    {
        Scribe_Values.Look(ref place, "PhobosPlace", "?");
        Scribe_Values.Look(ref tile, "PhobosTile", PlanetTile.Invalid);
        Scribe_Values.Look(ref at, "PhobosAt");
        if (Scribe.mode == LoadSaveMode.Saving) wayLabel = WayLabel;
        Scribe_Defs.Look(ref way, "PhobosWay");
        Scribe_Values.Look(ref wayLabel, "PhobosWayLabel", "");
        Scribe_Values.Look(ref waited, "PhobosWaited");
        Scribe_Values.Look(ref jammedDb, "PhobosJammedDb");
    }
}

/// <summary>
/// One message in the colony's mail (Framework 0.439.0; docs/development/radio-mail.md, ML1). Everything it says is saved as it was written: if its sender, its faction or
/// its kind is gone, it still reads as it did. Made by whoever has something to say, and handed to <see cref="PhobosMail.Deliver"/>.
/// </summary>
public sealed class PhobosMessage : IExposable, Computing.IDataFile
{
    public int id;
    /// <summary>What it is, and what can be done about it; null leaves only its words.</summary>
    public PhobosMailKindDef? kind;
    public MailGrade grade;
    /// <summary>Who it is from, for the player's choices about them: one and the same for all they write (<see cref="PhobosMail.KeyOf"/> for a place).</summary>
    public string sender = "";
    /// <summary>Who it is from, in words, and what stands under that: "Ada Voss"; "Saltmarsh, the Blue Union".</summary>
    public string from = "?";
    public string fromWhere = "";
    /// <summary>Whose signature stands under it; "" for none.</summary>
    public string signed = "";
    /// <summary>The colony's place whose mail it is, and what that was called.</summary>
    public MapParent? home;
    public string homeName = "?";
    /// <summary>The place it is from, while there is one.</summary>
    public WorldObject? place;
    /// <summary>The places a gathered report is about, each with its jump (Framework 0.978.0; docs/development/signals-intelligence.md, SI61); mostly none.</summary>
    public List<NoticePlace> places = new();
    /// <summary>Its stamp: whose sign, in what colour.</summary>
    public FactionDef? stamp;
    public Color stampColour = Color.grey;

    public string subject = "";
    /// <summary>The letter itself.</summary>
    public string words = "";
    /// <summary>What it means for the colony, in the game's own plain words: shown beside the letter, not as part of it.</summary>
    public string note = "";
    public float kilobytes;
    /// <summary>When it came, in ticks since the year nought.</summary>
    public long arrivedAt;
    /// <summary>The places it passed, in order: where it was written first, and home last.</summary>
    public List<MailPostmark> marks = new();
    /// <summary>A thing that came with it.</summary>
    public Thing? thing;
    /// <summary>Whatever else its kind needs to know it by, as it wishes.</summary>
    public string data = "";

    /// <summary>What came of it, as data (Framework 0.505.0; docs/development/radio-mail-answers.md, MA11): shown under it, and read by Sent. <see cref="note"/> keeps its words.</summary>
    public List<MailResult> results = new();
    /// <summary>Something came of it after it was read (MA12): its list marks it until it is opened again.</summary>
    public bool newResults;
    /// <summary>The piece of the colony's it answers or carries, by the carrier's number (MA41); nought for none. Sent finds its answer by it.</summary>
    public int piece;

    /// <summary>It was written in a code that only its reader can read (Framework 0.444.1; docs/development/radio-mail.md, ML28): nobody on its way could.</summary>
    public bool isSealed;

    public bool read, pinned;
    /// <summary>It came with choices of its own, or must be heard: never lost to a full store (Framework 0.640.0). Saved: the store reads it again whenever
    /// it drops or loses files, so a load that forgot it let such a letter go.</summary>
    internal bool keepOnArrival;
    /// <summary>
    /// The letter with choices it was shown with (Framework 0.688.4, the owner's card bh-keep-after-choice: "Yes, once its letter is gone"). It is
    /// kept only while that letter waits on screen; once its choice is made the letter goes, and it is an ordinary file. Saved by reference while the
    /// letter is there, and let go at a save once it is not.
    /// </summary>
    internal Letter? choiceLetter;
    /// <summary>
    /// Still kept from its arrival: while its letter with choices waits, or, with none shown (a message that must be heard, or one from a save before
    /// 0.688.4), until it is read.
    /// </summary>
    internal bool KeptFromArrival => keepOnArrival && (choiceLetter != null ? GameNow.Letters?.LettersListForReading.Contains(choiceLetter) == true : !read);
    /// <summary>
    /// What it brought is a file of its own (Framework 0.643.0: a copy waiting to be printed, the Radio's), so its size is shown but counted there, never
    /// twice. Saved.
    /// </summary>
    public bool sizeKeptApart;

    // ---- As a file of its home's (Framework 0.640.0; docs/development/computers-kit.md, CK13) ----

    public string FileKey => "mail:" + id;
    public string FileLabel => "PhobosComputing_FileMail".Translate(from.Named("FROM"), subject.Named("SUBJECT")).Resolve();
    public double FileBits => sizeKeptApart ? 0 : kilobytes * 8000.0;
    public Computing.PhobosFileKindDef FileKind => Computing.PhobosFileKindDefOf.PhobosFile_Mail;
    public long FileSince => arrivedAt;
    public bool FileKeep => pinned || KeptFromArrival;
    public bool FileCanKeep => !KeptFromArrival;
    public void KeepFile(bool keep) => PhobosMail.SetPinned(this, keep);
    public bool FileOpens => PhobosMail.Reader != null;
    public void OpenFile() => PhobosMail.Reader?.Invoke(this);
    /// <summary>The first from somebody the colony does not know.</summary>
    public bool stranger;
    /// <summary>How it made itself known.</summary>
    public MailTelling told = MailTelling.Lamp;

    public PhobosMessage() { }

    public PhobosMessage(PhobosMailKindDef? kind, MailGrade grade, string subject, string words)
    {
        this.kind = kind;
        this.grade = grade;
        this.subject = subject;
        this.words = words;
    }

    /// <summary>It is from a place, with that place's faction on the stamp.</summary>
    public PhobosMessage From(WorldObject place, string? who = null)
    {
        this.place = place;
        sender = PhobosMail.KeyOf(place);
        from = who ?? place.LabelCap;
        Faction? faction = place.Faction;
        if (faction is { IsPlayer: false }) fromWhere = who == null ? faction.Name : "PhobosMail_PersonAt".Translate(place.Label.Named("PLACE"), faction.Name.Named("FACTION")).Resolve();
        stamp = faction?.def;
        stampColour = faction?.Color ?? Color.grey;
        return this;
    }

    /// <summary>
    /// Gives it its real size (Framework 0.1064.0; docs/development/mail-and-data/files-and-sizes.md, DF5): its words, and <paramref name="attached"/> kilobytes of whatever goes with
    /// them. Called once it is written and before anything carries it; until then <see cref="kilobytes"/> is a guess.
    /// </summary>
    public PhobosMessage Weigh(float attached = 0f)
    {
        kilobytes = (float)MailTextRule.Kilobytes(subject, words, signed) + attached;
        if (Seen.Wants("framework.letter-weighed"))
            Seen.Note("framework.letter-weighed", null, from + ": " + subject, null, new[] { new KeyValuePair<string, double>("kilobytes", kilobytes), new KeyValuePair<string, double>("characters", words.Length) });
        return this;
    }

    /// <summary>Whose mail it is.</summary>
    public PhobosMessage To(MapParent home)
    {
        this.home = home;
        homeName = home.LabelCap;
        return this;
    }

    public void ExposeData()
    {
        // A place that is no more could not be found again when the save is loaded; its name is in the words.
        if (Scribe.mode == LoadSaveMode.Saving && place is { Destroyed: true }) place = null;
        if (Scribe.mode == LoadSaveMode.Saving && home is { Destroyed: true }) home = null;
        Scribe_Values.Look(ref id, "PhobosId");
        Scribe_Defs.Look(ref kind, "PhobosKind");
        Scribe_Values.Look(ref grade, "PhobosGrade");
        Scribe_Values.Look(ref sender, "PhobosSender", "");
        Scribe_Values.Look(ref from, "PhobosFrom", "?");
        Scribe_Values.Look(ref fromWhere, "PhobosFromWhere", "");
        Scribe_Values.Look(ref signed, "PhobosSigned", "");
        Scribe_References.Look(ref home, "PhobosHome");
        Scribe_Values.Look(ref homeName, "PhobosHomeName", "?");
        Scribe_References.Look(ref place, "PhobosFromPlace");
        // Written only where there are any: most letters have none.
        if (Scribe.mode != LoadSaveMode.Saving || places.Count > 0) Scribe_Collections.Look(ref places, "PhobosPlaces", LookMode.Deep);
        Scribe_Defs.Look(ref stamp, "PhobosStamp");
        Scribe_Values.Look(ref stampColour, "PhobosStampColour", Color.grey);
        Scribe_Values.Look(ref subject, "PhobosSubject", "");
        Scribe_Values.Look(ref words, "PhobosWords", "");
        Scribe_Values.Look(ref note, "PhobosNote", "");
        Scribe_Values.Look(ref kilobytes, "PhobosKilobytes");
        Scribe_Values.Look(ref arrivedAt, "PhobosArrived");
        Scribe_Collections.Look(ref marks, "PhobosMarks", LookMode.Deep);
        Scribe_References.Look(ref thing, "PhobosThing");
        Scribe_Values.Look(ref data, "PhobosData", "");
        Scribe_Values.Look(ref isSealed, "PhobosSealed");
        Scribe_Values.Look(ref read, "PhobosRead");
        Scribe_Values.Look(ref pinned, "PhobosPinned");
        if (Scribe.mode == LoadSaveMode.Saving && choiceLetter != null && !KeptFromArrival)
        {
            keepOnArrival = false;
            choiceLetter = null;
        }
        Scribe_Values.Look(ref keepOnArrival, "PhobosKeepOnArrival");
        Scribe_References.Look(ref choiceLetter, "PhobosChoiceLetter");
        Scribe_Values.Look(ref sizeKeptApart, "PhobosSizeKeptApart");
        Scribe_Values.Look(ref stranger, "PhobosStranger");
        Scribe_Values.Look(ref told, "PhobosTold", MailTelling.Lamp);
        Scribe_Collections.Look(ref results, "PhobosResults", LookMode.Deep);
        Scribe_Values.Look(ref newResults, "PhobosNewResults");
        Scribe_Values.Look(ref piece, "PhobosPiece");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        places ??= new List<NoticePlace>();
        places.RemoveAll(static one => one == null);
        marks ??= new List<MailPostmark>();
        marks.RemoveAll(mark => mark == null);
        results ??= new List<MailResult>();
        results.RemoveAll(static result => result == null);
    }
}

/// <summary>Somebody who writes, and what the player has settled about them (Framework 0.439.0, ML5). Saved.</summary>
public sealed class MailSender : IExposable
{
    public string key = "";
    /// <summary>What they were called when last heard of.</summary>
    public string name = "?";
    /// <summary>The colony has written to them, or has let them in: their letters count for what they are marked.</summary>
    public bool known;
    /// <summary>What they send is thrown away unread. They are never told.</summary>
    public bool blocked;
    /// <summary>It is one of the colony's own places, vehicles or people, and reports (Framework 0.442.0).</summary>
    public bool ours;
    bool chosen, oftenChosen;
    MailTelling telling = MailTelling.Lamp;
    MailOften often, usual;

    /// <summary>How often it reports: as the player has chosen, or as its kind does.</summary>
    public MailOften Often
    {
        get => oftenChosen ? often : usual;
        internal set => (oftenChosen, often) = (true, value);
    }

    internal bool Usually(MailOften by)
    {
        if (ours && usual == by) return false;
        (ours, usual) = (true, by);
        return true;
    }

    /// <summary>How all they send makes itself known; null for as its grade says.</summary>
    public MailTelling? Telling
    {
        get => chosen ? telling : null;
        internal set
        {
            chosen = value != null;
            telling = value ?? MailTelling.Lamp;
        }
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref key, "PhobosKey", "");
        Scribe_Values.Look(ref name, "PhobosName", "?");
        Scribe_Values.Look(ref known, "PhobosKnown");
        Scribe_Values.Look(ref blocked, "PhobosBlocked");
        Scribe_Values.Look(ref chosen, "PhobosChosen");
        Scribe_Values.Look(ref telling, "PhobosTelling", MailTelling.Lamp);
        Scribe_Values.Look(ref ours, "PhobosOurs");
        Scribe_Values.Look(ref usual, "PhobosUsual");
        Scribe_Values.Look(ref oftenChosen, "PhobosOftenChosen");
        Scribe_Values.Look(ref often, "PhobosOften");
    }
}
