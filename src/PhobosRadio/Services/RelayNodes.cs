using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Space;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Phobos.Framework.Items;
using Verse;
using Verse.Sound;

namespace Phobos.Radio.Services;

/// <summary>
/// One place a call can be passed on from, on the world map: its radio end, its tile, a label for the player, what owns it (a convoy, a
/// vehicle, a mast), so a convoy never relays its own call, whether its source declares a repeater on it (a vehicle's repeater kit; a
/// mast always), the height its tile's ground lifts it by (its source supplies it: Propagation.SiteHeightMetres), and since Radio 0.24.0
/// how many channels it has to relay on (0: the rules' <see cref="RadioRulesDef.repeaterChannels"/>). <paramref name="Airborne"/> (Radio
/// 0.48.0): its height is its own, in the air, not its tile's ground; only a picture reads it (the side view draws no hill under it).
/// <paramref name="Moving"/> (Radio 0.49.1): it relays while on the move, so its tile changes as it goes (an aircraft in transit). Calls
/// pass through it as through any relay; only the world map's network picture leaves it out, as it would start again at every tile.
/// <paramref name="Hops"/> (Radio 0.338.0, EW23): a station of ours with the frequency-hopping upgrade; only a faction that hops itself can
/// overhear it (<see cref="RadioDiplomacy.Ears"/>).
/// </summary>
public sealed record RelayNode(RadioEndpoint End, PlanetTile Tile, string Label, object Owner, bool Repeater = false, double SiteMetres = 0, int Channels = 0,
    bool Airborne = false, bool Moving = false, bool Hops = false)
{
    /// <summary>
    /// The height a tile's ground lifts a node on it by; nothing where there is no tile (Radio 0.591.1). The game gives a pocket map none: a cave, a facility
    /// below ground, the inside of a vehicle or a machine. Such a node is not <see cref="Placed"/>, so nothing between tiles reaches it.
    /// </summary>
    public static double SiteOf(PlanetTile tile) => tile.Valid ? Propagation.SiteHeightMetres((int)Find.WorldGrid[tile].hilliness) : 0.0;

    /// <summary>
    /// Whether it stands anywhere on or above the world (Radio 0.591.1): a satellite by its orbit, anything else by its tile. The game answers for the centre of
    /// a missing tile with the middle of the planet, from where every satellite is straight overhead, so this is asked before any hop to one is measured.
    /// </summary>
    public bool Placed => Tile.Valid || Owner is ISpaceNode;

    /// <summary>The channels it relays on.</summary>
    public int ChannelsOrRules => Channels > 0 ? Channels : RadioRulesDef.Current.repeaterChannels;
}

/// <summary>Something that offers relays: the vehicles tie-in (halted convoys, parked vehicles), relay masts, home stations with a
/// repeater, relay posts.</summary>
public interface IRelaySource
{
    IEnumerable<RelayNode> Nodes();
}

/// <summary>
/// The relays on the world map, from every registered source (Radio 0.22.0; radio-autonomy's relay design). A relay is a hop, never a
/// second system: every hop goes through <see cref="LinkBudgetService.EvaluateWorld"/>, and <see cref="RelayRule"/> picks the chain whose
/// worst hop has the most to spare. Since Radio 0.24.0 a relayed call takes channels at each relay it passes through (<see cref="RelayLedger"/>):
/// a relay with no room for the caller's kind is left out of its search, and the chain found holds its places until the caller stops asking.
/// <para>Cost: the ledger is a few lists, asked once a relay a search; nothing runs on its own and nothing is saved.</para>
/// </summary>
public static class RelayNodes
{
    static readonly List<IRelaySource> sources = new() { new RelayMastSource(), new HomeStationRelaySource(), new RelayPostSource(), new SatelliteRelaySource() };
    static readonly RelayLedger ledger = new();
    static readonly Dictionary<object, string> busy = new();
    static Game? ledgerGame;
    static KindShape[]? shapes;

    public static void Register(IRelaySource source)
    {
        if (!sources.Contains(source)) sources.Add(source);
    }

    /// <summary>Every relay now that may pass a call on.</summary>
    public static IEnumerable<RelayNode> All() => sources.SelectMany(s => s.Nodes()).Where(CanRelay);

    /// <summary>Each powered station's ends on each home map, or on one map only, as targets for a call home.</summary>
    public static List<RelayNode> HomeEnds(Map? only = null)
    {
        var ends = new List<RelayNode>();
        foreach (Map map in Find.Maps.Where(m => WorldPlaces.PlayersPlace(m) && (only == null || m == only)))
        {
            foreach (CompRadio station in RadioNet.For(map).Stations)
            {
                if (!RadioFlare.Works(station.parent)) continue;
                foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
                    ends.Add(new RelayNode(end, map.Tile, map.Parent.LabelCap, map, SiteMetres: RelayNode.SiteOf(map.Tile)));
            }
        }
        return ends;
    }

    /// <summary>The ledger of this game: started afresh when a game is loaded or begun, since nothing in it is saved.</summary>
    static RelayLedger Ledger
    {
        get
        {
            if (ledgerGame != Current.Game)
            {
                ledger.Clear();
                busy.Clear();
                ledgerGame = Current.Game;
            }
            return ledger;
        }
    }

    /// <summary>Each channel kind's shape, as a station's ledger counts it.</summary>
    static KindShape[] Shapes
    {
        get
        {
            if (shapes != null) return shapes;
            var rules = RadioRulesDef.Current;
            var kinds = ChannelKindDef.InOrder;
            shapes = new KindShape[kinds.Count];
            for (var k = 0; k < kinds.Count; k++)
                shapes[k] = new KindShape(Channels.PerUse(kinds[k].Mode.bandwidthHz, rules.channelWidthHz), Channels.RadiosPerUse(kinds[k].Mode.dutyCycle), kinds[k].preempts);
            return shapes;
        }
    }

    static int KindOf(RelayNode node) => node.End.Kind.LedgerIndex;

    /// <summary>How many calls pass through the relay this owns now, and the channels they hold there.</summary>
    public static (int Calls, int Held) Use(object owner) => Ledger.Use(owner, Shapes, Find.TickManager.TicksGame);

    /// <summary>The channels a picture finds free at a relay now (Radio 0.181.0), its own and its convoy's call not counted against it.</summary>
    public static int LeftFor(RelayNode relay, object watcher, object convoy) =>
        Ledger.Left(relay.Owner, watcher, convoy, Shapes, relay.ChannelsOrRules, Find.TickManager.TicksGame);

    /// <summary>A picture somebody watches holds these channels at each relay on its way until then (Radio 0.181.0; docs/development/radio-data-links.md).</summary>
    public static void HoldPicture(object watcher, object convoy, ChannelKindDef kind, IReadOnlyDictionary<object, int> channelsAt, int until) =>
        Ledger.HoldOwn(watcher, convoy, kind.LedgerIndex, channelsAt, Find.TickManager.TicksGame, until);

    /// <summary>A relay's line for its inspect pane: the calls through it and its channels in use, or null with none.</summary>
    public static string? UseLine(object owner, int channels)
    {
        var (calls, held) = Use(owner);
        if (calls == 0) return null;
        return (held >= channels ? "PhobosRadio_RelayUseFull" : "PhobosRadio_RelayUse").Translate(calls.Named("CALLS"), held.Named("HELD"), channels.Named("CHANNELS")).Resolve();
    }

    /// <summary>The relays that would have carried this caller's last call but had no room, as a list for the player, or null.</summary>
    public static string? BusyFor(object caller) => busy.TryGetValue(caller, out var names) && ledgerGame == Current.Game ? names : null;

    /// <summary>
    /// Whether this node may pass a call on between tiles: the one place relaying is gated (the owner's card of 26 Nov 2026, "Two kinds, by
    /// physics": between tiles it needs a repeater). Its source declares one, or its radio relays by itself.
    /// </summary>
    public static bool CanRelay(RelayNode node) => (node.Repeater || node.End.Thing?.TryGetComp<CompRadio>()?.Props.relays == true)
        // Radio 0.300.0 (PU17): a relay a nuclear pulse knocked out passes nothing on until it is back.
        && !RadioPulse.PlaceOut(node.Owner);

    /// <summary>A caller whose call goes another way after all lets go of its places at the relays (Radio 0.138.1).</summary>
    public static void LetGo(object caller) => Ledger.Release(caller);

    /// <summary>Nobody's call: asking the ledger with it finds room only where a new caller would.</summary>
    static readonly object NewCaller = new();

    /// <summary>
    /// Whether a new call of this channel kind would find room at this relay now (Radio 0.48.0, for the world map's pictures): the
    /// ledger's own answer for a caller that holds no place there, or for <paramref name="holder"/>. It only looks: nothing is booked.
    /// </summary>
    public static bool HasRoomFor(RelayNode relay, ChannelKindDef kind, object? holder = null) =>
        Ledger.HasRoom(relay.Owner, holder ?? NewCaller, kind.LedgerIndex, Shapes, relay.ChannelsOrRules, Find.TickManager.TicksGame);

    /// <summary>A call to a far town through satellites is made (Radio 0.139.0): it takes a channel at each for the rules' lease, as a chain found by
    /// <see cref="BestChain(IReadOnlyList{RelayNode}, IReadOnlyList{RelayNode}, IEnumerable{RelayNode}, object)"/> does. Nothing for any other call.</summary>
    public static void Book(SatelliteWay? way)
    {
        if (way == null) return;
        int now = Find.TickManager.TicksGame, until = now + RadioRulesDef.Current.relayLeaseTicks;
        Ledger.Hold(way.Holder, way.Kind.LedgerIndex, way.Relays.Select(relay => relay.Owner), Shapes,
            owner => way.Relays.First(relay => relay.Owner == owner).ChannelsOrRules, now, until);
        // Radio 0.181.0: by a far ground station, it crosses the microwave links to get there.
        if (way.Ground is { } ground) Backbone.Carry(way.Home, ground, until);
    }

    /// <summary>
    /// What one hop between two nodes has to spare, or null when they are not in touch (Radio 0.41.0: through the tiles' own link budget,
    /// high ground between them included). The one hop both searches below ask. Without <paramref name="faint"/> (Radio 0.178.0) a spoken hop must
    /// be workable, whichever way the player has links run.
    /// </summary>
    static double? HopMargin(RelayNode a, RelayNode b, RadioRulesDef rules, bool faint = true) =>
        Backbone.Between(a, b) is { } way ? Joined(way, rules)
        : LinkBudgetService.EvaluateWorld(a, b, rules) is { } link && (faint ? link.InTouch : link.Workable) ? link.MarginDb : null;

    /// <summary>What a call has to spare over the microwave links between two places (Radio 0.181.0), or null where none join them.</summary>
    public static double? ByMicrowave(RelayNode a, RelayNode b, RadioRulesDef rules) => Backbone.Between(a, b) is { } way ? Joined(way, rules) : null;

    /// <summary>What a hop by microwave has to spare (Radio 0.151.0; docs/development/radio-data-links.md, DL24): the call crosses as data, so it is as clean
    /// as speech can be while the links hold, however many there are, and has the weakest one's spare on top.</summary>
    static double Joined(BackboneWay way, RadioRulesDef rules) => rules.cleanDb + way.Worth;

    /// <summary>One hop of a call's way as it really goes (Radio 0.151.0): itself, or the microwave links it is made of, each with what it has to spare.</summary>
    public static IEnumerable<(RelayNode A, RelayNode B, double? MarginDb)> Crossed(RelayNode a, RelayNode b, RadioRulesDef rules)
    {
        if (Backbone.Between(a, b) is not { } way)
        {
            yield return (a, b, LinkBudgetService.EvaluateWorld(a, b, rules)?.MarginDb);
            yield break;
        }
        foreach ((BackboneLink link, bool forward) in Backbone.Links(way))
            if (link.Nodes is { } ends) yield return (forward ? ends.A : ends.B, forward ? ends.B : ends.A, link.Evaluation?.MarginDb);
    }

    /// <summary>The hop as a radio link, or null where microwave carries it (Radio 0.151.0): what the two ends hear of each other on the air.</summary>
    public static LinkEvaluation? OnAir(RelayNode a, RelayNode b, RadioRulesDef rules) =>
        Backbone.Between(a, b) != null ? null : LinkBudgetService.EvaluateWorld(a, b, rules);

    /// <summary>
    /// How fast a chain already found carries a picture from its start to its end, in bits a second (Radio 0.173.0; docs/development/radio-data-links.md,
    /// DL45): its slowest hop. <paramref name="carried"/> is the modem whose tones pass any voice line. One look at each hop the search just weighed.
    /// </summary>
    public static double CarriedBps(RelayRule.Chain chain, IReadOnlyList<RelayNode> nodes, ModeDef? carried, RadioRulesDef rules)
    {
        double slowest = double.PositiveInfinity;
        for (int hop = 0; hop + 1 < chain.Path.Count; hop++)
        {
            RelayNode a = nodes[chain.Path[hop]], b = nodes[chain.Path[hop + 1]];
            double here = Backbone.Between(a, b) is { } way ? Backbone.Links(way).Select(crossed => crossed.Link.SlowerWay).DefaultIfEmpty(0).Min()
                : OnAir(a, b, rules) is { } link ? RadioData.InOneChannel(link, carried, passedOn: chain.Relays > 0).There : 0;
            slowest = System.Math.Min(slowest, here);
        }
        return double.IsPositiveInfinity(slowest) ? 0 : slowest;
    }

    /// <summary>
    /// What a call that has reached this relay has to spare from here to any of the targets, through the other relays, in at most
    /// <paramref name="hops"/> hops; null when it reaches none (Radio 0.43.0, for the whole network's picture on the world map). The same
    /// search as <see cref="BestChain"/> and the same hops, but it only looks: it books no channel, plays no tone and notes nothing, and it
    /// takes no account of a relay being full.
    /// </summary>
    public static double? OnwardMargin(RelayNode relay, IReadOnlyList<RelayNode> targets, IEnumerable<RelayNode> relays, int hops, RadioRulesDef rules)
    {
        if (hops <= 0 || targets.Count == 0) return null;
        var nodes = new List<RelayNode> { relay };
        foreach (RelayNode other in relays)
            if (other.Owner != relay.Owner) nodes.Add(other);
        int firstTarget = nodes.Count;
        nodes.AddRange(targets);
        RelayRule.Chain chain = RelayRule.BestByClass(nodes.Count, 0, i => i >= firstTarget, i => i < firstTarget, (a, b) => HopMargin(nodes[a], nodes[b], rules),
            hops, i => (int)ClassOf(nodes[i]), rules.relayClassTieDb);
        return chain.Found ? chain.WorstMarginDb : null;
    }

    /// <summary>
    /// A relay's class between tiles (Radio 0.125.0; the owner's answer of 1 Dec 2026, "Class breaks ties"): a vehicle or a convoy is
    /// <see cref="RelayClass.Vehicle"/>; everything else (a mast, a relay post, a home station's repeater, a satellite) is fixed kit,
    /// <see cref="RelayClass.Station"/>. People never relay between tiles.
    /// </summary>
    public static RelayClass ClassOf(RelayNode node) => node.Owner is Pawn or RimWorld.Planet.Caravan ? RelayClass.Vehicle : RelayClass.Station;

    /// <summary>
    /// The best chain from one end to any of the targets, through the relays, on the world map: the hops' distances at the rules' metres
    /// a tile, each evaluated once, the chain at most the rules' hops. Null when nothing reaches. A relay with no room for the caller (the
    /// owner of <paramref name="from"/>) is left out; the chain found holds a place at each of its relays for the rules' lease, and a caller
    /// that finds none lets go of its places. A target is any end the caller names: home's stations for "reach home", or one colony's alone,
    /// so another colony's station with a repeater relays toward it. <paramref name="leaseHolder"/> (Radio 0.24.1) is whose places these
    /// are, the caller's own by default: a second search for the same convoy aimed at one colony books under its own name, so it neither
    /// takes over nor lets go of the places the convoy's own reach home holds. A convoy calling home and one colony at once holds two calls.
    /// </summary>
    public static (RelayRule.Chain chain, List<RelayNode> nodes)? BestChain(RelayNode from, IReadOnlyList<RelayNode> targets, IEnumerable<RelayNode> relays,
        object? leaseHolder = null) => BestChain(new[] { from }, targets, relays, leaseHolder);

    /// <summary>
    /// The same from a place with several ends (Radio 0.137.0; docs/development/radio-hf-planet.md): every antenna the colony's stations have, or a
    /// convoy's radios, each first hop on whichever serves it best, so one search gives the best chain over them all and each hop between relays is
    /// weighed once. The node at the chain's start is the end it uses. <paramref name="froms"/> share one owner and one tile. Any hop in touch
    /// counts, a faint spoken one too where words are counted, but for a caller that looks for a better way first (<paramref name="faint"/> false).
    /// </summary>
    public static (RelayRule.Chain chain, List<RelayNode> nodes)? BestChain(IReadOnlyList<RelayNode> froms, IReadOnlyList<RelayNode> targets,
        IEnumerable<RelayNode> relays, object? leaseHolder = null, bool faint = true)
    {
        RelayNode from = froms[0];
        var rules = RadioRulesDef.Current;
        int now = Find.TickManager.TicksGame;
        int kind = KindOf(from);
        object holder = leaseHolder ?? from.Owner;
        RelayLedger leases = Ledger;
        // Radio 0.591.1: from a pocket map (a cave, a facility below ground) nothing between tiles is reached, so nothing is searched.
        if (!from.Placed)
        {
            leases.Release(holder);
            return null;
        }
        var full = new List<RelayNode>();
        var nodes = new List<RelayNode> { from };
        foreach (RelayNode relay in relays)
        {
            if (relay.Owner == from.Owner) continue;
            if (leases.HasRoom(relay.Owner, holder, kind, Shapes, relay.ChannelsOrRules, now)) nodes.Add(relay);
            else full.Add(relay);
        }
        int firstTarget = nodes.Count;
        nodes.AddRange(targets);
        var firstHopFrom = new Dictionary<int, RelayNode>();
        double? Hop(int a, int b)
        {
            if (a != 0 || froms.Count == 1) return HopMargin(nodes[a], nodes[b], rules, faint);
            double? best = null;
            foreach (RelayNode end in froms)
            {
                if (HopMargin(end, nodes[b], rules, faint) is not { } margin || best is { } held && margin <= held) continue;
                best = margin;
                firstHopFrom[b] = end;
            }
            return best;
        }
        // Radio 0.125.0: the relays' classes break ties, fixed kit before vehicles (the owner's answer of 1 Dec 2026).
        RelayRule.Chain chain = RelayRule.BestByClass(nodes.Count, 0, i => i >= firstTarget, i => i < firstTarget, Hop, rules.maxRelayHops,
            i => (int)ClassOf(nodes[i]), rules.relayClassTieDb);
        // The busy line is the convoy's own reach home's; a search aimed at one colony leaves it alone.
        bool own = Equals(holder, from.Owner);
        if (own) busy.Remove(from.Owner);
        if (!chain.Found)
        {
            leases.Release(holder);
            if (own && full.Count > 0)
            {
                busy[from.Owner] = full.Select(r => r.Label).Distinct().ToCommaList(useAnd: true);
                if (Seen.Wants("radio.relay-busy", from.End.Thing)) Seen.Note("radio.relay-busy", from.End.Thing, busy[from.Owner]);
            }
            return null;
        }
        if (firstHopFrom.TryGetValue(chain.Path[1], out RelayNode? used))
        {
            nodes[0] = used;
            kind = KindOf(used);
        }
        var held = chain.Path.Skip(1).Take(chain.Relays).Select(i => nodes[i]).ToList();
        // A repeater station on a map that this call starts to pass through now, not one it held already (Radio 0.30.0, S166).
        var starting = held.Where(r => r.Owner is Thing { Spawned: true } && !leases.Holds(r.Owner, holder, now)).Select(r => (Thing)r.Owner).ToList();
        leases.Hold(holder, kind, held.Select(r => r.Owner), Shapes, owner => held.First(r => r.Owner == owner).ChannelsOrRules, now, now + rules.relayLeaseTicks);
        // Radio 0.151.0: the microwave links it crosses carry it for as long as it holds its places.
        for (int hop = 0; hop + 1 < chain.Path.Count; hop++) Backbone.Carry(nodes[chain.Path[hop]], nodes[chain.Path[hop + 1]], now + rules.relayLeaseTicks);
        // Its courtesy tone and squelch tail there, heard by whoever stands near it (the owner's card of 27 Nov 2026, "At the repeater on its map").
        foreach (Thing station in starting)
        {
            RadioSoundDefOf.PhobosRadio_RepeaterCourtesy.PlayOneShot(new TargetInfo(station.Position, station.Map));
            Seen.Note("radio.repeater-courtesy", station);
        }
        foreach (RelayNode relay in held)
        {
            if (relay.Owner is Outpost_PhobosRelayPost && Seen.Wants("radio.relay-post", from.End.Thing)) Seen.Note("radio.relay-post", from.End.Thing, relay.Label);
            else if (relay.Owner is Thing { Spawned: true } && Seen.Wants("radio.relay-station", from.End.Thing)) Seen.Note("radio.relay-station", from.End.Thing, relay.Label);
        }
        return (chain, nodes);
    }
}

/// <summary>
/// The colony's own stations as relays between tiles (Radio 0.24.0; the owner's cards of 26 and 27 Nov 2026: "home station" among the four
/// relay sites, and "Station upgrade" for how one becomes a relay): each powered station on a home map with the repeater upgrade fitted.
/// It passes on only a call aimed at another colony, since a call that reaches any colony is home already.
/// </summary>
public sealed class HomeStationRelaySource : IRelaySource
{
    public IEnumerable<RelayNode> Nodes()
    {
        if (Find.Maps == null) yield break;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map)) continue;
            foreach (CompRadio station in RadioNet.For(map).Stations)
            {
                if (RadioUpgrades.Figure(station.parent, RadioUpgrades.Repeater, 0f) < 1f) continue;
                if (!Phobos.Radio.Services.RadioFlare.Works(station.parent)) continue;
                foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
                    yield return new RelayNode(end, map.Tile, map.Parent.LabelCap, station.parent, Repeater: true, SiteMetres: RelayNode.SiteOf(map.Tile));
            }
        }
    }
}

/// <summary>The relay masts standing on the world map, as relays.</summary>
public sealed class RelayMastSource : IRelaySource
{
    public IEnumerable<RelayNode> Nodes()
    {
        if (Find.WorldObjects == null) yield break;
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
        {
            if (thing is WorldObject_PhobosRelayMast mast && mast.Node() is { } node) yield return node;
        }
    }
}

/// <summary>
/// A relay mast standing on a world tile (Radio 0.22.0; the owner's card of 26 Nov 2026: "A relay mast built on a tile"): a small solar
/// mast with a relay radio, built by a convoy at a halt, passing calls on until it is taken down. Its radio is a thing it holds (never on a
/// map), so a hop to it goes through the one link budget like any other. No power, weather or wear: a simplification of this first slice.
/// </summary>
public class WorldObject_PhobosRelayMast : WorldObject, IThingHolder, IGroundSite, IDataRelaySite, IMailboxSite, IDishPowerSite
{
    // Radio 0.188.0 (docs/development/radio-mail.md, ML9): a mailbox that holds the colony's mail and sends it on.
    bool mailbox;
    public bool Mailbox => mailbox;
    public void FitMailbox() => mailbox = true;

    // Radio 0.174.0 (docs/development/radio-data-links.md, DL27): with a data relay fitted it holds a radio of another Def, the same but with a modem.
    public bool CarriesData => Radio is { Props.relayOnly: false };

    public void FitDataRelay()
    {
        Held.ClearAndDestroyContents();
        Held.TryAdd(ThingMaker.MakeThing(RelayDefOf.PhobosRadio_DataRelayUnit));
    }

    // Radio 0.250.0 (docs/development/relay-mast-sharing.md): a second relay radio beside the first, through a combiner (SecondRelayRadios). With a data relay
    // fitted, both radios carry data, as the second's price takes a modem too.
    bool secondRadio;
    public bool SecondRadio => secondRadio;
    public void FitSecondRadio() => secondRadio = true;
    /// <summary>How many relay radios it has.</summary>
    public int RadioCount => secondRadio ? 2 : 1;

    // Radio 0.490.0 (docs/development/rtg-carried.md, the owner's card rc-cavity-combiner of 15 Dec 2026, "Offer a cavity combiner too"): a tuned cavity
    // combiner in place of the plain one, losing less with no power (SecondRelayRadios).
    bool cavityCombiner;
    public bool CavityCombiner => cavityCombiner;
    public void FitCavityCombiner() => cavityCombiner = true;
    /// <summary>What its combiner costs each transmitter before any amplifier makes it up, in dB: the cavity's or the plain one's.</summary>
    public float CombinerRatedLossDb => cavityCombiner ? RadioRulesDef.Current.cavityCombinerLossDb : RadioRulesDef.Current.combinerLossDb;

    // Radio 0.488.0 (docs/development/rtg-carried.md, step 7 and RC9): packed generators left at it. A radar site runs on them; at a mast they run
    // the relay radios' amplifiers (MastAmplifierRule), so two radios through the combiner reach as far as one. The buttons are MastGenerators'.
    ThingOwner<Thing>? generators;
    protected ThingOwner<Thing> Generators => generators ??= new ThingOwner<Thing>(this, oneStackOnly: false);
    public IReadOnlyList<Thing> PackedGenerators => Generators.InnerListForReading;
    /// <summary>How many generators it has room for: two at a mast [authored], a radar site's own number there.</summary>
    public virtual int MostGenerators => 2;
    public int GeneratorRoom => MostGenerators - Generators.Count;
    /// <summary>Where its generators are saved: a radar site keeps the name it had before masts took them.</summary>
    protected virtual string GeneratorsSaveName => "PhobosRadio_RelayGenerators";

    /// <summary>Whether a packed thing a caravan carries is a generator it takes: one of our radioisotope generators that still gives power.</summary>
    public virtual bool TakesGenerator(Thing thing) => thing is MinifiedThing { InnerThing: ThingWithComps inner }
        && inner.GetComp<Phobos.Framework.Power.CompPhobosRadioisotope>() is { WattsNow: > 0f };

    public void AddGenerator(Thing packed)
    {
        Generators.TryAdd(packed, canMergeWithExistingStacks: false);
        GeneratorsChanged();
    }

    public Thing? TakeGenerator(Thing packed)
    {
        if (!Generators.Remove(packed)) return null;
        GeneratorsChanged();
        return packed;
    }

    /// <summary>Its generators came or went: the data ways through it are worked out again (calls read the mast afresh each time).</summary>
    protected virtual void GeneratorsChanged()
    {
        DataWays.Forget();
        // Radio 0.552.0: and what runs its dishes' troposcatter sets.
        Backbone.MarkDirty();
        // F13 (fault-read 16 Dec 2026): what runs its beacon and its listening post has changed too.
        MastFittings.Forget();
    }

    /// <summary>What its generators give now, in watts; a radar site says what it has in all.</summary>
    public virtual float GeneratorWatts => Generators.Sum(MastGenerators.WattsOf);

    /// <summary>What its generators leave for its dishes' troposcatter sets (Radio 0.552.0): what its fitted extras do not take. The relay radios' amplifiers
    /// come after the sets, as they only make up a loss.</summary>
    public virtual float ScatterSpareWatts => Generators.Count == 0 ? 0f : Mathf.Max(0f, GeneratorWatts - ExtrasWatts);

    /// <summary>What runs the relay radios' amplifiers, in watts: its generators, once its extras and its troposcatter sets are fed. A radar site's run the radar instead.</summary>
    public virtual float AmplifierWatts => Generators.Count == 0 ? 0f : Mathf.Max(0f, ScatterSpareWatts - Backbone.ScatterWattsAt(this));

    /// <summary>What the combiner costs each transmitter now, in dB: nothing with one radio, less with power for the amplifiers.</summary>
    public float CombinerLossDb => !secondRadio ? 0f
        : (float)MastAmplifierRule.LossLeftDb(Radio?.Props.transmitPowerWatts ?? 0f, CombinerRatedLossDb, RadioCount, AmplifierWatts);

    /// <summary>What the button to leave a generator here says it does.</summary>
    public virtual string GeneratorButtonDesc => "PhobosRadio_MastSetGeneratorDesc".Translate(LabelCap.Named("MAST"), AmplifierWattsNeeded.ToString("0").Named("NEED")).Resolve();

    /// <summary>A seen-in-play note once generators are left here.</summary>
    public virtual void NoteGeneratorsSet()
    {
        string kind = secondRadio ? "amplified" : "one radio";
        if (Seen.Wants("radio.mast-generator", null, kind))
            Seen.Note("radio.mast-generator", null, LabelCap + ", " + GeneratorWatts.ToString("0") + " W, " + CombinerLossDb.ToString("0.0") + " dB left", kind);
    }

    /// <summary>The power the amplifiers need to make up the whole loss with two radios, in watts.</summary>
    public float AmplifierWattsNeeded => (float)MastAmplifierRule.WattsNeeded(Radio?.Props.transmitPowerWatts ?? 0f, CombinerRatedLossDb, 2);
    /// <summary>The channels it relays on: the rules' for each radio.</summary>
    public int Channels => RadioRulesDef.Current.repeaterChannels * RadioCount;

    // Radio 0.488.0 (docs/development/rtg-carried.md, RC10): an automatic weather station, run by the mast's generators (MastGenerators).
    bool weatherStation;
    public bool WeatherStation => weatherStation;
    public void FitWeatherStation() => weatherStation = true;
    /// <summary>What its fitted extras draw from its generators, in watts.</summary>
    public float ExtrasWatts => (weatherStation ? RadioRulesDef.Current.mastWeatherStationWatts : 0f) + (beacon ? RadioRulesDef.Current.mastBeaconWatts : 0f)
        + ListeningWatts;
    /// <summary>Whether its generators run its weather station now.</summary>
    public bool WeatherStationRuns => weatherStation && Works && Generators.Count > 0 && GeneratorWatts >= RadioRulesDef.Current.mastWeatherStationWatts;

    // Radio 0.495.0 (docs/development/way-finding.md, WF9): a radio beacon, run by the mast's generators after the weather station (MastBeacons).
    bool beacon;
    public bool Beacon => beacon;
    public void FitBeacon() => beacon = true;
    /// <summary>Whether its generators run its beacon now: enough for every extra it has, so a weather station fitted too is fed first.</summary>
    public bool BeaconRuns => beacon && Works && Generators.Count > 0 && GeneratorWatts >= ExtrasWatts;

    // Radio 0.545.0 (docs/development/rtg-carried.md, RC17 and RC18): a listening post, with a tall antenna, a long HF wire or both, run by the mast's
    // generators after the weather station and before the beacon (MastListening).
    bool listeningTall, listeningWire;
    public bool HasAerial(ListeningAerial aerial) => aerial == ListeningAerial.Tall ? listeningTall : listeningWire;

    public void FitAerial(ListeningAerial aerial)
    {
        if (aerial == ListeningAerial.Tall) listeningTall = true;
        else listeningWire = true;
        material = null;
    }

    /// <summary>What its listening post draws, in watts: a receiver for each antenna.</summary>
    public float ListeningWatts => ((listeningTall ? 1 : 0) + (listeningWire ? 1 : 0)) * RadioRulesDef.Current.mastListeningWatts;
    /// <summary>What its generators must give for its listening post to run: the weather station's, which is fed first, and its own.</summary>
    public float WattsThroughListening => (weatherStation ? RadioRulesDef.Current.mastWeatherStationWatts : 0f) + ListeningWatts;
    /// <summary>Whether its generators run its listening post now.</summary>
    public bool ListeningRuns => (listeningTall || listeningWire) && Works && Generators.Count > 0 && GeneratorWatts >= WattsThroughListening;

    /// <summary>Its picture on the world map: the mast, with the antennas its listening post has.</summary>
    public override Texture2D ExpandingIcon => listeningTall || listeningWire ? MastListening.Picture(listeningTall, listeningWire) : base.ExpandingIcon;

    [Unsaved] Material? material;
    /// <summary>The same picture close up, where the game shows a place's own in place of its icon.</summary>
    public override Material Material => material ??= MaterialPool.MatFrom(ExpandingIcon, ShaderDatabase.WorldOverlayTransparentLit, Color.white,
        WorldMaterials.WorldObjectRenderQueue);

    /// <summary>How many things are fitted to it, each a little more to see to at a service (Radio 0.250.0).</summary>
    protected int Fittings => (CarriesData ? 1 : 0) + (mailbox ? 1 : 0) + (groundRadio ? 1 : 0) + (sky is { Count: > 0 } ? 1 : 0) + (secondRadio ? 1 : 0)
        + (dishes?.Count ?? 0) + (weatherStation ? 1 : 0) + (beacon ? 1 : 0) + (listeningTall ? 1 : 0) + (listeningWire ? 1 : 0);

    ThingOwner<Thing>? held;
    /// <summary>The packed microwave dishes fitted to it (Radio 0.151.0; docs/development/radio-data-links.md, DL23).</summary>
    ThingOwner<Thing>? dishes;

    // Radio 0.179.0 (docs/development/radio-data-links.md, DL24): the packed sky antenna of a far ground station, and whether its radio is fitted.
    ThingOwner<Thing>? sky;
    bool groundRadio;
    ThingOwner<Thing> SkyHeld => sky ??= new ThingOwner<Thing>(this, oneStackOnly: true);
    public bool GroundRadio => groundRadio;
    public void FitGroundRadio() => groundRadio = true;
    public Thing? PackedSky => SkyHeld.Count > 0 ? SkyHeld[0] : null;
    public void AddSky(Thing packed) => SkyHeld.TryAdd(packed, canMergeWithExistingStacks: false);

    public Thing? TakeSky()
    {
        Thing? packed = PackedSky;
        if (packed != null) SkyHeld.Remove(packed);
        return packed;
    }

    ThingOwner<Thing> DishesHeld => dishes ??= new ThingOwner<Thing>(this, oneStackOnly: false);

    public double DishMetres => Radio?.Props.antennaHeightMetres ?? 0f;
    public int DishRoom => RadioRulesDef.Current.backboneDishesPerMast - DishesHeld.Count;
    public IEnumerable<Thing> PackedDishes => DishesHeld;
    public BackboneState? DishFault => Works ? null : BackboneState.WornOut;
    public void AddDish(Thing packed) => DishesHeld.TryAdd(packed, canMergeWithExistingStacks: false);

    public Thing? TakeDish(Thing packed) => DishesHeld.Remove(packed) ? packed : null;
    public bool PowersScatter => ScatterSpareWatts > 0f;
    /// <summary>How sound the mast is, 1 new (Radio 0.37.0): it wears in the weather while the losses setting is on.</summary>
    float condition = 1f;
    /// <summary>How sound it is, for its own report (Radio 0.189.0).</summary>
    public float Condition => condition;
    /// <summary>Components a convoy spends to service it (authored).</summary>
    public const int ServiceComponents = 1;
    const int LookTicks = 2500;

    /// <summary>Whether it passes calls on: always, unless the losses setting is on and it is worn out.</summary>
    public virtual bool Works => !RelayMastLosses.On || RelayMastRule.Works(condition);

    // What a place of the mast's kind does its own way (Radio 0.200.0: the over-the-horizon radar's two sites).
    /// <summary>How many components a service takes: one, and one more for each two things fitted (Radio 0.250.0; the owner's "Sharing parts when needed").</summary>
    public virtual int ServiceNeeds => ServiceComponents + Fittings / System.Math.Max(1, RadioRulesDef.Current.serviceFittingsPerComponent);
    /// <summary>Whether somebody there keeps it mended, so that it does not wear.</summary>
    protected virtual bool Kept => false;
    /// <summary>Whether raiders would find anything there to take or knock down, with nobody in their way.</summary>
    protected virtual bool WorthRaiding => true;
    /// <summary>Why it cannot be taken down now, besides what any mast holds, or null.</summary>
    protected virtual string? HoldsBack => null;
    // Radio 0.469.1 (the owner's report of 14 Dec 2026: a letter from "Relay mast" with eight of them standing): its name says where it
    // stands, "relay mast 60 km north of Fenit", so a letter, a postmark or the map's words tell one from another. Worked out once a game day,
    // as towns come and go; the cost is a walk over the settlements then, and a tick comparison on every other read.
    [Unsaved] string? name;
    [Unsaved] int nameUntil;

    /// <summary>Its kind and where it stands.</summary>
    public override string Label
    {
        get
        {
            if (!Spawned || Find.TickManager is not { } ticks) return base.Label;
            if (name == null || ticks.TicksGame >= nameUntil)
            {
                name = "PhobosRadio_RelayNamed".Translate(base.Label.Named("KIND"), WorldDistance.Where(Tile).Named("WHERE")).Resolve();
                nameUntil = ticks.TicksGame + GenDate.TicksPerDay;
            }
            return name;
        }
    }

    /// <summary>Its first line in the inspect pane.</summary>
    protected virtual string WhatItIs => "PhobosRadio_RelayInspect".Translate((Radio?.Props.antennaHeightMetres ?? 0f).ToString("0").Named("METRES")).Resolve();

    /// <summary>
    /// Once a game hour, with the losses setting on (Radio 0.37.0; the owner's cards of 27 Nov 2026, "Raids and wear", off by default): it
    /// wears a little, and raiders from a hostile settlement in reach may knock it down (<see cref="RelayMastRule"/>). Cost: a modulo each
    /// tick; once an hour, a walk over the world's settlements.
    /// </summary>
    protected override void Tick()
    {
        base.Tick();
        if (!RelayMastLosses.On || Destroyed || (Find.TickManager.TicksGame + ID) % LookTicks != 0) return;
        bool worked = RelayMastRule.Works(condition);
        if (!Kept) condition = (float)RelayMastRule.Worn(condition, LookTicks / (double)GenDate.TicksPerDay);
        if (worked && !RelayMastRule.Works(condition))
        {
            Messages.Message("PhobosRadio_RelayWornOut".Translate(LabelCap.Named("MAST")), this, MessageTypeDefOf.NegativeEvent);
            if (Seen.Wants("radio.relay-mast-lost", null, "worn")) Seen.Note("radio.relay-mast-lost", null, LabelCap, "worn");
        }
        if (!WorthRaiding) return;
        double nearest = double.MaxValue;
        Faction? raiders = null;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction == null || !town.Faction.HostileTo(Faction.OfPlayer)) continue;
            double tiles = WorldPlaces.TilesApart(Tile, town.Tile);
            if (tiles >= nearest) continue;
            nearest = tiles;
            raiders = town.Faction;
        }
        if (raiders == null || !Rand.MTBEventOccurs((float)RelayMastRule.RaidMeanDays(nearest), GenDate.TicksPerDay, LookTicks)) return;
        Raided(raiders);
    }

    /// <summary>Raiders found it.</summary>
    internal void Raided(Faction raiders)
    {
        TaggedString text = RaidedText(raiders);
        if (DishesHeld.Count > 0) text += "\n\n" + "PhobosRadioMw_RaidedDishes".Translate(DishesHeld.Count.Named("COUNT"));
        if (PackedSky is { } antenna) text += "\n\n" + "PhobosRadioGround_Raided".Translate(antenna.LabelNoCount.Named("ANTENNA"));
        if (Generators.Count > 0) text += "\n\n" + "PhobosRadarSite_RaidedGenerators".Translate(Generators.Count.Named("COUNT"));
        Find.LetterStack.ReceiveLetter(RaidedLabel, text, LetterDefOf.NegativeEvent, new GlobalTargetInfo(Tile));
        if (Seen.Wants("radio.relay-mast-lost", null, "raided")) Seen.Note("radio.relay-mast-lost", null, LabelCap, "raided");
        Wrecked();
    }

    protected virtual string RaidedLabel => "PhobosRadio_RelayRaidedLabel".Translate();
    protected virtual TaggedString RaidedText(Faction raiders) => "PhobosRadio_RelayRaided".Translate(LabelCap.Named("MAST"), raiders.Name.Named("FACTION"));

    /// <summary>What is left of it when raiders go: of a mast, nothing; they carry off its generators.</summary>
    protected virtual void Wrecked()
    {
        Generators.ClearAndDestroyContents();
        Destroy();
    }

    /// <summary>The dishes and the sky antenna on it are gone, and their links with them.</summary>
    protected void LoseWhatItHolds()
    {
        DishesHeld.ClearAndDestroyContents();
        SkyHeld.ClearAndDestroyContents();
        groundRadio = false;
        Backbone.MarkDirty();
        DataWays.Forget();
    }

    /// <summary>As sound as when it was new.</summary>
    protected void MakeSound() => condition = 1f;

    /// <summary>For testing.</summary>
    protected void DevWear(float to)
    {
        condition = to;
        if (!RelayMastLosses.On) Messages.Message("DEV: it wears only with the setting on, so this does nothing yet", this, MessageTypeDefOf.NeutralEvent, historical: false);
        OverHorizon.Changed();
    }

    /// <summary>Why this convoy cannot service the mast now, or null.</summary>
    public string? ServiceRefusal(Caravan caravan)
    {
        if (condition >= 0.999f) return "PhobosRadio_RelayServiceNotNeeded".Translate().Resolve();
        int have = Stacks.Count(CaravanInventoryUtility.AllInventoryItems(caravan).Where(t => t.def == ThingDefOf.ComponentIndustrial));
        return have < ServiceNeeds ? "PhobosRadio_RelayServiceShort".Translate(ServiceNeeds.Named("COUNT")).Resolve() : null;
    }

    /// <summary>A convoy on its tile services it: a component spent, the mast as new.</summary>
    public void Service(Caravan caravan)
    {
        if (ServiceRefusal(caravan) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Stacks.Spend(CaravanInventoryUtility.AllInventoryItems(caravan).Where(t => t.def == ThingDefOf.ComponentIndustrial), ServiceNeeds);
        MakeSound();
        OverHorizon.Changed();
        if (Seen.Wants("radio.relay-mast-lost", null, "serviced")) Seen.Note("radio.relay-mast-lost", null, LabelCap, "serviced");
        Messages.Message("PhobosRadio_RelayServiced".Translate(LabelCap.Named("MAST")), this, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        foreach (Gizmo gizmo in base.GetCaravanGizmos(caravan)) yield return gizmo;
        foreach (Gizmo gizmo in UI.BackboneButtons.ForCaravan(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in DataRelays.ForCaravan(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in SecondRelayRadios.ForCaravan(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in MastGenerators.ForMast(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in MastGenerators.WeatherButton(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in MastBeacons.Button(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in MastListening.Buttons(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in GroundStations.ForCaravan(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in Mailboxes.ForCaravan(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in RadioPulse.ForCaravan(caravan, this)) yield return gizmo;
        if (!RelayMastLosses.On || caravan.Faction != Faction.OfPlayer) yield break;
        var service = new Command_Action
        {
            defaultLabel = "PhobosRadio_RelayServiceGizmo".Translate(def.label.Named("KIND")),
            defaultDesc = "PhobosRadio_RelayServiceGizmoDesc".Translate(ServiceNeeds.Named("COUNT")),
            icon = KitIcons.Or(def.ExpandingIconTexture),
            action = () => Service(caravan),
        };
        if (ServiceRefusal(caravan) is { } refused) service.Disable(refused);
        yield return service;
    }

    ThingOwner<Thing> Held => held ??= new ThingOwner<Thing>(this, oneStackOnly: true);

    /// <summary>The mast's relay radio, or null.</summary>
    public CompRadio? Radio => Held.FirstOrDefault()?.TryGetComp<CompRadio>();

    /// <summary>The mast as a relay, while it stands and works, or null: what the relay search and the world map's pictures both read.</summary>
    public RelayNode? Node() => !Destroyed && Works && Radio is { } radio
        ? new RelayNode(RadioEndpoint.BuiltIn(radio.parent, IntVec3.Zero, radio, CombinerLossDb), Tile, LabelCap, this,
            Repeater: true, SiteMetres: RelayNode.SiteOf(Tile), Channels: secondRadio ? Channels : 0)
        : null;

    public static WorldObject_PhobosRelayMast Make(PlanetTile tile)
    {
        var mast = (WorldObject_PhobosRelayMast)WorldObjectMaker.MakeWorldObject(RelayDefOf.PhobosRadio_RelayMast);
        mast.Tile = tile;
        mast.Held.TryAdd(ThingMaker.MakeThing(RelayDefOf.PhobosRadio_RelayUnit));
        Find.WorldObjects.Add(mast);
        return mast;
    }

    /// <summary>Whether a relay mast stands on this tile already.</summary>
    public static bool At(PlanetTile tile) => Find.WorldObjects.ObjectsAt(tile).Any(o => o is WorldObject_PhobosRelayMast { Destroyed: false });

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        foreach (Gizmo gizmo in UI.BackboneButtons.ForPlace(this)) yield return gizmo;
        if (UI.MastFittingsMenu.Button(this) is { } fittings) yield return fittings;
        var takeDown = new Command_Action
        {
            defaultLabel = "PhobosRadio_RelayTakeDown".Translate(def.label.Named("KIND")),
            defaultDesc = "PhobosRadio_RelayTakeDownDesc".Translate(def.label.Named("KIND")),
            icon = KitIcons.Get("UI/Designators/Deconstruct"),
            action = () =>
            {
                Messages.Message("PhobosRadio_RelayTakenDown".Translate(LabelCap.Named("MAST")), MessageTypeDefOf.NeutralEvent, historical: false);
                Destroy();
            },
        };
        // Radio 0.151.0: never with dishes on it, which nobody there could bring home.
        if (DishesHeld.Count > 0) takeDown.Disable("PhobosRadioMw_MastHoldsDishes".Translate(DishesHeld.Count.Named("COUNT")));
        else if (PackedSky is { } antenna) takeDown.Disable("PhobosRadioGround_MastHolds".Translate(antenna.LabelNoCount.Named("ANTENNA")));
        else if (MailSteps.HeldAt(this) is > 0 and var mail) takeDown.Disable("PhobosRadioSteps_MastHoldsMail".Translate(mail.Named("COUNT")));
        else if (Generators.Count > 0) takeDown.Disable("PhobosRadarSite_HoldsGenerators".Translate(Generators.Count.Named("COUNT")));
        else if (HoldsBack is { } why) takeDown.Disable(why);
        yield return takeDown;
    }

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        string line = WhatItIs;
        line += "\n" + DataRelays.Line(this);
        if (SecondRelayRadios.Line(this) is { } second) line += "\n" + second;
        if (MastGenerators.Line(this) is { } amplifier) line += "\n" + amplifier;
        if (MastGenerators.ScatterLine(this) is { } scatter) line += "\n" + scatter;
        if (MastGenerators.WeatherLine(this) is { } weather) line += "\n" + weather;
        if (MastBeacons.Line(this) is { } beaconLine) line += "\n" + beaconLine;
        if (MastListening.Line(this) is { } listening) line += "\n" + listening;
        if (GroundStations.InspectLine(this) is { } ground) line += "\n" + ground;
        if (Mailboxes.Line(this) is { } post) line += "\n" + post;
        if (RadioPulse.RelayLine(this) is { } pulse) line += "\n" + pulse;
        if (RelayMastLosses.On)
            line += "\n" + (Works ? "PhobosRadio_RelayCondition" : "PhobosRadio_RelayConditionWornOut").Translate(condition.ToStringPercent().Named("CONDITION")).Resolve();
        if (RelayNodes.UseLine(this, Channels) is { } use) line += "\n" + use;
        if (UI.BackboneText.Lines(this) is { } beams) line += "\n" + beams;
        return text.NullOrEmpty() ? line : text + "\n" + line;
    }

    public ThingOwner GetDirectlyHeldThings() => Held;

    public virtual void GetChildHolders(List<IThingHolder> outChildren)
    {
        ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());
        ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, DishesHeld);
        ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, SkyHeld);
        ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, Generators);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref held, "PhobosRadio_RelayHeld", this);
        Scribe_Values.Look(ref condition, "PhobosRadio_RelayCondition", 1f);
        Scribe_Deep.Look(ref dishes, "PhobosRadio_RelayDishes", this);
        Scribe_Deep.Look(ref sky, "PhobosRadio_RelaySky", this);
        Scribe_Values.Look(ref groundRadio, "PhobosRadio_GroundRadio");
        Scribe_Values.Look(ref mailbox, "PhobosRadio_Mailbox");
        Scribe_Values.Look(ref secondRadio, "PhobosRadio_RelaySecondRadio");
        Scribe_Values.Look(ref cavityCombiner, "PhobosRadio_RelayCavityCombiner");
        Scribe_Deep.Look(ref generators, GeneratorsSaveName, this);
        Scribe_Values.Look(ref weatherStation, "PhobosRadio_RelayWeatherStation");
        Scribe_Values.Look(ref beacon, "PhobosRadio_RelayBeacon");
        Scribe_Values.Look(ref listeningTall, "PhobosRadio_RelayListeningTall");
        Scribe_Values.Look(ref listeningWire, "PhobosRadio_RelayListeningWire");
    }
}

[DefOf]
public static class RelayDefOf
{
    public static WorldObjectDef PhobosRadio_RelayMast = null!;
    public static ThingDef PhobosRadio_RelayUnit = null!;
    public static ThingDef PhobosRadio_DataRelayUnit = null!;
    /// <summary>A listening post's receiver on its tall antenna, and on its long wire (Radio 0.545.0; <see cref="MastListening"/>).</summary>
    public static ThingDef PhobosRadio_ListeningTallUnit = null!;
    /// <summary>What a direction-finding set or an aircraft's listening gear hears with (Radio 0.609.0): it never stands on a map either.</summary>
    public static ThingDef PhobosRadio_ListeningCarriedUnit = null!;
    public static ThingDef PhobosRadio_ListeningWireUnit = null!;
    /// <summary>The station's data modem, whose cost and research a data relay takes (<see cref="DataRelays"/>).</summary>
    public static Phobos.Framework.Upgrades.PhobosBuildingUpgradeDef PhobosRadio_UpgradeDataModem = null!;

    static RelayDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RelayDefOf));
}
