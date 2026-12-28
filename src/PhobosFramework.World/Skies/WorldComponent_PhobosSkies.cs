using Phobos.Framework.Knowledge;
using Phobos.Framework.Persistence;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Skies;

/// <summary>A faction's radar station, as it is saved: where, whose, and whether it stands.</summary>
public sealed class SkyStation : IExposable
{
    public int id;
    public PhobosSkySiteDef def = null!;
    public Faction faction = null!;
    public PlanetTile tile;
    /// <summary>Whether the player knows of it; until then nothing of it is on the world map.</summary>
    public bool known;
    /// <summary>When another will stand in its place, once this one is destroyed; -1 while it stands.</summary>
    public int downUntil = -1;
    public WorldObject? place;

    public bool Stands => downUntil < 0;

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "id");
        Scribe_Defs.Look(ref def, "def");
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref tile, "tile");
        Scribe_Values.Look(ref known, "known");
        Scribe_Values.Look(ref downUntil, "downUntil", -1);
        Scribe_References.Look(ref place, "place");
    }
}

/// <summary>
/// The air defences of the other factions (Framework 0.458.0; docs/development/faction-dispatches.md, FD24; the owner's cards of 5 Dec 2026: "Towns and own stations", "You find out"): the stations that
/// stand on their own, and which of all these the player knows of.
/// <para>Cost: nothing with every setting off that uses them. Otherwise one look each game hour, at the known stations and at what the player's caravans are near; the list of sites is made again at
/// most once an hour, and only when a way is looked at. No site does anything between flights (the owner: "a more simplified version of their sim code ... for performance reasons").</para>
/// </summary>
public sealed class WorldComponent_PhobosSkies : WorldComponent
{
    const int LookTicks = GenDate.TicksPerHour;

    /// <summary>How near a caravan or a colony comes to know of a site, in tiles (authored).</summary>
    const float SeenFromTiles = 2f;

    List<SkyStation> stations = new();
    HashSet<int> knownTowns = new();
    HashSet<int> placedFor = new();
    /// <summary>Towns whose missiles are down, until when (Radio Framework 0.453.0: their battery's radar was destroyed on their map): [town ID, tick].</summary>
    Dictionary<int, int> townsDown = new();
    int nextId = 1;

    List<SkySite>? sites;
    int sitesMade, settlementsThen;
    /// <summary>Radars heard as saves before Framework 0.700.0 held them: [faction load ID, thing ID number, tick]. Still read from an older save,
    /// and handed to the knowledge kit once (<see cref="HandOverHeard"/>); empty after.</summary>
    List<SkyHeard> heard = new();

    public WorldComponent_PhobosSkies(World world) : base(world) { }

    static readonly KeptWorldPart<WorldComponent_PhobosSkies> kept = new();

    /// <summary>The loaded world's, kept once found (Framework 0.497.1: it was looked up on every call).</summary>
    public static WorldComponent_PhobosSkies? Current => kept.Get();

    /// <summary>Whether the player has anything on that uses them.</summary>
    public static bool InUse => FrameworkMod.Settings.helpersShotDown || FrameworkMod.Settings.aircraftShotAt && OptionalMods.IsActive(OptionalMods.VehicleFramework);

    public IReadOnlyList<SkyStation> Stations => stations;

    public bool Knows(Settlement town) => knownTowns.Contains(town.ID);

    /// <summary>
    /// A faction heard one of the player's things transmit (a carried radar: slice 11 of the 6 Dec 2026 round, RMV9 in
    /// docs/development/radar-on-the-move.md): for <paramref name="ticks"/> its missile sites are warned of it, as if its own stations saw it.
    /// True when this is news, not a hearing again within the time. Kept by the knowledge kit since Framework 0.700.0, so a reload is no second
    /// chance.
    /// </summary>
    public bool NoteHeard(Faction faction, Thing thing, int ticks)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return false;
        HandOverHeard(kit);
        int now = Find.TickManager.TicksGame;
        // A boat with missiles that sends is a boat with missiles known of, long after the warning ends (Framework 0.970.0, WM2). The colony is told of each hearing.
        KnownArms.Learn(faction, thing, KnowledgeDefOf.PhobosFramework_WayRadarHeard, told: true);
        return kit.Note(Known.Of(faction), Known.Of(thing), KnowledgeDefOf.PhobosFramework_WayRadarHeard, now, now + ticks);
    }

    /// <summary>Whether this faction heard the thing lately, and so its missile sites are warned of it.</summary>
    public bool HeardLately(Faction faction, Thing thing)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return false;
        HandOverHeard(kit);
        return kit.Knows(Known.Of(faction), Known.Of(thing), KnowledgeDefOf.PhobosFramework_WayRadarHeard);
    }

    /// <summary>
    /// Hands what an older save held of radars heard to the knowledge kit, once: each hearing still running, until its own tick. When each was
    /// first heard was not kept, so it counts from the hand-over. Run twice, it moves nothing more, and a hearing the kit already holds keeps its date.
    /// </summary>
    void HandOverHeard(GameComponent_PhobosKnowledge kit)
    {
        if (heard.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        foreach (SkyHeard h in heard)
            if (h.until > now) kit.Note(new Knower(KnowerKind.Faction, h.faction), new Subject(SubjectKind.Thing, h.thing), KnowledgeDefOf.PhobosFramework_WayRadarHeard, now, h.until);
        heard.Clear();
    }

    /// <summary>Every site that stands now.</summary>
    public IReadOnlyList<SkySite> Sites
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (sites != null && now - sitesMade < LookTicks && now >= sitesMade && settlementsThen == Find.WorldObjects.Settlements.Count) return sites;
            PlaceStations();
            sites = new List<SkySite>();
            foreach (Settlement town in Find.WorldObjects.Settlements)
                if (WorldPlaces.OnSurface(town.Tile) && SkyTowns.Of(town) is { } def && TownStands(town)) sites.Add(new SkySite(def, town));
            foreach (SkyStation station in stations)
                if (station.Stands) sites.Add(new SkySite(station));
            sitesMade = now;
            settlementsThen = Find.WorldObjects.Settlements.Count;
            return sites;
        }
    }

    /// <summary>Whether a station of this faction sees the traveller at this share of its way, and so warns their missiles.</summary>
    public bool Warned(Faction faction, SkyWay way, double share)
    {
        foreach (SkyStation station in stations)
        {
            if (!station.Stands || station.faction != faction || station.def.warnsTiles <= 0f) continue;
            double sees = SkyRule.SeesTiles(station.def.warnsTiles, way.Traveller.Metres, way.Traveller.SeenSquareMetres);
            if (way.TilesFrom(station.tile, out double at) > sees) continue;
            // Near the station where it passes the station; near enough to the site, if the two are not a whole reach apart along the way.
            if (System.Math.Abs(at - share) * way.Tiles <= sees) return true;
        }
        return false;
    }

    // ---- Where the stations stand ----

    /// <summary>Each faction that keeps stations puts them up once, when somebody first asks: on the highest ground about its towns.</summary>
    void PlaceStations()
    {
        stations.RemoveAll(static s => s.faction.defeated);
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
        {
            if (faction.IsPlayer || faction.Hidden || faction.defeated || !faction.def.humanlikeFaction || placedFor.Contains(faction.loadID)) continue;
            placedFor.Add(faction.loadID);
            List<Settlement> towns = Find.WorldObjects.Settlements.Where(s => s.Faction == faction && WorldPlaces.OnSurface(s.Tile)).ToList();
            foreach (PhobosSkySiteDef def in DefDatabase<PhobosSkySiteDef>.AllDefsListForReading)
            {
                if (!def.Station || !def.Fits(faction)) continue;
                Rand.PushState(Gen.HashCombineInt(Gen.HashCombineInt(faction.loadID, world.info.Seed), def.shortHash));
                try
                {
                    if (!Rand.Chance(def.factionShare)) continue;
                    int count = System.Math.Min(def.mostForFaction, (towns.Count + def.townsForOne / 2) / def.townsForOne);
                    for (int i = 0; i < count; i++)
                        if (FindPlace(def, towns) is { Valid: true } tile) stations.Add(new SkyStation { id = nextId++, def = def, faction = faction, tile = tile });
                }
                finally
                {
                    Rand.PopState();
                }
            }
        }
    }

    readonly List<PlanetTile> scratch = new();

    PlanetTile FindPlace(PhobosSkySiteDef def, List<Settlement> towns)
    {
        if (!towns.TryRandomElement(out Settlement town)) return PlanetTile.Invalid;
        scratch.Clear();
        TileFinder.TryFindPassableTileWithTraversalDistance(town.Tile, def.fromTown.min, def.fromTown.max, out _, tile =>
        {
            scratch.Add(tile);
            return false;
        });
        // The highest first, and only as many are asked whether they are free as it takes.
        foreach (PlanetTile tile in scratch.OrderByDescending(TileAir.ElevationMetres))
            if (!stations.Any(s => s.tile == tile) && TileFinder.IsValidTileForNewSettlement(tile)) return tile;
        return PlanetTile.Invalid;
    }

    // ---- What the player knows ----

    /// <summary>The player learns of a site: a station comes onto the world map, and a town's missiles into its own text.</summary>
    /// <param name="how">For the test notes: named, near, warned, fired.</param>
    /// <param name="say">Whether a message says so; whoever names it in a talk or a letter has said it already.</param>
    public void Learn(SkySite site, string how, bool say = false)
    {
        if (site.Known) return;
        if (site.Town is { } town) knownTowns.Add(town.ID);
        else
        {
            site.Station!.known = true;
            Show(site.Station);
        }
        if (Seen.Wants("sky.learnt", null, how)) Seen.Note("sky.learnt", null, site.Says, how);
        if (say) Messages.Message("PhobosSky_Learnt".Translate(site.Says.Named("SITE")).Resolve(), site.Object is { } place ? new LookTargets(place) : LookTargets.Invalid, MessageTypeDefOf.NeutralEvent);
    }

    /// <summary>Puts a known station on the world map, where nothing else has come to stand.</summary>
    static void Show(SkyStation station)
    {
        if (!station.Stands || station.place is { Destroyed: false } || Find.WorldObjects.AnyWorldObjectAt(station.tile)) return;
        var site = (WorldObject_PhobosWatchStation)SiteMaker.MakeSite(station.def.sitePart, station.tile, station.faction, ifHostileThenMustRemainHostile: false, worldObjectDef: station.def.worldObject);
        site.stationId = station.id;
        Find.WorldObjects.Add(site);
        station.place = site;
    }

    public SkyStation? StationOf(int id) => stations.Find(s => s.id == id);

    /// <summary>Whether a town's missiles stand: not knocked out on its map, or put up again since.</summary>
    public bool TownStands(Settlement town) => !townsDown.TryGetValue(town.ID, out int until) || Find.TickManager.TicksGame >= until;

    /// <summary>
    /// Its battery's radar was destroyed on its map (Radio Framework 0.453.0, RD14 on the map): its missiles fire at nothing on the world map
    /// until the town puts up another, the same time a station takes. A letter says so.
    /// </summary>
    public void DownTown(Settlement town, PhobosSkySiteDef def)
    {
        if (!TownStands(town)) return;
        int ticks = def.rebuildDays * GenDate.TicksPerDay;
        townsDown[town.ID] = Find.TickManager.TicksGame + ticks;
        sites = null;
        if (Seen.Wants("sky.town-down", null, def.defName)) Seen.Note("sky.town-down", null, town.Label + ", " + def.label, def.defName);
        Find.LetterStack.ReceiveLetter("PhobosSky_TownDownLabel".Translate(), "PhobosSky_TownDown".Translate(town.Faction.Name.Named("FACTION"), town.LabelCap.Named("TOWN"),
            def.label.Named("SITE"), ticks.ToStringTicksToPeriod().Named("TIME")).Resolve(), LetterDefOf.PositiveEvent, town, town.Faction);
    }

    /// <summary>Its radar is destroyed: it warns nobody, until they put up another somewhere else.</summary>
    public void Down(SkyStation station)
    {
        if (!station.Stands) return;
        station.downUntil = Find.TickManager.TicksGame + station.def.rebuildDays * GenDate.TicksPerDay;
        sites = null;
        Seen.Note("sky.station-down", null, station.faction.Name);
        Find.LetterStack.ReceiveLetter("PhobosSky_StationDownLabel".Translate(), "PhobosSky_StationDown".Translate(station.faction.Name.Named("FACTION"), WorldPlaces.DistanceText(station.def.warnsTiles).Named("DISTANCE"),
            (station.def.rebuildDays * GenDate.TicksPerDay).ToStringTicksToPeriod().Named("TIME")).Resolve(), LetterDefOf.PositiveEvent, station.place, station.faction);
    }

    public override void WorldComponentTick()
    {
        if (Find.TickManager.TicksGame % LookTicks != 0 || !InUse) return;
        if (townsDown.Count > 0)
        {
            int now = Find.TickManager.TicksGame;
            townsDown.RemoveAll(down => now >= down.Value);
        }
        foreach (SkyStation station in stations)
        {
            if (!station.Stands && Find.TickManager.TicksGame >= station.downUntil && station.place is not { Destroyed: false }) Rebuild(station);
            if (station.known) Show(station);
        }
        LookAbout();
    }

    void Rebuild(SkyStation station)
    {
        PlanetTile tile = FindPlace(station.def, Find.WorldObjects.Settlements.Where(s => s.Faction == station.faction && WorldPlaces.OnSurface(s.Tile)).ToList());
        if (!tile.Valid) return;
        station.tile = tile;
        station.downUntil = -1;
        station.known = false;
        station.place = null;
        sites = null;
    }

    /// <summary>What the player's caravans and colonies are near enough to see, and what their radars hear.</summary>
    void LookAbout()
    {
        foreach (SkySite site in Sites)
        {
            if (site.Known) continue;
            PlanetTile tile = site.Tile;
            if (Find.WorldObjects.Caravans.Any(c => c.IsPlayerControlled && WorldPlaces.TilesApart(c.Tile, tile) <= SeenFromTiles) || Find.Maps.Any(m => m.IsPlayerHome && WorldPlaces.TilesApart(m.Tile, tile) <= SeenFromTiles))
                Learn(site, "near", say: true);
            else if (SkySight.Hears(site)) Learn(site, "radar", say: true);
        }
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref stations, "PhobosSky_Stations", LookMode.Deep);
        Scribe_Collections.Look(ref knownTowns, "PhobosSky_KnownTowns", LookMode.Value);
        Scribe_Collections.Look(ref placedFor, "PhobosSky_PlacedFor", LookMode.Value);
        Scribe_Collections.Look(ref townsDown, "PhobosSky_TownsDown", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref nextId, "PhobosSky_NextId", 1);
        Scribe_Collections.Look(ref heard, "PhobosSky_Heard", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        stations ??= new List<SkyStation>();
        // A kind whose mod is gone, or a faction that is.
        stations.RemoveAll(static s => s?.def == null || s.faction == null);
        knownTowns ??= new HashSet<int>();
        placedFor ??= new HashSet<int>();
        townsDown ??= new Dictionary<int, int>();
        heard ??= new List<SkyHeard>();
        heard.RemoveAll(static h => h == null);
    }
}

/// <summary>A faction heard one of the player's things transmit, until a tick, as saves before Framework 0.700.0 held it. Kept by name so an older
/// save loads; the knowledge kit holds these since. Plain numbers, so a thing or faction gone leaves nothing to resolve.</summary>
public sealed class SkyHeard : IExposable
{
    public int faction;
    public int thing;
    public int until;

    public void ExposeData()
    {
        Scribe_Values.Look(ref faction, "faction");
        Scribe_Values.Look(ref thing, "thing");
        Scribe_Values.Look(ref until, "until");
    }
}
