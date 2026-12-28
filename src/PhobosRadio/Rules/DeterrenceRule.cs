using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a deterrent at sea makes of one side's wish for war (WM8 to WM12 in docs/development/strategic-submarine-world.md).</summary>
public enum DeterrentState
{
    /// <summary>Nothing to deter with: none is at sea, they know of none, or none can reach a town of theirs.</summary>
    None,
    /// <summary>They know of one at sea and cannot find it.</summary>
    Holds,
    /// <summary>They know where every one of them is.</summary>
    Found,
    /// <summary>They know that it carries no missiles.</summary>
    Empty,
}

/// <summary>
/// The game-free rule of deterrence: worked out from what a side knows, never rolled. A boat deters only while she is at sea and the side that knows
/// of her has not found her (the owner's card of 15 Dec 2026); a side assumes she is armed until it learns otherwise (card wm-empty-boat); and it bears
/// on hope alone, never on tension (card wm-deter-where).
/// </summary>
public static class DeterrenceRule
{
    /// <summary>What one boat makes of one side: at sea now, known to exist, found (where it is is known), what they know is in its tubes, and whether it
    /// could bring a town of theirs within reach.</summary>
    public static DeterrentState One(bool atSea, bool known, bool found, LoadsKnown loads, bool inReach) =>
        !atSea || !known || !inReach ? DeterrentState.None
        : loads == LoadsKnown.None ? DeterrentState.Empty
        : found ? DeterrentState.Found
        : DeterrentState.Holds;

    /// <summary>What several make of it together: one that holds is enough, so a second boat closes the first one's gaps (WM14).</summary>
    public static DeterrentState Together(DeterrentState a, DeterrentState b) => Rank(a) >= Rank(b) ? a : b;

    static int Rank(DeterrentState state) => state switch
    {
        DeterrentState.Holds => 3,
        DeterrentState.Found => 2,
        DeterrentState.Empty => 1,
        _ => 0,
    };

    /// <summary>
    /// How much a side that knows of such a boat worries over it, from 0 to 1 (WM13): all of it for one it takes to be armed, half for one it knows is
    /// empty, since tubes can be filled again. Nothing for a side that knows of none, or that it could never reach.
    /// </summary>
    public static double Worry(bool known, LoadsKnown loads, bool inReach) => !known || !inReach ? 0.0 : loads == LoadsKnown.None ? 0.5 : 1.0;

    /// <summary>How many times the other's strength a side needs along their front before it hopes to win: more where it is deterred (WM9).</summary>
    public static double Margin(bool deterred, WarFigures f) => deterred ? Math.Max(f.hopeMargin, f.deterredHopeMargin) : f.hopeMargin;
}
