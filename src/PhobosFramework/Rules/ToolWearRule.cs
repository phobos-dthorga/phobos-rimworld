using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

// Framework 0.784.0 (docs/development/vehicle-working-machines.md, "2. Wearing tools"; the finishing plan's step 1 in
// docs/development/machine-systems.md): how a working machine's tool wears and how a worn one works, for vehicles and buildings alike.
// The wood chipper's blades already wear as a reading on the machine; a tool here is the same thing on a part or an item, so wear belongs to the
// tool, not the machine. Game-free: the game side brings the tool's health, the ground's hardness and the wear setting.

/// <summary>A tool's stage: below this share of its health it works at this factor. Authored [A].</summary>
public readonly record struct ToolStage(double Below, double Factor);

/// <summary>How a working machine's tool wears, and how a worn one works. Game-free.</summary>
public static class ToolWearRule
{
    /// <summary>The stages a tool takes when its own give none [A]: at 75 % below half its health, at half below a quarter (the design's bucket
    /// teeth, and the Kelly's drill bit).</summary>
    public static readonly IReadOnlyList<ToolStage> Blunting = new[] { new ToolStage(0.5, 0.75), new ToolStage(0.25, 0.5) };

    /// <summary>
    /// The health a tool loses for this much work: so much an hour at the plain pace, times the hours worked, the worker's pace, the ground's
    /// hardness (1 for the tool's ordinary ground; rock may be ten times soil) and the player's wear factor (0 with wear off). Never negative:
    /// no work, no wear.
    /// </summary>
    public static double Loss(double perHour, double hours, double pace, double hardness, double wearFactor)
    {
        if (perHour <= 0 || hours <= 0 || pace <= 0 || hardness <= 0 || wearFactor <= 0) return 0;
        return perHour * hours * pace * hardness * wearFactor;
    }

    /// <summary>
    /// The share of its work a tool still does at this share of its health: 1 while sharp, the factor of the lowest stage it has fallen below once
    /// blunt, and nothing once worn out. Stages may come in any order.
    /// </summary>
    public static double WorkFactor(double healthShare, IReadOnlyList<ToolStage>? stages = null)
    {
        if (double.IsNaN(healthShare) || healthShare <= 0) return 0;
        double factor = 1;
        double lowest = double.PositiveInfinity;
        foreach (ToolStage stage in stages ?? Blunting)
        {
            if (healthShare < stage.Below && stage.Below < lowest)
            {
                lowest = stage.Below;
                factor = Math.Clamp(stage.Factor, 0, 1);
            }
        }
        return factor;
    }

    /// <summary>
    /// The hardness a tool's wear is multiplied by on this ground (Framework 0.787.0; the owner's card wm-ground-wear, "Read the ground with the
    /// Fossor"): the ground's hardness against that of the ground the tool is made for, so a tool keeps its own figure on its own ground. A bucket
    /// made for soil wears ten times as fast in rock; a drill bit made for soft stone, twice as fast in granite. 1 where either is not known.
    /// </summary>
    public static double GroundFactor(double groundHardness, double ordinaryHardness) =>
        groundHardness > 0 && ordinaryHardness > 0 ? groundHardness / ordinaryHardness : 1;

    /// <summary>A tool's health share, from its health and its whole health; a tool with no whole health reads as worn out.</summary>
    public static double Share(double health, double maxHealth) => maxHealth > 0 ? Math.Clamp(health / maxHealth, 0, 1) : 0;
}
