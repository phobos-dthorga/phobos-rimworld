using System.Collections.Generic;
using Phobos.Framework.Computing;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>
/// One call of other people's as an ear of the colony's took it down (Radio 0.609.0; docs/development/signals-intelligence-files.md, SI7): what the operator could note, and, hidden until it is
/// read, what the call was. It copies the facts of the event it heard, never only its number: a plan is forgotten in time, and an old log must still pay. Plain numbers and words.
/// </summary>
public sealed class HeardCall : IExposable
{
    /// <summary>When it was sent, for how long, on which band (its defName), and how much it had to spare at the ear, in dB.</summary>
    public int tick;
    public float seconds, margin;
    public string band = "";
    /// <summary>The kind's and the protection's defNames.</summary>
    public string kind = "", protection = "";
    /// <summary>Who sent it and to whom, in truth, and the faction it seemed to be from.</summary>
    public TrafficEnd senderSort, receiverSort;
    public int sender = -1, faction = -1, seems = -1, receiver = -1, receiverFaction = -1;
    public string senderName = "", receiverName = "", goods = "";
    /// <summary>Where it was sent from, in truth.</summary>
    public PlanetTile place = PlanetTile.Invalid;
    public TrafficEvent eventSort;
    public int eventNumber = -1;
    /// <summary>What heard it, in words, and where that was.</summary>
    public string by = "";
    public PlanetTile ear = PlanetTile.Invalid;
    /// <summary>The bearing taken on it, in degrees clockwise from north, and how far it may be off either way; an error of 0 for no bearing.</summary>
    public float bearing, error;
    /// <summary>Whether somebody was listening as it was heard, and whether what it said is known.</summary>
    public bool listened, read;
    /// <summary>Bearings other ears took on the same call; null for none. And from a satellite, which takes no bearing, about where it was sent from and within how many tiles (Radio 0.611.0).</summary>
    public List<EarBearing>? others;
    public PlanetTile near = PlanetTile.Invalid;
    public float within;

    public bool HasBearing => error > 0f;

    /// <summary>Whether it says anything of where it was sent from (<see cref="StationPlaces"/>).</summary>
    public bool Places => HasBearing || others is { Count: > 0 } || within > 0f;

    public PhobosTrafficKindDef? Kind => DefDatabase<PhobosTrafficKindDef>.GetNamedSilentFail(kind);

    public BandDef? Band => DefDatabase<BandDef>.GetNamedSilentFail(band);

    /// <summary>Its level of protection's place in the order; 0, in clear, for one that is gone.</summary>
    public int Protected => DefDatabase<PhobosTrafficProtectionDef>.GetNamedSilentFail(protection)?.order ?? 0;

    /// <summary>In clear and not understood yet: anybody who sits down with the log can read it.</summary>
    public bool Waits => !read && Protected <= 0;

    public void ExposeData()
    {
        Scribe_Values.Look(ref tick, "PhobosIntercept_Tick");
        Scribe_Values.Look(ref seconds, "PhobosIntercept_Seconds");
        Scribe_Values.Look(ref margin, "PhobosIntercept_Margin");
        Scribe_Values.Look(ref band, "PhobosIntercept_Band", "");
        Scribe_Values.Look(ref kind, "PhobosIntercept_Kind", "");
        Scribe_Values.Look(ref protection, "PhobosIntercept_Protection", "");
        Scribe_Values.Look(ref senderSort, "PhobosIntercept_SenderSort");
        Scribe_Values.Look(ref sender, "PhobosIntercept_Sender", -1);
        Scribe_Values.Look(ref senderName, "PhobosIntercept_SenderName", "");
        Scribe_Values.Look(ref faction, "PhobosIntercept_Faction", -1);
        Scribe_Values.Look(ref seems, "PhobosIntercept_Seems", -1);
        Scribe_Values.Look(ref receiverSort, "PhobosIntercept_ReceiverSort");
        Scribe_Values.Look(ref receiver, "PhobosIntercept_Receiver", -1);
        Scribe_Values.Look(ref receiverName, "PhobosIntercept_ReceiverName", "");
        Scribe_Values.Look(ref receiverFaction, "PhobosIntercept_ReceiverFaction", -1);
        Scribe_Values.Look(ref goods, "PhobosIntercept_Goods", "");
        Scribe_Values.Look(ref place, "PhobosIntercept_Place", PlanetTile.Invalid);
        Scribe_Values.Look(ref eventSort, "PhobosIntercept_EventSort");
        Scribe_Values.Look(ref eventNumber, "PhobosIntercept_Event", -1);
        Scribe_Values.Look(ref by, "PhobosIntercept_By", "");
        Scribe_Values.Look(ref ear, "PhobosIntercept_Ear", PlanetTile.Invalid);
        Scribe_Values.Look(ref bearing, "PhobosIntercept_Bearing");
        Scribe_Values.Look(ref error, "PhobosIntercept_Error");
        Scribe_Values.Look(ref listened, "PhobosIntercept_Listened");
        Scribe_Values.Look(ref read, "PhobosIntercept_Read");
        Scribe_Values.Look(ref near, "PhobosIntercept_Near", PlanetTile.Invalid);
        Scribe_Values.Look(ref within, "PhobosIntercept_Within");
        // Written only where there are any: most calls have none.
        if (Scribe.mode != LoadSaveMode.Saving || others is { Count: > 0 }) Scribe_Collections.Look(ref others, "PhobosIntercept_Others", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        others?.RemoveAll(static one => one == null);
        band ??= "";
        kind ??= "";
        protection ??= "";
        senderName ??= "";
        receiverName ??= "";
        goods ??= "";
        by ??= "";
    }
}

/// <summary>
/// An intercept file (Radio 0.609.0; SI7: "An intercept is a file"): what the colony heard of one net on one day, brought to one home. One file for the day, never one a call, so a list of
/// files stays short. Until the net has a name (<see cref="Intercepts.Named(TrafficNet)"/>) it is called by where on the band it was heard.
/// </summary>
public sealed class PhobosIntercept : IExposable, IDataFile
{
    public int id;
    /// <summary>The home it is kept at; null while it is still aboard <see cref="carrier"/>.</summary>
    public MapParent? home;
    public Thing? carrier;
    /// <summary>The net (<see cref="TrafficNet"/>) and the day of the world it was heard on.</summary>
    public int faction = -1, other = -1;
    public string word = "";
    public int day;
    public List<HeardCall> calls = new();
    /// <summary>Calls beyond the most a log writes down one by one: counted, and nothing more.</summary>
    public int more;
    /// <summary>What they all take to keep, in bits.</summary>
    public double bits;

    public TrafficNet Net => new(faction, other, word);

    /// <summary>How many calls it heard, those only counted among them.</summary>
    public int Heard => calls.Count + more;

    public int LastHeard => calls.Count > 0 ? calls[calls.Count - 1].tick : 0;

    /// <summary>Whether the day it is of is over, so nothing more is added to it.</summary>
    public bool Closed => Intercepts.DayOf(Find.TickManager.TicksGame) > day;

    /// <summary>Whether reading it would tell anything: a call in clear that nobody was listening to.</summary>
    public bool Waits => calls.Exists(static call => call.Waits);

    // ---- As a file of its home's ----

    public string FileKey => "intercept:" + id;
    public string FileLabel => "PhobosRadioIntercept_File".Translate(Intercepts.NameOf(this).Named("NET"), Heard.Named("COUNT"),
        GenDate.DateShortStringAt((long)day * GenDate.TicksPerDay, home != null ? Find.WorldGrid.LongLatOf(home.Tile) : default).Named("DATE")).Resolve();
    public double FileBits => bits;
    public PhobosFileKindDef FileKind => Services.RadioFileKinds.PhobosFile_Intercept;
    public long FileSince => (long)day * GenDate.TicksPerDay;
    public bool FileKeep => false;
    public bool FileQuiet => true;

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosIntercept_Id");
        Scribe_References.Look(ref home, "PhobosIntercept_Home");
        Scribe_References.Look(ref carrier, "PhobosIntercept_Carrier");
        Scribe_Values.Look(ref faction, "PhobosIntercept_NetFaction", -1);
        Scribe_Values.Look(ref other, "PhobosIntercept_NetOther", -1);
        Scribe_Values.Look(ref word, "PhobosIntercept_NetWord", "");
        Scribe_Values.Look(ref day, "PhobosIntercept_Day");
        Scribe_Collections.Look(ref calls, "PhobosIntercept_Calls", LookMode.Deep);
        Scribe_Values.Look(ref more, "PhobosIntercept_More");
        Scribe_Values.Look(ref bits, "PhobosIntercept_Bits");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        word ??= "";
        calls ??= new List<HeardCall>();
        calls.RemoveAll(static call => call == null);
    }
}

/// <summary>
/// What the colony knows of a net it has heard: how many of its calls, and how many it read. Its name is known after enough of either. Since Radio 0.610.0 also when in the last quadrum they
/// were heard and on what (<see cref="NetReadings"/>), and what was told of it last.
/// </summary>
public sealed class HeardNet : IExposable
{
    public int faction = -1, other = -1;
    public string word = "";
    public int calls, read, first, last;
    /// <summary>The parts of days it was heard in by the homes' own ears, and how many calls in each; the bands, in the words of the record of hours; and the band it was last heard on.</summary>
    public List<int> slots = new(), counts = new();
    public List<string> bands = new();
    public string bandLast = "";
    /// <summary>What was told of it last, usual for nothing, and when.</summary>
    public NetReading told = NetReading.Usual;
    public int toldTick;
    /// <summary>Whether a satellite that follows up what is heard was sent to look at it as a new one, which happens once (Radio 0.613.0).</summary>
    public bool looked;

    public TrafficNet Net => new(faction, other, word);

    internal void Count(int slot, string band)
    {
        if (!bands.Contains(band)) bands.Add(band);
        int at = slots.LastIndexOf(slot);
        if (at >= 0)
        {
            counts[at]++;
            return;
        }
        slots.Add(slot);
        counts.Add(1);
    }

    /// <summary>Forgets the parts of days before this one.</summary>
    internal void Trim(int from)
    {
        for (int i = slots.Count - 1; i >= 0; i--)
        {
            if (slots[i] >= from) continue;
            slots.RemoveAt(i);
            counts.RemoveAt(i);
        }
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref faction, "PhobosHeardNet_Faction", -1);
        Scribe_Values.Look(ref other, "PhobosHeardNet_Other", -1);
        Scribe_Values.Look(ref word, "PhobosHeardNet_Word", "");
        Scribe_Values.Look(ref calls, "PhobosHeardNet_Calls");
        Scribe_Values.Look(ref read, "PhobosHeardNet_Read");
        Scribe_Values.Look(ref first, "PhobosHeardNet_First");
        Scribe_Values.Look(ref last, "PhobosHeardNet_Last");
        Scribe_Collections.Look(ref slots, "PhobosHeardNet_Parts", LookMode.Value);
        Scribe_Collections.Look(ref counts, "PhobosHeardNet_Counts", LookMode.Value);
        Scribe_Collections.Look(ref bands, "PhobosHeardNet_Bands", LookMode.Value);
        Scribe_Values.Look(ref bandLast, "PhobosHeardNet_BandLast", "");
        Scribe_Values.Look(ref told, "PhobosHeardNet_Told", NetReading.Usual);
        Scribe_Values.Look(ref toldTick, "PhobosHeardNet_ToldTick");
        Scribe_Values.Look(ref looked, "PhobosHeardNet_Looked");
        word ??= "";
        bandLast ??= "";
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        slots ??= new List<int>();
        counts ??= new List<int>();
        bands ??= new List<string>();
        // The two go together, whatever a save was made to hold.
        while (counts.Count < slots.Count) slots.RemoveAt(slots.Count - 1);
        while (slots.Count < counts.Count) counts.RemoveAt(counts.Count - 1);
    }
}

/// <summary>
/// The colony's intercept files and the nets it has heard (Radio 0.609.0; docs/development/signals-intelligence-files.md). What writes and reads them is <see cref="Intercepts"/>, and what hears
/// is <see cref="Ears"/>.
/// <para>Cost: one look every 250 ticks (<see cref="Ears.Look"/>), which ends at once in a colony with nothing to hear with. Saved: at most <see cref="PhobosTrafficRulesDef.logsPerHome"/> logs
/// and <see cref="PhobosTrafficRulesDef.callsPerHome"/> calls a home, about 0.7 MB when full [A], and a line for each net heard.</para>
/// </summary>
public sealed class GameComponent_PhobosIntercepts : GameComponent
{
    internal List<PhobosIntercept> logs = new();
    internal List<HeardNet> nets = new();
    internal int nextId = 1;
    /// <summary>How long the homes' own ears listened, by the part of the day (<see cref="NetReadings"/>); the part last judged; what waits for the day's report; and when somebody was last heard
    /// asking for help or setting out (<see cref="RadioRegion"/>). All since Radio 0.610.0.</summary>
    internal List<ListenedPart> listened = new();
    internal int judged = int.MinValue, regionTick;
    internal List<string> lines = new();

    public GameComponent_PhobosIntercepts(Game game) => Ears.Clear();

    public static GameComponent_PhobosIntercepts? Current => Phobos.Framework.Persistence.RememberedPart.Of<GameComponent_PhobosIntercepts>(Verse.Current.Game);

    public IReadOnlyList<PhobosIntercept> Logs => logs;

    public IReadOnlyList<HeardNet> Nets => nets;

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % Ears.LookTicks == Ears.LookAt) Ears.Look(this);
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref logs, "PhobosIntercept_Logs", LookMode.Deep);
        Scribe_Collections.Look(ref nets, "PhobosIntercept_Nets", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosIntercept_NextId", 1);
        Scribe_Collections.Look(ref listened, "PhobosIntercept_Listened", LookMode.Deep);
        Scribe_Values.Look(ref judged, "PhobosIntercept_Judged", int.MinValue);
        Scribe_Collections.Look(ref lines, "PhobosIntercept_Lines", LookMode.Value);
        Scribe_Values.Look(ref regionTick, "PhobosIntercept_RegionTick");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        listened ??= new List<ListenedPart>();
        listened.RemoveAll(static part => part == null);
        lines ??= new List<string>();
        logs ??= new List<PhobosIntercept>();
        nets ??= new List<HeardNet>();
        logs.RemoveAll(static log => log == null);
        nets.RemoveAll(static net => net == null);
    }
}
