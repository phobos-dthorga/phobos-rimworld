using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What brings a radar site's picture home.</summary>
public enum RadarWayHome
{
    None,
    Microwave,
    Data,
    Hf,
    Wire,
}

/// <summary>An over-the-horizon radar's picture as one home has it (Radio 0.200.0, OH13): its receiver, how it comes, and what the last one held. Derived, never saved.</summary>
public sealed class OverHorizonPicture : SentPicture
{
    public WorldObject_PhobosRadarSite Receiver { get; }
    public RadarWayHome By;
    /// <summary>What it loses by what it lacks, in dB, or null while it sees nothing at all: no sender, no electricity.</summary>
    public double? LossDb;

    public OverHorizonPicture(WorldObject_PhobosRadarSite receiver) => Receiver = receiver;

    /// <summary>Whether it works and comes home now, whatever it watches.</summary>
    public bool Reaches => LossDb != null && By != RadarWayHome.None;

    /// <summary>Whether it shows what flies now. One that does not keeps what it last held, which grows old.</summary>
    public override bool Coming => Reaches && Receiver.Does(RadarJob.Air);

    /// <summary>It places a thing to about a tile, and tells nothing of its height.</summary>
    public override bool Rough => true;

    public override float Sooner => Receiver.People.Count > 0 ? OverHorizonRulesDef.Current.keepersFaster : 1f;

    public override bool Sees(RadarTarget target, RadioRulesDef rules) =>
        OverHorizon.Sees(this, Find.WorldGrid.GetTileCenter(target.Tile), target.SquareMetres);
}

/// <summary>A raid an over-the-horizon radar has seen coming: by which receiver, how long before its landing, and what becomes of the sight of it.</summary>
public readonly record struct OverHorizonWarning(WorldObject_PhobosRadarSite Receiver, OverHorizonWatch Watch);

/// <summary>
/// The over-the-horizon radar in play (Radio 0.200.0; docs/development/radio-over-the-horizon.md, OH1, OH3, OH5, OH6, OH13 and OH14): which sites work together, what they see by the sky as it is
/// now or will be in some hours, and how their picture comes home. The sum is game-free, in <see cref="OverHorizonRule"/>.
/// <para>What the sky allows is worked out by patches, so many degrees wide and so many kilometres deep, and kept for the hour: whatever flies through a patch costs one look in a dictionary.</para>
/// <para>Cost: with no site, a count read. With one, its partner, its electricity and its way home once every 250 ticks while somebody asks; a patch of sky nine looks in the HF tables,
/// once an hour and only where something flies; a raid at most 24 patches now and 24 in the hours to come, once.</para>
/// </summary>
public static class OverHorizon
{
    static readonly List<WorldObject_PhobosRadarSite> sites = new();
    static readonly TickCache<(int Site, int Turn, int Deep, long Hour), OverHorizonPatch> patches = new(GenDate.TicksPerHour, 4096);
    static readonly TickCache<int, (WorldObject_PhobosRadarSite? Sender, double? LossDb)> senders = new(GenTicks.TickRareInterval, 32);

    static readonly TickCache<(int Site, int Home), (RadarWayHome By, double Bps)> ways = new(GenTicks.TickRareInterval, 64);

    public static IReadOnlyList<WorldObject_PhobosRadarSite> Sites => sites;

    public static void Add(WorldObject_PhobosRadarSite site)
    {
        if (!sites.Contains(site)) sites.Add(site);
        Changed();
    }

    public static void Remove(WorldObject_PhobosRadarSite site)
    {
        sites.Remove(site);
        Changed();
    }

    public static void Clear()
    {
        sites.Clear();
        senders.Empty();
        patches.Empty();
        ways.Empty();
        RadarNoise.Forget();
        RadarBands.Forget();
    }

    /// <summary>A site was founded, built on, powered or lost: the next look works out again what works.</summary>
    public static void Changed()
    {
        senders.Empty();
        ways.Empty();
        RadarNoise.Forget();
        RadarBands.Forget();
        foreach (Map map in Find.Maps ?? new List<Map>()) map.GetComponent<MapComponent_PhobosRadar>()?.ForgetOverHorizon();
    }

    // ---- Which work together ----

    public static bool RightApart(float tiles) => tiles >= OverHorizonRulesDef.Current.leastTilesApart && tiles <= OverHorizonRulesDef.Current.mostTilesApart;

    static bool Ready(WorldObject_PhobosRadarSite site) => site.Silent == null;

    /// <summary>The sender a receiver listens to: one that works before one that does not, then the nearest. One sender may serve several receivers.</summary>
    public static WorldObject_PhobosRadarSite? SenderOf(WorldObject_PhobosRadarSite receiver) => State(receiver).Sender;

    /// <summary>What a receiver loses by what it and its sender lack, in dB, or null while it sees nothing.</summary>
    public static double? LossOf(WorldObject_PhobosRadarSite receiver) => State(receiver).LossDb;

    static (WorldObject_PhobosRadarSite? Sender, double? LossDb) State(WorldObject_PhobosRadarSite receiver) => senders.Get(receiver.ID, _ =>
    {
        WorldObject_PhobosRadarSite? sender = sites.Where(site => site.Role == RadarSiteRole.Sender && RightApart(WorldPlaces.TilesApart(site.Tile, receiver.Tile)))
            .OrderByDescending(Ready).ThenBy(site => WorldPlaces.TilesApart(site.Tile, receiver.Tile)).FirstOrDefault();
        double? loss = sender != null && Ready(sender) && Ready(receiver)
            ? OverHorizonRule.PowerLossDb(sender.Watts, sender.Site.leastWatts, sender.Site.fullWatts) + (sender.Loud ? 0f : OverHorizonRulesDef.Current.politeDb) : null;
        return (sender, loss);
    });

    /// <summary>Whether a site has its other half at all, working or not.</summary>
    public static bool HasPartner(WorldObject_PhobosRadarSite site) => site.Role == RadarSiteRole.Receiver ? SenderOf(site) != null : ReceiversOf(site).Any();

    internal static IEnumerable<WorldObject_PhobosRadarSite> ReceiversOf(WorldObject_PhobosRadarSite sender) => sites.Where(site => site.Role == RadarSiteRole.Receiver && SenderOf(site) == sender);

    // ---- Where things are ----

    static float KmOfTiles(float tiles) => tiles * RadioRulesDef.Current.radarMetresPerWorldTile / 1000f;

    static float KmBetween(Vector3 a, Vector3 b) => KmOfTiles(WorldPlaces.TilesOfAngle(GenMath.SphericalDistance(a.normalized, b.normalized)));

    /// <summary>The place so many kilometres from another along a bearing, on the planet's face.</summary>
    public static Vector3 PointAt(Vector3 from, float bearing, float km)
    {
        WorldGrid grid = Find.WorldGrid;
        WorldRendererUtility.GetTangentialVectorFacing(from, grid.NorthPolePos, out Vector3 north, out Vector3 east);
        float turn = bearing * Mathf.Deg2Rad, radius = from.magnitude, arc = km / KmOfTiles(1f) * grid.AverageTileSize / radius;
        return (from.normalized * Mathf.Cos(arc) + (north * Mathf.Cos(turn) + east * Mathf.Sin(turn)) * Mathf.Sin(arc)) * radius;
    }

    /// <summary>Whether a place lies in the part of the planet a radar at this tile, looking this way, could ever see.</summary>
    public static bool InView(PlanetTile radar, float facing, Vector3 at)
    {
        var rules = OverHorizonRulesDef.Current;
        Vector3 from = Find.WorldGrid.GetTileCenter(radar);
        return OverHorizonRule.InView(KmBetween(from, at), Find.WorldGrid.GetHeadingFromTo(from, at), facing, rules.quarterDegrees, rules.nearestKm, rules.farthestKm);
    }

    /// <summary>Whether a receiver looks through a stretch of sky, given the place under it (Radio 0.205.0, OH9).</summary>
    internal static bool LooksThrough(WorldObject_PhobosRadarSite receiver, Vector3 under)
    {
        var rules = OverHorizonRulesDef.Current;
        Vector3 from = Find.WorldGrid.GetTileCenter(receiver.Tile);
        return SkyOpeningRule.Through(KmBetween(from, under), Find.WorldGrid.GetHeadingFromTo(from, under), receiver.Facing, rules.quarterDegrees, rules.nearestKm, rules.farthestKm);
    }

    // ---- What it sees ----

    /// <summary>What the sky brings back to a receiver from a place now, or some ticks from now. Nothing outside its view.</summary>
    static OverHorizonPatch Patch(WorldObject_PhobosRadarSite receiver, Vector3 at, int ticksAhead)
    {
        var rules = OverHorizonRulesDef.Current;
        Vector3 from = Find.WorldGrid.GetTileCenter(receiver.Tile);
        float km = KmBetween(from, at), bearing = Find.WorldGrid.GetHeadingFromTo(from, at);
        if (!OverHorizonRule.InView(km, bearing, receiver.Facing, rules.quarterDegrees, rules.nearestKm, rules.farthestKm) || HfService.Sky is not { } table) return OverHorizonPatch.Shut;
        int turn = Mathf.FloorToInt((float)OverHorizonRule.Off(bearing, receiver.Facing) / rules.patchDegrees), deep = Mathf.FloorToInt((km - rules.nearestKm) / rules.patchKm);
        float patchKm = rules.nearestKm + (deep + 0.5f) * rules.patchKm;
        Vector3 halfway = PointAt(from, receiver.Facing + (turn + 0.5f) * rules.patchDegrees, patchKm / 2f).normalized;
        // A flare shuts the sky over the planet's sunlit side, and nobody knows of it beforehand.
        if (ticksAhead == 0 && RadioFlare.BlackedOut(halfway)) return OverHorizonPatch.Shut;
        long when = Find.TickManager.TicksAbs + ticksAhead;
        OverHorizonPatch found = patches.Get((receiver.ID, turn, deep, when / GenDate.TicksPerHour), _ =>
        {
            float longitude = Mathf.Atan2(halfway.x, -halfway.z) * Mathf.Rad2Deg, latitude = Mathf.Asin(Mathf.Clamp(halfway.y, -1f, 1f)) * Mathf.Rad2Deg;
            // Slice 35 of the 6 Dec 2026 round (GAT12): a receiver beside a town hears its noise. Slice 36 (GAT13): each half with the sea in front gains.
            float look = receiver.Facing + (turn + 0.5f) * rules.patchDegrees;
            int seaFronts = (RadarSeaFront.Faces(receiver, look) ? 1 : 0) + (SenderOf(receiver) is { } sender && RadarSeaFront.Faces(sender, look) ? 1 : 0);
            if (seaFronts > 0 && Seen.Wants("radio.radar-sea-front", null, receiver.LabelCap))
                Seen.Note("radio.radar-sea-front", null, receiver.LabelCap, seaFronts == 2 ? "both" : "one");
            return OverHorizonRule.Look(table, rules.Figures, HfService.YearFraction(when, longitude), HfService.Ahead(ticksAhead, HfService.SunspotsNow), latitude, patchKm, GenDate.HourFloat(when, longitude),
                RadarSiteNoise.Residential(receiver), seaFronts);
        });
        // Radio 0.300.0: a large nuclear burst's darkened sky (PU8) soaks up the radar's beam too, out and back, as its own sky loss is
        // counted twice. Outside the hour's cache, as the darkening fades within it; nothing while no sky is dark.
        double dark = found.KHz > 0 ? NuclearSky.AddedDb(found.KHz / 1000.0, halfway, when) : 0;
        if (dark <= 0) return found;
        if (Seen.Wants("radio.nuclear-sky-radar", null)) Seen.Note("radio.nuclear-sky-radar", null, receiver.LabelCap);
        return found with { MarginDb = found.MarginDb - 2 * dark };
    }

    /// <summary>The bands a receiver's radar works by, in kHz, along the middle of its view, now or some ticks from now: the best for each distance.</summary>
    internal static void BandsInUse(WorldObject_PhobosRadarSite receiver, int ticksAhead, HashSet<int> into)
    {
        var rules = OverHorizonRulesDef.Current;
        Vector3 from = Find.WorldGrid.GetTileCenter(receiver.Tile);
        for (int deep = 0; deep < PatchesDeep; deep++)
            if (Patch(receiver, PointAt(from, receiver.Facing + 0.1f, rules.nearestKm + (deep + 0.5f) * rules.patchKm), ticksAhead) is { KHz: > 0 } patch) into.Add(patch.KHz);
    }

    static int PatchesDeep => Mathf.CeilToInt((OverHorizonRulesDef.Current.farthestKm - OverHorizonRulesDef.Current.nearestKm) / OverHorizonRulesDef.Current.patchKm);

    static bool Sees(WorldObject_PhobosRadarSite receiver, double lossDb, Vector3 at, double squareMetres, int ticksAhead) =>
        Patch(receiver, at, ticksAhead) is { KHz: > 0 } patch && patch.MarginFor(squareMetres) >= lossDb;

    /// <summary>Whether a picture that comes home now shows something this big at a place, now or by the sky some ticks from now.</summary>
    public static bool Sees(OverHorizonPicture picture, Vector3 at, double squareMetres, int ticksAhead = 0) =>
        picture.Coming && Sees(picture.Receiver, picture.LossDb!.Value, at, squareMetres, ticksAhead);

    /// <summary>How far along the middle of its view a receiver sees something this big now, in km, and the frequency it uses there; 0 for nowhere.</summary>
    public static (float Km, int KHz) Reach(WorldObject_PhobosRadarSite receiver, double squareMetres)
    {
        if (LossOf(receiver) is not { } loss) return (0f, 0);
        var rules = OverHorizonRulesDef.Current;
        Vector3 from = Find.WorldGrid.GetTileCenter(receiver.Tile);
        for (int deep = PatchesDeep - 1; deep >= 0; deep--)
        {
            OverHorizonPatch patch = Patch(receiver, PointAt(from, receiver.Facing + 0.1f, rules.nearestKm + (deep + 0.5f) * rules.patchKm), 0);
            if (patch.KHz > 0 && patch.MarginFor(squareMetres) >= loss) return (rules.nearestKm + (deep + 1) * rules.patchKm, patch.KHz);
        }
        return (0f, 0);
    }

    // ---- The way home ----

    /// <summary>The fastest way a receiver's picture comes to a home now, and its speed in bits a second.</summary>
    public static (RadarWayHome By, double Bps) WayHome(WorldObject_PhobosRadarSite receiver, Map home) => ways.Get((receiver.ID, home.uniqueID), _ => LookForWay(receiver, home));

    static (RadarWayHome By, double Bps) LookForWay(WorldObject_PhobosRadarSite receiver, Map home)
    {
        if (!receiver.Works) return (RadarWayHome.None, 0);
        (RadarWayHome By, double Bps) best = (RadarWayHome.None, 0);
        if (Backbone.Fastest(receiver, home.Parent)?.Worth is { } beam && beam > 0) best = (RadarWayHome.Microwave, beam);
        if (DataWays.SpeedBetween(receiver, home.Parent) is var data && data > best.Bps) best = (RadarWayHome.Data, data);
        // Radio 0.210.0: the power line it runs on carries its picture too.
        if (WireWays.SpeedBetween(receiver, home.Parent) is var wire && wire > best.Bps) best = (RadarWayHome.Wire, wire);
        if (best.By != RadarWayHome.None || receiver.Site.hfRadio is not { } set || SettlementRadios.EndFor(set) is not { } end) return best;
        // HF is slow and shuts its ears while it sends, so it is the way only where there is no other.
        double hf = HfMail.FromSet(new RelayNode(end, receiver.Tile, receiver.LabelCap, receiver, SiteMetres: RelayNode.SiteOf(receiver.Tile)), home);
        return hf > 0 ? (RadarWayHome.Hf, hf) : best;
    }

    /// <summary>Brings a home's list of these radars' pictures up to date: how each stands and how it comes. What each last held is kept.</summary>
    public static void Refresh(Map home, List<OverHorizonPicture> pictures)
    {
        var radio = RadioRulesDef.Current;
        pictures.RemoveAll(static picture => !sites.Contains(picture.Receiver));
        foreach (WorldObject_PhobosRadarSite site in sites)
        {
            if (site.Role != RadarSiteRole.Receiver || !site.Finished || !WorldPlaces.SameLayer(site.Tile, home.Tile)) continue;
            OverHorizonPicture? picture = pictures.Find(has => has.Receiver == site);
            if (picture == null) pictures.Add(picture = new OverHorizonPicture(site));
            picture.LossDb = LossOf(site);
            (picture.By, picture.Bps) = picture.LossDb == null ? (RadarWayHome.None, 0) : WayHome(site, home);
            if (picture.By == RadarWayHome.Hf) picture.LossDb += OverHorizonRulesDef.Current.homeByHfDb;
            picture.RefreshTicks = RadioMod.Settings.dataSpeed == DataSpeedChoice.Shannon ? PictureRule.RefreshTicks(radio.radarPictureKilobytes * 8000.0, picture.Bps, radio.radarPictureSlowestTicks) : 0;
            if (picture.Coming && Seen.Wants("radio.over-horizon-home", null, picture.By.ToString()))
                Seen.Note("radio.over-horizon-home", null, site.LabelCap + " to " + home.Parent.LabelCap, picture.By.ToString(),
                    new[] { new KeyValuePair<string, double>("bps", picture.Bps), new KeyValuePair<string, double>("everyTicks", picture.RefreshTicks) });
        }
    }

    // ---- Raids ----

    /// <summary>
    /// The longest warning these radars give of a raid coming in along a bearing, or null (OH6). It is seen now as far out as it can be, so many hours from landing, no farther than where it
    /// sets out; then it is followed in, hour by hour, against the sky of those hours, to know for how long it will be out of sight.
    /// </summary>
    public static OverHorizonWarning? Warn(IReadOnlyList<OverHorizonPicture> pictures, Map home, float bearing, double squareMetres, float fromKm)
    {
        if (pictures.Count == 0) return null;
        float speed = RadioRulesDef.Current.radarApproachKmPerGameHour;
        Vector3 at = Find.WorldGrid.GetTileCenter(home.Tile);
        for (int hours = Mathf.FloorToInt(Mathf.Min(OverHorizonRulesDef.Current.mostWarningHours, fromKm / speed)); hours > 0; hours--)
        {
            foreach (OverHorizonPicture first in pictures)
            {
                if (!Sees(first, PointAt(at, bearing, hours * speed), squareMetres)) continue;
                return new OverHorizonWarning(first.Receiver, OverHorizonRule.Follow(hours, hour =>
                {
                    Vector3 there = PointAt(at, bearing, hour * speed);
                    foreach (OverHorizonPicture picture in pictures)
                        if (Sees(picture, there, squareMetres, (hours - hour) * GenDate.TicksPerHour)) return true;
                    return false;
                }));
            }
        }
        return null;
    }

    // ---- In words ----

    static string Km(float km) => km.ToString("N0");

    static string Share(WorldObject_PhobosRadarSite site) => Mathf.Min(1f, site.Watts / site.Site.fullWatts).ToStringPercent();

    /// <summary>What a finished site does now, in words.</summary>
    public static string Doing(WorldObject_PhobosRadarSite site)
    {
        var rules = OverHorizonRulesDef.Current;
        NamedArgument least = rules.leastTilesApart.ToString("0.#").Named("LEAST"), most = rules.mostTilesApart.ToString("0.#").Named("MOST");
        if (site.Role == RadarSiteRole.Sender)
        {
            List<string> ears = ReceiversOf(site).Select(static receiver => (string)receiver.Label).ToList();
            return ears.Count == 0 ? "PhobosRadarSite_NoReceiver".Translate(least, most).Resolve()
                : "PhobosRadarSite_Sends".Translate(ears.ToCommaList(useAnd: true).Named("RECEIVER"), Share(site).Named("SHARE")).Resolve();
        }
        NamedArgument side = RadarWarning.CompassOf(site.Facing).Named("SIDE");
        if (SenderOf(site) is not { } sender) return "PhobosRadarSite_NoSender".Translate(least, most).Resolve();
        if (LossOf(site) == null) return "PhobosRadarSite_SenderSilent".Translate(sender.Label.Named("SENDER")).Resolve();
        if (RadarJobs.Instead(site) is { } instead) return instead;
        (float big, int kHz) = Reach(site, AirlinerSquareMetres);
        if (big <= 0f) return "PhobosRadarSite_Blind".Translate(side).Resolve();
        float raid = Reach(site, 10.0 * RadioRulesDef.Current.radarDropPodSquareMetres).Km;
        return (raid > 0f ? "PhobosRadarSite_Watches" : "PhobosRadarSite_WatchesBig").Translate(side, Km(rules.nearestKm).Named("NEAREST"), Km(big).Named("BIG"), Km(raid).Named("RAID"),
            (kHz / 1000f).ToString("0.#").Named("MHZ")).Resolve();
    }

    /// <summary>A big aircraft, as the record's tables take it.</summary>
    public const double AirlinerSquareMetres = 100.0;

    /// <summary>Which other half it works with, and how far off, or null.</summary>
    public static string? PartnerText(WorldObject_PhobosRadarSite site) => site.Role == RadarSiteRole.Receiver && SenderOf(site) is { } sender
        ? "PhobosRadarSite_Partner".Translate(sender.Label.Named("SENDER"), WorldPlaces.TilesApart(site.Tile, sender.Tile).ToString("0.#").Named("TILES"), Share(sender).Named("SHARE")).Resolve() : null;

    /// <summary>
    /// Which way a site looks, in degrees as a compass has them (Radio 0.552.0): a receiver's own bearing and the two edges of what it watches, whatever state
    /// it is in; a sender's is each of its receivers', as it lights up what they look at. Null for a sender with none.
    /// </summary>
    public static string? BearingText(WorldObject_PhobosRadarSite site)
    {
        double half = OverHorizonRulesDef.Current.quarterDegrees / 2.0;
        if (site.Role == RadarSiteRole.Receiver)
            return "PhobosRadarSite_Bearing".Translate(OverHorizonRule.BearingWords(site.Facing).Named("BEARING"), OverHorizonRule.BearingWords(site.Facing - half).Named("FROM"),
                OverHorizonRule.BearingWords(site.Facing + half).Named("TO")).Resolve();
        List<string> bearings = ReceiversOf(site).Select(static receiver => OverHorizonRule.BearingWords(receiver.Facing)).Distinct().ToList();
        return bearings.Count == 0 ? null : "PhobosRadarSite_BearingSends".Translate(bearings.ToCommaList(useAnd: true).Named("BEARING")).Resolve();
    }

    /// <summary>How a receiver's picture comes to each home, a line each.</summary>
    public static IEnumerable<string> HomeLines(WorldObject_PhobosRadarSite receiver)
    {
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || map.IsPocketMap || !WorldPlaces.SameLayer(map.Tile, receiver.Tile)) continue;
            NamedArgument home = map.Parent.LabelCap.Named("HOME");
            (RadarWayHome by, double bps) = WayHome(receiver, map);
            yield return by == RadarWayHome.None ? "PhobosRadarSite_NoWayHome".Translate(home).Resolve()
                : !MapComponent_PhobosRadar.For(map).HasWorkingConsole ? "PhobosRadarSite_NoConsole".Translate(home).Resolve()
                : ("PhobosRadarSite_Home" + by).Translate(home, RadioData.Speed(bps).Named("SPEED")).Resolve();
        }
    }

    /// <summary>What a site that has just been built on still wants, or does, in words.</summary>
    public static string NextStep(WorldObject_PhobosRadarSite site) => site.Silent ?? Doing(site);
}
