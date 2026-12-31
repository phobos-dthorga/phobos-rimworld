using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Initiatives;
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
    /// <summary>Why it was opened, in the words told then; once its people have left, why they did.</summary>
    public string why = "";
    /// <summary>Why it is shut for the land under it, by <see cref="PlaceLand"/>'s name (0.5.0); empty while its town's people hold the ground.</summary>
    public string shut = "";
    /// <summary>Whose land it stood on when that was last looked at, as the game names a faction in a save ("Faction_12"); empty for nobody's (0.5.0).</summary>
    public string holder = "";
    /// <summary>
    /// The silver it moved of its town's output last quadrum, and what it could have moved had the town had enough to spare (0.6.0); -1 before its first
    /// quadrum at work, and while it is shut.
    /// </summary>
    public float gave = -1f, could = -1f;
    /// <summary>How many quadrums running its work has been of no use to its town (0.7.0; <see cref="IndustryPlaceRule.Idle"/>).</summary>
    public int idle;
    /// <summary>What it has to sell, once a caravan has traded with it (0.10.0; <see cref="PlaceTrade"/>); null before that.</summary>
    public PlaceStock? stock;
    /// <summary>Whether a caravan has stripped it since its people left (0.10.0): it gives nothing more.</summary>
    public bool stripped;

    public PhobosPlaceKindDef? Kind => PhobosPlaceKindDef.Of(kind);
    public bool Abandoned => left >= 0;
    public bool Shut => shut.Length > 0;
    /// <summary>Whether its town still opens it.</summary>
    public bool Opening => !Abandoned && stage.Length > 0;
    public bool AtWork => !Abandoned && !Shut && stage.Length == 0;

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
        Scribe_Values.Look(ref shut, "PhobosIndustryPlace_Shut", "");
        Scribe_Values.Look(ref holder, "PhobosIndustryPlace_Holder", "");
        Scribe_Values.Look(ref gave, "PhobosIndustryPlace_Gave", -1f);
        Scribe_Values.Look(ref could, "PhobosIndustryPlace_Could", -1f);
        Scribe_Values.Look(ref idle, "PhobosIndustryPlace_Idle");
        Scribe_Values.Look(ref stripped, "PhobosIndustryPlace_Stripped");
        // Left out while it has none, as nearly every place has.
        if (Scribe.mode != LoadSaveMode.Saving || stock != null) Scribe_Deep.Look(ref stock, "PhobosIndustryPlace_Stock");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        kind ??= "";
        family ??= "";
        digs ??= "";
        stage ??= "";
        was ??= "";
        why ??= "";
        shut ??= "";
        holder ??= "";
    }
}

/// <summary>
/// The last place a town closed or lost (D'thorga Industry 0.5.0; world industry IN5: a reason is kept on the town as well as told), one a town, for a year.
/// <b>Every key here is in saves: never rename one.</b>
/// </summary>
public sealed class ClosedPlace : IExposable
{
    /// <summary>The town's ID, as the game numbers world objects.</summary>
    public int town = -1;
    /// <summary>What it was ("steel mine") and why it closed, in the words told then.</summary>
    public string what = "", why = "";
    /// <summary>The game tick it closed.</summary>
    public int when;

    public void ExposeData()
    {
        Scribe_Values.Look(ref town, "PhobosIndustryClosed_Town", -1);
        Scribe_Values.Look(ref what, "PhobosIndustryClosed_What", "");
        Scribe_Values.Look(ref why, "PhobosIndustryClosed_Why", "");
        Scribe_Values.Look(ref when, "PhobosIndustryClosed_When");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        what ??= "";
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
    /// <summary>The tile is water, or ground nobody can stand on.</summary>
    BadGround,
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
/// towns near a colony. A town opens a place by its own choice (<see cref="OpenPlaceWorker"/>), which calls <see cref="Open"/>.
/// <para><b>A place goes by the land under it</b> (0.5.0; the owner, cards wi4-land and wi4-land-lost): each time whose land is whose is worked out, a place
/// passes to the town now holding its tile, or shuts until the peace, or until somebody holds it (<see cref="GoByTheLand"/>). <b>Nothing is judged before the
/// land is known</b>: after a load whose land is whose is not worked out yet, so <see cref="Open"/> refuses until it is, and no place shuts or moves.</para>
/// <para>Cost: nothing per tick and nothing per frame. A lookup by tile or town when asked. Opening a place looks once at every place (40 by default)
/// and every colony home; the land worked out again, at most once a game hour and only when a town changed, reads one tile a place. Saved: about 16 short
/// values a place, and four for each town that lost one within the year.</para>
/// </summary>
public sealed class GameComponent_PhobosIndustryPlaces : GameComponent
{
    List<IndustryPlace> places = new();
    // How many places made way for better ones in which quadrum, so that at most a few do in any one.
    int closedQuadrum = -1, closedCount;
    // The last place each town closed or lost, for a year.
    List<ClosedPlace> closed = new();

    // The places by tile and by town, and their marks on the world map by tile. Not saved: worked out again from the places after a load.
    readonly Dictionary<int, IndustryPlace> byTile = new();
    readonly Dictionary<int, List<IndustryPlace>> byTown = new();
    readonly Dictionary<int, WorldObject_PhobosIndustryPlace> marks = new();
    // Whether this game came from a save, for the note that every place is back. Not saved.
    bool loaded;

    public GameComponent_PhobosIndustryPlaces(Game game) => PlaceScores.NewGame();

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
    /// Whether a place of <paramref name="kind"/> worth <paramref name="score"/> may be opened for a town on a tile now: the land, the tile and the cap, asked in that order. Changes
    /// nothing, so a town's choice asks it before it pays; <paramref name="room"/> says which place would make way. <paramref name="lack"/> as for
    /// <see cref="Open"/>.
    /// </summary>
    public PlaceRefusal May(PhobosPlaceKindDef kind, Settlement town, PlanetTile tile, double score, Func<IndustryPlace, double>? lack, out PlaceRoomFor room)
    {
        room = default;
        if (Cap <= 0) return PlaceRefusal.CapNone;
        if (!Territory.On) return PlaceRefusal.NoLand;
        if (Territory.WorkedOutAt < 0) return PlaceRefusal.LandNotKnown;
        if (tile.Layer != Find.WorldGrid.Surface || Territory.TownAt(tile) != town) return PlaceRefusal.NotItsLand;
        if (Territory.Occupied(tile)) return PlaceRefusal.HeldUntilPeace;
        if (!Territory.IsLand(tile)) return PlaceRefusal.BadGround;
        IndustryPlace? takesOver = TakesOver(kind, town, tile);
        if (takesOver == null && (byTile.ContainsKey(tile.tileId) || Find.WorldObjects.AnyWorldObjectAt(tile))) return PlaceRefusal.Taken;
        IndustryPlaceFigures f = PhobosPlaceKindDef.F;
        List<PlanetTile> homes = Homes();
        var standing = new List<PlaceStanding>(places.Count);
        foreach (IndustryPlace each in places.Where(each => each != takesOver))
            standing.Add(new PlaceStanding(each.tile, Near(TownOf(each), homes, f),
                IndustryPlaceRule.Standing(each.ground, IndustryPlaceRule.Depth(each.deposit, each.worked, f), lack?.Invoke(each) ?? 1.0), each.Abandoned, each.kind));
        room = IndustryPlaceRule.Room(Cap, standing, Near(town, homes, f), score, Quadrum == closedQuadrum ? closedCount : 0, f, kind.defName);
        return room.Room switch
        {
            PlaceRoom.None => PlaceRefusal.CapNone,
            PlaceRoom.NotBetter => PlaceRefusal.NotBetter,
            PlaceRoom.ClosedEnough => PlaceRefusal.ClosedEnough,
            _ => PlaceRefusal.None,
        };
    }

    /// <summary>
    /// What is left of a place on a tile, where a town would take it over for one of its own (0.10.0; the owner, card wi4-wasters: wasters "take what lies on
    /// their own land"): its people have left it, nobody has stripped it, and the town leans to the kind. Null for any other tile.
    /// </summary>
    public IndustryPlace? TakesOver(PhobosPlaceKindDef kind, Settlement town, PlanetTile tile)
    {
        if (At(tile.tileId) is not { Abandoned: true } left || kind.LeanOf(town.Faction?.def) <= 1.0 || PlaceTrade.LeftNow(left) <= 0.0) return null;
        foreach (WorldObject each in Find.WorldObjects.ObjectsAt(tile))
            if (each is not WorldObject_PhobosIndustryPlace) return null;
        return left;
    }

    static int Quadrum => Find.TickManager.TicksGame / GenDate.TicksPerQuadrum;

    /// <summary>
    /// Opens a place of <paramref name="kind"/> for <paramref name="town"/> on <paramref name="tile"/>, where the land, the tile and the cap allow it.
    /// <paramref name="site"/> is the rule's answer for the tile (its family, ground and score); <paramref name="stage"/> the key of the stage it starts
    /// at, empty for one at work at once; <paramref name="lack"/> how short a standing place's town is of its family now, 0 to 1 (null: every place counts
    /// in full), by which the weakest is found.
    /// </summary>
    public PlaceOpened Open(PhobosPlaceKindDef kind, Settlement town, PlanetTile tile, PlaceSite site, string why, string stage = "", Func<IndustryPlace, double>? lack = null,
        string how = "town")
    {
        PlaceRefusal refusal = May(kind, town, tile, site.Score, lack, out PlaceRoomFor room);
        if (refusal != PlaceRefusal.None) return new PlaceOpened(null, refusal, null);
        if (Quadrum != closedQuadrum) (closedQuadrum, closedCount) = (Quadrum, 0);
        int now = Find.TickManager.TicksGame;
        var place = new IndustryPlace
        {
            kind = kind.defName, tile = tile.tileId, town = town.ID, family = site.Family, ground = (float)site.Ground, digs = Digs(kind, tile, site.Family),
            stage = stage, stageSince = now, founded = now, deposit = IndustryPlaceRule.Deposit(kind.Figures, site.Ground), why = why.Replace('\n', ' '),
            holder = HolderKey(Territory.HolderIdAt(tile)),
        };
        string? madeWay = null;
        IndustryPlace? takenOver = TakesOver(kind, town, tile);
        if (takenOver != null) Remove(takenOver);
        if (room.Room == PlaceRoom.MakesWay && At(room.Closes) is { } weakest)
        {
            madeWay = PlaceWords.Name(weakest);
            closedCount++;
            PlaceWords.MadeWay(weakest, place, Cap);
            if (!weakest.Abandoned) Remember(weakest, "PhobosIndustry_PlaceWhyMadeWay".Translate(PlaceWords.Name(place).Named("BETTER")).Resolve());
            Remove(weakest);
        }
        Add(place);
        Mark(place);
        Redraw();
        GameComponent_PhobosSmoke.Founded(place, tile);
        if (Seen.Wants("industry.place-founded", null, how))
            Seen.Note("industry.place-founded", null, PlaceWords.Name(place) + (why.Length > 0 ? ": " + why : ""), how, new[]
            {
                new KeyValuePair<string, double>("places", places.Count),
                new KeyValuePair<string, double>("cap", Cap),
                new KeyValuePair<string, double>("ground", place.ground),
            });
        if (how == "town" && kind.LeanOf(town.Faction?.def) is > 1.0 and var lean && Seen.Wants("industry.wasters-yard", null, takenOver != null ? "taken over" : "own ground"))
            Seen.Note("industry.wasters-yard", null, PlaceWords.Name(place) + (takenOver != null ? " in place of an " + PlaceWords.What(takenOver) : ""), takenOver != null ? "taken over" : "own ground",
                new[] { new KeyValuePair<string, double>("lean", lean), new KeyValuePair<string, double>("ground", place.ground) });
        return new PlaceOpened(place, PlaceRefusal.None, madeWay);
    }

    /// <summary>Closes a place: it and its mark are gone, and its tile may hold another.</summary>
    public void Close(IndustryPlace place)
    {
        Remove(place);
        Redraw();
    }

    /// <summary>A place its town has finished opening: it is at work from now, and told.</summary>
    public void Finish(IndustryPlace place)
    {
        (place.stage, place.stageSince) = ("", Find.TickManager.TicksGame);
        if (TownOf(place) is { } town) PlaceWords.Opened(town, place);
    }

    /// <summary>A place given up before it was open: gone, with why kept on its town. What was paid for it is spent.</summary>
    public void Drop(IndustryPlace place, string why)
    {
        Remember(place, why);
        Close(place);
    }

    // ---- What they give (piece 5) ----

    /// <summary>
    /// What each place moved of its town's output in the quadrum just worked out, kept for what is said of it and for the save (0.6.0). The sums themselves
    /// are D'thorga Signals and Society's (<see cref="IndustryPlaces.Ran"/>); a place that did not work keeps no figure.
    /// </summary>
    internal void Ran(IReadOnlyDictionary<int, IReadOnlyList<PlaceRun>> runs)
    {
        double given = 0.0, asked = 0.0;
        int working = 0;
        foreach (IndustryPlace place in places.ToList())
        {
            if (place.Abandoned)
            {
                Weather(place);
                continue;
            }
            // Where nobody's land is kept, the land's own signal never comes, so a town that is gone is found here (GoByTheLand).
            if (!Territory.On && TownOf(place) == null)
            {
                Abandon(place, "PhobosIndustry_PlaceWhyFallen".Translate().Resolve(), "fallen");
                continue;
            }
            PlaceRun? run = null;
            if (place.AtWork && runs.TryGetValue(place.town, out IReadOnlyList<PlaceRun>? did))
                foreach (PlaceRun one in did)
                    if (one.Tile == place.tile && one.Asked > 0.0) run = one;
            (place.gave, place.could) = run is { } so ? ((float)so.Moved, (float)so.Asked) : (-1f, -1f);
            if (run is not { } ran) continue;
            working++;
            given += ran.Moved;
            asked += ran.Asked;
            place.idle = IndustryPlaceRule.Idle(ran, PhobosPlaceKindDef.F) ? place.idle + 1 : 0;
            Work(place, 1);
        }
        if (working > 0 && Seen.Wants("industry.place-sums"))
            Seen.Note("industry.place-sums", null, working + " places", null, new[]
            {
                new KeyValuePair<string, double>("places", working), new KeyValuePair<string, double>("gave", given), new KeyValuePair<string, double>("could", asked),
            });
    }

    // ---- Running down, and what is left (piece 6; world industry IN29, IN30, IN32) ----

    /// <summary>
    /// Quadrums of work go out of a place's ground. Its town is warned once as the last year begins (the owner, IN29), and a place worked out is abandoned.
    /// A kind that never runs out has no deposit, and is left alone.
    /// </summary>
    internal void Work(IndustryPlace place, int quadrums)
    {
        if (place.deposit <= 0 || place.Abandoned) return;
        IndustryPlaceFigures f = PhobosPlaceKindDef.F;
        bool warned = IndustryPlaceRule.Warns(place.deposit, place.worked, f);
        place.worked = Math.Min(place.deposit, place.worked + quadrums);
        if (IndustryPlaceRule.WorkedOut(place.deposit, place.worked)) Abandon(place, "PhobosIndustry_PlaceWhyWorkedOut".Translate().Resolve(), "worked out");
        else if (!warned && IndustryPlaceRule.Warns(place.deposit, place.worked, f)) PlaceWords.RunsDown(place);
    }

    /// <summary>
    /// A place's people leave it: told with why, and kept on its town. It becomes the abandoned kind its Def names, which stands for a while and then is gone; a
    /// kind that names none leaves nothing.
    /// </summary>
    /// <param name="how">Which case it is, for the note: "worked out", "by itself" or "fallen".</param>
    public void Abandon(IndustryPlace place, string why, string how)
    {
        if (place.Abandoned) return;
        PlaceWords.Left(place, why, how);
        Remember(place, why);
        if (place.Kind?.leaves is not { } leaves)
        {
            Close(place);
            return;
        }
        (place.was, place.kind, place.why) = (place.kind, leaves.defName, why);
        // They take their goods with them.
        place.stock?.Things.ClearAndDestroyContents();
        place.stock = null;
        (place.left, place.stage, place.shut, place.gave, place.could, place.idle) = (Find.TickManager.TicksGame, "", "", -1f, -1f, 0);
        MarkOf(place)?.SetFaction(null);
        Redraw();
    }

    /// <summary>What is left of a place stands for as long as its kind says (a year; the owner, IN32), and then is gone without a word.</summary>
    internal bool Weather(IndustryPlace place)
    {
        if (!place.Abandoned || Find.TickManager.TicksGame - place.left < (place.Kind?.years.max ?? 0f) * GenDate.TicksPerYear) return false;
        if (Seen.Wants("industry.place-run-down", null, "gone")) Seen.Note("industry.place-run-down", null, PlaceWords.Name(place), "gone");
        Close(place);
        return true;
    }

    void Remember(IndustryPlace place, string why)
    {
        int now = Find.TickManager.TicksGame;
        closed.RemoveAll(each => each.town == place.town || now - each.when > GenDate.TicksPerYear);
        if (place.town >= 0) closed.Add(new ClosedPlace { town = place.town, what = PlaceWords.What(place), why = why, when = now });
    }

    /// <summary>The last place a town closed or lost within the year, or null.</summary>
    public ClosedPlace? LastClosed(int town) => closed.Find(each => each.town == town && Find.TickManager.TicksGame - each.when <= GenDate.TicksPerYear);

    // ---- The land under them (the owner, cards wi4-land and wi4-land-lost) ----

    static string HolderKey(int holder) => holder < 0 ? "" : "Faction_" + holder.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Every place set right by whose land is whose, each time that is worked out, the first after a load among them (<see cref="Territory.WorkedOut"/>):
    /// what becomes of each is <see cref="IndustryPlaceRule.LandUnder"/>'s. One still being opened does not outlive its land.
    /// </summary>
    internal void GoByTheLand()
    {
        if (places.Count == 0 || Territory.WorkedOutAt < 0 || Find.WorldGrid?.Surface is not { } surface) return;
        foreach (IndustryPlace place in places.ToList())
        {
            if (place.Abandoned || place.tile < 0 || place.tile >= surface.TilesCount) continue;
            var tile = new PlanetTile(place.tile, surface);
            int holder = Territory.HolderIdAt(tile);
            Settlement? town = TownOf(place);
            int own = town == null ? TerritoryMap.Nobody : TownHolders.Of(town)?.loadID ?? TerritoryMap.Nobody;
            PlaceLand land = IndustryPlaceRule.LandUnder(holder, Territory.Occupied(tile), Territory.FactionOfHolder(holder) is { IsPlayer: true }, own);
            // An outpost's or a home's land has no town to pass a place to.
            Settlement? next = land == PlaceLand.Passes ? Territory.TownAt(tile) as Settlement : null;
            if (land == PlaceLand.Passes && next == null) land = PlaceLand.Nobodys;
            // Its town has fallen, and no other town holds the land to take it over: its people leave (piece 6).
            if (town == null && !place.Opening && (land is PlaceLand.Nobodys or PlaceLand.Colonys))
            {
                Abandon(place, "PhobosIndustry_PlaceWhyFallen".Translate().Resolve(), "fallen");
                continue;
            }
            // Its work is gone from the town's ledger, as when the choice that opens its kind was taken out: nobody would ever finish it.
            bool left = place.Opening && !BeingOpened(place);
            if (left || place.Opening && land != PlaceLand.Kept)
            {
                if (!left) PlaceWords.LandMoved(place, town, null, land, "dropped");
                Drop(place, left ? "PhobosIndustry_PlaceWhyStopped".Translate().Resolve() : "PhobosIndustry_PlaceWhyLand".Translate().Resolve());
                continue;
            }
            place.holder = HolderKey(holder);
            switch (land)
            {
                case PlaceLand.Kept when place.Shut:
                    string was = place.shut;
                    place.shut = "";
                    PlaceWords.LandMoved(place, town, null, land, was == nameof(PlaceLand.Nobodys) ? "" : "open again");
                    break;
                case PlaceLand.Passes:
                    PlaceWords.LandMoved(place, town, next, land, "passed");
                    if (town != null) Remember(place, "PhobosIndustry_PlaceWhyPassed".Translate(next!.Label.Named("TOWN")).Resolve());
                    place.shut = "";
                    Pass(place, next!);
                    break;
                case PlaceLand.Held or PlaceLand.Nobodys or PlaceLand.Colonys when place.shut != land.ToString():
                    place.shut = land.ToString();
                    PlaceWords.LandMoved(place, town, null, land, land == PlaceLand.Nobodys ? "" : "shut");
                    break;
            }
            if (MarkOf(place) is { } mark && TownOf(place)?.Faction is { } faction && mark.Faction != faction) mark.SetFaction(faction);
        }
    }

    static bool BeingOpened(IndustryPlace place) => GameComponent_PhobosInitiatives.Current?.BookOf(place.town)?.work is { } work
        && work.Def?.Worker is OpenPlaceWorker && work.subject == place.tile.ToString(CultureInfo.InvariantCulture);

    void Pass(IndustryPlace place, Settlement town)
    {
        if (byTown.TryGetValue(place.town, out List<IndustryPlace>? had) && had.Remove(place) && had.Count == 0) byTown.Remove(place.town);
        place.town = town.ID;
        if (!byTown.TryGetValue(place.town, out had)) byTown[place.town] = had = new List<IndustryPlace>();
        had.Add(place);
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
        place.stock?.Things.ClearAndDestroyContents();
        place.stock = null;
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
        if (!place.Abandoned && TownOf(place)?.Faction is { } faction) mark.SetFaction(faction);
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
        Scribe_Collections.Look(ref closed, "PhobosIndustryPlaces_Closed", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        loaded = true;
        places ??= new List<IndustryPlace>();
        closed ??= new List<ClosedPlace>();
        closed.RemoveAll(static each => each == null || each.town < 0);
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
    /// <summary>What a place is as a trader, in the game's trade window.</summary>
    public static TraderKindDef PhobosIndustry_PlaceTrader = null!;
    /// <summary>Sitting over an estimate of the ground at a research bench (0.23.0).</summary>
    public static JobDef PhobosIndustry_EstimateGround = null!;

    static IndustryDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(IndustryDefOf));
}

/// <summary>Registers the book with the Framework at start-up, so others ask for places without naming this mod, and has it hear of land that moves.</summary>
[StaticConstructorOnStartup]
static class PlacesStartup
{
    static PlacesStartup()
    {
        IndustryPlaces.Register(new PlacesKeeper());
        Territory.WorkedOut += static () => GameComponent_PhobosIndustryPlaces.Current?.GoByTheLand();
    }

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

        public IndustryPlaceFigures Figures => PhobosPlaceKindDef.F;

        public void Ran(int quadrum, IReadOnlyDictionary<int, IReadOnlyList<PlaceRun>> runs) => GameComponent_PhobosIndustryPlaces.Current?.Ran(runs);

        // A place being built, shut, abandoned, or standing where nobody's land is kept gives nothing.
        static PlaceAt? As(IndustryPlace place) => place.Kind is { } kind
            ? new PlaceAt(kind.Figures, place.tile, place.family, place.ground, place.deposit, place.worked, place.AtWork && Territory.On ? 1.0 : 0.0) : null;
    }
}
