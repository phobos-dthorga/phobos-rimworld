using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The figures of a boat caught in another side's water (WM22 to WM24 in docs/development/strategic-submarine-world.md). Every one is authored, for the owner to revise; the
/// ten days are how long S-363 lay off Karlskrona in 1981.
/// </summary>
public sealed class ForeignWaterFigures
{
    /// <summary>The coast watch's array: its gain and the threshold it hears at, in decibels, of the same family as a boat's own set.</summary>
    public double arrayGainDb = 10, thresholdDb = 14;
    /// <summary>How deep that array lies, in metres.</summary>
    public double arrayDepthMetres = 30;
    /// <summary>How long she is given to leave, in hours.</summary>
    public float leaveHours = 12;
    /// <summary>How long she is held by a faction that thinks neither well nor ill of the colony, in days.</summary>
    public float heldDays = 10;
    /// <summary>How many days fewer for each step of goodwill above nought, and more for each below it.</summary>
    public float daysPerGoodwillStep = 2;
    /// <summary>A step of goodwill.</summary>
    public int goodwillStep = 20;
    /// <summary>The shortest she is ever held, in days: long enough to be looked over.</summary>
    public float leastHeldDays = 1;
    /// <summary>What one payment to have her back sooner costs, in silver, and the days it takes off.</summary>
    public int silverPerPayment = 500;
    public float daysPerPayment = 2;
    /// <summary>What an apology leaves of the trust lost.</summary>
    public float apologyShare = 0.5f;
    /// <summary>How long they know where she is once they have caught her, or once they have let her go, in hours.</summary>
    public float knownHours = 24;
}

/// <summary>What the coast watch does about her at the end of an hour. Never saved.</summary>
public enum WaterStep
{
    /// <summary>Her hours still run.</summary>
    Wait,
    /// <summary>She is gone from their water, or lies on the surface with her flag shown, as any ship may.</summary>
    SeenOut,
    /// <summary>Her hours are up, and she is still under in their water.</summary>
    StillThere,
    /// <summary>They take her in: she cannot leave, or her people chose to wait for them.</summary>
    Held,
}

/// <summary>How a boat caught in another side's water came out of it.</summary>
public enum WaterEnd
{
    SeenOut,
    StillThere,
    Held,
    Returned,
}

/// <summary>
/// A boat under in another side's water, game-free (WM21 to WM24 in docs/development/strategic-submarine-world.md): what is a breach, what follows by the hour, and how long
/// she is held. No dice: the same facts give the same answer. Any side's boat in any side's water.
/// </summary>
public static class ForeignWaterRule
{
    /// <summary>
    /// Whether a boat is in breach: she is under, in water another side holds, and that side has not granted hers passage (the owner's card wm-dived-water, "Yes, unless a
    /// passage treaty"). On the surface with her flag shown she passes as any ship may.
    /// </summary>
    public static bool Breach(double depthMetres, bool anothersWater, bool passageGranted) => depthMetres > 0 && anothersWater && !passageGranted;

    /// <summary>
    /// Whether her distress is real, by her own plant and not by her word: she lies on the surface, and her reserve is too low to dive on, or she takes water, or burns, or
    /// cannot move. A ship in distress may stop where she must, so then there is no breach.
    /// </summary>
    public static bool InDistress(bool under, bool reserveFlat, bool flooding, bool burning, bool cannotMove) => !under && (reserveFlat || flooding || burning || cannotMove);

    /// <summary>Whether she could leave at all: she can move, or she can still go under where she lies and be no ship in need.</summary>
    public static bool CanLeave(bool canMove, bool canDive) => canMove || canDive;

    /// <summary>What they do about her after an hour. <paramref name="holds"/>: they are a side that takes boats in, and have a port to take her to.</summary>
    public static WaterStep After(bool inTheirWater, bool under, bool canLeave, bool waitsForThem, bool hoursUp, bool holds)
    {
        if (!inTheirWater) return WaterStep.SeenOut;
        // Nobody can take a boat in while she is under: one that waits for them comes up first.
        if (waitsForThem && holds && !under) return WaterStep.Held;
        if (!hoursUp) return WaterStep.Wait;
        if (under) return WaterStep.StillThere;
        return holds && !canLeave ? WaterStep.Held : WaterStep.SeenOut;
    }

    /// <summary>How many days they hold her, by what they think of her side now: fewer for a friend, more for one they dislike.</summary>
    public static float HeldDays(int goodwill, ForeignWaterFigures f) =>
        Math.Max(f.leastHeldDays, f.heldDays - f.daysPerGoodwillStep * (goodwill / Math.Max(1, f.goodwillStep)));

    /// <summary>The share of the trust lost that is booked.</summary>
    public static float TrustShare(bool apologised, ForeignWaterFigures f) => apologised ? Math.Clamp(f.apologyShare, 0f, 1f) : 1f;
}
