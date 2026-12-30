using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// One reason a faction holds against the colony, game-free (Framework 0.701.0; FA10 to FA20 in docs/development/faction-attacks.md): which
/// reason it is (an index the caller gives meaning, such as the order of its Defs), how strongly it is felt when fresh, the tick it began, how
/// long it lasts in ticks (<see cref="AttackReasonRule.ForGood"/> while the fact stands), and how far the matter lies from the raid's town, in
/// tiles (<see cref="float.PositiveInfinity"/> when it has no place).
/// </summary>
public readonly record struct HeldReason(int Kind, float Strength, int Since, int LastsTicks, float TilesFromTown);

/// <summary>
/// Which of a faction's reasons names its raid (Framework 0.701.0; FA10, FA19 and the "reasons stack" rule of part B in
/// docs/development/faction-attacks.md). <b>No dice</b>: the reason most strongly felt now; where two are felt alike, the one whose matter lies
/// nearest the raid's town; then the oldest; then the first given. A reason fades as it ages, to half its strength by the end of its shelf life
/// [A, authored: no measurement exists yet], and then no longer holds. It only names a cause: nothing here aims, sizes, times, adds or cancels
/// a raid (src/AGENTS.md, the storyteller rule).
/// </summary>
public static class AttackReasonRule
{
    /// <summary>A reason that lasts while its fact stands (a town still held, a war still fought), with no shelf life of its own.</summary>
    public const int ForGood = -1;

    /// <summary>How much of its strength a reason still has at the very end of its shelf life [A]: half.</summary>
    public const float FadedTo = 0.5f;

    /// <summary>Two reasons felt within this much of each other are felt alike, and the next test decides.</summary>
    public const float AlikeWithin = 0.0001f;

    /// <summary>Whether a reason still holds now: it has any strength, it began by now, and its shelf life (if any) has not run out.</summary>
    public static bool Holds(HeldReason reason, int now) =>
        reason.Strength > 0f && reason.Since <= now && (reason.LastsTicks < 0 || now - reason.Since <= reason.LastsTicks);

    /// <summary>How strongly a reason is felt now: its strength, fading in a straight line to <see cref="FadedTo"/> of it by its end; 0 once it no longer holds.</summary>
    public static float Felt(HeldReason reason, int now)
    {
        if (!Holds(reason, now)) return 0f;
        if (reason.LastsTicks <= 0) return reason.Strength;
        float aged = (now - reason.Since) / (float)reason.LastsTicks;
        return reason.Strength * (1f - (1f - FadedTo) * aged);
    }

    /// <summary>
    /// How much of a prize's strength a home's riches give (Framework 0.709.0, FA16): none below <paramref name="least"/>, the whole of it from
    /// <paramref name="full"/>, in a straight line between. A home worth little is no prize, however well they know it.
    /// </summary>
    public static float PrizeShare(float wealth, float least, float full)
    {
        if (wealth < least || wealth <= 0f) return 0f;
        if (full <= least || wealth >= full) return 1f;
        return wealth / full;
    }

    /// <summary>
    /// How much of a prize's strength a works made out from far gives (Framework 0.1034.0; HM485 in docs/development/machines-and-chemistry/works-grim-side.md): none for
    /// fewer than <paramref name="few"/> large machines, so a kiln by itself is no reason; else by what the machines they saw are worth, as <see cref="PrizeShare"/> has it.
    /// </summary>
    public static float WorksShare(int machines, float worth, int few, float least, float full) => machines < few ? 0f : PrizeShare(worth, least, full);

    /// <summary>The index of the reason that names the raid, or -1 when none holds. Never random: the same reasons at the same tick give the same answer.</summary>
    public static int Pick(IReadOnlyList<HeldReason> reasons, int now)
    {
        int best = -1;
        float bestFelt = 0f;
        for (int i = 0; i < reasons.Count; i++)
        {
            float felt = Felt(reasons[i], now);
            if (felt <= 0f) continue;
            if (best < 0 || Before(reasons[i], felt, reasons[best], bestFelt))
            {
                best = i;
                bestFelt = felt;
            }
        }
        return best;
    }

    /// <summary>Whether reason <paramref name="a"/> names the raid before <paramref name="b"/>: felt more; else nearer the town; else older. Equal is not before.</summary>
    static bool Before(HeldReason a, float aFelt, HeldReason b, float bFelt)
    {
        if (System.Math.Abs(aFelt - bFelt) > AlikeWithin) return aFelt > bFelt;
        if (a.TilesFromTown != b.TilesFromTown) return a.TilesFromTown < b.TilesFromTown;
        return a.Since < b.Since;
    }
}
