using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Places;

/// <summary>
/// One place as the book keeps and saves it (D'thorga Industry 0.4.0): a mine, farm, mill or salvage yard on the world map, or what is left of one.
/// <b>Every key here is in saves: never rename one</b> (tests/test_place_save_keys.py holds them).
/// </summary>
public sealed class IndustryPlace : IExposable
{
    /// <summary>Its kind's defName; once nobody works it, the abandoned kind's, with what it was in <see cref="was"/>.</summary>
    public string kind = "";
    /// <summary>The surface tile it stands on, by number. One place a tile.</summary>
    public int tile = -1;
    /// <summary>Its town's ID, as the game numbers world objects.</summary>
    public int town = -1;
    /// <summary>The family of goods it works for, by defName.</summary>
    public string family = "";
    /// <summary>Its ground as its kind counts it, 0 to 1, fixed when it was founded.</summary>
    public float ground;
    /// <summary>What it digs, by the defName of the ore or the rock (IN30: by name, so a new ore mod cannot move it); empty for a place that digs nothing.</summary>
    public string digs = "";
    /// <summary>The key of the stage it is at while it opens; empty once it is at work.</summary>
    public string stage = "";
    /// <summary>The game tick its stage began, and the tick it was founded.</summary>
    public int stageSince, founded;
    /// <summary>Its deposit in quadrums of work, fixed when it was founded (0: it never runs out), and the quadrums worked so far.</summary>
    public int deposit, worked;
    /// <summary>The game tick its people left, or -1 while it is worked.</summary>
    public int left = -1;
    /// <summary>The kind it was before it was abandoned; empty while it is worked.</summary>
    public string was = "";
    /// <summary>Why it was opened, in the words told then.</summary>
    public string why = "";

    public PhobosPlaceKindDef? Kind => PhobosPlaceKindDef.Of(kind);
    public bool Abandoned => left >= 0;
    public bool AtWork => !Abandoned && stage.Length == 0;

    public void ExposeData()
    {
        Scribe_Values.Look(ref kind, "PhobosIndustryPlace_Kind", "");
        Scribe_Values.Look(ref tile, "PhobosIndustryPlace_Tile", -1);
        Scribe_Values.Look(ref town, "PhobosIndustryPlace_Town", -1);
        Scribe_Values.Look(ref family, "PhobosIndustryPlace_Family", "");
        Scribe_Values.Look(ref ground, "PhobosIndustryPlace_Ground");
        Scribe_Values.Look(ref digs, "PhobosIndustryPlace_Digs", "");
        Scribe_Values.Look(ref stage, "PhobosIndustryPlace_Stage", "");
        Scribe_Values.Look(ref stageSince, "PhobosIndustryPlace_StageSince");
        Scribe_Values.Look(ref founded, "PhobosIndustryPlace_Founded");
        Scribe_Values.Look(ref deposit, "PhobosIndustryPlace_Deposit");
        Scribe_Values.Look(ref worked, "PhobosIndustryPlace_Worked");
        Scribe_Values.Look(ref left, "PhobosIndustryPlace_Left", -1);
        Scribe_Values.Look(ref was, "PhobosIndustryPlace_Was", "");
        Scribe_Values.Look(ref why, "PhobosIndustryPlace_Why", "");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        kind ??= "";
        family ??= "";
        digs ??= "";
        stage ??= "";
        was ??= "";
        why ??= "";
    }
}

/// <summary>Why a place could not be opened: the first that holds.</summary>
public enum PlaceRefusal
{
    None,
    /// <summary>The setting "Places on the world map" is 0, or leaves a far town no spot.</summary>
    CapNone,
    /// <summary>Nobody's land is kept in this game (territory is off, or stands down), so nobody can say whose ground it is.</summary>
    NoLand,
    /// <summary>Whose land is whose has not been worked out since the game was loaded: ask again shortly.</summary>
    LandNotKnown,
    /// <summary>The tile is not the town's own land.</summary>
    NotItsLand,
    /// <summary>The town's land is held against it until the peace.</summary>
    HeldUntilPeace,
    /// <summary>Something already stands on the tile.</summary>
    Taken,
    /// <summary>The world's places are at the cap, and this one is not a quarter better than the weakest.</summary>
    NotBetter,
    /// <summary>The world's places are at the cap, and enough have made way this quadrum.</summary>
    ClosedEnough,
}

/// <summary>What came of opening a place: the place, or why not; and the name of the place that made way for it, where one did.</summary>
public readonly record struct PlaceOpened(IndustryPlace? Place, PlaceRefusal Refusal, string? MadeWay);

/// <summary>
/// The book of places on the world map (D'thorga Industry 0.4.0; world industry IN24; piece 3 of docs/development/world-industry-slice-4.md): every mine,
/// farm, mill and salvage yard, whose it is and how far along. <b>The book is what is saved, not the marks on the map</b>: the world object's Def says it is
/// never saved, and the marks are made again from the book once a game is loaded, so a save holds no world object of ours and loads without this mod.
/// It holds the cap (the setting "Places on the world map"): at the cap, the weakest place makes way for a better one, and a quarter of the cap is kept for
/// towns near a colony. No town opens a place by itself yet: that is piece 4, which calls <see cref="Open"/>.
/// <para><b>Nothing is judged before the land is known</b>: after a load whose land is whose is not worked out yet, and <see cref="Open"/> refuses until
/// it is. Nothing here shuts or moves a place for the land under it; that too is piece 4's.</para>
/// <para>Cost: nothing per tick and nothing per frame. A lookup by tile or town when asked. Opening a place looks once at every place (40 by default)
/// and every colony home. Saved: about 14 short values a place.</para>
/// </summary>
public sealed class GameComponent_PhobosIndustryPlaces : GameComponent
{
    List<IndustryPlace> places = new();
    // How many places made way for better ones in which quadrum, so that at most a few do in any one.
    int closedQuadrum = -1, closedCount;

    // The places by tile and by town, and their marks on the world map by tile. Not saved: worked out again from the places after a load.
    readonly Dictionary<int, IndustryPlace> byTile = new();
    readonly Dictionary<int, List<IndustryPlace>> byTown = new();
    readonly Dictionary<int, WorldObject_PhobosIndustryPlace> marks = new();
    // Whether this game came from a save, for the note that every place is back. Not saved.
    bool loaded;

    public GameComponent_PhobosIndustryPlaces(Game game) { }

    /// <summary>The book of the game in play, or null.</summary>
    public static GameComponent_PhobosIndustryPlaces? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosIndustryPlaces>();

    public IReadOnlyList<IndustryPlace> All => places;

    public IndustryPlace? At(int tile) => byTile.TryGetValue(tile, out IndustryPlace? place) ? place : null;

    static readonly List<IndustryPlace> none = new();

    public IReadOnlyList<IndustryPlace> Of(int town) => byTown.TryGetValue(town, out List<IndustryPlace>? had) ? had : none;

    public static Settlement? TownOf(IndustryPlace place) => place.town < 0 ? null : Find.WorldObjects.Settlements.Find(each => each.ID == place.town);

    /// <summary>The setting "Places on the world map".</summary>
    public static int Cap => Math.Clamp(IndustryMod.Settings.placesOnMap, 0, IndustrySettings.PlacesMost);

    // ---- Opening and closing ----

    /// <summary>
    /// Opens a place of <paramref name="kind"/> for <paramref name="town"/> on <paramref name="tile"/>, where the land, the tile and the cap allow it.
    /// <paramref name="site"/> is the rule's answer for the tile (its family, ground and score); <paramref name="stage"/> the key of the stage it starts
    /// at, empty for one at work at once; <paramref name="lack"/> how short a standing place's town is of its family now, 0 to 1 (null: every place counts
    /// in full), by which the weakest is found.
    /// </summary>
    public PlaceOpened Open(PhobosPlaceKindDef kind, Settlement town, PlanetTile tile, PlaceSite site, string why, string stage = "", Func<IndustryPlace, double>? lack = null,
        string how = "town")
    {
        if (Cap <= 0) return new PlaceOpened(null, PlaceRefusal.CapNone, null);
        if (!Territory.On) return new PlaceOpened(null, PlaceRefusal.NoLand, null);
        if (Territory.WorkedOutAt < 0) return new PlaceOpened(null, PlaceRefusal.LandNotKnown, null);
        if (tile.Layer != Find.WorldGrid.Surface || Territory.TownAt(tile) != town) return new PlaceOpened(null, PlaceRefusal.NotItsLand, null);
        if (Territory.Occupied(tile)) return new PlaceOpened(null, PlaceRefusal.HeldUntilPeace, null);
        if (byTile.ContainsKey(tile.tileId) || Find.WorldObjects.AnyWorldObjectAt(tile)) return new PlaceOpened(null, PlaceRefusal.Taken, null);

        IndustryPlaceFigures f = PhobosPlaceKindDef.F;
        int quadrum = Find.TickManager.TicksGame / GenDate.TicksPerQuadrum;
        if (quadrum != closedQuadrum) (closedQuadrum, closedCount) = (quadrum, 0);
        List<PlanetTile> homes = Homes();
        var standing = new List<PlaceStanding>(places.Count);
        foreach (IndustryPlace each in places)
            standing.Add(new PlaceStanding(each.tile, Near(TownOf(each), homes, f),
                IndustryPlaceRule.Standing(each.ground, IndustryPlaceRule.Depth(each.deposit, each.worked, f), lack?.Invoke(each) ?? 1.0), each.Abandoned));
        PlaceRoomFor room = IndustryPlaceRule.Room(Cap, standing, Near(town, homes, f), site.Score, closedCount, f);
        switch (room.Room)
        {
            case PlaceRoom.None: return new PlaceOpened(null, PlaceRefusal.CapNone, null);
            case PlaceRoom.NotBetter: return new PlaceOpened(null, PlaceRefusal.NotBetter, null);
            case PlaceRoom.ClosedEnough: return new PlaceOpened(null, PlaceRefusal.ClosedEnough, null);
        }

        int now = Find.TickManager.TicksGame;
        var place = new IndustryPlace
        {
            kind = kind.defName, tile = tile.tileId, town = town.ID, family = site.Family, ground = (float)site.Ground, digs = Digs(kind, tile, site.Family),
            stage = stage, stageSince = now, founded = now, deposit = IndustryPlaceRule.Deposit(kind.Figures, site.Ground), why = why.Replace('\n', ' '),
        };
        string? madeWay = null;
        if (room.Room == PlaceRoom.MakesWay && At(room.Closes) is { } weakest)
        {
            madeWay = PlaceWords.Name(weakest);
            closedCount++;
            PlaceWords.MadeWay(weakest, place, Cap);
            Remove(weakest);
        }
        Add(place);
        Mark(place);
        Redraw();
        if (Seen.Wants("industry.place-founded", null, how))
            Seen.Note("industry.place-founded", null, PlaceWords.Name(place) + (why.Length > 0 ? ": " + why : ""), how, new[]
            {
                new KeyValuePair<string, double>("places", places.Count),
                new KeyValuePair<string, double>("cap", Cap),
                new KeyValuePair<string, double>("ground", place.ground),
            });
        return new PlaceOpened(place, PlaceRefusal.None, madeWay);
    }

    /// <summary>Closes a place: it and its mark are gone, and its tile may hold another.</summary>
    public void Close(IndustryPlace place)
    {
        Remove(place);
        Redraw();
    }

    void Add(IndustryPlace place)
    {
        places.Add(place);
        Index(place);
    }

    void Index(IndustryPlace place)
    {
        byTile[place.tile] = place;
        if (!byTown.TryGetValue(place.town, out List<IndustryPlace>? had)) byTown[place.town] = had = new List<IndustryPlace>();
        had.Add(place);
    }

    void Remove(IndustryPlace place)
    {
        places.Remove(place);
        byTile.Remove(place.tile);
        if (byTown.TryGetValue(place.town, out List<IndustryPlace>? had) && had.Remove(place) && had.Count == 0) byTown.Remove(place.town);
        if (marks.Remove(place.tile, out WorldObject_PhobosIndustryPlace? mark) && !mark.Destroyed) mark.Destroy();
    }

    /// <summary>What a place digs, by name: the tile's leading ore where its family is counted by the ore, its first rock where by the stone, else nothing.</summary>
    static string Digs(PhobosPlaceKindDef kind, PlanetTile tile, string family)
    {
        if (kind.Figures.Wants.FirstOrDefault(want => want.Family == family) is not { } want || PlaceGround.Of(tile) is not { } yields
            || GroundSheets.Of(tile) is not { } sheet) return "";
        return IndustryPlaceRule.Leading(want, yields) switch
        {
            GroundSheetRule.OreYield => sheet.LeadingOre ?? "",
            GroundSheetRule.StoneYield => sheet.Rocks.Count > 0 ? sheet.Rocks[0] : "",
            _ => "",
        };
    }

    // ---- Near a colony (the owner, card wi4-near-share) ----

    /// <summary>The tiles of the colony's homes now. A colony that moves, moves the circle; a place counts where it now falls.</summary>
    static List<PlanetTile> Homes()
    {
        var homes = new List<PlanetTile>();
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && map.Tile.Valid) homes.Add(map.Tile);
        return homes;
    }

    static bool Near(Settlement? town, List<PlanetTile> homes, IndustryPlaceFigures f)
    {
        if (town == null) return false;
        foreach (PlanetTile home in homes)
            if (WorldPlaces.TilesApart(town.Tile, home) <= f.nearTiles) return true;
        return false;
    }

    /// <summary>Whether a place's town is near a colony home now.</summary>
    public static bool Near(IndustryPlace place) => Near(TownOf(place), Homes(), PhobosPlaceKindDef.F);

    // ---- The marks on the world map ----

    /// <summary>A place's mark on the world map, or null before the marks are made.</summary>
    public WorldObject_PhobosIndustryPlace? MarkOf(IndustryPlace place) => marks.TryGetValue(place.tile, out WorldObject_PhobosIndustryPlace? mark) ? mark : null;

    void Mark(IndustryPlace place)
    {
        if (Find.WorldGrid?.Surface is not { } surface || place.tile < 0 || place.tile >= surface.TilesCount) return;
        var mark = (WorldObject_PhobosIndustryPlace)WorldObjectMaker.MakeWorldObject(IndustryDefOf.PhobosIndustry_Place);
        mark.Tile = new PlanetTile(place.tile, surface);
        mark.Bind(place);
        if (TownOf(place)?.Faction is { } faction) mark.SetFaction(faction);
        Find.WorldObjects.Add(mark);
        marks[place.tile] = mark;
    }

    static void Redraw() => Find.World?.renderer?.Notify_StaticWorldObjectPosChanged();

    /// <summary>Makes every mark again from the book: once the world is loaded, since no mark is ever saved.</summary>
    public override void FinalizeInit()
    {
        base.FinalizeInit();
        if (Find.World == null) return;
        // None should be there: the game saves none. Any that is (a Def patched to be saved) goes, so no place is ever marked twice.
        foreach (WorldObject old in Find.WorldObjects.AllWorldObjects.Where(static each => each is WorldObject_PhobosIndustryPlace).ToList()) old.Destroy();
        marks.Clear();
        foreach (IndustryPlace place in places) Mark(place);
        if (places.Count > 0) Redraw();
        foreach (PhobosPlaceKindDef? kind in places.Select(static place => place.Kind).Distinct())
            // By its Def's words, not the picture itself: a loaded game is finished off the main thread, where the game refuses to look for a texture.
            if (kind != null && kind.texture.NullOrEmpty() && kind.expandingTexture.NullOrEmpty()) IndustryMod.Logger.Info("places of the kind " + kind.defName + " stand unmarked on the world map: the kind has no picture yet");
        if (!loaded || places.Count == 0 || !Seen.Wants("industry.place-reloaded")) return;
        Seen.Note("industry.place-reloaded", null, places.Count + " places, " + marks.Count + " marks", null, new[]
        {
            new KeyValuePair<string, double>("places", places.Count),
            new KeyValuePair<string, double>("marks", marks.Count),
            new KeyValuePair<string, double>("landKnown", Territory.WorkedOutAt >= 0 ? 1 : 0),
        });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref places, "PhobosIndustryPlaces_Places", LookMode.Deep);
        Scribe_Values.Look(ref closedQuadrum, "PhobosIndustryPlaces_ClosedQuadrum", -1);
        Scribe_Values.Look(ref closedCount, "PhobosIndustryPlaces_ClosedCount");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        loaded = true;
        places ??= new List<IndustryPlace>();
        byTile.Clear();
        byTown.Clear();
        // A place whose kind is no longer installed, or that shares its tile with an earlier one, is dropped: the game could not show it.
        int before = places.Count;
        var seen = new HashSet<int>();
        places.RemoveAll(place => place == null || place.tile < 0 || place.Kind == null || !seen.Add(place.tile));
        foreach (IndustryPlace place in places) Index(place);
        if (places.Count < before) IndustryMod.Logger.Info(before - places.Count + " places dropped at load: their kind is no longer installed, or their tile was given twice");
    }
}

/// <summary>D'thorga Industry's own Defs that code names.</summary>
[DefOf]
public static class IndustryDefOf
{
    /// <summary>The mark of a place on the world map: never saved.</summary>
    public static WorldObjectDef PhobosIndustry_Place = null!;

    static IndustryDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(IndustryDefOf));
}

/// <summary>Registers the book with the Framework at start-up, so others ask for places without naming this mod.</summary>
[StaticConstructorOnStartup]
static class PlacesStartup
{
    static PlacesStartup() => IndustryPlaces.Register(new PlacesKeeper());

    // Asks the game in play's book each time, as a new game brings a new one.
    sealed class PlacesKeeper : IIndustryPlacesKeeper
    {
        static readonly IReadOnlyList<PlaceAt> none = Array.Empty<PlaceAt>();

        public int Count => GameComponent_PhobosIndustryPlaces.Current?.All.Count ?? 0;

        public PlaceAt? At(PlanetTile tile) => tile.Valid && tile.Layer == Find.WorldGrid?.Surface
            && GameComponent_PhobosIndustryPlaces.Current?.At(tile.tileId) is { } place ? As(place) : null;

        public IReadOnlyList<PlaceAt> Of(int town)
        {
            if (GameComponent_PhobosIndustryPlaces.Current?.Of(town) is not { Count: > 0 } had) return none;
            var at = new List<PlaceAt>(had.Count);
            foreach (IndustryPlace place in had)
                if (As(place) is { } one) at.Add(one);
            return at;
        }

        // A place being built, abandoned, or standing where nobody's land is kept gives nothing.
        static PlaceAt? As(IndustryPlace place) => place.Kind is { } kind
            ? new PlaceAt(kind.Figures, place.tile, place.family, place.ground, place.deposit, place.worked, place.AtWork && Territory.On ? 1.0 : 0.0) : null;
    }
}
