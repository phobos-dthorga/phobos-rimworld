using System;

namespace Phobos.Radio.Physics;

/// <summary>What a raid loses with its radio, beside the call home: the plan it came with, and some of its will to go on.</summary>
public readonly record struct RaidCutOff(bool PlanLost, bool GivesUpSooner);

/// <summary>
/// What becomes of a raid whose radio operator falls, game-free (Radio 0.612.0; docs/development/signals-intelligence-files.md). The owner's card si-raid-operator-lost, 30 Dec 2026: "A mix of all
/// three, as determined by the Storyteller?". The storyteller's say in trouble decides which, from the difficulty and how the colony has fared. No dice, and never harder than with no rule at all.
/// </summary>
public static class RaidCutOffRule
{
    /// <param name="share">The storyteller's say: 0 for a colony to be spared, 1 or a little more for one that can take it.</param>
    /// <param name="plan">Whether they came with a plan of their own: a wall to dig or break through, or something of yours to wreck.</param>
    /// <param name="flees">Whether they are people who ever run from a fight.</param>
    /// <param name="hardFrom">From this share on, the call home is all they lose.</param>
    /// <param name="kindBelow">Below this one, they lose both.</param>
    public static RaidCutOff Of(double share, bool plan, bool flees, double hardFrom, double kindBelow) =>
        share >= hardFrom ? default : new RaidCutOff(plan, flees && (share < kindBelow || !plan));

    /// <summary>Whether they run now: they have lost as many as they would stand, less a share.</summary>
    /// <param name="normally">The share of losses at which this group would run with its radio.</param>
    /// <param name="sooner">How much less it stands without.</param>
    public static bool RunsNow(int came, int lost, double normally, double sooner) => came > 0 && lost > 0 && lost >= came * Math.Max(0.0, normally - sooner);
}
