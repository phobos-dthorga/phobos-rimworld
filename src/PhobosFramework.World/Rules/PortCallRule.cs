namespace Phobos.Framework.Rules;

/// <summary>The figures of a port call by a boat with missiles (WM27 and WM28 in docs/development/strategic-submarine-world.md). Every one is authored, for the owner to revise.</summary>
public sealed class PortCallFigures
{
    /// <summary>What a call is worth in goodwill with the town's faction.</summary>
    public int goodwill = 5;
    /// <summary>How long before the same town warms to a call again, in days: a year of the game's.</summary>
    public float daysBetween = 60;
    /// <summary>How long they know where she is once she has sailed, in hours.</summary>
    public float knownHours = 24;
}

/// <summary>Why a side minds ships with nuclear arms: what was done to it, or what it believes. Never saved: it is read from the world each time.</summary>
public enum PortGrudge
{
    None,
    /// <summary>A place of theirs was struck with a nuclear warhead, by anyone, and its fallout still spoils a harvest there.</summary>
    Struck,
    /// <summary>The fallout of a strike elsewhere still spoils the harvest of a town of theirs.</summary>
    UnderFallout,
    /// <summary>Their faith puts nature first.</summary>
    Faith,
}

/// <summary>How a port stands to a boat with missiles that would call there. Never saved.</summary>
public enum PortDoor
{
    /// <summary>She is received, and nobody asks what she carries.</summary>
    Open,
    /// <summary>They ask first what she carries.</summary>
    Asks,
    /// <summary>Refused: she carries nuclear warheads, as they know.</summary>
    Nuclear,
    /// <summary>Refused: she would neither confirm nor deny it.</summary>
    Silent,
    /// <summary>She lies at the quay and is under: a call is made on the surface.</summary>
    Under,
}

/// <summary>
/// A boat with missiles and a port that is not her own, game-free (WM26 to WM31 in docs/development/strategic-submarine-world.md): whether it receives her, and whether a call
/// warms it. No dice: the same facts give the same answer. Any side's boat and any side's port.
/// </summary>
public static class PortCallRule
{
    /// <summary>
    /// Why a side minds, the nearest reason first (the owner's card wm-refuse-why: "Struck, under fallout, or a faith of nature primacy"): what was done to it comes before
    /// what fell on it from elsewhere, and both before what it believes.
    /// </summary>
    public static PortGrudge Grudge(bool struck, bool underFallout, bool faith) =>
        struck ? PortGrudge.Struck : underFallout ? PortGrudge.UnderFallout : faith ? PortGrudge.Faith : PortGrudge.None;

    /// <summary>
    /// Whether it receives her. A port that does not mind never asks. One that minds goes by what it knows of her loads; where it knows nothing, by her answer, and until there
    /// is one it asks. <paramref name="saidNothing"/>: her people would neither confirm nor deny.
    /// </summary>
    public static PortDoor Door(bool minds, LoadsKnown loads, bool saidNothing) => !minds ? PortDoor.Open : loads switch
    {
        LoadsKnown.Nuclear => PortDoor.Nuclear,
        LoadsKnown.None or LoadsKnown.Plain => PortDoor.Open,
        _ => saidNothing ? PortDoor.Silent : PortDoor.Asks,
    };

    /// <summary>
    /// Whether an answer still holds: until she has lain at her own home since, where what she carries may have been changed. <paramref name="at"/> and
    /// <paramref name="lastAtHome"/> are ticks; a boat that was never at home has none, below every tick.
    /// </summary>
    public static bool StillHolds(int at, int lastAtHome) => lastAtHome <= at;

    /// <summary>Whether a call warms the town: it never had one, or its last that did is long enough ago.</summary>
    public static bool Warms(int? last, int now, int ticksBetween) => last is not { } then || now - then >= ticksBetween;
}
