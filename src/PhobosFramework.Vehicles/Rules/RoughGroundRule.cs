using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What a tile of open land is like to land on with no engine.</summary>
/// <param name="Hills">The game's hilliness: 1 flat, 2 small hills, 3 large hills, 4 mountainous.</param>
/// <param name="Marsh">The game's swampiness, 0 to 1.</param>
/// <param name="Trees">The share of its ground that trees stand on: 0.07 in a temperate forest, 0.33 in a swamp.</param>
/// <param name="Road">Whether a road runs there.</param>
public readonly record struct LandUnder(int Hills, double Marsh, double Trees, bool Road)
{
    /// <summary>A town, or the colony's own ground: cleared, and as good as flat.</summary>
    public static LandUnder Cleared => new(1, 0, 0, false);
}

/// <summary>
/// What landing with no engine on open land away from a map costs, by the land alone (D'thorga Framework 0.979.0; docs/development/airmanship.md, AM1; the
/// owner's answer <c>am-rough-ground</c>, 29 Dec 2026: "Yes, by the land"). Never by chance: the same land always costs the same. Every figure is authored.
/// Game-free.
/// </summary>
public static class RoughGroundRule
{
    /// <summary>How rough small hills, large hills and mountains are by themselves, 0 to 1.</summary>
    public const double SmallHills = 0.15, LargeHills = 0.35, Mountains = 0.65;

    /// <summary>How rough the wettest marsh and the thickest wood are by themselves.</summary>
    public const double WettestMarsh = 0.35, ThickestWood = 0.5;

    /// <summary>The share of the ground under trees from which a wood is as bad as it gets: there is no way between them.</summary>
    public const double WoodIsThickAt = 0.1;

    /// <summary>What a road leaves of the roughness: something straight to come down on.</summary>
    public const double RoadLeaves = 0.5;

    /// <summary>What rotors leave of it: they are all but still as they touch down.</summary>
    public const double RotorsLeave = 0.5;

    /// <summary>Smoother than this and only the landing gear feels it.</summary>
    public const double Smooth = 0.1;

    /// <summary>From how rough one feature is by itself it is worth naming.</summary>
    public const double WorthNaming = 0.1;

    /// <summary>How rough the hills are by themselves.</summary>
    public static double Hills(int hilliness) => hilliness switch { <= 1 => 0, 2 => SmallHills, 3 => LargeHills, _ => Mountains };

    /// <summary>How rough the marsh is by itself.</summary>
    public static double Marsh(double swampiness) => WettestMarsh * Clamp01(swampiness);

    /// <summary>How rough the trees are by themselves.</summary>
    public static double Trees(double treeShare) => ThickestWood * Clamp01(treeShare / WoodIsThickAt);

    /// <summary>How rough the land is, 0 for flat and open to nearly 1: each feature takes its share of what the others left smooth.</summary>
    public static double Rough(LandUnder land, bool rotors)
    {
        double rough = 1 - (1 - Hills(land.Hills)) * (1 - Marsh(land.Marsh)) * (1 - Trees(land.Trees));
        return rough * (land.Road ? RoadLeaves : 1) * (rotors ? RotorsLeave : 1);
    }

    /// <summary>The share of its full health one part of the landing gear loses, whatever the land.</summary>
    public static double GearShare(double rough) => 0.04 + 0.2 * Clamp01(rough);

    /// <summary>The share of its full health every part loses.</summary>
    public static double PartShare(double rough) => rough < Smooth ? 0 : 0.3 * Clamp01(rough);

    /// <summary>The blunt harm to each person aboard, in the game's damage points: bruises, and a cracked bone in a mountain wood.</summary>
    public static double CrewHarm(double rough) => rough < Smooth ? 0 : 8 * Clamp01(rough);

    static double Clamp01(double value) => double.IsNaN(value) ? 0 : Math.Min(1, Math.Max(0, value));
}
