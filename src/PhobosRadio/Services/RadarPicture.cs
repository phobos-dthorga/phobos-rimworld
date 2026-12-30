using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Phobos.Framework.Work;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>What a radar contact is (Radio 0.74.0).</summary>
public enum RadarContactKind
{
    Aircraft,
    Raid,
    Missile,
    Shell,
    Falling,
    /// <summary>A convoy or caravan moving over the ground (Radio 0.246.0): seen by a carried ground surveillance radar.</summary>
    Ground,
    /// <summary>A vessel at sea (Radio, slice 22): seen by a boat's marine radar.</summary>
    Vessel,
}

/// <summary>
/// Friend or foe (Radio 0.74.0, row RD9; the owner's card of 28 Nov 2026, "unknown, then identified"): unknown until a transponder answers
/// or the watch identifies it; then friend, neutral or hostile.
/// </summary>
public enum RadarIdentity
{
    Unknown,
    Friend,
    Neutral,
    Hostile,
}

/// <summary>
/// Something in the sky between world tiles, as a source reports it: where, how high, how big to a radar, whose. <c>Inbound</c> marks a
/// missile or shell heading for one of the player's places: the first radar to see it sends a letter.
/// </summary>
public readonly record struct RadarTarget(object Key, PlanetTile Tile, double HeightMetres, double SquareMetres, Faction? Faction, string Label,
    RadarContactKind Kind, bool Transponder, bool Inbound = false)
{
    /// <summary>It answers everybody who asks (Radio 0.213.0), as civil aircraft do: known at first sight, whosever it is. An ordinary transponder answers friends only.</summary>
    public bool Civil { get; init; }
    /// <summary>Part of the sky's ordinary life: it never rings the watch's bell nor calls anybody to the scope.</summary>
    public bool Ordinary { get; init; }
    /// <summary>What it is called until it is identified; null for a source that has only the one name.</summary>
    public string? Unknown { get; init; }
    /// <summary>Where it is exactly, on the globe; null where only its tile is known.</summary>
    public Vector3? At { get; init; }
    /// <summary>What it says of itself (Radio 0.460.0, LR53: a ship's AIS, her name, port and where she is bound), or null.</summary>
    public string? Says { get; init; }
}

/// <summary>
/// A jammer on a map as a radar meets it (Radio 0.79.0, RD5): where it is, its radius in cells (the distance at which the reference radar
/// just sees through it, its authored strength) and whose it is. The vehicles tie-in feeds D'thorga Framework's jam fields in.
/// </summary>

/// <summary>
/// A chaff cloud on a colony's scope over its own map (ACM6 in docs/development/aircraft-countermeasures.md): bearing and range from the map's
/// centre, how wide it is and how dense, from 0 to 1. Drawn as a cluttered patch, which is what chaff is for.
/// </summary>
public readonly record struct RadarClutter(float BearingDegrees, double RangeMetres, double WidthMetres, float Density);

/// <summary>Another mod's radar on a colony's map, listed on its console beside ours (Radio 0.74.0): what it is, whether it works, a note.</summary>
public readonly record struct OtherRadar(Thing Thing, bool Working, string Note);

/// <summary>Another mod's radars on a map (Radio 0.74.0): Dubs Rimatomics' dish, Fortified Features Framework's radars.</summary>
public interface IOtherRadarSource
{
    void Collect(Map map, List<OtherRadar> into);
}

/// <summary>Something in the sky over a map, as a source reports it.</summary>
public readonly record struct MapRadarTarget(Thing Thing, double HeightMetres, double SquareMetres, Faction? Faction, RadarContactKind Kind,
    bool Transponder);

/// <summary>Things in flight between world tiles (Radio 0.74.0): aircraft from the vehicles tie-in; missiles and shells from their mods'.</summary>
public interface IRadarTargetSource
{
    void Collect(List<RadarTarget> into);
}

/// <summary>Things in the air over one map (Radio 0.74.0): aircraft from the vehicles tie-in.</summary>
public interface IMapRadarTargetSource
{
    void Collect(Map map, List<MapRadarTarget> into);
}

/// <summary>What found a contact (Radio 0.568.0; JS12 in docs/development/vehicle-f35b-signature-sensors.md): one picture, whatever sees it.</summary>
public enum ContactSense
{
    Radar,
    /// <summary>A heat sensor, which sends nothing: by its engines or its motor.</summary>
    Heat,
    /// <summary>Another aircraft or vehicle sees it and says so by data link (Radio 0.570.0; JS14); <see cref="RadarContact.By"/> names it.</summary>
    Link,
}

/// <summary>One contact on a colony's scope: what, whose, where from the colony and how high.</summary>
public sealed class RadarContact
{
    public object Key = null!;
    /// <summary>What found it.</summary>
    public ContactSense Found;
    public RadarContactKind Kind;
    public RadarIdentity Identity;
    public string Label = "";
    public Faction? Faction;
    /// <summary>Bearing from the colony, degrees clockwise from north.</summary>
    public float BearingDegrees;
    public double RangeMetres;
    public double HeightMetres;
    /// <summary>Seen only by a radar of another colony, through the data link, or since Radio 0.257.0 by a vehicle's own radar, over its radios.</summary>
    public bool Remote;
    /// <summary>The vehicle whose own radar sent it home (Radio 0.257.0), or that told this one by data link (Radio 0.570.0), or null.</summary>
    public string? By;
    /// <summary>The town whose radar report placed it (Radio 0.309.0; docs/development/radio-mail-answers.md, MA24), or null.</summary>
    public string? ReportedBy;
    /// <summary>A held raid: the blurred count, "7 to 13".</summary>
    public string? Count;
    /// <summary>How old another colony's picture of it is, in ticks (Radio 0.173.0): 0 for what is seen now. It is where <see cref="Tile"/> was then.</summary>
    public int AgeTicks;
    public PlanetTile Tile = PlanetTile.Invalid;
    /// <summary>Seen over the horizon (Radio 0.200.0): placed to about a tile, its height unknown.</summary>
    public bool Rough;
    /// <summary>Part of the sky's ordinary life (Radio 0.213.0): nobody is called for it.</summary>
    public bool Ordinary;
    /// <summary>Where it is exactly, on the globe; null for a contact with no more than its tile, or only a bearing and a range.</summary>
    public Vector3? At;
    /// <summary>How fast and which way it goes, from its last two plots (UA2, a vehicle's own picture), or null where not followed.</summary>
    public (float Kmh, float Heading)? Motion;
    /// <summary>What it says of itself by AIS (Radio 0.460.0, LR53), or null.</summary>
    public string? Says;
    /// <summary>Known only by its AIS (LR53): no radar holds it, so it does not count as seen by one.</summary>
    public bool Ais;

    /// <summary>What it is called, with how many for a raid.</summary>
    public string Title => Count != null ? Label + " (" + Count + ")" : Label;
}

/// <summary>A radar picture a link brings: how fast the link is, how often a whole picture comes, and what the last one held. Derived, never saved.</summary>
public abstract class SentPicture
{
    /// <summary>Bits a second; 0 where only the plots come now and then.</summary>
    public double Bps;
    /// <summary>How often a whole picture comes, in ticks; 0 where the player has links run without a speed of their own.</summary>
    public int RefreshTicks;
    public int TakenTick = -999999;
    public readonly List<RadarTarget> Held = new();

    /// <summary>It comes as often as this colony looks, so it is as good as its own radars.</summary>
    public bool Live => RefreshTicks <= RadioRulesDef.Current.radarLookTicks;

    /// <summary>Whether new ones come now. One that has stopped shows what it last held.</summary>
    public virtual bool Coming => true;
    /// <summary>Whether it places things only roughly.</summary>
    public virtual bool Rough => false;
    /// <summary>How many times sooner what it shows is told apart.</summary>
    public virtual float Sooner => 1f;
    /// <summary>The vehicle whose own radar it is (Radio 0.257.0), or null for a colony's or a far site's radars.</summary>
    public virtual string? Sender => null;
    /// <summary>The town whose radar report it is (Radio 0.309.0, MA24), or null.</summary>
    public virtual string? ReportedBy => null;

    public abstract bool Sees(RadarTarget target, RadioRulesDef rules);

    /// <summary>Takes a new picture into <see cref="Held"/>, emptied before: what flies on the home's layer that it sees. A vehicle's own radar
    /// gives what its own picture holds instead (Radio 0.257.0), which can hold things on the ground too.</summary>
    public virtual void Take(PlanetTile home, RadioRulesDef rules)
    {
        foreach (RadarTarget target in RadarTargets.InFlight())
            if (WorldPlaces.SameLayer(home, target.Tile) && Sees(target, rules)) Held.Add(target);
    }
}

/// <summary>
/// Pictures that other parts send a home (Radio 0.257.0; docs/development/radar-on-the-move.md, RMV7): a vehicle's own radar, over its
/// radios. Asked every 250 ticks for each home whose picture is looked at.
/// </summary>
public interface ISentPictureSource
{
    void Collect(Map home, List<SentPicture> into);
}

/// <summary>Another colony's radar picture as its link brings it (Radio 0.173.0; docs/development/radio-data-links.md, DL45), with its radars.</summary>
public sealed class FarRadarPicture : SentPicture
{
    public Map Home { get; }
    public readonly List<CompRadar> Radars = new();
    /// <summary>Whether it comes by the stations' data modems, faster than any other way it has.</summary>
    public bool AsData;

    public FarRadarPicture(Map home) => Home = home;

    public override bool Sees(RadarTarget target, RadioRulesDef rules) =>
        Radars.Any(radar => radar.Working && MapComponent_PhobosRadar.Sees(radar, target.Tile, target.HeightMetres, target.SquareMetres, rules));
}

/// <summary>
/// The seams other parts feed the radar picture through (Radio 0.74.0), registered once at start-up as the radio's other seams are. A source
/// that throws is dropped with one warning, so another mod's change never stops the picture.
/// </summary>
public static class RadarTargets
{
    private static readonly List<IRadarTargetSource> sources = new();
    private static readonly List<IMapRadarTargetSource> mapSources = new();
    private static readonly List<IOtherRadarSource> otherSources = new();
    private static readonly List<ISentPictureSource> sentSources = new();
    private static readonly List<RadarTarget> collected = new();
    private static int collectedTick = -1;

    public static void Register(IRadarTargetSource source)
    {
        if (!sources.Contains(source)) sources.Add(source);
    }

    public static void Register(IMapRadarTargetSource source)
    {
        if (!mapSources.Contains(source)) mapSources.Add(source);
    }

    public static void Register(IOtherRadarSource source)
    {
        if (!otherSources.Contains(source)) otherSources.Add(source);
    }

    public static void Register(ISentPictureSource source)
    {
        if (!sentSources.Contains(source)) sentSources.Add(source);
    }

    /// <summary>The pictures other parts send this home now (Radio 0.257.0). A source that throws is dropped with one warning.</summary>
    public static void SentTo(Map home, List<SentPicture> into)
    {
        for (int i = sentSources.Count - 1; i >= 0; i--)
        {
            try
            {
                sentSources[i].Collect(home, into);
            }
            catch (Exception error)
            {
                Log.Warning($"[PhobosRadio] A radar picture sent home ({sentSources[i].GetType().Name}) failed and is switched off: {error}");
                sentSources.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// The jammers on a map now that blind radar (Radio 0.79.0, RD5): since slice 8 of the 6 Dec 2026 round (GAT7), the jammers of D'thorga Framework's
    /// one list of emitters (slice 9, GAT5) with a radar reach.
    /// </summary>
    public static void Jammers(Map map, List<Phobos.Framework.Emitters.Emitter> into)
    {
        foreach (Phobos.Framework.Emitters.Emitter jammer in Phobos.Framework.Emitters.EmitterList.On(map))
            if (jammer.Jams && jammer.jamRadius > 0f) into.Add(jammer);
    }

    /// <summary>Other mods' radars on a map, for its console.</summary>
    public static void Others(Map map, List<OtherRadar> into)
    {
        for (int i = otherSources.Count - 1; i >= 0; i--)
        {
            try
            {
                otherSources[i].Collect(map, into);
            }
            catch (Exception error)
            {
                Log.Warning($"[PhobosRadio] Another mod's radar list ({otherSources[i].GetType().Name}) failed and is switched off: {error}");
                otherSources.RemoveAt(i);
            }
        }
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, StrongBox<PlanetTile>> under = new();
    private static readonly List<PlanetTile> steps = new();

    /// <summary>
    /// The tile under something moving over the world, for a source with no tile of its own (a missile, a shell): walked from where it was
    /// last time (or from <paramref name="start"/>) towards its place, a neighbour at a time (D'thorga Framework's TileAir.StepToward), so
    /// each look takes a few steps.
    /// </summary>
    public static PlanetTile TileUnder(object key, Vector3 position, PlanetTile start)
    {
        WorldGrid grid = Find.WorldGrid;
        StrongBox<PlanetTile> box = under.GetValue(key, _ => new StrongBox<PlanetTile>(start));
        PlanetTile here = box.Value.Valid ? box.Value : start;
        if (!here.Valid) return here;
        for (int i = 0; i < 4000; i++)
        {
            PlanetTile next = Phobos.Framework.WorldMap.TileAir.StepToward(grid, here, position, steps);
            if (next == here) break;
            here = next;
        }
        box.Value = here;
        return here;
    }

    /// <summary>Whether anything in flight is heading for one of the player's places (the warnings' background look asks it).</summary>
    public static bool AnyInbound()
    {
        foreach (RadarTarget target in InFlight())
            if (target.Inbound) return true;
        return false;
    }

    /// <summary>Everything in flight between tiles, collected at most once a tick for every map that asks.</summary>
    public static List<RadarTarget> InFlight()
    {
        int now = Find.TickManager.TicksGame;
        if (collectedTick == now) return collected;
        collectedTick = now;
        collected.Clear();
        for (int i = sources.Count - 1; i >= 0; i--)
        {
            try
            {
                sources[i].Collect(collected);
            }
            catch (Exception error)
            {
                Log.Warning($"[PhobosRadio] A radar target source ({sources[i].GetType().Name}) failed and is switched off: {error}");
                sources.RemoveAt(i);
            }
        }
        return collected;
    }

    public static void OverMap(Map map, List<MapRadarTarget> into)
    {
        for (int i = mapSources.Count - 1; i >= 0; i--)
        {
            try
            {
                mapSources[i].Collect(map, into);
            }
            catch (Exception error)
            {
                Log.Warning($"[PhobosRadio] A radar target source over the map ({mapSources[i].GetType().Name}) failed and is switched off: {error}");
                mapSources.RemoveAt(i);
            }
        }
    }
}

/// <summary>
/// A colony's radar picture (Radio 0.74.0; docs/development/radar-and-air-defence.md, rows RD3, RD6, RD8 and RD9): its radars and consoles,
/// the radars of other colonies its data link reaches, who keeps watch, and the contacts they see.
/// <para>Cost: nothing while nobody looks. The contacts are worked out only when the scope or the world map asks, at most once every
/// <see cref="RadioRulesDef.radarLookTicks"/> (30); each is one radar sum and, between tiles, one terrain walk a radar. The data link's
/// reach is asked at most once a game hour.</para>
/// </summary>
public class MapComponent_PhobosRadar : MapComponent
{
    private readonly List<CompRadar> radars = new();
    private readonly List<CompRadarConsole> consoles = new();
    private readonly List<RadarContact> contacts = new();
    private readonly List<RadarContact> overMap = new();
    private readonly Dictionary<object, int> firstSeen = new();
    private readonly List<MapRadarTarget> mapTargets = new();
    private readonly List<CompRadar> watching = new();
    private int lookedTick = -999999;
    private int lookedOverMapTick = -999999;
    private int linkTick = -999999;
    private readonly List<CompRadar> linked = new();
    private List<FarRadarPicture> far = new();
    private DataSpeedChoice linkedBy;
    private int watchTick = -999999;
    private int watchSkill;
    private readonly HashSet<object> rungFor = new();
    private int nextRingTick = -999999;

    private static List<ThingDef>? fallingDefs;

    public MapComponent_PhobosRadar(Map map) : base(map) { }

    public static MapComponent_PhobosRadar For(Map map)
    {
        var picture = map.GetComponent<MapComponent_PhobosRadar>();
        if (picture == null)
        {
            picture = new MapComponent_PhobosRadar(map);
            map.components.Add(picture);
        }
        return picture;
    }

    public void Add(CompRadar radar)
    {
        if (!radars.Contains(radar)) radars.Add(radar);
        MarkDirty();
    }

    public void Remove(CompRadar radar)
    {
        radars.Remove(radar);
        MarkDirty();
    }

    public void Add(CompRadarConsole console)
    {
        if (!consoles.Contains(console)) consoles.Add(console);
    }

    public void Remove(CompRadarConsole console) => consoles.Remove(console);

    /// <summary>Something changed: a radar built, lost, roofed or upgraded. The next look works it all out again.</summary>
    public void MarkDirty()
    {
        lookedTick = -999999;
        lookedOverMapTick = -999999;
        linkTick = -999999;
        foreach (Map other in Find.Maps)
        {
            if (other != map && other.GetComponent<MapComponent_PhobosRadar>() is { } picture) picture.linkTick = -999999;
        }
    }

    /// <summary>
    /// The map is gone, and its radars with it (Radio 0.590.2). The game gives a comp no despawn then and only takes its map away, so the homes that hold these
    /// radars by data link, for up to a game hour, are told from here.
    /// </summary>
    public override void MapRemoved()
    {
        base.MapRemoved();
        MarkDirty();
    }

    public IReadOnlyList<CompRadar> Radars => radars;

    public int WorkingRadarCount => radars.Count(r => r.Working);

    public int LinkedRadarCount => Linked().Count;

    public bool HasWorkingConsole => consoles.Any(c => c.Working);

    /// <summary>A working console with a bell on it (Radio 0.192.0, RU28).</summary>
    public bool HasWatchAlarm => consoles.Any(c => c.Working && c.HasWatchAlarm);

    /// <summary>This map's stations that follow things by others' broadcasts now (Radio 0.192.0, RU23).</summary>
    public List<PassiveEye> Passive => PassiveRadar.On(map);

    /// <summary>Whether anything at all watches this colony's sky: a radar of its own or by data link, a passive one, or one that sees over the horizon.</summary>
    public bool AnyEyes => Watching().Count > 0 || Passive.Count > 0 || OverHorizonPictures.Any(static picture => picture.Coming) || SentHome.Count > 0;

    private readonly List<SentPicture> sentHome = new();
    private int sentHomeTick = -999999;

    /// <summary>
    /// The pictures the colony's vehicles' own radars send this home over their radios (Radio 0.257.0; docs/development/radar-on-the-move.md,
    /// RMV7): looked at again every 250 ticks. Each is kept by its source, so it remembers when it last came.
    /// </summary>
    public List<SentPicture> SentHome
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now - sentHomeTick < GenTicks.TickRareInterval && now >= sentHomeTick) return sentHome;
            sentHomeTick = now;
            sentHome.Clear();
            RadarTargets.SentTo(map, sentHome);
            return sentHome;
        }
    }

    private readonly List<SentPicture> ais = new();
    private int aisTick = -999999;

    /// <summary>
    /// What the home's AIS receivers hear (Radio 0.460.0; docs/development/living-region.md, LR53): ships by name, with no radar. Looked at again
    /// every 250 ticks. Kept apart from <see cref="AnyEyes"/>, which says a radar watches: raid and missile warnings ask that, and AIS is no radar.
    /// </summary>
    public List<SentPicture> AisPictures
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now - aisTick < GenTicks.TickRareInterval && now >= aisTick) return ais;
            aisTick = now;
            ais.Clear();
            ShipAis.Collect(map, ais);
            return ais;
        }
    }

    /// <summary>Whether there is a picture to draw at all: a radar's, or what an AIS receiver hears (LR53).</summary>
    public bool AnyPicture => AnyEyes || AisPictures.Count > 0;

    private readonly List<OverHorizonPicture> overHorizon = new();
    private static readonly List<OverHorizonPicture> NoPictures = new();
    private int overHorizonTick = -999999;

    /// <summary>The pictures the colony's over-the-horizon radars send this home (Radio 0.200.0): looked at again every 250 ticks. A working console reads them.</summary>
    public List<OverHorizonPicture> OverHorizonPictures
    {
        get
        {
            if (OverHorizon.Sites.Count == 0 || !HasWorkingConsole) return NoPictures;
            int now = Find.TickManager.TicksGame;
            if (now - overHorizonTick < GenTicks.TickRareInterval && now >= overHorizonTick) return overHorizon;
            overHorizonTick = now;
            OverHorizon.Refresh(map, overHorizon);
            return overHorizon;
        }
    }

    public void ForgetOverHorizon() => overHorizonTick = -999999;

    /// <summary>How high the highest working radar of this map stands, in metres; 0 with none (Radio 0.212.0).</summary>
    public double HighestWorkingMetres
    {
        get
        {
            double highest = 0.0;
            foreach (CompRadar radar in radars)
                if (radar.Working) highest = Math.Max(highest, radar.HeightMetres);
            return highest;
        }
    }

    /// <summary>The radars that watch this colony's sky: its own that work, and those of other colonies its data link reaches.</summary>
    public List<CompRadar> Watching()
    {
        watching.Clear();
        foreach (CompRadar radar in radars)
            if (radar.Working) watching.Add(radar);
        watching.AddRange(Linked());
        return watching;
    }

    /// <summary>
    /// The radars of the colony's other maps that share their picture with it (RD6's data link; the owner's card of 28 Nov 2026: "involving
    /// the rest of the colony's radio network (plus relays/repeaters too?)"): working, with the data link fitted, and on a map whose
    /// stations reach this map's stations by radio, relays and repeaters included (<see cref="RelayNodes.BestChain"/>, the search the
    /// faction calls use). Asked at most once a game hour. Since Radio 0.173.0 each is also given its speed then (<see cref="Far"/>).
    /// </summary>
    public List<CompRadar> Linked()
    {
        int now = Find.TickManager.TicksGame;
        if (now - linkTick < RadioRulesDef.Current.radarDataLinkKeepTicks && now >= linkTick && linkedBy == RadioMod.Settings.dataSpeed) return linked;
        linkTick = now;
        linkedBy = RadioMod.Settings.dataSpeed;
        linked.Clear();
        // A home still linked keeps the picture it last sent.
        List<FarRadarPicture> before = far;
        far = new List<FarRadarPicture>();
        List<RelayNode>? here = null;
        List<RelayNode>? relays = null;
        foreach (Map other in Find.Maps)
        {
            if (other == map || !other.IsPlayerHome || other.GetComponent<MapComponent_PhobosRadar>() is not { } picture) continue;
            List<CompRadar> sharing = picture.radars.Where(r => r.Working && r.HasDataLink).ToList();
            if (sharing.Count == 0) continue;
            here ??= FactionDoctors.StationEnds(map);
            relays ??= RelayNodes.All().ToList();
            List<RelayNode> there = FactionDoctors.StationEnds(other);
            var way = there.Count == 0 || here.Count == 0 ? null : RelayNodes.BestChain(there, here, relays, leaseHolder: (this, "PhobosRadarDataLink"));
            bool reached = way != null;
            string how = "relays";
            // Radio 0.132.0 (EM6): or a bounce off an object in orbit the two colonies share.
            if (!reached && RadioEme.Linked(other, map)) (reached, how) = (true, "bounce");
            // Radio 0.210.0: or the power line between them.
            if (!reached && WireWays.SpeedBetween(other.Parent, map.Parent) > 0) (reached, how) = (true, "power line");
            if (!reached) continue;
            linked.AddRange(sharing);
            FarRadarPicture sent = before.FirstOrDefault(p => p.Home == other) ?? new FarRadarPicture(other);
            sent.Radars.Clear();
            sent.Radars.AddRange(sharing);
            SetSpeed(sent, way);
            far.Add(sent);
            if (Seen.Wants("radio.radar-datalink", sharing[0].parent, how)) Seen.Note("radio.radar-datalink", sharing[0].parent, "to " + map.Parent.LabelCap, how);
        }
        return linked;
    }

    /// <summary>The colonies whose radars share their picture with this one, each with how often it comes (Radio 0.173.0).</summary>
    public IReadOnlyList<FarRadarPicture> Far
    {
        get
        {
            Linked();
            return far;
        }
    }

    /// <summary>How often a colony's picture comes to this one, in ticks: 0 for its own, and where links run without a speed of their own.</summary>
    public int RefreshTicksOf(Map home) => home == map ? 0 : Far.FirstOrDefault(p => p.Home == home)?.RefreshTicks ?? 0;

    /// <summary>
    /// A far picture's speed (Radio 0.173.0, DL45), while speeds follow the signal: the fastest of the stations' own way, through its relays, a way by
    /// microwave, and the power line between them. A bounce off something in orbit carries the plots alone. By the other choices the picture is live, as it was.
    /// </summary>
    private void SetSpeed(FarRadarPicture sent, (RelayRule.Chain chain, List<RelayNode> nodes)? way)
    {
        var rules = RadioRulesDef.Current;
        (sent.Bps, sent.RefreshTicks) = (0, 0);
        if (RadioMod.Settings.dataSpeed != DataSpeedChoice.Shannon) return;
        double byRadio = way is { } found ? RelayNodes.CarriedBps(found.chain, found.nodes, rules.radarPictureMode, rules) : 0;
        // Radio 0.174.0: and the stations' data modems, through relays that carry data, where those are faster than tones.
        double asData = DataWays.Between(sent.Home, map.Parent)?.Speed.There ?? 0;
        double beam = Backbone.Fastest(sent.Home.Parent, map.Parent)?.Worth ?? 0;
        sent.Bps = Math.Max(Math.Max(Math.Max(byRadio, asData), beam), WireWays.SpeedBetween(sent.Home.Parent, map.Parent));
        sent.AsData = asData > byRadio && asData > beam;
        if (sent.AsData && Seen.Wants("radio.radar-as-data"))
            Seen.Note("radio.radar-as-data", sent.Radars[0].parent, "to " + map.Parent.LabelCap, null,
                new[] { new KeyValuePair<string, double>("bps", asData), new KeyValuePair<string, double>("tonesBps", byRadio) });
        sent.RefreshTicks = PictureRule.RefreshTicks(rules.radarPictureKilobytes * 8000.0, sent.Bps, rules.radarPictureSlowestTicks);
    }

    /// <summary>A colonist is on watch at a console now, with this Intellectual skill.</summary>
    public void NoteWatch(Pawn pawn)
    {
        int skill = pawn.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0;
        if (Find.TickManager.TicksGame - watchTick > RadioRulesDef.Current.radarWatchKeepTicks) watchSkill = skill;
        else watchSkill = Math.Max(watchSkill, skill);
        watchTick = Find.TickManager.TicksGame;
    }

    /// <summary>
    /// The skill this colony's picture is identified with: the watch's if someone kept watch lately, the plot extractor's if a watching
    /// radar has one, the better of the two; null with nobody and nothing.
    /// </summary>
    public int? WatchSkill()
    {
        var rules = RadioRulesDef.Current;
        int? skill = Find.TickManager.TicksGame - watchTick <= rules.radarWatchKeepTicks ? watchSkill : null;
        if (Watching().Any(r => r.HasPlotExtractor)) skill = Math.Max(skill ?? 0, rules.radarPlotExtractorSkill);
        return skill;
    }

    /// <summary>How far through a warning, or a contact's first look, it is identified: the rules' share, sooner with a better watch.</summary>
    public static float IdentifyShare(int? skill)
    {
        var rules = RadioRulesDef.Current;
        if (skill == null) return rules.radarIdentifyShareUnmanned;
        return Mathf.Max(rules.radarIdentifyShareBest, rules.radarIdentifyShareUnmanned - rules.radarIdentifySharePerSkill * skill.Value);
    }

    /// <summary>Whether a colonist is wanted on watch: a console works, a radar watches, and something is still unknown.</summary>
    public bool WantsWatch()
    {
        if (!HasWorkingConsole || !AnyEyes) return false;
        if (GameComponent_PhobosRadarWarnings.Current?.AnyUnknownFor(map) == true) return true;
        // The last picture worked out, not a fresh one: colonists ask this whenever they look for work, and it must not make the radar
        // look on their account.
        return contacts.Any(c => c.Identity == RadarIdentity.Unknown && !c.Ordinary);
    }

    public CompRadarConsole? FreeConsole(Pawn pawn) =>
        consoles.FirstOrDefault(c => c.Working && !c.parent.IsForbidden(pawn) && pawn.CanReserve(c.parent) && DeskSeats.CanSit(pawn, c.parent));

    public IEnumerable<Thing> ConsoleThings => consoles.Where(c => c.Working).Select(c => (Thing)c.parent);

    /// <summary>
    /// The contacts between world tiles the colony's radars see now, worked out at most once every look interval. Since Radio 0.173.0 what only another
    /// colony's radars see is as old as the last picture its link brought: a new one is taken when the last is across, and only while somebody looks.
    /// </summary>
    public List<RadarContact> Contacts()
    {
        int now = Find.TickManager.TicksGame;
        var rules = RadioRulesDef.Current;
        if (now - lookedTick < rules.radarLookTicks && now >= lookedTick) return contacts;
        lookedTick = now;
        contacts.Clear();
        List<CompRadar> eyes = Watching();
        List<PassiveEye> passive = Passive;
        if (eyes.Count == 0 && passive.Count == 0 && OverHorizonPictures.Count == 0 && SentHome.Count == 0 && AisPictures.Count == 0) return contacts;
        int? skill = WatchSkill();
        PlanetTile home = map.Tile;
        eyes.RemoveAll(radar => radar.parent.Map != map && far.Any(p => p.Home == radar.parent.Map && !p.Live));
        foreach (RadarTarget target in RadarTargets.InFlight())
        {
            // Radio 0.97.1: a colony's picture holds only what flies on its own layer of the world; orbit is OrbitWatch's.
            if (!WorldPlaces.SameLayer(home, target.Tile)) continue;
            bool seen = false;
            bool remote = true;
            foreach (CompRadar radar in eyes)
            {
                if (!Sees(radar, target.Tile, target.HeightMetres, target.SquareMetres, rules)) continue;
                seen = true;
                if (radar.parent.Map == map) remote = false;
                if (!remote) break;
            }
            if (remote && passive.Any(eye => PassiveRadar.Sees(eye, target.Tile, target.HeightMetres, target.SquareMetres, rules)))
            {
                if (!seen && Seen.Wants("radio.passive-radar", passive[0].Station.parent, "contact"))
                    Seen.Note("radio.passive-radar", passive[0].Station.parent, target.Label + ", "
                        + (WorldPlaces.TilesApart(home, target.Tile) * rules.radarMetresPerWorldTile / 1000.0).ToString("0") + " km", "contact");
                seen = true;
                remote = false;
            }
            if (seen) AddContact(target, home, now, skill, remote, 0, rules, null);
        }
        AddFarContacts(home, now, skill, rules);
        GameComponent_PhobosRadarWarnings.Current?.AddContacts(map, contacts);
        if (firstSeen.Count > 256) firstSeen.Clear();
        if (contacts.Count > 0 && Seen.Wants("radio.radar-contact")) Seen.Note("radio.radar-contact", null, contacts.Count + " in sight of " + map.Parent.LabelCap);
        return contacts;
    }

    /// <summary>
    /// What the far pictures hold that this colony's own radars do not see now, the newest picture of each thing: other colonies' (one that is live is looked through with its own radars), and
    /// since Radio 0.200.0 those of the radars that see over the horizon.
    /// </summary>
    private void AddFarContacts(PlanetTile home, int now, int? skill, RadioRulesDef rules)
    {
        List<SentPicture> all = far.Where(static sent => !sent.Live).Concat<SentPicture>(OverHorizonPictures).Concat(SentHome).Concat(AisPictures).ToList();
        if (all.Count == 0) return;
        foreach (SentPicture sent in all)
        {
            if (!sent.Coming)
            {
                if (now - sent.TakenTick > OverHorizonRulesDef.Current.staleHours * GenDate.TicksPerHour) sent.Held.Clear();
                continue;
            }
            if (now - sent.TakenTick < sent.RefreshTicks && now >= sent.TakenTick) continue;
            sent.TakenTick = now;
            sent.Held.Clear();
            sent.Take(home, rules);
        }
        var held = new HashSet<object>(contacts.Select(c => c.Key));
        foreach (SentPicture sent in all.OrderByDescending(static picture => picture.TakenTick))
        {
            int age = now - sent.TakenTick;
            foreach (RadarTarget target in sent.Held)
            {
                if (!held.Add(target.Key))
                {
                    // LR53: a ship a radar holds and her AIS names is known at once, and says where she is bound.
                    if (target.Says != null) Named(target);
                    continue;
                }
                AddContact(target, home, now, skill, sent is FarRadarPicture || sent.Sender != null, age, rules, sent);
                if (sent is OverHorizonPicture && Seen.Wants("radio.over-horizon-contact", null, target.Kind.ToString()))
                    Seen.Note("radio.over-horizon-contact", null, target.Label + ", "
                        + (WorldPlaces.TilesApart(home, target.Tile) * rules.radarMetresPerWorldTile / 1000.0).ToString("0") + " km", target.Kind.ToString());
                // Seen in play (Radio 0.173.0, row 1171): something on the scope where it was, not where it is.
                if (sent is FarRadarPicture other && age > rules.radarLookTicks && Seen.Wants("radio.radar-age", other.Radars[0].parent))
                    Seen.Note("radio.radar-age", other.Radars[0].parent, "to " + map.Parent.LabelCap, null,
                        new[] { new KeyValuePair<string, double>("ageTicks", age), new KeyValuePair<string, double>("everyTicks", sent.RefreshTicks) });
            }
        }
    }

    /// <summary>A contact already held, named by what it says of itself (LR53).</summary>
    private void Named(RadarTarget target)
    {
        RadarContact? contact = contacts.Find(c => c.Key == target.Key);
        if (contact == null || contact.Says != null) return;
        contact.Says = target.Says;
        if (!target.Civil || contact.Identity != RadarIdentity.Unknown) return;
        contact.Identity = Standing(target.Faction);
        contact.Label = target.Label;
    }

    private void AddContact(RadarTarget target, PlanetTile home, int now, int? skill, bool remote, int age, RadioRulesDef rules, SentPicture? by)
    {
        if (!firstSeen.ContainsKey(target.Key))
        {
            firstSeen[target.Key] = now;
            if (target.Inbound) InboundLetter(target, home, rules);
        }
        RadarIdentity identity = target.Civil ? Standing(target.Faction) : Identify(target.Faction, target.Transponder, Mathf.RoundToInt((now - firstSeen[target.Key]) * (by?.Sooner ?? 1f)), skill, rules);
        // A place known exactly moves over the scope smoothly, and not from tile to tile. What is only seen roughly has no such place.
        Vector3? exact = by is { Rough: true } ? null : target.At;
        (float bearing, float tiles) = exact is { } at ? RadarPlaces.From(Find.WorldGrid.GetTileCenter(home), at)
            : (home == target.Tile ? 0f : Find.WorldGrid.GetHeadingFromTo(home, target.Tile), WorldPlaces.TilesApart(home, target.Tile));
        contacts.Add(new RadarContact
        {
            Key = target.Key,
            Kind = target.Kind,
            Identity = identity,
            Label = identity == RadarIdentity.Unknown && target.Unknown is { } unknown ? unknown : target.Label,
            Faction = target.Faction,
            BearingDegrees = bearing,
            RangeMetres = tiles * rules.radarMetresPerWorldTile,
            Ordinary = target.Ordinary,
            At = exact,
            HeightMetres = target.HeightMetres,
            Remote = remote,
            AgeTicks = age,
            Tile = target.Tile,
            Rough = by is { Rough: true },
            By = by?.Sender,
            ReportedBy = by?.ReportedBy,
            Says = target.Says,
            Ais = by is AisPicture,
        });
    }

    /// <summary>
    /// The contacts over the map itself (the scope's second scale): aircraft over it, and anything falling. Seen while any radar of this map
    /// works; on a map, range barely matters (the record's first gotcha), so the sum is not asked. Since Radio 0.192.0 a passive radar's sum is, since its
    /// broadcast is far off, and radar jamming does not touch it.
    /// </summary>
    public List<RadarContact> OverMap()
    {
        int now = Find.TickManager.TicksGame;
        var rules = RadioRulesDef.Current;
        if (now - lookedOverMapTick < rules.radarLookTicks && now >= lookedOverMapTick) return overMap;
        lookedOverMapTick = now;
        overMap.Clear();
        List<PassiveEye> passive = Passive;
        bool working = radars.Any(r => r.Working);
        if (!working && passive.Count == 0) return overMap;
        int? skill = WatchSkill();
        mapTargets.Clear();
        RadarTargets.OverMap(map, mapTargets);
        foreach (ThingDef def in FallingDefs())
        {
            foreach (Thing thing in map.listerThings.ThingsOfDef(def))
                mapTargets.Add(new MapRadarTarget(thing, 0, rules.radarDropPodSquareMetres, null, RadarContactKind.Falling, false));
        }
        IntVec3 centre = map.Center;
        float metresPerCell = RadioMod.Settings.metresPerCell;
        double through = 0.0;
        foreach (CompRadar radar in radars)
            if (radar.Working) through = Math.Max(through, radar.BurnThroughMetres);
        var defence = map.GetComponent<MapComponent_PhobosAirDefence>();
        foreach (MapRadarTarget target in mapTargets)
        {
            if (!target.Thing.Spawned) continue;
            // Radio 0.79.0 (RD5): a jammed radar sees over its map only within its burn-through range, from where it stands.
            bool seen = working && (double.IsPositiveInfinity(through)
                || radars.Any(r => r.Working && (r.parent.Position - target.Thing.Position).LengthHorizontal * metresPerCell <= r.BurnThroughMetres));
            // Radio 0.192.0: a battery's camera on what the jamming hides (RU29), or a passive radar (RU23).
            if (!seen && !(working && defence?.CameraSees(target.Thing.Position) == true)
                && !passive.Any(eye => PassiveRadar.SeesOver(eye, target.HeightMetres, target.SquareMetres, rules))) continue;
            if (!firstSeen.ContainsKey(target.Thing)) firstSeen[target.Thing] = now;
            Vector3 offset = (target.Thing.Position - centre).ToVector3();
            overMap.Add(new RadarContact
            {
                Key = target.Thing,
                Kind = target.Kind,
                Identity = target.Kind == RadarContactKind.Falling ? RadarIdentity.Unknown
                    : Identify(target.Faction, target.Transponder, now - firstSeen[target.Thing], skill, rules),
                // Radio 0.332.0 (VR15): a VehicleRaid raid vehicle, once known, is named with the town it came from.
                Label = target.Kind != RadarContactKind.Falling && TownVehicles.HomeOf(target.Thing as Pawn) is { } town
                    ? "PhobosRadar_ContactFromTown".Translate(target.Thing.LabelShortCap.Named("LABEL"), town.LabelCap.Named("TOWN")).Resolve()
                    : target.Thing.LabelShortCap,
                Faction = target.Faction,
                BearingDegrees = (Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg + 360f) % 360f,
                RangeMetres = offset.magnitude * metresPerCell,
                HeightMetres = target.HeightMetres,
            });
        }
        return overMap;
    }

    private readonly List<Phobos.Framework.Effects.ChaffCloud> clouds = new();
    private readonly List<RadarClutter> clutter = new();

    /// <summary>
    /// The chaff clouds over this map that its radars see now (ACM6 in docs/development/aircraft-countermeasures.md; owed from slice 12), placed
    /// as <see cref="OverMap"/> places what flies: while a radar of the map works, within its burn-through range where it is jammed. Read each
    /// time the scope draws its colony scale, from D'thorga Framework's flares.
    /// <para>Cost: nothing while no chaff hangs over the map; then a few clouds, each a distance to each working radar where one is jammed.</para>
    /// </summary>
    public List<RadarClutter> ChaffOverMap()
    {
        clutter.Clear();
        clouds.Clear();
        Phobos.Framework.Effects.MapComponent_PhobosFlares.For(map)?.ChaffClouds(clouds);
        if (clouds.Count == 0) return clutter;
        float metresPerCell = RadioMod.Settings.metresPerCell;
        double through = 0.0;
        foreach (CompRadar radar in radars)
            if (radar.Working) through = Math.Max(through, radar.BurnThroughMetres);
        if (through <= 0.0) return clutter;
        Vector3 centre = map.Center.ToVector3Shifted();
        foreach (Phobos.Framework.Effects.ChaffCloud cloud in clouds)
        {
            if (!double.IsPositiveInfinity(through) && !radars.Any(r => r.Working && (r.parent.DrawPos - cloud.At).MagnitudeHorizontal() * metresPerCell <= r.BurnThroughMetres)) continue;
            Vector3 offset = cloud.At - centre;
            clutter.Add(new RadarClutter((Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg + 360f) % 360f, new Vector2(offset.x, offset.z).magnitude * metresPerCell,
                cloud.WidthCells * metresPerCell, cloud.Density));
        }
        if (clutter.Count > 0 && Seen.Wants("radio.radar-chaff")) Seen.Note("radio.radar-chaff", null, clutter.Count + " clouds over " + map.Parent.LabelCap);
        return clutter;
    }

    /// <summary>
    /// Whether a console's bell should ring now (Radio 0.192.0, RU28): an aircraft, missile or shell of somebody else's in sight, still unknown, that it has not
    /// rung for, and no bell within the rules' quiet time. With somebody at the scope it does not, and counts what is in sight as seen. A raid the radar holds
    /// back rings by itself (RR1).
    /// </summary>
    public bool RingsNow(bool watched)
    {
        int now = Find.TickManager.TicksGame;
        if (now < nextRingTick && now >= nextRingTick - RadioRulesDef.Current.radarAlarmQuietTicks) return false;
        bool ring = false;
        if (rungFor.Count > 256) rungFor.Clear();
        foreach (RadarContact contact in Contacts()) ring |= NewUnknown(contact);
        foreach (RadarContact contact in OverMap()) ring |= NewUnknown(contact);
        ring &= !watched;
        if (ring) nextRingTick = now + RadioRulesDef.Current.radarAlarmQuietTicks;
        return ring;
    }

    private bool NewUnknown(RadarContact contact) => contact.Identity == RadarIdentity.Unknown && !contact.Ordinary && contact.Faction is not { IsPlayer: true }
        && contact.Kind is RadarContactKind.Aircraft or RadarContactKind.Missile or RadarContactKind.Shell && rungFor.Add(contact.Key);

    /// <summary>
    /// A missile or shell heading for one of the player's places, seen for the first time by this colony's radars: a letter, once a thing a
    /// colony (Radio 0.74.0, the owner's card of 28 Nov 2026 for the IRBM and Combat Extended tie-ins). Unknown until identified, as any.
    /// </summary>
    private void InboundLetter(RadarTarget target, PlanetTile home, RadioRulesDef rules)
    {
        double km = WorldPlaces.TilesApart(home, target.Tile) * rules.radarMetresPerWorldTile / 1000.0;
        string what = (target.Kind == RadarContactKind.Shell ? "PhobosRadar_InboundShell" : "PhobosRadar_InboundMissile").Translate().Resolve();
        string text = "PhobosRadar_InboundText".Translate(map.Parent.LabelCap.Named("COLONY"), what.Named("WHAT"),
            RadarWarning.CompassOf(Find.WorldGrid.GetHeadingFromTo(home, target.Tile)).Named("BEARING"), km.ToString("0").Named("KM")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadar_InboundLabel".Translate(what.Named("WHAT")), text, LetterDefOf.ThreatBig,
            target.Key is WorldObject { Destroyed: false } place ? new LookTargets(new GlobalTargetInfo(place)) : new LookTargets(map.Parent));
        if (Seen.Wants("radio.radar-inbound", null, target.Kind.ToString()))
            Seen.Note("radio.radar-inbound", null, what + ", " + km.ToString("0") + " km", target.Kind.ToString());
    }

    /// <summary>Whether a radar sees a target on a tile at this height and size: the sum, the horizon, and the high ground between (RD3).</summary>
    public static bool Sees(CompRadar radar, PlanetTile tile, double heightMetres, double squareMetres, RadioRulesDef rules)
    {
        PlanetTile from = radar.parent.Map.Tile;
        if (!WorldPlaces.SameLayer(from, tile)) return false;
        double metres = WorldPlaces.TilesApart(from, tile) * rules.radarMetresPerWorldTile;
        if (metres > radar.SeesMetres(squareMetres, heightMetres)) return false;
        return !Shadowed(from, tile, radar.HeightMetres, heightMetres, metres, rules);
    }

    /// <summary>Whether high ground stands over the line between a radar and a target: a radar needs to see it, so any edge over the line hides it.</summary>
    public static bool Shadowed(PlanetTile from, PlanetTile to, double radarMetres, double targetMetres, double metres, RadioRulesDef rules)
    {
        if (from == to) return false;
        WorldTerrain.Blocking blocking = WorldTerrain.Between(from, to, radarMetres, targetMetres, metres, rules);
        return blocking.Any && blocking.OverLineMetres > 0.0;
    }

    /// <summary>Friend or foe: a transponder of ours or an ally's answers at once; anything else is unknown until the watch has had its time.</summary>
    public static RadarIdentity Identify(Faction? faction, bool transponder, int ticksSeen, int? skill, RadioRulesDef rules)
    {
        if (transponder && faction != null && (faction.IsPlayer || faction.PlayerRelationKind == FactionRelationKind.Ally)) return RadarIdentity.Friend;
        if (ticksSeen < IdentifyShare(skill) * rules.radarIdentifyBaseTicks) return RadarIdentity.Unknown;
        return Standing(faction);
    }

    /// <summary>What an identified contact is, by its faction.</summary>
    public static RadarIdentity Standing(Faction? faction)
    {
        if (faction == null) return RadarIdentity.Neutral;
        if (faction.IsPlayer || faction.PlayerRelationKind == FactionRelationKind.Ally) return RadarIdentity.Friend;
        return faction.HostileTo(Faction.OfPlayer) ? RadarIdentity.Hostile : RadarIdentity.Neutral;
    }

    /// <summary>The things that fall from the sky onto a map (Radio 0.128.0: the last track, RR5, reads them too).</summary>
    public static List<ThingDef> FallingThingDefs => FallingDefs();

    private static List<ThingDef> FallingDefs() =>
        fallingDefs ??= DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.thingClass != null && typeof(Skyfaller).IsAssignableFrom(d.thingClass)
            && d.skyfaller != null && !d.skyfaller.reversed).ToList();
}
