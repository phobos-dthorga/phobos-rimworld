using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Phobos.Framework.Defs;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>The starting figures of territory (Framework 0.695.0; docs/development/territories.md). One Def; the first loaded wins.</summary>
public class PhobosTerritoryRulesDef : PhobosRulesDef
{
    public TerritoryFigures figures = new();
}

/// <summary>
/// Territory, for every mod (Framework 0.695.0; docs/development/territories.md, TE12): whose land each world tile is, worked out from the towns that
/// exist and who holds them. Read by anyone; decided by no one but the towns' holders (TE6). Nothing is saved (TE10).
/// <para>Who holds land (TE1): every town of a faction that is shown, not defeated and has people (pirates too, who hold land but never treat), the
/// colony's homes, and its outposts (Vanilla Outposts Expanded's, ours among them). How far (TE3): by the town's size and its people now, through
/// <see cref="TerritoryRule.Reach"/>.</para>
/// <para>Cost: see <see cref="GameComponent_PhobosTerritory"/>. Every question here is an array read.</para>
/// </summary>
public static class Territory
{
    /// <summary>The figures, from <see cref="PhobosTerritoryRulesDef"/>.</summary>
    public static TerritoryFigures F => PhobosRulesDef.Current<PhobosTerritoryRulesDef>().figures;

    /// <summary>
    /// A town's people now, from a part that counts them (D'thorga Signals and Society's living economy), or null for the people the town was founded
    /// with (<see cref="TownKinds"/>), so the Framework works alone.
    /// </summary>
    public static Func<Settlement, int?>? PeopleNow { get; set; }

    /// <summary>
    /// A town's size for its reach where a part knows better than its kind (Signals and Society: a client state's town by its tier, TE3), as
    /// <see cref="TownSize"/>; null to go by the town's kind.
    /// </summary>
    public static Func<Settlement, TownSize?>? SizeOf { get; set; }

    /// <summary>
    /// A faction's land grew (true) or shrank (false) by a tenth or more in one working-out (TE13), with the town that did it where one changed hands,
    /// was founded or was lost. Raised on the main thread, once each working-out; never for the first working-out after a load.
    /// </summary>
    public static event Action<Faction, bool, WorldObject?>? Changed;

    /// <summary>
    /// How many steps of nobody's land two towns' land may face each other across (TE17, Framework 0.718.0), from a part that reads it (D'thorga
    /// Signals and Society's wars: its <c>frontWildSteps</c>), or null where nothing reads it, so no facing is worked out.
    /// </summary>
    public static Func<int>? FacingSteps { get; set; }

    /// <summary>
    /// Whose land is whose was worked out again (Framework 0.875.0): raised on the main thread every time, the first after a load among them, once every
    /// question here answers by it. For whatever stands on the land and goes by whose it is.
    /// </summary>
    public static event Action? WorkedOut;

    internal static void TellWorkedOut()
    {
        try
        {
            WorkedOut?.Invoke();
        }
        catch (Exception e)
        {
            // A listener's fault must not leave the land half told: what comes after it still runs.
            FrameworkMod.Logger.ErrorOnce("Territory: something that goes by whose land is whose failed: " + e);
        }
    }

    internal static void Tell(Faction faction, bool grew, WorldObject? town) => Changed?.Invoke(faction, grew, town);

    const string RimPactsComponent = "RimPacts.WorldComponent_RimPacts";
    static bool? rimPacts;

    /// <summary>
    /// TE15: with RimPacts active, ours stands down, as our world war does: RimPacts draws its own territory. Once the move off RimPacts has carried its
    /// wars into ours, ours runs even while RimPacts is still loaded.
    /// </summary>
    public static bool StandsDown => (rimPacts ??= OptionalMods.TypeNamed(RimPactsComponent) != null) && GameComponent_PhobosWars.Current?.CarriedFromRimPacts != true;

    /// <summary>Whether territory is worked out at all: the setting "Factions hold land", and RimPacts not keeping its own.</summary>
    public static bool On => FrameworkMod.Settings.factionsHoldLand && !StandsDown;

    static GameComponent_PhobosTerritory? Store => On ? GameComponent_PhobosTerritory.Current : null;

    static TerritoryMap? Map => Store?.Map;

    /// <summary>A number that changes every time the land is worked out again or cleared: a picture redraws when it changes.</summary>
    public static int Version => GameComponent_PhobosTerritory.Current?.Version ?? 0;

    /// <summary>The game tick of the last working-out, or -1 before the first.</summary>
    public static int WorkedOutAt => Store?.WorkedAt ?? -1;

    /// <summary>How many tiles of land and coastal water are held, and by how many holders.</summary>
    public static (int Tiles, int Holders) Held => Map is { } map ? (map.Held, map.Area.Count) : (0, 0);

    static int Node(PlanetTile tile) => tile.Valid && tile.Layer == Find.WorldGrid?.Surface ? tile.tileId : -1;

    /// <summary>The faction holding a tile now, or null for nobody's land.</summary>
    public static Faction? HolderAt(PlanetTile tile) => Map?.SeedAt(Node(tile)) is { } seed ? Store!.FactionOf(seed.Holder) : null;

    /// <summary>The load ID of the faction holding a tile now, or <see cref="TerritoryMap.Nobody"/>: one array read, for a cost paid each step.</summary>
    public static int HolderIdAt(PlanetTile tile) => Map is { } map ? map.HolderAt(Node(tile)) : TerritoryMap.Nobody;

    /// <summary>The faction of a holder's load ID, as the last working-out knew it, or null.</summary>
    public static Faction? FactionOfHolder(int holder) => holder >= 0 ? Store?.FactionOf(holder) : null;

    /// <summary>The faction that owns a tile's town, where that town is held against its owner (the owner's card T3); else its holder.</summary>
    public static Faction? OwnerAt(PlanetTile tile) => Map?.SeedAt(Node(tile)) is { } seed ? Store!.FactionOf(seed.Owner) : null;

    /// <summary>The town, home or outpost whose land a tile is, or null.</summary>
    public static WorldObject? TownAt(PlanetTile tile) => Map is { } map && Node(tile) is var node and >= 0 && map.SeedOf[node] >= 0 ? Store!.PlaceOf(map.SeedOf[node]) : null;

    /// <summary>
    /// Whose land a tile is, apart from the colony's own claim (the fault-read of 16 Dec 2026, D2; the owner's card territory-land-cause): on the land of
    /// the colony's own homes and outposts, the faction that would hold it without them (worked out with the land, TE10); on land the colony holds
    /// until the peace, the town's owner; elsewhere its holder. Null for nobody's land, and for land the colony would hold anyway. One array read and,
    /// on the colony's own land, one lookup.
    /// </summary>
    public static Faction? HolderBesideColony(PlanetTile tile)
    {
        if (Store is not { Map: { } map } store || Node(tile) is not (var node and >= 0) || map.SeedAt(node) is not { } seed) return null;
        Faction? holder = store.FactionOf(seed.Holder);
        if (holder is not { IsPlayer: true }) return holder;
        if (seed.Occupied) return store.FactionOf(seed.Owner);
        int under = store.Beneath.SeedAt(node);
        if (under < 0) return null;
        TerritorySeed other = map.Seeds[under];
        Faction? beneath = store.FactionOf(other.Holder);
        return beneath is { IsPlayer: true } ? store.FactionOf(other.Owner) : beneath;
    }

    /// <summary>Whether a tile's land is a town's held against its owner until the peace.</summary>
    public static bool Occupied(PlanetTile tile) => Map?.SeedAt(Node(tile)) is { Occupied: true };

    /// <summary>
    /// A town's own land within so many steps of it (Framework 0.875.0), nearest first: only ground somebody could stand on, never water or impassable. Empty
    /// where it holds none, and before the land is worked out. A few hundred array reads.
    /// </summary>
    public static void LandOf(WorldObject town, int steps, List<(int Tile, int Steps)> into)
    {
        into.Clear();
        if (Store is { Map: { } map } store && store.SeedOfPlace(town) is var seed and >= 0 && GameComponent_PhobosTerritory.Graph is { } graph)
            TerritoryRule.LandOf(graph, map, seed, steps, into);
    }

    /// <summary>Whether a tile is ground somebody could stand on: neither water nor impassable (Framework 0.875.0). False until the world is read.</summary>
    public static bool IsLand(PlanetTile tile) => Node(tile) is var node and >= 0 && GameComponent_PhobosTerritory.Graph is { } graph && node < graph.Count
        && graph.Ground[node] == TerritoryGround.Land;

    /// <summary>How many tiles a faction holds, land and coastal water.</summary>
    public static int Area(Faction faction) => Map?.AreaOf(faction.loadID) ?? 0;

    /// <summary>How many tile edges two factions' land shares.</summary>
    public static int Border(Faction a, Faction b) => Map?.Border(a.loadID, b.loadID) ?? 0;

    /// <summary>Whether the last working-out also says which towns' land faces which (TE17): territory is on and a part asked for it.</summary>
    public static bool FacingReady => Store?.Facing != null;

    /// <summary>
    /// Whether two towns' land faces (TE17): touching, or across the wild steps <see cref="FacingSteps"/> gave. False where either holds no land or
    /// no facing is worked out; read <see cref="FacingReady"/> first to tell the two apart.
    /// </summary>
    public static bool Faces(WorldObject a, WorldObject b) => Store is { Facing: { } facing } store && store.SeedOfPlace(a) is var x and >= 0
        && store.SeedOfPlace(b) is var y and >= 0 && facing.Faces(x, y);

    /// <summary>The edges of border two factions share, touching and across the same wild steps (TE17), or 0 where no facing is worked out.</summary>
    public static int SharedBorder(Faction a, Faction b) => Store?.Facing?.BorderOf(a.loadID, b.loadID) ?? 0;

    /// <summary>Asks for the land to be worked out again soon: after a setting changes, or by a part that knows a town changed.</summary>
    public static void MarkStale() => GameComponent_PhobosTerritory.Current?.MarkStale();

    // ---- What a town is worth (TE1, TE3), on the main thread ----

    static Type? outpostType;
    static bool outpostLooked;

    /// <summary>Vanilla Outposts Expanded's outposts, by name: a core assembly never refers to another mod's (src/AGENTS.md).</summary>
    static Type? OutpostType
    {
        get
        {
            if (!outpostLooked)
            {
                outpostLooked = true;
                outpostType = OptionalMods.TypeNamed("Outposts.Outpost");
            }
            return outpostType;
        }
    }

    /// <summary>The seeds of land now, with their places in the same order: every place that holds land, its holder, owner and reach.</summary>
    internal static void Seeds(List<TerritorySeed> seeds, List<WorldObject> places)
    {
        seeds.Clear();
        places.Clear();
        TerritoryFigures f = F;
        PlanetLayer surface = Find.WorldGrid.Surface;
        List<Settlement> towns = Find.WorldObjects.Settlements;
        for (int i = 0; i < towns.Count; i++)
        {
            Settlement town = towns[i];
            if (town.Destroyed || town.Tile.Layer != surface || town.Faction is not { Hidden: false, defeated: false } owner) continue;
            float reach;
            if (owner.IsPlayer) reach = f.homeReach;
            else if (TownKinds.Of(town) is { } kind)
            {
                int size = (int)(SizeOf?.Invoke(town) ?? kind.Size);
                reach = TerritoryRule.Reach(size, PeopleNow?.Invoke(town) ?? kind.People, kind.Def.people, f);
            }
            else continue;  // machines, insects and towns of no people hold no land
            Faction holder = TownHolders.Of(town) ?? owner;
            // TE18 (the owner's card te-fill-sworn): a holder whose Def is a permanent enemy of all, pirates and the like, is never grown by the sharing of gaps.
            seeds.Add(new TerritorySeed(town.Tile.tileId, holder.loadID, owner.loadID, town.ID, reach, holder.def.permanentEnemy));
            places.Add(town);
        }
        if (OutpostType is { } outposts)
        {
            List<WorldObject> all = Find.WorldObjects.AllWorldObjects;
            for (int i = 0; i < all.Count; i++)
            {
                WorldObject place = all[i];
                if (place.Destroyed || !outposts.IsInstanceOfType(place) || place.Tile.Layer != surface || place.Faction is not { IsPlayer: true } colony) continue;
                seeds.Add(new TerritorySeed(place.Tile.tileId, colony.loadID, colony.loadID, place.ID, f.homeReach));
                places.Add(place);
            }
        }
    }
}

/// <summary>
/// Territory's working state for the game being played (Framework 0.695.0; TE10, TE11). <b>Saves nothing</b>: the land is worked out again after a load.
/// <para><b>Cost</b>: the world's tiles are baked into plain arrays once a world, <see cref="BakePerFrame"/> tiles a frame (about 12 frames on the owner's
/// 590,492 tiles). Once a game hour, the seeds are gathered (one pass over the towns and the world's places) and compared with the last; only when they
/// differ is the land worked out again, on a worker thread over the arrays alone, and the answer swapped in on the main thread. Every tick between: one
/// modulo.</para>
/// </summary>
public sealed class GameComponent_PhobosTerritory : GameComponent
{
    /// <summary>World tiles baked in one frame.</summary>
    const int BakePerFrame = 50000;

    static GameComponent_PhobosTerritory? instance;
    readonly Game game;

    // The baked world, kept between games while the world is the same one (it never changes in play). Held weakly (the fault-read of 16 Dec
    // 2026, D5): a strong reference kept the whole of the last world in memory through the next load.
    static readonly System.WeakReference<World?> bakedFor = new(null);
    static TerritoryGraph? graph;
    static int baking = -1;
    static int[]? bakeOffsets;
    static List<int>? bakeNeighbours;
    static float[]? bakeCost;
    static TerritoryGround[]? bakeGround;

    TerritoryMap? map;
    TerritoryFacing? facing;
    WorldObject[] places = Array.Empty<WorldObject>();
    readonly Dictionary<int, int> seedOfPlace = new();
    readonly Dictionary<int, Faction> factions = new();
    int version;
    int workedAt = -1;
    bool due = true;
    int lastPrint;
    TerritoryBeneath beneath = TerritoryBeneath.None;
    Task<(TerritoryMap Map, TerritoryFacing? Facing, TerritoryBeneath Beneath)>? working;
    WorldObject[] workingPlaces = Array.Empty<WorldObject>();
    readonly List<TerritorySeed> seeds = new();
    readonly List<WorldObject> seedPlaces = new();

    public GameComponent_PhobosTerritory(Game game)
    {
        this.game = game;
        instance = this;
    }

    /// <summary>The store of the game being played, or null outside one.</summary>
    public static GameComponent_PhobosTerritory? Current
    {
        get
        {
            Game? now = Verse.Current.Game;
            if (now == null) return null;
            if (instance?.game != now) instance = now.GetComponent<GameComponent_PhobosTerritory>();
            return instance;
        }
    }

    internal TerritoryMap? Map => map;
    internal static TerritoryGraph? Graph => graph;
    internal TerritoryFacing? Facing => facing;
    internal TerritoryBeneath Beneath => beneath;

    /// <summary>The seed index of a town, home or outpost in the last working-out, or -1.</summary>
    internal int SeedOfPlace(WorldObject place) => seedOfPlace.TryGetValue(place.ID, out int seed) ? seed : -1;
    internal int Version => version;
    internal int WorkedAt => workedAt;

    internal Faction? FactionOf(int holder) => factions.TryGetValue(holder, out Faction? faction) ? faction : null;

    internal WorldObject? PlaceOf(int seed) => seed >= 0 && seed < places.Length ? places[seed] : null;

    internal void MarkStale()
    {
        due = true;
        lastPrint = 0;
    }

    public override void GameComponentTick()
    {
        // TE10: looked at once a game hour; worked out again only when what it rests on changed.
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour == 0) due = true;
    }

    public override void GameComponentUpdate()
    {
        if (!Territory.On)
        {
            if (map != null) Clear();
            return;
        }
        if (working != null)
        {
            if (working.IsCompleted) Swap();
            return;
        }
        if (Find.World is not { } world) return;
        if (!Bake(world) || !due) return;
        due = false;
        Territory.Seeds(seeds, seedPlaces);
        int steps = Math.Max(0, Territory.FacingSteps?.Invoke() ?? 0);
        int print = Gen.HashCombineInt(Print(seeds), steps);
        if (print == lastPrint && map != null) return;
        lastPrint = print;
        workingPlaces = seedPlaces.ToArray();
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading) factions[faction.loadID] = faction;
        TerritoryGraph ready = graph!;
        TerritorySeed[] copied = seeds.ToArray();
        TerritoryFigures figures = Territory.F;
        int colony = Faction.OfPlayerSilentFail?.loadID ?? TerritoryMap.Nobody;
        // TE11: the search touches the arrays and the copied seeds only, never a game object. TE17's facing, where asked for, on the same thread; and
        // (the fault-read of 16 Dec 2026, D2) the land again without the colony's own homes and outposts, so a home can be on another's land.
        working = Task.Run(() =>
        {
            TerritoryMap land = TerritoryRule.Spread(ready, copied, figures);
            TerritoryFacing? faces = steps > 0 ? TerritoryRule.Facing(ready, land, steps) : null;
            TerritoryBeneath under = colony >= 0 ? TerritoryRule.Beneath(ready, copied, land, colony, figures) : TerritoryBeneath.None;
            return (land, faces, under);
        });
    }

    /// <summary>A fingerprint of the seeds: the land is worked out again only when it changes.</summary>
    static int Print(List<TerritorySeed> all)
    {
        int print = all.Count;
        foreach (TerritorySeed seed in all) print = Gen.HashCombineInt(print, Gen.HashCombineInt(Gen.HashCombineInt(seed.Node, seed.Holder), Gen.HashCombineInt(seed.Owner, (int)(seed.Reach * 4f))));
        return print == 0 ? 1 : print;
    }

    void Swap()
    {
        Task<(TerritoryMap Map, TerritoryFacing? Facing, TerritoryBeneath Beneath)> done = working!;
        working = null;
        if (done.IsFaulted || done.IsCanceled)
        {
            FrameworkMod.Logger.Warn("Territory could not be worked out, so the land is left as it was: " + (done.Exception?.InnerException?.Message ?? "cancelled"));
            return;
        }
        (TerritoryMap fresh, TerritoryFacing? freshFacing, TerritoryBeneath freshBeneath) = done.Result;
        TerritoryMap? before = map;
        WorldObject[] placesBefore = places;
        map = fresh;
        facing = freshFacing;
        beneath = freshBeneath;
        places = workingPlaces;
        seedOfPlace.Clear();
        for (int s = 0; s < places.Length; s++) seedOfPlace.TryAdd(places[s].ID, s);
        version++;
        workedAt = Find.TickManager.TicksGame;
        if (before != null) News(before, placesBefore, fresh, places);
        Territory.TellWorkedOut();
        if (Seen.Wants("world.territory-worked-out", null, before == null ? "first" : "again"))
            Seen.Note("world.territory-worked-out", null, fresh.Held + " tiles held by " + fresh.Area.Count + " holders from " + fresh.Seeds.Length + " seeds",
                before == null ? "first" : "again",
                new[] { new KeyValuePair<string, double>("tiles", fresh.Held), new KeyValuePair<string, double>("holders", fresh.Area.Count) });
    }

    /// <summary>TE13: a faction's land grown or shrunk by a tenth is told once, with the town that did it where one changed hands.</summary>
    void News(TerritoryMap before, WorldObject[] placesBefore, TerritoryMap now, WorldObject[] placesNow)
    {
        TerritoryFigures f = Territory.F;
        var holderBefore = new Dictionary<int, int>();
        for (int s = 0; s < before.Seeds.Length && s < placesBefore.Length; s++) holderBefore[placesBefore[s].ID] = before.Seeds[s].Holder;
        var holderNow = new Dictionary<int, int>();
        for (int s = 0; s < now.Seeds.Length && s < placesNow.Length; s++) holderNow[placesNow[s].ID] = now.Seeds[s].Holder;
        var holders = new HashSet<int>(before.Area.Keys);
        holders.UnionWith(now.Area.Keys);
        foreach (int holder in holders)
        {
            int news = TerritoryRule.NewsWorthy(before.AreaOf(holder), now.AreaOf(holder), f);
            if (news == 0 || FactionOf(holder) is not { } faction) continue;
            WorldObject? town = null;
            if (news > 0)
            {
                for (int s = 0; s < placesNow.Length && town == null; s++)
                    if (now.Seeds[s].Holder == holder && (!holderBefore.TryGetValue(placesNow[s].ID, out int had) || had != holder)) town = placesNow[s];
            }
            else
            {
                for (int s = 0; s < placesBefore.Length && town == null; s++)
                    if (before.Seeds[s].Holder == holder && (!holderNow.TryGetValue(placesBefore[s].ID, out int has) || has != holder)) town = placesBefore[s];
            }
            Territory.Tell(faction, news > 0, town);
            if (Seen.Wants("world.territory-news", null, news > 0 ? "grew" : "shrank"))
                Seen.Note("world.territory-news", null, faction.Name + (news > 0 ? " grew" : " shrank") + (town == null ? "" : ", by " + town.LabelCap), news > 0 ? "grew" : "shrank",
                    new[] { new KeyValuePair<string, double>("before", before.AreaOf(holder)), new KeyValuePair<string, double>("now", now.AreaOf(holder)) });
        }
    }

    void Clear()
    {
        map = null;
        facing = null;
        beneath = TerritoryBeneath.None;
        seedOfPlace.Clear();
        places = Array.Empty<WorldObject>();
        version++;
        workedAt = -1;
        lastPrint = 0;
        due = true;
    }

    /// <summary>Bakes the world's surface into plain arrays, a share each frame (TE11). True once the graph is ready.</summary>
    static bool Bake(World world)
    {
        bool same = bakedFor.TryGetTarget(out World? baked) && baked == world;
        if (same && graph != null) return true;
        PlanetLayer surface = Find.WorldGrid.Surface;
        int count = surface.TilesCount;
        if (!same || bakeOffsets == null || bakeOffsets.Length != count + 1)
        {
            bakedFor.SetTarget(world);
            graph = null;
            baking = 0;
            bakeOffsets = new int[count + 1];
            bakeNeighbours = new List<int>(count * 6);
            bakeCost = new float[count];
            bakeGround = new TerritoryGround[count];
        }
        var beside = new List<PlanetTile>(8);
        int stop = Math.Min(count, baking + BakePerFrame);
        for (int id = baking; id < stop; id++)
        {
            Tile tile = surface[id];
            bakeOffsets[id] = bakeNeighbours!.Count;
            BiomeDef? biome = tile.PrimaryBiome;
            bakeGround![id] = WorldTileGroundRule.Ground(tile.WaterCovered, biome == null || biome.impassable, (int)tile.hilliness);
            bakeCost![id] = WorldTileGroundRule.Cost(biome?.movementDifficulty, (int)tile.hilliness);
            surface.GetTileNeighbors(new PlanetTile(id, surface), beside);
            for (int i = 0; i < beside.Count; i++) bakeNeighbours.Add(beside[i].tileId);
        }
        baking = stop;
        if (baking < count) return false;
        bakeOffsets[count] = bakeNeighbours!.Count;
        graph = new TerritoryGraph(bakeOffsets, bakeNeighbours.ToArray(), bakeCost!, bakeGround!);
        bakeOffsets = null;
        bakeNeighbours = null;
        bakeCost = null;
        bakeGround = null;
        return true;
    }
}
