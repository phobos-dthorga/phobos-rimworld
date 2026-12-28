using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.Places;

/// <summary>
/// Rest in place (Framework 0.726.0; PS2 to PS6 and PS13 in docs/development/places-that-sleep.md, after Custom Base Framework's way of resting
/// its levels): a map with nothing under way is kept loaded, but its things are taken off the game's three tick lists and its map ticks are
/// skipped (<see cref="PlaceRestPatches"/>), so it costs almost nothing. Waking puts every thing back where the game keeps it. Whether a place may
/// rest is <see cref="PlaceRestRule"/>'s; this is the game's side: the facts, the lists, and the record kept in
/// <see cref="GameComponent_PhobosPlaces"/>.
/// <para>While a place rests everything on it stands as it was. <b>On waking the hours are settled up</b> (Framework 0.728.0, PS7 to PS9):
/// <see cref="Settling.SettleUp.Place"/> makes up what the time did to its people, animals, plants and food, by the lines
/// <see cref="SettleLinesNow"/> gives; machines and every mod's map components carry on from where they stood.</para>
/// <para>Cost: nothing while no place rests (every patch is out). Resting and waking each walk the three tick lists once.</para>
/// </summary>
/// <summary>
/// The counts a place waits for before it may rest and a room before it may close (Framework 0.726.0; here since 0.954.0, slice fh-s2.2,
/// when rooms that close moved to the vehicle part): fires, hostiles who can still fight, mental breaks, operations and births. One count,
/// so both wait for the same things.
/// </summary>
public static class CloseCounts
{
    static HediffDef? labour, pushing;
    static bool birthsLooked;

    /// <summary>Whether this person is in labour, which holds a room open and a place awake.</summary>
    public static bool GivingBirth(Pawn pawn)
    {
        if (!ModsConfig.BiotechActive || pawn.health?.hediffSet == null) return false;
        if (!birthsLooked)
        {
            labour = DefDatabase<HediffDef>.GetNamedSilentFail("PregnancyLabor");
            pushing = DefDatabase<HediffDef>.GetNamedSilentFail("PregnancyLaborPushing");
            birthsLooked = true;
        }
        return (labour != null && pawn.health.hediffSet.HasHediff(labour)) || (pushing != null && pawn.health.hediffSet.HasHediff(pushing));
    }

    /// <summary>The counts on a map now, but for things that may not be lifted (none here: a room adds them itself).</summary>
    public static CloseFacts Of(Map map)
    {
        int hostiles = 0, breaks = 0, operations = 0, births = 0;
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
        {
            if (pawn.HostileTo(Faction.OfPlayer) && !pawn.Downed && !pawn.Dead) hostiles++;
            if (pawn.InMentalState) breaks++;
            if (pawn.CurJobDef == JobDefOf.DoBill && pawn.CurJob?.targetA.Thing is Pawn) operations++;
            if (GivingBirth(pawn)) births++;
        }
        return new CloseFacts(map.listerThings.ThingsOfDef(ThingDefOf.Fire).Count, hostiles, breaks, operations, births, Unliftable: 0);
    }
}

public static class PlaceRest
{
    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Places");

    /// <summary>The things one resting map had on each tick list, held to put back. Worked out again after a load; never saved.</summary>
    sealed class Held
    {
        public readonly List<Thing> things = new();
    }

    /// <summary>The maps resting now, and what each holds. A cache of the running game: the saved record is the game component's.</summary>
    static readonly Dictionary<Map, Held> resting = new();

    static readonly AccessTools.FieldRef<TickManager, TickList> NormalList = AccessTools.FieldRefAccess<TickManager, TickList>("tickListNormal");
    static readonly AccessTools.FieldRef<TickManager, TickList> RareList = AccessTools.FieldRefAccess<TickManager, TickList>("tickListRare");
    static readonly AccessTools.FieldRef<TickManager, TickList> LongList = AccessTools.FieldRefAccess<TickManager, TickList>("tickListLong");
    static readonly AccessTools.FieldRef<TickList, List<List<Thing>>> Buckets = AccessTools.FieldRefAccess<TickList, List<List<Thing>>>("thingLists");
    static readonly AccessTools.FieldRef<TickList, List<Thing>> ToRegister = AccessTools.FieldRefAccess<TickList, List<Thing>>("thingsToRegister");
    static readonly AccessTools.FieldRef<TickList, List<Thing>> ToDeregister = AccessTools.FieldRefAccess<TickList, List<Thing>>("thingsToDeregister");

    /// <summary>How many maps rest now. The patches stay out while it is nought.</summary>
    public static int Count => resting.Count;

    /// <summary>Goes up each time a map rests, wakes or is forgotten: lets a cache of awake maps know it is stale. Never saved.</summary>
    public static int Version { get; private set; }

    /// <summary>Maps woken whose hours wait to be settled at the next frame (fault-read B5), with the ticks their rest began and ended.</summary>
    static readonly List<(Map map, int since, int woke)> toSettle = new();

    /// <summary>Whether this map is resting now.</summary>
    public static bool IsResting(Map? map) => map != null && resting.Count > 0 && resting.ContainsKey(map);

    /// <summary>How many things a resting map holds off the tick lists, or nought.</summary>
    public static int HeldCount(Map map) => resting.TryGetValue(map, out Held? held) ? held.things.Count : 0;

    // ---- When a place may rest (PS3, PS13) ----

    /// <summary>The facts <see cref="PlaceRestRule.Wait"/> asks for, read from the map now.</summary>
    public static PlaceFacts Facts(Map map)
    {
        CloseFacts shared = CloseCounts.Of(map);
        int drafted = 0, players = 0;
        foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
        {
            players++;
            if (pawn.Drafted) drafted++;
        }
        // The player's prisoners count as the player's people there: they too would stand frozen (agent's choice, for the owner to revise).
        players += map.mapPawns.PrisonersOfColonySpawnedCount;
        bool forming = false;
        int sharedJobs = 0;
        foreach (Lord lord in map.lordManager.lords)
        {
            if (lord.faction != Faction.OfPlayer) continue;
            if (lord.LordJob is LordJob_FormAndSendCaravan) forming = true;
            else sharedJobs++;
        }
        return new PlaceFacts(
            Resting: IsResting(map), OtherModsMap: OtherModsRest.Owns(map), InView: InView(map),
            Fires: shared.Fires, Hostiles: shared.Hostiles, InMentalBreak: shared.InMentalBreak, Operations: shared.Operations, Births: shared.Births,
            Drafted: drafted, CaravanForming: forming, SharedJobs: sharedJobs, OnTheirWay: OnTheirWay(map), PlayersPeople: players);
    }

    /// <summary>Whether the player is looking at this map now: it is the current map and the world is not drawn over it.</summary>
    public static bool InView(Map map) => map == Find.CurrentMap && !WorldRendererUtility.WorldRendered;

    /// <summary>
    /// Caravans of the player's walking or driving to the map's tile, transport pods or shuttles flying to it, and Vehicle Framework's aircraft
    /// whose flight ends there (fault-read B13).
    /// </summary>
    static int OnTheirWay(Map map)
    {
        int coming = 0;
        foreach (TravellingTransporters flying in Find.WorldObjects.TravellingTransporters)
            if (flying.destinationTile == map.Tile) coming++;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            if (caravan.IsPlayerControlled && (caravan.pather is { Moving: true } pather && pather.Destination == map.Tile || DrivingTo(caravan, map.Tile)))
                coming++;
        return coming + AircraftComing(map.Tile);
    }

    // ---- Vehicle Framework's caravans and aircraft, read by name: no reference to its assembly ----

    static bool vehiclesLooked;
    static Type? aircraftType;
    static FieldInfo? flightPathField, vehiclePatherField;
    static PropertyInfo? pathProperty, nodeTileProperty, patherMoving, patherDestination;

    /// <summary>
    /// Whether one of Vehicle Framework's vehicle caravans is driving to this tile: it moves by a path follower of its own, not the game's [C:
    /// <c>Vehicles.World.VehicleCaravan.vehiclePather</c>, a <c>VehicleCaravan_PathFollower</c> with <c>Moving</c> and <c>Destination</c>; read
    /// 16 Dec 2026].
    /// </summary>
    static bool DrivingTo(Caravan caravan, PlanetTile tile)
    {
        if (!vehiclesLooked) LookForVehicles();
        if (vehiclePatherField == null || patherMoving == null || patherDestination == null || !vehiclePatherField.DeclaringType!.IsInstanceOfType(caravan))
            return false;
        object? pather = vehiclePatherField.GetValue(caravan);
        return pather != null && patherMoving.GetValue(pather) is true && patherDestination.GetValue(pather) is PlanetTile to && to == tile;
    }

    /// <summary>
    /// How many of Vehicle Framework's aircraft in flight, anyone's, end their flight path at this tile [C: its
    /// <c>Vehicles.World.AerialVehicleInFlight.flightPath</c>, a <c>FlightPath</c> whose <c>Path</c> is a list of <c>FlightNode</c>s, each with
    /// its <c>Tile</c>; read 16 Dec 2026]. Nought without Vehicle Framework, or if a later build renamed any of these (said once in the log).
    /// </summary>
    static int AircraftComing(PlanetTile tile)
    {
        if (!vehiclesLooked) LookForVehicles();
        if (aircraftType == null || flightPathField == null || pathProperty == null || nodeTileProperty == null) return 0;
        int coming = 0;
        List<WorldObject> objects = Find.WorldObjects.AllWorldObjects;
        for (int i = 0; i < objects.Count; i++)
        {
            WorldObject flight = objects[i];
            if (!aircraftType.IsInstanceOfType(flight)) continue;
            if (flightPathField.GetValue(flight) is not { } path || pathProperty.GetValue(path) is not IList { Count: > 0 } nodes) continue;
            if (nodes[nodes.Count - 1] is { } last && nodeTileProperty.GetValue(last) is PlanetTile end && end == tile) coming++;
        }
        return coming;
    }

    static void LookForVehicles()
    {
        vehiclesLooked = true;
        if (OptionalMods.TypeNamed("Vehicles.World.VehicleCaravan") is { } caravanType)
        {
            vehiclePatherField = AccessTools.Field(caravanType, "vehiclePather");
            patherMoving = vehiclePatherField == null ? null : AccessTools.Property(vehiclePatherField.FieldType, "Moving");
            patherDestination = vehiclePatherField == null ? null : AccessTools.Property(vehiclePatherField.FieldType, "Destination");
            if (patherMoving?.PropertyType != typeof(bool) || patherDestination?.PropertyType != typeof(PlanetTile))
            {
                vehiclePatherField = null;
                Logger.Warn("Vehicle Framework's vehicle caravans have changed; one driving to a place no longer keeps it awake.");
            }
        }
        aircraftType = OptionalMods.TypeNamed("Vehicles.World.AerialVehicleInFlight");
        if (aircraftType == null) return;
        flightPathField = AccessTools.Field(aircraftType, "flightPath");
        pathProperty = flightPathField == null ? null : AccessTools.Property(flightPathField.FieldType, "Path");
        Type? nodeType = pathProperty?.PropertyType is { IsGenericType: true } list ? list.GetGenericArguments()[0] : null;
        nodeTileProperty = nodeType == null ? null : AccessTools.Property(nodeType, "Tile");
        if (nodeTileProperty?.PropertyType != typeof(PlanetTile)) nodeTileProperty = null;
        if (flightPathField == null || pathProperty == null || nodeTileProperty == null)
            Logger.Warn("Vehicle Framework's aircraft in flight have changed; an aircraft on its way no longer keeps a place awake.");
    }

    // ---- Pocket maps (fault-read B15) ----

    /// <summary>Hosts that let their pocket maps rest by themselves: each says yes for its own maps.</summary>
    static readonly List<Func<Map, bool>> pocketHosts = new();

    /// <summary>
    /// A pocket map's host lets its maps rest by themselves after a day unvisited (fault-read B15), for a host whose kinds a Def cannot name.
    /// Without one, and off the listed kinds (<see cref="PhobosPocketRestDef"/>), a pocket map rests only by the player's order: its host (a
    /// vehicle carrying its cabin, another mod's dimension) may carry on outside it [A].
    /// </summary>
    public static void LetPocketMapsRest(Func<Map, bool> host) => pocketHosts.Add(host);

    /// <summary>
    /// Whether this map may rest by itself: every map on the world may; a pocket map only when its kind is on the list of kinds read and
    /// confirmed (<see cref="PhobosPocketRestDef"/>, the owner's answer to card places-pocket-rest) or its host says so.
    /// </summary>
    public static bool MayRestByItself(Map map)
    {
        if (!map.IsPocketMap) return true;
        if (map.generatorDef != null && ListedKinds.Contains(map.generatorDef)) return true;
        foreach (Func<Map, bool> host in pocketHosts)
            if (host(map)) return true;
        return false;
    }

    static HashSet<MapGeneratorDef>? listedKinds;

    /// <summary>The listed kinds of pocket map, looked up once: Defs do not change once the game has loaded.</summary>
    static HashSet<MapGeneratorDef> ListedKinds => listedKinds ??= LookUpListedKinds();

    static HashSet<MapGeneratorDef> LookUpListedKinds()
    {
        var kinds = new HashSet<MapGeneratorDef>();
        foreach (PhobosPocketRestDef list in DefDatabase<PhobosPocketRestDef>.AllDefsListForReading)
            foreach (PocketRestKind kind in list.maps)
            {
                if (kind.mod.Length > 0 && !OptionalMods.IsActive(kind.mod)) continue;
                if (DefDatabase<MapGeneratorDef>.GetNamedSilentFail(kind.generator) is { } generator)
                    kinds.Add(generator);
                else
                    // Its mod is active but the kind is gone: an update renamed it, so what was read may no longer hold. Its maps rest by none.
                    Logger.Warn($"{list.defName} lets the pocket map kind {kind.generator} rest by itself, but {kind.mod} has no such kind now; "
                        + "those pocket maps rest only by order.");
            }
        return kinds;
    }

    /// <summary>Why this map may not rest now, in the player's words, or null. <paramref name="byOrder"/>: the player asked.</summary>
    public static string? Refusal(Map map, bool byOrder)
    {
        int unvisited = GameComponent_PhobosPlaces.Current?.TicksUnvisited(map) ?? 0;
        return Words(PlaceRestRule.Wait(Facts(map), byOrder, unvisited));
    }

    /// <summary>The player's words for a reason to wait, or null for none.</summary>
    public static string? Words(RestWait wait) => wait switch
    {
        RestWait.None => null,
        RestWait.AlreadyResting => "PhobosPlaces_WaitAlreadyResting".Translate().Resolve(),
        RestWait.OtherModsMap => "PhobosPlaces_WaitOtherModsMap".Translate().Resolve(),
        RestWait.InView => "PhobosPlaces_WaitInView".Translate().Resolve(),
        RestWait.Fire => "PhobosPlaces_WaitFire".Translate().Resolve(),
        RestWait.Fight => "PhobosPlaces_WaitFight".Translate().Resolve(),
        RestWait.MentalBreak => "PhobosPlaces_WaitMentalBreak".Translate().Resolve(),
        RestWait.Operation => "PhobosPlaces_WaitOperation".Translate().Resolve(),
        RestWait.Birth => "PhobosPlaces_WaitBirth".Translate().Resolve(),
        RestWait.Drafted => "PhobosPlaces_WaitDrafted".Translate().Resolve(),
        RestWait.CaravanForming => "PhobosPlaces_WaitCaravanForming".Translate().Resolve(),
        RestWait.SharedJob => "PhobosPlaces_WaitSharedJob".Translate().Resolve(),
        RestWait.OnTheirWay => "PhobosPlaces_WaitOnTheirWay".Translate().Resolve(),
        RestWait.PeopleThere => "PhobosPlaces_WaitPeopleThere".Translate().Resolve(),
        RestWait.RecentlyVisited => "PhobosPlaces_WaitRecentlyVisited".Translate().Resolve(),
        _ => wait.ToString(),
    };

    // ---- Resting and waking (PS2, PS4) ----

    /// <summary>
    /// Rests the map if it may (<see cref="Refusal"/>), records it and says so; <paramref name="why"/> says why not. <paramref name="how"/>:
    /// by the player's order, or by itself after a day unvisited.
    /// </summary>
    public static bool TryRest(Map map, RestHow how, out string? why)
    {
        why = Refusal(map, how == RestHow.ByOrder);
        if (why != null) return false;
        int held = Rest(map);
        GameComponent_PhobosPlaces.Current?.Rested(map, how);
        string place = PlaceName(map);
        Messages.Message(how == RestHow.ByOrder
                ? "PhobosPlaces_RestedByOrder".Translate(place.Named("PLACE"))
                : "PhobosPlaces_RestedByItself".Translate(place.Named("PLACE")),
            map.Parent, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Logger.DebugEnabled) Logger.Debug($"{place} rests ({how}): {held} things off the tick lists");
        if (Seen.Wants("places.rested", null, how.ToString()))
            Seen.Note("places.rested", null, place + ": " + held + " things", how.ToString(), new[] { new KeyValuePair<string, double>("held", held) });
        return true;
    }

    /// <summary>
    /// Takes the map's things off the three tick lists and holds them, with no questions asked: for an order that has been checked, a load
    /// (PS15) and the debug action. The number held.
    /// </summary>
    internal static int Rest(Map map)
    {
        if (resting.ContainsKey(map)) return resting[map].things.Count;
        var held = new Held();
        TickManager manager = Find.TickManager;
        TakeOff(NormalList(manager), map, held.things);
        TakeOff(RareList(manager), map, held.things);
        TakeOff(LongList(manager), map, held.things);
        resting[map] = held;
        Version++;
        PlaceRestPatches.Apply();
        return held.things.Count;
    }

    /// <summary>
    /// Off one tick list goes every thing of this map: from its buckets and from the things waiting to join it. A thing waiting to leave it is
    /// taken off and not held, so waking never puts back what the game had let go.
    /// </summary>
    static void TakeOff(TickList list, Map map, List<Thing> into)
    {
        List<Thing> leaving = ToDeregister(list);
        HashSet<Thing>? gone = leaving.Count > 0 ? new HashSet<Thing>(leaving) : null;
        foreach (List<Thing> bucket in Buckets(list))
            bucket.RemoveAll(thing =>
            {
                if (thing.Map != map) return false;
                if (!thing.Destroyed && gone?.Contains(thing) != true) into.Add(thing);
                return true;
            });
        ToRegister(list).RemoveAll(thing =>
        {
            if (thing.Map != map) return false;
            if (!thing.Destroyed && gone?.Contains(thing) != true) into.Add(thing);
            return true;
        });
    }

    /// <summary>What a place settles on waking now: every line, less the living ones when the player holds people still (the setting).</summary>
    public static SettleLines SettleLinesNow => SettleUpRule.ForPlace(FrameworkMod.Settings.placesPeopleLiveBySums);

    /// <summary>
    /// Wakes a resting map: every thing it held goes back on its tick list, the hours it rested are settled up, the record is closed, and the
    /// player is told why.
    /// </summary>
    public static void Wake(Map map, WakeCause cause)
    {
        if (!resting.TryGetValue(map, out Held? held)) return;
        int since = GameComponent_PhobosPlaces.Current?.Of(map)?.since ?? -1;
        // Forgotten first, so the things put back do not wake it again through the tick lists' watch.
        resting.Remove(map);
        Version++;
        TickManager manager = Find.TickManager;
        int back = 0;
        foreach (Thing thing in held.things)
        {
            if (thing.Destroyed || !thing.Spawned || thing.Map != map) continue;
            manager.RegisterAllTickabilityFor(thing);
            back++;
        }
        GameComponent_PhobosPlaces.Current?.Woke(map);
        PlaceRestPatches.Apply();
        // Settled at the next frame, not here (fault-read B5): a wake can come from inside the game's own work, a thing half spawned on a
        // tick list or an incident about to start, and settling destroys food and sends letters.
        if (since >= 0) toSettle.Add((map, since, Find.TickManager.TicksGame));
        if (Logger.DebugEnabled) Logger.Debug($"{PlaceName(map)} wakes ({cause}): {back} of {held.things.Count} things back on the tick lists");
        if (Seen.Wants("places.woke", null, cause.ToString()))
            Seen.Note("places.woke", null, PlaceName(map) + ": " + back + " things back", cause.ToString(), new[] { new KeyValuePair<string, double>("back", back) });
        string? text = cause switch
        {
            WakeCause.Order => "PhobosPlaces_WokeByOrder".Translate(PlaceName(map).Named("PLACE")),
            WakeCause.Incident => "PhobosPlaces_WokeIncident".Translate(PlaceName(map).Named("PLACE")),
            WakeCause.ThingArrived => "PhobosPlaces_WokeArrival".Translate(PlaceName(map).Named("PLACE")),
            _ => null,   // looking at it says it all; standing down is logged
        };
        if (text != null) Messages.Message(text, map.Parent, MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Once a frame: settles the places woken since the last (fault-read B5). Nothing to do but a count while none woke.</summary>
    internal static void SettleWoken()
    {
        if (toSettle.Count == 0) return;
        var woken = new List<(Map map, int since, int woke)>(toSettle);
        toSettle.Clear();
        foreach ((Map map, int since, int woke) in woken)
            if (Find.Maps.Contains(map)) Settle(map, since, woke);
    }

    /// <summary>
    /// Settles up the hours a place rested (PS7 to PS9), once its things are back on their lists; a letter names anyone who went hungry. A
    /// fault here is logged and leaves the place awake as it stood: settling up never keeps a place from waking.
    /// </summary>
    static void Settle(Map map, int since, int now)
    {
        if (since < 0 || now <= since) return;
        Settling.SettleReport report;
        try
        {
            report = Settling.SettleUp.Place(map, since, now, SettleLinesNow);
        }
        catch (Exception e)
        {
            Logger.Error($"{PlaceName(map)}: settling up its {SettleUpRule.Hours(since, now):0.#} hours failed and was left part done: {e}");
            return;
        }
        if (report.Nothing) return;
        if (Logger.DebugEnabled) Logger.Debug($"{PlaceName(map)} settled up: {Settling.SettleUp.Describe(report)}");
        string place = PlaceName(map);
        if (Seen.Wants("places.settled", null, report.people > 0 ? "lived" : "empty"))
            Seen.Note("places.settled", null, place + ": " + Settling.SettleUp.Describe(report), report.people > 0 ? "lived" : "empty", new[]
            {
                new KeyValuePair<string, double>("hours", report.hours), new KeyValuePair<string, double>("eaten", report.eaten),
                new KeyValuePair<string, double>("healed", report.healed), new KeyValuePair<string, double>("grown", report.plantsGrown),
                new KeyValuePair<string, double>("filled", report.gatherables), new KeyValuePair<string, double>("spoiled", report.spoiled),
            });
        if (report.plantsGathered + report.animalsHunted > 0)
        {
            if (Seen.Wants("places.foraged"))
                Seen.Note("places.foraged", null, place + ": " + report.plantsGathered + " plants, " + report.animalsHunted + " animals",
                    values: new[] { new KeyValuePair<string, double>("foraged", report.foraged), new KeyValuePair<string, double>("hunted", report.hunted) });
            Messages.Message("PhobosPlaces_Foraged".Translate(place.Named("PLACE"), report.plantsGathered.Named("PLANTS"), report.animalsHunted.Named("ANIMALS")),
                new LookTargets(map.Parent), MessageTypeDefOf.NeutralEvent, historical: false);
        }
        if (report.nets > 0 && Seen.Wants("places.power-settled", null, report.netsFailed > 0 ? "failed" : "held"))
            Seen.Note("places.power-settled", null, place + ": " + report.nets + " nets", report.netsFailed > 0 ? "failed" : "held", new[]
            {
                new KeyValuePair<string, double>("nets", report.nets), new KeyValuePair<string, double>("fuelBurnt", report.fuelBurnt),
                new KeyValuePair<string, double>("roomsDrifted", report.roomsDrifted),
            });
        if (report.netsFailed > 0)
            Messages.Message("PhobosPlaces_PowerRanOut".Translate(place.Named("PLACE"), report.netsFailed.Named("NETS"), report.roomsDrifted.Named("ROOMS")),
                new LookTargets(map.Parent), MessageTypeDefOf.NegativeEvent, historical: true);
        if (report.hungry.Count == 0) return;
        if (Seen.Wants("places.went-hungry"))
            Seen.Note("places.went-hungry", null, place + ": " + report.hungry.Count + " hungry",
                values: new[] { new KeyValuePair<string, double>("hungry", report.hungry.Count) });
        string names = string.Join(", ", report.hungry.Select(static pawn => pawn.LabelShort));
        Find.LetterStack.ReceiveLetter("PhobosPlaces_HungryLabel".Translate(place.Named("PLACE")),
            "PhobosPlaces_HungryText".Translate(place.Named("PLACE"), names.Named("NAMES"), report.hungry.Count.Named("COUNT")),
            LetterDefOf.NegativeEvent, new LookTargets(report.hungry));
    }

    /// <summary>Forgets maps the game has removed, and anything held on them (their things went with them).</summary>
    internal static void ForgetGoneMaps()
    {
        if (resting.Count == 0) return;
        List<Map> maps = Find.Maps;
        List<Map>? gone = null;
        foreach (Map map in resting.Keys)
            if (!maps.Contains(map)) (gone ??= new List<Map>()).Add(map);
        if (gone == null) return;
        foreach (Map map in gone) resting.Remove(map);
        Version++;
        PlaceRestPatches.Apply();
    }

    /// <summary>A new game, a load or the game's end: nothing rests until the game component rests its places again.</summary>
    internal static void Clear()
    {
        resting.Clear();
        toSettle.Clear();
        Version++;
        PlaceRestPatches.Apply();
    }

    /// <summary>The name players know the place by.</summary>
    public static string PlaceName(Map map) => map.Parent?.LabelCap ?? map.ToString();

    /// <summary>How many of the map's things are on the three tick lists now, waiting to join included: for the debug action's check.</summary>
    internal static int OnTickLists(Map map)
    {
        TickManager manager = Find.TickManager;
        int count = 0;
        foreach (TickList list in new[] { NormalList(manager), RareList(manager), LongList(manager) })
        {
            foreach (List<Thing> bucket in Buckets(list))
                foreach (Thing thing in bucket)
                    if (thing.Map == map) count++;
            foreach (Thing thing in ToRegister(list))
                if (thing.Map == map) count++;
        }
        return count;
    }

    /// <summary>Rests the map in view and wakes it at once, timing each and checking every thing came back (M3). For the debug action.</summary>
    internal static string TimedRoundTrip(Map map)
    {
        int before = OnTickLists(map);
        var clock = Stopwatch.StartNew();
        int held = Rest(map);
        double restMs = clock.Elapsed.TotalMilliseconds;
        int whileResting = OnTickLists(map);
        clock.Restart();
        Wake(map, WakeCause.StoodDown);
        double wakeMs = clock.Elapsed.TotalMilliseconds;
        int after = OnTickLists(map);
        return $"{PlaceName(map)}: {before} things on the tick lists; rested in {restMs:0.0} ms holding {held} ({whileResting} left on the lists); "
            + $"woke in {wakeMs:0.0} ms with {after} back" + (after == before ? ", every one." : $": {before - after} missing.");
    }
}
