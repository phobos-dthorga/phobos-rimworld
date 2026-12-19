using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Where a radar's contact is on the globe, and how a place on the globe looks from a home.</summary>
public static class RadarPlaces
{
    /// <summary>The bearing from one place on the globe to another, degrees clockwise from north, and how many tiles away it is.</summary>
    public static (float Bearing, float Tiles) From(Vector3 home, Vector3 at)
    {
        WorldGrid grid = Find.WorldGrid;
        float tiles = WorldPlaces.TilesOfAngle(GenMath.SphericalDistance(home.normalized, at.normalized));
        return (tiles < 0.01f ? 0f : grid.GetHeadingFromTo(home, at), tiles);
    }

    /// <summary>The best place known for a contact.</summary>
    public static Vector3 Of(RadarContact contact, Map home) => Of(contact, home.Tile);

    /// <summary>The same, seen from a tile (Radio 0.257.0: a vehicle's own radar sees from where the vehicle is).</summary>
    public static Vector3 Of(RadarContact contact, PlanetTile from)
    {
        if (contact.At is { } exact) return exact;
        if (contact is { AgeTicks: 0, Rough: false, Key: WorldObject { Destroyed: false } thing }) return thing.DrawPos;
        Vector3 centre = Find.WorldGrid.GetTileCenter(from);
        return contact.Tile.Valid ? Find.WorldGrid.GetTileCenter(contact.Tile) : OverHorizon.PointAt(centre, contact.BearingDegrees, (float)(contact.RangeMetres / 1000.0));
    }

    public static GlobePoint Point(Vector3 at) => new GlobePoint(at.x, at.y, at.z).Unit;

    public static Vector3 Vector(GlobePoint at, float radius) => new Vector3((float)at.X, (float)at.Y, (float)at.Z) * radius;
}

/// <summary>A piece of a contact's trail: from where to where, on the globe, and how old it is: 0 for just now, 1 where it has faded away.</summary>
public readonly record struct RadarTrail(RadarIdentity Identity, Vector3 From, Vector3 To, float Age);

/// <summary>One thing a home's radars have followed: what it was, and its way as far as they saw it.</summary>
public sealed class RadarTrack
{
    public string key = "";
    public RadarContactKind kind;
    public RadarIdentity identity;
    public string label = "";
    /// <summary>The regular flight it was one of; 0 for none.</summary>
    public int route;
    public int first, last;
    public float nearestKm = float.MaxValue;
    /// <summary>It was seen to vanish: something met it.</summary>
    public bool burst;
    /// <summary>Its way over the last day; empty for what is older.</summary>
    public TrackLine line = new();

    public string Write() => string.Join("|", key, kind, identity, Text(route), Text(first), Text(last), Text((int)Mathf.Min(nearestKm, 99999f)), burst ? "x" : "", line.Write(), label);

    static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);

    public static RadarTrack? Read(string? text)
    {
        string[] parts = (text ?? "").Split(new[] { '|' }, 10);
        if (parts.Length != 10 || !Enum.TryParse(parts[1], out RadarContactKind kind) || !Enum.TryParse(parts[2], out RadarIdentity identity) || !int.TryParse(parts[3], out int route)
            || !int.TryParse(parts[4], out int first) || !int.TryParse(parts[5], out int last) || !int.TryParse(parts[6], out int nearest)) return null;
        return new RadarTrack { key = parts[0], kind = kind, identity = identity, route = route, first = first, last = last, nearestKm = nearest, burst = parts[7] == "x", line = TrackLine.Read(parts[8]), label = parts[9] };
    }
}

/// <summary>
/// What a home's radars have seen (Radio 0.213.0; docs/development/history-views.md, HV1 and HV2; the owner's card of 5 Dec 2026, "Trails and rewind"): each contact's way over the last day, and for fifteen
/// days that it was there at all. Only what was seen is kept: a gap is a gap. Saved, a short line for each.
/// <para>Cost: a look at the home's own picture every 250 ticks while a radar works there, every 60 while something fast is up. The picture is the scope's own and is worked out once for both. A flight
/// straight across is two points, however often it is looked at.</para>
/// </summary>
public sealed class RadarTracks : MapComponent
{
    public const int StripDays = 15;

    /// <summary>How far back the picture can be wound.</summary>
    public const int RewindTicks = GenDate.TicksPerDay;

    /// <summary>How long a trail is, and in how many pieces it fades (authored).</summary>
    /// <summary>How long a lost contact is remembered (shared since UA2 with a vehicle's own picture).</summary>
    public const int TrailTicks = GenDate.TicksPerHour * 3;
    const int TrailPieces = 8;

    /// <summary>Unseen for longer than this, and a track has a gap; for longer than that, and it is another track (authored).</summary>
    const int GapTicks = 750, AnotherTicks = GenDate.TicksPerHour * 2;

    /// <summary>The most kept for one home: the oldest go first (authored).</summary>
    const int Most = 500;

    const int LookTicks = GenTicks.TickRareInterval, FastTicks = 60, LongestTicks = GenDate.TicksPerHour * 2;

    List<RadarTrack> tracks = new();
    readonly Dictionary<string, RadarTrack> newest = new();
    int next;

    public RadarTracks(Map map) : base(map) { }

    public static RadarTracks? Of(Map map) => map.GetComponent<RadarTracks>();

    /// <summary>Oldest first.</summary>
    public IReadOnlyList<RadarTrack> Tracks => tracks;

    /// <summary>Goes up whenever a look changed anything, so that whoever lays it out does so only then.</summary>
    public int Version { get; private set; }

    public override void MapComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now < next && next - now <= GenDate.TicksPerHour) return;
        if (!map.IsPlayerHome)
        {
            next = now + GenDate.TicksPerHour;
            return;
        }
        next = now + (GameComponent_PhobosSky.Current?.AnythingFast == true ? FastTicks : LookTicks);
        MapComponent_PhobosRadar picture = MapComponent_PhobosRadar.For(map);
        if (picture.AnyPicture) Look(picture, now);
        else if (tracks.Count > 0) Forget(now);
    }

    void Look(MapComponent_PhobosRadar picture, int now)
    {
        foreach (RadarContact contact in picture.Contacts())
        {
            string key = KeyOf(contact.Key);
            if (key.Length == 0) continue;
            int at = now - contact.AgeTicks;
            if (!newest.TryGetValue(key, out RadarTrack? track) || at - track.last > AnotherTicks)
            {
                track = new RadarTrack { key = key, kind = contact.Kind, first = at, route = (contact.Key as SkyFlight)?.route ?? 0 };
                tracks.Add(track);
                newest[key] = track;
            }
            if (contact.Identity != RadarIdentity.Unknown || track.identity == RadarIdentity.Unknown) (track.identity, track.label) = (contact.Identity, contact.Title);
            track.last = Math.Max(track.last, at);
            track.nearestKm = Mathf.Min(track.nearestKm, (float)(contact.RangeMetres / 1000.0));
            track.line.Add(at, RadarPlaces.Point(RadarPlaces.Of(contact, map)), (float)contact.HeightMetres, GapTicks, LongestTicks);
            if (contact.Key is SkyFlight flight)
            {
                GameComponent_PhobosSky.Current?.Plotted(flight);
                // Radio 0.483.0 (AZ3): a flight inside a declared zone calls, or says nothing, the first time it is plotted.
                AirZones.Saw(map, flight, contact);
            }
            Version++;
        }
        Forget(now);
        if (tracks.Count > 0 && Seen.Wants("radio.radar-tracks")) Seen.Note("radio.radar-tracks", null, map.Parent.LabelCap, null, new[] { new KeyValuePair<string, double>("tracks", tracks.Count) });
    }

    /// <summary>The same for the same thing after a load; empty for what cannot be told apart then.</summary>
    static string KeyOf(object key) => key switch
    {
        SkyFlight flight => flight.Key,
        WorldObject thing => "w" + thing.ID,
        Phobos.Framework.Dispatches.DispatchOrder order => "d" + order.id,
        PhobosInboundRaid raid => "r" + raid.heldTick + "." + raid.fireTick,
        _ => "o" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(key),
    };

    void Forget(int now)
    {
        int before = tracks.Count;
        tracks.RemoveAll(track => now - track.last > StripDays * GenDate.TicksPerDay);
        if (tracks.Count > Most) tracks.RemoveRange(0, tracks.Count - Most);
        foreach (RadarTrack track in tracks)
            if (track.line.Points.Count > 0 && track.line.First < now - RewindTicks) track.line.Forget(now - RewindTicks);
        if (tracks.Count == before) return;
        Version++;
        Index();
    }

    void Index()
    {
        newest.Clear();
        foreach (RadarTrack track in tracks) newest[track.key] = track;
    }

    /// <summary>Something met a flight: every home that was watching it just then saw it vanish.</summary>
    internal static void Burst(SkyFlight flight)
    {
        int now = Find.TickManager.TicksGame;
        foreach (Map map in Find.Maps)
        {
            if (Of(map) is not { } kept || !kept.newest.TryGetValue(flight.Key, out RadarTrack? track) || now - track.last > GapTicks) continue;
            track.burst = true;
            kept.Version++;
            if (Seen.Wants("radio.radar-burst")) Seen.Note("radio.radar-burst", null, track.label);
        }
    }

    // ---- Looking back ----

    int? wound;
    readonly List<RadarContact> then = new();
    readonly List<RadarTrail> trails = new();
    (int Tick, int Version) thenAt = (-1, -1), trailsAt = (-1, -1);
    (int Version, float Km) farthest = (-1, 0f);

    /// <summary>The tick this home's picture is wound back to, or null for now. Only what the player looks at: never saved, and it changes nothing.</summary>
    public int? Wound => wound is { } tick ? Math.Max(tick, Find.TickManager.TicksGame - RewindTicks) : null;

    /// <summary>Winds the picture back to <paramref name="tick"/>; a moment not yet past is now. False, changing nothing, for a moment
    /// further back than is kept (<see cref="RewindTicks"/>).</summary>
    public bool WindTo(int tick)
    {
        int now = Find.TickManager.TicksGame;
        if (tick < now - RewindTicks) return false;
        wound = tick < now ? tick : null;
        return true;
    }

    /// <summary>Back to now.</summary>
    public void Live() => wound = null;

    /// <summary>The farthest anything was seen over the last day, so that the picture keeps one scale while it is wound.</summary>
    public float FarthestKm
    {
        get
        {
            if (farthest.Version == Version) return farthest.Km;
            Vector3 home = Find.WorldGrid.GetTileCenter(map.Tile);
            float tiles = 0f;
            foreach (RadarTrack track in tracks)
                foreach (TrackPoint point in track.line.Points) tiles = Mathf.Max(tiles, RadarPlaces.From(home, RadarPlaces.Vector(point.At, home.magnitude)).Tiles);
            farthest = (Version, tiles * RadioRulesDef.Current.radarMetresPerWorldTile / 1000f);
            return farthest.Km;
        }
    }

    /// <summary>Where everything in the picture came from, over the last three hours before a tick.</summary>
    /// <param name="live">The contacts of now, so that a trail reaches its contact; null for a tick of the past.</param>
    public IReadOnlyList<RadarTrail> Trails(int tick, List<RadarContact>? live)
    {
        int step = RadioRulesDef.Current.radarLookTicks;
        if (live != null) tick -= tick % step;
        if (trailsAt == (tick, Version)) return trails;
        trailsAt = (tick, Version);
        trails.Clear();
        float radius = Find.WorldGrid.GetTileCenter(map.Tile).magnitude;
        const int piece = TrailTicks / TrailPieces;
        foreach (RadarTrack track in tracks)
        {
            if (track.line.Points.Count == 0 || track.line.Last < tick - TrailTicks || track.line.First > tick) continue;
            for (int i = 0; i < TrailPieces; i++)
            {
                int to = Math.Min(tick - i * piece, track.line.Last), from = Math.Max(tick - (i + 1) * piece, track.line.First);
                if (from < to && track.line.At(from) is { } a && track.line.At(to) is { } b)
                    trails.Add(new RadarTrail(track.identity, RadarPlaces.Vector(a.At, radius), RadarPlaces.Vector(b.At, radius), (i + 0.5f) / TrailPieces));
            }
        }
        if (live == null) return trails;
        foreach (RadarContact contact in live)
            if (newest.TryGetValue(KeyOf(contact.Key), out RadarTrack? track) && track.line.Points.Count > 0 && tick - track.line.Last <= GapTicks)
                trails.Add(new RadarTrail(contact.Identity, RadarPlaces.Vector(track.line.Points[track.line.Points.Count - 1].At, radius), RadarPlaces.Of(contact, map), 0f));
        return trails;
    }

    /// <summary>
    /// How fast and which way a contact was going over its last two plots (Radio 0.234.0, RMV13): km an hour and a bearing; null for a
    /// contact seen once or not followed.
    /// </summary>
    public (float Kmh, float Heading)? MotionOf(object key)
    {
        if (!newest.TryGetValue(KeyOf(key), out RadarTrack? track) || track.line.Points.Count < 2) return null;
        TrackPoint a = track.line.Points[track.line.Points.Count - 2], b = track.line.Points[track.line.Points.Count - 1];
        float radius = Find.WorldGrid.GetTileCenter(map.Tile).magnitude;
        return RadarMotion.OverWorld(RadarPlaces.Vector(a.At, radius), a.Tick, RadarPlaces.Vector(b.At, radius), b.Tick);
    }

    /// <summary>The tick this home's radars first saw a contact, as one track (Radio 0.234.0, RMV13); null for one not followed.</summary>
    public int? FirstSeen(object key) => newest.TryGetValue(KeyOf(key), out RadarTrack? track) ? track.first : null;

    readonly List<(RadarTrack Track, Vector3 At, float Age)> lost = new();
    readonly HashSet<string> liveKeys = new();
    (int Tick, int Version) lostAt = (-1, -1);

    /// <summary>
    /// What this home's radars saw and see no more (Radio 0.234.0, RMV15): where each was last seen, and how faded (0 just lost, 1 gone), for as
    /// long as its trail lasts. Worked out again only when a look changes anything or a look's time passes.
    /// </summary>
    public IReadOnlyList<(RadarTrack Track, Vector3 At, float Age)> Lost(List<RadarContact> live)
    {
        int now = Find.TickManager.TicksGame, step = RadioRulesDef.Current.radarLookTicks;
        int tick = now - now % step;
        if (lostAt == (tick, Version)) return lost;
        lostAt = (tick, Version);
        lost.Clear();
        liveKeys.Clear();
        foreach (RadarContact contact in live) liveKeys.Add(KeyOf(contact.Key));
        float radius = Find.WorldGrid.GetTileCenter(map.Tile).magnitude;
        foreach (RadarTrack track in newest.Values)
        {
            if (track.burst || liveKeys.Contains(track.key) || track.line.Points.Count == 0) continue;
            int since = now - track.line.Last;
            if (since <= GapTicks || since > TrailTicks) continue;
            lost.Add((track, RadarPlaces.Vector(track.line.Points[track.line.Points.Count - 1].At, radius), since / (float)TrailTicks));
        }
        return lost;
    }

    /// <summary>The sky as this home saw it at a tick of the last day.</summary>
    public List<RadarContact> Then(int tick)
    {
        if (thenAt == (tick, Version)) return then;
        thenAt = (tick, Version);
        then.Clear();
        Vector3 home = Find.WorldGrid.GetTileCenter(map.Tile);
        foreach (RadarTrack track in tracks)
        {
            if (track.line.At(tick) is not { } point) continue;
            Vector3 at = RadarPlaces.Vector(point.At, home.magnitude);
            (float bearing, float tiles) = RadarPlaces.From(home, at);
            then.Add(new RadarContact
            {
                Key = track, Kind = track.kind, Identity = track.identity, Label = track.label, BearingDegrees = bearing, RangeMetres = tiles * RadioRulesDef.Current.radarMetresPerWorldTile,
                HeightMetres = point.Metres, At = at, Ordinary = true,
            });
        }
        return then;
    }

    public override void ExposeData()
    {
        List<string>? lines = Scribe.mode == LoadSaveMode.Saving ? tracks.ConvertAll(static track => track.Write()) : null;
        Scribe_Collections.Look(ref lines, "PhobosRadar_Tracks", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.LoadingVars) return;
        tracks = (lines ?? new List<string>()).Select(RadarTrack.Read).Where(static track => track != null).ToList()!;
        Index();
    }
}
