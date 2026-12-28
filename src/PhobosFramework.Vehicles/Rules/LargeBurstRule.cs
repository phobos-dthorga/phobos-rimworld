using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What a very large bomb does to a place, by how far from the middle it lies (RB2; docs/development/ramp-bombs.md).</summary>
public enum LargeBurstZone
{
    /// <summary>Too far off to be touched or to hear it.</summary>
    None,
    /// <summary>Ringing ears and frightened people, no wounds.</summary>
    Heard,
    /// <summary>Wounds that lessen outward; people are thrown down.</summary>
    Hurt,
    /// <summary>Trees are gone, people in the open die or nearly, light buildings fall.</summary>
    Flattened,
}

/// <summary>How far each zone of one burst reaches, cells, as it goes off: the bomb's own figures, or seven tenths of them on the ground (RB3).</summary>
public readonly record struct LargeBurstReach(double Flattened, double Hurt, double Heard, double Crater)
{
    /// <summary>The bomb's figures as they are where it bursts: above the ground it digs no crater; on it, each zone is narrower.</summary>
    public static LargeBurstReach For(double flattened, double hurt, double heard, double crater, bool onGround, double groundShare) => onGround
        ? new LargeBurstReach(flattened * groundShare, hurt * groundShare, heard * groundShare, crater)
        : new LargeBurstReach(flattened, hurt, heard, 0);
}

/// <summary>What decides whether somebody who lived through it runs (RB11), all authored: what each part of the sum is worth, and the line.</summary>
public readonly record struct FearFigures(double Nearness, double EachFallen, int MostFallen, double Nerve, double UsualThreshold, double Line)
{
    public static FearFigures Design => new(0.6, 0.1, 5, 1.5, 0.35, 0.5);
}

/// <summary>
/// A very large bomb's burst (RB1 to RB13; docs/development/ramp-bombs.md): its three zones, how hard it strikes through them, whose ears ring and for
/// how long, and who runs. The preview and the burst both read these. Nothing is rolled: the same burst on the same people gives the same answer.
/// The first zone of the two older bombs is the size of their real clearings; every other figure is authored. Game-free and tested.
/// </summary>
public static class LargeBurstRule
{
    public static LargeBurstZone Zone(double cells, LargeBurstReach reach) =>
        cells <= reach.Flattened ? LargeBurstZone.Flattened
        : cells <= reach.Hurt ? LargeBurstZone.Hurt
        : cells <= reach.Heard ? LargeBurstZone.Heard
        : LargeBurstZone.None;

    /// <summary>
    /// How hard it strikes this far from the middle: evenly from the middle's figure to the first zone's edge, then ever less to nothing at the second's.
    /// </summary>
    public static double Force(double cells, LargeBurstReach reach, double middle, double edge)
    {
        if (cells <= 0) return middle;
        if (cells <= reach.Flattened) return middle + (edge - middle) * cells / reach.Flattened;
        if (cells >= reach.Hurt || reach.Hurt <= reach.Flattened) return 0;
        double left = (reach.Hurt - cells) / (reach.Hurt - reach.Flattened);
        return edge * left * left;
    }

    /// <summary>
    /// How much of the burst reaches a person (RB5): none beneath a mountain; half where a wall stands between, except in the first zone, where walls do
    /// not stand; else all of it.
    /// </summary>
    public static double Reaches(LargeBurstZone zone, bool underMountain, bool wallBetween, double wallShare) =>
        underMountain ? 0 : wallBetween && zone != LargeBurstZone.Flattened ? wallShare : 1;

    /// <summary>How far off something in the air is: along the ground and up (RB6).</summary>
    public static double AirDistance(double cellsAlong, double cellsUp) => Math.Sqrt(cellsAlong * cellsAlong + cellsUp * cellsUp);

    /// <summary>How near somebody was, from 1 inside the first zone to 0 where it can no longer be heard.</summary>
    public static double Nearness(double cells, LargeBurstReach reach) =>
        cells <= reach.Flattened ? 1 : cells >= reach.Heard || reach.Heard <= reach.Flattened ? 0 : (reach.Heard - cells) / (reach.Heard - reach.Flattened);

    /// <summary>
    /// How long somebody's ears ring, days (RB10): the full time to the first zone's edge, falling to <paramref name="hurtEdge"/> of it at the second's
    /// and to <paramref name="heardEdge"/> of it at the third's.
    /// </summary>
    public static double RingingDays(double cells, LargeBurstReach reach, double full, double hurtEdge, double heardEdge)
    {
        if (cells <= reach.Flattened) return full;
        if (cells <= reach.Hurt) return full * Between(1, hurtEdge, cells, reach.Flattened, reach.Hurt);
        return cells <= reach.Heard ? full * Between(hurtEdge, heardEdge, cells, reach.Hurt, reach.Heard) : 0;
    }

    /// <summary>
    /// How frightened somebody is (RB11): how near they were, how many of their own they saw fall, and their own nerve, which is the game's own mental
    /// break threshold: higher for the nervous, lower for the iron-willed.
    /// </summary>
    public static double Fear(double nearness, int fallenSeen, double breakThreshold, FearFigures f) =>
        f.Nearness * Math.Clamp(nearness, 0, 1) + f.EachFallen * Math.Clamp(fallenSeen, 0, f.MostFallen) + f.Nerve * (breakThreshold - f.UsualThreshold);

    /// <summary>Whether that is enough to run.</summary>
    public static bool Runs(double fear, FearFigures f) => fear >= f.Line;

    /// <summary>
    /// Whether the cell of this number, counted outward, is one of the few that catch fire (RB8): one in so many, every time the same ones. Rain or snow
    /// falling spreads them thinner, down to a fifth of them.
    /// </summary>
    public static bool Catches(int index, int oneIn, double falling)
    {
        if (oneIn <= 0) return false;
        int spaced = (int)Math.Round(oneIn / (1 - 0.8 * Math.Clamp(falling, 0, 1)));
        return index % spaced == spaced / 2;
    }

    /// <summary>How many blows a harm is dealt in, none larger than the most for one: a blast strikes the whole body, not one part of it.</summary>
    public static int Blows(double harm, double most) => harm <= 0 ? 0 : most <= 0 ? 1 : (int)Math.Ceiling(harm / most);

    static double Between(double from, double to, double at, double start, double end) => end <= start ? to : from + (to - from) * (at - start) / (end - start);
}
