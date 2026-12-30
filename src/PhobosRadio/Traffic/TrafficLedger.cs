using System;
using System.Collections.Generic;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Operations;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>
/// One message that went over the air, as whoever asks gets it: an entry's, or a deal's, which is never kept in the ledger. What is behind it (<see cref="Event"/>, <see cref="Number"/>)
/// is hidden from the player until it is read, and an ear is shown <see cref="SaysItIs"/>, never the sender's true faction, where the two differ.
/// </summary>
public sealed record TrafficMessage(PhobosTrafficKindDef Kind, int Tick, BandDef Band, RelayNode From, TrafficParty Sender, TrafficParty Receiver, int SaysItIs,
    PhobosTrafficProtectionDef? Protection, float Seconds, TrafficEvent Event, int Number, string Goods = "", PhobosTrafficEntry? Entry = null)
{
    public TrafficNet Net => TrafficRule.NetOf(Sender.Faction, Receiver.Faction, Kind.net);

    /// <summary>The faction it seems to be from: what it says, or the truth.</summary>
    public int Seems => SaysItIs >= 0 ? SaysItIs : Sender.Faction;
}

/// <summary>
/// The ledger of traffic's one door (Radio 0.608.0; docs/development/signals-intelligence-ledger.md, SI1 and SI2): everything that writes an entry comes in here, and everything that wants
/// to know what was on the air asks <see cref="Between"/>. Entries are written as things happen: a plan of attack reaching a stage, a party or a ship setting out, a flight going up, a call to the
/// colony's air zone. Trade is read from the deals the world's industry keeps already, never written down twice (the owner's card si-ledger-deals). What carries no radio writes nothing.
/// <para><b>It tells the player nothing</b> and changes nothing that happens: a writer that fails is caught and logged once, and the plan or the trip goes on.</para>
/// <para>Cost: nothing ticks. An entry, about a dozen a day, takes its first message's link sum and a walk of the list. A look back costs what was on the air: the open runs, and the deals' calls
/// of those hours, found in a list made once a quadrum.</para>
/// </summary>
public static class TrafficLedger
{
    static GameComponent_PhobosTraffic? Store => GameComponent_PhobosTraffic.Current;

    static PhobosTrafficRulesDef Figures => PhobosTrafficRulesDef.Current;

    static readonly HashSet<string> failed = new();

    static void Safely(string what, Action write)
    {
        try
        {
            write();
        }
        catch (Exception e)
        {
            if (failed.Add(what)) RadioMod.Logger.Error("The ledger of radio traffic could not note " + what + "; whatever sent it goes on as before. Said once.", e);
        }
    }

    // ---- The writers ----

    /// <summary>A plan of attack reached a stage: orders to the scouts, a town busy with its fighters, a raid's report home, or word that it is off.</summary>
    internal static void Reached(PhobosAttackPlan plan) => Safely("a plan's stage", () =>
    {
        if (plan.stage != PlanStage.Gather) Close(TrafficEvent.Plan, plan.id, TrafficDefOf.PhobosTraffic_Gathering, Find.TickManager.TicksGame, signedOff: false);
        if (plan.faction is not { } faction || TownOf(plan.town) is not { } town || SettlementRadios.EndOf(town) is not { } net) return;
        TrafficParty sender = Party(town), away = new(TrafficEnd.Force, town.ID, town.LabelCap, faction.loadID);
        PlanetTile target = plan.targetKind == SubjectKind.Map && Known.MapOf(plan.target) is { } home ? home.Tile : PlanetTile.Invalid;
        switch (plan.stage)
        {
            case PlanStage.Look when target.Valid && SetOf(town, target, TrafficEnd.Force) is { } scouts:
                Write(TrafficDefOf.PhobosTraffic_ScoutsSent, net, sender, scouts, away, TrafficEvent.Plan, plan.id);
                break;
            case PlanStage.Gather when SetOf(town, town.Tile, TrafficEnd.Force) is { } fighters:
                if (OpenRun(TrafficEvent.Plan, plan.id, TrafficDefOf.PhobosTraffic_Gathering) == null)
                    Write(TrafficDefOf.PhobosTraffic_Gathering, net, sender, fighters, away, TrafficEvent.Plan, plan.id);
                break;
            case PlanStage.Struck when target.Valid && SetOf(town, target, TrafficEnd.Raid) is { } raid:
                Write(TrafficDefOf.PhobosTraffic_RaidUnderWay, raid, new TrafficParty(TrafficEnd.Raid, plan.id, faction.Name, faction.loadID), net, sender, TrafficEvent.Plan, plan.id);
                break;
            case PlanStage.StoodDown when SetOf(town, town.Tile, TrafficEnd.Force) is { } waiting:
                Write(TrafficDefOf.PhobosTraffic_StoodDown, net, sender, waiting, away, TrafficEvent.Plan, plan.id);
                break;
        }
    });

    /// <summary>A party or a ship set out: it reports to its town as it leaves and every day after.</summary>
    internal static void SetOut(WorldObject_PhobosRoadTraveller traveller) => Safely("a trip", () =>
    {
        // A ship held in port by the sea reports when she sails.
        if (traveller is WorldObject_PhobosShip { Weatherbound: true } || traveller.from is not { } town) return;
        if (OpenRun(TrafficEvent.Trip, traveller.ID, null) != null || EndOfTrip(traveller, town) is not { } set || SettlementRadios.EndOf(town) is not { } home) return;
        bool ship = traveller is WorldObject_PhobosShip;
        var sender = new TrafficParty(ship ? TrafficEnd.Ship : TrafficEnd.Party, traveller.ID, (traveller as WorldObject_PhobosShip)?.ShipName ?? traveller.fromName, traveller.Faction?.loadID ?? -1);
        Write(ship ? TrafficDefOf.PhobosTraffic_ShipAtSea : TrafficDefOf.PhobosTraffic_PartyOnTheRoad, set, sender, home, Party(town), TrafficEvent.Trip, traveller.ID);
    });

    /// <summary>A trip is over: arrived, or home again.</summary>
    internal static void TripOver(WorldObject_PhobosRoadTraveller traveller) => Safely("a trip's end", () =>
        Close(TrafficEvent.Trip, traveller.ID, null, Find.TickManager.TicksGame, signedOff: false));

    /// <summary>A flight went up: it calls as it leaves, every hour, and as it comes down. One whose kind carries no radio says nothing.</summary>
    internal static void Up(SkyFlight flight) => Safely("a flight", () =>
    {
        if (flight.def.radio is not { } set || SettlementRadios.EndFor(set) is not { } end) return;
        var pilot = new RelayNode(end, flight.from, flight.craft, flight, SiteMetres: flight.metres, Airborne: true, Moving: true);
        Write(TrafficDefOf.PhobosTraffic_Flight, pilot, Party(flight), null, new TrafficParty(TrafficEnd.Town, -1, flight.toName, flight.faction.loadID), TrafficEvent.Flight, flight.id, at: flight.start);
    });

    /// <summary>A flight is down, or lost: one that got there says so.</summary>
    internal static void Down(SkyFlight flight) => Safely("a flight's end", () =>
        Close(TrafficEvent.Flight, flight.id, TrafficDefOf.PhobosTraffic_Flight, flight.Ends, signedOff: flight.lostShare >= 1f));

    /// <summary>A flight called the colony's air zone, as itself or as another faction's (EB1).</summary>
    internal static void CalledZone(SkyFlight flight, Map map, PlanetTile at, Faction? claimed) => Safely("a call to an air zone", () =>
    {
        if (flight.def.radio is not { } set || SettlementRadios.EndFor(set) is not { } end) return;
        int now = Find.TickManager.TicksGame;
        var pilot = new RelayNode(end, at, flight.craft, flight, SiteMetres: flight.MetresAt(now), Airborne: true, Moving: true);
        Write(TrafficDefOf.PhobosTraffic_ZoneCall, pilot, Party(flight), null, Party(map), TrafficEvent.Flight, flight.id, claimed != null && claimed != flight.faction ? claimed.loadID : -1);
    });

    /// <summary>A raid going badly told its town so (<see cref="RaidOperators"/>, Radio 0.609.0).</summary>
    internal static void RaidCalled(RelayNode raid, Faction faction, Settlement town) => Safely("a beaten raid's call", () =>
        Write(TrafficDefOf.PhobosTraffic_RaidCallsHome, raid, new TrafficParty(TrafficEnd.Raid, -1, faction.Name, faction.loadID), SettlementRadios.EndOf(town), Party(town), TrafficEvent.None, -1));

    /// <summary>Something bad befell a town, and it asks its friends for help (Radio 0.610.0; RE9): one that nothing it sends on survived says nothing.</summary>
    internal static void AskedForHelp(Settlement town) => Safely("a call for help", () =>
    {
        if (town.Faction is not { IsPlayer: false } || SettlementRadios.EndOf(town) is not { } net) return;
        Write(TrafficDefOf.PhobosTraffic_CallsForHelp, net, Party(town), null, new TrafficParty(TrafficEnd.None, -1, "", town.Faction.loadID), TrafficEvent.None, -1);
    });

    /// <summary>
    /// Writes one entry: a call, sent when the net next carries it, or a run, open until <see cref="Close"/>. Nothing where the game has no ledger. The one place an entry is made.
    /// </summary>
    internal static PhobosTrafficEntry? Write(PhobosTrafficKindDef kind, RelayNode from, TrafficParty sender, RelayNode? to, TrafficParty receiver, TrafficEvent sort, int number, int saysItIs = -1,
        int at = -1)
    {
        if (Store is not { } store) return null;
        SweepGone(store);
        int now = Find.TickManager.TicksGame, asked = at < 0 ? now : at;
        (int Tick, BandDef Band)? first = TrafficNets.Carry(kind, from, to, asked);
        int sent = kind.run ? asked : first?.Tick ?? asked;
        TechLevel tech = FactionOf(sender.Faction)?.def.techLevel ?? TechLevel.Undefined;
        var entry = new PhobosTrafficEntry
        {
            sent = sent, until = kind.run ? TrafficRule.Open : sent, messages = kind.messages, run = kind.run, seconds = kind.seconds, faction = sender.Faction, kind = kind.defName,
            senderSort = sender.Sort, senderNumber = sender.Number, senderName = sender.Name, receiverSort = receiver.Sort, receiverNumber = receiver.Number, receiverName = receiver.Name,
            receiverFaction = receiver.Faction, saysItIs = saysItIs, place = from.Tile, set = from.End.Thing.def.defName, watts = from.End.TransmitPowerWatts, mode = from.End.Mode.defName,
            band = first?.Band.defName ?? "", protection = PhobosTrafficProtectionDef.For(kind, tech)?.defName ?? "", eventSort = sort, eventNumber = number,
        };
        store.Add(entry, Figures.entriesPerFaction, Figures.keepDays * GenDate.TicksPerDay, now);
        return entry;
    }

    static PhobosTrafficEntry? OpenRun(TrafficEvent sort, int number, PhobosTrafficKindDef? kind)
    {
        if (Store is not { } store) return null;
        for (int i = store.Entries.Count - 1; i >= 0; i--)
            if (store.Entries[i] is { IsOpen: true } entry && entry.eventSort == sort && entry.eventNumber == number && (kind == null || entry.kind == kind.defName)) return entry;
        return null;
    }

    static void Close(TrafficEvent sort, int number, PhobosTrafficKindDef? kind, int until, bool signedOff)
    {
        if (OpenRun(sort, number, kind) is not { } entry) return;
        entry.until = Math.Max(entry.sent, until);
        entry.signedOff = signedOff;
    }

    /// <summary>A run whose sender or whose event is gone, with nobody to say so (a party taken on the road, a faction's plan dropped), has ended.</summary>
    static void SweepGone(GameComponent_PhobosTraffic store)
    {
        int now = Find.TickManager.TicksGame;
        foreach (PhobosTrafficEntry entry in store.Entries)
        {
            if (!entry.IsOpen || Goes(entry)) continue;
            entry.until = Math.Max(entry.sent, now);
        }
    }

    static bool Goes(PhobosTrafficEntry entry) => entry.eventSort switch
    {
        TrafficEvent.Trip => TripOf(entry.eventNumber) != null,
        TrafficEvent.Plan => PlanOf(entry.eventNumber) is { stage: PlanStage.Gather },
        TrafficEvent.Flight => FlightOf(entry.eventNumber) != null,
        _ => true,
    };

    // ---- What was on the air ----

    /// <summary>
    /// Every message that went within these ticks (the first counted, the last not), the earliest first: each on the band it went on, from where its sender was. Trade's calls are among them
    /// while world industry is on. A message still waiting for a band is there at the hour it goes.
    /// </summary>
    public static List<TrafficMessage> Between(int from, int to)
    {
        var found = new List<TrafficMessage>();
        if (Store is not { } store) return found;
        SweepGone(store);
        int waits = Figures.waitHours * GenDate.TicksPerHour;
        foreach (PhobosTrafficEntry entry in store.Entries)
        {
            if (!entry.IsOpen && entry.until < from - waits || entry.sent >= to || entry.band.Length == 0 && !entry.run) continue;
            if (entry.Kind is not { } kind) continue;
            if (!entry.run)
            {
                // A call's hour was settled as it was written.
                foreach (int tick in TrafficRule.Times(entry, from, to, GenDate.TicksPerDay))
                    if (SenderAt(entry, tick) is { } end && DefDatabase<BandDef>.GetNamedSilentFail(entry.band) is { } band) found.Add(MessageOf(entry, kind, tick, band, end));
                continue;
            }
            foreach (int asked in TrafficRule.Times(entry, kind.onAirBand ? from : from - waits, to, GenDate.TicksPerDay))
                if (Settled(entry, kind, asked) is { } sent && sent.Tick >= from && sent.Tick < to && SenderAt(entry, sent.Tick) is { } end)
                    found.Add(MessageOf(entry, kind, sent.Tick, sent.Band, end));
        }
        TrafficDeals.Between(from, to, found);
        // Radio 0.609.0: and what is on the air because it stands or walks there now.
        TrafficLive.Between(from, to, found);
        NumbersStations.Between(from, to, found);
        PaperReadings.Between(from, to, found);
        found.Sort(static (a, b) => a.Tick.CompareTo(b.Tick));
        return found;
    }

    /// <summary>When a run's message really goes and on which band, worked out once (Radio 0.609.0): the ears ask every few minutes about the same messages still waiting for a band. Never saved.</summary>
    static readonly Dictionary<(int Entry, int Asked), (int Tick, BandDef Band)?> settled = new();

    internal static void Clear() => settled.Clear();

    static (int Tick, BandDef Band)? Settled(PhobosTrafficEntry entry, PhobosTrafficKindDef kind, int asked)
    {
        if (settled.TryGetValue((entry.id, asked), out (int Tick, BandDef Band)? known)) return known;
        if (settled.Count > 4000) settled.Clear();
        return settled[(entry.id, asked)] = SenderAt(entry, asked) is { } end ? TrafficNets.Carry(kind, end, ReceiverOf(entry, end), asked) : null;
    }

    static TrafficMessage MessageOf(PhobosTrafficEntry entry, PhobosTrafficKindDef kind, int tick, BandDef band, RelayNode from) =>
        new(kind, tick, band, from, entry.Sender, entry.Receiver, entry.saysItIs, DefDatabase<PhobosTrafficProtectionDef>.GetNamedSilentFail(entry.protection), entry.seconds, entry.eventSort,
            entry.eventNumber, Entry: entry);

    /// <summary>Whoever sent an entry, with its radio, where it was: a flight at that tick, a party where it is now or was as it set out. Null once its set is no longer in the game.</summary>
    static RelayNode? SenderAt(PhobosTrafficEntry entry, int tick)
    {
        switch (entry.senderSort)
        {
            case TrafficEnd.Town when TownOf(entry.senderNumber) is { } town:
                return SettlementRadios.EndOf(town);
            case TrafficEnd.Party or TrafficEnd.Ship when TripOf(entry.senderNumber) is { from: { } town } traveller:
                return EndOfTrip(traveller, town);
            case TrafficEnd.Raid when TownOf(entry.receiverNumber) is { } town:
                return SetOf(town, entry.place, TrafficEnd.Raid);
            case TrafficEnd.Flight when FlightOf(entry.senderNumber) is { } flight && entry.Kind is { run: true }:
                return SettlementRadios.EndFor(DefDatabase<ThingDef>.GetNamedSilentFail(entry.set) ?? flight.def.radio!) is { } aboard
                    ? new RelayNode(aboard, flight.Way.TileAt(flight.ShareAt(tick)), flight.craft, flight, SiteMetres: flight.MetresAt(tick), Airborne: true, Moving: true) : null;
        }
        // The sender is gone: its set as it was, where the entry was written.
        return entry.place.Valid && DefDatabase<ThingDef>.GetNamedSilentFail(entry.set) is { } set && SettlementRadios.EndFor(set) is { } end
            ? new RelayNode(end, entry.place, entry.senderName, (object?)FactionOf(entry.faction) ?? entry, SiteMetres: RelayNode.SiteOf(entry.place)) : null;
    }

    static RelayNode? ReceiverOf(PhobosTrafficEntry entry, RelayNode sender) => entry.receiverSort switch
    {
        TrafficEnd.Town when TownOf(entry.receiverNumber) is { } town => SettlementRadios.EndOf(town),
        TrafficEnd.Force when TownOf(entry.receiverNumber) is { } town => SetOf(town, sender.Tile, TrafficEnd.Force),
        _ => null,
    };

    // ---- Ends ----

    internal static TrafficParty Party(Settlement town) => new(TrafficEnd.Town, town.ID, town.LabelCap, town.Faction?.loadID ?? -1);

    static TrafficParty Party(SkyFlight flight) => new(TrafficEnd.Flight, flight.id, flight.craft, flight.faction.loadID);

    /// <summary>One of the colony's homes as an end like any other: what the colony itself sends is written the same way once something reads it (si-s11).</summary>
    internal static TrafficParty Party(Map home) => new(TrafficEnd.Home, home.uniqueID, home.Parent?.LabelCap ?? "", Faction.OfPlayer.loadID);

    /// <summary>A party's or a ship's radios, by the rule that finds it by radio (LR34): its town's own mix, carried along.</summary>
    static RelayNode? EndOfTrip(WorldObject_PhobosRoadTraveller traveller, Settlement town) => SettlementRadios.EndOf(town) is { } theirs
        ? theirs with { Tile = traveller.Tile, Label = traveller.LabelCap, Owner = traveller, Moving = true, SiteMetres = RelayNode.SiteOf(traveller.Tile) } : null;

    /// <summary>What a town's people away from it talk by: the field set, on the bands their town works (NR1, <see cref="RaidNets"/>). Null where the town sends on nothing.</summary>
    internal static RelayNode? SetOf(Settlement town, PlanetTile at, TrafficEnd sort)
    {
        if (RadioRulesDef.Current.fieldSet is not { } set || !SettlementRadios.Talks(town)) return null;
        List<PhobosTownRadioPartDef> parts = TownRadios.PartsOf(town).FindAll(static part => !part.receiveOnly && part.onFoot);
        RadioEndpoint? end = parts.Exists(static part => part.bands.Count > 0) ? TownRadios.Make(set, parts, people: -1) : SettlementRadios.EndFor(set);
        return end == null ? null : new RelayNode(end, at, town.LabelCap, sort == TrafficEnd.Raid ? (object)town.Faction : town, Moving: true, SiteMetres: RelayNode.SiteOf(at));
    }

    internal static Settlement? TownOf(int id)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.ID == id && !town.Destroyed) return town;
        return null;
    }

    internal static WorldObject_PhobosRoadTraveller? TripOf(int id)
    {
        if (GameComponent_PhobosGroundTraffic.Current is { } roads)
            foreach (WorldObject_PhobosRoadTraveller party in roads.Parties)
                if (party is { Destroyed: false } && party.ID == id) return party;
        if (GameComponent_PhobosSeaTraffic.Current is { } seas)
            foreach (WorldObject_PhobosShip ship in seas.Ships)
                if (ship is { Destroyed: false } && ship.ID == id) return ship;
        // Just set out, and not yet on its sender's list.
        foreach (WorldObject each in Find.WorldObjects.AllWorldObjects)
            if (each.ID == id) return each as WorldObject_PhobosRoadTraveller;
        return null;
    }

    static PhobosAttackPlan? PlanOf(int id)
    {
        if (GameComponent_PhobosOperations.Current is { } operations)
            foreach (PhobosAttackPlan plan in operations.Plans)
                if (plan.id == id) return plan;
        return null;
    }

    static SkyFlight? FlightOf(int id)
    {
        if (GameComponent_PhobosSky.Current is { } sky)
            foreach (SkyFlight flight in sky.Flights)
                if (flight.id == id) return flight;
        return null;
    }

    internal static Faction? FactionOf(int loadId)
    {
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
            if (faction.loadID == loadId) return faction;
        return null;
    }
}

/// <summary>Hears of what the ledger writes down from the Framework's world part, once at start-up.</summary>
[StaticConstructorOnStartup]
public static class TrafficStartup
{
    static TrafficStartup()
    {
        AttackPlans.StageReached += TrafficLedger.Reached;
        RoadTravellers.SetOut += TrafficLedger.SetOut;
        RoadTravellers.Arrived += TrafficLedger.TripOver;
    }
}
