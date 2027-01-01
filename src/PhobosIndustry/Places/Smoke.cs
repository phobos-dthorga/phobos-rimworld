using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Initiatives;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Halls;
using Phobos.Industry.Pits;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Places;

/// <summary>A work that smokes: a place, or a town's halls together. Its key ("p" or "t", then its number) names it in a save.</summary>
readonly record struct SmokeSource(string Key, PlanetTile Tile, string Name, double Smoke, double MetalsShare);

/// <summary>
/// Smoke from halls and places (D'thorga Industry 0.9.0; world industry IN42, IN43 and IN45; piece 8 of docs/development/world-industry-slice-4.md): once a
/// quadrum each town's halls and each place put part of a tile's pollution on their own tile and those downwind, by the work they did. It is the game's own
/// world pollution, so harvests, land quality and noxious haze read it as they always have. Our soot fades and our metals stay (the owner, card
/// wi4-smoke-fades): two figures a tile are kept for it, and what is not ours is never cleaned.
/// <para><b>A tile with a map of the colony's</b>: a letter names the source a quadrum before its smoke falls there, and then it goes on the map itself,
/// for the map's own total is what the game writes over the tile. What is on a map is the colony's to clean, so none of it is kept here.</para>
/// <para><b>Cost</b>: a look at the hour on each tick. Once a game hour, the towns, places and tiles whose turn of the quadrum it is: a tile's sums and the
/// world map's pollution layer told, for some seven tiles an hour in a full world. <b>Saved</b>: one line, about 14 bytes a tile. Every key here is in
/// saves: never rename one.</para>
/// </summary>
public sealed class GameComponent_PhobosSmoke : GameComponent
{
    const int HoursPerQuadrum = GenDate.TicksPerQuadrum / GenDate.TicksPerHour;

    // Our smoke by surface tile. Saved as one line of text.
    Dictionary<int, PlaceSmoke> on = new();
    // Which sources a home was warned of, as "source>home tile".
    HashSet<string> warned = new();

    // Room for a tile's neighbours while they are asked for. Not saved.
    readonly List<PlanetTile> around = new();

    public GameComponent_PhobosSmoke(Game game) { }

    public static GameComponent_PhobosSmoke? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosSmoke>();

    /// <summary>How many times the light smoke of the Defs is given now, by the setting "Halls and places pollute"; 0 for none.</summary>
    public static double Level => IndustryMod.Settings.pollute switch
    {
        SmokeLevel.Off => 0.0,
        SmokeLevel.Machines => Math.Max(0.0, PhobosPlaceKindDef.F.smokeAsMachines),
        _ => 1.0,
    };

    /// <summary>Our smoke on a tile, held to what the tile has now.</summary>
    public PlaceSmoke On(PlanetTile tile) => tile.Valid && tile.Layer == Find.WorldGrid.Surface && on.TryGetValue(tile.tileId, out PlaceSmoke ours)
        ? IndustryPlaceRule.Held(ours, Find.WorldGrid[tile].pollution) : default;

    /// <summary>Every tile our smoke lies on, with how much.</summary>
    public IReadOnlyDictionary<int, PlaceSmoke> All => on;

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % GenDate.TicksPerHour != 0) return;
        int hour = now / GenDate.TicksPerHour % HoursPerQuadrum;
        foreach (int tile in on.Keys.Where(tile => tile % HoursPerQuadrum == hour).ToList()) Fade(tile);
        if (Level <= 0.0 || !WorldIndustry.Enabled) return;
        foreach (SmokeSource source in Sources(id => id % HoursPerQuadrum == hour).ToList()) Fall(source);
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && map.Tile.Valid && map.Tile.Layer == Find.WorldGrid.Surface && map.Tile.tileId % HoursPerQuadrum == hour) OfHome(map);
    }

    // ---- What smokes ----

    /// <summary>The works that smoked in the quadrum last worked out, of the towns and tiles whose number <paramref name="which"/> takes.</summary>
    internal static IEnumerable<SmokeSource> Sources(Func<int, bool> which)
    {
        PlanetLayer surface = Find.WorldGrid.Surface;
        if (GameComponent_PhobosHalls.Current is { } halls)
            foreach (int id in halls.Towns)
                if (which(id) && Find.WorldObjects.Settlements.Find(each => each.ID == id) is { } town && town.Tile.Layer == surface && OfHalls(town, halls) is { } source) yield return source;
        if (GameComponent_PhobosIndustryPlaces.Current is { } places)
            foreach (IndustryPlace place in places.All)
                if (place.tile >= 0 && place.tile < surface.TilesCount && which(place.tile) && OfPlace(place, surface) is { } source) yield return source;
        // What the colony itself burns beside its pits (0.13.0): by the same rule as everybody's.
        foreach (WorldObject each in Find.WorldObjects.AllWorldObjects)
            if (each is WorldObject_PhobosPit { WorksSmoke: > 0.0 } pit && pit.Tile.Layer == surface && which(pit.Tile.tileId))
                yield return new SmokeSource(KeyOf(pit), pit.Tile, pit.Label, pit.WorksSmoke, 0.0);
            // A hall of its own, as a town's large one of the same kind, by how many work there (0.27.0; world industry IN59).
            else if (each is OwnHalls.WorldObject_PhobosHall { WorksSmoke: > 0.0, HallKind: { } own } hall && hall.Tile.Layer == surface && which(hall.Tile.tileId)
                && PhobosHallKindDef.Of(own.defName) is { } figures && figures.SmokeAt(HallSize.Large) * hall.WorksSmoke is > 0.0 and double smoke)
                yield return new SmokeSource(KeyOf(hall), hall.Tile, hall.Label, smoke, figures.MetalsShare);
    }

    static SmokeSource? OfHalls(Settlement town, GameComponent_PhobosHalls halls)
    {
        (double smoke, double metals) = IndustryPlaceRule.Together(halls.Of(town.ID).Select(static hall => PhobosHallKindDef.Of(hall.State.Kind) is { } kind
            ? (kind.SmokeAt(hall.State.Size), hall.State.LastMet ?? 0.0, kind.MetalsShare) : (0.0, 0.0, 0.0)));
        return smoke <= 0.0 ? null : new SmokeSource("t" + town.ID.ToString(CultureInfo.InvariantCulture), town.Tile,
            "PhobosIndustry_SmokeOfHalls".Translate(town.Label.Named("TOWN")).Resolve(), smoke, metals);
    }

    static SmokeSource? OfPlace(IndustryPlace place, PlanetLayer surface)
    {
        if (!place.AtWork || place.could <= 0f || place.Kind is not { smoke: > 0f } kind) return null;
        double metals = kind.Figures.Wants.FirstOrDefault(want => want.Family == place.family)?.MetalsShare ?? 0.0;
        (double smoke, double share) = IndustryPlaceRule.Together(new[] { ((double)kind.smoke, (double)(place.gave / place.could), metals) });
        return smoke <= 0.0 ? null : new SmokeSource(KeyOf(place), new PlanetTile(place.tile, surface), PlaceWords.Name(place), smoke, share);
    }

    /// <summary>A pit on fire puts out so much today, on its own tile and those downwind (0.14.0): a day at a time, for it may be out before its turn of the quadrum comes.</summary>
    internal void FallNow(WorldObject_PhobosPit pit, double amount)
    {
        if (Level <= 0.0 || amount <= 0.0 || pit.Tile.Layer != Find.WorldGrid.Surface) return;
        // The fire's own letter has said that smoke is coming.
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome) warned.Add(KeyOf(pit) + ">" + map.Tile.tileId.ToString(CultureInfo.InvariantCulture));
        Fall(new SmokeSource(KeyOf(pit), pit.Tile, pit.Label, amount, 0.0));
    }

    /// <summary>
    /// The smoke of a home's own works over the quadrum (0.19.0; tall-things.md, HM416): by the same wind and the same share kept as everybody's. The share its stacks
    /// lift clear of the home goes to the neighbours downwind with the rest.
    /// </summary>
    internal void OfHome(Map map)
    {
        if (Level <= 0.0 || Framework.Buildings.Plumes.HomeSmoke?.Take(map) is not (> 0.0, _) sent) return;
        var source = new SmokeSource("h" + map.Tile.tileId.ToString(CultureInfo.InvariantCulture), map.Tile, "PhobosIndustry_SmokeOfHome".Translate(map.Parent.Label.Named("HOME")).Resolve(), sent.Item1, 0.0);
        around.Clear();
        Find.WorldGrid.GetTileNeighbors(map.Tile, around);
        double wind = GroundSheets.WindFrom(map.Tile);
        var bearings = around.Select(tile => (double)Find.WorldGrid.GetHeadingFromTo(map.Tile, tile)).ToList();
        (double own, double[] parts) = IndustryPlaceRule.LiftedOff(IndustryPlaceRule.Drift(source.Smoke * Level, wind, bearings, PhobosPlaceKindDef.F), sent.Item2);
        Land(source, map.Tile, own);
        for (int i = 0; i < parts.Length; i++) if (parts[i] > 0.0) Land(source, around[i], parts[i]);
        if (Seen.Wants("industry.home-smoke")) Seen.Note("industry.home-smoke", null, map.Parent.Label, null, new[]
        {
            new KeyValuePair<string, double>("kept", own / Math.Max(1e-12, own + parts.Sum())), new KeyValuePair<string, double>("home", sent.Item2), new KeyValuePair<string, double>("carried", parts.Sum()),
        });
    }

    static string KeyOf(IndustryPlace place) => "p" + place.tile.ToString(CultureInfo.InvariantCulture);

    static string KeyOf(WorldObject own) => "w" + own.ID.ToString(CultureInfo.InvariantCulture);

    // ---- Where it goes ----

    /// <summary>A quadrum of a source's smoke, on its own tile and those downwind of it. What is blown out to sea, or onto ground that takes none, is gone.</summary>
    internal void Fall(SmokeSource source)
    {
        WorldGrid grid = Find.WorldGrid;
        around.Clear();
        grid.GetTileNeighbors(source.Tile, around);
        double wind = GroundSheets.WindFrom(source.Tile);
        var bearings = around.Select(tile => (double)grid.GetHeadingFromTo(source.Tile, tile)).ToList();
        (double own, double[] parts) = IndustryPlaceRule.Drift(source.Smoke * Level, wind, bearings, PhobosPlaceKindDef.F);
        double before = grid[source.Tile].pollution;
        Land(source, source.Tile, own);
        double carried = 0.0, widest = 0.0;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] <= 0.0) continue;
            carried += parts[i];
            widest = Math.Max(widest, Math.Abs(Mathf.DeltaAngle((float)bearings[i], (float)wind + 180f)));
            Land(source, around[i], parts[i]);
        }
        if (Seen.Wants("industry.place-smoke", null, "fell"))
            Seen.Note("industry.place-smoke", null, source.Name, "fell", new[]
            {
                new KeyValuePair<string, double>("kept", Math.Round(own / Math.Max(1e-12, own + carried), 3)), new KeyValuePair<string, double>("carried", carried), new KeyValuePair<string, double>("widest", widest),
                new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", grid[source.Tile].pollution),
            });
    }

    static bool TakesSmoke(Tile tile) => !tile.WaterCovered && tile.PrimaryBiome is { allowPollution: true };

    void Land(SmokeSource source, PlanetTile at, double amount)
    {
        Tile tile = Find.WorldGrid[at];
        if (amount <= 0.0 || !TakesSmoke(tile)) return;
        if (Verse.Current.Game.FindMap(at) is { } map && ModsConfig.BiotechActive)
        {
            // Somebody else's map, or one that is only visited, is left as it is: it is soon gone.
            if (map.IsPlayerHome) LandAtHome(source, map, amount);
            return;
        }
        PlaceSmoke had = On(at);
        Write(at, had, IndustryPlaceRule.Fall(had, amount, source.MetalsShare));
    }

    /// <summary>A quadrum of fading on one tile. A colony's map keeps what is on it until it is cleaned there.</summary>
    void Fade(int id)
    {
        if (id >= Find.WorldGrid.Surface.TilesCount)
        {
            on.Remove(id);
            return;
        }
        var at = new PlanetTile(id, Find.WorldGrid.Surface);
        if (Verse.Current.Game.FindMap(at) is { } map && ModsConfig.BiotechActive)
        {
            if (map.IsPlayerHome) on.Remove(id);
            return;
        }
        PlaceSmoke had = On(at);
        Write(at, had, IndustryPlaceRule.Fade(had, PhobosPlaceKindDef.F));
    }

    void Write(PlanetTile at, PlaceSmoke before, PlaceSmoke after)
    {
        Tile tile = Find.WorldGrid[at];
        (double now, PlaceSmoke ours) = IndustryPlaceRule.OnTile(tile.pollution, before, after);
        if (ours.All < SmokeBook.Least) on.Remove(at.tileId);
        else on[at.tileId] = ours;
        if (Mathf.Approximately(tile.pollution, (float)now)) return;
        tile.pollution = Mathf.Clamp01((float)now);
        Find.World.renderer.Notify_TilePollutionChanged(at);
    }

    /// <summary>A town has cleaned its ground: part of our soot and metals there is gone. Answers how much of the tile's pollution went.</summary>
    internal double CleanUp(PlanetTile at)
    {
        PlaceSmoke had = On(at);
        float before = Find.WorldGrid[at].pollution;
        Write(at, had, IndustryPlaceRule.CleanUp(had, PhobosPlaceKindDef.F));
        return before - Find.WorldGrid[at].pollution;
    }

    // ---- The colony's own land ----

    void LandAtHome(SmokeSource source, Map map, double amount)
    {
        string key = source.Key + ">" + map.Tile.tileId.ToString(CultureInfo.InvariantCulture);
        bool own = source.Tile == map.Tile;
        // The colony's own smoke comes down where its works stand, which their own panes say: no letter for it.
        if (!own && IndustryMod.Settings.smokeWarns && warned.Add(key))
        {
            SmokeWords.Coming(source, map);
            return;
        }
        // The share of the map's ground that takes pollution, in cells, from the side the smoke comes from. The game's own call for a map dirties its whole
        // figure again in new cells each time it is asked, so ours gives only what is added.
        List<IntVec3> ground = map.pollutionGrid.AllPollutableCells;
        int cells = Mathf.RoundToInt((float)amount * ground.Count), before = map.pollutionGrid.TotalPollution;
        if (cells <= 0 || (own ? BesideWorks(map, ground) : Edge(map, ground, Find.WorldGrid.GetHeadingFromTo(map.Tile, source.Tile))) is not { IsValid: true } root) return;
        PollutionUtility.GrowPollutionAt(root, map, cells, silent: true);
        if (Seen.Wants("industry.place-smoke", null, "at home"))
            Seen.Note("industry.place-smoke", null, source.Name, "at home", new[]
            {
                new KeyValuePair<string, double>("cells", map.pollutionGrid.TotalPollution - before), new KeyValuePair<string, double>("asked", cells),
            });
    }

    /// <summary>The ground nearest the works that smokes most, that can hold pollution.</summary>
    static IntVec3 BesideWorks(Map map, List<IntVec3> ground)
    {
        Framework.Buildings.IPhobosPlume? most = Framework.Buildings.Plumes.On(map).Where(static plume => plume.Works.Faction == Faction.OfPlayer).MaxByWithFallback(static plume => (float)plume!.RiseMetres);
        return most == null ? IntVec3.Invalid : Nearest(ground, most.Works.Position);
    }

    static IntVec3 Nearest(List<IntVec3> ground, IntVec3 to)
    {
        IntVec3 best = IntVec3.Invalid;
        int nearest = int.MaxValue;
        foreach (IntVec3 cell in ground)
        {
            int away = cell.DistanceToSquared(to);
            if (away < nearest) (best, nearest) = (cell, away);
        }
        return best;
    }

    /// <summary>The ground nearest the map's edge on a bearing that can hold pollution; not valid where the map has none.</summary>
    static IntVec3 Edge(Map map, List<IntVec3> ground, float bearing)
    {
        Vector3 way = Quaternion.AngleAxis(bearing, Vector3.up) * Vector3.forward;
        float reach = Math.Min(map.Size.x / 2f / Math.Max(0.001f, Math.Abs(way.x)), map.Size.z / 2f / Math.Max(0.001f, Math.Abs(way.z)));
        IntVec3 edge = (map.Center.ToVector3() + way * reach).ToIntVec3().ClampInsideMap(map);
        return Nearest(ground, edge);
    }

    /// <summary>A place that smokes was founded: said once by letter where a colony's home is near enough for the game to send noxious haze over its smoke.</summary>
    internal static void Founded(IndustryPlace place, PlanetTile tile)
    {
        if (!ModsConfig.BiotechActive || !IndustryMod.Settings.smokeWarns || Level <= 0.0 || place.Kind is not { smoke: > 0f }) return;
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && map.Tile.Valid && map.Tile.Layer == tile.Layer && WorldPlaces.TilesApart(map.Tile, tile) <= WorldPollutionUtility.NearbyPollutionTileRadius)
            {
                SmokeWords.Near(place, tile, map);
                return;
            }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        string line = "";
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            line = SmokeBook.ToText(on);
            // A source that is gone is forgotten, so another on its tile is told of afresh.
            var halls = new HashSet<string>((GameComponent_PhobosHalls.Current?.Towns ?? Array.Empty<int>()).Select(static id => "t" + id.ToString(CultureInfo.InvariantCulture))
                .Concat(Find.WorldObjects.AllWorldObjects.Where(static each => each is WorldObject_PhobosPit or OwnHalls.WorldObject_PhobosHall).Select(KeyOf)));
            warned.RemoveWhere(one => one.Split('>')[0] is var source && !halls.Contains(source)
                && (!int.TryParse(source.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int tile) || GameComponent_PhobosIndustryPlaces.Current?.At(tile) is not { Abandoned: false }));
        }
        Scribe_Values.Look(ref line, "PhobosIndustrySmoke_Tiles", "");
        Scribe_Collections.Look(ref warned, "PhobosIndustrySmoke_Warned", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            on = SmokeBook.Parse(line, out int dropped);
            if (dropped > 0) IndustryMod.Logger.Info(dropped + " tiles of smoke dropped at load: their part of the line does not read");
        }
        if (Scribe.mode == LoadSaveMode.PostLoadInit) warned ??= new HashSet<string>();
    }
}

/// <summary>What is said of smoke (0.9.0): the two letters, the Ledger's line and the clean-up's news. Words only.</summary>
static class SmokeWords
{
    /// <summary>From this share of its harvest up, a town's page says what its smoke costs it.</summary>
    const double WorthSaying = 0.01;

    static NamedArgument Way(Map from, PlanetTile to) => Find.WorldGrid.GetDirection8WayFromTo(from.Tile, to).LabelShort().Named("SIDE");
    static NamedArgument Home(Map map) => map.Parent.Label.Named("HOME");
    static NamedArgument Percent(double share) => ((float)share).ToStringPercent("F0").Named("SHARE");

    /// <summary>Smoke will fall on the colony's own land from the next quadrum on.</summary>
    public static void Coming(SmokeSource source, Map map)
    {
        string text = "PhobosIndustry_SmokeComingText".Translate(source.Name.Named("SOURCE"), Way(map, source.Tile), Home(map)).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosIndustry_SmokeComing".Translate(), text, LetterDefOf.NegativeEvent, new LookTargets(source.Tile));
        if (Seen.Wants("industry.place-smoke", null, "warned")) Seen.Note("industry.place-smoke", null, text, "warned");
    }

    /// <summary>A place that smokes is being opened near enough to a home for haze.</summary>
    public static void Near(IndustryPlace place, PlanetTile tile, Map map)
    {
        string text = "PhobosIndustry_SmokeNearText".Translate(PlaceWords.Name(place).Named("PLACE"), Way(map, tile), Home(map),
            Mathf.RoundToInt(WorldPlaces.TilesApart(map.Tile, tile)).Named("TILES")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosIndustry_SmokeNear".Translate(), text, LetterDefOf.NeutralEvent, new LookTargets(tile));
        if (Seen.Wants("industry.place-smoke", null, "founded near")) Seen.Note("industry.place-smoke", null, text, "founded near");
    }

    /// <summary>What our smoke costs a town of its harvest, for its page; null where it is hardly anything.</summary>
    public static string? Page(Settlement town) => GameComponent_PhobosSmoke.Current is { } smoke && IndustryPlaceRule.HarvestLost(smoke.On(town.Tile)) is >= WorthSaying and var lost
        ? "PhobosIndustry_PageSmoke".Translate(Percent(lost)).Resolve() : null;

    public static string WhyClean(Settlement town) =>
        "PhobosIndustry_WhyClean".Translate(Percent(IndustryPlaceRule.HarvestLost(GameComponent_PhobosSmoke.Current?.On(town.Tile) ?? default))).Resolve();

    /// <summary>A town has cleaned its ground: told in the radio log for one the colony has heard from.</summary>
    public static void Cleaned(Settlement town, double gone)
    {
        string sentence = "PhobosIndustry_NewsCleaned".Translate(town.LabelCap.Named("TOWN")).Resolve();
        bool told = LivingEconomy.Counts(town) && LivingEconomy.Known(town);
        if (told) RadioLog.Add(RadioLogKind.World, sentence);
        if (Seen.Wants("industry.place-smoke", null, "cleaned"))
            Seen.Note("industry.place-smoke", null, sentence, "cleaned", new[] { new KeyValuePair<string, double>("told", told ? 1 : 0), new KeyValuePair<string, double>("gone", gone) });
    }
}

/// <summary>
/// A town cleans the ground its own smoke spoiled (D'thorga Industry 0.9.0; world industry IN45): paid for from its purse, a year's work, half of our soot
/// and metals gone. It is one of the town's works, at its pace, and comes before a new hall or place once a tenth of the harvest is lost.
/// </summary>
public sealed class CleanUpWorker : InitiativeWorker, ITownWork
{
    static bool MayAct(InitiativeActor actor) => WorldIndustry.Enabled && LivingEconomy.Counts(actor.Town) && !TownHolders.Occupied(actor.Town)
        // On a map of the colony's the ground is cleaned by hand.
        && Verse.Current.Game.FindMap(actor.Town.Tile) == null;

    static double Lost(Settlement town) => IndustryPlaceRule.HarvestLost(GameComponent_PhobosSmoke.Current?.On(town.Tile) ?? default);

    /// <summary>How many times over the harvest lost is what makes a clean-up worth it: 1 at the figure itself.</summary>
    public override double Score(InitiativeActor actor)
    {
        if (!MayAct(actor) || PhobosPlaceKindDef.F.cleanUpAt <= 0.0) return double.NaN;
        double times = Lost(actor.Town) / PhobosPlaceKindDef.F.cleanUpAt;
        return InitiativeRule.Clears(times, def.line) ? times : double.NaN;
    }

    public override string Why(InitiativeActor actor) => SmokeWords.WhyClean(actor.Town);

    public override string WhyNot(InitiativeActor actor) => "PhobosIndustry_WouldClean".Translate().Resolve();

    public override bool StillHolds(InitiativeActor actor, PhobosInitiativeWork work) => !TownHolders.Occupied(actor.Town);

    public override void End(InitiativeActor? actor, PhobosInitiativeWork work, bool finished)
    {
        if (!finished || actor is not { } town || !MayAct(town) || GameComponent_PhobosSmoke.Current is not { } smoke) return;
        SmokeWords.Cleaned(town.Town, smoke.CleanUp(town.Town.Tile));
    }

    bool ITownWork.On => WorldIndustry.Enabled;

    string? ITownWork.Working(PhobosInitiativeWork work, string stage) => "PhobosIndustry_WorkClean".Translate(work.reason.Named("REASON")).Resolve();
}
