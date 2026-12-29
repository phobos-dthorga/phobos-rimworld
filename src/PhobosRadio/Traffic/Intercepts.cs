using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Computing;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>
/// The intercept files' one door (Radio 0.609.0; docs/development/signals-intelligence-files.md, SI7 and SI8): every ear files what it heard here, and everything that reads a log comes here.
/// A log is one net on one day at one home. It says nothing by itself: no message, no letter, no alert. A line goes in the radio log when a net's name is learnt and when somebody has read a log.
/// <para>What a call in clear tells is known at once where somebody was listening (the owner's card si-desk-clear), and otherwise once a colonist has read the log. A call kept secret stays sealed: nothing
/// here opens one (slice si-s6).</para>
/// <para>Cost: filing a call walks the home's logs, a hundred at most.</para>
/// </summary>
public static class Intercepts
{
    static GameComponent_PhobosIntercepts? Store => GameComponent_PhobosIntercepts.Current;

    static PhobosTrafficRulesDef Figures => PhobosTrafficRulesDef.Current;

    /// <summary>The day of the world a game tick falls on.</summary>
    public static int DayOf(int tick) => (int)(((long)tick + Find.TickManager.gameStartAbsTick) / GenDate.TicksPerDay);

    // ---- Names ----

    internal static HeardNet? Of(TrafficNet net) => Store?.nets.Find(one => one.faction == net.Faction && one.other == net.Other && one.word == net.Word);

    /// <summary>Whether the colony knows whose net this is: five of its calls heard, or one read (the owner's card si-desk-names).</summary>
    public static bool Named(TrafficNet net) => Of(net) is { } heard && InterceptRule.Named(heard.calls, heard.read, Figures.callsToName);

    /// <summary>What a net's word is called: "supply".</summary>
    public static string WordFor(string word) => ("PhobosRadioNet_" + word).TryTranslate(out TaggedString own) ? own.Resolve() : word.ToLower();

    /// <summary>A net as whoever knows it calls it: "the trade net of X and Y", "X's supply net".</summary>
    public static string NetName(TrafficNet net)
    {
        string word = WordFor(net.Word);
        string first = TrafficLedger.FactionOf(net.Faction)?.Name ?? "PhobosRadioNet_Nobody".Translate().Resolve();
        return net.Other == net.Faction || TrafficLedger.FactionOf(net.Other) is not { } second
            ? "PhobosRadioNet_One".Translate(first.Named("FACTION"), word.Named("NET")).Resolve()
            : "PhobosRadioNet_Two".Translate(first.Named("FACTION"), second.Name.Named("OTHER"), word.Named("NET")).Resolve();
    }

    /// <summary>What to call a net the colony has heard: its name once it is known, before that the frequency it was last heard on.</summary>
    public static string NameOf(HeardNet net) => Named(net.Net) ? NetName(net.Net) : Unknown(net.Net, DefDatabase<BandDef>.GetNamedSilentFail(net.bandLast));

    /// <summary>What to call a log's net: its name once it is known, before that the frequency it was heard on.</summary>
    public static string NameOf(PhobosIntercept log) => Named(log.Net) ? NetName(log.Net) : Unknown(log.Net, log.calls.Count > 0 ? log.calls[0].Band : null);

    static string Unknown(TrafficNet net, BandDef? band) => band == null ? "PhobosRadioNet_Unknown".Translate().Resolve()
        : "PhobosRadioNet_UnknownOn".Translate(TrafficNets.FrequencyMHz(net, band).ToString("0.000").Named("MHZ")).Resolve();

    // ---- Filing ----

    /// <summary>A message as an ear took it down. A bearing where the ear takes one.</summary>
    internal static HeardCall Take(TrafficMessage message, double margin, string by, PlanetTile ear, bool listened, double bearing = 0.0, double error = 0.0) => new()
    {
        tick = message.Tick, seconds = message.Seconds, margin = (float)margin, band = message.Band.defName, kind = message.Kind.defName, protection = message.Protection?.defName ?? "",
        senderSort = message.Sender.Sort, sender = message.Sender.Number, senderName = message.Sender.Name, faction = message.Sender.Faction, seems = message.Seems,
        receiverSort = message.Receiver.Sort, receiver = message.Receiver.Number, receiverName = message.Receiver.Name, receiverFaction = message.Receiver.Faction, goods = message.Goods,
        place = message.From.Tile, eventSort = message.Event, eventNumber = message.Number, by = by, ear = ear, bearing = (float)bearing, error = (float)error, listened = listened,
    };

    /// <summary>The net a call is taken to be on: by who it seems to be from.</summary>
    internal static TrafficNet NetOf(HeardCall call) => TrafficRule.NetOf(call.seems, call.receiverFaction, call.Kind?.net ?? "");

    /// <summary>The same for a message still on the air.</summary>
    internal static TrafficNet NetOf(TrafficMessage message) => TrafficRule.NetOf(message.Seems, message.Receiver.Faction, message.Kind.net);

    /// <summary>
    /// Files a call: in the day's log of its net at a home, or in the notes aboard what heard it, which come home with it. Whoever was listening at home understands one in clear at once.
    /// </summary>
    internal static void File(HeardCall call, MapParent? home, Thing? carrier, Pawn? listener)
    {
        if (Store is not { } store || home == null && carrier == null) return;
        TrafficNet net = NetOf(call);
        int day = DayOf(call.tick);
        PhobosIntercept? log = store.logs.Find(one => one.day == day && one.faction == net.Faction && one.other == net.Other && one.word == net.Word
            && (home != null ? one.home == home : one.home == null && one.carrier == carrier));
        if (log == null)
        {
            log = new PhobosIntercept { id = store.nextId++, home = home, carrier = home == null ? carrier : null, faction = net.Faction, other = net.Other, word = net.Word, day = day };
            store.logs.Add(log);
            if (home?.Map is { } map) DataFiles.Arrive(map, log);
            Forget(store, home, carrier);
        }
        Write(log, call);
        if (home != null) Home(call, listener, home);
        if (Seen.Wants("radio.intercept-filed", null, call.senderSort.ToString()))
            Seen.Note("radio.intercept-filed", null, call.by + ": " + call.senderName + ", " + call.kind + ", " + call.protection, call.senderSort.ToString(),
                new[] { new KeyValuePair<string, double>("marginDb", call.margin), new KeyValuePair<string, double>("listened", call.listened ? 1 : 0) });
    }

    static void Write(PhobosIntercept log, HeardCall call)
    {
        if (log.calls.Count >= Figures.callsPerLog)
        {
            log.more++;
            return;
        }
        log.calls.Add(call);
        log.bits += InterceptRule.Bits(call.seconds);
    }

    /// <summary>A call is at a home: it counts toward its net's name, and one in clear that somebody there heard is understood.</summary>
    static void Home(HeardCall call, Pawn? listener, MapParent home)
    {
        TrafficNet net = NetOf(call);
        HeardNet heard = Heard(net, call.tick);
        bool named = InterceptRule.Named(heard.calls, heard.read, Figures.callsToName);
        heard.calls++;
        heard.last = System.Math.Max(heard.last, call.tick);
        if (listener != null && InterceptRule.ReadAtOnce(call.listened, call.Protected))
        {
            Understood(call, heard, listener);
            // Radio 0.610.0 (RE9): a call for help, or a trader setting out, may be answered while it is news.
            RadioRegion.Overheard(call, listener, home);
        }
        if (!named) Learnt(net, heard, listener, listener?.LabelShort ?? home.LabelCap, call.Band);
        StationPlaces.Came(call);
    }

    /// <summary>A net that had no name may have one now: a line of the radio log, once a net.</summary>
    static void Learnt(TrafficNet net, HeardNet heard, Pawn? listener, string who, BandDef? band)
    {
        if (!InterceptRule.Named(heard.calls, heard.read, Figures.callsToName)) return;
        RadioLog.Add(RadioLogKind.World, "PhobosRadioIntercept_NetNamed".Translate(who.Named("LISTENER"), Unknown(net, band).Named("STATION"), NetName(net).Named("NET")).Resolve());
        if (Seen.Wants("radio.net-named", listener, net.Word)) Seen.Note("radio.net-named", listener, NetName(net), net.Word, new[] { new KeyValuePair<string, double>("calls", heard.calls) });
    }

    static HeardNet Heard(TrafficNet net, int tick)
    {
        if (Of(net) is { } known) return known;
        var heard = new HeardNet { faction = net.Faction, other = net.Other, word = net.Word, first = tick, last = tick };
        Store!.nets.Add(heard);
        return heard;
    }

    /// <summary>What a call said is known: a party or a ship that gave its place is found, and a town is heard of. It never tells of a threat (that waits for what is kept secret, si-s6).</summary>
    static void Understood(HeardCall call, HeardNet net, Pawn reader)
    {
        if (call.read) return;
        call.read = true;
        net.read++;
        switch (call.senderSort)
        {
            case TrafficEnd.Party or TrafficEnd.Ship:
                if (TrafficLedger.TripOf(call.sender) is { Found: false } trip) GroundTraffic.HeardOnFile(trip, reader);
                break;
            case TrafficEnd.Town when TrafficLedger.TownOf(call.sender) is { } town:
                LivingEconomy.SeenAt(town, call.tick);
                break;
        }
    }

    /// <summary>Old logs go, and the oldest of a home that has too many. What is aboard something that is gone went with it.</summary>
    static void Forget(GameComponent_PhobosIntercepts store, MapParent? home, Thing? carrier)
    {
        List<PhobosIntercept> here = store.logs.FindAll(log => home != null ? log.home == home : log.home == null && log.carrier == carrier);
        List<int> gone = InterceptRule.Forgotten(here.ConvertAll(static log => new InterceptLogSize(log.LastHeard > 0 ? log.LastHeard : Find.TickManager.TicksGame, log.calls.Count, log.Waits)),
            Find.TickManager.TicksGame, Figures.logKeepDays * GenDate.TicksPerDay, Figures.logsPerHome, Figures.callsPerHome);
        if (gone.Count == 0) return;
        var going = new HashSet<PhobosIntercept>(gone.Select(i => here[i]));
        store.logs.RemoveAll(going.Contains);
        StationPlaces.Changed();
    }

    /// <summary>What is aboard something of ours that is back at a home is that home's now; what was aboard something lost is lost with it, as are the logs of a home given up.</summary>
    internal static void BringHome(GameComponent_PhobosIntercepts store)
    {
        for (int i = store.logs.Count - 1; i >= 0; i--)
        {
            PhobosIntercept log = store.logs[i];
            if (log.home != null)
            {
                if (log.home.Destroyed) store.logs.RemoveAt(i);
                continue;
            }
            if (log.carrier is not { Destroyed: false } carrier)
            {
                store.logs.RemoveAt(i);
                continue;
            }
            if (carrier.MapHeld is not { IsPlayerHome: true } map) continue;
            store.logs.RemoveAt(i);
            Unload(log.calls, map.Parent);
            if (Seen.Wants("radio.intercept-brought", carrier)) Seen.Note("radio.intercept-brought", carrier, log.Heard + " calls to " + map.Parent.Label);
        }
    }

    /// <summary>Calls taken down far away are filed at a home, in the logs of their own days: from a vehicle's notes or a satellite's log. Nobody at home was listening to them.</summary>
    internal static void Unload(List<HeardCall> calls, MapParent home)
    {
        foreach (HeardCall call in calls) File(call, home, null, null);
    }

    // ---- Reading ----

    /// <summary>The oldest finished log at this home that says something nobody has read, and that nobody is reading; or null.</summary>
    /// <param name="onStoreOnly">Of those on the home's store only: for a computer on its network.</param>
    public static PhobosIntercept? Next(Map map, bool onStoreOnly = false)
    {
        if (Store is not { } store || store.logs.Count == 0) return null;
        PhobosIntercept? best = null;
        for (int i = 0; i < store.logs.Count; i++)
        {
            PhobosIntercept log = store.logs[i];
            if (log.home != map.Parent || best != null && log.day >= best.day || !log.Closed || !log.Waits || onStoreOnly && !DataFiles.OnStore(map, log) || BeingRead(log, map)) continue;
            best = log;
        }
        return best;
    }

    static bool BeingRead(PhobosIntercept log, Map map)
    {
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            if (pawn.CurJobDef == InterceptDefOf.PhobosRadio_ReadIntercept && pawn.CurJob.count == log.id) return true;
        return false;
    }

    public static PhobosIntercept? ById(int id) => Store?.logs.Find(log => log.id == id);

    /// <summary>How long a colonist takes over a log, in ticks, before their own speed.</summary>
    public static float ReadTicks(PhobosIntercept log) =>
        (float)InterceptRule.ReadHours(log.calls.Count(static call => call.Waits), Figures.readHoursALog, Figures.readMinutesACall) * GenDate.TicksPerHour;

    /// <summary>
    /// A colonist has read a log: every call in clear is understood, and one line of the radio log says what they were. What is sealed stays so.
    /// </summary>
    public static void Read(PhobosIntercept log, Pawn reader)
    {
        HeardNet heard = Heard(log.Net, log.LastHeard);
        bool named = InterceptRule.Named(heard.calls, heard.read, Figures.callsToName);
        var said = new List<string>();
        int read = 0;
        foreach (HeardCall call in log.calls)
        {
            if (!call.Waits) continue;
            Understood(call, heard, reader);
            read++;
            string line = Says(call);
            if (!said.Contains(line)) said.Add(line);
        }
        if (read == 0) return;
        if (!named) Learnt(log.Net, heard, reader, reader.LabelShort, log.calls[0].Band);
        string words = string.Join("; ", said.Take(4));
        if (said.Count > 4) words += "; " + "PhobosRadioIntercept_AndMore".Translate((said.Count - 4).Named("COUNT")).Resolve();
        RadioLog.Add(RadioLogKind.World, "PhobosRadioIntercept_Read".Translate(reader.LabelShort.Named("PAWN"), log.FileLabel.Named("FILE"), read.Named("COUNT"), words.Named("SAID")).Resolve());
        if (Seen.Wants("radio.intercept-read", reader)) Seen.Note("radio.intercept-read", reader, log.FileLabel + ": " + words, null, new[] { new KeyValuePair<string, double>("calls", read) });
    }

    /// <summary>A call in one line: who to whom, and what about.</summary>
    static string Says(HeardCall call) => (call.receiverName.Length > 0
        ? "PhobosRadioIntercept_Said".Translate(call.senderName.Named("SENDER"), call.receiverName.Named("RECEIVER"), (call.Kind?.label ?? "?").Named("KIND"))
        : "PhobosRadioIntercept_SaidAll".Translate(call.senderName.Named("SENDER"), (call.Kind?.label ?? "?").Named("KIND"))).Resolve();

    /// <summary>The station's line about what this home heard today and what waits to be read; null with nothing of either.</summary>
    public static string? InspectLine(Map map)
    {
        if (Store is not { } store || store.logs.Count == 0) return null;
        int today = DayOf(Find.TickManager.TicksGame), calls = 0, nets = 0, waiting = 0;
        foreach (PhobosIntercept log in store.logs)
        {
            if (log.home != map.Parent) continue;
            if (log.day == today)
            {
                calls += log.Heard;
                nets++;
            }
            else if (log.Waits) waiting++;
        }
        if (calls == 0 && waiting == 0) return null;
        string line = "PhobosRadioIntercept_Today".Translate(calls.Named("CALLS"), nets.Named("NETS")).Resolve();
        return waiting == 0 ? line : line + " " + "PhobosRadioIntercept_Waiting".Translate(waiting.Named("COUNT")).Resolve();
    }

    /// <summary>Loses a log, to make room or with its disk; whether it was there.</summary>
    internal static bool Lose(PhobosIntercept log)
    {
        StationPlaces.Changed();
        return Store?.logs.Remove(log) == true;
    }
}

/// <summary>The logs at a home as files of that home, beside its recon pictures and its letters.</summary>
public sealed class InterceptFiles : IDataFileSource
{
    public static readonly InterceptFiles Instance = new();

    public void FilesAt(Map home, List<IDataFile> into)
    {
        if (GameComponent_PhobosIntercepts.Current is not { } store) return;
        foreach (PhobosIntercept log in store.Logs)
            if (log.home != null && log.home == home.Parent) into.Add(log);
    }

    public bool Drop(IDataFile file) => file is PhobosIntercept log && Intercepts.Lose(log);
}

[DefOf]
public static class InterceptDefOf
{
    public static JobDef PhobosRadio_ReadIntercept = null!;

    static InterceptDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(InterceptDefOf));
}
