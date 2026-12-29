using System.Collections.Generic;
using Phobos.Framework.Persistence;
using Phobos.Radio.Physics;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>One entry of the ledger as a save holds it (<see cref="TrafficEntry"/>): plain numbers and words, so nothing breaks when a town falls or a mod is removed.</summary>
public sealed class PhobosTrafficEntry : TrafficEntry, IExposable
{
    /// <summary>The kind's defName.</summary>
    public string kind = "";
    public TrafficEnd senderSort, receiverSort;
    public int senderNumber = -1, receiverNumber = -1, receiverFaction = -1;
    public string senderName = "", receiverName = "";
    /// <summary>The faction it says it is, where that is not the one it is; -1 for the truth.</summary>
    public int saysItIs = -1;
    /// <summary>Where the first message was sent from, with its layer.</summary>
    public PlanetTile place = PlanetTile.Invalid;
    /// <summary>The sending set's defName, its power, and its mode's defName.</summary>
    public string set = "", mode = "";
    public float watts;
    /// <summary>The band of the first message, by its defName; empty where none carried it.</summary>
    public string band = "";
    /// <summary>The level of protection's defName.</summary>
    public string protection = "";
    /// <summary>The event behind it. Hidden: nothing shows it until the message is read.</summary>
    public TrafficEvent eventSort;
    public int eventNumber = -1;

    public TrafficParty Sender => new(senderSort, senderNumber, senderName, faction);

    public TrafficParty Receiver => new(receiverSort, receiverNumber, receiverName, receiverFaction);

    public PhobosTrafficKindDef? Kind => DefDatabase<PhobosTrafficKindDef>.GetNamedSilentFail(kind);

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosTraffic_Id");
        Scribe_Values.Look(ref sent, "PhobosTraffic_Sent");
        Scribe_Values.Look(ref until, "PhobosTraffic_Until");
        Scribe_Values.Look(ref messages, "PhobosTraffic_Messages", 1);
        Scribe_Values.Look(ref run, "PhobosTraffic_Run");
        Scribe_Values.Look(ref signedOff, "PhobosTraffic_SignedOff");
        Scribe_Values.Look(ref seconds, "PhobosTraffic_Seconds", 30f);
        Scribe_Values.Look(ref faction, "PhobosTraffic_Faction", -1);
        Scribe_Values.Look(ref kind, "PhobosTraffic_Kind", "");
        Scribe_Values.Look(ref senderSort, "PhobosTraffic_SenderSort");
        Scribe_Values.Look(ref senderNumber, "PhobosTraffic_Sender", -1);
        Scribe_Values.Look(ref senderName, "PhobosTraffic_SenderName", "");
        Scribe_Values.Look(ref receiverSort, "PhobosTraffic_ReceiverSort");
        Scribe_Values.Look(ref receiverNumber, "PhobosTraffic_Receiver", -1);
        Scribe_Values.Look(ref receiverName, "PhobosTraffic_ReceiverName", "");
        Scribe_Values.Look(ref receiverFaction, "PhobosTraffic_ReceiverFaction", -1);
        Scribe_Values.Look(ref saysItIs, "PhobosTraffic_SaysItIs", -1);
        Scribe_Values.Look(ref place, "PhobosTraffic_Place", PlanetTile.Invalid);
        Scribe_Values.Look(ref set, "PhobosTraffic_Set", "");
        Scribe_Values.Look(ref watts, "PhobosTraffic_Watts");
        Scribe_Values.Look(ref mode, "PhobosTraffic_Mode", "");
        Scribe_Values.Look(ref band, "PhobosTraffic_Band", "");
        Scribe_Values.Look(ref protection, "PhobosTraffic_Protection", "");
        Scribe_Values.Look(ref eventSort, "PhobosTraffic_EventSort");
        Scribe_Values.Look(ref eventNumber, "PhobosTraffic_Event", -1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        kind ??= "";
        senderName ??= "";
        receiverName ??= "";
        set ??= "";
        mode ??= "";
        band ??= "";
        protection ??= "";
    }
}

/// <summary>
/// The traffic ledger's store (Radio 0.608.0; docs/development/signals-intelligence-ledger.md, SI1 and SI2): a true list of what other sides sent over the air, as it was
/// sent. What reads and writes it is <see cref="TrafficLedger"/>. The player sees nothing of it: it is there for what listens.
/// <para>Cost: nothing ticks. Saved: one list, <c>PhobosTraffic_Entries</c>, of at most <see cref="PhobosTrafficRulesDef.entriesPerFaction"/> entries a faction and
/// <see cref="PhobosTrafficRulesDef.keepDays"/> days; about 700 entries, 0.6 MB, with the busiest settings [A].</para>
/// </summary>
public sealed class GameComponent_PhobosTraffic : GameComponent
{
    List<PhobosTrafficEntry> entries = new();
    int nextId = 1;

    public GameComponent_PhobosTraffic(Game game)
    {
        TrafficNets.Clear();
        TrafficLedger.Clear();
    }

    public static GameComponent_PhobosTraffic? Current => RememberedPart.Of<GameComponent_PhobosTraffic>(Verse.Current.Game);

    /// <summary>Every entry kept, in the order written.</summary>
    public IReadOnlyList<PhobosTrafficEntry> Entries => entries;

    internal void Add(PhobosTrafficEntry entry, int limit, int keepTicks, int now)
    {
        entry.id = nextId++;
        entries.Add(entry);
        List<PhobosTrafficEntry> gone = TrafficRule.Forgotten(entries, entry.faction, limit, keepTicks, now);
        if (gone.Count == 0) return;
        var going = new HashSet<PhobosTrafficEntry>(gone);
        entries.RemoveAll(going.Contains);
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref entries, "PhobosTraffic_Entries", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosTraffic_NextId", 1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        entries ??= new List<PhobosTrafficEntry>();
        entries.RemoveAll(static entry => entry == null);
    }
}
