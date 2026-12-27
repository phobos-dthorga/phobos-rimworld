using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Places;

/// <summary>
/// Dev actions for places (D'thorga Industry 0.3.0 and 0.4.0): what the selected tile's ground would suit; opening a place there for the town whose land it
/// is, through the same call a town's choice makes, so the land, the tile and the cap are all asked; and every place standing, in the log.
/// </summary>
public static class PlaceDebugActions
{
    [DebugAction(DebugCategory.Name, "Industry: what places would suit the selected tile", allowedGameStates = AllowedGameStates.Playing)]
    public static void PlacesHere()
    {
        PlanetTile tile = Find.WorldSelector?.SelectedTile ?? PlanetTile.Invalid;
        if (!tile.Valid && Find.CurrentMap != null) tile = Find.CurrentMap.Tile;
        IReadOnlyDictionary<string, double>? yields = tile.Valid ? PlaceGround.Of(tile) : null;
        if (yields == null)
        {
            Log.Message(IndustryMod.LogPrefix + " Select a tile with ground on the world map first, or look at a map.");
            return;
        }
        var text = new StringBuilder();
        text.AppendLine($"{IndustryMod.LogPrefix} Tile {tile} gives: " + string.Join(", ", yields.OrderByDescending(static one => one.Value).Select(static one => $"{one.Key} {one.Value:0.00}")));
        // The tile itself, as if its town stood on it and everybody were equally short of everything.
        var land = new[] { new PlaceTile(0, 0, yields) };
        foreach (PhobosPlaceKindDef kind in PhobosPlaceKindDef.Opened)
        {
            PlaceSite site = IndustryPlaceRule.Site(kind.Figures, land, PhobosPlaceKindDef.F);
            int quadrums = IndustryPlaceRule.Deposit(kind.Figures, site.Ground);
            text.AppendLine($"  {kind.LabelCap}: " + (site.Why != PlaceSiting.Found ? "no, " + site.Why
                : $"yes, for {site.Family}, ground {site.Ground:0.00}, {(quadrums == 0 ? "never runs out" : $"{quadrums} quadrums of work")}"));
        }
        Log.Message(text.ToString().TrimEnd());
    }

    static PlanetTile Selected()
    {
        PlanetTile tile = Find.WorldSelector?.SelectedTile ?? PlanetTile.Invalid;
        if (!tile.Valid && Find.WorldSelector?.SingleSelectedObject is { } selected) tile = selected.Tile;
        return tile;
    }

    static string Plain(PlaceRefusal refusal) => refusal switch
    {
        PlaceRefusal.CapNone => "the setting Places on the world map allows none (it is 0, or leaves a far town no spot)",
        PlaceRefusal.NoLand => "no land is kept in this game (Factions hold land is off, or stands down for another mod)",
        PlaceRefusal.LandNotKnown => "whose land is whose is not worked out yet since the load: try again in a moment",
        PlaceRefusal.NotItsLand => "the tile is not that town's own land",
        PlaceRefusal.BadGround => "the tile is water, or ground nobody can stand on",
        PlaceRefusal.HeldUntilPeace => "the town's land is held against it until the peace",
        PlaceRefusal.Taken => "something already stands on the tile",
        PlaceRefusal.NotBetter => "the world's places are at the cap, and this one is not a quarter better than the weakest",
        PlaceRefusal.ClosedEnough => "the world's places are at the cap, and enough have made way this quadrum",
        _ => refusal.ToString(),
    };

    [DebugAction(DebugCategory.Name, "Industry: open a place here", allowedGameStates = AllowedGameStates.Playing)]
    public static void OpenHere()
    {
        PlanetTile tile = Selected();
        if (!tile.Valid || PlaceGround.Of(tile) is not { } yields)
        {
            Log.Message(IndustryMod.LogPrefix + " Select a tile with ground on the world map first.");
            return;
        }
        if (Territory.WorkedOutAt < 0 || Territory.TownAt(tile) is not Settlement town)
        {
            Log.Message(IndustryMod.LogPrefix + (Territory.On && Territory.WorkedOutAt < 0 ? " Whose land is whose is not worked out yet: try again in a moment."
                : " That tile is no town's own land, so no place may stand there."));
            return;
        }
        if (GameComponent_PhobosIndustryPlaces.Current is not { } book) return;
        // The tile alone, at its real distance from its town, with everybody equally short of everything: the ground decides.
        var land = new[] { new PlaceTile(tile.tileId, (int)System.Math.Round(WorldPlaces.TilesApart(town.Tile, tile)), yields) };
        var menu = new List<FloatMenuOption>();
        foreach (PhobosPlaceKindDef kind in PhobosPlaceKindDef.Opened)
        {
            PlaceSite site = IndustryPlaceRule.Site(kind.Figures, land, PhobosPlaceKindDef.F);
            if (site.Why != PlaceSiting.Found)
            {
                menu.Add(new FloatMenuOption($"{kind.LabelCap}: no, {site.Why}", null));
                continue;
            }
            menu.Add(new FloatMenuOption($"{kind.LabelCap} for {town.Label}: {site.Family}, ground {site.Ground:0.00}", () =>
            {
                PlaceOpened opened = book.Open(kind, town, tile, site, "", how: "dev");
                Log.Message(IndustryMod.LogPrefix + (opened.Place is { } place
                    ? $" Opened {PlaceWords.Name(place)} on tile {tile}" + (opened.MadeWay is { } gone ? $"; {gone} made way for it." : ".")
                      + (place.Kind is { Picture: null } ? " Its kind has no picture yet, so its mark draws nothing: select its tile to read it." : "")
                    : " No place opened: " + Plain(opened.Refusal) + "."));
            }));
        }
        Find.WindowStack.Add(new FloatMenu(menu));
    }

    /// <summary>A year goes by for the place on the selected tile, through the same call a quadrum makes: a mine's ground, or what is left of one.</summary>
    [DebugAction(DebugCategory.Name, "Industry: age this place a year", allowedGameStates = AllowedGameStates.Playing)]
    public static void AgePlace()
    {
        PlanetTile tile = Selected();
        if (!tile.Valid || GameComponent_PhobosIndustryPlaces.Current is not { } book || book.At(tile.tileId) is not { } place)
        {
            Log.Message(IndustryMod.LogPrefix + " Select a tile with a place on it first.");
            return;
        }
        string name = PlaceWords.Name(place);
        if (place.Abandoned)
        {
            // Not below 0: that would mean it is worked.
            place.left = System.Math.Max(0, place.left - GenDate.TicksPerYear);
            Log.Message($"{IndustryMod.LogPrefix} A year goes by for {name}: " + (book.Weather(place) ? "it is gone." : "it still stands."));
            return;
        }
        if (place.deposit <= 0)
        {
            Log.Message($"{IndustryMod.LogPrefix} {name} never runs out.");
            return;
        }
        book.Work(place, IndustryPlaceRule.QuadrumsPerYear);
        Log.Message($"{IndustryMod.LogPrefix} A year goes by for {name}: {place.worked} of {place.deposit} quadrums worked" + (place.Abandoned ? ", and its people have left." : "."));
    }

    /// <summary>The place on the selected tile has goods to sell, as after a good quadrum: what it gave is set, and its stock is made anew when next asked for.</summary>
    [DebugAction(DebugCategory.Name, "Industry: give this place goods to sell", allowedGameStates = AllowedGameStates.Playing)]
    public static void StockPlace()
    {
        PlanetTile tile = Selected();
        if (!tile.Valid || GameComponent_PhobosIndustryPlaces.Current?.At(tile.tileId) is not { Abandoned: false } place)
        {
            Log.Message(IndustryMod.LogPrefix + " Select a tile with a place at work on it first.");
            return;
        }
        (place.gave, place.could) = (600f, 600f);
        place.stock?.Things.ClearAndDestroyContents();
        place.stock = null;
        Log.Message($"{IndustryMod.LogPrefix} {PlaceWords.Name(place)} has goods worth 600 silver to sell" + (PlaceTrade.State(place) is { } why ? ", but: " + why : "."));
    }

    [DebugAction(DebugCategory.Name, "Industry: survey the selected tile", allowedGameStates = AllowedGameStates.Playing)]
    public static void SurveyHere()
    {
        PlanetTile tile = Selected();
        bool done = tile.Valid && GameComponent_PhobosGroundSurveys.Current?.Add(tile, GroundSurveyWay.OnFoot) == true;
        Log.Message(IndustryMod.LogPrefix + (done ? $" Tile {tile} is surveyed." : " Nothing surveyed: select a land tile that is not surveyed yet."));
    }

    static bool At(PlanetTile tile, SmokeSource source) => tile.Valid && source.Tile == tile;

    /// <summary>What the work on the selected tile puts out, a quadrum of it at once, through the call each quadrum makes.</summary>
    [DebugAction(DebugCategory.Name, "Industry: a quadrum's smoke from here", allowedGameStates = AllowedGameStates.Playing)]
    public static void SmokeHere()
    {
        PlanetTile tile = Selected();
        SmokeSource source = GameComponent_PhobosSmoke.Sources(static _ => true).FirstOrDefault(each => At(tile, each));
        if (source.Key == null || GameComponent_PhobosSmoke.Current is not { } smoke || GameComponent_PhobosSmoke.Level <= 0.0)
        {
            Log.Message(IndustryMod.LogPrefix + (GameComponent_PhobosSmoke.Level <= 0.0 ? " The setting Halls and places pollute is off."
                : " Nothing smokes there: select a town with halls, or a place at work, once a quadrum has gone by for it."));
            return;
        }
        smoke.Fall(source);
        Log.Message($"{IndustryMod.LogPrefix} {source.Name}: {source.Smoke * GameComponent_PhobosSmoke.Level:0.0000} of a tile's pollution, {source.MetalsShare:P0} of it metals, wind from "
            + $"{GroundSheets.WindFrom(tile):0}°. The tile is {Find.WorldGrid[tile].pollution:P2} polluted, {smoke.On(tile).All:P2} of it ours, costing {IndustryPlaceRule.HarvestLost(smoke.On(tile)):P1} of its harvest.");
    }

    [DebugAction(DebugCategory.Name, "Industry: list smoke", allowedGameStates = AllowedGameStates.Playing)]
    public static void ListSmoke()
    {
        if (GameComponent_PhobosSmoke.Current is not { } smoke) return;
        var text = new StringBuilder();
        text.AppendLine($"{IndustryMod.LogPrefix} Our smoke lies on {smoke.All.Count} tiles; {GameComponent_PhobosSmoke.Sources(static _ => true).Count()} towns and places smoke now. The most, soot and metals:");
        foreach (KeyValuePair<int, PlaceSmoke> one in smoke.All.OrderByDescending(static one => one.Value.All).Take(20))
            text.AppendLine($"  tile {one.Key}: {one.Value.Soot:P2} and {one.Value.Metals:P2}");
        Log.Message(text.ToString().TrimEnd());
    }

    [DebugAction(DebugCategory.Name, "Industry: list places", allowedGameStates = AllowedGameStates.Playing)]
    public static void ListPlaces()
    {
        if (GameComponent_PhobosIndustryPlaces.Current is not { } book) return;
        IndustryPlaceFigures f = PhobosPlaceKindDef.F;
        int cap = GameComponent_PhobosIndustryPlaces.Cap;
        var text = new StringBuilder();
        text.AppendLine($"{IndustryMod.LogPrefix} {book.All.Count} places of {cap} allowed, {IndustryPlaceRule.Kept(cap, f)} of those kept for towns within {f.nearTiles} tiles of a colony home."
            + (Territory.WorkedOutAt < 0 ? " Whose land is whose is not worked out yet." : ""));
        foreach (IndustryPlace place in book.All)
            text.AppendLine($"  {PlaceWords.Name(place)} (tile {place.tile}, {place.kind}): {(place.Abandoned ? "abandoned" : place.stage.Length > 0 ? "stage " + place.stage : place.Shut ? "shut, " + place.shut : "at work")}, for {place.family}, "
                + $"ground {place.ground:0.00}, {(place.deposit > 0 ? place.worked + " of " + place.deposit + " quadrums worked" : "never runs out")}, "
                + $"worth {IndustryPlaceRule.Standing(place.ground, IndustryPlaceRule.Depth(place.deposit, place.worked, f), PlaceScores.LackNow(place)):0.00}, {(GameComponent_PhobosIndustryPlaces.Near(place) ? "near" : "far")}"
                + (book.MarkOf(place) == null ? ", NO MARK" : "") + (place.Kind is { Picture: null } ? ", no picture" : ""));
        Log.Message(text.ToString().TrimEnd());
    }
}
