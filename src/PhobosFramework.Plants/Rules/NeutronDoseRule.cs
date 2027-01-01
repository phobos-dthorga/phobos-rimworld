using System;

namespace Phobos.Framework.Rules;

/// <summary>What stands between a neutron source and somebody, by what it is made of (Framework 0.1069.0).</summary>
public enum NeutronScreen
{
    Stone,
    Wood,
    Metal,
    Other,
}

/// <summary>
/// The dose a neutron source gives (Framework 0.1069.0; docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC58): it falls with the square of the distance, and with
/// every wall between. What slows a neutron is light stuff: stone and brick with their water do it well, wood fairly, and steel hardly at all. The shares a wall lets through are
/// authored. Game-free.
/// </summary>
public static class NeutronDoseRule
{
    /// <summary>Further than this, in cells, it is not worth counting. Authored.</summary>
    public const double Reach = 12;
    /// <summary>How far out a source is looked at from all round to see whether it is shielded, in cells, and the share let through above which it is not. Authored.</summary>
    public const int LookedAt = 6;
    public const double Shielded = 0.45;

    /// <summary>The share one cell of a wall lets through.</summary>
    public static double Passes(NeutronScreen screen) => screen switch
    {
        NeutronScreen.Stone => 0.15,
        NeutronScreen.Wood => 0.4,
        NeutronScreen.Metal => 0.75,
        _ => 0.6,
    };

    /// <summary>Grays for so many hours, so many cells away, behind walls that let this share through.</summary>
    public static double Grays(double graysPerHour, double cells, double through, double hours) =>
        cells > Reach || hours <= 0 ? 0 : graysPerHour * hours * through / Math.Max(1, cells * cells);
}
