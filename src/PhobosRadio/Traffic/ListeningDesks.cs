using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.Radio.Work;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>
/// What a station's intercept desk is set to listen for (Radio 0.610.0; docs/development/signals-intelligence-desk.md, SI6): kept with the station, changed only through
/// <see cref="ListeningDesks"/>. Everything off as built.
/// </summary>
public sealed class ListeningPlan
{
    public bool on;
    /// <summary>The band's defName; empty for all of them in turn.</summary>
    public string band = "";
    /// <summary>The net word of the calls to write down; empty for every sort.</summary>
    public string word = "";
    /// <summary>The net followed from band to band (the owner's card si-desk-follow); none while its word is empty.</summary>
    public int followFaction = -1, followOther = -1;
    public string followWord = "";
    /// <summary>The hours of the day it is manned; alike for the whole day.</summary>
    public int from, to;

    public TrafficNet? Follows => followWord.Length > 0 ? new TrafficNet(followFaction, followOther, followWord) : null;

    /// <summary>Called by the station that keeps it, among its own.</summary>
    public void Expose()
    {
        Scribe_Values.Look(ref on, "PhobosListening_On");
        Scribe_Values.Look(ref band, "PhobosListening_Band", "");
        Scribe_Values.Look(ref word, "PhobosListening_Word", "");
        Scribe_Values.Look(ref followFaction, "PhobosListening_FollowFaction", -1);
        Scribe_Values.Look(ref followOther, "PhobosListening_FollowOther", -1);
        Scribe_Values.Look(ref followWord, "PhobosListening_FollowWord", "");
        Scribe_Values.Look(ref from, "PhobosListening_From");
        Scribe_Values.Look(ref to, "PhobosListening_To");
        band ??= "";
        word ??= "";
        followWord ??= "";
    }
}

/// <summary>Whoever sits at a station and listens to the bands: on the listening watch, or for the fun of it.</summary>
public interface IBandListener
{
    /// <summary>The station they listen at, once they sit there; null on the way.</summary>
    Thing? ListeningAt { get; }
    /// <summary>For the fun of it: every band in turn, whatever the desk is set to.</summary>
    bool ForFun { get; }
}

/// <summary>A place somebody listens to shortwave from now: the station, who sits there (nobody where its subpersona does), what they take down, and how that is written in the record of hours.</summary>
internal readonly record struct ManningDesk(CompRadio Station, Pawn? Who, List<RelayNode> Nodes, Func<TrafficMessage, bool> Takes, string Covers);

/// <summary>
/// The intercept desk (Radio 0.610.0; docs/development/signals-intelligence-desk.md, SI6): an upgrade of a radio desk that works shortwave, with a second receiver of its own, and the listening
/// watch that is kept at it. Somebody sits one band, or all of them in turn, or follows one net from band to band, and what they make out is written down as every ear's is
/// (<see cref="Ears"/>). Nobody is refused for want of somebody at the desk: whoever does Radio watch goes there by themselves in the hours it is set for. A subpersona keeps it alone.
/// <para>Cost: with each look of the ears, a walk of a home's colonists; the antennas of each desk that is manned.</para>
/// </summary>
public static class ListeningDesks
{
    /// <summary>How long somebody going through all the bands stays on each, in ticks: one look of the ears, six minutes.</summary>
    public const int ScanDwellTicks = Ears.LookTicks;

    public static bool Has(CompRadio station) => RadioUpgrades.Figure(station.parent, RadioUpgrades.InterceptDesk, 0f) >= 1f;

    static HashSet<BandDef>? spoken;

    /// <summary>The shortwave bands somebody talks on: every one but a broadcast's own.</summary>
    static bool Spoken(BandDef band)
    {
        if (spoken == null)
        {
            spoken = new HashSet<BandDef>();
            foreach (PhobosTrafficKindDef kind in DefDatabase<PhobosTrafficKindDef>.AllDefsListForReading) spoken.UnionWith(kind.alsoOn);
        }
        return band.path == BandPath.Hf && !band.skyOnly && (spoken.Contains(band) || !PhobosTrafficRulesDef.Current.notOrdinary.Contains(band));
    }

    /// <summary>The station's antennas as ends on the world, those that work shortwave.</summary>
    internal static List<RelayNode> NodesOf(CompRadio station)
    {
        Map map = station.parent.Map;
        var nodes = new List<RelayNode>();
        foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
            if (end.Bands.Any(Spoken)) nodes.Add(new RelayNode(end, map.Tile, map.Parent.LabelCap, map, SiteMetres: RelayNode.SiteOf(map.Tile)));
        return nodes;
    }

    /// <summary>The shortwave bands these antennas hear, the lowest first.</summary>
    internal static List<BandDef> BandsOf(List<RelayNode> nodes)
    {
        var bands = new List<BandDef>();
        foreach (RelayNode node in nodes)
            foreach (BandDef band in node.End.Bands)
                if (Spoken(band) && !bands.Contains(band)) bands.Add(band);
        bands.Sort(static (a, b) => a.lowMHz.CompareTo(b.lowMHz));
        return bands;
    }

    /// <summary>Whether the watch wants somebody at this desk now: it is on, within its hours, and the desk works with a shortwave antenna.</summary>
    public static bool Wanted(CompRadio station) => station.Listening.on && Has(station) && RadioFlare.Works(station.parent)
        && NetReadingRule.InHours(HfForecast.LocalHour(station.parent.Map), station.Listening.from, station.Listening.to) && NodesOf(station).Count > 0;

    /// <summary>Every desk of a home where somebody listens to shortwave now.</summary>
    internal static List<ManningDesk> Manned(Map map, int now)
    {
        var manned = new List<ManningDesk>();
        IReadOnlyList<CompRadio> stations = RadioNet.For(map).Stations;
        if (stations.Count == 0) return manned;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            if (pawn.jobs?.curDriver is IBandListener { ListeningAt: { } desk } sits && desk.TryGetComp<CompRadio>() is { } station && !manned.Exists(one => one.Station == station))
                Add(station, pawn, sits.ForFun, now, manned);
        // A subpersona keeps the watch by itself, as it does the radio watch.
        foreach (CompRadio station in stations)
            if (RadioUpgrades.Figure(station.parent, RadioUpgrades.SubpersonaOperator, 0f) >= 1f && !manned.Exists(one => one.Station == station) && station.parent.Map == map && Wanted(station))
                Add(station, null, false, now, manned);
        return manned;
    }

    static void Add(CompRadio station, Pawn? who, bool forFun, int now, List<ManningDesk> manned)
    {
        List<RelayNode> nodes = NodesOf(station);
        List<BandDef> bands = BandsOf(nodes);
        if (bands.Count == 0) return;
        ListeningPlan plan = station.Listening;
        string word = forFun ? "" : plan.word;
        if (!forFun && plan.Follows is { } net)
        {
            manned.Add(new ManningDesk(station, who, nodes, message => message.Band.path == BandPath.Hf && Intercepts.NetOf(message) == net, NetReadingRule.OneNet(net)));
            return;
        }
        if (!forFun && plan.band.Length > 0 && bands.Find(band => band.defName == plan.band) is { } one)
        {
            manned.Add(new ManningDesk(station, who, nodes, message => message.Band == one && (word.Length == 0 || message.Kind.net == word), NetReadingRule.BandAndWord(one.defName, word)));
            return;
        }
        BandDef On(int tick) => bands[NetReadingRule.ScanAt(tick, bands.Count, ScanDwellTicks, Ears.LookAt)];
        manned.Add(new ManningDesk(station, who, nodes, message => message.Band == On(message.Tick) && (word.Length == 0 || message.Kind.net == word),
            NetReadingRule.BandAndWord(On(now - 1).defName, word)));
    }

    // ---- What the player sets, one line each ----

    public static void SetOn(CompRadio station, bool on) => station.Listening.on = on;

    public static void SetBand(CompRadio station, string band)
    {
        station.Listening.band = band;
        Unfollow(station);
    }

    public static void SetWord(CompRadio station, string word)
    {
        station.Listening.word = word;
        Unfollow(station);
    }

    public static void SetHours(CompRadio station, int from, int to) => (station.Listening.from, station.Listening.to) = (from, to);

    /// <summary>Follows one net from band to band; asked for of a net that has been heard.</summary>
    public static void Follow(CompRadio station, TrafficNet net)
    {
        ListeningPlan plan = station.Listening;
        (plan.followFaction, plan.followOther, plan.followWord, plan.on) = (net.Faction, net.Other, net.Word, true);
        if (Seen.Wants("radio.net-followed", station.parent)) Seen.Note("radio.net-followed", station.parent, Intercepts.NetName(net));
    }

    public static void Unfollow(CompRadio station)
    {
        ListeningPlan plan = station.Listening;
        (plan.followFaction, plan.followOther, plan.followWord) = (-1, -1, "");
    }
}
