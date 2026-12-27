using System;

namespace Phobos.Framework.Rules;

/// <summary>What the ground under a hot exhaust is made of, as far as the heat cares.</summary>
public enum ExhaustGround
{
    /// <summary>Soil, sand, rock, water: it takes the heat.</summary>
    Bare,
    /// <summary>A floor of something that burns: wood, carpet.</summary>
    Burns,
    /// <summary>Any other floor: the heat breaks it up a little each time.</summary>
    Floor,
}

/// <summary>
/// What a jet standing on its exhaust does to the floor beneath it (D'thorga Framework; docs/development/vehicle-f35b.md, JT14): bare ground takes
/// it, a floor that burns catches fire, any other floor is worn by each landing or lift-off until it breaks up, and a heat-proof floor takes its share of
/// the heat away. Never by chance: the wear adds up, and the player can read it. Game-free.
/// </summary>
public static class HotExhaustRule
{
    /// <summary>The heat a cell takes: the exhaust's there, less what a heat-proof floor sheds (0 none of it, 1 all).</summary>
    public static double Reaching(double heat, double heatProof) => Math.Max(0, heat) * (1 - Math.Min(1, Math.Max(0, heatProof)));

    /// <summary>
    /// How hot the exhaust is at a cell, from its middle outward: full there, falling in a straight line to nothing at its edge.
    /// </summary>
    public static double HeatAt(double distance, double radius, double heat)
    {
        if (radius <= 0 || distance >= radius) return 0;
        return Math.Max(0, heat) * (1 - Math.Max(0, distance) / radius);
    }

    /// <summary>Whether a floor that burns catches fire from it: a cell hot enough, dry or not.</summary>
    public static bool Lights(ExhaustGround ground, double reaching, double lightsAt) => ground == ExhaustGround.Burns && reaching > 0 && reaching >= lightsAt;

    /// <summary>The wear of a floor after one more landing or lift-off, 0 new to 1 broken up; only of a floor that does not burn.</summary>
    public static double Worn(ExhaustGround ground, double wornBefore, double reaching, double wearPerEvent)
    {
        if (ground != ExhaustGround.Floor) return 0;
        double worn = Math.Max(0, wornBefore) + Math.Max(0, reaching) * Math.Max(0, wearPerEvent);
        // Kept as a short number in the save: what is as good as broken up is.
        return worn >= 1 - Slack ? 1 : worn;
    }

    const double Slack = 1e-4;

    /// <summary>How many more of the same it takes before it breaks up; 0 for one that is never worn.</summary>
    public static int EventsLeft(double worn, double reaching, double wearPerEvent)
    {
        double each = Math.Max(0, reaching) * Math.Max(0, wearPerEvent);
        return each <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling((1 - Math.Min(1, Math.Max(0, worn))) / each - Slack));
    }
}
