using System.Collections.Generic;
using Phobos.Radio.Physics;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>
/// One thing the world held at a place when a picture was taken (Radio 0.398.0; docs/development/recon-satellites.md, RS1): what kind of thing,
/// its name and owner as they were then, and a town's siege and hard times. Honest data from the world and the economy, never a roll, never people.
/// Saved with its picture.
/// </summary>
public sealed class ReconSeen : IExposable
{
    public ReconSeenKind kind;
    public string label = "";
    public string faction = "";
    /// <summary>The town it was, for the economy's "known" gate (RS12); null for anything else, or once the town is gone.</summary>
    public Settlement? town;
    public bool besieged, hardship;
    /// <summary>Whether it is made of metal to a radar (Radio 0.402.0, RS3): a convoy with vehicles, a ship or a boat.</summary>
    public bool metal;
    /// <summary>In a signals log (Radio 0.402.0, RS4): the bands it was heard on, in words (empty when it was not), and how strongly.</summary>
    public string heardOn = "";
    public ReconHeard heard;
    /// <summary>A thing on the move (Radio 0.448.0, track prediction): its world object's ID and the tile it was on, so a later picture can follow it. 0 for
    /// anything else, and in pictures from older saves, which start no track.</summary>
    public int thing;
    public PlanetTile at = PlanetTile.Invalid;

    public void ExposeData()
    {
        Scribe_Values.Look(ref kind, "PhobosReconKind");
        Scribe_Values.Look(ref label, "PhobosReconLabel", "");
        Scribe_Values.Look(ref faction, "PhobosReconFaction", "");
        // A town since destroyed is forgotten as the picture is saved (Radio 0.524.1): the save would name a place the next load cannot find.
        if (Scribe.mode == LoadSaveMode.Saving && town is { Destroyed: true }) town = null;
        Scribe_References.Look(ref town, "PhobosReconTown");
        Scribe_Values.Look(ref besieged, "PhobosReconBesieged");
        Scribe_Values.Look(ref hardship, "PhobosReconHardship");
        Scribe_Values.Look(ref metal, "PhobosReconMetal");
        Scribe_Values.Look(ref heardOn, "PhobosReconHeardOn", "");
        Scribe_Values.Look(ref heard, "PhobosReconHeard");
        Scribe_Values.Look(ref thing, "PhobosReconThing");
        Scribe_Values.Look(ref at, "PhobosReconAt", PlanetTile.Invalid);
    }

    /// <summary>It as one of the things known at a place (Radio 0.591.0), with nothing said of its state: what a reader made out of that is the reading's.</summary>
    internal ReconThing AsThing() => new(kind, label, faction, thing, metal);
}

/// <summary>
/// A picture a recon satellite took (Radio 0.398.0; RS1, RS5 to RS7): a file with a size, made once as the satellite crossed a place, aboard until
/// it has come down a real link, then waiting at a home to be read (RS9). Its quick look (the small copy, sent first) comes down on its own and
/// may be read before the whole. Saved, aboard with its satellite's camera, or at home with the colony's pictures.
/// </summary>
public sealed class ReconPicture : IExposable, Phobos.Framework.Computing.IDataFile
{
    // ---- As a file of its home's (Radio 0.427.0; the computers kit's CK13, the owner's card of 13 Dec 2026: "Recon pictures") ----

    public string FileKey => "picture:" + ReconPictures.JobKey(this);
    public string FileLabel => (Words("File") + (quick ? "Quick" : "")).Translate(place.Named("PLACE")).Resolve();
    /// <summary>At home, what came down: the quick look's bits, or the whole's.</summary>
    public double FileBits => quick ? quickDown : down;
    public Phobos.Framework.Computing.PhobosFileKindDef FileKind => Services.RadioFileKinds.PhobosFile_Picture;
    public long FileSince => taken + Find.TickManager.gameStartAbsTick;
    public bool FileKeep => tasked || kept;
    public bool FileCanKeep => !tasked;
    public void KeepFile(bool keep) => kept = keep;

    public int id;
    public PlanetTile tile;
    /// <summary>The place, in words, when it was taken: the town there, or the ground.</summary>
    public string place = "";
    /// <summary>When it was taken, in game ticks.</summary>
    public int taken;
    public ReconLook look;
    /// <summary>What took it (Radio 0.402.0): the camera, or a payload fitted before launch (RS2 to RS4).</summary>
    public ReconSense sense;
    /// <summary>Its sharpness (<see cref="ReconRule.Sharpness"/>), worked out when it was taken.</summary>
    public float sharpness;
    /// <summary>Whether the player asked for it (a close look): such a picture is never pushed out for room (RS6).</summary>
    public bool tasked;
    /// <summary>Whether the player keeps it for good, from the home's files (Radio 0.635.0): it is not deleted to make room.</summary>
    public bool kept;
    /// <summary>The satellite that took it, by call sign, or the aircraft, by name.</summary>
    public string by = "";
    /// <summary>Taken from an aircraft that passed the place and brought it home (Radio 0.569.0; <see cref="AircraftPictures"/>).</summary>
    public bool fromAircraft;
    /// <summary>How many bits of its quick look and of the whole are down so far.</summary>
    public float quickDown, down;
    /// <summary>At home: whether this is only its quick look, and the home it came to.</summary>
    public bool quick;
    public MapParent? home;
    public List<ReconSeen> seen = new();
    /// <summary>In a signals log (Radio 0.609.0; docs/development/signals-intelligence-files.md): the calls it caught in the pass, which become the home's as it comes down. Empty in any picture.</summary>
    public List<Traffic.HeardCall> calls = new();
    /// <summary>The tiles of ground a strip shows (Radio 0.633.0; PR11), by number, for a picture taken to map a region. Empty in any other.</summary>
    public List<int> ground = new();

    /// <summary>Whether it is a strip of a region's ground: nothing of what stands there is read from it.</summary>
    public bool Strip => ground.Count > 0;

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosReconId");
        Scribe_Values.Look(ref tile, "PhobosReconTile");
        Scribe_Values.Look(ref place, "PhobosReconPlace", "");
        Scribe_Values.Look(ref taken, "PhobosReconTaken");
        Scribe_Values.Look(ref look, "PhobosReconLook");
        Scribe_Values.Look(ref sense, "PhobosReconSense", ReconSense.Light);
        Scribe_Values.Look(ref sharpness, "PhobosReconSharpness");
        Scribe_Values.Look(ref tasked, "PhobosReconTasked");
        Scribe_Values.Look(ref kept, "PhobosReconKept");
        Scribe_Values.Look(ref by, "PhobosReconBy", "");
        Scribe_Values.Look(ref fromAircraft, "PhobosReconFromAircraft");
        Scribe_Values.Look(ref quickDown, "PhobosReconQuickDown");
        Scribe_Values.Look(ref down, "PhobosReconDown");
        Scribe_Values.Look(ref quick, "PhobosReconQuick");
        Scribe_References.Look(ref home, "PhobosReconHome");
        Scribe_Collections.Look(ref seen, "PhobosReconSeen", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.Saving || calls.Count > 0) Scribe_Collections.Look(ref calls, "PhobosReconCalls", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.Saving || ground.Count > 0) Scribe_Collections.Look(ref ground, "PhobosReconGround", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        ground ??= new List<int>();
        calls ??= new List<Traffic.HeardCall>();
        calls.RemoveAll(one => one == null);
        seen ??= new List<ReconSeen>();
        seen.RemoveAll(one => one == null);
    }

    /// <summary>The key of its words for this ("Read", "Reading", "File"): by its sense, and apart for one from an aircraft.</summary>
    public string Words(string what) => "PhobosRadioRecon_" + what + (fromAircraft ? "Air" : "") + sense;

    /// <summary>The sharpness a reader works from: the whole's, or its quick look's.</summary>
    public double ReadSharpness => quick ? ReconRule.Quick(sharpness) : sharpness;

    /// <summary>A copy of it as its quick look, for a home.</summary>
    public ReconPicture QuickCopy(MapParent at) => new()
    {
        id = id, tile = tile, place = place, taken = taken, look = look, sense = sense, sharpness = sharpness, tasked = tasked, by = by,
        quickDown = quickDown, down = 0f, quick = true, home = at, seen = new List<ReconSeen>(seen),
    };
}

/// <summary>A close look the player asked a recon satellite for (RS1): the place, and when it was asked. Saved with the camera.</summary>
public sealed class ReconTask : IExposable
{
    public PlanetTile tile;
    public int asked;

    public void ExposeData()
    {
        Scribe_Values.Look(ref tile, "PhobosReconTaskTile");
        Scribe_Values.Look(ref asked, "PhobosReconTaskAsked");
    }
}

/// <summary>One of the things a mark knows, as it is saved (Radio 0.591.0; docs/development/signals-intelligence.md, SI57): <see cref="ReconThing"/> is game-free and saves nothing itself.</summary>
public sealed class ReconKnown : IExposable
{
    public ReconThing thing;

    public ReconKnown() { }

    public ReconKnown(ReconThing thing) => this.thing = thing;

    public void ExposeData()
    {
        (ReconSeenKind kind, string name, string faction, int mover, bool metal, ReconState siege, ReconState hard) = thing;
        Scribe_Values.Look(ref kind, "PhobosReconKind");
        Scribe_Values.Look(ref name!, "PhobosReconLabel", "");
        Scribe_Values.Look(ref faction!, "PhobosReconFaction", "");
        Scribe_Values.Look(ref mover, "PhobosReconThing");
        Scribe_Values.Look(ref metal, "PhobosReconMetal");
        Scribe_Values.Look(ref siege, "PhobosReconSiege");
        Scribe_Values.Look(ref hard, "PhobosReconHardTimes");
        if (Scribe.mode == LoadSaveMode.LoadingVars) thing = new ReconThing(kind, name ?? "", faction ?? "", mover, metal, siege, hard);
    }

    /// <summary>Saves a list of them, or loads it: null, for a mark from before 0.591.0 or with nothing waiting to be told, is not written and comes back as null.</summary>
    internal static void Look(ref List<ReconThing>? things, string key)
    {
        if (Scribe.mode is not (LoadSaveMode.Saving or LoadSaveMode.LoadingVars)) return;
        List<ReconKnown>? saved = Scribe.mode == LoadSaveMode.Saving ? things?.ConvertAll(static one => new ReconKnown(one)) : null;
        if (Scribe.mode == LoadSaveMode.Saving && saved == null) return;
        Scribe_Collections.Look(ref saved, key, LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.LoadingVars) return;
        saved?.RemoveAll(static one => one == null);
        things = saved?.ConvertAll(static one => one.thing);
    }
}

/// <summary>
/// What a reading found at a place, as a dated mark on the world map (RS11): the lines found, when the picture was taken and read, and by whom.
/// One a place and sense, the newest picture's (since Radio 0.402.0: a heat picture's mark does not wipe out a camera's). Saved with the colony's
/// pictures; forgotten once old enough.
/// </summary>
public sealed class ReconMark : IExposable
{
    public PlanetTile tile;
    public ReconSense sense;
    public string place = "";
    public int taken, read;
    public string reader = "";
    /// <summary>The plainest thing found, for its colour; none when nothing was.</summary>
    public int first = -1;
    public ReconSeenKind? First => first < 0 ? null : (ReconSeenKind)first;
    public bool quick;
    public List<string> lines = new();

    // ---- What is known, and what is still to be told (Radio 0.591.0; docs/development/signals-intelligence.md, SI56 and SI57) ----

    /// <summary>What this sense has found at the place and nothing since has shown gone, however coarse its last picture was. Null in a mark from an older save, until its place is read again.</summary>
    public List<ReconThing>? known = new();
    /// <summary>The same as it stood at the last report; null where the player has been told all of it.</summary>
    public List<ReconThing>? told;
    /// <summary>When the oldest news at the place that is still to be told came, in game ticks; 0 with none.</summary>
    public int news;
    /// <summary>How many pictures have been read for it since the last report, for the report's count.</summary>
    public int reads;
    /// <summary>The place has been in a report: what is found here next is a change, not a first look.</summary>
    public bool toldOf;
    /// <summary>The home where it was last read, whose report it is in.</summary>
    public MapParent? home;

    public void ExposeData()
    {
        Scribe_Values.Look(ref tile, "PhobosReconMarkTile");
        Scribe_Values.Look(ref sense, "PhobosReconMarkSense", ReconSense.Light);
        Scribe_Values.Look(ref place, "PhobosReconMarkPlace", "");
        Scribe_Values.Look(ref taken, "PhobosReconMarkTaken");
        Scribe_Values.Look(ref read, "PhobosReconMarkRead");
        Scribe_Values.Look(ref reader, "PhobosReconMarkReader", "");
        Scribe_Values.Look(ref first, "PhobosReconMarkFirst", -1);
        Scribe_Values.Look(ref quick, "PhobosReconMarkQuick");
        Scribe_Collections.Look(ref lines, "PhobosReconMarkLines", LookMode.Value);
        ReconKnown.Look(ref known, "PhobosReconMarkKnown");
        ReconKnown.Look(ref told, "PhobosReconMarkTold");
        Scribe_Values.Look(ref news, "PhobosReconMarkNews");
        Scribe_Values.Look(ref reads, "PhobosReconMarkReads");
        Scribe_Values.Look(ref toldOf, "PhobosReconMarkToldOf");
        if (Scribe.mode == LoadSaveMode.Saving && home is { Destroyed: true }) home = null;
        Scribe_References.Look(ref home, "PhobosReconMarkHome");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) lines ??= new List<string>();
    }
}
