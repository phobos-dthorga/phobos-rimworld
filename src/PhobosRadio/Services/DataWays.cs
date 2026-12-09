using System;
using Phobos.Framework.WorldMap;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One hop of a way for data: its ends, and its speed each way on the air. A hop by microwave (<paramref name="Beam"/>) is as fast as its links are now.</summary>
public sealed record DataHop(RelayNode A, RelayNode B, double There, double Back, bool Beam);

/// <summary>A way for data between two places by radio: straight, or sent on by relays that carry data.</summary>
public sealed class DataRadioWay
{
    public IReadOnlyList<DataHop> Hops { get; }

    public DataRadioWay(IReadOnlyList<DataHop> hops) => Hops = hops;

    public RelayNode First => Hops[0].A;
    public RelayNode Last => Hops[Hops.Count - 1].B;
    public int Relays => Hops.Count - 1;

    /// <summary>The relays it goes through, in order.</summary>
    public IEnumerable<RelayNode> Through => Hops.Skip(1).Select(hop => hop.A);

    /// <summary>Its speed each way now, in bits a second: its slowest hop's. Nothing once a microwave hop of it is down.</summary>
    public (double There, double Back) Speed
    {
        get
        {
            double there = double.PositiveInfinity, back = double.PositiveInfinity;
            foreach (DataHop hop in Hops)
            {
                double beam = hop.Beam ? Backbone.Fastest(hop.A, hop.B)?.Worth ?? 0 : 0;
                there = Math.Min(there, hop.Beam ? beam : hop.There);
                back = Math.Min(back, hop.Beam ? beam : hop.Back);
            }
            return (there, back);
        }
    }

    /// <summary>The slower of its two ways, in bits a second.</summary>
    public double Slower => Math.Min(Speed.There, Speed.Back);

    /// <summary>Whether everything on it still stands and works. Its signals are weighed afresh when it is looked for again.</summary>
    public bool Works => Hops.All(hop => DataWays.Works(hop.A) && DataWays.Works(hop.B)) && Slower >= DataWayRule.LeastBps;
}

/// <summary>
/// The fastest way for data by radio between two homes of the colony's, or from a home to a town (Radio 0.174.0; docs/development/radio-data-links.md, DL27):
/// both ends need a data modem, and so does every relay on the way. It is <see cref="RelayRule.Best"/> over the hops' speeds, as the relays' search is over
/// what they have to spare, with the same most hops. Data takes one channel, and books none: calls come first.
/// <para>Cost: nothing without a data modem at both ends. With them one search, kept a game hour for each pair of places while its stations and their
/// modems stay as they are: a link sum for each pair among the ends and the relays that carry data, which are few. Nothing runs on its own or is saved.</para>
/// </summary>
public static class DataWays
{
    const int KeepTicks = GenDate.TicksPerHour;

    static readonly TickCache<(Map Home, bool Called), List<RelayNode>> ends = new(GenTicks.TickRareInterval, 32);
    static readonly TickCache<(Map Home, WorldObject Far, int Ends, DataSpeedChoice Choice), DataRadioWay?> ways = new(KeepTicks, 512);
    static readonly TickCache<int, bool> sends = new(GenTicks.TickRareInterval, 4);

    /// <summary>A modem or a data relay was fitted or taken away: every way is looked for again.</summary>
    public static void Forget()
    {
        ends.Empty();
        ways.Empty();
        weighed.Clear();
        sends.Empty();
        between.Empty();
        HfMail.Forget();
    }

    /// <summary>Whether any home has a station that could send data: with one, the mail window is offered (Radio 0.175.0: to towns too, so one home is enough).</summary>
    public static bool AnyHomeSends => sends.Get(0, static _ => Find.Maps.Any(map => WorldPlaces.PlayersPlace(map) && EndsOf(map, called: false).Count > 0));

    /// <summary>
    /// The fastest way from a home to another home or to a town, or null when no radio way carries data. The way starts at <paramref name="home"/>.
    /// <paramref name="called"/>: somebody at the desk calls that town, so a beam is turned to it. Mail goes with nobody there, and a beam stays as it points.
    /// </summary>
    public static DataRadioWay? Between(Map home, WorldObject far, bool called = false)
    {
        bool town = !(far is MapParent { HasMap: true } ours && WorldPlaces.PlayersPlace(ours.Map));
        List<RelayNode> here = EndsOf(home, called: town && called);
        if (here.Count == 0) return null;
        List<RelayNode> there;
        if (far is MapParent { HasMap: true } parent && !town) there = EndsOf(parent.Map, called: false);
        else if (EndOf(far) is { } end) there = new List<RelayNode> { end };
        else return null;
        if (there.Count == 0) return null;
        var key = (home, far, Gen.HashCombineInt(Signature(here), town ? called ? 1 : 0 : Signature(there)), RadioMod.Settings.dataSpeed);
        if (ways.TryGet(key, out DataRadioWay? kept) && (kept == null || kept.Works)) return kept;
        DataRadioWay? found = Search(here, there, RadioRulesDef.Current);
        ways.Set(key, found);
        if (found != null) NoteFound(home, far, found);
        return found;
    }

    /// <summary>The end a place other than a home takes data by: a town's set, or (Radio 0.188.0, for a mailbox) a relay mast's or post's; null without a modem for it.</summary>
    static RelayNode? EndOf(WorldObject place) => place switch
    {
        Settlement town when SettlementRadios.EndOf(town) is { } set && RadioData.HasFastModem(set.End) => set,
        IMailboxSite site when site.Node() is { } node && CarriesData(node) => node,
        _ => null,
    };

    static readonly TickCache<(int A, int B, DataSpeedChoice Choice), double> between = new(KeepTicks, 256);

    /// <summary>
    /// How fast data crosses between two places by radio, in bits a second, or nought (Radio 0.188.0): from a home by its fastest way, and straight between two of the others
    /// that hold mail. No farther than a call by VHF, UHF and relays is ever looked for. The straight ones are kept a game hour.
    /// </summary>
    public static double SpeedBetween(WorldObject a, WorldObject b)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        if (SpacePath.GroundTilesApart(a.Tile, b.Tile, rules) > rules.factionSearchTiles) return 0;
        if (a is MapParent { HasMap: true } home && WorldPlaces.PlayersPlace(home.Map)) return Between(home.Map, b)?.Slower ?? 0;
        if (b is MapParent { HasMap: true } there && WorldPlaces.PlayersPlace(there.Map)) return Between(there.Map, a)?.Slower ?? 0;
        return between.Get((System.Math.Min(a.ID, b.ID), System.Math.Max(a.ID, b.ID), RadioMod.Settings.dataSpeed), _ =>
            EndOf(a) is { } first && EndOf(b) is { } second && LinkBudgetService.EvaluateWorld(first, second, rules) is { Band.path: not BandPath.Hf } link && OverAir(link) is var (forth, back)
                ? DataWayRule.Hop(forth, back) ?? 0 : 0);
    }

    /// <summary>A home's stations' ends that could send data now: with power, a data modem, and a band wide enough for one.</summary>
    static List<RelayNode> EndsOf(Map map, bool called) => ends.Get((map, called), static key =>
        (key.Called ? FactionDoctors.CallEnds(key.Home) : FactionDoctors.StationEnds(key.Home)).Where(CarriesData).ToList());

    /// <summary>Whether a place could send data on, or take it in: a data modem, and a band that is not HF, whose channels are too narrow for one.</summary>
    static bool CarriesData(RelayNode node) => RadioData.HasFastModem(node.End) && node.End.Bands.Any(band => band.path != BandPath.Hf);

    /// <summary>Which ends there are, and how many modems each has: a station built, switched off or given a faster modem starts the search again.</summary>
    static int Signature(List<RelayNode> here)
    {
        int hash = here.Count;
        foreach (RelayNode node in here)
            hash = Gen.HashCombineInt(hash, node.End.Thing.thingIDNumber, node.End.Cell.GetHashCode(), (int)(node.End.AntennaHeightMetres * 10f));
        return hash;
    }

    /// <summary>
    /// The relays that carry data now. A satellite has its own ways for data (its memory, or speech alone), and a vehicle's repeater kit passes speech alone.
    /// </summary>
    static IEnumerable<RelayNode> Relays() =>
        RelayNodes.All().Where(node => node.Owner is not ISpaceNode && RelayNodes.ClassOf(node) == RelayClass.Station && CarriesData(node));

    /// <summary>Whether what stands at one end of a hop still works.</summary>
    internal static bool Works(RelayNode node) => node.Owner switch
    {
        WorldObject_PhobosRelayMast mast => !mast.Destroyed && mast.Works,
        Outpost_PhobosRelayPost post => !post.Destroyed && post.Manned,
        WorldObject place => !place.Destroyed,
        _ => node.End.Thing is { Spawned: true } station && RadioFlare.Works(station),
    };

    static DataRadioWay? Search(List<RelayNode> here, List<RelayNode> there, RadioRulesDef rules)
    {
        // Node 0 stands for every end at the start: they share one tile.
        var nodes = new List<RelayNode> { here[0] };
        foreach (RelayNode relay in Relays())
            if (relay.Tile != here[0].Tile && relay.Tile != there[0].Tile) nodes.Add(relay);
        int firstTarget = nodes.Count;
        nodes.AddRange(there);
        var startsAt = new Dictionary<int, RelayNode>();
        double? Worth(int a, int b)
        {
            if (a != 0) return HopOf(nodes[a], nodes[b], rules) is { } hop ? DataWayRule.Hop(hop.There, hop.Back) : null;
            double? best = null;
            foreach (RelayNode end in here)
            {
                if (HopOf(end, nodes[b], rules) is not { } hop || DataWayRule.Hop(hop.There, hop.Back) is not { } worth || worth <= best) continue;
                best = worth;
                startsAt[b] = end;
            }
            return best;
        }
        RelayRule.Chain chain = RelayRule.Best(nodes.Count, 0, i => i >= firstTarget, i => i < firstTarget, Worth, rules.maxRelayHops);
        if (!chain.Found) return null;
        var hops = new List<DataHop>();
        for (int i = 0; i + 1 < chain.Path.Count; i++)
            if (HopOf(i == 0 ? startsAt[chain.Path[1]] : nodes[chain.Path[i]], nodes[chain.Path[i + 1]], rules) is { } hop) hops.Add(hop);
        return hops.Count == chain.Path.Count - 1 ? new DataRadioWay(hops) : null;
    }

    /// <summary>The hops between two relays, or from a home's station to one, weighed in this tick: a list of many towns asks for the same ones for each of them.</summary>
    static readonly Dictionary<(object A, int AtA, object B, int AtB, DataSpeedChoice Choice), DataHop?> weighed = new();
    static int weighedTick = -1;

    static DataHop? HopOf(RelayNode a, RelayNode b, RadioRulesDef rules)
    {
        if (b.Owner is Settlement) return WeighHop(a, b, rules);
        if (weighedTick != Find.TickManager.TicksGame)
        {
            weighed.Clear();
            weighedTick = Find.TickManager.TicksGame;
        }
        // A station has an end for each antenna, and a call's ends are the same ones with their beams turned.
        static int At(RelayNode node) => Gen.HashCombineInt(node.End.Thing.thingIDNumber, node.End.Cell.GetHashCode(), node.End.Steered ? 1 : 0, (int)(node.End.AntennaHeightMetres * 10f));
        var key = (a.Owner, At(a), b.Owner, At(b), RadioMod.Settings.dataSpeed);
        if (!weighed.TryGetValue(key, out DataHop? hop)) weighed[key] = hop = WeighHop(a, b, rules);
        return hop;
    }

    /// <summary>One hop's speed each way: by microwave where links join the two, else in one channel of the air between them by the player's chosen rule.</summary>
    static DataHop? WeighHop(RelayNode a, RelayNode b, RadioRulesDef rules)
    {
        if (Backbone.Fastest(a, b) is { Worth: > 0 } beam) return new DataHop(a, b, beam.Worth, beam.Worth, true);
        if (LinkBudgetService.EvaluateWorld(a, b, rules) is not { } link) return null;
        (double there, double back) = OverAir(link);
        return new DataHop(a, b, there, back, false);
    }

    /// <summary>A link's speed each way in one channel of the air between its ends, by the player's chosen rule.</summary>
    static (double There, double Back) OverAir(LinkEvaluation link)
    {
        if (RadioMod.Settings.dataSpeed == DataSpeedChoice.Shannon) return RadioData.InOneChannel(link);
        DataLink data = RadioData.Of(link);
        return (data.Forward.Bps, data.Reverse.Bps);
    }

    // ---- While something crosses ----

    /// <summary>Whether every relay on a way has a channel its calls have left over. Where data is not counted it always has.</summary>
    static bool RelaysHaveRoom(DataRadioWay way) => RadioMod.Settings.dataSpeed == DataSpeedChoice.Fixed
        || way.Through.All(relay => RelayNodes.Use(relay.Owner).Held < relay.ChannelsOrRules);

    /// <summary>The share of its speed a way has now, with the room at each end. <paramref name="besidesData"/>: leaving out the data crossing already.</summary>
    public static (double Share, DataRoom First, DataRoom Last) RoomOf(DataRadioWay way, bool besidesData = false)
    {
        DataRoom first = DataChannels.Now(way.First.End.Thing, besidesData), last = DataChannels.Now(way.Last.End.Thing, besidesData);
        return (DataWayRule.Share(first, last, RelaysHaveRoom(way)), first, last);
    }

    static readonly Dictionary<(WorldObject From, WorldObject To), (DataRadioWay Way, int Until)> carrying = new();

    /// <summary>Data crosses a way until then: its microwave hops are drawn carrying it, and the rest by <see cref="Carrying"/>.</summary>
    public static void Carry(Map home, WorldObject far, DataRadioWay way, int until)
    {
        carrying[(home.Parent, far)] = (way, until);
        foreach (DataHop hop in way.Hops)
            if (hop.Beam && Backbone.Fastest(hop.A, hop.B) is { } beam) Backbone.Carry(beam, until);
    }

    /// <summary>The hops on the air that data crosses now, for the world map's picture.</summary>
    public static IEnumerable<DataHop> Carrying()
    {
        if (carrying.Count == 0) yield break;
        int now = Find.TickManager.TicksGame;
        foreach ((DataRadioWay way, int until) in carrying.Values)
        {
            if (now > until || until - now > 10000) continue;
            foreach (DataHop hop in way.Hops)
                if (!hop.Beam) yield return hop;
        }
    }

    /// <summary>A new game, or another: nothing of the last one's is drawn.</summary>
    public static void Clear()
    {
        carrying.Clear();
        weighed.Clear();
        weighedTick = -1;
    }

    static void NoteFound(Map home, WorldObject far, DataRadioWay way)
    {
        string how = way.Relays > 0 ? "relays" : "straight";
        if (!Seen.Wants("radio.data-way", way.First.End.Thing, how)) return;
        Seen.Note("radio.data-way", way.First.End.Thing, home.Parent.LabelCap + " to " + far.LabelCap + string.Concat(way.Through.Select(relay => ", by " + relay.Label)), how,
            new[] { new KeyValuePair<string, double>("bps", way.Slower), new KeyValuePair<string, double>("relays", way.Relays) });
    }
}
