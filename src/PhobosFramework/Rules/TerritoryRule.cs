using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// The figures of territory (Framework 0.695.0; docs/development/territories.md, TE2 to TE5 and TE13). <b>Every figure here is the agent's [A]</b>, for
/// the owner to tune in play; they live on <c>PhobosTerritoryRulesDef</c>, so a pack of Defs can change them.
/// </summary>
public sealed class TerritoryFigures
{
    /// <summary>A town's first steps cost the same over any ground, so a town in the hills still holds the land round it (TE2; RimPacts uses 8).</summary>
    public int flatSteps = 3;
    /// <summary>How far each size of town reaches, in steps of flat ground (TE3): a village, a town, a large town, a city.</summary>
    public float villageReach = 4f, townReach = 6f, largeTownReach = 7f, cityReach = 8f;
    /// <summary>How far a home or an outpost of the colony's reaches: a village's (TE1, the owner's card T7).</summary>
    public float homeReach = 4f;
    /// <summary>The most steps a town's people add to or take from its reach, one for each doubling or halving (TE3, the owner's card T2).</summary>
    public int peopleStepsMost = 2;
    /// <summary>How many tiles of sea off a coastal town's land are its holder's (TE2, the owner's card T6).</summary>
    public int seaTiles = 2;
    /// <summary>A pocket of nobody's land this size or smaller, wholly inside one faction's land, is theirs (TE5; 2 until 0.699.0).</summary>
    public int gapMost = 30;
    /// <summary>
    /// How far a faction's land closes over the nobody's land between its own pieces (TE5, the owner's go of 15 Dec 2026): grown this many steps,
    /// then shrunk back as many, so a gap up to about twice this wide between two pieces is filled, and open wild land is not. 0 turns it off.
    /// </summary>
    public int closeSteps = 3;
    /// <summary>
    /// Two towns of one faction this many steps apart or fewer, over land neither sea, impassable ground nor another's land, are joined (TE5's join,
    /// the owner's card of 15 Dec 2026, "Join near towns"): the nobody's land between them is theirs. 0 turns it off. Towns held until the peace are
    /// never joined.
    /// </summary>
    public int joinSteps = 20;
    /// <summary>
    /// How wide the join between two towns is: a node is in it when its steps from the two towns sum to no more than their distance and this share of
    /// it again (at least two steps), a lens, widest halfway.
    /// </summary>
    public float joinWiden = 0.3f;
    /// <summary>
    /// The widest gap of nobody's land, in tiles across, that is shared out between the two pieces of land either side of it (TE18, the owner's card
    /// te-fill-width of 18 Dec 2026, "Gaps up to 30 tiles across"): each tile goes to the nearer piece, the older town on a tie, so the two meet. Counted
    /// in plain tiles over nobody's land, never ground cost. 0 turns it off.
    /// </summary>
    public int fillWidth = 30;
    /// <summary>
    /// Whether ground no town may claim is held where one land group's land encloses it (TE19, the owner's card te-fill-ground of 18 Dec 2026, "That,
    /// and lakes and narrow sea enclosed by one faction's land"): a stretch of impassable ground and inland water, every land tile beside which is
    /// that group's, is theirs. For the look and the inspect line only: no place stands on impassable ground and no caravan crosses it. Never for a
    /// sworn enemy of all. False turns it off.
    /// </summary>
    public bool encloseGround = true;
    /// <summary>
    /// The widest water between two shores of one land group that is theirs (TE19, card te-fill-ground: "narrow sea"): a strait or a bay. Their land
    /// is grown half this far over the water, rounded up, then shrunk back as far from open water, wild coast and anyone else's land, so water up to
    /// about this wide between their shores is left theirs. Never for a sworn enemy of all. 0 turns it off.
    /// </summary>
    public int narrowSeaWidth = 6;
    /// <summary>A faction's land that grows or shrinks by this share in one working-out is world news (TE13).</summary>
    public float newsShare = 0.1f;
    /// <summary>The least a step of ground costs, so a biome with an unusually low movement difficulty does not let a town reach without end.</summary>
    public float leastStep = 1f;
    /// <summary>
    /// How much longer each step on another faction's land takes without a passage treaty (the passage treaty; territories.md, PA2):
    /// a fifth, keeping off their roads and round their posts. RimPacts' passage zone sped a caravan by the same 1.2 [A].
    /// </summary>
    public float crossingSlower = 0.2f;
    /// <summary>The hours a caravan waits at the border, each time it enters another faction's land without a passage treaty (PA3) [A].</summary>
    public float borderWaitHours = 2f;
}

/// <summary>What a node of the graph is: land a town may claim, water that may be claimed only off a coast, or ground never claimed.</summary>
public enum TerritoryGround : byte
{
    Land,
    Water,
    Impassable,
}

/// <summary>
/// The graph territory spreads over (TE11, TE16): nodes with their neighbours packed in one array (a node's run from <see cref="Offsets"/>[n] to
/// <see cref="Offsets"/>[n + 1]), what each costs to enter, and what kind of ground it is. Plain arrays, so it may be searched on a worker thread.
/// A game supplies its own: RimWorld's world tiles, a region map, a sector grid.
/// </summary>
public sealed class TerritoryGraph
{
    public readonly int[] Offsets;
    public readonly int[] Neighbours;
    public readonly float[] Cost;
    public readonly TerritoryGround[] Ground;

    public int Count => Ground.Length;

    public TerritoryGraph(int[] offsets, int[] neighbours, float[] cost, TerritoryGround[] ground)
    {
        if (offsets.Length != ground.Length + 1) throw new ArgumentException("offsets must hold one more entry than there are nodes", nameof(offsets));
        if (cost.Length != ground.Length) throw new ArgumentException("cost must hold one entry for each node", nameof(cost));
        if (offsets[^1] != neighbours.Length) throw new ArgumentException("the last offset must be the number of neighbours", nameof(offsets));
        Offsets = offsets;
        Neighbours = neighbours;
        Cost = cost;
        Ground = ground;
    }

    /// <summary>A graph from a list of each node's neighbours: for tests, and for games whose maps are small.</summary>
    public static TerritoryGraph From(IReadOnlyList<int[]> beside, float[] cost, TerritoryGround[] ground)
    {
        var offsets = new int[beside.Count + 1];
        var all = new List<int>();
        for (int n = 0; n < beside.Count; n++)
        {
            offsets[n] = all.Count;
            all.AddRange(beside[n]);
        }
        offsets[beside.Count] = all.Count;
        return new TerritoryGraph(offsets, all.ToArray(), cost, ground);
    }
}

/// <summary>
/// One seed of land (TE1): the node a town stands on, the faction that holds it now and the one that owns it (the same, unless the town is held against
/// its owner), its age (the older wins a tie, TE4: the town's world-object ID), its reach, a cost budget in steps of flat ground (TE3), and whether its
/// holder is a sworn enemy of all (pirates and the like), whose land the sharing of gaps never grows (TE18, the owner's card te-fill-sworn).
/// </summary>
public readonly record struct TerritorySeed(int Node, int Holder, int Owner, int Age, float Reach, bool Sworn = false)
{
    /// <summary>Whether the town is held by a faction other than its owner (the owner's card T3).</summary>
    public bool Occupied => Holder != Owner;
}

/// <summary>What one working-out found: whose seed holds each node, and the areas and borders that follow from it. Read-only once made.</summary>
public sealed class TerritoryMap
{
    /// <summary>Nobody's: the value of <see cref="SeedOf"/> for a node no town claims.</summary>
    public const int Nobody = -1;

    /// <summary>For each node, the index in <see cref="Seeds"/> of the seed that holds it, or <see cref="Nobody"/>.</summary>
    public readonly int[] SeedOf;
    public readonly TerritorySeed[] Seeds;
    /// <summary>How many nodes each seed holds, by its index.</summary>
    public readonly int[] SeedArea;
    /// <summary>How many nodes each holder holds, land and water together.</summary>
    public readonly Dictionary<int, int> Area;
    /// <summary>How many edges two holders' land shares, by the pair, lower holder first.</summary>
    public readonly Dictionary<(int, int), int> Borders;
    /// <summary>Every node held, land and water.</summary>
    public readonly int Held;

    public TerritoryMap(int[] seedOf, TerritorySeed[] seeds, int[] seedArea, Dictionary<int, int> area, Dictionary<(int, int), int> borders, int held)
    {
        SeedOf = seedOf;
        Seeds = seeds;
        SeedArea = seedArea;
        Area = area;
        Borders = borders;
        Held = held;
    }

    /// <summary>The holder of a node, or <see cref="Nobody"/>.</summary>
    public int HolderAt(int node) => node < 0 || node >= SeedOf.Length || SeedOf[node] < 0 ? Nobody : Seeds[SeedOf[node]].Holder;

    /// <summary>The seed holding a node, or null for nobody's.</summary>
    public TerritorySeed? SeedAt(int node) => node < 0 || node >= SeedOf.Length || SeedOf[node] < 0 ? null : Seeds[SeedOf[node]];

    /// <summary>How many nodes a holder holds.</summary>
    public int AreaOf(int holder) => Area.TryGetValue(holder, out int area) ? area : 0;

    /// <summary>How many edges two holders' land shares.</summary>
    public int Border(int a, int b) => Borders.TryGetValue(a < b ? (a, b) : (b, a), out int edges) ? edges : 0;
}

/// <summary>
/// Which towns' land faces which (Framework 0.698.0; docs/development/territories.md, TE17): for each pair of seeds, the edges where their land
/// touches, and the edges reached across a few steps of nobody's land. Read-only once made.
/// </summary>
public sealed class TerritoryFacing
{
    /// <summary>Edges of facing for each pair of seeds by their index, lower first: touching, and the more of the two ways across wild land.</summary>
    public readonly Dictionary<(int, int), int> Seeds;
    /// <summary>The same summed by holder, lower holder first, for two different holders only: the border two factions share.</summary>
    public readonly Dictionary<(int, int), int> Holders;

    public TerritoryFacing(Dictionary<(int, int), int> seeds, Dictionary<(int, int), int> holders)
    {
        Seeds = seeds;
        Holders = holders;
    }

    /// <summary>The edges of facing between two seeds.</summary>
    public int Between(int seedA, int seedB) => Seeds.TryGetValue(seedA < seedB ? (seedA, seedB) : (seedB, seedA), out int edges) ? edges : 0;

    /// <summary>Whether two seeds' land faces: touching, or across the wild steps it was worked out for.</summary>
    public bool Faces(int seedA, int seedB) => seedA != seedB && Between(seedA, seedB) > 0;

    /// <summary>The border two holders share, touching and across wild land.</summary>
    public int BorderOf(int holderA, int holderB) => Holders.TryGetValue(holderA < holderB ? (holderA, holderB) : (holderB, holderA), out int edges) ? edges : 0;
}

/// <summary>
/// Whose land a holder's own land would be without it (the fault-read of 16 Dec 2026, D2; the owner's card territory-land-cause): for every node the
/// map gives to one of the holder's own seeds (held and owned by it), the seed that would hold the node were those seeds not there, or
/// <see cref="TerritoryMap.Nobody"/>. Seed indices are the full map's, so a caller reads holder, owner and town from it. Read-only once made.
/// </summary>
public sealed class TerritoryBeneath
{
    /// <summary>Nothing beneath: the holder has no land of its own.</summary>
    public static readonly TerritoryBeneath None = new(TerritoryMap.Nobody, new Dictionary<int, int>());

    /// <summary>The holder whose own seeds were left out.</summary>
    public readonly int Holder;
    /// <summary>For each node of the holder's own land, the full map's seed that would hold it without them, or <see cref="TerritoryMap.Nobody"/>.</summary>
    public readonly Dictionary<int, int> Under;

    public TerritoryBeneath(int holder, Dictionary<int, int> under)
    {
        Holder = holder;
        Under = under;
    }

    /// <summary>Whether a node is the holder's own land, worked out here.</summary>
    public bool Covers(int node) => Under.ContainsKey(node);

    /// <summary>The seed that would hold a node of the holder's own land without it; <see cref="TerritoryMap.Nobody"/> there and off its land.</summary>
    public int SeedAt(int node) => Under.TryGetValue(node, out int seed) ? seed : TerritoryMap.Nobody;
}

/// <summary>
/// Territory, game-free (Framework 0.695.0; docs/development/territories.md): which town's land each node of a graph is. One search from every seed at
/// once, cheapest ground first (TE2): each node goes to the seed that reaches it at the least cost within its reach (TE3), a tie to the older seed
/// (TE4); the sea within a few nodes of held coasts goes to that coast's holder (TE2); the gaps between one holder's own pieces of land, and pockets of
/// nobody's land touching only one holder's, are filled (TE5); the gap left between any two pieces of land is shared to a line (TE18); and impassable
/// ground, lakes and narrow sea enclosed by one holder's land are theirs (TE19). Nothing is rolled, so the same world always gives the same land.
/// <para>Cost: each node inside some seed's reach is pushed onto a heap a few times; nodes beyond every reach are never looked at, apart from the sea,
/// the closing's few steps from the edges of held land, and the pockets next to held land. Every array is the caller's or made here; nothing else
/// is touched, so it may run on a worker thread.</para>
/// </summary>
public static class TerritoryRule
{
    /// <summary>Two costs closer than this count as the same, so sums of quarter steps never waver.</summary>
    const float Same = 1e-4f;

    /// <summary>A size's base reach (TE3): 0 a village, 1 a town, 2 a large town, 3 a city; beyond either end, the nearest.</summary>
    public static float BaseReach(int size, TerritoryFigures f) => size switch
    {
        <= 0 => f.villageReach,
        1 => f.townReach,
        2 => f.largeTownReach,
        _ => f.cityReach,
    };

    /// <summary>
    /// The steps a town's people add to its reach (TE3): one for each doubling of its people against its kind's usual head count, one less for each
    /// halving, at most <see cref="TerritoryFigures.peopleStepsMost"/> either way. A town with nobody counted, or a kind with no usual count, adds none.
    /// </summary>
    public static int PeopleSteps(double peopleNow, double peopleUsual, TerritoryFigures f)
    {
        if (peopleNow <= 0 || peopleUsual <= 0) return peopleNow <= 0 && peopleUsual > 0 ? -f.peopleStepsMost : 0;
        double doublings = Math.Log(peopleNow / peopleUsual, 2);
        // Whole doublings only, towards nothing: twice the people is a step, 1.9 times is none. The small allowance keeps exactly twice a step.
        int steps = (int)Math.Truncate(doublings + (doublings >= 0 ? Same : -Same));
        return Math.Clamp(steps, -f.peopleStepsMost, f.peopleStepsMost);
    }

    /// <summary>A town's reach (TE3): its size's base and its people's steps, never below one step.</summary>
    public static float Reach(int size, double peopleNow, double peopleUsual, TerritoryFigures f) =>
        Math.Max(1f, BaseReach(size, f) + PeopleSteps(peopleNow, peopleUsual, f));

    /// <summary>Works out whose land every node of the graph is.</summary>
    public static TerritoryMap Spread(TerritoryGraph graph, IReadOnlyList<TerritorySeed> seeds, TerritoryFigures f)
    {
        int count = graph.Count;
        var seedOf = new int[count];
        Array.Fill(seedOf, TerritoryMap.Nobody);
        var best = new float[count];
        Array.Fill(best, float.PositiveInfinity);
        var hops = new int[count];
        var seedArray = new TerritorySeed[seeds.Count];
        for (int s = 0; s < seeds.Count; s++) seedArray[s] = seeds[s];

        // TE2: one search from every seed at once. A heap entry is (node), keyed by (cost, the seed's age); an entry whose key is no longer the
        // node's best is passed over.
        var open = new PriorityQueue<(int Node, int Seed), (float Cost, int Age)>();
        for (int s = 0; s < seedArray.Length; s++)
        {
            TerritorySeed seed = seedArray[s];
            if (seed.Node < 0 || seed.Node >= count || graph.Ground[seed.Node] == TerritoryGround.Impassable) continue;
            if (Better(0f, seed.Age, seed.Node, best, seedOf, seedArray))
            {
                best[seed.Node] = 0f;
                seedOf[seed.Node] = s;
                hops[seed.Node] = 0;
                open.Enqueue((seed.Node, s), (0f, seed.Age));
            }
        }
        while (open.TryDequeue(out (int Node, int Seed) at, out (float Cost, int Age) key))
        {
            if (seedOf[at.Node] != at.Seed || Math.Abs(best[at.Node] - key.Cost) > Same) continue;
            TerritorySeed seed = seedArray[at.Seed];
            for (int i = graph.Offsets[at.Node], end = graph.Offsets[at.Node + 1]; i < end; i++)
            {
                int next = graph.Neighbours[i];
                if (graph.Ground[next] != TerritoryGround.Land) continue;
                float step = hops[at.Node] < f.flatSteps ? 1f : Math.Max(f.leastStep, graph.Cost[next]);
                float cost = key.Cost + step;
                if (cost > seed.Reach + Same || !Better(cost, seed.Age, next, best, seedOf, seedArray)) continue;
                best[next] = cost;
                seedOf[next] = at.Seed;
                hops[next] = hops[at.Node] + 1;
                open.Enqueue((next, at.Seed), (cost, seed.Age));
            }
        }

        JoinTowns(graph, seedOf, seedArray, f);
        CloseGaps(graph, seedOf, seedArray, f);
        FillGaps(graph, seedOf, seedArray, f);
        ShareGaps(graph, seedOf, seedArray, f);
        EncloseGround(graph, seedOf, seedArray, f);
        NarrowSea(graph, seedOf, seedArray, f);
        ClaimSea(graph, seedOf, seedArray, f);
        return Measure(graph, seedOf, seedArray);
    }

    /// <summary>
    /// Whose land a holder's own land would be without it (the fault-read of 16 Dec 2026, D2; the owner's card territory-land-cause, "work out who would
    /// hold each home's tile without it"): the whole spread again, joins, closing, pockets and sea, with every seed the holder both holds and owns left
    /// out, read back only on the nodes <paramref name="land"/> gives to those seeds. Its towns held against their owners stay in, so land the holder
    /// has taken still reads as taken. A seed always holds its own node, so without this a home could never stand on another's land.
    /// <para>Cost: one more <see cref="Spread"/>, about as long as the first (measured on the owner's world: territories.md), and nothing when the
    /// holder has no land of its own. Plain arrays only, so it may run on the same worker thread.</para>
    /// </summary>
    public static TerritoryBeneath Beneath(TerritoryGraph graph, IReadOnlyList<TerritorySeed> seeds, TerritoryMap land, int holder, TerritoryFigures f)
    {
        var kept = new List<TerritorySeed>(seeds.Count);
        var index = new List<int>(seeds.Count);
        for (int s = 0; s < seeds.Count; s++)
        {
            if (seeds[s].Holder == holder && seeds[s].Owner == holder) continue;
            kept.Add(seeds[s]);
            index.Add(s);
        }
        if (kept.Count == seeds.Count) return TerritoryBeneath.None;
        TerritoryMap? without = kept.Count > 0 ? Spread(graph, kept, f) : null;
        var under = new Dictionary<int, int>();
        int[] seedOf = land.SeedOf;
        for (int node = 0; node < seedOf.Length; node++)
        {
            int s = seedOf[node];
            if (s < 0 || land.Seeds[s].Holder != holder || land.Seeds[s].Owner != holder) continue;
            int other = without == null ? TerritoryMap.Nobody : without.SeedOf[node];
            under[node] = other < 0 ? TerritoryMap.Nobody : index[other];
        }
        return new TerritoryBeneath(holder, under);
    }

    /// <summary>
    /// TE5's join (the owner's card of 15 Dec 2026, "Join near towns"; agent's figures): two seeds of one land group (a holder and an owner), neither
    /// held until the peace, within <see cref="TerritoryFigures.joinSteps"/> steps of each other over land that is nobody's or the group's own, are
    /// joined by a lens of nobody's land between them: each node whose steps from the two sum to no more than their distance and
    /// <see cref="TerritoryFigures.joinWiden"/> of it again. Another's land, the sea and impassable ground are never crossed or filled. A node two
    /// groups' lenses both reach stays nobody's, a border; within one group it goes to the nearer seed, the older on a tie. Two seeds whose land
    /// already meets are not joined again. Nothing is rolled.
    /// <para>Cost: for each seed that may join, one search of up to <see cref="TerritoryFigures.joinSteps"/> steps (about 1,300 tiles on a world of
    /// six-sided tiles), and one more from each partner it finds; arrays made once and reused by a stamp.</para>
    /// </summary>
    static void JoinTowns(TerritoryGraph graph, int[] seedOf, TerritorySeed[] seeds, TerritoryFigures f)
    {
        int most = f.joinSteps;
        if (most <= 0 || seeds.Length < 2) return;
        int count = graph.Count;
        int[] groupOf = Groups(seeds, out _);
        var bySeedNode = new Dictionary<int, int>();
        for (int s = 0; s < seeds.Length; s++)
            if (!seeds[s].Occupied && seeds[s].Node >= 0 && seeds[s].Node < count && seedOf[seeds[s].Node] == s) bySeedNode[seeds[s].Node] = s;
        if (bySeedNode.Count < 2) return;

        var fromA = new int[count];
        var fromB = new int[count];
        var stampA = new int[count];
        var stampB = new int[count];
        var claimGroup = new int[count];
        Array.Fill(claimGroup, NotGrown);
        var claimSeed = new int[count];
        var claimSteps = new int[count];
        var claimed = new List<int>();
        var reachedA = new List<int>();
        var ownSteps = new int[count];
        var stampOwn = new int[count];
        var queue = new Queue<int>();
        int stamp = 0, stampOfB = 0;
        var order = new List<int>(bySeedNode.Values);
        order.Sort((x, y) => seeds[x].Age != seeds[y].Age ? seeds[x].Age.CompareTo(seeds[y].Age) : x.CompareTo(y));
        foreach (int a in order)
        {
            int group = groupOf[a];
            stamp++;
            Search(graph, seedOf, groupOf, group, seeds[a].Node, most, fromA, stampA, stamp, queue, reachedA);
            // Towns whose land already meets need no join: it would only swell a joined piece out into the wild.
            Search(graph, seedOf, groupOf, group, seeds[a].Node, int.MaxValue, ownSteps, stampOwn, stamp, queue, null, ownOnly: true);
            foreach (int node in reachedA)
            {
                // Each pair once, from the older seed.
                if (!bySeedNode.TryGetValue(node, out int b) || b == a || groupOf[b] != group) continue;
                if (seeds[b].Age < seeds[a].Age || seeds[b].Age == seeds[a].Age && b < a || stampOwn[node] == stamp) continue;
                int apart = fromA[node];
                int limit = apart + Math.Max(2, (int)Math.Round(apart * f.joinWiden));
                Search(graph, seedOf, groupOf, group, seeds[b].Node, limit, fromB, stampB, ++stampOfB, queue, null);
                foreach (int at in reachedA)
                {
                    if (seedOf[at] >= 0 || stampB[at] != stampOfB || fromA[at] + fromB[at] > limit) continue;
                    int nearer = fromA[at] <= fromB[at] ? a : b, steps = Math.Min(fromA[at], fromB[at]);
                    if (claimGroup[at] == NotGrown)
                    {
                        claimGroup[at] = group;
                        claimSeed[at] = nearer;
                        claimSteps[at] = steps;
                        claimed.Add(at);
                    }
                    else if (claimGroup[at] == group)
                    {
                        if (steps < claimSteps[at] || steps == claimSteps[at] && seeds[nearer].Age < seeds[claimSeed[at]].Age)
                            (claimSeed[at], claimSteps[at]) = (nearer, steps);
                    }
                    else claimGroup[at] = Contested;
                }
            }
        }
        foreach (int node in claimed)
            if (claimGroup[node] >= 0) seedOf[node] = claimSeed[node];
    }

    /// <summary>
    /// The join's search: steps from one node over land that is nobody's or the group's own, up to <paramref name="most"/>, written into
    /// <paramref name="steps"/> where <paramref name="stamps"/> holds <paramref name="stamp"/>; every node reached is listed where a list is given.
    /// With <paramref name="ownOnly"/>, over the group's own land alone.
    /// </summary>
    static void Search(TerritoryGraph graph, int[] seedOf, int[] groupOf, int group, int from, int most, int[] steps, int[] stamps, int stamp,
        Queue<int> queue, List<int>? reached, bool ownOnly = false)
    {
        reached?.Clear();
        queue.Clear();
        stamps[from] = stamp;
        steps[from] = 0;
        queue.Enqueue(from);
        reached?.Add(from);
        while (queue.TryDequeue(out int at))
        {
            if (steps[at] >= most) continue;
            for (int i = graph.Offsets[at], end = graph.Offsets[at + 1]; i < end; i++)
            {
                int next = graph.Neighbours[i];
                if (stamps[next] == stamp || graph.Ground[next] != TerritoryGround.Land) continue;
                int s = seedOf[next];
                if (s >= 0 ? groupOf[s] != group : ownOnly) continue;
                stamps[next] = stamp;
                steps[next] = steps[at] + 1;
                queue.Enqueue(next);
                reached?.Add(next);
            }
        }
    }

    /// <summary>Whether a claim at this cost and age beats the node's present one (TE4): cheaper wins, and a tie goes to the older seed.</summary>
    static bool Better(float cost, int age, int node, float[] best, int[] seedOf, TerritorySeed[] seeds)
    {
        if (cost < best[node] - Same) return true;
        if (cost > best[node] + Same) return false;
        return seedOf[node] < 0 || age < seeds[seedOf[node]].Age;
    }

    /// <summary>
    /// TE5, the closing (Framework 0.699.0, the owner's go of 15 Dec 2026): nobody's land between pieces of one holder's land becomes theirs. Each
    /// holder's land is grown <see cref="TerritoryFigures.closeSteps"/> steps over nobody's land, then shrunk back as many from wherever the growth meets
    /// land it does not hold; what is left is the gaps and bays between its own pieces. Land and owner go together, so a town held until the peace
    /// never joins its holder's own land. Ground two holders' growth both reach is contested and stays nobody's, a border, and so does the ground
    /// near it once shrunk; impassable ground and the sea are never filled, and neither stops a gap beside them being filled. A filled node goes to
    /// the seed whose land first reached it, the older first where two reach it in the same step. Nothing is rolled.
    /// </summary>
    static void CloseGaps(TerritoryGraph graph, int[] seedOf, TerritorySeed[] seeds, TerritoryFigures f)
    {
        int steps = f.closeSteps;
        if (steps <= 0) return;
        int count = graph.Count;
        int[] groupOf = Groups(seeds, out int groups);

        // Grow: a wave from every held node beside nobody's land, over nobody's land only, the older seeds first so a tie in steps goes to them.
        var grownBy = new int[count];
        Array.Fill(grownBy, NotGrown);
        var heir = new int[count];
        var reached = new HashSet<long>();
        var starts = new List<int>();
        for (int node = 0; node < count; node++)
            if (seedOf[node] >= 0 && BesideNobody(graph, seedOf, node)) starts.Add(node);
        starts.Sort((a, b) =>
        {
            int byAge = seeds[seedOf[a]].Age.CompareTo(seeds[seedOf[b]].Age);
            return byAge != 0 ? byAge : a.CompareTo(b);
        });
        var wave = new Queue<(int Node, int Group, int Seed, int Steps)>();
        foreach (int node in starts) wave.Enqueue((node, groupOf[seedOf[node]], seedOf[node], 0));
        while (wave.TryDequeue(out (int Node, int Group, int Seed, int Steps) at))
        {
            if (at.Steps >= steps) continue;
            for (int i = graph.Offsets[at.Node], end = graph.Offsets[at.Node + 1]; i < end; i++)
            {
                int next = graph.Neighbours[i];
                if (seedOf[next] >= 0 || graph.Ground[next] != TerritoryGround.Land || !reached.Add((long)next * groups + at.Group)) continue;
                if (grownBy[next] == NotGrown)
                {
                    grownBy[next] = at.Group;
                    heir[next] = at.Seed;
                }
                else if (grownBy[next] != at.Group) grownBy[next] = Contested;
                wave.Enqueue((next, at.Group, at.Seed, at.Steps + 1));
            }
        }

        // Shrink: from every grown node beside land its holder does not hold (wild land not grown by it, contested, or another's), as many steps
        // back through that holder's growth.
        var shrunk = new bool[count];
        var back = new Queue<(int Node, int Steps)>();
        for (int node = 0; node < count; node++)
        {
            if (grownBy[node] < 0 || !BesideOutside(graph, seedOf, groupOf, grownBy, node)) continue;
            shrunk[node] = true;
            back.Enqueue((node, 1));
        }
        while (back.TryDequeue(out (int Node, int Steps) at))
        {
            if (at.Steps >= steps) continue;
            int group = grownBy[at.Node];
            for (int i = graph.Offsets[at.Node], end = graph.Offsets[at.Node + 1]; i < end; i++)
            {
                int next = graph.Neighbours[i];
                if (grownBy[next] != group || shrunk[next]) continue;
                shrunk[next] = true;
                back.Enqueue((next, at.Steps + 1));
            }
        }

        for (int node = 0; node < count; node++)
            if (grownBy[node] >= 0 && !shrunk[node]) seedOf[node] = heir[node];
    }

    const int NotGrown = -1, Contested = -2;

    /// <summary>Each seed's land group, a holder and an owner together (so a town held until the peace is a group of its own), numbered from 0.</summary>
    static int[] Groups(TerritorySeed[] seeds, out int groups)
    {
        var groupOf = new int[seeds.Length];
        var numbered = new Dictionary<(int, int), int>();
        for (int s = 0; s < seeds.Length; s++)
        {
            (int, int) key = (seeds[s].Holder, seeds[s].Owner);
            if (!numbered.TryGetValue(key, out int group)) numbered[key] = group = numbered.Count;
            groupOf[s] = group;
        }
        groups = Math.Max(1, numbered.Count);
        return groupOf;
    }

    static bool BesideNobody(TerritoryGraph graph, int[] seedOf, int node)
    {
        for (int i = graph.Offsets[node], end = graph.Offsets[node + 1]; i < end; i++)
        {
            int next = graph.Neighbours[i];
            if (seedOf[next] < 0 && graph.Ground[next] == TerritoryGround.Land) return true;
        }
        return false;
    }

    /// <summary>Whether a grown node stands beside land that is not its group's: wild land it did not grow over, contested ground, or another's land.</summary>
    static bool BesideOutside(TerritoryGraph graph, int[] seedOf, int[] groupOf, int[] grownBy, int node)
    {
        int group = grownBy[node];
        for (int i = graph.Offsets[node], end = graph.Offsets[node + 1]; i < end; i++)
        {
            int next = graph.Neighbours[i];
            if (graph.Ground[next] != TerritoryGround.Land) continue;
            if (seedOf[next] >= 0 ? groupOf[seedOf[next]] != group : grownBy[next] != group) return true;
        }
        return false;
    }

    /// <summary>
    /// TE5: a pocket of nobody's land of <see cref="TerritoryFigures.gapMost"/> nodes or fewer, every held neighbour of which is one land group's (a
    /// holder and an owner), becomes theirs, given to the oldest of its seeds beside it. A sliver between two holders is a border, and stays nobody's.
    /// Only pockets beside held land are looked at, each at most one node past the limit. A look that meets ground an earlier look left unfinished
    /// is too big as well (0.699.0): that ground is part of the same, larger stretch, so the rest of it must never pass for a small pocket.
    /// </summary>
    static void FillGaps(TerritoryGraph graph, int[] seedOf, TerritorySeed[] seeds, TerritoryFigures f)
    {
        if (f.gapMost <= 0) return;
        int count = graph.Count;
        int[] groupOf = Groups(seeds, out _);
        var lookOf = new int[count];
        int look = 0;
        var pocket = new List<int>();
        var stack = new Stack<int>();
        for (int node = 0; node < count; node++)
        {
            if (seedOf[node] < 0) continue;
            for (int i = graph.Offsets[node], end = graph.Offsets[node + 1]; i < end; i++)
            {
                int start = graph.Neighbours[i];
                if (seedOf[start] >= 0 || graph.Ground[start] != TerritoryGround.Land || lookOf[start] != 0) continue;
                look++;
                lookOf[start] = look;
                pocket.Clear();
                stack.Clear();
                stack.Push(start);
                bool tooBig = false, mixed = false;
                int group = -1, heir = -1;
                while (stack.Count > 0 && !tooBig)
                {
                    int at = stack.Pop();
                    pocket.Add(at);
                    if (pocket.Count > f.gapMost)
                    {
                        tooBig = true;
                        break;
                    }
                    for (int j = graph.Offsets[at], stop = graph.Offsets[at + 1]; j < stop; j++)
                    {
                        int beside = graph.Neighbours[j];
                        int s = seedOf[beside];
                        if (s >= 0)
                        {
                            if (group < 0) group = groupOf[s];
                            else if (group != groupOf[s]) mixed = true;
                            if (groupOf[s] == group && (heir < 0 || seeds[s].Age < seeds[heir].Age)) heir = s;
                        }
                        else if (graph.Ground[beside] == TerritoryGround.Land)
                        {
                            if (lookOf[beside] == 0)
                            {
                                lookOf[beside] = look;
                                stack.Push(beside);
                            }
                            else if (lookOf[beside] != look) tooBig = true;
                        }
                    }
                }
                if (tooBig || mixed || heir < 0) continue;
                foreach (int at in pocket) seedOf[at] = heir;
            }
        }
    }

    /// <summary>
    /// TE18, sharing the gap (the owner's go of 18 Dec 2026; cards te-fill-width, te-fill-between and te-fill-sworn): after the joins, the closing and the
    /// pockets, every node of nobody's land lying in a gap up to <see cref="TerritoryFigures.fillWidth"/> tiles across, between two separate pieces of
    /// land, goes to the nearer piece, so the two meet: one land group's pieces close into one land, and two groups' meet at a line halfway. A piece is
    /// the land of one land group (a holder and an owner) joined through itself, so a town held until the peace stays a piece of its own, and the gap
    /// between it and its holder's land is shared to a line, never closed. A gap's width is the steps to its two nearest pieces added, less one, counted
    /// over nobody's land only, so a fill never crosses the sea, impassable ground or anyone's land. A node exactly halfway goes to the older seed. A
    /// sworn enemy of all (<see cref="TerritorySeed.Sworn"/>) is never grown: in a gap between its land and another's the other takes the whole gap,
    /// and a gap between two sworn enemies stays nobody's. Land near only one piece (its fringe) and land beyond the width stay nobody's, the wild of
    /// card T1. A filled node goes to the seed whose land the search set out from, so every filled node names a town. Nothing is rolled.
    /// <para>Cost: one search from the edges of every piece at once, each node taking at most its two nearest pieces and never further than the
    /// width from held land: about the nodes within the width of held land, twice. Arrays made here; nothing else is touched.</para>
    /// </summary>
    static void ShareGaps(TerritoryGraph graph, int[] seedOf, TerritorySeed[] seeds, TerritoryFigures f)
    {
        int width = f.fillWidth;
        if (width <= 0 || seeds.Length < 2) return;
        int count = graph.Count;
        int[] groupOf = Groups(seeds, out _);

        // The pieces: held land of one group, joined through itself.
        var piece = new int[count];
        Array.Fill(piece, NotGrown);
        var pieceSworn = new List<bool>();
        var stack = new Stack<int>();
        for (int start = 0; start < count; start++)
        {
            if (piece[start] != NotGrown || seedOf[start] < 0 || graph.Ground[start] != TerritoryGround.Land) continue;
            int id = pieceSworn.Count, group = groupOf[seedOf[start]];
            pieceSworn.Add(seeds[seedOf[start]].Sworn);
            piece[start] = id;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int at = stack.Pop();
                for (int i = graph.Offsets[at], end = graph.Offsets[at + 1]; i < end; i++)
                {
                    int next = graph.Neighbours[i];
                    if (piece[next] != NotGrown || seedOf[next] < 0 || graph.Ground[next] != TerritoryGround.Land || groupOf[seedOf[next]] != group) continue;
                    piece[next] = id;
                    stack.Push(next);
                }
            }
        }
        if (pieceSworn.Count < 2) return;

        // From every held node beside nobody's land at once, the older seeds first so a tie in steps goes to them: each node of nobody's land keeps
        // its nearest piece and its second nearest, with the steps to each and the seed each set out from.
        var piece1 = new int[count];
        var piece2 = new int[count];
        Array.Fill(piece1, NotGrown);
        Array.Fill(piece2, NotGrown);
        var steps1 = new int[count];
        var steps2 = new int[count];
        var seed1 = new int[count];
        var seed2 = new int[count];
        var starts = new List<int>();
        for (int node = 0; node < count; node++)
            if (piece[node] >= 0 && BesideNobody(graph, seedOf, node)) starts.Add(node);
        starts.Sort((a, b) =>
        {
            int byAge = seeds[seedOf[a]].Age.CompareTo(seeds[seedOf[b]].Age);
            return byAge != 0 ? byAge : a.CompareTo(b);
        });
        var wave = new Queue<(int Node, int Piece, int Seed, int Steps)>();
        foreach (int node in starts) wave.Enqueue((node, piece[node], seedOf[node], 0));
        while (wave.TryDequeue(out (int Node, int Piece, int Seed, int Steps) at))
        {
            // No node further than the width from held land can lie in a gap that narrow.
            if (at.Steps >= width) continue;
            int steps = at.Steps + 1;
            for (int i = graph.Offsets[at.Node], end = graph.Offsets[at.Node + 1]; i < end; i++)
            {
                int next = graph.Neighbours[i];
                if (seedOf[next] >= 0 || graph.Ground[next] != TerritoryGround.Land || piece1[next] == at.Piece || piece2[next] == at.Piece) continue;
                if (piece1[next] == NotGrown) (piece1[next], steps1[next], seed1[next]) = (at.Piece, steps, at.Seed);
                else if (piece2[next] == NotGrown)
                {
                    // Too wide a gap here is too wide for every node this wave would reach from here, too.
                    if (steps1[next] + steps - 1 > width) continue;
                    (piece2[next], steps2[next], seed2[next]) = (at.Piece, steps, at.Seed);
                }
                else continue;
                wave.Enqueue((next, at.Piece, at.Seed, steps));
            }
        }

        // Share: the nearer piece takes the node, the older seed where both are as near; a sworn enemy's piece never takes one, and its neighbour
        // takes the whole gap.
        for (int node = 0; node < count; node++)
        {
            if (piece2[node] == NotGrown || steps1[node] + steps2[node] - 1 > width) continue;
            bool sworn1 = pieceSworn[piece1[node]], sworn2 = pieceSworn[piece2[node]];
            if (sworn1 && sworn2) continue;
            int heir;
            if (sworn1) heir = seed2[node];
            else if (sworn2) heir = seed1[node];
            else if (steps1[node] != steps2[node]) heir = steps1[node] < steps2[node] ? seed1[node] : seed2[node];
            else heir = seeds[seed2[node]].Age < seeds[seed1[node]].Age ? seed2[node] : seed1[node];
            seedOf[node] = heir;
        }
    }

    /// <summary>
    /// TE19, enclosed ground (the owner's card te-fill-ground of 18 Dec 2026, "That, and lakes and narrow sea enclosed by one faction's land"; what
    /// "enclosed" means is the agent's): after the sharing of gaps, each connected stretch of unheld ground no town may claim, impassable ground and
    /// water together, every land node beside which is held by one land group (a holder and an owner), is theirs. Impassable ground and water are one
    /// stretch, so a lake ringed by mountains inside one nation's land is theirs, and a mountain range that touches the sea joins the open sea, which
    /// touches many nations' coasts and nobody's, so it stays nobody's. A stretch beside any nobody's land, or beside two groups' land, stays nobody's,
    /// and so does one a sworn enemy of all encloses (TE18's exception). Each node goes to the seed of the nearest held land beside the stretch, counted
    /// in steps through it, the older seed first on a tie, so <c>TownAt</c> names a town. Nothing is rolled.
    /// <para>For the look and the inspect line only: impassable ground holds no place and carries no caravan, whoever holds it.</para>
    /// <para>Cost: one pass over every node of unheld ground no town may claim, the open sea included, marked in one array; and for an enclosed
    /// stretch one more search through it. Arrays made here; nothing else is touched.</para>
    /// </summary>
    static void EncloseGround(TerritoryGraph graph, int[] seedOf, TerritorySeed[] seeds, TerritoryFigures f)
    {
        if (!f.encloseGround || seeds.Length == 0) return;
        int count = graph.Count;
        int[] groupOf = Groups(seeds, out _);
        var stretchOf = new int[count];
        Array.Fill(stretchOf, NotGrown);
        var stretch = new List<int>();
        var shore = new List<int>();
        var stack = new Stack<int>();
        var wave = new Queue<int>();
        int id = 0;
        for (int start = 0; start < count; start++)
        {
            if (graph.Ground[start] == TerritoryGround.Land || seedOf[start] >= 0 || stretchOf[start] != NotGrown) continue;
            stretch.Clear();
            shore.Clear();
            int group = NotGrown;
            bool enclosed = true;
            stretchOf[start] = id;
            stack.Push(start);
            // The whole stretch is marked even once it is known open, so none of it is walked again from another start.
            while (stack.Count > 0)
            {
                int at = stack.Pop();
                stretch.Add(at);
                for (int i = graph.Offsets[at], end = graph.Offsets[at + 1]; i < end; i++)
                {
                    int next = graph.Neighbours[i];
                    if (graph.Ground[next] != TerritoryGround.Land)
                    {
                        if (seedOf[next] < 0 && stretchOf[next] == NotGrown)
                        {
                            stretchOf[next] = id;
                            stack.Push(next);
                        }
                        continue;
                    }
                    if (!enclosed) continue;
                    int s = seedOf[next];
                    if (s < 0 || group != NotGrown && groupOf[s] != group || seeds[s].Sworn) enclosed = false;
                    else
                    {
                        group = groupOf[s];
                        shore.Add(next);
                    }
                }
            }
            id++;
            if (!enclosed || group == NotGrown) continue;
            // Each node to the seed of the nearest held land beside the stretch, the older seed first where two are as near.
            shore.Sort((a, b) =>
            {
                int byAge = seeds[seedOf[a]].Age.CompareTo(seeds[seedOf[b]].Age);
                return byAge != 0 ? byAge : a.CompareTo(b);
            });
            wave.Clear();
            foreach (int node in shore) wave.Enqueue(node);
            int mine = id - 1;
            while (wave.TryDequeue(out int at))
            {
                for (int i = graph.Offsets[at], end = graph.Offsets[at + 1]; i < end; i++)
                {
                    int next = graph.Neighbours[i];
                    if (stretchOf[next] != mine || seedOf[next] >= 0) continue;
                    seedOf[next] = seedOf[at];
                    wave.Enqueue(next);
                }
            }
        }
    }

    /// <summary>
    /// TE19, narrow sea (card te-fill-ground: "narrow sea enclosed by one faction's land"; the width is the agent's): the closing of TE5, over water. Each
    /// land group's coast, sworn enemies of all left out, is grown <see cref="TerritoryFigures.narrowSeaWidth"/> halved, rounded up, steps over unheld
    /// water, then shrunk back as many from wherever the growth meets water it did not grow over, water two groups both grew over, unheld land (a wild
    /// coast), or anyone else's land; what is left is the straits and bays between the group's own shores, up to about that width across, and it is
    /// theirs. Impassable ground beside the water neither grows nor stops it. Wider water keeps TE2's coastal tiles and is nobody's beyond. A node goes
    /// to the seed whose coast first reached it, the older first in the same step. Nothing is rolled.
    /// <para>Cost: a wave of a few steps out from every held coast, and back. Arrays made here; nothing else is touched.</para>
    /// </summary>
    static void NarrowSea(TerritoryGraph graph, int[] seedOf, TerritorySeed[] seeds, TerritoryFigures f)
    {
        int steps = (f.narrowSeaWidth + 1) / 2;
        if (steps <= 0 || seeds.Length == 0) return;
        int count = graph.Count;
        int[] groupOf = Groups(seeds, out int groups);

        // Grow: from every held coast of a group that may be grown, over unheld water only, the older seeds first so a tie in steps goes to them.
        var grownBy = new int[count];
        Array.Fill(grownBy, NotGrown);
        var heir = new int[count];
        var reached = new HashSet<long>();
        var starts = new List<int>();
        for (int node = 0; node < count; node++)
        {
            if (seedOf[node] < 0 || graph.Ground[node] != TerritoryGround.Land || seeds[seedOf[node]].Sworn) continue;
            for (int i = graph.Offsets[node], end = graph.Offsets[node + 1]; i < end; i++)
            {
                int next = graph.Neighbours[i];
                if (graph.Ground[next] != TerritoryGround.Water || seedOf[next] >= 0) continue;
                starts.Add(node);
                break;
            }
        }
        if (starts.Count == 0) return;
        starts.Sort((a, b) =>
        {
            int byAge = seeds[seedOf[a]].Age.CompareTo(seeds[seedOf[b]].Age);
            return byAge != 0 ? byAge : a.CompareTo(b);
        });
        var wave = new Queue<(int Node, int Group, int Seed, int Steps)>();
        foreach (int node in starts) wave.Enqueue((node, groupOf[seedOf[node]], seedOf[node], 0));
        while (wave.TryDequeue(out (int Node, int Group, int Seed, int Steps) at))
        {
            if (at.Steps >= steps) continue;
            for (int i = graph.Offsets[at.Node], end = graph.Offsets[at.Node + 1]; i < end; i++)
            {
                int next = graph.Neighbours[i];
                if (seedOf[next] >= 0 || graph.Ground[next] != TerritoryGround.Water || !reached.Add((long)next * groups + at.Group)) continue;
                if (grownBy[next] == NotGrown)
                {
                    grownBy[next] = at.Group;
                    heir[next] = at.Seed;
                }
                else if (grownBy[next] != at.Group) grownBy[next] = Contested;
                wave.Enqueue((next, at.Group, at.Seed, at.Steps + 1));
            }
        }

        // Shrink: from every grown node beside open water, contested water, a wild coast or another's land, as many steps back through the growth.
        var shrunk = new bool[count];
        var back = new Queue<(int Node, int Steps)>();
        for (int node = 0; node < count; node++)
        {
            if (grownBy[node] < 0 || !BesideOpenWater(graph, seedOf, groupOf, grownBy, node)) continue;
            shrunk[node] = true;
            back.Enqueue((node, 1));
        }
        while (back.TryDequeue(out (int Node, int Steps) at))
        {
            if (at.Steps >= steps) continue;
            int group = grownBy[at.Node];
            for (int i = graph.Offsets[at.Node], end = graph.Offsets[at.Node + 1]; i < end; i++)
            {
                int next = graph.Neighbours[i];
                if (grownBy[next] != group || shrunk[next]) continue;
                shrunk[next] = true;
                back.Enqueue((next, at.Steps + 1));
            }
        }

        for (int node = 0; node < count; node++)
            if (grownBy[node] >= 0 && !shrunk[node]) seedOf[node] = heir[node];
    }

    /// <summary>
    /// Whether a node of water a group grew over stands beside what is not its own shore or its own growth: water it did not grow over (open or
    /// contested), unheld land, or anyone else's land or water. Impassable ground nobody holds counts as neither.
    /// </summary>
    static bool BesideOpenWater(TerritoryGraph graph, int[] seedOf, int[] groupOf, int[] grownBy, int node)
    {
        int group = grownBy[node];
        for (int i = graph.Offsets[node], end = graph.Offsets[node + 1]; i < end; i++)
        {
            int next = graph.Neighbours[i];
            int s = seedOf[next];
            if (s >= 0)
            {
                if (groupOf[s] != group) return true;
                continue;
            }
            TerritoryGround ground = graph.Ground[next];
            if (ground == TerritoryGround.Land || ground == TerritoryGround.Water && grownBy[next] != group) return true;
        }
        return false;
    }

    /// <summary>
    /// TE2's coastal water: the sea within <see cref="TerritoryFigures.seaTiles"/> nodes of held land goes to the holder of the nearest held coast, a tie
    /// to the older seed. Open sea beyond is nobody's. Water TE19 already gave (lakes, straits and bays) counts as coast too, so the coastal tiles
    /// run on past a strait's held water rather than stopping short behind it.
    /// </summary>
    static void ClaimSea(TerritoryGraph graph, int[] seedOf, TerritorySeed[] seeds, TerritoryFigures f)
    {
        if (f.seaTiles <= 0) return;
        var frontier = new List<int>();
        int count = graph.Count;
        for (int node = 0; node < count; node++)
            if (seedOf[node] >= 0 && graph.Ground[node] != TerritoryGround.Impassable) frontier.Add(node);
        var reached = new Dictionary<int, int>();
        for (int ring = 0; ring < f.seaTiles && frontier.Count > 0; ring++)
        {
            reached.Clear();
            foreach (int node in frontier)
            {
                int s = seedOf[node];
                for (int i = graph.Offsets[node], end = graph.Offsets[node + 1]; i < end; i++)
                {
                    int sea = graph.Neighbours[i];
                    if (graph.Ground[sea] != TerritoryGround.Water || seedOf[sea] >= 0) continue;
                    if (!reached.TryGetValue(sea, out int had) || seeds[s].Age < seeds[had].Age) reached[sea] = s;
                }
            }
            frontier.Clear();
            foreach (KeyValuePair<int, int> each in reached)
            {
                seedOf[each.Key] = each.Value;
                frontier.Add(each.Key);
            }
        }
    }

    /// <summary>
    /// Which seeds' land faces which (TE17): every edge between two seeds' land counts, and so does every edge a seed's land reaches across
    /// <paramref name="wildSteps"/> or fewer nodes of nobody's land (open sea and impassable ground carry nothing). Across wild land each way is
    /// counted on its own and the pair keeps the more of the two, so a pair's figure does not depend on which was searched first.
    /// <para>Cost: one pass over the held nodes, then for each seed a search of the nobody's land within <paramref name="wildSteps"/> of its edge,
    /// marked in one shared array, so nothing is made per seed but its list of nodes. Plain arrays only, so it may run on a worker thread.</para>
    /// </summary>
    public static TerritoryFacing Facing(TerritoryGraph graph, TerritoryMap map, int wildSteps)
    {
        int count = graph.Count;
        int[] seedOf = map.SeedOf;
        var touching = new Dictionary<(int, int), int>();
        var nodesOf = new List<int>[map.Seeds.Length];
        for (int s = 0; s < nodesOf.Length; s++) nodesOf[s] = new List<int>();
        for (int node = 0; node < count; node++)
        {
            int s = seedOf[node];
            if (s < 0) continue;
            nodesOf[s].Add(node);
            for (int i = graph.Offsets[node], end = graph.Offsets[node + 1]; i < end; i++)
            {
                int next = graph.Neighbours[i];
                int t = next < count ? seedOf[next] : -1;
                // Each edge once, from its lower node.
                if (next <= node || t < 0 || t == s) continue;
                var pair = s < t ? (s, t) : (t, s);
                touching[pair] = touching.TryGetValue(pair, out int had) ? had + 1 : 1;
            }
        }
        var across = new Dictionary<(int From, int To), int>();
        if (wildSteps > 0)
        {
            var mark = new int[count];
            Array.Fill(mark, -1);
            var depth = new int[count];
            var queue = new Queue<int>();
            for (int s = 0; s < nodesOf.Length; s++)
            {
                queue.Clear();
                foreach (int node in nodesOf[s])
                    for (int i = graph.Offsets[node], end = graph.Offsets[node + 1]; i < end; i++)
                    {
                        int wild = graph.Neighbours[i];
                        if (seedOf[wild] >= 0 || graph.Ground[wild] != TerritoryGround.Land || mark[wild] == s) continue;
                        mark[wild] = s;
                        depth[wild] = 1;
                        queue.Enqueue(wild);
                    }
                while (queue.Count > 0)
                {
                    int wild = queue.Dequeue();
                    for (int i = graph.Offsets[wild], end = graph.Offsets[wild + 1]; i < end; i++)
                    {
                        int next = graph.Neighbours[i];
                        int t = seedOf[next];
                        if (t >= 0)
                        {
                            if (t != s) across[(s, t)] = across.TryGetValue((s, t), out int had) ? had + 1 : 1;
                            continue;
                        }
                        if (depth[wild] >= wildSteps || graph.Ground[next] != TerritoryGround.Land || mark[next] == s) continue;
                        mark[next] = s;
                        depth[next] = depth[wild] + 1;
                        queue.Enqueue(next);
                    }
                }
            }
        }
        var seeds = new Dictionary<(int, int), int>(touching);
        foreach (KeyValuePair<(int From, int To), int> each in across)
        {
            (int s, int t) = each.Key;
            if (s > t) continue;
            int back = across.TryGetValue((t, s), out int other) ? other : 0;
            seeds[(s, t)] = (seeds.TryGetValue((s, t), out int had) ? had : 0) + Math.Max(each.Value, back);
        }
        foreach (KeyValuePair<(int From, int To), int> each in across)
        {
            (int s, int t) = each.Key;
            // A way found only from the higher seed.
            if (s > t && !across.ContainsKey((t, s))) seeds[(t, s)] = (seeds.TryGetValue((t, s), out int had) ? had : 0) + each.Value;
        }
        var holders = new Dictionary<(int, int), int>();
        foreach (KeyValuePair<(int, int), int> each in seeds)
        {
            int a = map.Seeds[each.Key.Item1].Holder, b = map.Seeds[each.Key.Item2].Holder;
            if (a == b) continue;
            var pair = a < b ? (a, b) : (b, a);
            holders[pair] = (holders.TryGetValue(pair, out int had) ? had : 0) + each.Value;
        }
        return new TerritoryFacing(seeds, holders);
    }

    static TerritoryMap Measure(TerritoryGraph graph, int[] seedOf, TerritorySeed[] seeds)
    {
        var seedArea = new int[seeds.Length];
        var area = new Dictionary<int, int>();
        var borders = new Dictionary<(int, int), int>();
        int held = 0;
        for (int node = 0; node < graph.Count; node++)
        {
            int s = seedOf[node];
            if (s < 0) continue;
            held++;
            seedArea[s]++;
            int holder = seeds[s].Holder;
            area[holder] = area.TryGetValue(holder, out int had) ? had + 1 : 1;
            for (int i = graph.Offsets[node], end = graph.Offsets[node + 1]; i < end; i++)
            {
                int next = graph.Neighbours[i];
                // Each edge once, from its lower node.
                if (next <= node || seedOf[next] < 0) continue;
                int other = seeds[seedOf[next]].Holder;
                if (other == holder) continue;
                var pair = holder < other ? (holder, other) : (other, holder);
                borders[pair] = borders.TryGetValue(pair, out int edges) ? edges + 1 : 1;
            }
        }
        return new TerritoryMap(seedOf, seeds, seedArea, area, borders, held);
    }

    /// <summary>
    /// The land a seed holds within so many steps of it (Framework 0.875.0), each node with its steps from the seed, nearest first: over any ground, as a bird
    /// flies, so land across a bay is found; water and impassable ground are crossed but never given.
    /// </summary>
    public static void LandOf(TerritoryGraph graph, TerritoryMap map, int seed, int most, List<(int Node, int Steps)> into)
    {
        into.Clear();
        int start = map.Seeds[seed].Node;
        if (start < 0 || start >= graph.Count) return;
        var seen = new HashSet<int> { start };
        var edge = new List<int> { start };
        var next = new List<int>();
        for (int steps = 0; edge.Count > 0; steps++)
        {
            foreach (int node in edge)
            {
                if (map.SeedOf[node] == seed && graph.Ground[node] == TerritoryGround.Land) into.Add((node, steps));
                if (steps >= most) continue;
                for (int i = graph.Offsets[node], end = graph.Offsets[node + 1]; i < end; i++)
                    if (seen.Add(graph.Neighbours[i])) next.Add(graph.Neighbours[i]);
            }
            (edge, next) = (next, edge);
            next.Clear();
        }
    }

    /// <summary>
    /// Whether a holder's land changed enough to be told (TE13): by <see cref="TerritoryFigures.newsShare"/> of what it held, either way. A holder that
    /// held nothing before, or holds nothing now, is told by its towns' own news, not here.
    /// </summary>
    public static int NewsWorthy(int before, int now, TerritoryFigures f)
    {
        if (before <= 0 || now <= 0) return 0;
        double change = (now - before) / (double)before;
        return change >= f.newsShare - Same ? 1 : change <= -f.newsShare + Same ? -1 : 0;
    }
}
