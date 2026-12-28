using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Water given to whoever lies in a bed, game-free (Framework 0.420.0; docs/development/bed-water.md). Thirst runs from 1 (none) down to 0
/// (parched). A drink is given in one go, back to full, once someone has fallen below the mark: never a trickle, because each drink is one
/// chance of falling ill where the water is bad.
/// </summary>
public static class BedWaterRule
{
    /// <summary>How much thirst this drink takes away (0 for no drink). Contaminated water is for the parched alone, as everywhere else.</summary>
    public static float Drink(float level, float drinkBelow, bool contaminated)
    {
        if (level >= drinkBelow || level >= 1f) return 0f;
        if (contaminated && level > 0f) return 0f;
        return 1f - Math.Max(0f, level);
    }

    /// <summary>The litres a drink takes: the share of a full thirst it takes away.</summary>
    public static float Litres(float drink, float litresPerFullThirst) => Math.Max(0f, drink) * Math.Max(0f, litresPerFullThirst);
}
