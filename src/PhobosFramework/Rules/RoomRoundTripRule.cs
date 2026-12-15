using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One thing in a room's print (RL8 in docs/development/rooms-that-close.md): what a round trip must bring back unchanged.</summary>
public readonly record struct PrintedThing(int Id, string Def, int X, int Z, int Rotation, int Stack, int HitPoints, int Quality, bool Person);

/// <summary>How a thing differs after a round trip.</summary>
public enum RoundTripChange
{
    /// <summary>It was there before closing and is not after opening.</summary>
    Missing,
    /// <summary>It is there after opening and was not before.</summary>
    Extra,
    /// <summary>Its cell or its turn changed.</summary>
    Moved,
    /// <summary>Its kind, stack, hit points or quality changed.</summary>
    Changed,
}

/// <summary>One difference a round trip found.</summary>
public readonly record struct RoundTripDifference(int Id, RoundTripChange Change, string Def, string Detail);

/// <summary>
/// The round trip's comparison (RL8, SB6): a room's print before closing against its print after opening, thing by thing, matched by id.
/// Game-free; step 5 runs it a hundred times on a copy of the owner's save.
/// </summary>
public static class RoomRoundTripRule
{
    /// <summary>Every difference, in the order of the first print, then extras in the order of the second. None: the room came back exactly.</summary>
    public static List<RoundTripDifference> Compare(IEnumerable<PrintedThing> before, IEnumerable<PrintedThing> after)
    {
        var differences = new List<RoundTripDifference>();
        var later = new Dictionary<int, PrintedThing>();
        var order = new List<int>();
        foreach (PrintedThing thing in after)
        {
            if (later.ContainsKey(thing.Id)) continue;
            later[thing.Id] = thing;
            order.Add(thing.Id);
        }
        var seen = new HashSet<int>();
        foreach (PrintedThing was in before)
        {
            if (!seen.Add(was.Id)) continue;
            if (!later.TryGetValue(was.Id, out PrintedThing now))
            {
                differences.Add(new RoundTripDifference(was.Id, RoundTripChange.Missing, was.Def, $"was at {was.X},{was.Z}"));
                continue;
            }
            if (was.Def != now.Def || was.Stack != now.Stack || was.HitPoints != now.HitPoints || was.Quality != now.Quality || was.Person != now.Person)
                differences.Add(new RoundTripDifference(was.Id, RoundTripChange.Changed, was.Def,
                    $"{was.Def} x{was.Stack} hp {was.HitPoints} q {was.Quality} -> {now.Def} x{now.Stack} hp {now.HitPoints} q {now.Quality}"));
            else if (was.X != now.X || was.Z != now.Z || was.Rotation != now.Rotation)
                differences.Add(new RoundTripDifference(was.Id, RoundTripChange.Moved, was.Def,
                    $"{was.X},{was.Z} turn {was.Rotation} -> {now.X},{now.Z} turn {now.Rotation}"));
        }
        foreach (int id in order)
        {
            if (seen.Contains(id)) continue;
            PrintedThing extra = later[id];
            differences.Add(new RoundTripDifference(id, RoundTripChange.Extra, extra.Def, $"at {extra.X},{extra.Z}"));
        }
        return differences;
    }
}
