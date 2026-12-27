using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Phobos.Framework.Rules;

namespace Phobos.Tools.EconomyReplay;

/// <summary>
/// Places on the world map in the replay (Framework 0.875.0; docs/development/world-industry-slice-4.md, piece 4 and "Replay checks before it ships"): what each
/// town's own land would give each kind of place, and the world's places under the cap, by the same <see cref="IndustryPlaceRule"/> and
/// <see cref="GroundSheetRule"/> the game runs. <see cref="HallsReplay"/> asks it beside the halls, for a town does one work at a time from one purse.
/// <para>A place gives its town what the game's would, through the same sums (piece 5), and its ground runs down as the game's does (piece 6).</para>
/// </summary>
sealed class PlacesReplay
{
    /// <summary>The places' rule figures, as the Def gives them, set as <c>industry.places.NAME</c>.</summary>
    public readonly IndustryPlaceFigures Figures = new();
    public readonly Playing Play = new();

    /// <summary>The setting "Places on the world map" and what the choices' Defs say (PlaceChoices.xml): a change there is made here too.</summary>
    public sealed class Playing
    {
        public int cap = 40, cost = 600, days = 30;
        /// <summary>1 as the game runs; 0 has places give nothing, to compare with.</summary>
        public int gives = 1;
        public double line = 0.35;
    }

    sealed class Tile
    {
        public int Number, Distance;
        public bool Taken;
        public Dictionary<string, double> Yields = new(StringComparer.Ordinal);
    }

    /// <summary>A place standing, whether its town still builds it, and what it gave last quadrum.</summary>
    public sealed class Place
    {
        public string Town = "", Family = "";
        public PlaceKindFigures Kind = new();
        public int Tile, Since;
        public double Ground, Gave;
        public bool Opening = true;
        /// <summary>Its deposit and what is worked of it, the quadrums running it was of no use, and the quadrum its people left, -1 while it is worked.</summary>
        public int Deposit, Worked, Idle, Left = -1;
    }

    /// <summary>The best place a town would open now, or why not.</summary>
    public readonly record struct Plan(PlaceKindFigures? Kind, PlaceSite Site, PlaceRoomFor Room);

    readonly List<PlaceKindFigures> kinds = new();
    readonly Dictionary<string, List<Tile>> land = new(StringComparer.Ordinal);
    readonly Dictionary<string, bool> near = new(StringComparer.Ordinal), nearer = new(StringComparer.Ordinal);
    readonly List<Place> places = new();
    readonly HashSet<int> stands = new();
    readonly List<int> standing = new(), opened = new(), madeWay = new(), nearHome = new(), nearerHome = new(), clearing = new(), heldByCap = new();
    readonly Dictionary<string, int> builtByKind = new(), builtFor = new(), why = new(), lived = new(), left = new();
    readonly Dictionary<string, List<double>> scores = new();
    int openedNow, closedNow, clearsNow, cappedNow, fullAt = -1;
    int looks, asked;

    /// <summary>How near a home counts for the second near figure: what a player sees without travelling far.</summary>
    const double Nearer = 50;

    public void Read(JsonObject given, IReadOnlyCollection<(double X, double Y, double Z)> homes, Func<string, (double X, double Y, double Z)?> centreOf)
    {
        if (given["placeKinds"] is not JsonArray list) return;
        foreach (JsonNode? node in list)
        {
            if (node is not JsonObject k) continue;
            kinds.Add(new PlaceKindFigures
            {
                Key = (string?)k["key"] ?? "", MovesMost = k["movesMost"]!.GetValue<double>(), LeastYears = k["leastYears"]!.GetValue<double>(),
                MostYears = k["mostYears"]!.GetValue<double>(), Smoke = k["smoke"]!.GetValue<double>(),
                Wants = k["wants"]!.AsArray().Select(static w => new PlaceWant((string)w!["family"]!, w["yields"]!.AsObject()
                    .ToDictionary(static y => y.Key, static y => y.Value!.GetValue<double>(), StringComparer.Ordinal))).ToList(),
            });
        }
        var features = new Dictionary<string, GroundListing>(StringComparer.Ordinal);
        foreach (var pair in given["groundFeatures"]?.AsObject() ?? new JsonObject())
            features[pair.Key] = new GroundListing(pair.Key, pair.Value!["gives"]!.AsArray().Select(static g => (GroundUse.Dig, (string)g!["yield"]!, g["share"]!.GetValue<double>())).ToList(),
                new Dictionary<string, double>(), pair.Value["digging"]!.GetValue<double>());
        var names = (given["featureNames"]?.AsArray() ?? new JsonArray()).Select(static n => (string)n!).ToList();
        var biomes = (given["placeBiomes"]?.AsArray() ?? new JsonArray()).Select(static b => (Trees: b![0]!.GetValue<double>(), Grazing: b[1]!.GetValue<double>())).ToList();
        foreach (var pair in given["townLand"]?.AsObject() ?? new JsonObject())
        {
            var tiles = new List<Tile>();
            foreach (JsonNode? node in pair.Value!.AsArray())
            {
                // tile, steps from the town, taken, hills, river, biome, degrees, summer's degrees, rain in mm, swampiness, height in m, features
                JsonArray t = node!.AsArray();
                double At(int i) => t[i]!.GetValue<double>();
                var facts = new GroundTileFacts
                {
                    Hills = (int)At(3), River = At(4) != 0, AverageTempC = At(6), SummerMaxC = At(7), RainfallMm = At(8), Swampiness = At(9), ElevationM = At(10),
                    Features = t[11]!.AsArray().Select(f => names[f!.GetValue<int>()]).ToList(),
                };
                var tile = new Tile { Number = (int)At(0), Distance = (int)At(1), Taken = At(2) != 0 };
                GroundSheetRule.Rough(facts, features, GroundClimate.None, tile.Yields);
                (double trees, double grazing) = biomes[(int)At(5)];
                IndustryPlaceRule.Grown(tile.Yields, trees, grazing, Figures);
                tiles.Add(tile);
            }
            land[pair.Key] = tiles;
            double best = centreOf(pair.Key) is { } c && homes.Count > 0
                ? homes.Min(h => Math.Sqrt((c.X - h.X) * (c.X - h.X) + (c.Y - h.Y) * (c.Y - h.Y) + (c.Z - h.Z) * (c.Z - h.Z))) : double.MaxValue;
            near[pair.Key] = best <= Figures.nearTiles;
            nearer[pair.Key] = best <= Nearer;
        }
    }

    public bool On => Play.cap > 0 && kinds.Count > 0;

    /// <summary>A town's places, as the game's sums take them.</summary>
    public IReadOnlyList<PlaceAt>? At(string town)
    {
        List<PlaceAt>? at = null;
        foreach (Place p in places)
            if (p.Town == town) (at ??= new List<PlaceAt>()).Add(new PlaceAt(p.Kind, p.Tile, p.Family, p.Ground, p.Deposit, p.Worked,
                p.Opening || p.Left >= 0 || Play.gives == 0 ? 0.0 : 1.0));
        return at;
    }

    readonly List<double> gave = new(), could = new();
    double worstSum;
    int shortMade;

    /// <summary>
    /// What the quadrum's places gave, and the two promises it must keep (docs/development/world-industry-slice-4.md, "Replay checks"): the town's makes
    /// still add up to its output and its halls' work, and nothing its people need or its deals promised went short by a place.
    /// </summary>
    public void Ran(int period, IReadOnlyDictionary<string, IndustryTownSums> sums, IReadOnlyList<IndustryTownFacts> facts, IReadOnlyList<GoodsFamilyFigures> families, GoodsTownFigures town)
    {
        double given = 0, asked = 0;
        foreach (Place p in places) p.Gave = 0;
        foreach (IndustryTownFacts f in facts)
        {
            if (!sums.TryGetValue(f.Key, out IndustryTownSums? s) || s.Places.Count == 0) continue;
            given += s.Places.Sum(static r => r.Moved);
            asked += s.Places.Sum(static r => r.Asked);
            foreach (PlaceRun run in s.Places)
                if (places.Find(p => p.Tile == run.Tile) is { } place)
                {
                    place.Gave = run.Moved;
                    if (run.Asked <= 0) continue;
                    place.Idle = IndustryPlaceRule.Idle(run, Figures) ? place.Idle + 1 : 0;
                    place.Worked = Math.Min(place.Deposit, place.Worked + 1);
                    string why = IndustryPlaceRule.WorkedOut(place.Deposit, place.Worked) ? "worked out" : place.Idle >= Figures.closeAfter ? "of no use" : "";
                    if (why.Length == 0) continue;
                    place.Left = period;
                    Count(left, why + ", " + place.Kind.Key);
                }
            double[] without = GoodsTownRule.Makes(f.Output, f.Place, f.Tech, families, town, f.Ground);
            double[] with = s.Makes.Select((m, i) => m - (s.Halls?.Made[i] ?? 0.0)).ToArray();
            worstSum = Math.Max(worstSum, Math.Abs(with.Sum() - without.Sum()));
            for (int i = 0; i < with.Length; i++)
                if (with[i] < s.Basket[i] - 1e-6 && with[i] < without[i] - 1e-6) shortMade++;
        }
        // What is left of a place is gone after a year.
        foreach (Place gone in places.Where(p => p.Left >= 0 && period - p.Left >= IndustryPlaceRule.QuadrumsPerYear).ToList())
        {
            places.Remove(gone);
            stands.Remove(gone.Tile);
        }
        gave.Add(Math.Round(given, 1));
        could.Add(Math.Round(asked, 1));
    }

    public void Begin() => (openedNow, closedNow, clearsNow, cappedNow) = (0, 0, 0, 0);

    /// <summary>The best place the town would open now over every kind that has room under the cap; its kind is null for none.</summary>
    public Plan PlanFor(IndustryTownFacts town, HallMarket market, IReadOnlyDictionary<string, double> outputs)
    {
        if (!On || !land.TryGetValue(town.Key, out List<Tile>? tiles)) return default;
        List<string> has = places.Where(p => p.Town == town.Key && p.Left < 0).Select(static p => p.Family).ToList();
        looks++;
        if (has.Count >= Figures.mostATown) return default;
        Plan best = default;
        List<PlaceStanding>? weights = null;
        bool cleared = false, held = false;
        foreach (PlaceKindFigures kind in kinds)
        {
            Dictionary<string, PlaceLack> lacks = IndustryPlaceRule.Lacks(town.Key, kind, town.Output, has, market, Figures);
            var search = new PlaceSearch(kind, Figures, lacks.ToDictionary(static p => p.Key, static p => p.Value.Share, StringComparer.Ordinal));
            foreach (Tile tile in tiles) search.Look(tile.Number, tile.Distance, tile.Yields, tile.Taken || stands.Contains(tile.Number), true);
            PlaceSite site = search.Best;
            Count(why, kind.Key + ": " + (site.Why == PlaceSiting.Found && !InitiativeRule.Clears(site.Score, Play.line) ? "UnderTheLine" : site.Why.ToString()));
            if (!scores.TryGetValue(kind.Key, out List<double>? all)) scores[kind.Key] = all = new List<double>();
            all.Add(site.Score);
            if (site.Why != PlaceSiting.Found || !InitiativeRule.Clears(site.Score, Play.line)) continue;
            cleared = true;
            // Each kind asks the cap for itself, as the game's choices do: a town whose farm finds no room may still open its mill.
            weights ??= places.Select(p => new PlaceStanding(p.Tile, near.GetValueOrDefault(p.Town), p.Opening ? 1.0
                : IndustryPlaceRule.Standing(p.Ground, IndustryPlaceRule.Depth(p.Deposit, p.Worked, Figures), IndustryPlaceRule.LackOf(p.Town, p.Kind, p.Family, outputs.GetValueOrDefault(p.Town), market, Figures, p.Gave).Share),
                p.Left >= 0, p.Kind.Key)).ToList();
            PlaceRoomFor room = IndustryPlaceRule.Room(Play.cap, weights, near[town.Key], site.Score, closedNow, Figures, kind.Key);
            if (room.Room is not (PlaceRoom.Free or PlaceRoom.MakesWay)) held = true;
            else if (best.Kind == null || site.Score > best.Site.Score) best = new Plan(kind, site, room);
        }
        if (cleared) clearsNow++;
        if (held && best.Kind == null) cappedNow++;
        return best;
    }

    /// <summary>Whether a plan may start; <see cref="PlanFor"/> gives only those that clear their line and have room.</summary>
    public bool May(Plan plan) => plan.Kind != null;

    public void Open(string town, Plan plan, int period)
    {
        if (plan.Room.Room == PlaceRoom.MakesWay && places.Find(p => p.Tile == plan.Room.Closes) is { } weakest)
        {
            places.Remove(weakest);
            stands.Remove(weakest.Tile);
            closedNow++;
            int quadrums = period - weakest.Since;
            if (weakest.Left < 0) Count(lived, quadrums < 4 ? "under a year" : quadrums < 12 ? "1 to 3 years" : "over 3 years");
        }
        places.Add(new Place { Town = town, Family = plan.Site.Family, Kind = plan.Kind!, Tile = plan.Site.Tile, Ground = plan.Site.Ground, Since = period,
            Deposit = IndustryPlaceRule.Deposit(plan.Kind!, plan.Site.Ground) });
        stands.Add(plan.Site.Tile);
        openedNow++;
        asked++;
        Count(builtByKind, plan.Kind!.Key);
        Count(builtFor, plan.Site.Family);
    }

    public void Finished(string town)
    {
        foreach (Place place in places)
            if (place.Town == town) place.Opening = false;
    }

    public void End(int period)
    {
        standing.Add(places.Count(static p => p.Left < 0));
        opened.Add(openedNow);
        madeWay.Add(closedNow);
        clearing.Add(clearsNow);
        heldByCap.Add(cappedNow);
        nearHome.Add(places.Count(p => p.Left < 0 && near.GetValueOrDefault(p.Town)));
        nearerHome.Add(places.Count(p => p.Left < 0 && nearer.GetValueOrDefault(p.Town)));
        if (fullAt < 0 && places.Count >= Play.cap) fullAt = standing.Count - 1;
    }

    static void Count(Dictionary<string, int> counts, string key) => counts[key] = counts.GetValueOrDefault(key) + 1;
    static JsonArray Counts(List<int> values) => new(values.Select(static v => (JsonNode)v).ToArray());
    static JsonObject Tally(IEnumerable<KeyValuePair<string, int>> counts) =>
        new(counts.OrderByDescending(static p => p.Value).ThenBy(static p => p.Key, StringComparer.Ordinal).Select(static p => KeyValuePair.Create(p.Key, (JsonNode?)p.Value)));

    static JsonArray Quarters(List<double> values)
    {
        values.Sort();
        return new JsonArray(new[] { 0.1, 0.25, 0.5, 0.75, 0.9 }.Select(q => (JsonNode)Math.Round(values[(int)(q * (values.Count - 1))], 3)).ToArray());
    }

    /// <summary>The places over the whole history, for the answer's "industry.places" block; null with none run.</summary>
    public JsonObject? Summary() => !On ? null : new JsonObject
    {
        ["towns"] = land.Count, ["tilesATown"] = land.Count == 0 ? 0 : Math.Round(land.Values.Average(static t => t.Count), 1),
        ["townsNear"] = near.Count(static p => p.Value), ["townsNearer"] = nearer.Count(static p => p.Value),
        ["standing"] = Counts(standing), ["opened"] = Counts(opened), ["madeWay"] = Counts(madeWay), ["clearedTheLine"] = Counts(clearing), ["heldByTheCap"] = Counts(heldByCap),
        ["near"] = Counts(nearHome), ["nearer"] = Counts(nearerHome), ["fullAt"] = fullAt, ["looks"] = looks, ["started"] = asked,
        ["byKind"] = Tally(places.Where(static p => p.Left < 0).GroupBy(static p => p.Kind.Key).Select(static g => KeyValuePair.Create(g.Key, g.Count()))),
        ["byKindNear"] = Tally(places.Where(p => p.Left < 0 && near.GetValueOrDefault(p.Town)).GroupBy(static p => p.Kind.Key).Select(static g => KeyValuePair.Create(g.Key, g.Count()))),
        ["byFamily"] = Tally(places.Where(static p => p.Left < 0).GroupBy(static p => p.Family).Select(static g => KeyValuePair.Create(g.Key, g.Count()))),
        ["left"] = Tally(left), ["builtByKind"] = Tally(builtByKind), ["builtFor"] = Tally(builtFor), ["livedBeforeMakingWay"] = Tally(lived), ["looksByKind"] = Tally(why),
        ["scoreTenthQuarterHalfUpper"] = new JsonObject(scores.OrderBy(static p => p.Key, StringComparer.Ordinal).Select(static p => KeyValuePair.Create(p.Key, (JsonNode?)Quarters(p.Value)))),
        ["gave"] = new JsonArray(gave.Select(static v => (JsonNode)v).ToArray()), ["couldGive"] = new JsonArray(could.Select(static v => (JsonNode)v).ToArray()),
        ["worstSumOff"] = Math.Round(worstSum, 6), ["shortagesMadeByAPlace"] = shortMade,
        ["townsWithPlaces"] = places.Select(static p => p.Town).Distinct().Count(),
    };
}
