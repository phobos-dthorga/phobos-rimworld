using System.Collections.Generic;
using Phobos.Framework.Persistence;
using Verse;

namespace Phobos.Framework.Emitters;

/// <summary>What a building's comp says of itself when it sends (a radar): asked only while the map's emitters are read.</summary>
public interface IPhobosSendingBuilding
{
    /// <summary>What it sends now. With its <c>on</c> false (switched off, no power, broken down, between two bursts) it is left out of the list.</summary>
    Emitter AsEmitter();
}

/// <summary>
/// The buildings that send, kept for the one list of emitters (Framework 0.944.0; AR25 in docs/development/aircraft-attack-runs.md, RD17 and RD18 in
/// radar-and-air-defence.md): D'thorga Signals and Society's radars and its batteries' guidance radars, a radar station's own radar, and any other author's.
/// A building joins as it spawns, leaves as it goes, and says so when what it sends changes (<see cref="Changed"/>), so whoever reads the list next
/// (a missile in the air) knows at once. What changes with no such word (the start and end of a burst) is found as the list is read again, within a second.
/// <para>Cost: nothing each tick. A join, a leave and a change each let go of one map's kept list; a read asks each sending building of the game (a few)
/// for its state, at most once a second a map, and only while something asks.</para>
/// </summary>
public static class SendingBuildings
{
    static readonly List<(Thing building, IPhobosSendingBuilding sender)> all = new();
    static readonly PerGame game = new(all.Clear);
    static bool listed;

    /// <summary>A building that can send was placed, or came with its map: from its comp's PostSpawnSetup.</summary>
    public static void Join(Thing building, IPhobosSendingBuilding sender)
    {
        game.Check();
        // Listed with the first of them, so a game that has none pays nothing where EmitterList.Any is asked.
        if (!listed) EmitterList.Register(OnMap);
        listed = true;
        if (!all.Exists(one => one.sender == sender)) all.Add((building, sender));
        EmitterList.Changed(building.Map);
    }

    /// <summary>It was taken down, packed up or destroyed: from its comp's PostDeSpawn, with the map it stood on.</summary>
    public static void Leave(IPhobosSendingBuilding sender, Map map)
    {
        game.Check();
        all.RemoveAll(one => one.sender == sender);
        EmitterList.Changed(map);
    }

    /// <summary>What it sends may have changed (power, its switch, a breakdown, an order): whoever asks next reads it afresh.</summary>
    public static void Changed(Thing building)
    {
        if (building.Spawned) EmitterList.Changed(building.Map);
    }

    static IEnumerable<Emitter> OnMap(Map map)
    {
        game.Check();
        // Those of a map that closed never left by themselves.
        all.RemoveAll(static one => !one.building.Spawned);
        foreach ((Thing building, IPhobosSendingBuilding sender) in all)
        {
            if (building.Map != map) continue;
            Emitter emitter = sender.AsEmitter();
            if (emitter.on) yield return emitter;
        }
    }
}
