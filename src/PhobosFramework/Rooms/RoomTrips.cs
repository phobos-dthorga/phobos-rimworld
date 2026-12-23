using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Rooms;

/// <summary>
/// One place a round trip can put away and bring back (rooms that close RL8, step 5 in docs/development/rooms-that-close.md). A host's
/// own assembly gives these to <see cref="RoomTrips"/>, so the run harness in the core never names a vehicle or a cabin.
/// </summary>
public interface IPhobosRoomTrip
{
    /// <summary>The place's name in the prints, unique on the save ("cabin of Osprey (Thing_Phobos_Osprey42953371)").</summary>
    string Name { get; }

    /// <summary>The place's map while it is open, else null.</summary>
    Map? OpenMap { get; }

    /// <summary>Puts the place away as a player's order would. Null when it went; else why it waits, and nothing changed.</summary>
    string? Close();

    /// <summary>Brings the place back as a player's order would: its map, or null with why.</summary>
    Map? Open(out string? why);
}

/// <summary>
/// Which places of each kind a round trip may take (Framework 0.732.0): a host registers a kind ("cabin") and how to find its places on
/// the save now; the round-trip run (<see cref="Runs.RunTrips"/>) asks for a kind by a pattern with * for any letters.
/// </summary>
public static class RoomTrips
{
    static readonly Dictionary<string, Func<IEnumerable<IPhobosRoomTrip>>> kinds = new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string, Func<string?>> makers = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Registers a kind of place, or replaces its finder. Called once, from the host assembly's start-up. <paramref name="make"/> (Framework
    /// 0.878.0) sets a place of the kind down on the run's copy of a save that has none, and gives null, or why it could not.
    /// </summary>
    public static void Register(string kind, Func<IEnumerable<IPhobosRoomTrip>> find, Func<string?>? make = null)
    {
        kinds[kind] = find;
        if (make != null) makers[kind] = make;
        else makers.Remove(kind);
    }

    /// <summary>
    /// Sets down one place of each kind matching <paramref name="pattern"/> that can be made; why each other could not. Only for the run's own copy
    /// of a save, never a player's game.
    /// </summary>
    internal static List<string> Make(string pattern)
    {
        var refused = new List<string>();
        foreach (string kind in Kinds)
        {
            if (!GameRunRule.Matches(kind, pattern)) continue;
            string? why = makers.TryGetValue(kind, out Func<string?>? make) ? make() : "nothing here can make one";
            if (why != null) refused.Add(kind + ": " + why);
        }
        return refused;
    }

    /// <summary>The kinds registered, in name order.</summary>
    public static IEnumerable<string> Kinds => kinds.Keys.OrderBy(static k => k, StringComparer.OrdinalIgnoreCase);

    /// <summary>Every place of every kind matching <paramref name="pattern"/>, the kinds in name order, each kind's places as its finder gives them.</summary>
    public static List<IPhobosRoomTrip> Matching(string pattern)
    {
        var found = new List<IPhobosRoomTrip>();
        foreach (string kind in Kinds)
            if (GameRunRule.Matches(kind, pattern)) found.AddRange(kinds[kind]());
        return found;
    }
}
