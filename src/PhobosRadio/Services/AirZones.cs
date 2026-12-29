using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One flight as the zone met it (AZ3, AZ5): who, what it did, and what the batteries did. Saved; the zone keeps the newest <see cref="AirZones.LogKept"/>.</summary>
public sealed class AirZoneEntry : IExposable
{
    public int flight, tick, map;
    public string faction = "", label = "";
    public ZoneEntry entry;
    public bool enemy, fired, hit;
    /// <summary>Radio 0.484.0 (EB1): the faction an enemy's scout claimed to be, and whether the claim was seen through; empty for no claim.</summary>
    public string claimed = "";
    public bool caught;
    /// <summary>Where it was from the home that saw it: degrees clockwise from north, and world tiles.</summary>
    public float bearing, tiles;
    /// <summary>Its point on the globe as it came in, and the tile under it.</summary>
    public Vector3 at;
    public PlanetTile tile = PlanetTile.Invalid;

    public void ExposeData()
    {
        Scribe_Values.Look(ref flight, "flight");
        Scribe_Values.Look(ref tick, "tick");
        Scribe_Values.Look(ref map, "map");
        Scribe_Values.Look(ref faction!, "faction", "");
        Scribe_Values.Look(ref label!, "label", "");
        Scribe_Values.Look(ref entry, "entry");
        Scribe_Values.Look(ref enemy, "enemy");
        Scribe_Values.Look(ref fired, "fired");
        Scribe_Values.Look(ref hit, "hit");
        Scribe_Values.Look(ref claimed!, "claimed", "");
        Scribe_Values.Look(ref caught, "caught");
        Scribe_Values.Look(ref bearing, "bearing");
        Scribe_Values.Look(ref tiles, "tiles");
        Scribe_Values.Look(ref at, "at");
        Scribe_Values.Look(ref tile, "tile", PlanetTile.Invalid);
    }
}

/// <summary>A flight plan a friend filed with a home's station (AZ4): whose, for which home, and until when it stands.</summary>
public sealed class AirZonePlan : IExposable
{
    public Faction? faction;
    public int map, filed, until;

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref map, "map");
        Scribe_Values.Look(ref filed, "filed");
        Scribe_Values.Look(ref until, "until");
    }
}

/// <summary>
/// The colony's air defence zones (Radio 0.483.0; docs/development/air-zones-and-identification.md, AZ1 to AZ9; the owner's cards of 15 Dec 2026). A home declares one at a
/// station that works a guard band; inside it, every flight of the living sky that is no enemy's calls on guard as it comes in, a friend flying to the home files a flight plan, and a
/// flight that says nothing is judged by RD35's rule turned round (<see cref="AirZoneRule"/>). Each quadrum the factions that crossed it and are neither ally nor client resent it a little,
/// and the neutral that likes the colony least defies it. Saved with the world.
/// <para>Cost: nothing with no zone declared. With one, one check for each flight of the living sky a home's radar plots, the first time it does (a set of numbers), and an hourly glance at
/// the quadrum. The globe's rings and blips only while the planet is shown.</para>
/// </summary>
public sealed class WorldComponent_PhobosAirZones : WorldComponent
{
    List<int> declared = new();
    List<AirZoneEntry> log = new();
    List<AirZonePlan> plans = new();
    List<int> handled = new();
    Dictionary<int, int> crossings = new();
    /// <summary>The dictionary's working lists while it is saved and loaded; not saved themselves.</summary>
    List<int> crossingKeys = new(), crossingValues = new();
    int defiant = -1, quadrum = -1;
    /// <summary>A cache of <see cref="handled"/>, worked out again after a load.</summary>
    HashSet<int>? handledSet;

    public WorldComponent_PhobosAirZones(World world) : base(world) { }

    static readonly Phobos.Framework.Persistence.KeptWorldPart<WorldComponent_PhobosAirZones> kept = new();

    /// <summary>The loaded world's, kept once found.</summary>
    public static WorldComponent_PhobosAirZones? Current => kept.Get();

    public IReadOnlyList<AirZoneEntry> Log => log;
    public IReadOnlyList<AirZonePlan> Plans => plans;
    public bool AnyDeclared => declared.Count > 0;
    public bool Declared(Map map) => declared.Contains(map.uniqueID);

    /// <summary>The faction defying the zone this quadrum, or null.</summary>
    public Faction? Defiant => defiant < 0 ? null : Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => f.loadID == defiant);

    /// <summary>Goes up whenever anything the window shows changes.</summary>
    public int Version { get; private set; }

    HashSet<int> Handled => handledSet ??= new HashSet<int>(handled);

    internal void SetDeclared(Map map, bool on)
    {
        if (on == Declared(map)) return;
        if (on) declared.Add(map.uniqueID);
        else declared.Remove(map.uniqueID);
        if (on && quadrum < 0) quadrum = AirZones.QuadrumNow;
        Version++;
    }

    internal void Add(AirZoneEntry entry)
    {
        log.Add(entry);
        if (log.Count > AirZones.LogKept) log.RemoveRange(0, log.Count - AirZones.LogKept);
        Version++;
    }

    /// <summary>Whether a flight was met already, without marking it (F10).</summary>
    internal bool IsHandled(int flight) => Handled.Contains(flight);

    /// <summary>The homes with a zone, by map id: read only. Kept clean of homes gone once an hour.</summary>
    internal List<int> DeclaredList => declared;

    internal bool Handle(int flight)
    {
        if (!Handled.Add(flight)) return false;
        handled.Add(flight);
        return true;
    }

    internal void Crossed(Faction faction)
    {
        crossings.TryGetValue(faction.loadID, out int count);
        crossings[faction.loadID] = count + 1;
    }

    /// <summary>A plan filed, or one already filed kept standing until later; true for a new one.</summary>
    internal bool File(Faction faction, Map map, int now, int until)
    {
        if (plans.Find(plan => plan.faction == faction && plan.map == map.uniqueID) is { } kept)
        {
            if (until > kept.until) kept.until = until;
            return false;
        }
        plans.Add(new AirZonePlan { faction = faction, map = map.uniqueID, filed = now, until = until });
        Version++;
        return true;
    }

    /// <summary>Whether a faction has a flight plan standing with a home (EB2: an expected flight is easy cover).</summary>
    public bool PlanDue(Faction faction, Map map) => plans.Exists(plan => plan.faction == faction && plan.map == map.uniqueID && plan.until > Find.TickManager.TicksGame);

    public override void WorldComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % GenDate.TicksPerHour != 0 || declared.Count == 0) return;
        declared.RemoveAll(id => !Find.Maps.Any(map => map.uniqueID == id && map.IsPlayerHome));
        AirZones.LapseWithoutGuard(this);
        plans.RemoveAll(plan => plan.faction == null || plan.until <= now);
        AirZones.FilePlans(this, now);
        if (GameComponent_PhobosSky.Current is { } sky && handled.Count > 0)
        {
            var aloft = new HashSet<int>(sky.Flights.Select(static flight => flight.id));
            handled.RemoveAll(id => !aloft.Contains(id));
            handledSet = null;
        }
        int nowQuadrum = AirZones.QuadrumNow;
        if (quadrum < 0) quadrum = nowQuadrum;
        if (nowQuadrum == quadrum) return;
        quadrum = nowQuadrum;
        AirZones.Turn(crossings, ref defiant);
        crossings.Clear();
        Version++;
    }

    /// <summary>For a test: the season turns now, as at a quadrum's end.</summary>
    internal string TurnNow()
    {
        int crossed = crossings.Count;
        AirZones.Turn(crossings, ref defiant);
        crossings.Clear();
        quadrum = AirZones.QuadrumNow;
        Version++;
        return crossed + " faction(s) had crossed; defying it now: " + (Defiant?.Name ?? "nobody");
    }

    public override void WorldComponentUpdate()
    {
        if (!WorldRendererUtility.WorldSelected || declared.Count == 0) return;
        AirZonePicture.Draw(this, declared);
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref declared!, "PhobosAirZones_Declared", LookMode.Value);
        Scribe_Collections.Look(ref log!, "PhobosAirZones_Log", LookMode.Deep);
        Scribe_Collections.Look(ref plans!, "PhobosAirZones_Plans", LookMode.Deep);
        Scribe_Collections.Look(ref handled!, "PhobosAirZones_Handled", LookMode.Value);
        Scribe_Collections.Look(ref crossings!, "PhobosAirZones_Crossings", LookMode.Value, LookMode.Value, ref crossingKeys!, ref crossingValues!);
        Scribe_Values.Look(ref defiant, "PhobosAirZones_Defiant", -1);
        Scribe_Values.Look(ref quadrum, "PhobosAirZones_Quadrum", -1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        declared ??= new List<int>();
        log ??= new List<AirZoneEntry>();
        plans ??= new List<AirZonePlan>();
        plans.RemoveAll(static plan => plan?.faction == null);
        handled ??= new List<int>();
        crossings ??= new Dictionary<int, int>();
        handledSet = null;
    }
}

/// <summary>What the zones decide (AZ2 to AZ7): who is inside, what a flight did, whether a battery fires, and what each quadrum costs. The world component holds the state.</summary>
public static class AirZones
{
    /// <summary>How many flights the zone's log keeps (authored).</summary>
    public const int LogKept = 80;

    internal static int QuadrumNow => (int)(Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum);

    public static bool Declared(Map map) => WorldComponent_PhobosAirZones.Current?.Declared(map) == true;

    /// <summary>Whether a station can declare a zone: it works a guard band. Null when it can, otherwise why not.</summary>
    public static string? WhyNot(CompRadio station) =>
        station.Bands.Any(static band => band.guardMHz > 0f) ? null : "PhobosAirZone_NoGuard".Translate().Resolve();

    /// <summary>Declares or lifts a home's zone, from its station (AZ1). Only declaring needs a guard band (F5): lifting never does.</summary>
    public static void SetDeclared(CompRadio station, bool on)
    {
        if (WorldComponent_PhobosAirZones.Current is not { } zones || station.parent.Map is not { } map || on && WhyNot(station) != null) return;
        zones.SetDeclared(map, on);
        string text = (on ? "PhobosAirZone_DeclaredMessage" : "PhobosAirZone_LiftedMessage").Translate(map.Parent.LabelCap.Named("HOME")).Resolve();
        Messages.Message(text, station.parent, MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.World, text);
        if (Seen.Wants("radio.air-zone-declared", station.parent, on ? "on" : "off")) Seen.Note("radio.air-zone-declared", station.parent, map.Parent.LabelCap, on ? "on" : "off");
    }

    /// <summary>Whether a home has a station of the colony's that works a guard band, powered or not: what a zone stands on.</summary>
    static bool HasGuardBand(Map map)
    {
        foreach (CompRadio station in CompRadio.StationsOn(map))
            if (station.parent.Faction == Faction.OfPlayer && WhyNot(station) == null) return true;
        return false;
    }

    /// <summary>
    /// Once an hour (F5, fault-read 16 Dec 2026): a zone whose home no longer has any station that works a guard band lapses, with a message. With
    /// nobody able to hear a call on guard, every friend flying in would be judged as one that said nothing, and the batteries would fire on them.
    /// A station only without power keeps its zone: the watch already says it is not kept.
    /// </summary>
    internal static void LapseWithoutGuard(WorldComponent_PhobosAirZones zones)
    {
        foreach (Map map in Find.Maps)
        {
            if (!zones.Declared(map) || HasGuardBand(map)) continue;
            zones.SetDeclared(map, false);
            string text = "PhobosAirZone_LapsedMessage".Translate(map.Parent.LabelCap.Named("HOME")).Resolve();
            Messages.Message(text, map.Parent, MessageTypeDefOf.NegativeEvent, historical: false);
            RadioLog.Add(RadioLogKind.World, text);
            if (Seen.Wants("radio.air-zone-declared", null, "lapsed")) Seen.Note("radio.air-zone-declared", null, map.Parent.LabelCap, "lapsed");
        }
    }

    /// <summary>Whether the colony or a client state of its holds this tile's land (AZ2).</summary>
    static bool HeldByUs(PlanetTile tile)
    {
        if (!Territory.On || !tile.Valid || Territory.HolderAt(tile) is not { } holder) return false;
        return holder.IsPlayer || GameComponent_PhobosClients.Current?.Of(holder) != null;
    }

    /// <summary>How far a tile is from the nearest declared home or client town, in world tiles.</summary>
    static double NearestTiles(PlanetTile tile, List<int> declared)
    {
        double nearest = double.PositiveInfinity;
        foreach (PlanetTile centre in Centres(declared)) nearest = Math.Min(nearest, WorldPlaces.TilesApart(centre, tile));
        return nearest;
    }

    // F10 (fault-read 16 Dec 2026): the zone's centres, the declared homes and the client towns, gathered once a tick, as one radar look weighs
    // every flight it plots against them; until then every flight walked the maps and the world's settlements again.
    static readonly List<PlanetTile> centres = new();
    static int centresTick = -1;
    static int centresCount = -1;

    static List<PlanetTile> Centres(List<int> declared)
    {
        int now = Find.TickManager.TicksGame;
        if (now == centresTick && declared.Count == centresCount) return centres;
        (centresTick, centresCount) = (now, declared.Count);
        centres.Clear();
        foreach (Map map in Find.Maps)
            if (declared.Contains(map.uniqueID)) centres.Add(map.Tile);
        if (GameComponent_PhobosClients.Current is { Clients.Count: > 0 } clients)
            foreach (Settlement town in Find.WorldObjects.Settlements)
                if (clients.Of(town.Faction) != null) centres.Add(town.Tile);
        return centres;
    }

    /// <summary>Whether a tile is inside the zone (AZ2): the radar sees it already, as the caller's contact says.</summary>
    public static bool Inside(PlanetTile tile, List<int> declared) => tile.Valid && AirZoneRule.Inside(HeldByUs(tile), NearestTiles(tile, declared));

    /// <summary>
    /// A home's radar plots a flight of the living sky (from <see cref="RadarTracks"/>' look): the first time it is inside the zone, it calls or says nothing, and the batteries fire if
    /// the rule says so (AZ3, AZ5, AZ6). Once a flight; nothing at all for a home with no zone.
    /// </summary>
    internal static void Saw(Map map, SkyFlight flight, RadarContact contact)
    {
        if (contact.Ais || contact.AgeTicks > 0 || !flight.def.Flown || !flight.Aloft || flight.faction == null || flight.faction.IsPlayer) return;
        // F10 (fault-read 16 Dec 2026): a flight already met is let go before the zone's tests, and the homes' list is the zones' own, not a new one.
        if (WorldComponent_PhobosAirZones.Current is not { } zones || !zones.Declared(map) || zones.IsHandled(flight.id)) return;
        List<int> declared = zones.DeclaredList;
        if (!Inside(contact.Tile, declared) || !zones.Handle(flight.id)) return;
        int now = Find.TickManager.TicksGame;
        bool enemy = flight.faction.HostileTo(Faction.OfPlayer);
        bool defiant = zones.Defiant == flight.faction;
        bool radarNamed = contact.Identity != RadarIdentity.Unknown;
        // Radio 0.484.0 (EB1): an enemy's scout sent to look at the colony calls as another faction's flight. Believed, it reads as a call heard and is let pass; seen through, it is
        // named, and fired on as any named enemy.
        ClaimVerdict claim = enemy && flight.lookAt >= 0 && !radarNamed ? EnemyClaims.Weigh(map, flight.faction, named: false) : ClaimVerdict.None;
        EnemyClaims.Logged(map, claim);
        if (claim.Outcome != ClaimOutcome.NoClaim && Seen.Wants("radio.air-zone-scout-claim", null, claim.Outcome.ToString()))
            Seen.Note("radio.air-zone-scout-claim", null, flight.faction.Name + " as " + claim.Claimed?.Name, claim.Outcome.ToString());
        bool believed = claim.Outcome == ClaimOutcome.Believed, caught = claim.Outcome == ClaimOutcome.SeenThrough;
        ZoneEntry entry = believed ? ZoneEntry.Called : AirZoneRule.Entry(enemy, defiant, flight.def.transponder, radarNamed || caught, GuardWatch.Keeps(map));
        bool armed = flight.def.reason is SkyReason.Patrol or SkyReason.Strike;
        bool closing = Find.Maps.Any(home => declared.Contains(home.uniqueID) && (flight.to == home.Tile || flight.Way.TilesFrom(home.Tile, out _) <= AirZoneRule.CloseTiles));
        Vector3 at = RadarPlaces.Of(contact, map);
        (float bearing, float tiles) = RadarPlaces.From(Find.WorldGrid.GetTileCenter(map.Tile), at);
        var made = new AirZoneEntry
        {
            flight = flight.id, tick = now, map = map.uniqueID, faction = believed ? claim.Claimed!.Name : flight.faction.Name, label = flight.craft, entry = entry, enemy = enemy && !believed,
            bearing = bearing, tiles = tiles, at = at, tile = contact.Tile, claimed = caught ? claim.Claimed!.Name : "", caught = caught,
        };
        if (!enemy) zones.Crossed(flight.faction);
        if (caught) Messages.Message(EnemyClaims.Caught(map, flight.faction, claim), map.Parent, MessageTypeDefOf.ThreatSmall, historical: false);
        if (entry == ZoneEntry.Called && !believed)
        {
            flight.heard = true;
            RadioLog.Add(RadioLogKind.World, "PhobosAirZone_CallHeard".Translate(map.Parent.LabelCap.Named("HOME"), flight.Label(places: true).Named("FLIGHT")).Resolve());
        }
        if (RadioMod.Settings.airZonesFire && AirZoneRule.Fires(enemy && !believed, entry, armed, closing))
            Fire(map, flight, contact, made, enemy, now);
        zones.Add(made);
        // Radio 0.608.0: whoever called in is on the air, and one seen through called in too, under another's name.
        if (entry == ZoneEntry.Called || caught) Traffic.TrafficLedger.CalledZone(flight, map, contact.Tile, claim.Claimed);
        if (Seen.Wants("radio.air-zone-call", null, entry.ToString())) Seen.Note("radio.air-zone-call", null, flight.Label(places: false), entry.ToString());
    }

    static void Fire(Map map, SkyFlight flight, RadarContact contact, AirZoneEntry made, bool enemy, int now)
    {
        if (map.GetComponent<MapComponent_PhobosAirDefence>() is not { AnyBattery: true } defence) return;
        if (defence.FireAtFlight(contact.RangeMetres, contact.HeightMetres, contact.BearingDegrees, now) is not { } chance) return;
        made.fired = true;
        made.hit = Rand.Chance((float)chance);
        if (made.hit) flight.lostShare = (float)Math.Max(0.0001, flight.ShareAt(now));
        NamedArgument home = map.Parent.LabelCap.Named("HOME"), who = flight.Label(places: false).Named("FLIGHT");
        string text = (made.hit ? "PhobosAirZone_ShotDown" : "PhobosAirZone_Missed").Translate(home, who).Resolve();
        if (!enemy)
        {
            flight.faction.TryAffectGoodwillWith(Faction.OfPlayer, -AirZoneRule.ShotAtGoodwill, canSendMessage: false, canSendHostilityLetter: true);
            text += " " + "PhobosAirZone_ShotAtNeutral".Translate(flight.faction.Name.Named("FACTION"), AirZoneRule.ShotAtGoodwill.Named("GOODWILL")).Resolve();
        }
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, map.Parent, enemy ? MessageTypeDefOf.NeutralEvent : MessageTypeDefOf.NegativeEvent, historical: false);
        string how = (enemy ? "enemy" : "neutral") + (made.hit ? " hit" : " missed");
        if (Seen.Wants("radio.air-zone-fired", null, enemy ? "enemy" : "neutral"))
            Seen.Note("radio.air-zone-fired", null, how + ", chance " + chance.ToString("0.00"), enemy ? "enemy" : "neutral");
    }

    /// <summary>
    /// Whether a home's zone takes a friend's flight plan (from the danger of the colony's own batteries, also while a flight is only weighed): with a zone declared, a friend flying
    /// in files one, so the batteries know it with nobody on watch (AZ4). The plans really filed are the dispatches on their way (<see cref="FilePlans"/>).
    /// </summary>
    internal static bool TakesPlans(Map map, Faction faction)
    {
        if (!Declared(map) || faction.IsPlayer || faction.HostileTo(Faction.OfPlayer)) return false;
        if (Seen.Wants("radio.air-zone-plan", null, "weighed")) Seen.Note("radio.air-zone-plan", null, faction.Name + " to " + map.Parent.LabelCap, "weighed");
        return true;
    }

    /// <summary>Each hour, the plans filed by the dispatches on their way to a home with a zone (AZ4): whose, and until a little after they are due.</summary>
    internal static void FilePlans(WorldComponent_PhobosAirZones zones, int now)
    {
        if (Phobos.Framework.Dispatches.GameComponent_PhobosDispatches.Current is not { Orders.Count: > 0 } dispatches) return;
        foreach (Phobos.Framework.Dispatches.DispatchOrder order in dispatches.Orders)
        {
            if (order.fate != Phobos.Framework.Dispatches.DispatchFate.OnItsWay || now >= order.due || order.receiver is not { IsPlayer: true } || order.sender == null
                || order.sender.HostileTo(Faction.OfPlayer)) continue;
            PlanetTile tile = order.target.Tile;
            if (Find.Maps.FirstOrDefault(map => map.Tile == tile && zones.Declared(map)) is not { } home) continue;
            if (zones.File(order.sender, home, now, order.due + GenDate.TicksPerHour) && Seen.Wants("radio.air-zone-plan", null, "filed"))
                Seen.Note("radio.air-zone-plan", null, order.sender.Name + " to " + home.Parent.LabelCap, "filed");
        }
    }

    /// <summary>A quadrum's turn (AZ7): those who crossed resent it, and the neutral that likes the colony least defies it next.</summary>
    internal static void Turn(Dictionary<int, int> crossings, ref int defiant)
    {
        var resented = new List<string>();
        GameComponent_PhobosClients? clientStates = GameComponent_PhobosClients.Current;
        bool Client(Faction faction) => clientStates?.Of(faction) != null;
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
        {
            if (faction.IsPlayer || !crossings.TryGetValue(faction.loadID, out int count)) continue;
            if (!AirZoneRule.Resents(count, faction.PlayerRelationKind == FactionRelationKind.Ally, Client(faction))) continue;
            faction.TryAffectGoodwillWith(Faction.OfPlayer, -AirZoneRule.ResentGoodwill, canSendMessage: false, canSendHostilityLetter: true);
            resented.Add(faction.Name);
        }
        int? pick = AirZoneRule.Defiant(Find.FactionManager.AllFactionsListForReading
            .Where(f => !f.IsPlayer && !f.Hidden && !f.defeated && f.def.humanlikeFaction && f.def.techLevel >= TechLevel.Industrial && !f.HostileTo(Faction.OfPlayer)
                && f.PlayerRelationKind != FactionRelationKind.Ally && !Client(f))
            .Select(static f => new ZoneCandidate(f.loadID, f.PlayerGoodwill)));
        defiant = pick ?? -1;
        Faction? defying = pick is { } id ? Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => f.loadID == id) : null;
        if (resented.Count == 0 && defying == null) return;
        string text = resented.Count > 0
            ? "PhobosAirZone_Resented".Translate(resented.ToCommaList(useAnd: true).Named("FACTIONS"), AirZoneRule.ResentGoodwill.Named("GOODWILL")).Resolve()
            : "";
        if (defying != null) text = (text.Length > 0 ? text + " " : "") + "PhobosAirZone_Defies".Translate(defying.Name.Named("FACTION")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.air-zone-quadrum")) Seen.Note("radio.air-zone-quadrum", null, text, null, new[] { new KeyValuePair<string, double>("resented", resented.Count) });
    }

    /// <summary>A colour for what a flight did (AZ8): green for named or calling, pale for a call nobody took, amber for silent, red for an enemy or one shot at.</summary>
    public static Color ColourOf(AirZoneEntry entry) =>
        entry.fired || entry.enemy ? KitColours.Bad
        : entry.entry switch { ZoneEntry.Called or ZoneEntry.Named => KitColours.Good, ZoneEntry.Silent => KitColours.Caution, _ => KitColours.Quiet };

    /// <summary>What a flight did, in words, for the log and the hover card.</summary>
    public static string Said(AirZoneEntry entry)
    {
        string did = (entry.entry switch
        {
            ZoneEntry.Called => "PhobosAirZone_EntryCalled".Translate(),
            ZoneEntry.Unheard => "PhobosAirZone_EntryUnheard".Translate(),
            ZoneEntry.Silent => "PhobosAirZone_EntrySilent".Translate(),
            _ => "PhobosAirZone_EntryNamed".Translate(),
        }).Resolve();
        if (entry.caught) did += " " + "PhobosAirZone_EntryCaught".Translate(entry.claimed.Named("CLAIMED")).Resolve();
        if (entry.fired) did += " " + (entry.hit ? "PhobosAirZone_EntryHit".Translate() : "PhobosAirZone_EntryMissed".Translate()).Resolve();
        return did;
    }
}

/// <summary>
/// The zones on the world map (AZ8): a ring round each declared home the band wide, and a blip for each flight the zone met in the last few hours, coloured by what it did, with a hover
/// card. Presentation only.
/// <para>Cost: one ring a declared home and a few blips a frame, only while the planet is shown.</para>
/// </summary>
static class AirZonePicture
{
    /// <summary>How long a flight stays on the globe after it came in (authored).</summary>
    const int ShownTicks = GenDate.TicksPerHour * 6;

    static readonly Color RingColour = new(0.45f, 0.8f, 1f, 0.55f);

    internal static void Draw(WorldComponent_PhobosAirZones zones, List<int> declared)
    {
        WorldGrid grid = Find.WorldGrid;
        Material ring = KitGlobe.LineMaterial(RingColour);
        foreach (Map map in Find.Maps)
        {
            if (!declared.Contains(map.uniqueID)) continue;
            Vector3 centre = grid.GetTileCenter(map.Tile);
            float degrees = (float)AirZoneRule.BandTiles * grid.AverageTileSize / centre.magnitude * Mathf.Rad2Deg;
            KitGlobe.Ring(centre, degrees, centre.magnitude, ring, 0.25f);
        }
        int now = Find.TickManager.TicksGame;
        foreach (AirZoneEntry entry in zones.Log)
        {
            if (now - entry.tick > ShownTicks) continue;
            AirZoneEntry kept = entry;
            KitGlobe.Mark(new KitGlobeMark(kept, kept.at, kept.tile)
            {
                Colour = AirZones.ColourOf(kept),
                Size = 14f,
                Label = kept.label.CapitalizeFirst(),
                LabelShow = KitLabelShow.OnHover,
                Hover = () => "PhobosAirZone_Card".Translate(kept.label.CapitalizeFirst().Named("CRAFT"), kept.faction.Named("FACTION"), AirZones.Said(kept).Named("DID"),
                    (Find.TickManager.TicksGame - kept.tick).ToStringTicksToPeriod().Named("AGO")).Resolve(),
            });
        }
    }
}
