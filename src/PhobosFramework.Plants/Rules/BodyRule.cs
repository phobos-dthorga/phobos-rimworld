using System;

namespace Phobos.Framework.Rules;

/// <summary>What a body comes apart into in a renderer, kilograms.</summary>
public readonly record struct BodyParts(double Tallow, double Bone, double Water, double Leavings)
{
    public double All => Tallow + Bone + Water + Leavings;
}

/// <summary>
/// What a bone works makes of a body (Framework 0.1046.0; docs/development/machines-and-chemistry/works-grim-side.md, HM472 and HM473). Its fat and its bone are the kind's own
/// shares; the rest is water and dry matter. Sourced: about 12 parts in 100 of a whole dead cow are fat, and 30 of a hog; authored: what is lost, the bone, and the rest's split.
/// </summary>
public static class BodyRule
{
    /// <summary>An animal nobody has said anything of: a lean one, as a cow is.</summary>
    public const double UsualFat = 0.10, UsualBone = 0.085;
    /// <summary>An insect: hardly any fat, and a shell in place of bones.</summary>
    public const double InsectFat = 0.03, InsectBone = 0.07;
    /// <summary>Of what is neither fat nor bone, the share that is water.</summary>
    public const double WaterShare = 0.78;
    /// <summary>What a body dried to the bone still has of its dry matter; its water and its fat are gone.</summary>
    public const double DriedLeavings = 0.4;

    public static BodyParts Of(double kilograms, double fat, double bone, bool dried)
    {
        kilograms = Math.Max(0, kilograms);
        fat = Math.Clamp(fat, 0, 0.6);
        bone = Math.Clamp(bone, 0, 0.3);
        double rest = kilograms * (1 - fat - bone), water = rest * WaterShare;
        return dried ? new BodyParts(0, kilograms * bone, 0, (rest - water) * DriedLeavings) : new BodyParts(kilograms * fat, kilograms * bone, water, rest - water);
    }
}
