using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// What a client state's people make of what they see at the colony (Radio 0.554.0, on the owner's word of 24 Dec 2026: clients, "being under your thumb
/// and rule", would be "much more willing to go along with your atrocities"; docs/development/client-states-wars-diplomacy.md, CS15). A client that still
/// does as it is asked keeps what was done to others to itself, and forgives part of what was done to its own, by its loyalty. No dice. Game-free, for
/// its tests. The share is the agent's, authored [A], for the owner to revise.
/// </summary>
public static class ClientWitnessRule
{
    /// <summary>The share of a wrong done to its own people that a client at full loyalty forgives.</summary>
    public const float ForgivenAtMost = 0.75f;

    const float LoyaltyMost = 100f;

    /// <summary>Whether it says nothing of what was done to others: above the loyalty at which a client stops giving what is asked of it.</summary>
    public static bool KeepsQuiet(float loyalty, float asksLoyaltyLeast) => loyalty > asksLoyaltyLeast;

    /// <summary>The goodwill lost over a wrong done to its own people: all of it from a client that no longer keeps quiet, less the more loyal it
    /// is, and never nothing.</summary>
    public static int OwnLoss(int loss, float loyalty, float asksLoyaltyLeast)
    {
        if (loss >= 0 || !KeepsQuiet(loyalty, asksLoyaltyLeast)) return loss;
        float kept = 1f - ForgivenAtMost * Math.Min(1f, loyalty / LoyaltyMost);
        return Math.Min(-1, (int)Math.Round(loss * kept, MidpointRounding.AwayFromZero));
    }
}
