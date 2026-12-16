using System.Collections.Generic;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Places;

/// <summary>One place put away (PS1 in docs/development/places-that-sleep.md): its map, how deep, since when, and how it came to rest.</summary>
public sealed class PhobosPlace : IExposable
{
    /// <summary>The map's unique id (<c>Map.uniqueID</c>), which the save keeps for as long as the map exists.</summary>
    public int mapId = -1;
    public PlaceDepth depth = PlaceDepth.Resting;
    /// <summary>The game tick it went to rest.</summary>
    public int since;
    public RestHow how = RestHow.ByOrder;
    /// <summary>How many things it took off the tick lists when it went to rest: what a check of the save can compare against.</summary>
    public int held;
    /// <summary>What it held when it went to rest, by effect (Framework 0.728.0; RL4's census, PS7): its days of food. Absent from older saves.</summary>
    public RoomCensus census;

    public void ExposeData()
    {
        Scribe_Values.Look(ref mapId, "PhobosPlace_Map", -1);
        Scribe_Values.Look(ref depth, "PhobosPlace_Depth", PlaceDepth.Resting);
        Scribe_Values.Look(ref since, "PhobosPlace_Since");
        Scribe_Values.Look(ref how, "PhobosPlace_How", RestHow.ByOrder);
        Scribe_Values.Look(ref held, "PhobosPlace_Held");
        Settling.Census.Look(ref census, "PhobosPlace_Census");
    }
}

/// <summary>
/// The places put away, kept in the save (Framework 0.726.0; PS1, PS3 and PS15 in docs/development/places-that-sleep.md). Each in-game hour it
/// notes which maps the player's people are on or the player is looking at, and rests one that has had neither for a day, when the setting
/// lets it. <b>After a load each resting place is rested again</b>: the game does not save its tick lists, and fills them afresh as it sets
/// every thing down, so a resting map would otherwise tick once loaded.
/// <para>Cost: one look an hour at each map (its pawns and lords) while the setting is on; nothing a tick or a frame but a count.</para>
/// </summary>
public sealed class GameComponent_PhobosPlaces : GameComponent
{
    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Places");

    List<PhobosPlace> places = new();
    /// <summary>Each map's last hour with the player's people on it or the player looking, by its unique id.</summary>
    Dictionary<int, int> lastVisited = new();

    /// <summary>The game's component, kept once found: a cache, not saved.</summary>
    static GameComponent_PhobosPlaces? kept;
    static Game? keptFor;

    public GameComponent_PhobosPlaces(Game game) { }

    public static GameComponent_PhobosPlaces? Current
    {
        get
        {
            Game? game = Verse.Current.Game;
            if (game == null) return null;
            if (game != keptFor || kept == null)
            {
                kept = game.GetComponent<GameComponent_PhobosPlaces>();
                keptFor = game;
            }
            return kept;
        }
    }

    /// <summary>The places put away now.</summary>
    public IReadOnlyList<PhobosPlace> Places => places;

    /// <summary>The record of this map, or null when it is awake.</summary>
    public PhobosPlace? Of(Map map)
    {
        foreach (PhobosPlace place in places)
            if (place.mapId == map.uniqueID) return place;
        return null;
    }

    /// <summary>
    /// The ticks since the player's people were last on this map or the player last looked; a map not yet seen by the hourly look counts as
    /// just visited. Read-only (fault-read B12): the order's button asks it every frame, and the hourly look notes a map's first sight.
    /// </summary>
    public int TicksUnvisited(Map map) =>
        lastVisited.TryGetValue(map.uniqueID, out int last) ? PlaceRestRule.TicksUnvisited(last, Find.TickManager.TicksGame) : 0;

    internal void Rested(Map map, RestHow how)
    {
        places.RemoveAll(place => place.mapId == map.uniqueID);
        places.Add(new PhobosPlace
        {
            mapId = map.uniqueID, depth = PlaceDepth.Resting, since = Find.TickManager.TicksGame, how = how, held = PlaceRest.HeldCount(map),
            census = Settling.Census.OfPlace(map),
        });
    }

    /// <summary>A place woke: its record goes, and its day unvisited starts again, so it does not rest by itself the next hour.</summary>
    internal void Woke(Map map)
    {
        places.RemoveAll(place => place.mapId == map.uniqueID);
        lastVisited[map.uniqueID] = Find.TickManager.TicksGame;
    }

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % PlaceRestRule.LookEveryTicks != 0) return;
        PlaceRest.ForgetGoneMaps();
        List<Map> maps = Find.Maps;
        var there = new HashSet<int>();
        foreach (Map map in maps)
        {
            there.Add(map.uniqueID);
            if (PlaceRest.IsResting(map)) continue;
            if (!lastVisited.ContainsKey(map.uniqueID) || PlaceRest.InView(map) || map.mapPawns.SpawnedPawnsInFaction(RimWorld.Faction.OfPlayer).Count > 0
                || map.mapPawns.PrisonersOfColonySpawnedCount > 0)
            {
                // First seen now, or visited: its day unvisited starts again.
                lastVisited[map.uniqueID] = now;
                continue;
            }
            if (!FrameworkMod.Settings.placesRestByThemselves || !PlaceRest.MayRestByItself(map)) continue;
            PlaceRest.TryRest(map, RestHow.ByItself, out _);
        }
        // Forget the clocks and records of maps the game has removed.
        places.RemoveAll(place => !there.Contains(place.mapId));
        if (lastVisited.Count > there.Count)
            foreach (int id in new List<int>(lastVisited.Keys))
                if (!there.Contains(id)) lastVisited.Remove(id);
    }

    public override void GameComponentUpdate()
    {
        PlaceRest.SettleWoken();
        PlaceRestPatches.Settle();
        if (PlaceRest.Count > 0) PlaceRest.ForgetGoneMaps();
    }

    public override void StartedNewGame() => PlaceRest.Clear();

    /// <summary>After a load, each resting place is rested again (PS15); a record whose map is gone is dropped.</summary>
    public override void LoadedGame()
    {
        PlaceRest.Clear();
        var maps = new Dictionary<int, Map>();
        foreach (Map map in Find.Maps) maps[map.uniqueID] = map;
        for (int i = places.Count - 1; i >= 0; i--)
        {
            PhobosPlace place = places[i];
            bool there = maps.TryGetValue(place.mapId, out Map? map);
            if (!PlaceRestRule.RestAgainAfterLoad(place.depth, there))
            {
                Logger.Warn($"a resting place named map {place.mapId}, which the save does not hold; its record is dropped");
                places.RemoveAt(i);
                continue;
            }
            if (OtherModsRest.Owns(map!))
            {
                places.RemoveAt(i);
                continue;
            }
            place.held = PlaceRest.Rest(map!);
            if (Logger.DebugEnabled) Logger.Debug($"{PlaceRest.PlaceName(map!)} rested again after the load: {place.held} things");
            if (Seen.Wants("places.rested-after-load"))
                Seen.Note("places.rested-after-load", null, PlaceRest.PlaceName(map!) + ": " + place.held + " things",
                    values: new[] { new KeyValuePair<string, double>("held", place.held) });
        }
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref places, "PhobosPlaces_Places", LookMode.Deep);
        Scribe_Collections.Look(ref lastVisited, "PhobosPlaces_LastVisited", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            places ??= new List<PhobosPlace>();
            lastVisited ??= new Dictionary<int, int>();
        }
    }
}
