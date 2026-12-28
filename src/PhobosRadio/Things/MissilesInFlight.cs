using System.Collections.Generic;
using Phobos.Framework.Emitters;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// Every surface-to-air missile flying over a map now, of any side (Radio 0.443.0; docs/development/launch-kit.md, "Our missiles on the scope"; the
/// owner's card of 13 Dec 2026: "Own missiles on scope", and the owner's word that enemy SAMs are coming soon). A missile joins as it spawns and
/// leaves as it despawns, so nothing scans a map for them.
/// <para>Two readers: the radar scope's colony view draws the colony's own, each with a line to its target; and a radar-guided one is on D'thorga
/// Framework's one list of emitters while it flies (<see cref="OnMap"/>), as its guidance link: the radar's commands up to it and its
/// transponder's answer down, both counted at the missile in one band [simplification]. The guiding radar itself is in that list too, as a building
/// (<see cref="Services.RadarEmitters"/>, Radio 0.572.0). The colony's
/// direction finding already leaves its own side's out, so this is there for an enemy's missiles when they come.</para>
/// <para>Cost: a set add and remove a missile; the emitter list reads it at most once a second a map; the scope only while it is open.</para>
/// </summary>
public static class MissilesInFlight
{
    static readonly HashSet<PhobosSamMissile> flying = new();
    static readonly List<PhobosSamMissile> scratch = new();

    /// <summary>The guidance link's band, MHz [authored: near a command-guided missile's guidance radar]; outside every radio band, so it adds no radio noise.</summary>
    static readonly IReadOnlyList<FloatRange> GuidanceMHz = new[] { new FloatRange(2900f, 3100f) };
    /// <summary>The guidance link's power, watts [authored].</summary>
    const float GuidanceWatts = 1000f;

    internal static void Add(PhobosSamMissile missile) => flying.Add(missile);

    internal static void Remove(PhobosSamMissile missile) => flying.Remove(missile);

    /// <summary>The missiles over <paramref name="map"/> now, into a list that is reused: read it before asking again.</summary>
    public static List<PhobosSamMissile> On(Map map)
    {
        scratch.Clear();
        // A set left from a game before holds only despawned missiles: they are let go here.
        flying.RemoveWhere(missile => !missile.Spawned);
        foreach (PhobosSamMissile missile in flying)
            if (missile.Map == map) scratch.Add(missile);
        return scratch;
    }

    /// <summary>The radar-guided missiles over a map, as emitters of their guidance link: D'thorga Framework's emitter list reads it.</summary>
    public static IEnumerable<Emitter> OnMap(Map map)
    {
        if (flying.Count == 0) yield break;
        foreach (PhobosSamMissile missile in On(map).ToArray())
            if (missile.Seeker == Phobos.Framework.Rules.SeekerKind.Radar)
                yield return new Emitter(missile.At, PlanetTile.Invalid, 0.0, missile.Side, missile, EmitterUse.Radar, 0f, GuidanceWatts, GuidanceMHz, 0f, true);
    }
}
