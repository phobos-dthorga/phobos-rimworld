using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using Phobos.Framework.Rules;

namespace Phobos.Tools.SeaReplay;

/// <summary>
/// The sea replay (docs/development/living-region.md, "The sea replay"): coasters sailed over a save's whole past by the game's own sea rules
/// (<see cref="SeaRule"/>, <see cref="SeaVoyageRule"/>, <see cref="SeaLaneRule"/>, <see cref="TileRouteRule"/>, compiled from src/), for
/// phobos-modkit's <c>replay</c> command (its docs/replay.md gives the JSON in and out). Standard input: <c>{"figures": {name: value}, "inputs":
/// history}</c>, the history from <c>python scripts/sea-replay.py inputs</c>. Standard output: each lane's quadrums, by what the sea did to the
/// coasters that set out on it.
/// <para><b>What is the game's and what is ours here.</b> The wind, the waves, the choice to sail, wait, turn back or run on, which places she reads
/// and how far ahead, and the lane itself are the rules' own. <b>How a voyage runs between her looks</b> mirrors
/// <c>WorldObject_PhobosShip.LookAtSea</c> and the road traveller's movement (src/PhobosFramework.World/WorldMap/SeaTravellers.cs, RoadTravellers.cs),
/// which are bound to the game and cannot be compiled here: in port she looks every 6 hours, at sea once a day, and a ship that has not left her
/// first tile still counts as in port, as in the game. She moves an hour at a time, where the game moves her every 250 ticks.</para>
/// </summary>
public static class Program
{
    const double TicksPerHour = 2500, TicksPerDay = 60000, TicksPerQuadrum = TicksPerDay * 15;

    /// <summary>The figures a run may change, with the rule's own values.</summary>
    static Dictionary<string, double> Defaults() => new()
    {
        // How far ahead in time a skipper looks by herself, at most: the rule's 12 hours (LR52), cut to the hours left of her trip.
        ["lookHours"] = SeaVoyageRule.OwnLookHours,
        // How far ahead the forecast she hears in port reads (LR52: the colony's harbour board, sent by its coast station); 0 is none.
        // In port she reads the further of the two, as SeaVoyageRule.LookHours gives; at sea only her own look.
        ["forecastHours"] = 0,
        // The highest waves she was made for, where the boats' own reading is not to hand (the replay has no vehicles).
        ["limitMetres"] = SeaVoyageRule.FallbackLimitMetres,
        // How often a coaster sets out on each lane, in hours [A]: one a day, so every day's weather is sailed in.
        ["sailEveryHours"] = 24,
        // A voyage still out after this many days is given up and counted as never arriving [A].
        ["mostDays"] = 30,
        // LR66: how far the coast station's weather radar sees, in tiles; 0 is none fitted (the game's default, as it is an upgrade). The
        // rule's own reach is SeaVoyageRule.RadarTiles. At each of its looks (SeaVoyageRule.RadarLookHours) a ship at sea and outward, with the
        // sea above her limit on her lane ahead within its reach over the next SeaVoyageRule.WarningAheadHours, is warned and looks now.
        ["radarTiles"] = 0,
        // Where the radar stands: 0 at the colony's homes, as in the game; 1 at each lane's own home port, a stand-in for a colony beside
        // every port, to see what the radar is worth where a colony does sail coasters.
        ["radarAtPort"] = 0,
        // How far ahead in time a warning reads the sea within the radar's reach, in hours: the rule's 12 (SeaVoyageRule.WarningAheadHours).
        ["warningHours"] = SeaVoyageRule.WarningAheadHours,
    };

    sealed class Tile
    {
        public double X, Y, Z, Latitude, Longitude, Depth;
        public bool North, Lake;
        public int LandBeside;
        public List<double> Land = new();
        public List<int> Water = new();
    }

    sealed class Tally
    {
        public int Voyages, Caught, Waited, Turned, RanOn, Lost, Warned, WarnedBack;
        public double CaughtHours, WaitHours, TripHours, WarnedBackHours;

        public void Add(Tally other)
        {
            Voyages += other.Voyages; Caught += other.Caught; Waited += other.Waited; Turned += other.Turned; RanOn += other.RanOn; Lost += other.Lost;
            Warned += other.Warned; WarnedBack += other.WarnedBack;
            CaughtHours += other.CaughtHours; WaitHours += other.WaitHours; TripHours += other.TripHours; WarnedBackHours += other.WarnedBackHours;
        }

        /// <summary>0 fair, 1 stormbound (held or turned back, never caught out), 2 caught out (a voyage spent hours above her limit); -1 none sailed.</summary>
        public int State => Voyages == 0 ? -1 : Caught > 0 ? 2 : Waited + Turned > 0 ? 1 : 0;
        public double Share => Voyages == 0 ? double.NaN : 100.0 * Caught / Voyages;
    }

    static readonly string[] States = { "Fair", "Stormbound", "CaughtOut" };

    public static int Main()
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(Console.In.ReadToEnd());
        }
        catch (System.Text.Json.JsonException error)
        {
            Console.Error.WriteLine("The replay's input is not JSON: " + error.Message);
            return 1;
        }
        var defaults = Defaults();
        var f = new Dictionary<string, double>(defaults);
        foreach (KeyValuePair<string, JsonNode?> set in root?["figures"]?.AsObject() ?? new JsonObject())
        {
            if (!f.ContainsKey(set.Key))
            {
                Console.Error.WriteLine("No figure is named " + set.Key + ". The figures: " + string.Join(", ", defaults.Keys) + ".");
                return 1;
            }
            f[set.Key] = set.Value!.GetValue<double>();
        }
        JsonNode? inputs = root?["inputs"];
        int periods = inputs?["periods"]?.AsArray().Count ?? 0;
        var answer = new JsonObject
        {
            ["states"] = new JsonArray(States.Select(static s => (JsonNode)s).ToArray()),
            ["figures"] = Numbers(f),
            ["defaults"] = Numbers(defaults),
        };
        var places = new JsonArray();
        var groups = new Dictionary<string, Tally[]>(StringComparer.Ordinal);
        var whole = NewTallies(periods);
        if (inputs != null && periods > 0) Sail(inputs, periods, f, places, groups, whole);
        answer["places"] = places;
        answer["groups"] = new JsonArray(groups.OrderBy(static g => g.Key, StringComparer.Ordinal).Select(g => (JsonNode)Row(g.Key, g.Value, g.Key)).ToArray());
        answer["whole"] = Row(null, whole, null);
        Console.Out.WriteLine(answer.ToJsonString());
        return 0;
    }

    static Tally[] NewTallies(int periods) => Enumerable.Range(0, periods).Select(static _ => new Tally()).ToArray();

    static void Sail(JsonNode inputs, int periods, Dictionary<string, double> f, JsonArray places, Dictionary<string, Tally[]> groups, Tally[] whole)
    {
        var pattern = new SeaWindPattern(inputs["seed"]!.GetValue<int>());
        double tilesPerDay = inputs["tilesPerDay"]!.GetValue<double>(), tileSize = inputs["tileSize"]!.GetValue<double>();
        double startTick = inputs["gameStartAbsTick"]!.GetValue<double>(), endTick = startTick + inputs["ticksGame"]!.GetValue<double>();
        int firstQuadrum = inputs["firstQuadrum"]!.GetValue<int>();
        var tiles = new Dictionary<int, Tile>();
        foreach (KeyValuePair<string, JsonNode?> pair in inputs["tiles"]!.AsObject())
        {
            JsonNode t = pair.Value!;
            JsonArray c = t["c"]!.AsArray();
            tiles[int.Parse(pair.Key, CultureInfo.InvariantCulture)] = new Tile
            {
                X = c[0]!.GetValue<double>(), Y = c[1]!.GetValue<double>(), Z = c[2]!.GetValue<double>(),
                Latitude = t["lat"]!.GetValue<double>(), Longitude = t["lon"]!.GetValue<double>(), Depth = t["depth"]!.GetValue<double>(),
                North = t["north"]!.GetValue<bool>(), Lake = t["lake"]!.GetValue<bool>(), LandBeside = t["landBeside"]!.GetValue<int>(),
                Land = t["land"]!.AsArray().Select(static b => b!.GetValue<double>()).ToList(),
                Water = t["water"]!.AsArray().Select(static w => w!.GetValue<int>()).ToList(),
            };
        }
        var ports = new Dictionary<string, (int Tile, int Water)>(StringComparer.Ordinal);
        foreach (JsonNode? p in inputs["ports"]!.AsArray()) ports[p!["key"]!.GetValue<string>()] = (p["tile"]!.GetValue<int>(), p["water"]!.GetValue<int>());
        // The colony's homes, as tile centres (LR66's radar stands at them).
        var homes = (inputs["homes"]?.AsArray() ?? new JsonArray()).Select(static h => h!.AsArray().Select(static v => v!.GetValue<double>()).ToArray()).ToList();

        // A day's season at a water tile, held for the day as TileSea holds it.
        var held = new Dictionary<(int, long), SeaPlace>();
        SeaPlace Place(int water, double hour)
        {
            long day = (long)Math.Floor((hour * TicksPerHour - startTick) / TicksPerDay);
            if (held.TryGetValue((water, day), out SeaPlace? kept)) return kept;
            Tile t = tiles[water];
            // The game's season, as phobos-modkit's climate module works it out (GenTemperature.OffsetFromSeasonCycle): the north coldest at the start
            // of the year's eleventh twelfth, the south warmest then; as a share of the swing, -1 in high summer to 1 in the deep of winter.
            double abs = Math.Max(1, startTick + day * TicksPerDay);
            double year = abs / TicksPerDay % 60 / 60;
            double winter = (t.North ? 1 : -1) * Math.Cos(2 * Math.PI * (year - 10.0 / 12));
            if (held.Count > 200000) held.Clear();
            return held[(water, day)] = new SeaPlace(t.Latitude, t.Longitude, winter, t.Land, t.Lake);
        }

        double ApartFrom(int a, double[] c)
        {
            Tile p = tiles[a];
            double lp = Math.Sqrt(p.X * p.X + p.Y * p.Y + p.Z * p.Z), lq = Math.Sqrt(c[0] * c[0] + c[1] * c[1] + c[2] * c[2]);
            return Math.Acos(Math.Clamp((p.X * c[0] + p.Y * c[1] + p.Z * c[2]) / (lp * lq), -1, 1)) / tileSize;
        }

        double Apart(int a, int b) => ApartFrom(a, new[] { tiles[b].X, tiles[b].Y, tiles[b].Z });

        foreach (JsonNode? node in inputs["places"]!.AsArray())
        {
            string key = node!["key"]!.GetValue<string>(), group = node["group"]?.GetValue<string>() ?? "";
            JsonNode measures = node["measures"]!;
            (int fromTile, int fromWater) = ports[measures["from"]!.GetValue<string>()];
            (int toTile, int toWater) = ports[measures["to"]!.GetValue<string>()];
            var tallies = NewTallies(periods);
            List<int>? lane = Lane(fromTile, fromWater, toTile, toWater, tiles, Apart);
            if (lane != null)
            {
                // The tile she reads at each place of her lane: its own water, or a port's water beside it (TileSea.WaterFor).
                var reads = lane.Select(t => t == fromTile ? fromWater : t == toTile ? toWater : t).ToList();
                // LR66: which places of her lane lie within the radar's reach (none with no radar).
                double reach = f["radarTiles"];
                var stations = reach <= 0 ? new List<double[]>()
                    : f["radarAtPort"] >= 1 ? new List<double[]> { new[] { tiles[fromWater].X, tiles[fromWater].Y, tiles[fromWater].Z } } : homes;
                var seen = reads.Select(w => stations.Any(c => ApartFrom(w, c) <= reach)).ToList();
                for (double tick = startTick; tick < endTick; tick += f["sailEveryHours"] * TicksPerHour)
                {
                    int period = (int)(tick / TicksPerQuadrum) - firstQuadrum;
                    if (period < 0 || period >= periods) continue;
                    tallies[period].Add(Voyage(lane, reads, seen, tick / TicksPerHour, tilesPerDay, f, pattern, Place));
                }
            }
            if (!groups.TryGetValue(group, out Tally[]? sum)) groups[group] = sum = NewTallies(periods);
            for (int i = 0; i < periods; i++)
            {
                sum[i].Add(tallies[i]);
                whole[i].Add(tallies[i]);
            }
            JsonObject row = Row(key, tallies, null);
            row["lane"] = lane?.Count ?? 0;
            places.Add(row);
        }
    }

    /// <summary>The lane between two ports, as SeaLanes.Search finds it: the cheapest way over the water by <see cref="SeaLaneRule"/>, the ports' own
    /// tiles at its ends; null where there is none, or it is too long.</summary>
    static List<int>? Lane(int fromTile, int fromWater, int toTile, int toWater, Dictionary<int, Tile> tiles, Func<int, int, double> apart)
    {
        if (!tiles.ContainsKey(fromWater) || !tiles.ContainsKey(toWater)) return null;
        List<int>? water = TileRouteRule.Find(fromWater, toWater,
            id => tiles.TryGetValue(id, out Tile? t) ? t.Water.Where(tiles.ContainsKey) : Enumerable.Empty<int>(),
            id => SeaLaneRule.EnterCost(tiles[id].LandBeside, tiles[id].Depth),
            id => 0.9 * apart(id, toWater), SeaLaneRule.MostLooked);
        if (water == null || !SeaLaneRule.Sailable(water.Count)) return null;
        var lane = new List<int>(water.Count + 2);
        if (fromTile != fromWater) lane.Add(fromTile);
        lane.AddRange(water);
        if (toTile != toWater) lane.Add(toTile);
        return lane;
    }

    /// <summary>One coaster from her home port, as WorldObject_PhobosShip sails: what the sea did to her on the way.</summary>
    static Tally Voyage(List<int> lane, List<int> reads, List<bool> seen, double setOut, double tilesPerDay, Dictionary<string, double> f, SeaWindPattern pattern,
        Func<int, double, SeaPlace> place)
    {
        var tally = new Tally { Voyages = 1 };
        var way = new List<int>(Enumerable.Range(0, lane.Count));
        int step = 0;
        double along = 0, next = setOut, limit = f["limitMetres"], perHour = tilesPerDay / 24;
        bool homeward = false, weatherbound = false, caught = false, waited = false, anySeen = seen.Contains(true), warnedBack = false, warnedOnce = false;
        double turnedAt = 0;
        double end = setOut + f["mostDays"] * 24;
        for (double hour = setOut; ; hour += 1)
        {
            if (hour >= end)
            {
                tally.Lost = 1;
                break;
            }
            // LR66: at each of the radar's looks, a ship at sea within its reach is warned of rough sea on her lane ahead, and looks now.
            bool warning = false;
            // As the game: once a voyage, reading the sea a step of hours at a time over at most her hours left (the replay read hourly, past
            // her trip's end, and warned her again every hour after she ran on, so its warnings ran high).
            if (anySeen && !warnedOnce && hour < next && (hour - setOut) % SeaVoyageRule.RadarLookHours == 0)
            {
                bool roughSeen = false;
                int warnHours = SeaVoyageRule.HoursAhead((way.Count - 1 - step - along) / tilesPerDay * 24, (int)f["warningHours"]);
                foreach (int index in SeaVoyageRule.Readings(way.Count, step))
                {
                    int at = way[index];
                    if (!seen[at]) continue;
                    SeaHour sea = SeaRule.Worst(pattern, place(reads[at], hour), hour, warnHours, SeaVoyageRule.HoursStep);
                    if (sea.Waves > SeaVoyageRule.LimitAt(limit, false)) { roughSeen = true; break; }
                }
                if (SeaVoyageRule.RadarWarns(step == 0 && !homeward, homeward, roughSeen))
                {
                    warning = true;
                    warnedOnce = true;
                    next = hour;
                    tally.Warned = 1;
                }
            }
            if (hour >= next)
            {
                bool inPort = step == 0 && !homeward;
                next = hour + (inPort ? SeaVoyageRule.WaitingLookHours : SeaVoyageRule.AtSeaLookHours);
                if (!homeward)
                {
                    double share = way.Count < 2 ? 1 : Math.Clamp((step + along) / (way.Count - 1), 0, 1);
                    double hoursLeft = (way.Count - 1 - step - along) / tilesPerDay * 24;
                    int look = inPort ? Math.Max((int)f["lookHours"], (int)f["forecastHours"]) : (int)f["lookHours"];
                    int hours = SeaVoyageRule.HoursAhead(hoursLeft, look);
                    bool rough = false;
                    foreach (int index in SeaVoyageRule.Readings(way.Count, step))
                    {
                        int at = way[index];
                        SeaHour sea = SeaRule.Worst(pattern, place(reads[at], hour), hour, hours, SeaVoyageRule.HoursStep);
                        // The replay knows no sheltered harbour (no landforms are read), so every limit is her own.
                        if (sea.Waves > SeaVoyageRule.LimitAt(limit, false)) rough = true;
                    }
                    switch (SeaVoyageRule.Decide(inPort, rough, share))
                    {
                        case SeaChoice.Sail when weatherbound:
                            weatherbound = false;
                            break;
                        case SeaChoice.Wait when !weatherbound:
                            weatherbound = true;
                            waited = true;
                            break;
                        case SeaChoice.TurnBack:
                            var back = new List<int>();
                            for (int i = step; i >= 0; i--) back.Add(way[i]);
                            homeward = true;
                            if (warning)
                            {
                                warnedBack = true;
                                turnedAt = hour;
                            }
                            if (back.Count >= 2)
                            {
                                way = back;
                                step = 0;
                                along = 0;
                            }
                            tally.Turned = 1;
                            break;
                        case SeaChoice.PressOn:
                            tally.RanOn = 1;
                            break;
                    }
                }
            }
            if (weatherbound)
            {
                tally.WaitHours += 1;
                continue;
            }
            along += perHour;
            while (along >= 1 && step < way.Count - 1)
            {
                along -= 1;
                step++;
            }
            if (step >= way.Count - 1)
            {
                tally.TripHours = hour + 1 - setOut;
                if (warnedBack)
                {
                    tally.WarnedBack = 1;
                    tally.WarnedBackHours = hour + 1 - turnedAt;
                }
                break;
            }
            // Out on the water: the sea where she is now, against her limit.
            SeaHour here = SeaRule.At(pattern, place(reads[way[step]], hour), hour + 1);
            if (here.Waves > limit)
            {
                tally.CaughtHours += 1;
                caught = true;
            }
        }
        tally.Caught = caught ? 1 : 0;
        tally.Waited = waited ? 1 : 0;
        return tally;
    }

    static JsonObject Row(string? key, Tally[] tallies, string? name)
    {
        var row = new JsonObject
        {
            ["values"] = Figures(tallies, static t => t.Share),
            ["trends"] = Figures(tallies, static t => t.Share),
            ["states"] = new JsonArray(tallies.Select(static t => t.State < 0 ? null : (JsonNode)t.State).ToArray()),
            ["series"] = new JsonObject
            {
                ["voyages"] = Figures(tallies, static t => t.Voyages),
                ["caught out"] = Figures(tallies, static t => t.Caught),
                ["hours caught out"] = Figures(tallies, static t => t.CaughtHours),
                ["held in port"] = Figures(tallies, static t => t.Waited),
                ["hours held"] = Figures(tallies, static t => t.WaitHours),
                ["turned back"] = Figures(tallies, static t => t.Turned),
                ["ran on"] = Figures(tallies, static t => t.RanOn),
                ["given up"] = Figures(tallies, static t => t.Lost),
                ["hours sailing"] = Figures(tallies, static t => t.TripHours),
                ["warned"] = Figures(tallies, static t => t.Warned),
                ["turned back on a warning"] = Figures(tallies, static t => t.WarnedBack),
                ["hours back on a warning"] = Figures(tallies, static t => t.WarnedBackHours),
            },
        };
        if (key != null) row["key"] = key;
        if (name != null) row["name"] = name;
        return row;
    }

    static JsonArray Figures(Tally[] tallies, Func<Tally, double> of) =>
        new(tallies.Select(t => t.Voyages == 0 || double.IsNaN(of(t)) ? null : (JsonNode)Math.Round(of(t), 3)).ToArray());

    static JsonObject Numbers(Dictionary<string, double> figures)
    {
        var o = new JsonObject();
        foreach (KeyValuePair<string, double> pair in figures) o[pair.Key] = pair.Value;
        return o;
    }
}
