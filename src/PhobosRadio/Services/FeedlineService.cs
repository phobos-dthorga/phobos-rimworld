using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Phobos.Framework;
using PipeSystem;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One run of one coax type: how many metres of it, and its loss law.</summary>
public readonly record struct FeedSegment(float Metres, RadioCoaxExtension Coax)
{
    public float LossDb(BandDef band) => (float)Physics.Coax.LossDb(Metres, Coax.lossDbPer100m, Coax.referenceMHz, band.CoaxMHz);
}

/// <summary>
/// The cable between a station and one antenna: its coax by type, and the amplifiers the path passes through on the way (Radio 0.5.0).
/// An amplifier on a branch of the net, off the path, is not in it.
/// </summary>
public sealed class FeedPath
{
    public static readonly FeedPath None = new(new List<FeedSegment>(), new List<CompAmplifier>(), new List<FeedCell>());

    public List<FeedSegment> Segments { get; }
    public List<CompAmplifier> Amplifiers { get; }
    /// <summary>The run's cells in order from the station to the antenna, each coax or an amplifier (Radio 0.6.0: the coax tint).</summary>
    public List<FeedCell> Cells { get; }

    public FeedPath(List<FeedSegment> segments, List<CompAmplifier> amplifiers, List<FeedCell> cells)
    {
        Segments = segments;
        Amplifiers = amplifiers;
        Cells = cells;
    }
}

/// <summary>One cell of a cable run: its coax, or the amplifier standing in it.</summary>
public readonly record struct FeedCell(IntVec3 Cell, RadioCoaxExtension? Coax, CompAmplifier? Amplifier);

/// <summary>
/// Walks a Vanilla Expanded Framework pipe net as a cable run. VEF keeps a net when a connector joins it and rebuilds it when
/// one leaves, so a cached route is keyed on the net, its size and the metres a cell stands for. A better cable laid over an old one takes
/// the old one out first, so the net is rebuilt and the routes with it.
/// </summary>
public static class FeedlineService
{
    private static readonly RadioCoaxExtension DefaultCoax = new();
    // Weak on the net: a net holds its whole map, and neither a load nor a rebuilt net may keep one alive here.
    private static readonly ConditionalWeakTable<PipeNet, Dictionary<(Thing from, Thing to, float metresPerCell, int connectors), FeedPath?>> cache = new();
    private static readonly Queue<IntVec3> queue = new();
    private static readonly Dictionary<IntVec3, int> seen = new();

    public static List<CompAntenna> AntennasOn(CompResource port)
    {
        var result = new List<CompAntenna>();
        if (port.PipeNet == null) return result;
        foreach (var connector in port.PipeNet.connectors)
        {
            var antenna = connector.parent.DefComp<CompAntenna>();
            if (antenna is { Fitted: true }) result.Add(antenna);
        }
        return result;
    }

    public static CompRadio? StationOn(CompResource port)
    {
        if (port.PipeNet == null) return null;
        foreach (var connector in port.PipeNet.connectors)
        {
            var radio = connector.parent.TryGetComp<CompRadio>();
            if (radio != null && radio.Props.isStation) return radio;
        }
        return null;
    }

    /// <summary>
    /// What gear at a station's antennas draws up its coax, in watts (Radio 0.194.0): a cooler's, an array's computer's. As the cable brings the power, such an antenna
    /// needs no conduit. Of several stations on one cable the first that works pays for all of it.
    /// </summary>
    public static float CoaxWatts(CompRadio station)
    {
        if (station.parent.GetComp<CompFeedlinePort>() is not { PipeNet: { } net } port) return 0f;
        float watts = 0f;
        foreach (CompAntenna antenna in AntennasOn(port)) watts += RadioUpgrades.Figure(antenna.parent, RadioUpgrades.ExtraWatts, 0f);
        if (watts <= 0f) return 0f;
        foreach (var connector in net.connectors)
            if (connector.parent.TryGetComp<CompRadio>() is { Props.isStation: true } other && (other == station || RadioFlare.Works(other.parent))) return other == station ? watts : 0f;
        return 0f;
    }

    /// <summary>Whether this amplifier stands in the cable from the station to any antenna on its coax (Radio 0.137.0): the cable is the
    /// shortest way, so an amplifier on a longer loop is never in it. Reads the kept routes.</summary>
    public static bool Carries(CompAmplifier amplifier, CompRadio station)
    {
        if (station.parent.TryGetComp<CompFeedlinePort>() is not { PipeNet: { } net } port) return false;
        foreach (var antenna in AntennasOn(port))
            if (antenna.parent.Spawned && Path(net, station.parent, antenna.parent, RadioMod.Settings.metresPerCell) is { } path && path.Amplifiers.Contains(amplifier))
                return true;
        return false;
    }

    /// <summary>
    /// The cable between two things on the same net, or null when no cable path joins them: its coax as segments and the
    /// amplifiers on the way. Breadth-first over the net's cells, cardinal steps; endpoint footprints cost nothing. Kept per net
    /// until a connector joins or leaves it; whether an amplifier is powered is read by its caller, never kept here.
    /// </summary>
    public static FeedPath? Path(PipeNet net, Thing from, Thing to, float metresPerCell)
    {
        var routes = cache.GetOrCreateValue(net);
        var key = (from, to, metresPerCell, net.connectors.Count);
        if (routes.TryGetValue(key, out var cached)) return cached;
        var path = Trace(net, from, to, metresPerCell);
        routes[key] = path;
        if (routes.Count > 256) routes.Clear();
        return path;
    }

    public static float LossDb(List<FeedSegment>? segments, BandDef band)
    {
        if (segments == null) return 0f;
        var total = 0f;
        foreach (var segment in segments) total += segment.LossDb(band);
        return total;
    }

    private static FeedPath? Trace(PipeNet net, Thing from, Thing to, float metresPerCell)
    {
        var map = net.map;
        var grid = net.networkGrid;
        var fromCells = from.OccupiedRect();
        var toCells = to.OccupiedRect();
        queue.Clear();
        seen.Clear();
        foreach (var cell in fromCells)
        {
            queue.Enqueue(cell);
            seen[cell] = -1;
        }
        var parentOf = new Dictionary<IntVec3, IntVec3>();
        IntVec3? reached = null;
        while (queue.Count > 0 && reached == null)
        {
            var cell = queue.Dequeue();
            foreach (var step in GenAdj.CardinalDirections)
            {
                var next = cell + step;
                if (seen.ContainsKey(next) || !next.InBounds(map) || !grid[next]) continue;
                seen[next] = 0;
                parentOf[next] = cell;
                if (toCells.Contains(next)) { reached = next; break; }
                queue.Enqueue(next);
            }
        }
        if (reached == null) return null;

        // Walk back, counting coax cells by type and noting each amplifier the path passes through; endpoint cells are not coax.
        var metresByCoax = new Dictionary<RadioCoaxExtension, float>();
        var amplifiers = new List<CompAmplifier>();
        var cells = new List<FeedCell>();
        var current = reached.Value;
        while (parentOf.TryGetValue(current, out var previous))
        {
            if (!fromCells.Contains(current) && !toCells.Contains(current))
            {
                var amplifier = AmplifierAt(map, current);
                if (amplifier != null)
                {
                    if (!amplifiers.Contains(amplifier)) amplifiers.Add(amplifier);
                    cells.Add(new FeedCell(current, null, amplifier));
                }
                else
                {
                    var coax = CoaxAt(map, current, net.def) ?? DefaultCoax;
                    metresByCoax[coax] = (metresByCoax.TryGetValue(coax, out var m) ? m : 0f) + metresPerCell;
                    cells.Add(new FeedCell(current, coax, null));
                }
            }
            current = previous;
        }
        var segments = new List<FeedSegment>();
        foreach (var pair in metresByCoax) segments.Add(new FeedSegment(pair.Value, pair.Key));
        cells.Reverse();    // walked back from the antenna; kept from the station out
        return new FeedPath(segments, amplifiers, cells);
    }

    private static CompAmplifier? AmplifierAt(Map map, IntVec3 cell)
    {
        foreach (var thing in cell.GetThingList(map))
        {
            if (thing.TryGetComp<CompAmplifier>() is { } amplifier) return amplifier;
        }
        return null;
    }

    private static RadioCoaxExtension? CoaxAt(Map map, IntVec3 cell, PipeNetDef net)
    {
        foreach (var thing in cell.GetThingList(map))
        {
            if (net.pipeDefs != null && net.pipeDefs.Contains(thing.def))
            {
                return thing.def.GetModExtension<RadioCoaxExtension>();
            }
        }
        return null;
    }
}
