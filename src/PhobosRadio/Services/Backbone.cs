using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>How a microwave link stands, for the player's words: up, or the first thing that keeps it down.</summary>
public enum BackboneState
{
    /// <summary>Data crosses both ways.</summary>
    Up,
    /// <summary>Its dishes are still finding each other, or their radios are being changed to another band.</summary>
    Aiming,
    /// <summary>A dish was packed up or taken away.</summary>
    NoDish,
    Roofed,
    Broken,
    NoPower,
    /// <summary>Nobody keeps the relay post.</summary>
    Unmanned,
    /// <summary>The relay mast is worn out.</summary>
    WornOut,
    /// <summary>The planet's curve stands between.</summary>
    Horizon,
    /// <summary>High ground does.</summary>
    Ground,
    /// <summary>Rain does, for now.</summary>
    Rain,
    /// <summary>The signal is too weak for its distance.</summary>
    Weak,
}

/// <summary>
/// A place away from any map that holds packed dishes (Radio 0.151.0): a relay mast, or a relay post, whose dishes are among its own things.
/// </summary>
public interface IDishSite
{
    /// <summary>How high a dish on it stands over its tile's ground, in metres.</summary>
    double DishMetres { get; }
    /// <summary>How many more dishes it has room for.</summary>
    int DishRoom { get; }
    IEnumerable<Thing> PackedDishes { get; }
    void AddDish(Thing packed);
    /// <summary>Takes one of this kind off, or null when it holds none.</summary>
    Thing? TakeDish(ThingDef kind);
    /// <summary>What keeps all its dishes from working, or null.</summary>
    BackboneState? DishFault { get; }
}

/// <summary>One end of a microwave link: the place, and the dish there. A home's dish is a building; a mast's and a post's are told apart only by kind. Saved.</summary>
public sealed class BackboneEnd : IExposable
{
    public WorldObject? place;
    public Thing? building;
    public ThingDef? kind;

    public BackboneEnd() { }

    public BackboneEnd(WorldObject place, Thing? building, ThingDef kind)
    {
        this.place = place;
        this.building = building;
        this.kind = kind;
    }

    public string Label => place?.LabelCap ?? "PhobosRadioMw_SomePlace".Translate().Resolve();

    public void ExposeData()
    {
        Scribe_References.Look(ref place, "PhobosMwPlace");
        Scribe_References.Look(ref building, "PhobosMwBuilding");
        Scribe_Defs.Look(ref kind, "PhobosMwDish");
    }
}

/// <summary>
/// Two dishes aimed at each other, on one band. Which dishes, the band and when it is ready are saved; how it stands is worked out again
/// (<see cref="Backbone.Look"/>).
/// </summary>
public sealed class BackboneLink : IExposable
{
    public BackboneEnd a = new();
    public BackboneEnd b = new();
    public BandDef? band;
    /// <summary>When its dishes have found each other, or its band is changed.</summary>
    public int readyTick;

    // ---- Worked out, never saved ----
    public BackboneState State { get; internal set; } = BackboneState.Aiming;
    /// <summary>The end the state is about, when it is one end's fault.</summary>
    public BackboneEnd? Fault { get; internal set; }
    public (RelayNode A, RelayNode B)? Nodes { get; internal set; }
    public LinkEvaluation? Evaluation { get; internal set; }
    /// <summary>The rain that counts on it now, in mm an hour, and what it costs, in dB.</summary>
    public double RainMm { get; internal set; }
    public double RainDb { get; internal set; }
    /// <summary>Until when something is known to cross it: a call holding its places (<see cref="RadioRulesDef.relayLeaseTicks"/>), or data under way.</summary>
    public int CarriesUntil { get; internal set; } = -1;
    internal int Signature;

    public bool Up => State == BackboneState.Up;
    public bool Carrying => Up && Find.TickManager.TicksGame < CarriesUntil;

    /// <summary>Its speed from the first end to the second and back, in bits a second, as it stands; nothing while it is down.</summary>
    public (double There, double Back) Speed => Up && Evaluation is { } link && RadioData.Of(link) is { } data ? (data.Forward.Bps, data.Reverse.Bps) : (0, 0);

    /// <summary>The slower of its two ways: what a chain through it may count on.</summary>
    public double SlowerWay => Math.Min(Speed.There, Speed.Back);

    /// <summary>Its speeds in other rain than now, for the figure a player plans by; both 0 where it would drop.</summary>
    public (double There, double Back) SpeedIn(double mmPerHour, RadioRulesDef rules) => Evaluation is { } link && band != null
        ? Backbone.SpeedWith(link, RainDb - BackboneWeather.FadeDb(band, mmPerHour, link.DistanceMetres, rules))
        : (0, 0);

    public bool Has(WorldObject place) => a.place == place || b.place == place;
    public BackboneEnd Other(WorldObject place) => a.place == place ? b : a;
    public BackboneEnd At(WorldObject place) => a.place == place ? a : b;

    public void ExposeData()
    {
        Scribe_Deep.Look(ref a, "PhobosMwA");
        Scribe_Deep.Look(ref b, "PhobosMwB");
        Scribe_Defs.Look(ref band, "PhobosMwBand");
        Scribe_Values.Look(ref readyTick, "PhobosMwReady");
        a ??= new BackboneEnd();
        b ??= new BackboneEnd();
    }
}

/// <summary>One dish at a place, and the link it is aimed along, if any.</summary>
public sealed record BackboneDish(WorldObject Place, Thing? Building, ThingDef Kind, BackboneLink? Link)
{
    public CompProperties_MicrowaveDish Figures => Kind.GetCompProperties<CompProperties_MicrowaveDish>()!;
}

/// <summary>What aiming two dishes at each other on a band would give: the link dry and in heavy rain, or why it would not work.</summary>
public sealed record BackbonePrediction(BandDef Band, BackboneState State, double DryBps, double HeavyRainBps);

/// <summary>
/// The colony's microwave links (Radio 0.151.0; docs/development/radio-data-links.md, slice 4, DL22 to DL28; the owner's cards of 3 Dec 2026, "Microwave
/// outposts", "Every kind of site", "Three bands, real rain"). A dish at home, on a relay mast or at a relay post is aimed at one other dish; what crosses is
/// decided by the one link budget, with the dishes' gain, the horizon, the ground and the rain. Places joined by links are as good as next to each
/// other to a call: any number of microwave hops up to the rules' is one hop of its own (<see cref="RelayNodes"/>).
/// <para>Cost: nothing with no link. With some, every <see cref="LookTicks"/>: both ends of each looked at and its rain read; a link is weighed again only
/// when something about it changed. The best ways between places are worked out once a change, when first asked.</para>
/// </summary>
public static class Backbone
{
    public const int LookTicks = 250;
    /// <summary>The rain a player plans by, in mm an hour: the rule's downpour.</summary>
    public const double HeavyRain = BackboneRule.Downpour;

    static List<BackboneLink> links = new();
    static bool dirty = true;
    static List<BandDef>? bands;
    static List<ThingDef>? kinds;
    static readonly Dictionary<BandDef, CompRadio> units = new();

    // The places that links join, by number, and the best ways from each, kept until something changes.
    static readonly List<WorldObject> places = new();
    static readonly Dictionary<WorldObject, int> placeNumbers = new();
    static readonly Dictionary<(int, int), BackboneLink> byPair = new();
    static readonly Dictionary<int, BackboneWay?[]> clearest = new(), fastest = new();
    static int waysVersion = -1;

    public static IReadOnlyList<BackboneLink> All => links;

    /// <summary>Changes whenever a link comes, goes, or is better or worse than it was.</summary>
    public static int Version { get; private set; }

    /// <summary>The microwave bands, lowest first, and the kinds of dish there are; with none of either, nothing here is offered.</summary>
    public static List<BandDef> Bands => bands ??= DefDatabase<BandDef>.AllDefsListForReading.Where(band => band.Microwave).OrderBy(band => band.centreMHz).ToList();
    public static List<ThingDef> Kinds => kinds ??= DefDatabase<ThingDef>.AllDefsListForReading.Where(def => def.HasComp<CompMicrowaveDish>()).ToList();
    public static bool Available => Kinds.Count > 0 && Bands.Count > 0;

    public static void Clear()
    {
        links = new List<BackboneLink>();
        Changed();
    }

    /// <summary>Something a link rests on changed (power, a roof, a dish built or gone): it is looked at on the next tick.</summary>
    public static void MarkDirty() => dirty = true;

    static void Changed()
    {
        dirty = true;
        Version++;
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref links, "PhobosMicrowaveLinks", LookMode.Deep);
        links ??= new List<BackboneLink>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            links.RemoveAll(link => link?.band == null || link.a.kind == null || link.b.kind == null);
            Changed();
        }
    }

    internal static void Tick()
    {
        if (links.Count == 0 || !dirty && Find.TickManager.TicksGame % LookTicks != 0) return;
        Look();
    }

    // ---- Places and dishes ----

    /// <summary>Every place that could hold a dish of the colony's: its homes, its relay masts and its relay posts.</summary>
    public static IEnumerable<WorldObject> Places()
    {
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && map.Parent != null) yield return map.Parent;
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
            if (place is IDishSite && place.Faction is null or { IsPlayer: true } && !place.Destroyed) yield return place;
    }

    /// <summary>The dishes at a place, each with the link it is aimed along.</summary>
    public static List<BackboneDish> Dishes(WorldObject place)
    {
        var found = new List<BackboneDish>();
        if (place is IDishSite site)
        {
            var aimed = links.Where(link => link.Has(place)).ToList();
            foreach (Thing packed in site.PackedDishes)
            {
                if (KindOf(packed) is not { } kind) continue;
                BackboneLink? link = aimed.FirstOrDefault(l => l.At(place).kind == kind);
                if (link != null) aimed.Remove(link);
                found.Add(new BackboneDish(place, null, kind, link));
            }
            return found;
        }
        if (place is MapParent { HasMap: true } home)
            foreach (ThingDef kind in Kinds)
                foreach (Thing dish in home.Map.listerThings.ThingsOfDef(kind))
                    if (dish.Faction is { IsPlayer: true }) found.Add(new BackboneDish(place, dish, kind, LinkOf(dish)));
        return found;
    }

    /// <summary>The link a dish on a map is aimed along, or null.</summary>
    public static BackboneLink? LinkOf(Thing dish)
    {
        foreach (BackboneLink link in links)
            if (link.a.building == dish || link.b.building == dish) return link;
        return null;
    }

    /// <summary>The kind of dish a packed thing is, or null for anything else.</summary>
    public static ThingDef? KindOf(Thing thing) =>
        Phobos.Framework.Items.PackedThings.CountsAs(thing) is { } kind && kind.HasComp<CompMicrowaveDish>() ? kind : null;

    /// <summary>The world object a relay node stands at, when a dish there would serve it: a home's station, a mast, a post. A vehicle's radio is not wired
    /// to a dish, parked beside one or not [simplification: a home's own wiring between its stations and its dishes is taken as there].</summary>
    public static WorldObject? PlaceOf(RelayNode node) => node.Moving || node.Airborne ? null : node.Owner switch
    {
        IDishSite => (WorldObject)node.Owner,
        Map map => map.Parent,
        Pawn => null,
        Thing { Spawned: true } station => station.Map.Parent,
        _ => null,
    };

    // ---- How links stand ----

    /// <summary>A dish as an end of the link budget, on a band.</summary>
    static RelayNode NodeOf(WorldObject place, Thing? building, ThingDef kind, BandDef band)
    {
        CompProperties_MicrowaveDish dish = kind.GetCompProperties<CompProperties_MicrowaveDish>()!;
        CompRadio unit = UnitOf(band);
        double metres = place is IDishSite site ? site.DishMetres : dish.heightMetres;
        var end = new RadioEndpoint(unit.parent, IntVec3.Zero, unit, unit.Props.bands, (float)metres, (float)BackboneRule.DishGainDbi(dish.diameterMetres, band.centreMHz),
            Array.Empty<FeedSegment>().ToList(), kind.LabelCap);
        return new RelayNode(end, place.Tile, place.LabelCap, place, Repeater: true, SiteMetres: RelayNode.SiteOf(place.Tile));
    }

    /// <summary>The radio behind every dish on a band: one of each kind, made once and never on a map.</summary>
    static CompRadio UnitOf(BandDef band)
    {
        if (!units.TryGetValue(band, out CompRadio? unit)) units[band] = unit = ThingMaker.MakeThing(band.microwaveRadio!).TryGetComp<CompRadio>()!;
        return unit;
    }

    /// <summary>What keeps one end from working, whatever the path, or null.</summary>
    static BackboneState? FaultOf(BackboneEnd end)
    {
        if (end.building != null)
            return end.building.Spawned ? end.building.TryGetComp<CompMicrowaveDish>()?.Fault : BackboneState.NoDish;
        if (end.place is not IDishSite site) return BackboneState.NoDish;
        int held = site.PackedDishes.Count(packed => KindOf(packed) == end.kind), before = 0;
        foreach (BackboneLink link in links)
        {
            if (link.a == end || link.b == end) break;
            if (link.a.place == end.place && link.a.kind == end.kind || link.b.place == end.place && link.b.kind == end.kind) before++;
        }
        return before >= held ? BackboneState.NoDish : site.DishFault;
    }

    /// <summary>Whether an end is gone for good: its place off the world map, or its dish destroyed.</summary>
    static bool Gone(BackboneEnd end) => end.building != null ? end.building.Destroyed : end.place == null || end.place.Destroyed;

    /// <summary>Every link looked at: those gone let go of, and how the rest stand.</summary>
    internal static void Look()
    {
        dirty = false;
        RadioRulesDef rules = RadioRulesDef.Current;
        for (int i = links.Count - 1; i >= 0; i--)
        {
            BackboneLink link = links[i];
            bool goneA = Gone(link.a);
            if (!goneA && !Gone(link.b))
            {
                LookAt(link, rules);
                continue;
            }
            links.RemoveAt(i);
            Version++;
            BackboneEnd left = goneA ? link.b : link.a, lost = goneA ? link.a : link.b;
            Messages.Message("PhobosRadioMw_LinkLost".Translate(left.Label.Named("PLACE"), lost.Label.Named("OTHER")), left.place, MessageTypeDefOf.NegativeEvent, historical: false);
        }
    }

    static void LookAt(BackboneLink link, RadioRulesDef rules)
    {
        // A gravship takes its dishes along, so a home's place is wherever its dish stands.
        if (link.a.building is { Spawned: true } dishA && dishA.Map.Parent is { } homeA) link.a.place = homeA;
        if (link.b.building is { Spawned: true } dishB && dishB.Map.Parent is { } homeB) link.b.place = homeB;
        BackboneState was = link.State;
        BackboneState? faultA = FaultOf(link.a), faultB = FaultOf(link.b);
        link.Fault = faultA != null ? link.a : faultB != null ? link.b : null;
        if ((faultA ?? faultB) is { } fault || link.a.place == null || link.b.place == null)
        {
            link.State = faultA ?? faultB ?? BackboneState.NoDish;
            if (was != link.State) Version++;
            return;
        }
        bool weighed = Weigh(link, rules);
        link.State = Find.TickManager.TicksGame < link.readyTick ? BackboneState.Aiming : StateOf(link, rules);
        if (weighed || was != link.State) Version++;
        if (link.Up && was != BackboneState.Up) NoteUp(link);
        if (was == BackboneState.Up && link.State == BackboneState.Rain && Seen.Wants("radio.backbone-rain", null, "cut"))
            Seen.Note("radio.backbone-rain", null, Names(link) + ", " + link.band!.label, "cut", new[] { new KeyValuePair<string, double>("rainMm", link.RainMm) });
    }

    /// <summary>Works the link out again if its ends, its band or its rain changed; whether it did.</summary>
    static bool Weigh(BackboneLink link, RadioRulesDef rules)
    {
        PlanetTile tileA = link.a.place!.Tile, tileB = link.b.place!.Tile;
        double rain = BackboneWeather.RainOn(tileA, tileB, rules);
        int signature = Gen.HashCombineInt(tileA.GetHashCode(), tileB.GetHashCode());
        signature = Gen.HashCombineInt(signature, link.band!.shortHash);
        signature = Gen.HashCombineInt(signature, Gen.HashCombineInt(link.a.kind!.shortHash, link.b.kind!.shortHash));
        signature = Gen.HashCombineInt(signature, (int)Math.Round(rain * 2.0));
        signature = Gen.HashCombineInt(signature, (int)RadioMod.Settings.dataSpeed);
        if (signature == link.Signature && link.Evaluation != null) return false;
        link.Signature = signature;
        RelayNode a = NodeOf(link.a.place, link.a.building, link.a.kind, link.band), b = NodeOf(link.b.place, link.b.building, link.b.kind, link.band);
        link.Nodes = (a, b);
        link.Evaluation = WorldPlaces.SameLayer(tileA, tileB) ? LinkBudgetService.EvaluateWorld(a, b, rules) : null;
        link.RainMm = rain;
        link.RainDb = link.Evaluation is { } link2 ? BackboneWeather.FadeDb(link.band, rain, link2.DistanceMetres, rules) : 0.0;
        return true;
    }

    static BackboneState StateOf(BackboneLink link, RadioRulesDef rules) =>
        link.Evaluation is { } weighed && link.Nodes is { } ends ? StateOf(weighed, ends.A, ends.B, link.RainDb, rules) : BackboneState.Horizon;

    /// <summary>Whether data crosses a link both ways, or what first keeps it from doing so: the horizon, the rain, the ground, or the distance alone.</summary>
    static BackboneState StateOf(LinkEvaluation link, RelayNode a, RelayNode b, double rainDb, RadioRulesDef rules)
    {
        DataLink data = RadioData.Of(link);
        if (data.Forward.Bps > 0 && data.Reverse.Bps > 0) return BackboneState.Up;
        double heightA = a.End.AntennaHeightMetres + a.SiteMetres, heightB = b.End.AntennaHeightMetres + b.SiteMetres;
        if (link.DistanceMetres > Propagation.RadioHorizonMetres(heightA, heightB)) return BackboneState.Horizon;
        if (Crosses(link, rainDb)) return BackboneState.Rain;
        double ground = WorldTerrain.Between(a.Tile, b.Tile, heightA, heightB, link.DistanceMetres, rules).LossDb(link.Band);
        return Crosses(link, rainDb + ground) ? BackboneState.Ground : BackboneState.Weak;
    }

    static bool Crosses(LinkEvaluation link, double moreDb) => SpeedWith(link, moreDb) is { There: > 0, Back: > 0 };

    /// <summary>A link's speeds with so many dB more signal than it has (less, below 0): other rain, or no ground in the way. Nothing is walked again.</summary>
    public static (double There, double Back) SpeedWith(LinkEvaluation link, double moreDb)
    {
        ModemFigures modem = link.Mode.modem!.Figures(link.Mode);
        double there = link.Budget.Forward.SnrDb + moreDb, back = link.Budget.Reverse.SnrDb + moreDb;
        DataSpeedChoice choice = RadioMod.Settings.dataSpeed;
        return (DataSpeed.AcknowledgedBps(modem, there, back, choice), DataSpeed.AcknowledgedBps(modem, back, there, choice));
    }

    // ---- The best ways between places ----

    static void ReadWays()
    {
        if (waysVersion == Version) return;
        waysVersion = Version;
        places.Clear();
        placeNumbers.Clear();
        byPair.Clear();
        clearest.Clear();
        fastest.Clear();
        foreach (BackboneLink link in links)
            if (link.Up) byPair[(Number(link.a.place!), Number(link.b.place!))] = link;
    }

    static int Number(WorldObject place)
    {
        if (placeNumbers.TryGetValue(place, out int number)) return number;
        places.Add(place);
        return placeNumbers[place] = places.Count - 1;
    }

    static BackboneWay?[] WaysFrom(int place, Dictionary<int, BackboneWay?[]> kept, Func<BackboneLink, double> worth)
    {
        if (kept.TryGetValue(place, out BackboneWay?[]? ways)) return ways;
        List<BackboneHop> hops = byPair.Select(pair => new BackboneHop(pair.Key.Item1, pair.Key.Item2, worth(pair.Value))).ToList();
        return kept[place] = BackboneRule.From(places.Count, hops, place, RadioRulesDef.Current.backboneMaxHops);
    }

    static BackboneWay? Between(WorldObject? a, WorldObject? b, Dictionary<int, BackboneWay?[]> kept, Func<BackboneLink, double> worth)
    {
        if (links.Count == 0 || a == null || b == null || a == b) return null;
        ReadWays();
        return placeNumbers.TryGetValue(a, out int from) && placeNumbers.TryGetValue(b, out int to) ? WaysFrom(from, kept, worth)[to] : null;
    }

    /// <summary>The clearest way by microwave between the places two relay nodes stand at, or null: its worth is its weakest link's spare, in dB.</summary>
    public static BackboneWay? Between(RelayNode a, RelayNode b) =>
        links.Count == 0 ? null : Between(PlaceOf(a), PlaceOf(b), clearest, link => link.Evaluation?.MarginDb ?? 0);

    /// <summary>The fastest way for data between two places, or null: its worth is its slowest link's slower way, in bits a second.</summary>
    public static BackboneWay? Fastest(WorldObject a, WorldObject b) => Between(a, b, fastest, link => link.SlowerWay);

    /// <summary>The same between the places two relay nodes stand at (Radio 0.174.0), for data.</summary>
    public static BackboneWay? Fastest(RelayNode a, RelayNode b) => links.Count == 0 ? null : Between(PlaceOf(a), PlaceOf(b), fastest, link => link.SlowerWay);

    /// <summary>The links a way crosses, in order, and whether each is crossed from its first end to its second.</summary>
    public static IEnumerable<(BackboneLink Link, bool Forward)> Links(BackboneWay way)
    {
        for (int i = 0; i + 1 < way.Path.Count; i++)
        {
            if (byPair.TryGetValue((way.Path[i], way.Path[i + 1]), out BackboneLink? link)) yield return (link, true);
            else if (byPair.TryGetValue((way.Path[i + 1], way.Path[i]), out link)) yield return (link, false);
        }
    }

    /// <summary>Every place microwave joins to this one, the nearest by hops first.</summary>
    public static List<(WorldObject Place, BackboneWay Way)> Joined(WorldObject place)
    {
        var joined = new List<(WorldObject, BackboneWay)>();
        if (links.Count == 0) return joined;
        ReadWays();
        if (!placeNumbers.TryGetValue(place, out int from)) return joined;
        BackboneWay?[] ways = WaysFrom(from, fastest, link => link.SlowerWay);
        for (int i = 0; i < ways.Length; i++)
            if (ways[i] is { } way) joined.Add((places[i], way));
        joined.Sort((x, y) => x.Item2.Hops.CompareTo(y.Item2.Hops));
        return joined;
    }

    /// <summary>A call crosses between these two nodes until then, so its links are drawn carrying it; nothing where it goes by radio.</summary>
    internal static void Carry(RelayNode a, RelayNode b, int until)
    {
        if (Between(a, b) is not { } way) return;
        Carry(way, until);
        if (Seen.Wants("radio.backbone-call", null))
            Seen.Note("radio.backbone-call", null, a.Label + " to " + b.Label, null, new[] { new KeyValuePair<string, double>("links", way.Hops) });
    }

    /// <summary>Something crosses a way until then, so its links are drawn carrying it.</summary>
    internal static void Carry(BackboneWay way, int until)
    {
        foreach ((BackboneLink link, _) in Links(way)) link.CarriesUntil = Math.Max(link.CarriesUntil, until);
    }

    // ---- What the player does ----

    /// <summary>What a free dish here aimed at a free dish there would give on a band. Worked out when asked, for a menu.</summary>
    public static BackbonePrediction Predict(BackboneDish from, BackboneDish to, BandDef band)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        RelayNode a = NodeOf(from.Place, from.Building, from.Kind, band), b = NodeOf(to.Place, to.Building, to.Kind, band);
        if (LinkBudgetService.EvaluateWorld(a, b, rules) is not { } link) return new BackbonePrediction(band, BackboneState.Horizon, 0, 0);
        double rainDb = BackboneWeather.FadeDb(band, from.Place.Tile, to.Place.Tile, link.DistanceMetres, rules);
        (double dryThere, double dryBack) = SpeedWith(link, rainDb);
        (double wetThere, double wetBack) = SpeedWith(link, rainDb - BackboneWeather.FadeDb(band, HeavyRain, link.DistanceMetres, rules));
        if (!RadioMod.Settings.rainFadesMicrowave) (wetThere, wetBack) = (dryThere, dryBack);
        BackboneState state = dryThere > 0 && dryBack > 0 ? BackboneState.Up : StateOf(link, a, b, rainDb, rules);
        return new BackbonePrediction(band, state, Math.Min(dryThere, dryBack), Math.Min(wetThere, wetBack));
    }

    /// <summary>The band a new link starts on: the fastest that heavy rain does not cut, else the fastest there is. Null when none works; then the second is why.</summary>
    public static (BackbonePrediction? Best, BackboneState Why) BestBand(BackboneDish from, BackboneDish to)
    {
        BackbonePrediction? best = null;
        BackboneState why = BackboneState.Weak;
        foreach (BandDef band in Bands)
        {
            BackbonePrediction one = Predict(from, to, band);
            if (one.State != BackboneState.Up) why = one.State;
            else if (best == null || (one.HeavyRainBps, one.DryBps).CompareTo((best.HeavyRainBps, best.DryBps)) > 0) best = one;
        }
        return (best, why);
    }

    /// <summary>The places this dish could be aimed at, each with its best free dish, nearest first: those with one, on this one's layer, not linked to it already.</summary>
    public static List<BackboneDish> Targets(BackboneDish from)
    {
        var targets = new List<BackboneDish>();
        foreach (WorldObject place in Places())
        {
            if (place == from.Place || !WorldPlaces.SameLayer(place.Tile, from.Place.Tile) || links.Any(link => link.Has(place) && link.Has(from.Place))) continue;
            BackboneDish? free = Dishes(place).Where(dish => dish.Link == null).OrderByDescending(dish => dish.Figures.diameterMetres).FirstOrDefault();
            if (free != null) targets.Add(free);
        }
        return targets.OrderBy(dish => WorldPlaces.TilesApart(from.Place.Tile, dish.Place.Tile)).ToList();
    }

    /// <summary>Aims two free dishes at each other.</summary>
    public static void Aim(BackboneDish from, BackboneDish to, BandDef band)
    {
        links.Add(new BackboneLink
        {
            a = new BackboneEnd(from.Place, from.Building, from.Kind), b = new BackboneEnd(to.Place, to.Building, to.Kind), band = band,
            readyTick = Find.TickManager.TicksGame + (int)(RadioRulesDef.Current.backboneAimHours * GenDate.TicksPerHour),
        });
        Changed();
        Look();
    }

    /// <summary>Changes a link to another band: its dishes' radios are swapped, and nothing crosses until that is done.</summary>
    public static void ChangeBand(BackboneLink link, BandDef band)
    {
        if (link.band == band) return;
        link.band = band;
        link.readyTick = Find.TickManager.TicksGame + (int)(RadioRulesDef.Current.backboneRefitHours * GenDate.TicksPerHour);
        Changed();
        Look();
    }

    /// <summary>Lets a link go: both its dishes are free.</summary>
    public static void Release(BackboneLink link)
    {
        if (links.Remove(link)) Changed();
    }

    /// <summary>A caravan's packed dishes, by kind.</summary>
    public static List<Thing> Carried(Caravan caravan) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => KindOf(thing) != null).ToList();

    /// <summary>Why a caravan cannot fit a dish at a place now, or null.</summary>
    public static string? FitRefusal(Caravan caravan, IDishSite site) =>
        Carried(caravan).Count == 0 ? "PhobosRadioMw_FitNone".Translate().Resolve()
        : site.DishRoom <= 0 ? "PhobosRadioMw_FitFull".Translate(RadioRulesDef.Current.backboneDishesPerMast.Named("COUNT")).Resolve()
        : null;

    /// <summary>A caravan fits one of its packed dishes at the place it stands on.</summary>
    public static void Fit(Caravan caravan, IDishSite site, Thing packed)
    {
        if (FitRefusal(caravan, site) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        ThingDef kind = KindOf(packed)!;
        Thing one = packed.SplitOff(1);
        one.holdingOwner?.Remove(one);
        site.AddDish(one);
        MarkDirty();
        var place = (WorldObject)site;
        Messages.Message("PhobosRadioMw_Fitted".Translate(kind.LabelCap.Named("DISH"), place.LabelCap.Named("PLACE")), place, MessageTypeDefOf.TaskCompletion, historical: false);
        string at = place is WorldObject_PhobosRelayMast ? "mast" : "post";
        if (Seen.Wants("radio.backbone-fitted", null, at)) Seen.Note("radio.backbone-fitted", null, kind.label + " at " + place.Label, at);
    }

    /// <summary>A caravan takes a dish down again; a link it is aimed along is let go of first.</summary>
    public static void TakeDown(Caravan caravan, IDishSite site, BackboneDish dish)
    {
        if (dish.Link != null) Release(dish.Link);
        if (site.TakeDish(dish.Kind) is not { } packed) return;
        CaravanInventoryUtility.GiveThing(caravan, packed);
        MarkDirty();
        Messages.Message("PhobosRadioMw_TakenDown".Translate(dish.Kind.LabelCap.Named("DISH"), dish.Place.LabelCap.Named("PLACE")), caravan, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    static string Names(BackboneLink link) => link.a.Label + " to " + link.b.Label;

    static void NoteUp(BackboneLink link)
    {
        if (link.Evaluation is not { } weighed || !Seen.Wants("radio.backbone-link", null, link.band!.defName)) return;
        Seen.Note("radio.backbone-link", null, Names(link) + ", " + link.band.label, link.band.defName, new[]
        {
            new KeyValuePair<string, double>("megabitsPerSecond", link.SlowerWay / 1e6),
            new KeyValuePair<string, double>("kilometres", weighed.DistanceMetres / 1000.0),
        });
    }
}

/// <summary>The colony's microwave links in the save, and their look.</summary>
public sealed class GameComponent_PhobosBackbone : GameComponent
{
    public GameComponent_PhobosBackbone(Game game) => Backbone.Clear();

    public override void GameComponentTick() => Backbone.Tick();

    public override void ExposeData() => Backbone.ExposeData();
}
