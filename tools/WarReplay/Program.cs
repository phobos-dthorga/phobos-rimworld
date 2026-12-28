using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using Phobos.Framework.Rules;

namespace Phobos.Tools.WarReplay;

/// <summary>
/// The war replay (docs/development/territories.md, TE17): a save's World War fought again from its start by the game's own rules
/// (<see cref="TerritoryRule"/>, <see cref="WorldWarRule"/>, <see cref="WarTensionRule"/>, <see cref="TownKindRule"/>, compiled from src/), for
/// phobos-modkit's <c>replay</c> command (its docs/replay.md gives the JSON in and out). Standard input: <c>{"figures": {name: value}, "inputs":
/// history}</c>, the history from <c>python scripts/war-replay.py inputs</c>. Standard output: each town's quadrums, by where it stood in the war.
/// <para><b>What is the game's and what is ours here.</b> The land, the fronts, the falls, the town kinds and the war's end are the rules' own.
/// <b>How a quadrum runs</b> mirrors <c>WorldWarKeeper.Turn</c> and <c>Territory.Seeds</c> (src/PhobosRadio/Services/WorldWar/WorldWarKeeper.cs,
/// src/PhobosFramework.World/WorldMap/Territory.cs), which are bound to the game and cannot be compiled here: the land is worked out from every town's
/// holder as the quadrum begins, the fronts weighed on it, the falls made, then each bloc's weariness judged. With <c>mode: "tension"</c> it
/// answers instead each pair of factions' border part now, by facing towns and by shared edges.</para>
/// </summary>
public static class Program
{
    static readonly string[] States = { "BehindTheLines", "OnAFront", "Fell", "HeldByTheEnemy" };

    sealed class Town
    {
        public int Id, Tile, Owner, Tech, People, Size, Usual;
        public string Key = "";
        public double X, Y, Z;
        public bool Kinded;
    }

    sealed class Faction
    {
        public int Id, Tech;
        public string Name = "";
        public bool PermanentEnemy, Humanlike, Player;
    }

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
        JsonNode? inputs = root?["inputs"];
        var territory = new TerritoryFigures();
        var world = new WorldWarFigures();
        var wars = new WarFigures();
        // The territory figures as our Def writes them (PhobosTerritoryRulesDef), over the code's own; the war figures have no Def of their own.
        foreach (KeyValuePair<string, JsonNode?> set in inputs?["territoryFigures"]?.AsObject() ?? new JsonObject()) Set(territory, set.Key, set.Value!.GetValue<double>());
        var defaults = Figures(territory, world, wars);
        defaults["byLand"] = 1;
        var f = new Dictionary<string, double>(defaults);
        foreach (KeyValuePair<string, JsonNode?> set in root?["figures"]?.AsObject() ?? new JsonObject())
        {
            if (!f.ContainsKey(set.Key))
            {
                Console.Error.WriteLine("No figure is named " + set.Key + ". The figures: " + string.Join(", ", defaults.Keys) + ".");
                return 1;
            }
            f[set.Key] = set.Value!.GetValue<double>();
            foreach (object figures in new object[] { territory, world, wars }) Set(figures, set.Key, f[set.Key]);
        }
        var answer = new JsonObject
        {
            ["states"] = new JsonArray(States.Select(static s => (JsonNode)s).ToArray()),
            ["figures"] = Numbers(f),
            ["defaults"] = Numbers(defaults),
        };
        int periods = inputs?["periods"]?.AsArray().Count ?? 0;
        if (inputs == null || inputs["tiles"] == null)
        {
            answer["places"] = new JsonArray();
            answer["groups"] = new JsonArray();
            answer["whole"] = new JsonObject { ["values"] = new JsonArray(), ["trends"] = new JsonArray(), ["states"] = new JsonArray() };
            Console.Out.WriteLine(answer.ToJsonString());
            return 0;
        }
        var world2 = new World(inputs, territory);
        if ((string?)inputs["mode"] == "townLand") answer["townLand"] = TownLand(world2, territory);
        else if ((string?)inputs["mode"] == "tension") Tension(world2, territory, world, wars, answer);
        else Fight(world2, inputs, periods, f["byLand"] > 0.5, territory, world, wars, answer);
        Console.Out.WriteLine(answer.ToJsonString());
        return 0;
    }

    // ---- The world as the save holds it ----

    sealed class World
    {
        public readonly TerritoryGraph Graph;
        public readonly double TileSize;
        public readonly List<Town> Towns = new();
        public readonly List<Town> Homes = new();
        public readonly Dictionary<int, Faction> Factions = new();
        public readonly Dictionary<string, int> FactionByRef = new();

        public World(JsonNode inputs, TerritoryFigures territory)
        {
            JsonNode tiles = inputs["tiles"]!;
            int count = tiles["count"]!.GetValue<int>();
            int[] offsets = Ints(tiles["offsets"]!), neighbours = Ints(tiles["neighbours"]!);
            byte[] water = Convert.FromBase64String((string)tiles["water"]!), hills = Convert.FromBase64String((string)tiles["hills"]!);
            byte[] biomeBytes = Convert.FromBase64String((string)tiles["biome"]!);
            var biomes = inputs["biomes"]!.AsArray().Select(static b => (Difficulty: (float)b!["difficulty"]!.GetValue<double>(), Impassable: b!["impassable"]!.GetValue<bool>())).ToList();
            var ground = new TerritoryGround[count];
            var cost = new float[count];
            for (int t = 0; t < count; t++)
            {
                var biome = biomes[BitConverter.ToUInt16(biomeBytes, t * 2)];
                ground[t] = WorldTileGroundRule.Ground(water[t] != 0, biome.Impassable, hills[t]);
                cost[t] = WorldTileGroundRule.Cost(biome.Difficulty, hills[t]);
            }
            Graph = new TerritoryGraph(offsets, neighbours, cost, ground);
            TileSize = inputs["tileSize"]!.GetValue<double>();
            foreach (KeyValuePair<string, JsonNode?> each in inputs["factions"]!.AsObject())
            {
                var faction = new Faction
                {
                    Id = each.Value!["id"]!.GetValue<int>(), Name = (string)each.Value["name"]!, Tech = each.Value["tech"]!.GetValue<int>(),
                    PermanentEnemy = each.Value["permanentEnemy"]!.GetValue<bool>(), Humanlike = each.Value["humanlike"]!.GetValue<bool>(),
                    Player = each.Value["player"]!.GetValue<bool>(),
                };
                Factions[faction.Id] = faction;
                FactionByRef[each.Key] = faction.Id;
            }
            int worldSeed = inputs["worldSeed"]!.GetValue<int>();
            var kinds = inputs["kinds"]!.AsArray().Select(static k => (Choice: new TownKindChoice(k!["minTech"]!.GetValue<int>(), k["maxTech"]!.GetValue<int>(),
                k["commonality"]!.GetValue<double>(), Array.Empty<string>(), k["size"]!.GetValue<int>()), People: k["people"]!.GetValue<int>())).ToList();
            var choices = kinds.Select(static k => k.Choice).ToList();
            foreach (JsonNode? node in inputs["towns"]!.AsArray()) Towns.Add(Place(node!, kinds, choices, worldSeed, true));
            foreach (JsonNode? node in inputs["homes"]!.AsArray()) Homes.Add(Place(node!, kinds, choices, worldSeed, false));
        }

        Town Place(JsonNode node, List<(TownKindChoice Choice, int People)> kinds, List<TownKindChoice> choices, int worldSeed, bool drawn)
        {
            var c = node["centre"]!.AsArray();
            var town = new Town
            {
                Id = node["id"]!.GetValue<int>(), Key = node["id"]!.GetValue<int>().ToString(System.Globalization.CultureInfo.InvariantCulture),
                Tile = node["tile"]!.GetValue<int>(), Owner = FactionByRef[(string)node["owner"]!],
                X = c[0]!.GetValue<double>(), Y = c[1]!.GetValue<double>(), Z = c[2]!.GetValue<double>(),
            };
            Faction owner = Factions[town.Owner];
            town.Tech = owner.Tech;
            if (!drawn || owner.Player || !owner.Humanlike) return town;
            // TownKinds.WorkOut, with no plan and no lean of the land: the town's own number among the kinds of its faction's level.
            int seed = HashCombineInt(town.Id, worldSeed);
            int at = TownKindRule.Pick(seed, owner.Tech, null, choices, null);
            if (at < 0) return town;
            town.Kinded = true;
            town.Size = kinds[at].Choice.Size;
            town.Usual = kinds[at].People;
            town.People = TownKindRule.People(seed, kinds[at].People, null);
            return town;
        }

        /// <summary>The game's Gen.HashCombineInt (RimWorld 1.7).</summary>
        static int HashCombineInt(int seed, int value) => (int)(seed ^ (value + 2654435769u + (seed << 6) + (seed >> 2)));

        static int[] Ints(JsonNode packed)
        {
            byte[] bytes = Convert.FromBase64String((string)packed!);
            var values = new int[bytes.Length / 4];
            Buffer.BlockCopy(bytes, 0, values, 0, bytes.Length);
            return values;
        }

        /// <summary>The game's ApproxDistanceInTiles: the angle between two tile centres over the mean tile size.</summary>
        public float Apart(Town a, Town b)
        {
            double la = Math.Sqrt(a.X * a.X + a.Y * a.Y + a.Z * a.Z), lb = Math.Sqrt(b.X * b.X + b.Y * b.Y + b.Z * b.Z);
            return (float)(Math.Acos(Math.Clamp((a.X * b.X + a.Y * b.Y + a.Z * b.Z) / (la * lb), -1, 1)) / TileSize);
        }

        /// <summary>
        /// The land now (Territory.Seeds): every town with a kind, held by its holder, and the colony's homes and outposts at a home's reach. The seed
        /// index of each town, or -1 for one that holds no land.
        /// </summary>
        public TerritoryMap Land(int[] holders, TerritoryFigures f, int[] seedOfTown) => TerritoryRule.Spread(Graph, Seeds(holders, f, seedOfTown), f);

        /// <summary>The seeds of <see cref="Land"/>, in its order.</summary>
        public List<TerritorySeed> Seeds(int[] holders, TerritoryFigures f, int[] seedOfTown)
        {
            var seeds = new List<TerritorySeed>();
            for (int i = 0; i < Towns.Count; i++)
            {
                Town town = Towns[i];
                seedOfTown[i] = -1;
                if (!town.Kinded) continue;
                seedOfTown[i] = seeds.Count;
                // TE18: a holder sworn enemy of all (pirates and the like) is never grown by the sharing of gaps, as Territory.Seeds says in the game.
                bool sworn = Factions.TryGetValue(holders[i], out Faction? holder) && holder.PermanentEnemy;
                seeds.Add(new TerritorySeed(town.Tile, holders[i], town.Owner, town.Id, TerritoryRule.Reach(town.Size, town.People, town.Usual, f), sworn));
            }
            foreach (Town home in Homes) seeds.Add(new TerritorySeed(home.Tile, home.Owner, home.Owner, home.Id, f.homeReach));
            return seeds;
        }
    }

    // ---- The war fought again ----

    static void Fight(World world, JsonNode inputs, int periods, bool byLand, TerritoryFigures territory, WorldWarFigures w, WarFigures wars, JsonObject answer)
    {
        JsonNode war = inputs["war"]!;
        var side = new Dictionary<int, int>();
        foreach (JsonNode? member in war["first"]!["members"]!.AsArray()) side[world.FactionByRef[(string)member!]] = 1;
        foreach (JsonNode? member in war["second"]!["members"]!.AsArray()) side[world.FactionByRef[(string)member!]] = 2;
        var starting1 = war["first"]!["startingTowns"]!.AsArray().Select(static t => t!.GetValue<int>()).ToHashSet();
        var starting2 = war["second"]!["startingTowns"]!.AsArray().Select(static t => t!.GetValue<int>()).ToHashSet();
        int SideOf(int faction) => side.TryGetValue(faction, out int s) ? s : 0;
        List<Town> towns = world.Towns;
        var index = new Dictionary<int, int>();
        for (int i = 0; i < towns.Count; i++) index[towns[i].Id] = i;
        // Both runs start where the war began: every town held by its owner.
        var holders = towns.Select(static t => t.Owner).ToArray();
        var seedOfTown = new int[towns.Count];
        var placeStates = towns.Select(_ => new JsonNode?[periods]).ToArray();
        var placeValues = towns.Select(_ => new JsonNode?[periods]).ToArray();
        var placeTrends = towns.Select(_ => new JsonNode?[periods]).ToArray();
        var wholeValues = new JsonNode?[periods];
        var wholeTrends = new JsonNode?[periods];
        var wholeStates = new JsonNode?[periods];
        var series = new Dictionary<string, JsonNode?[]>();
        foreach (string name in new[] { "towns on fronts", "falls", "held by the enemy", "pairs facing" }) series[name] = new JsonNode?[periods];
        int realOccupied = war["realOccupied"]?.GetValue<int>() ?? 0;
        int lastMoved = 0;
        string ended = "goes on";
        int? endedAt = null;
        for (int q = 0; q < periods; q++)
        {
            TerritoryMap land = world.Land(holders, territory, seedOfTown);
            TerritoryFacing? facing = byLand ? TerritoryRule.Facing(world.Graph, land, wars.frontWildSteps) : null;
            var sided = new List<int>();
            var fronts = new List<FrontTown>();
            for (int i = 0; i < towns.Count; i++)
            {
                int s = SideOf(holders[i]);
                if (s == 0) continue;
                sided.Add(i);
                fronts.Add(new FrontTown(s, holders[i], WorldWarRule.TownStrength(towns[i].People, world.Factions[holders[i]].Tech, 0, w), false));
            }
            var held = new List<FrontFall>();
            List<FrontFall> falls = WorldWarRule.Fronts(fronts, (a, b) => world.Apart(towns[sided[a]], towns[sided[b]]), static _ => 0f, w, out int onFronts, held,
                facing == null ? null : (a, b) => seedOfTown[sided[a]] >= 0 && seedOfTown[sided[b]] >= 0 && facing.Faces(seedOfTown[sided[a]], seedOfTown[sided[b]]));
            var fell = new HashSet<int>();
            foreach (FrontFall fall in falls)
            {
                int i = sided[fall.Town];
                // Taken back by its owner's own side, it is its owner's again; taken by the other, the taker holds it (WorldWarKeeper.Fronts).
                holders[i] = SideOf(towns[i].Owner) == SideOf(fall.Taker) ? towns[i].Owner : fall.Taker;
                fell.Add(i);
            }
            foreach (FrontFall each in falls.Concat(held))
            {
                int i = sided[each.Town];
                placeValues[i][q] = Math.Round(each.Attack, 1);
                placeTrends[i][q] = Math.Round(each.Defence, 1);
            }
            var onFront = new HashSet<int>(falls.Concat(held).Select(each => sided[each.Town]));
            int enemyHeld = 0;
            for (int i = 0; i < towns.Count; i++)
            {
                bool byEnemy = holders[i] != towns[i].Owner && SideOf(holders[i]) != SideOf(towns[i].Owner);
                if (byEnemy) enemyHeld++;
                placeStates[i][q] = fell.Contains(i) ? 2 : byEnemy ? 3 : onFront.Contains(i) ? 1 : 0;
            }
            if (falls.Count > 0) lastMoved = q;
            series["towns on fronts"][q] = onFronts;
            series["falls"][q] = falls.Count;
            series["held by the enemy"][q] = enemyHeld;
            series["pairs facing"][q] = facing?.Seeds.Count ?? 0;
            wholeValues[q] = enemyHeld;
            wholeTrends[q] = realOccupied;
            wholeStates[q] = falls.Count > 0 ? 2 : onFronts > 0 ? 1 : 0;
            // The war's end (WorldWarKeeper.Measure): each bloc's starting towns lost, a starting town gone from the map counted lost.
            BlocWeariness first = Weariness(starting1, starting2, 1, 2), second = Weariness(starting2, starting1, 2, 1);
            WorldWarEnd end = WorldWarRule.End(first, second, q - lastMoved, w);
            if (end != WorldWarEnd.None)
            {
                ended = end switch { WorldWarEnd.FirstWins => "the first bloc won", WorldWarEnd.SecondWins => "the second bloc won", _ => "a ceasefire" };
                endedAt = q;
                break;
            }
        }
        answer["outcome"] = new JsonObject { ["words"] = endedAt is int at ? ended + " after " + (at + 1) + " quadrums" : ended, ["quadrum"] = endedAt };

        BlocWeariness Weariness(HashSet<int> own, HashSet<int> other, int ownSide, int otherSide)
        {
            int lost = own.Count(id => !index.TryGetValue(id, out int i) || SideOf(holders[i]) == otherSide);
            int taken = other.Count(id => index.TryGetValue(id, out int i) && SideOf(holders[i]) == ownSide);
            return new BlocWeariness(WorldWarRule.Share(lost, own.Count), 0, WorldWarRule.Share(taken, other.Count));
        }

        var places = new JsonArray();
        var groups = new Dictionary<int, (int[] Held, int[] Front, int[] Fell, int[] All)>();
        for (int i = 0; i < towns.Count; i++)
        {
            if (SideOf(towns[i].Owner) == 0) continue;
            places.Add(new JsonObject
            {
                ["key"] = towns[i].Key, ["values"] = new JsonArray(placeValues[i]), ["trends"] = new JsonArray(placeTrends[i]),
                ["states"] = new JsonArray(placeStates[i]),
            });
            if (!groups.TryGetValue(towns[i].Owner, out var g)) groups[towns[i].Owner] = g = (new int[periods], new int[periods], new int[periods], new int[periods]);
            for (int q = 0; q < periods; q++)
            {
                if (placeStates[i][q] is not JsonNode state) continue;
                int value = state.GetValue<int>();
                g.All[q]++;
                if (value == 3) g.Held[q]++;
                else if (value == 2) g.Fell[q]++;
                else if (value == 1) g.Front[q]++;
            }
        }
        answer["places"] = places;
        answer["groups"] = new JsonArray(groups.OrderBy(static g => g.Key).Select(g => (JsonNode)new JsonObject
        {
            ["key"] = g.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), ["name"] = world.Factions[g.Key].Name,
            ["values"] = new JsonArray(Enumerable.Range(0, periods).Select(q => q > (endedAt ?? periods) ? null : (JsonNode)g.Value.Held[q]).ToArray()),
            ["trends"] = new JsonArray(Enumerable.Range(0, periods).Select(q => q > (endedAt ?? periods) ? null : (JsonNode)g.Value.Front[q]).ToArray()),
            ["states"] = new JsonArray(Enumerable.Range(0, periods).Select(q => q > (endedAt ?? periods) ? null
                : (JsonNode)(g.Value.Fell[q] > 0 ? 2 : g.Value.Held[q] > 0 ? 3 : g.Value.Front[q] > 0 ? 1 : 0)).ToArray()),
        }).ToArray());
        var seriesObject = new JsonObject();
        foreach (KeyValuePair<string, JsonNode?[]> each in series) seriesObject[each.Key] = new JsonArray(each.Value);
        answer["whole"] = new JsonObject
        {
            ["values"] = new JsonArray(wholeValues), ["trends"] = new JsonArray(wholeTrends), ["states"] = new JsonArray(wholeStates), ["series"] = seriesObject,
        };
    }

    // ---- Whose land each tile is ----

    /// <summary>The number of the town, home or outpost whose land each tile is, -1 for none, as packed 32-bit numbers: each town held by its owner. For
    /// scripts/economy-replay.py, which gives each town's places its own land (Framework 0.875.0).</summary>
    static string TownLand(World world, TerritoryFigures territory)
    {
        List<TerritorySeed> seeds = world.Seeds(world.Towns.Select(static t => t.Owner).ToArray(), territory, new int[world.Towns.Count]);
        TerritoryMap land = TerritoryRule.Spread(world.Graph, seeds, territory);
        var towns = new int[land.SeedOf.Length];
        for (int t = 0; t < towns.Length; t++) towns[t] = land.SeedOf[t] < 0 ? -1 : land.Seeds[land.SeedOf[t]].Age;
        var bytes = new byte[towns.Length * 4];
        Buffer.BlockCopy(towns, 0, bytes, 0, bytes.Length);
        return Convert.ToBase64String(bytes);
    }

    // ---- Tension's border part now ----

    /// <summary>
    /// Each pair of factions' border part now, both ways (WarTensions.Measure's border, and TE17's): the towns of either within a front's reach of the
    /// other's, full at borderFull; and the edges of border they share, touching and across wild land, full at borderEdgesFull. Pairs are those
    /// WarTensions may weigh, as near as the save says: two factions of people, neither a permanent enemy nor the colony's client with it.
    /// </summary>
    static void Tension(World world, TerritoryFigures territory, WorldWarFigures w, WarFigures wars, JsonObject answer)
    {
        List<Town> towns = world.Towns;
        var holders = towns.Select(static t => t.Owner).ToArray();
        var seedOfTown = new int[towns.Count];
        List<TerritorySeed> seeds = world.Seeds(holders, territory, seedOfTown);
        // What the game's worker thread does each working-out, timed here (the fault-read of 16 Dec 2026, D2): the spread, the facing, and the spread
        // again without the colony's own homes. Each run twice and the second kept, so the first's start-up is not counted.
        TerritoryMap land = TerritoryRule.Spread(world.Graph, seeds, territory);
        var clock = System.Diagnostics.Stopwatch.StartNew();
        land = TerritoryRule.Spread(world.Graph, seeds, territory);
        double spreadMs = clock.Elapsed.TotalMilliseconds;
        TerritoryFacing facing = TerritoryRule.Facing(world.Graph, land, wars.frontWildSteps);
        clock.Restart();
        facing = TerritoryRule.Facing(world.Graph, land, wars.frontWildSteps);
        double facingMs = clock.Elapsed.TotalMilliseconds;
        int colony = world.Factions.Values.FirstOrDefault(static each => each.Player)?.Id ?? TerritoryMap.Nobody;
        TerritoryBeneath beneath = colony >= 0 ? TerritoryRule.Beneath(world.Graph, seeds, land, colony, territory) : TerritoryBeneath.None;
        clock.Restart();
        if (colony >= 0) beneath = TerritoryRule.Beneath(world.Graph, seeds, land, colony, territory);
        double beneathMs = clock.Elapsed.TotalMilliseconds;
        var homesOn = new JsonArray();
        foreach (Town home in world.Homes)
        {
            int under = beneath.SeedAt(home.Tile);
            string on = under < 0 ? "" : world.Factions.TryGetValue(land.Seeds[under].Holder == colony ? land.Seeds[under].Owner : land.Seeds[under].Holder, out Faction? whose) ? whose.Name : "";
            homesOn.Add((JsonNode)new JsonObject { ["home"] = home.Id, ["on"] = on });
        }
        answer["beneath"] = new JsonObject
        {
            ["spreadMs"] = Math.Round(spreadMs, 1), ["facingMs"] = Math.Round(facingMs, 1), ["beneathMs"] = Math.Round(beneathMs, 1),
            ["colonyTiles"] = beneath.Under.Count, ["homes"] = homesOn,
        };
        bool May(int faction) => world.Factions[faction] is { Humanlike: true, PermanentEnemy: false };
        var near = new Dictionary<(int, int), (HashSet<int> A, HashSet<int> B)>();
        for (int i = 0; i < towns.Count; i++)
        for (int j = i + 1; j < towns.Count; j++)
        {
            int x = towns[i].Owner, y = towns[j].Owner;
            if (x == y || !May(x) || !May(y) || world.Apart(towns[i], towns[j]) >= w.frontTiles) continue;
            var key = x < y ? (x, y) : (y, x);
            if (!near.TryGetValue(key, out var pair)) near[key] = pair = (new HashSet<int>(), new HashSet<int>());
            (x < y ? pair.A : pair.B).Add(i);
            (x < y ? pair.B : pair.A).Add(j);
        }
        var keys = new HashSet<(int, int)>(near.Keys);
        foreach ((int a, int b) in facing.Holders.Keys)
            if (world.Factions.ContainsKey(a) && world.Factions.ContainsKey(b) && May(a) && May(b)) keys.Add((a, b));
        var pairs = keys.Select(key =>
        {
            int count = near.TryGetValue(key, out var pair) ? pair.A.Count + pair.B.Count : 0;
            int edges = facing.BorderOf(key.Item1, key.Item2);
            return (Key: key, Facing: count, Edges: edges, Old: wars.borderWeight * WarTensionRule.Border(count, wars), New: wars.borderWeight * WarTensionRule.BorderByLand(edges, wars));
        }).OrderByDescending(static p => Math.Max(p.Old, p.New)).ThenBy(static p => p.Key).ToList();
        // The land itself (Framework 0.699.0): how much is held, and how much of that the closing and the pockets filled, so a change to closeSteps
        // or gapMost can be weighed on a real world before it ships.
        var unfilled = Copy(territory);
        unfilled.closeSteps = 0;
        unfilled.gapMost = 0;
        unfilled.joinSteps = 0;
        unfilled.fillWidth = 0;
        TerritoryMap bare = world.Land(holders, unfilled, new int[towns.Count]);
        int Land(TerritoryMap map) => Enumerable.Range(0, map.SeedOf.Length).Count(n => map.SeedOf[n] >= 0 && world.Graph.Ground[n] == TerritoryGround.Land);
        answer["land"] = new JsonObject
        {
            ["tiles"] = world.Graph.Ground.Count(static g => g == TerritoryGround.Land), ["held"] = Land(land), ["unfilled"] = Land(bare),
            ["closeSteps"] = territory.closeSteps, ["gapMost"] = territory.gapMost, ["joinSteps"] = territory.joinSteps,
            ["pieces"] = Pieces(world.Graph, land), ["piecesUnfilled"] = Pieces(world.Graph, bare),
        };
        JsonObject unheld = Unheld(world, land);
        if (territory.fillWidth > 0)
        {
            // TE18's own measure (territories.md, "A second look"): the outer wild, fringe and deep, as it lay before the sharing of gaps, and how much
            // of it is still nobody's after. The fringe and deep figures above are measured from the land as it is now, whose edges stand nearer the
            // wild once gaps are shared, so they alone cannot say whether the wild was kept.
            var unshared = Copy(territory);
            unshared.fillWidth = 0;
            TerritoryMap before = world.Land(holders, unshared, new int[towns.Count]);
            var outerOf = new byte[world.Graph.Count];
            JsonObject was = Unheld(world, before, outerOf);
            int fringeKept = 0, deepKept = 0;
            for (int n = 0; n < outerOf.Length; n++)
            {
                if (outerOf[n] == 0 || land.SeedOf[n] >= 0) continue;
                if (outerOf[n] == OuterFringe) fringeKept++;
                else deepKept++;
            }
            unheld["outer"] = new JsonObject
            {
                ["heldBefore"] = was["held"]!.GetValue<int>(), ["fringeBefore"] = was["fringe"]!.GetValue<int>(), ["deepBefore"] = was["deep"]!.GetValue<int>(),
                ["fringeKept"] = fringeKept, ["deepKept"] = deepKept, ["fillWidth"] = territory.fillWidth,
            };
        }
        answer["unheld"] = unheld;
        answer["enclosed"] = Enclosed(world, holders, territory, land);
        answer["neighbours"] = Neighbours(world, land, seedOfTown);
        answer["borderWeight"] = wars.borderWeight;
        answer["borderFull"] = wars.borderFull;
        answer["borderEdgesFull"] = wars.borderEdgesFull;
        answer["pairs"] = new JsonArray(pairs.Select(p => (JsonNode)new JsonObject
        {
            ["a"] = world.Factions[p.Key.Item1].Name, ["b"] = world.Factions[p.Key.Item2].Name, ["facing"] = p.Facing, ["edges"] = p.Edges,
            ["old"] = Math.Round(p.Old, 4), ["new"] = Math.Round(p.New, 4),
        }).ToArray());
        answer["places"] = new JsonArray();
        answer["groups"] = new JsonArray();
        answer["whole"] = new JsonObject { ["values"] = new JsonArray(), ["trends"] = new JsonArray(), ["states"] = new JsonArray() };
    }

    /// <summary>
    /// What TE19 gives on TE18's land (territories.md, "TE19 as built"; the owner's card te-fill-ground): the land worked out three ways, without
    /// TE19, with its enclosed ground alone (impassable ground and lakes) and with its narrow sea too, and for each the impassable ground and the
    /// water held. Water held without TE19 is TE2's coastal water; what the enclosed ground adds is lakes (and the coastal water they swallow), and
    /// what the narrow sea adds on top, straits and bays. With the factions that gained the most.
    /// </summary>
    static JsonObject Enclosed(World world, int[] holders, TerritoryFigures territory, TerritoryMap land)
    {
        TerritoryGraph graph = world.Graph;
        var plain = Copy(territory);
        plain.encloseGround = false;
        plain.narrowSeaWidth = 0;
        var groundOnly = Copy(territory);
        groundOnly.narrowSeaWidth = 0;
        TerritoryMap before = world.Land(holders, plain, new int[world.Towns.Count]);
        TerritoryMap enclosed = world.Land(holders, groundOnly, new int[world.Towns.Count]);
        int Held(TerritoryMap map, TerritoryGround ground) => Enumerable.Range(0, graph.Count).Count(n => map.SeedOf[n] >= 0 && graph.Ground[n] == ground);
        JsonObject Stage(TerritoryMap map) => new()
        {
            ["impassable"] = Held(map, TerritoryGround.Impassable), ["water"] = Held(map, TerritoryGround.Water),
        };
        // Who gained: impassable ground and water held now and not before, by holder.
        var gained = new Dictionary<int, (int Impassable, int Water)>();
        for (int n = 0; n < graph.Count; n++)
        {
            if (land.SeedOf[n] < 0 || before.SeedOf[n] >= 0 || graph.Ground[n] == TerritoryGround.Land) continue;
            int holder = land.Seeds[land.SeedOf[n]].Holder;
            (int i, int w) = gained.GetValueOrDefault(holder);
            gained[holder] = graph.Ground[n] == TerritoryGround.Impassable ? (i + 1, w) : (i, w + 1);
        }
        string Name(int holder) => world.Factions.TryGetValue(holder, out Faction? f) ? f.Name : "?";
        return new JsonObject
        {
            ["stretches"] = Stretches(world, before),
            ["encloseGround"] = territory.encloseGround, ["narrowSeaWidth"] = territory.narrowSeaWidth,
            ["impassableTiles"] = graph.Ground.Count(static g => g == TerritoryGround.Impassable),
            ["waterTiles"] = graph.Ground.Count(static g => g == TerritoryGround.Water),
            ["before"] = Stage(before), ["enclosed"] = Stage(enclosed), ["after"] = Stage(land),
            ["areaBefore"] = before.Held, ["areaAfter"] = land.Held,
            ["factions"] = new JsonArray(gained.OrderByDescending(static p => p.Value.Impassable + p.Value.Water).ThenBy(static p => p.Key).Select(p => (JsonNode)new JsonObject
            {
                ["name"] = Name(p.Key), ["impassable"] = p.Value.Impassable, ["water"] = p.Value.Water,
            }).ToArray()),
        };
    }

    /// <summary>The kinds of stretch <see cref="Stretches"/> sorts by, in its order.</summary>
    static readonly string[] StretchKinds = { "open", "one", "sworn", "wild", "two", "none" };

    /// <summary>
    /// Why ground no town may claim is or is not enclosed (TE19), on the land without it: each connected stretch of impassable ground and water
    /// together (as TE19 joins them), the largest, the world's open sea, counted apart ("open"), the rest by the land beside them: one land group's
    /// alone ("one", what TE19 holds), a sworn enemy's alone ("sworn"), any nobody's land among it ("wild"), two or more groups' ("two"), or no land
    /// at all ("none"). A report of shape, worked out here, not the rule's own search; with each kind's stretches, impassable tiles and water tiles.
    /// </summary>
    static JsonObject Stretches(World world, TerritoryMap map)
    {
        TerritoryGraph graph = world.Graph;
        int count = graph.Count;
        var stretchOf = new int[count];
        Array.Fill(stretchOf, -1);
        var found = new List<(int Impassable, int Water, string Kind)>();
        var stack = new Stack<int>();
        (int, int) Group(int node) => (map.Seeds[map.SeedOf[node]].Holder, map.Seeds[map.SeedOf[node]].Owner);
        for (int start = 0; start < count; start++)
        {
            if (graph.Ground[start] == TerritoryGround.Land || stretchOf[start] >= 0) continue;
            int id = found.Count, impassable = 0, water = 0;
            bool wild = false, mixed = false, sworn = false, any = false;
            (int, int) group = default;
            stretchOf[start] = id;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int at = stack.Pop();
                if (graph.Ground[at] == TerritoryGround.Impassable) impassable++;
                else water++;
                for (int i = graph.Offsets[at], end = graph.Offsets[at + 1]; i < end; i++)
                {
                    int next = graph.Neighbours[i];
                    if (graph.Ground[next] != TerritoryGround.Land)
                    {
                        if (stretchOf[next] < 0)
                        {
                            stretchOf[next] = id;
                            stack.Push(next);
                        }
                        continue;
                    }
                    if (map.SeedOf[next] < 0) { wild = true; continue; }
                    if (!any) { group = Group(next); any = true; }
                    else if (Group(next) != group) mixed = true;
                    if (map.Seeds[map.SeedOf[next]].Sworn) sworn = true;
                }
            }
            string kind = !any && !wild ? "none" : wild ? "wild" : mixed ? "two" : sworn ? "sworn" : "one";
            found.Add((impassable, water, kind));
        }
        int largest = found.Count == 0 ? -1 : found.Select((s, i) => (Size: s.Impassable + s.Water, i)).Max().i;
        var tally = StretchKinds.ToDictionary(static k => k, static _ => (Stretches: 0, Impassable: 0, Water: 0));
        for (int s = 0; s < found.Count; s++)
        {
            string kind = s == largest ? "open" : found[s].Kind;
            (int n, int i, int w) = tally[kind];
            tally[kind] = (n + 1, i + found[s].Impassable, w + found[s].Water);
        }
        return new JsonObject(StretchKinds.Select(k => new KeyValuePair<string, JsonNode?>(k, new JsonObject
        {
            ["stretches"] = tally[k].Stretches, ["impassable"] = tally[k].Impassable, ["water"] = tally[k].Water,
        })));
    }

    /// <summary>
    /// How many separate pieces the land falls into (0.716.0): land tiles of one land group (a holder and an owner) joined through each other, so a
    /// faction whose towns stand as separate blobs counts one piece for each.
    /// </summary>
    static int Pieces(TerritoryGraph graph, TerritoryMap map) => PieceIds(graph, map, out _);

    /// <summary>Each held land tile's piece (as <see cref="Pieces"/> counts them), -1 elsewhere; the count of pieces is returned.</summary>
    static int PieceIds(TerritoryGraph graph, TerritoryMap map, out int[] piece)
    {
        int count = graph.Count, pieces = 0;
        piece = new int[count];
        Array.Fill(piece, -1);
        var stack = new Stack<int>();
        (int, int) Group(int node) => (map.Seeds[map.SeedOf[node]].Holder, map.Seeds[map.SeedOf[node]].Owner);
        for (int start = 0; start < count; start++)
        {
            if (piece[start] >= 0 || map.SeedOf[start] < 0 || graph.Ground[start] != TerritoryGround.Land) continue;
            int id = pieces++;
            (int, int) group = Group(start);
            piece[start] = id;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int at = stack.Pop();
                for (int i = graph.Offsets[at], end = graph.Offsets[at + 1]; i < end; i++)
                {
                    int next = graph.Neighbours[i];
                    if (piece[next] >= 0 || map.SeedOf[next] < 0 || graph.Ground[next] != TerritoryGround.Land || Group(next) != group) continue;
                    piece[next] = id;
                    stack.Push(next);
                }
            }
        }
        return pieces;
    }

    /// <summary>The distances between two towns the neighbours report sorts by, in tiles (the game's distance between tile centres).</summary>
    static readonly int[] NeighbourBands = { 10, 20, 30 };

    /// <summary>
    /// The owner's words taken as they stand (card wi4-land, 18 Dec 2026: land "not filling out in-between the towns"): every pair of towns with land
    /// standing within 30 tiles of each other, and whether their land meets: one piece, or two pieces that touch. By distance, and by whether the
    /// two are held by one faction or two, a sworn enemy of all (pirates and the like) counted apart.
    /// </summary>
    static JsonObject Neighbours(World world, TerritoryMap land, int[] seedOfTown)
    {
        TerritoryGraph graph = world.Graph;
        PieceIds(graph, land, out int[] piece);
        var touching = new HashSet<(int, int)>();
        for (int n = 0; n < graph.Count; n++)
        {
            if (piece[n] < 0) continue;
            for (int i = graph.Offsets[n], end = graph.Offsets[n + 1]; i < end; i++)
            {
                int m = graph.Neighbours[i];
                if (piece[m] >= 0 && piece[m] != piece[n]) touching.Add(piece[n] < piece[m] ? (piece[n], piece[m]) : (piece[m], piece[n]));
            }
        }
        bool Sworn(int holder) => world.Factions.TryGetValue(holder, out Faction? f) && f.PermanentEnemy;
        var kinds = new[] { "one", "two", "sworn" };
        var met = new Dictionary<(string, int), int>();
        var apart = new Dictionary<(string, int), int>();
        var noWay = new Dictionary<(string, int), int>();
        var ways = new Dictionary<int, Dictionary<int, int>>();
        List<Town> towns = world.Towns;
        for (int i = 0; i < towns.Count; i++)
        {
            if (seedOfTown[i] < 0) continue;
            for (int j = i + 1; j < towns.Count; j++)
            {
                if (seedOfTown[j] < 0) continue;
                float tiles = world.Apart(towns[i], towns[j]);
                int band = Array.FindIndex(NeighbourBands, b => tiles <= b);
                if (band < 0) continue;
                TerritorySeed a = land.Seeds[seedOfTown[i]], b = land.Seeds[seedOfTown[j]];
                int pa = piece[a.Node], pb = piece[b.Node];
                bool meets = pa >= 0 && pb >= 0 && (pa == pb || touching.Contains(pa < pb ? (pa, pb) : (pb, pa)));
                string kind = Sworn(a.Holder) || Sworn(b.Holder) ? "sworn" : a.Holder == b.Holder ? "one" : "two";
                var key = (kind, band);
                if (meets) { met[key] = met.GetValueOrDefault(key) + 1; continue; }
                apart[key] = apart.GetValueOrDefault(key) + 1;
                // A way over land between them, no longer than half as far again as they stand apart: none means sea or impassable ground between.
                if (!ways.TryGetValue(i, out Dictionary<int, int>? steps)) ways[i] = steps = LandSteps(graph, a.Node, (int)(NeighbourBands[^1] * 1.5f) + 2);
                if (!steps.TryGetValue(b.Node, out int way) || way > tiles * 1.5f + 2) noWay[key] = noWay.GetValueOrDefault(key) + 1;
            }
        }
        return new JsonObject
        {
            ["bands"] = new JsonArray(NeighbourBands.Select((tiles, band) => (JsonNode)new JsonObject
            {
                ["tiles"] = tiles,
                ["kinds"] = new JsonObject(kinds.Select(k => new KeyValuePair<string, JsonNode?>(k, new JsonObject
                {
                    ["met"] = met.GetValueOrDefault((k, band)), ["apart"] = apart.GetValueOrDefault((k, band)),
                    ["noWay"] = noWay.GetValueOrDefault((k, band)),
                }))),
            }).ToArray()),
        };
    }

    /// <summary>Steps over land alone (anyone's or nobody's, never water or impassable ground) from one tile, up to a limit.</summary>
    static Dictionary<int, int> LandSteps(TerritoryGraph graph, int start, int limit)
    {
        var steps = new Dictionary<int, int> { [start] = 0 };
        var queue = new Queue<int>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            int at = queue.Dequeue(), next = steps[at] + 1;
            if (next > limit) continue;
            for (int i = graph.Offsets[at], end = graph.Offsets[at + 1]; i < end; i++)
            {
                int to = graph.Neighbours[i];
                if (graph.Ground[to] != TerritoryGround.Land || steps.ContainsKey(to)) continue;
                steps[to] = next;
                queue.Enqueue(to);
            }
        }
        return steps;
    }

    /// <summary>The widths of gap the unheld-land report sorts by, in tiles across.</summary>
    static readonly int[] GapWidths = { 6, 10, 20, 30, 40 };

    /// <summary>The gap width the per-faction and per-pair tables count to.</summary>
    const int TableWidth = 30;

    /// <summary>How near held land a tile counts as its fringe, in steps, when no second piece is near.</summary>
    const int FringeSteps = 10;

    /// <summary>What <see cref="Unheld"/> writes into its outer array for a tile of the fringe, and of the deep wild; 0 for every other tile.</summary>
    const byte OuterFringe = 1, OuterDeep = 2;

    /// <summary>
    /// Where the land nobody holds lies (card wi4-land, 18 Dec 2026): from every piece of held land at once, a search in steps over unheld land
    /// only (never across water, impassable ground or anyone's land), keeping for each unheld tile its two nearest separate pieces. A tile with two
    /// pieces near enough lies in a gap between them, as wide as its two distances less one: within one faction's land (both pieces held by it,
    /// towns it holds until the peace included) or between two factions'. A tile near only one piece is its fringe; one far from all is deep wild;
    /// one no held land reaches stands on ground with no town (an island, a cut-off valley). Steps, not ground cost: a report of shape, not the
    /// rule's own measure. With <paramref name="outerOf"/>, each tile of the fringe and of the deep wild is marked in it.
    /// </summary>
    static JsonObject Unheld(World world, TerritoryMap land, byte[]? outerOf = null)
    {
        TerritoryGraph graph = world.Graph;
        int count = graph.Count;
        int pieces = PieceIds(graph, land, out int[] piece);
        var label1 = new int[count];
        var label2 = new int[count];
        var dist1 = new int[count];
        var dist2 = new int[count];
        Array.Fill(label1, -1);
        Array.Fill(label2, -1);
        var queue = new Queue<(int Node, int Label, int Dist)>();
        for (int n = 0; n < count; n++)
            if (piece[n] >= 0) queue.Enqueue((n, piece[n], 0));
        while (queue.Count > 0)
        {
            (int at, int label, int dist) = queue.Dequeue();
            for (int i = graph.Offsets[at], end = graph.Offsets[at + 1]; i < end; i++)
            {
                int next = graph.Neighbours[i];
                if (land.SeedOf[next] >= 0 || graph.Ground[next] != TerritoryGround.Land || label1[next] == label || label2[next] == label) continue;
                if (label1[next] < 0) { label1[next] = label; dist1[next] = dist + 1; }
                else if (label2[next] < 0) { label2[next] = label; dist2[next] = dist + 1; }
                else continue;
                queue.Enqueue((next, label, dist + 1));
            }
        }
        // Each piece's holder (who has it now), and whether that faction is a sworn enemy of all (pirates and the like).
        var holderOf = new int[pieces];
        for (int n = 0; n < count; n++)
            if (piece[n] >= 0) holderOf[piece[n]] = land.Seeds[land.SeedOf[n]].Holder;
        bool Sworn(int holder) => world.Factions.TryGetValue(holder, out Faction? f) && f.PermanentEnemy;
        string Name(int holder) => world.Factions.TryGetValue(holder, out Faction? f) ? f.Name : "?";
        int widest = GapWidths[^1];
        var withinOne = new int[GapWidths.Length];
        var betweenTwo = new int[GapWidths.Length];
        var betweenSworn = new int[GapWidths.Length];
        int fringe = 0, deep = 0, noTown = 0, unheld = 0;
        var byFaction = new Dictionary<int, int>();
        var byPair = new Dictionary<(int, int), int>();
        for (int n = 0; n < count; n++)
        {
            if (graph.Ground[n] != TerritoryGround.Land || land.SeedOf[n] >= 0) continue;
            unheld++;
            if (label1[n] < 0) { noTown++; continue; }
            int width = label2[n] >= 0 ? dist1[n] + dist2[n] - 1 : int.MaxValue;
            if (width <= widest)
            {
                int a = holderOf[label1[n]], b = holderOf[label2[n]];
                for (int w = 0; w < GapWidths.Length; w++)
                {
                    if (width > GapWidths[w]) continue;
                    if (a == b) withinOne[w]++;
                    else
                    {
                        betweenTwo[w]++;
                        if (Sworn(a) || Sworn(b)) betweenSworn[w]++;
                    }
                }
                if (width <= TableWidth)
                {
                    if (a == b) byFaction[a] = byFaction.GetValueOrDefault(a) + 1;
                    else
                    {
                        var key = a < b ? (a, b) : (b, a);
                        byPair[key] = byPair.GetValueOrDefault(key) + 1;
                    }
                }
                continue;
            }
            if (dist1[n] <= FringeSteps) fringe++;
            else deep++;
            if (outerOf != null) outerOf[n] = dist1[n] <= FringeSteps ? OuterFringe : OuterDeep;
        }
        return new JsonObject
        {
            ["landTiles"] = graph.Ground.Count(static g => g == TerritoryGround.Land),
            ["impassableTiles"] = graph.Ground.Count(static g => g == TerritoryGround.Impassable),
            ["held"] = Enumerable.Range(0, count).Count(n => land.SeedOf[n] >= 0 && graph.Ground[n] == TerritoryGround.Land),
            ["unheld"] = unheld, ["fringe"] = fringe, ["deep"] = deep, ["noTown"] = noTown, ["fringeSteps"] = FringeSteps,
            ["tableWidth"] = TableWidth,
            ["widths"] = new JsonArray(GapWidths.Select((w, i) => (JsonNode)new JsonObject
            {
                ["width"] = w, ["withinOne"] = withinOne[i], ["betweenTwo"] = betweenTwo[i], ["betweenSworn"] = betweenSworn[i],
            }).ToArray()),
            ["factions"] = new JsonArray(byFaction.OrderByDescending(static p => p.Value).Select(p => (JsonNode)new JsonObject
            {
                ["name"] = Name(p.Key), ["sworn"] = Sworn(p.Key), ["tiles"] = p.Value, ["area"] = land.AreaOf(p.Key),
            }).ToArray()),
            ["pairs"] = new JsonArray(byPair.OrderByDescending(static p => p.Value).Select(p => (JsonNode)new JsonObject
            {
                ["a"] = Name(p.Key.Item1), ["b"] = Name(p.Key.Item2), ["sworn"] = Sworn(p.Key.Item1) || Sworn(p.Key.Item2), ["tiles"] = p.Value,
            }).ToArray()),
        };
    }

    /// <summary>A copy of the territory figures, every field, so one run can work out the land a second way.</summary>
    static TerritoryFigures Copy(TerritoryFigures f)
    {
        var copy = new TerritoryFigures();
        foreach (System.Reflection.FieldInfo field in typeof(TerritoryFigures).GetFields()) field.SetValue(copy, field.GetValue(f));
        return copy;
    }

    // ---- Figures by name ----

    /// <summary>Every number field of the three figure sets, by its name, the first set's where two share one; a switch (TE19's encloseGround) as 1 or 0.</summary>
    static Dictionary<string, double> Figures(params object[] sets)
    {
        var all = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (object set in sets)
            foreach (FieldInfo field in set.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                if ((field.FieldType == typeof(float) || field.FieldType == typeof(int) || field.FieldType == typeof(bool)) && !all.ContainsKey(field.Name))
                    all[field.Name] = Convert.ToDouble(field.GetValue(set), System.Globalization.CultureInfo.InvariantCulture);
        return all;
    }

    static void Set(object set, string name, double value)
    {
        FieldInfo? field = set.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
        if (field?.FieldType == typeof(float)) field.SetValue(set, (float)value);
        else if (field?.FieldType == typeof(int)) field.SetValue(set, (int)Math.Round(value));
        else if (field?.FieldType == typeof(bool)) field.SetValue(set, value != 0);
    }

    static JsonObject Numbers(Dictionary<string, double> figures)
    {
        var o = new JsonObject();
        foreach (KeyValuePair<string, double> pair in figures) o[pair.Key] = pair.Value;
        return o;
    }
}
