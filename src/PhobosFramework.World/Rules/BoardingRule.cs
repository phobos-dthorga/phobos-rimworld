using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Boarding a coaster at sea from a window (Framework 0.615.0; docs/development/living-region.md, LR44, the owner's card <c>st4-board</c>: on, a choice
/// in a window standing in for boarding until WB56's deck map). Working boats' WB52 says her crew "gives up if far outnumbered": here that is the
/// whole of it. Far enough outnumbered, she is taken without a fight; otherwise the window says how many it would need, and nobody boards. No dice:
/// the same people against the same crew always end the same way.
/// <para>Every figure is authored [A], for the owner to revise.</para>
/// </summary>
public static class BoardingRule
{
    /// <summary>How many boarders to each of her crew make her give up [A]: "far outnumbered".</summary>
    public const double FarOutnumbered = 2.0;

    /// <summary>Her crew where her side's typical boat cannot say [A]: a small coaster's watch on deck and below.</summary>
    public const int FallbackCrew = 4;

    /// <summary>How many able to fight it takes to make a crew of this size give up; at least one.</summary>
    public static int Needed(int crew) => Math.Max(1, (int)Math.Ceiling(Math.Max(1, crew) * FarOutnumbered));

    /// <summary>Whether her crew gives up to these boarders.</summary>
    public static bool GivesUp(int boarders, int crew) => boarders >= Needed(crew);
}
