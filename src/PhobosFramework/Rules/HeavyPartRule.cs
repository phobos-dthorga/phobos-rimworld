using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Heavy parts and heavy stages, game-free (docs/development/machines-and-chemistry/heavy-lifts.md, HM240 to HM248). A part too heavy for one pair of
/// arms is rolled on timber by a gang, a cell at a time; a heavy stage with no crane goes up by jacks and timber. Every figure is authored [A].
/// </summary>
public static class HeavyPartRule
{
    /// <summary>The fewest who can shift one (HM241).</summary>
    public const int Gang = 4;
    /// <summary>The most who find room at one; more than this add nothing.</summary>
    public const int MostHands = 8;
    /// <summary>A gang of the fewest moves it a cell in this many ticks, 3 seconds at normal speed; twice as many take half as long.</summary>
    public const int TicksPerCell = 180;
    /// <summary>How long those who came wait for the rest, and how long before they are asked again: an hour of the game each.</summary>
    public const int WaitTicks = 2500;

    /// <summary>A heavy stage's work with no crane, against its written work, and the wood its jacks and rollers use up (HM247).</summary>
    public const float JacksWork = 2.5f;
    public const int JacksWood = 60;

    /// <summary>The share of a cell a gang moves it in <paramref name="ticks"/>: nothing below <paramref name="gang"/>, and no faster past
    /// <paramref name="most"/>.</summary>
    public static float Rolled(int strength, int gang, int most, int ticksPerCell, int ticks) =>
        strength < gang || gang <= 0 ? 0f : ticks * (Math.Min(strength, Math.Max(gang, most)) / (float)gang) / Math.Max(1, ticksPerCell);

    /// <summary>The hours of the game a gang of this strength takes over so many cells.</summary>
    public static float Hours(int cells, int strength, int gang, int most, int ticksPerCell, int ticksPerHour)
    {
        float perTick = Rolled(Math.Max(strength, gang), gang, most, ticksPerCell, 1);
        return perTick <= 0f ? 0f : cells / perTick / ticksPerHour;
    }

    /// <summary>A stage's person-days as it is built: its written days, or more for a heavy one that no crane reaches.</summary>
    public static float PersonDays(float written, bool heavy, bool crane) => heavy && !crane ? written * JacksWork : written;

    /// <summary>The wood a stage asks for beside its own goods. Once its work has begun the jacks stand, so no more is asked.</summary>
    public static int Wood(bool heavy, bool crane, bool begun) => heavy && !crane && !begun ? JacksWood : 0;
}
