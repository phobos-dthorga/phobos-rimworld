using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a vessel leaves on the water, game-free (Framework 0.807.0; slice fx-s3 of docs/development/more-effects.md, FX16 to FX23): the Kelvin
/// wake's two arms, how white the water is by speed, the churn of a hard start, stop or turn, spray by the sea's waves, a submarine's mast
/// feathers, and what her wake gives the eyes that look for her (SF9 of docs/development/submarine-finding-and-depth.md, by the owner's card
/// fx-feather-seen). Looks only, but for the last: nothing here is saved, and nothing names a game.
/// </summary>
/// <remarks>
/// For the next game: a caller needs a speed in its own cells a second, a heading, a wave height in metres and a few figures of its own; the
/// angle is physics. A rigid arm laid each look along the hull's heading is a simplification: a real wake stays in the water where it was made,
/// so on a turn it bends, and a rigid one does not.
/// </remarks>
public static class WakeRule
{
    /// <summary>
    /// The half-angle of a deep-water ship's wake, arcsin(1/3), about 19.47 degrees: Kelvin's result, the same at any speed in deep water (a
    /// standard result of wave physics; no source opened). It holds for a hull in deep water well below the waves' own top speed there, as
    /// every boat in the game is; in shallow water, or near the waves' top speed, the angle widens, which this leaves out (a simplification).
    /// </summary>
    public static readonly double KelvinHalfAngleDegrees = Math.Asin(1.0 / 3.0) * 180.0 / Math.PI;

    static readonly double KelvinTangent = Math.Tan(Math.Asin(1.0 / 3.0));

    /// <summary>
    /// Where an arm's point lies, <paramref name="along"/> cells back from the stern: how far back, and how far out to one side. Each arm opens at
    /// the Kelvin half-angle from the line straight astern.
    /// </summary>
    public static (double back, double side) ArmPoint(double along)
    {
        double a = Math.Max(0, along);
        return (a, a * KelvinTangent);
    }

    /// <summary>The way an arm runs from the stern, in degrees from the hull's heading, clockwise: the right arm astern and to the right
    /// (180 less the half-angle), the left arm astern and to the left.</summary>
    public static double ArmBearing(bool right) => right ? 180 - KelvinHalfAngleDegrees : 180 + KelvinHalfAngleDegrees;

    /// <summary>
    /// How long the white water reaches behind her, in cells: the distance she covers while it lasts (<paramref name="lastsSeconds"/>), so the
    /// faster she goes the longer it is, never more than <paramref name="longestCells"/>. None at rest.
    /// </summary>
    public static double ArmLength(double speed, double lastsSeconds, double longestCells) =>
        Math.Min(Math.Max(0, longestCells), Math.Max(0, speed) * Math.Max(0, lastsSeconds));

    /// <summary>How white her wake and bow wave are, 0 to 1: nothing below <paramref name="leastSpeed"/>, rising straight to all of it at
    /// <paramref name="fullSpeed"/> and above (both cells a second, authored).</summary>
    public static double Strength(double speed, double leastSpeed, double fullSpeed)
    {
        if (speed <= leastSpeed) return 0;
        if (fullSpeed <= leastSpeed) return 1;
        return Math.Clamp((speed - leastSpeed) / (fullSpeed - leastSpeed), 0, 1);
    }

    /// <summary>The smallest turn from one heading to another, in degrees, -180 to 180 (positive clockwise).</summary>
    public static double Turn(double fromDegrees, double toDegrees) => Math.IEEERemainder(toDegrees - fromDegrees, 360);

    /// <summary>
    /// The churn at her stern, 0 to 1: her screws biting hard as she starts, stops or turns. The larger of how fast her speed changed, as a share
    /// of <paramref name="fullChange"/> (cells a second, each second), and how fast she turned, as a share of <paramref name="fullTurn"/> (degrees
    /// a second). None over no time.
    /// </summary>
    public static double Churn(double speedBefore, double speedNow, double turnDegrees, double seconds, double fullChange, double fullTurn)
    {
        if (seconds <= 0) return 0;
        double change = fullChange > 0 ? Math.Abs(speedNow - speedBefore) / seconds / fullChange : 0;
        double turn = fullTurn > 0 ? Math.Abs(turnDegrees) / seconds / fullTurn : 0;
        return Math.Clamp(Math.Max(change, turn), 0, 1);
    }

    /// <summary>
    /// The spray over her bow, 0 to 1: nothing in waves up to <paramref name="fromMetres"/>, rising straight to all of it at
    /// <paramref name="fullMetres"/>; a boat lying still in a sea takes <paramref name="stillShare"/> of it, and one at full speed all of it, as she
    /// drives into the waves. Every figure but the waves is authored.
    /// </summary>
    public static double Spray(double waveMetres, double fromMetres, double fullMetres, double speedShare, double stillShare)
    {
        if (waveMetres <= fromMetres) return 0;
        double sea = fullMetres <= fromMetres ? 1 : Math.Clamp((waveMetres - fromMetres) / (fullMetres - fromMetres), 0, 1);
        double still = Math.Clamp(stillShare, 0, 1);
        return sea * (still + (1 - still) * Math.Clamp(speedShare, 0, 1));
    }

    /// <summary>
    /// How many masts trail a feather of white water (FX21): none on the surface (her whole wake shows there), none with her masts down, and none
    /// lying still, since a feather is the wake of a mast moving through the water. Moving with her masts up: the periscope's, and the snorkel's
    /// while she snorkels.
    /// </summary>
    public static int Feathers(bool hidden, bool mastsUp, bool moving, bool snorkelling)
    {
        if (!hidden || !mastsUp || !moving) return 0;
        return snorkelling ? 2 : 1;
    }

    /// <summary>
    /// What a hidden hull's wake multiplies one look by (SF9, with FX21 and FX23 by the owner's card fx-feather-seen): the feathers watchers see,
    /// and the exhaust of her snorkel. A hull with no depth ladder keeps the rule of before: on the move it is seen <paramref name="movingFactor"/>
    /// times more. A hull with a ladder trails a feather only while its masts are up and it moves, and its snorkel's haze shows it
    /// <paramref name="snorkelFactor"/> times more while it snorkels, moving or not. Both factors are authored, and never less than 1.
    /// </summary>
    public static double SeenFactor(bool ladder, bool mastsUp, bool moving, bool snorkelling, double movingFactor, double snorkelFactor)
    {
        double moved = Math.Max(1, movingFactor);
        if (!ladder) return moving ? moved : 1;
        double factor = mastsUp && moving ? moved : 1;
        return mastsUp && snorkelling ? factor * Math.Max(1, snorkelFactor) : factor;
    }
}
