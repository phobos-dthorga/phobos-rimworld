using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Defs;
using Phobos.Framework.Health;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Strikes;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>The figures of fallout over the world's tiles (Framework 0.973.0). One Def; the first loaded wins.</summary>
public class PhobosWorldFalloutRulesDef : PhobosRulesDef
{
    public WorldFalloutFigures figures = new();
}

/// <summary>
/// Every nuclear burst over the world, and the fallout that lies there since (Framework 0.973.0; WM37 in docs/development/strategic-submarine-world.md): where, when,
/// whose place it was, and which way the wind carried it. Anyone may ask how hot a tile is, and what a farm there loses. It is the same burst, at the same rate, as
/// <see cref="FalloutFields"/> lays on an open map, for the places with no map open; it lays nothing on a map itself.
/// <para>D'thorga's own warheads are told by <see cref="Launch.MissileStrikes"/>; InterRim Ballistic Missile's and Rimatomics' by <see cref="SkyBlackouts"/>, which their
/// tie-ins already tell of each large burst. With fallout or radiation switched off for strikes, a burst is kept with none.</para>
/// <para>Saved in the part store's record, so a save never names this class. Cost: nothing between questions; a question is a few sums for each burst kept.</para>
/// </summary>
public static class WorldFallout
{
    const string Key = "PhobosFramework.WorldFallout";

    /// <summary>How many bursts are kept; past it the oldest goes [A: a war of sixty warheads].</summary>
    public const int MostKept = 60;

    /// <summary>One burst kept: where, when, whose place it was (a faction's load ID, or -1), which way its plume goes, and its rate at the first hour, in grays an hour.</summary>
    readonly record struct Burst(int Tile, int Tick, int Faction, float Heading, double Grays);

    static WorldFalloutFigures F => PhobosRulesDef.Current<PhobosWorldFalloutRulesDef>().figures;

    static PartRecord? Record => GameComponent_PhobosPartStore.Record(Key);

    /// <summary>Hears of other mods' large bursts. Called once, as the world part starts.</summary>
    internal static void Register() => SkyBlackouts.Happened += static (tile, _, _) =>
    {
        // A burst of ours is noted before its sky is told of, so it is not kept twice.
        if (Bursts().Any(burst => burst.Tile == tile.tileId && burst.Tick == Find.TickManager.TicksGame)) return;
        MapParent? place = Find.WorldObjects.MapParentAt(tile);
        Note(tile, place?.Faction, fallout: true);
    };

    static IEnumerable<Burst> Bursts()
    {
        if (Record is not { } record) yield break;
        List<int> tiles = record.Ints("tile"), ticks = record.Ints("tick"), factions = record.Ints("faction"), headings = record.Ints("heading"), rates = record.Ints("microGrays");
        int count = Math.Min(tiles.Count, Math.Min(ticks.Count, Math.Min(factions.Count, Math.Min(headings.Count, rates.Count))));
        for (int i = 0; i < count; i++) yield return new Burst(tiles[i], ticks[i], factions[i], headings[i], rates[i] / 1e6);
    }

    /// <summary>
    /// A nuclear warhead burst here now. <paramref name="struck"/>: whose place it was. <paramref name="fallout"/>: it burst low enough to make fallout; the player's own
    /// choices for strikes may still switch it off. <paramref name="place"/>: what the place was called, where it may be gone by now.
    /// </summary>
    public static void Note(PlanetTile tile, Faction? struck, bool fallout, string? place = null)
    {
        if (!WorldPlaces.OnSurface(tile) || Record is not { } record) return;
        NuclearStrikeOptions options = NuclearStrikes.Options();
        double rate = fallout && options.fallout && options.radiation ? PhobosNuclearStrikeRulesDef.Rules.falloutGraysPerHour : 0;
        // An open map's own wind, where its fallout has just been laid, so the two never disagree; else the belt of air above it.
        float heading = Find.WorldObjects.MapParentAt(tile) is { HasMap: true } open && open.Map.GetComponent<MapComponent_PhobosFallout>()?.RecentWind() is { } wind ? wind
            : Mathf.Repeat((float)PrevailingWindRule.PrevailingFrom(Find.WorldGrid.LongLatOf(tile).y) + 180f, 360f);
        Add(record.Ints("tile"), tile.tileId);
        Add(record.Ints("tick"), Find.TickManager.TicksGame);
        Add(record.Ints("faction"), struck?.loadID ?? -1);
        Add(record.Ints("heading"), Mathf.RoundToInt(heading));
        Add(record.Ints("microGrays"), (int)Math.Round(rate * 1e6));
        NoteName(record, place ?? Find.WorldObjects.MapParentAt(tile)?.Label ?? WorldPlaces.Describe(tile));
        PortCalls.Changed();
        List<Settlement> under = rate > 0 ? Under(tile, heading, rate) : new List<Settlement>();
        FrameworkMod.Logger.Info($"A nuclear burst at {WorldPlaces.Describe(tile)} is kept: {rate:0.###} Gy/h in its first hour, drifting {WorldPlaces.Compass(heading)}, over "
            + $"{under.Count} towns' farms.");
        if (Seen.Wants("framework.world-fallout", null, rate > 0 ? "laid" : "none"))
            Seen.Note("framework.world-fallout", null, WorldPlaces.Describe(tile) + (under.Count > 0 ? ", over " + string.Join(", ", under.Take(5).Select(static town => town.Label)) : ""),
                rate > 0 ? "laid" : "none", new[] { new KeyValuePair<string, double>("heading", heading), new KeyValuePair<string, double>("towns", under.Count) });
    }

    /// <summary>What each place was called when it was struck (Framework 0.980.0), kept beside the bursts. A save from before then has fewer names than bursts: the missing
    /// ones are the oldest, and are left empty.</summary>
    static void NoteName(PartRecord record, string name)
    {
        List<string> names = record.Strings("name");
        int bursts = record.Ints("tile").Count;
        while (names.Count < bursts - 1) names.Insert(0, "");
        names.Add(name);
        while (names.Count > bursts) names.RemoveAt(0);
    }

    static string NameOf(int at, int tile) => Record?.Strings("name") is { } names && at >= 0 && at < names.Count && names[at].Length > 0 ? names[at]
        : WorldPlaces.Describe(new PlanetTile(tile, Find.WorldGrid.Surface));

    // ---- What was done to a side (Framework 0.980.0; WM30), for as long as its fallout still spoils a harvest there (Framework 0.981.1; the owner's card wm-port-memory) ----

    /// <summary>The place of a side's that was struck with a nuclear warhead last, by anyone, as it was called then, while the ground there still spoils a harvest; null where
    /// none was, where it is safe to farm again, or where the burst laid no fallout.</summary>
    public static string? StruckAt(Faction side)
    {
        List<Burst> bursts = Bursts().ToList();
        for (int i = bursts.Count - 1; i >= 0; i--)
            if (bursts[i].Faction == side.loadID && StillHot(bursts[i])) return NameOf(i, bursts[i].Tile);
        return null;
    }

    /// <summary>The last burst elsewhere whose fallout still spoils the harvest of a town of this side's: what was struck, and which such town it lay over worst; null where none does.</summary>
    public static (string Burst, Settlement Town)? LayOver(Faction side)
    {
        List<Burst> bursts = Bursts().ToList();
        for (int i = bursts.Count - 1; i >= 0; i--)
        {
            // Nowhere is it hotter than where it burst, so once that is safe there is nothing to look for.
            if (!StillHot(bursts[i])) continue;
            if (Under(PlaceOf(bursts[i]), bursts[i].Heading, bursts[i].Grays).FirstOrDefault(town => town.Faction == side && Spoils(town.Tile)) is { } town)
                return (NameOf(i, bursts[i].Tile), town);
        }
        return null;
    }

    static PlanetTile PlaceOf(Burst burst) => new(burst.Tile, Find.WorldGrid.Surface);

    /// <summary>Whether a burst laid fallout, and the ground where it burst still spoils a harvest.</summary>
    static bool StillHot(Burst burst) => burst.Grays > 0 && Spoils(PlaceOf(burst));

    static void Add(List<int> list, int value)
    {
        list.Add(value);
        while (list.Count > MostKept) list.RemoveAt(0);
    }

    /// <summary>The dose rate in the open on a tile now, in grays an hour: every burst's fallout together.</summary>
    public static double RateAt(PlanetTile tile)
    {
        if (!WorldPlaces.OnSurface(tile)) return 0;
        double rate = 0;
        int now = Find.TickManager.TicksGame;
        foreach (Burst burst in Bursts())
            if (burst.Grays > 0) rate += FalloutRule.RateAt((now - burst.Tick) / (double)GenDate.TicksPerHour, burst.Grays * ShareAt(On(burst.Tile, tile), burst.Heading, tile));
        return rate;
    }

    /// <summary>What a farm on a tile loses of its harvest now, 0 to 1.</summary>
    public static double FarmsLost(PlanetTile tile) => WorldFalloutRule.FarmLoss(RateAt(tile), F);

    /// <summary>Whether a farm on a tile loses anything of its harvest now.</summary>
    static bool Spoils(PlanetTile tile) => WorldFalloutRule.Spoils(RateAt(tile), F);

    /// <summary>For the debug menu: every burst kept fell this many days earlier than it did.</summary>
    internal static void Age(int days)
    {
        if (Record?.Ints("tick") is not { } ticks) return;
        for (int i = 0; i < ticks.Count; i++) ticks[i] -= days * GenDate.TicksPerDay;
        PortCalls.Changed();
    }

    /// <summary>The tile of a burst, on the same layer of the world as a place asked about.</summary>
    static PlanetTile On(int tile, PlanetTile beside) => new(tile, beside.Layer);

    static double ShareAt(PlanetTile burst, double heading, PlanetTile tile)
    {
        if (burst == tile) return 1;
        double tiles = WorldPlaces.TilesApart(burst, tile);
        PhobosNuclearStrikeRulesDef rules = PhobosNuclearStrikeRulesDef.Rules;
        return tiles > Math.Max(F.plumeTiles, 1) ? 0
            : WorldFalloutRule.Share(tiles, Find.WorldGrid.GetHeadingFromTo(burst, tile), heading, rules.neighbourFalloutShare, 1 + WorldPlaces.TouchingSlack, F);
    }

    /// <summary>The towns, other than one on the tile itself, whose farms a burst here costs something in its first hour, the worst first.</summary>
    static List<Settlement> Under(PlanetTile burst, double heading, double rate) => Find.WorldObjects.Settlements
        .Where(town => town.Tile != burst && WorldPlaces.SameLayer(town.Tile, burst))
        .Select(town => (town, loss: WorldFalloutRule.FarmLoss(rate * ShareAt(burst, heading, town.Tile), F)))
        .Where(static each => each.loss > 0).OrderByDescending(static each => each.loss).Select(static each => each.town).ToList();

    /// <summary>What the crew can work out of the newest burst here, from the wind and the map: which way its fallout goes and over whom. Empty where there is none.</summary>
    public static TaggedString Words(PlanetTile tile)
    {
        Burst last = Bursts().LastOrDefault(burst => burst.Tile == tile.tileId);
        if (last.Grays <= 0) return TaggedString.Empty;
        List<Settlement> under = Under(tile, last.Heading, last.Grays);
        NamedArgument way = WorldPlaces.Compass(last.Heading).Named("DIRECTION");
        return under.Count == 0 ? "PhobosFallout_Drifts".Translate(way) : "PhobosFallout_DriftsOver".Translate(way, under.Take(6).Select(static town => town.LabelCap).ToCommaList(useAnd: true).Named("PLACES"));
    }
}
