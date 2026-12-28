using System;
using System.Collections.Generic;
using Phobos.Framework.Persistence;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Emitters;

/// <summary>What an emitter does (GAT5): one or more of these.</summary>
[Flags]
public enum EmitterUse
{
    None = 0,
    /// <summary>A radio that talks.</summary>
    Talks = 1,
    /// <summary>A radar: it sends out and listens for its own echo.</summary>
    Radar = 2,
    /// <summary>A jammer: it sends out noise to drown others.</summary>
    Jams = 4,
    /// <summary>It only listens (a direction finder, a warning receiver).</summary>
    Listens = 8,
}

/// <summary>
/// Anything that transmits or senses, in one shape (GAT5 in docs/development/frameworks-to-gather-2026-12-06.md, slice 9 of the 6 Dec 2026
/// round; GAT7, slice 8, gave the jammers this one shape first): where it is, whose, what it does, the frequencies it works over, the watts
/// it sends out there, its antenna's gain, and whether it is on or on standby. Vehicles, buildings, world sites and other authors' things all
/// register the same way (<see cref="EmitterList"/>); the physics stays with what reads it: radars read a jammer's <see cref="jamRadius"/>,
/// radios its <see cref="watts"/>.
/// <para>On a map it stands at <see cref="centre"/>; over the world map (an aircraft holding station or passing) at <see cref="tile"/>, at
/// <see cref="heightMetres"/> over the ground there.</para>
/// <para>The jammers were its first users: the Busbar's mast, the Prowler's pods and the radio jamming pod. Carried radars followed (RMV9 in
/// docs/development/radar-on-the-move.md), then the radars that are buildings (<see cref="SendingBuildings"/>).</para>
/// </summary>
public readonly struct Emitter
{
    public readonly Vector3 centre;
    /// <summary>Over the world map: the tile it holds or passes over. Not valid for one on a map.</summary>
    public readonly PlanetTile tile;
    /// <summary>Over the world map: how high it flies above the tile's plain, in metres.</summary>
    public readonly double heightMetres;
    /// <summary>Whose it is: a jammer never blinds its own side's radar.</summary>
    public readonly Faction? faction;
    /// <summary>What it is (a vehicle, a building), for notes and the link sheet; may be null.</summary>
    public readonly Thing? source;
    public readonly EmitterUse use;
    /// <summary>For a jammer: how far it blinds radar, in cells; 0 for a jammer of radios only.</summary>
    public readonly float jamRadius;
    /// <summary>The watts it sends out over <see cref="mhz"/>, from its antenna; for a jammer, across the radio bands (0 for one of radar only).</summary>
    public readonly float watts;
    /// <summary>The frequencies it works over, in MHz; null for every band the radio knows.</summary>
    public readonly IReadOnlyList<FloatRange>? mhz;
    /// <summary>Its antenna's gain toward whoever hears it, in dBi; 0 for one that sends alike every way.</summary>
    public readonly float gainDbi;
    /// <summary>Whether it is sending (or listening) now; false on standby.</summary>
    public readonly bool on;
    /// <summary>Whether what hunts by its signal leaves it be (<see cref="Spared"/>).</summary>
    public readonly bool spared;

    public Emitter(Vector3 centre, PlanetTile tile, double heightMetres, Faction? faction, Thing? source, EmitterUse use, float jamRadius, float watts,
        IReadOnlyList<FloatRange>? mhz, float gainDbi, bool on) : this(centre, tile, heightMetres, faction, source, use, jamRadius, watts, mhz, gainDbi, on, false) { }

    Emitter(Vector3 centre, PlanetTile tile, double heightMetres, Faction? faction, Thing? source, EmitterUse use, float jamRadius, float watts,
        IReadOnlyList<FloatRange>? mhz, float gainDbi, bool on, bool spared)
    {
        this.spared = spared;
        this.centre = centre;
        this.tile = tile;
        this.heightMetres = heightMetres;
        this.faction = faction;
        this.source = source;
        this.use = use;
        this.jamRadius = jamRadius;
        this.watts = watts;
        this.mhz = mhz;
        this.gainDbi = gainDbi;
        this.on = on;
    }

    /// <summary>A jammer on a map, switched on, sending alike every way: its radar reach in cells, and the watts it sends across these radio frequencies.</summary>
    public static Emitter Jammer(Vector3 centre, float jamRadius, Faction? faction, Thing? source, float radioWatts = 0f, IReadOnlyList<FloatRange>? radioMHz = null) =>
        new(centre, PlanetTile.Invalid, 0.0, faction, source, EmitterUse.Jams, jamRadius, radioWatts, radioMHz, 0f, true);

    /// <summary>A jammer in flight over a world tile, at a height over its plain, switched on: it jams radios only.</summary>
    public static Emitter JammerOverhead(PlanetTile tile, float radioWatts, IReadOnlyList<FloatRange>? radioMHz, double heightMetres, Thing? source) =>
        new(Vector3.zero, tile, heightMetres, source?.Faction, source, EmitterUse.Jams, 0f, radioWatts, radioMHz, 0f, true);

    /// <summary>Whether it is a jammer switched on.</summary>
    public bool Jams => on && (use & EmitterUse.Jams) != 0;

    /// <summary>The same, left alone by whatever goes for a thing by its signal, or not (Framework 0.944.0; RD18): the player's radars, while the setting that
    /// lets enemies hunt them is off. It is still sent, and heard by who listens.</summary>
    public Emitter Spared(bool spared) => new(centre, tile, heightMetres, faction, source, use, jamRadius, watts, mhz, gainDbi, on, spared);
}

/// <summary>
/// Every emitter, from one list (GAT5 and GAT7, slices 8 and 9 of the 6 Dec 2026 round): anything that transmits or senses registers a source
/// once, at start-up, and radars, radios and vehicles all read the same list, each taking what concerns it (the jammers, for now). It replaced
/// three registrations of jammers (D'thorga Framework's jam fields; the radio's jammers, on a map and over the world; the radar's jam fields),
/// which each listed the same jammers again.
/// <para>A map's emitters are read again from every source at most once a second of game time, as the jam fields were, and never saved; maps
/// that have closed are let go. What knows that it changed says so (<see cref="Changed"/>), and is read afresh at the next ask. Over the world map, every source is read whenever asked: the radio asks at most every
/// <c>worldJammerRefreshTicks</c> of its rules. A source that throws is left out until the next start.</para>
/// </summary>
public static class EmitterList
{
    /// <summary>How long a map's list is kept, in ticks: a second of game time.</summary>
    public const int RefreshTicks = 60;

    static readonly List<Func<Map, IEnumerable<Emitter>>> sources = new();
    static readonly List<Func<IEnumerable<Emitter>>> worldSources = new();
    static readonly Dictionary<Map, (int tick, List<Emitter> emitters)> byMap = new();
    static readonly PerGame game = new(() => byMap.Clear());

    /// <summary>Registers a source of emitters on maps: called with a map, it lists the emitters there now. Call once, at start-up.</summary>
    public static void Register(Func<Map, IEnumerable<Emitter>> source)
    {
        if (source != null && !sources.Contains(source)) sources.Add(source);
    }

    /// <summary>Registers a source of emitters in flight on the world map (an aircraft with a pod switched on). Call once, at start-up.</summary>
    public static void RegisterWorld(Func<IEnumerable<Emitter>> source)
    {
        if (source != null && !worldSources.Contains(source)) worldSources.Add(source);
    }

    /// <summary>Whether any emitter could be on a map: false while nothing has registered, which costs every reader nothing.</summary>
    public static bool Any => sources.Count > 0;

    /// <summary>Whether any emitter could be over the world map.</summary>
    public static bool AnyOverhead => worldSources.Count > 0;

    /// <summary>The emitters on this map now, read again at most once a second.</summary>
    public static IReadOnlyList<Emitter> On(Map map)
    {
        game.Check();
        int now = Find.TickManager.TicksGame;
        if (byMap.TryGetValue(map, out (int tick, List<Emitter> emitters) cached) && now - cached.tick < RefreshTicks && now >= cached.tick) return cached.emitters;
        // Framework 0.548.1: a source that asks for this list while it is being read gets nothing, said once, rather than a loop that
        // overflows the stack and closes the game (a built-in radar did, on loading a save, 8 Dec 2026).
        if (reading)
        {
            if (!loopSaid) FrameworkMod.Logger.Warn("An emitter's source asked for the emitter list while it was being read; it got none.\n" + System.Environment.StackTrace);
            loopSaid = true;
            return Array.Empty<Emitter>();
        }
        reading = true;
        try
        {
            return Read(map, now);
        }
        finally
        {
            reading = false;
        }
    }

    /// <summary>What a map's emitters send has changed (Framework 0.944.0): the list kept for it is let go, so whoever asks next reads it afresh. It reads nothing itself.</summary>
    public static void Changed(Map? map)
    {
        if (map != null) byMap.Remove(map);
    }

    static bool reading, loopSaid;

    static List<Emitter> Read(Map map, int now)
    {
        var emitters = new List<Emitter>();
        for (int i = 0; i < sources.Count; i++)
        {
            try
            {
                emitters.AddRange(sources[i](map));
            }
            catch (Exception e)
            {
                FrameworkMod.Logger.Warn("An emitter's source could not be read and is left out until the next start: " + e.Message);
                sources.RemoveAt(i);
                i--;
            }
        }
        if (byMap.Count > 0) PruneClosed();
        byMap[map] = (now, emitters);
        return emitters;
    }

    /// <summary>Every emitter in flight over the world map now, from every source, into <paramref name="into"/>.</summary>
    public static void Overhead(List<Emitter> into)
    {
        for (int i = 0; i < worldSources.Count; i++)
        {
            try
            {
                into.AddRange(worldSources[i]());
            }
            catch (Exception e)
            {
                FrameworkMod.Logger.Warn("An emitter over the world map could not be read and is left out until the next start: " + e.Message);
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
