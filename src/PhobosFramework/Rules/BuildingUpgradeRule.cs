using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Building upgrades, game-free (D'thorga Framework 0.210.0; docs/development/vehicle-service-yard.md, "Building upgrades"; owner, 20 Nov
/// 2026: charging "as an upgrade", through a system in the Framework core other buildings use too): what is still to be brought, what taking one off gives back, and what a figure reads when several fitted upgrades set it. Which may be ordered, and
/// when each is done, is <see cref="UpgradeQueueRule"/>'s.
/// </summary>
public static class BuildingUpgradeRule
{
    /// <summary>What is still to be brought for each line of a cost, given what has been delivered; lines met are left out.</summary>
    public static List<(T what, int count)> Missing<T>(IEnumerable<(T what, int count)> cost, Func<T, int> delivered)
    {
        var missing = new List<(T, int)>();
        foreach ((T what, int count) in cost)
        {
            int still = count - delivered(what);
            if (still > 0) missing.Add((what, still));
        }
        return missing;
    }

    /// <summary>How many of a material taking an upgrade off gives back: a share of what it cost, rounded down, never below nothing.</summary>
    public static int Refund(int count, float share) => count <= 0 || share <= 0f ? 0 : (int)Math.Floor(count * Math.Min(1f, share));

    /// <summary>What an upgrade weighs fitted, in kg (0.410.0): its materials, each at what one of it weighs. Nothing is lost in fitting.</summary>
    public static float Weight<T>(IEnumerable<(T what, int count)> cost, Func<T, float> weighs)
    {
        float total = 0f;
        foreach ((T what, int count) in cost) total += Math.Max(0, count) * Math.Max(0f, weighs(what));
        return total;
    }

    /// <summary>The work taking an upgrade off takes: a share of fitting it (authored by the upgrade).</summary>
    public static float RemoveWork(float fitWork, float share) => Math.Max(0f, fitWork) * Math.Max(0f, share);

    /// <summary>
    /// What a figure reads with these fitted upgrades setting it: the largest, so two upgrades that each raise a figure never add up past
    /// either (an authored simplification); the building's own value when none sets it.
    /// </summary>
    public static float Figure(IEnumerable<float> setBy, float fallback)
    {
        bool any = false;
        float best = 0f;
        foreach (float value in setBy)
        {
            if (!any || value > best) best = value;
            any = true;
        }
        return any ? best : fallback;
    }

    /// <summary>How far along a piece of work is, from nothing to one.</summary>
    public static float Progress(float done, float total) => total <= 0f ? 1f : Math.Clamp(done / total, 0f, 1f);
}
