using System.Collections.Generic;
using Phobos.Framework.Defs;
using RimWorld;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>
/// One kind of traffic (docs/development/signals-intelligence-ledger.md, SI2): what makes somebody send, how much, on which net and how well kept. A modder adds one in XML;
/// what writes it is one line at its own event. Kept in saves by its defName as a word, so a kind that is taken away leaves its entries readable.
/// </summary>
public class PhobosTrafficKindDef : Def
{
    /// <summary>The net's word (Command, Supply, Air, Sea, Trade): with the two factions, it names the net.</summary>
    public string net = "Command";
    /// <summary>How many messages: in all, or a day for a run.</summary>
    public int messages = 1;
    /// <summary>It goes on until something ends it.</summary>
    public bool run;
    /// <summary>How long each message is, in seconds.</summary>
    public float seconds = 30f;
    /// <summary>The best protection its senders bother with; what their faction can do may be less. None: in clear.</summary>
    public PhobosTrafficProtectionDef? protection;
    /// <summary>It goes on the bands with a guard frequency and on no other: a pilot's.</summary>
    public bool onAirBand;
    /// <summary>It is said to whoever listens (Radio 0.610.0), so it goes with nobody named to hear it; on the sender's nearby band, or by shortwave with <see cref="farBands"/>.</summary>
    public bool broadcast, farBands;
    /// <summary>It is a newspaper's front page read out (Radio 0.617.0): whoever hears it has news, so it goes to the towns' papers and is no intercept; nothing is written in the record of calls.</summary>
    public bool readsPaper;
    /// <summary>Bands it may use beside the ordinary ones, where both ends have them: a ship's marine channels.</summary>
    public List<BandDef> alsoOn = new();
    /// <summary>What reading it could teach (SI6, SI25): who, where, when, what. Words for the readers to come; nothing uses them yet.</summary>
    public List<TrafficTeaches> teaches = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (net.NullOrEmpty()) yield return "needs a net word";
        if (messages < 1) yield return "messages must be 1 or more";
        if (seconds <= 0f) yield return "seconds must be above 0";
    }
}

/// <summary>What reading a message could teach.</summary>
public enum TrafficTeaches
{
    Who,
    Where,
    When,
    Goods,
}

/// <summary>A level of protection a message has (SI2, SI21), from in clear to the one-time pad, in <see cref="order"/>. Kept in saves by its defName as a word.</summary>
public class PhobosTrafficProtectionDef : Def
{
    /// <summary>Its place in the order, the weakest 0.</summary>
    public int order;
    /// <summary>The least advanced faction that uses it.</summary>
    public TechLevel leastTech = TechLevel.Undefined;
    /// <summary>Whether it can ever be broken. The one-time pad cannot: it is only ever captured (the owner's card N2 of the numbers stations).</summary>
    public bool breakable = true;

    static List<PhobosTrafficProtectionDef>? inOrder;

    public static List<PhobosTrafficProtectionDef> InOrder
    {
        get
        {
            if (inOrder != null) return inOrder;
            inOrder = new List<PhobosTrafficProtectionDef>(DefDatabase<PhobosTrafficProtectionDef>.AllDefsListForReading);
            inOrder.Sort(static (a, b) => a.order.CompareTo(b.order));
            return inOrder;
        }
    }

    /// <summary>What a message of this kind has when a faction of this level of technology sends it: the lower of the two (SI2). Null only with none loaded.</summary>
    public static PhobosTrafficProtectionDef? For(PhobosTrafficKindDef kind, TechLevel tech)
    {
        List<PhobosTrafficProtectionDef> all = InOrder;
        if (all.Count == 0) return null;
        int able = 0;
        for (int i = 0; i < all.Count; i++)
            if (all[i].leastTech <= tech) able = i;
        return all[Physics.TrafficRule.Protection(kind.protection == null ? 0 : all.IndexOf(kind.protection), able)];
    }
}

/// <summary>The ledger's figures. One Def; the first loaded wins. Every one is authored [A].</summary>
public class PhobosTrafficRulesDef : PhobosRulesDef
{
    /// <summary>The most entries kept for one faction, and the most days an entry is kept after it ended.</summary>
    public int entriesPerFaction = 200;
    public int keepDays = 60;
    /// <summary>Bands no ordinary net uses: a ship's own, and the broadcasts'. A kind names those it may use beside the rest.</summary>
    public List<BandDef> notOrdinary = new();
    /// <summary>The hours of the day the sky is looked at to pick a net's day band and its night band, by the sender's own clock.</summary>
    public List<int> dayHours = new() { 9, 12, 15 };
    public List<int> nightHours = new() { 21, 0, 3 };
    /// <summary>The days of the quadrum looked at.</summary>
    public List<int> sampleDays = new() { 3, 11 };
    /// <summary>The most pairs of towns looked at for one net.</summary>
    public int samplePairs = 3;
    /// <summary>How many hours a message waits for a band that carries, at most; it is not sent at all after them.</summary>
    public int waitHours = 24;
    /// <summary>The least two ends are apart, in metres: two ends on one tile.</summary>
    public float leastMetres = 2000f;
    /// <summary>A deal's calls in the quadrum it is struck, and in each later one it runs.</summary>
    public int dealCallsStruck = 3, dealCallsRunning = 1;

    // ---- What is heard (Radio 0.609.0; docs/development/signals-intelligence-files.md) ----

    /// <summary>How many of a net's calls must be heard before its name is known, with none of them read (the owner's card si-desk-names).</summary>
    public int callsToName = 5;
    /// <summary>The most calls one log writes down; those beyond are only counted. The most logs and the most calls a home keeps, and for how many days after the last call in one.</summary>
    public int callsPerLog = 40, logsPerHome = 100, callsPerHome = 1500, logKeepDays = 60;
    /// <summary>How long a log takes to read: to find the place, in hours, and for each call, in minutes.</summary>
    public float readHoursALog = 0.25f, readMinutesACall = 2f;
    /// <summary>How long a satellite has a place in view, in ticks: what was sent there in that time is what it hears.</summary>
    public int satellitePassTicks = 1300;
    /// <summary>How much of a raid must be lost before its people call home, as a share of those who came; and the least who came for them to have a radio operator.</summary>
    public float raidCallsHomeAt = 0.34f;
    public int raidOperatorFrom = 4;
    /// <summary>What a raid loses with its operator goes by the storyteller's say in trouble (Radio 0.612.0): from the first figure up only the call home, below the second both its plan and some
    /// of its will to go on; and how much smaller a share of losses it then stands.</summary>
    public float cutOffHardFrom = 0.85f, cutOffKindBelow = 0.4f, cutOffRunsSooner = 0.1f;

    // ---- What is made of it (Radio 0.610.0; docs/development/signals-intelligence-desk.md) ----

    /// <summary>The net word of a side's orders, which a gathering raises.</summary>
    public const string Orders = "Command";
    /// <summary>The nets whose change is told at once, once they have a name.</summary>
    public List<string> tellAtOnce = new() { Orders, "Numbers" };
    /// <summary>How rarely luck alone must give a change before it is told (the owner's card si-desk-sure): 1 in 50 for a line of the day's report, 3 in 20 for a net that carries orders.</summary>
    public float lineBelow = 0.02f, ordersBelow = 0.15f;
    /// <summary>The fewest days before the same net is told of again.</summary>
    public float tellAgainDays = 2f;
    /// <summary>What a tick on the listening watch teaches in Intellectual.</summary>
    public float listeningXpPerTick = 0.02f;
    /// <summary>How many more lists a numbers station reads out a day for each war its side fights and each attack it plans, and the most it reads.</summary>
    public int numbersPerWar = 4, numbersPerPlan = 8, numbersMost = 24;

    // ---- Where it is sent from (Radio 0.611.0; docs/development/signals-intelligence-places.md) ----

    /// <summary>How far a bearing may be off either way, in degrees: an intercept desk's on shortwave with a direction-finding array at its home, a listening post's, and a client town's.</summary>
    public float deskBearingDegrees = 4f, postBearingDegrees = 6f, clientBearingDegrees = 5f;
    /// <summary>How many client towns at most add a bearing to one call.</summary>
    public int clientFinders = 3;
    /// <summary>Within how many tiles a satellite's receiver places a call it heard as it passed.</summary>
    public float satellitePlacesTiles = 2f;
    /// <summary>The most tiles a place may be off and still be one; and the most for somebody on the move to be found by it.</summary>
    public float placedWithinTiles = 8f, findsWithinTiles = 4f;
    /// <summary>For how long the calls of somebody on the move belong to one place, and how old a call may be and still find them, in ticks.</summary>
    public int moverTicks = 2500, freshTicks = 15000;
    /// <summary>The most towns a satellite that follows up what is heard is sent to at once, and for how many days a place it pictured is left alone.</summary>
    public int followUpsAtOnce = 2;
    public float followUpAgainDays = 2f;
    /// <summary>For how many days after its first call a net counts as new, and may have its one look (Radio 0.613.0).</summary>
    public float newNetDays = 10f;
    /// <summary>How plainly a thing heard sending counts beside its pictures, where Picture fusion joins them: as a share of what the eye needs.</summary>
    public float heardPlainness = 0.4f;
    /// <summary>A fox hunt: how far off the transmitter is hidden, in cells, and what each tick of it teaches in Intellectual.</summary>
    public IntRange foxCells = new(25, 60);
    public float foxXpPerTick = 0.01f;

    public static PhobosTrafficRulesDef Current => Current<PhobosTrafficRulesDef>();
}

[DefOf]
public static class TrafficDefOf
{
    public static PhobosTrafficKindDef PhobosTraffic_ScoutsSent = null!;
    public static PhobosTrafficKindDef PhobosTraffic_Gathering = null!;
    public static PhobosTrafficKindDef PhobosTraffic_RaidUnderWay = null!;
    public static PhobosTrafficKindDef PhobosTraffic_StoodDown = null!;
    public static PhobosTrafficKindDef PhobosTraffic_Flight = null!;
    public static PhobosTrafficKindDef PhobosTraffic_ZoneCall = null!;
    public static PhobosTrafficKindDef PhobosTraffic_PartyOnTheRoad = null!;
    public static PhobosTrafficKindDef PhobosTraffic_ShipAtSea = null!;
    public static PhobosTrafficKindDef PhobosTraffic_TradeCall = null!;
    public static PhobosTrafficKindDef PhobosTraffic_CampTalk = null!;
    public static PhobosTrafficKindDef PhobosTraffic_RaidersTalk = null!;
    public static PhobosTrafficKindDef PhobosTraffic_RaidCallsHome = null!;
    public static PhobosTrafficKindDef PhobosTraffic_CallsForHelp = null!;
    public static PhobosTrafficKindDef PhobosTraffic_Numbers = null!;
    public static PhobosTrafficKindDef PhobosTraffic_PaperRead = null!;
    public static PhobosTrafficKindDef PhobosTraffic_PaperReadFar = null!;

    static TrafficDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(TrafficDefOf));
}
