using System;
using System.Collections.Generic;
using Phobos.Framework.Persistence;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Emitters;

/// <summary>
/// One jammer, the one shape every jammer of ours and every tie-in's takes (GAT7 in docs/development/frameworks-to-gather-2026-12-06.md, slice 8
/// of the 6 Dec 2026 round): where it is, how far it blinds radar, whose it is, and the power it sends out across the radio bands. It replaces
/// D'thorga Framework's jam field and the radio's three jammer shapes (on a map, over the world, as radars meet it), which carried the same
/// figures in their own ways. The physics of each stays with what hears it: radars read <see cref="radius"/>, radios <see cref="radioWatts"/>.
/// <para>On a map it stands at <see cref="centre"/>; over the world map (an aircraft holding station or passing) at <see cref="tile"/>, at
/// <see cref="heightMetres"/> over the ground there, made by <see cref="Overhead"/>.</para>
/// </summary>
public readonly struct Jammer
{
    public readonly Vector3 centre;
    /// <summary>How far it blinds radar, in cells; 0 for a jammer of radios only.</summary>
    public readonly float radius;
    /// <summary>Whose it is: a jammer never blinds its own side's radar.</summary>
    public readonly Faction? faction;
    /// <summary>What it is (a vehicle, a building), for notes and the link sheet; may be null.</summary>
    public readonly Thing? source;
    /// <summary>Watts sent out across the radio bands; 0 for a jammer of radar only.</summary>
    public readonly float radioWatts;
    /// <summary>The frequencies, in MHz, that <see cref="radioWatts"/> is spread over; null for every band the radio knows.</summary>
    public readonly IReadOnlyList<FloatRange>? radioMHz;
    /// <summary>Over the world map: the tile it holds or passes over. Not valid for one on a map.</summary>
    public readonly PlanetTile tile;
    /// <summary>Over the world map: how high it flies above the tile's plain, in metres.</summary>
    public readonly double heightMetres;

    /// <summary>A jammer on a map.</summary>
    public Jammer(Vector3 centre, float radius, Faction? faction, Thing? source, float radioWatts = 0f, IReadOnlyList<FloatRange>? radioMHz = null)
    {
        this.centre = centre;
        this.radius = radius;
        this.faction = faction;
        this.source = source;
        this.radioWatts = radioWatts;
        this.radioMHz = radioMHz;
        tile = PlanetTile.Invalid;
        heightMetres = 0.0;
    }

    Jammer(PlanetTile tile, float radioWatts, IReadOnlyList<FloatRange>? radioMHz, double heightMetres, Thing? source)
    {
        centre = Vector3.zero;
        radius = 0f;
        faction = source?.Faction;
        this.source = source;
        this.radioWatts = radioWatts;
        this.radioMHz = radioMHz;
        this.tile = tile;
        this.heightMetres = heightMetres;
    }

    /// <summary>A jammer in flight over a world tile, at a height over its plain: it jams radios only.</summary>
    public static Jammer Overhead(PlanetTile tile, float radioWatts, IReadOnlyList<FloatRange>? radioMHz, double heightMetres, Thing? source) =>
        new(tile, radioWatts, radioMHz, heightMetres, source);
}

/// <summary>
/// Every jammer, from one list (GAT7, slice 8 of the 6 Dec 2026 round): anything that jams registers a source once, at start-up, and radars,
/// radios and vehicles all read the same list. Replaces three registrations (D'thorga Framework's jam fields; the radio's jammers, on a map and
/// over the world; the radar's jam fields), which each listed the same jammers again.
/// <para>A map's jammers are read again from every source at most once a second of game time, as the jam fields were, and never saved; maps
/// that have closed are let go. Over the world map, every source is read whenever asked: the radio asks at most every
/// <c>worldJammerRefreshTicks</c> of its rules. A source that throws is left out until the next start.</para>
/// </summary>
public static class Jammers
{
    /// <summary>How long a map's list is kept, in ticks: a second of game time.</summary>
    public const int RefreshTicks = 60;

    static readonly List<Func<Map, IEnumerable<Jammer>>> sources = new();
    static readonly List<Func<IEnumerable<Jammer>>> worldSources = new();
    static readonly Dictionary<Map, (int tick, List<Jammer> jammers)> byMap = new();
    static readonly PerGame game = new(() => byMap.Clear());

    /// <summary>Registers a source of jammers on maps: called with a map, it lists the jammers there now. Call once, at start-up.</summary>
    public static void Register(Func<Map, IEnumerable<Jammer>> source)
    {
        if (source != null && !sources.Contains(source)) sources.Add(source);
    }

    /// <summary>Registers a source of jammers in flight on the world map (an aircraft with a pod switched on). Call once, at start-up.</summary>
    public static void RegisterWorld(Func<IEnumerable<Jammer>> source)
    {
        if (source != null && !worldSources.Contains(source)) worldSources.Add(source);
    }

    /// <summary>Whether any jammer could be on a map: false while nothing has registered, which costs every reader nothing.</summary>
    public static bool Any => sources.Count > 0;

    /// <summary>Whether any jammer could be over the world map.</summary>
    public static bool AnyOverhead => worldSources.Count > 0;

    /// <summary>The jammers on this map now, read again at most once a second.</summary>
    public static IReadOnlyList<Jammer> On(Map map)
    {
        game.Check();
        int now = Find.TickManager.TicksGame;
        if (byMap.TryGetValue(map, out (int tick, List<Jammer> jammers) cached) && now - cached.tick < RefreshTicks && now >= cached.tick) return cached.jammers;
        var jammers = new List<Jammer>();
        for (int i = 0; i < sources.Count; i++)
        {
            try
            {
                jammers.AddRange(sources[i](map));
            }
            catch (Exception e)
            {
                FrameworkMod.Logger.Warn("A jammer's source could not be read and is left out until the next start: " + e.Message);
                sources.RemoveAt(i);
                i--;
            }
        }
        if (byMap.Count > 0) PruneClosed();
        byMap[map] = (now, jammers);
        return jammers;
    }

    /// <summary>Every jammer in flight over the world map now, from every source, into <paramref name="into"/>.</summary>
    public static void Overhead(List<Jammer> into)
    {
        for (int i = 0; i < worldSources.Count; i++)
        {
            try
            {
                into.AddRange(worldSources[i]());
            }
            catch (Exception e)
            {
                FrameworkMod.Logger.Warn("A jammer over the world map could not be read and is left out until the next start: " + e.Message);
                worldSources.RemoveAt(i);
                i--;
            }
        }
    }

    /// <summary>Maps that have closed are let go (fault-read 25 Nov 2026, D5, as the jam fields did).</summary>
    static void PruneClosed()
    {
        List<Map>? gone = null;
        foreach (Map key in byMap.Keys)
            if (key.Disposed || !Find.Maps.Contains(key)) (gone ??= new List<Map>()).Add(key);
        if (gone == null) return;
        foreach (Map key in gone) byMap.Remove(key);
    }
}
