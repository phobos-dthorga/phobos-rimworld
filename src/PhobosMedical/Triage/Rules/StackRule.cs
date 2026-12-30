namespace Phobos.Triage.Rules;

/// <summary>Why a person is, or is not, given an empty stack from stock. The order is from the widest reason to the narrowest.</summary>
public enum StackVerdict
{
    Fit,
    /// <summary>Neither the person's own choice nor their group's asks for one.</summary>
    NotWanted,
    /// <summary>A living body with nobody in it: an empty stack there keeps no one.</summary>
    EmptyBody,
    /// <summary>The operation does not apply: they have a stack or a receiver, or their body takes none.</summary>
    CannotTake,
    /// <summary>The player has an operation of their own on the same part, and that one goes first.</summary>
    PlayersBill,
    /// <summary>The person's beliefs object to it.</summary>
    Belief,
    /// <summary>They are hurt: a wound to tend or still healing. They are asked again once it is well.</summary>
    Healing,
}

/// <summary>One person beside one empty stack, read from the game by the caller.</summary>
public readonly struct StackReading
{
    public readonly bool Wanted;
    public readonly bool EmptyBody;
    public readonly bool CanTake;
    public readonly bool PlayersBill;
    public readonly bool BeliefObjects;
    public readonly bool Hurt;

    public StackReading(bool wanted, bool emptyBody, bool canTake, bool playersBill = false, bool beliefObjects = false, bool hurt = false)
    {
        Wanted = wanted;
        EmptyBody = emptyBody;
        CanTake = canTake;
        PlayersBill = playersBill;
        BeliefObjects = beliefObjects;
        Hurt = hurt;
    }
}

/// <summary>
/// The one place that says whether the doctors fit an empty stack in a living person without orders (Medical 0.59.0; the owner's cards
/// of 30 Dec 2026: by group with a button on each person, ordinary stacks only, a number of their own at once), and who is served first.
/// </summary>
public static class StackRule
{
    public static StackVerdict Judge(in StackReading r)
    {
        if (!r.Wanted) return StackVerdict.NotWanted;
        if (r.EmptyBody) return StackVerdict.EmptyBody;
        if (!r.CanTake) return StackVerdict.CannotTake;
        if (r.PlayersBill) return StackVerdict.PlayersBill;
        if (r.BeliefObjects) return StackVerdict.Belief;
        if (r.Hurt) return StackVerdict.Healing;
        return StackVerdict.Fit;
    }

    /// <summary>
    /// Who is served first: the group's place (colonists, slaves, prisoners, guests), then those whose beliefs ask for a stack (the
    /// agent's choice), then a fixed order so that two looks never disagree. Below zero when the first person goes first.
    /// </summary>
    public static int Order(int group, bool wishes, int id, int otherGroup, bool otherWishes, int otherId)
    {
        if (group != otherGroup) return group.CompareTo(otherGroup);
        if (wishes != otherWishes) return wishes ? -1 : 1;
        return id.CompareTo(otherId);
    }
}
