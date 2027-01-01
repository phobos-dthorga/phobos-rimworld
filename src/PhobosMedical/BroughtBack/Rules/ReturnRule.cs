namespace Phobos.Medical.BroughtBack.Rules;

/// <summary>What is to be done for somebody of a group who dies with a stack (SV167). Saved by number: add at the end only.</summary>
public enum ReturnAnswer
{
    Never,
    AskMe,
    Yes,
}

/// <summary>How the stack is to leave the body (SV169).</summary>
public enum StackWay
{
    /// <summary>A doctor good enough will do it with care, and the head stays on.</summary>
    WithCare,
    /// <summary>Nobody here is good enough yet, and it has not waited long.</summary>
    WaitForDoctor,
    /// <summary>The other mod's own two-second way, for the body can't be mended any more or nobody good enough came.</summary>
    Quickly,
}

/// <summary>Which body somebody is given (SV171). Saved by number: add at the end only.</summary>
public enum BodyChoice
{
    None,
    /// <summary>Their own, mended.</summary>
    Own,
    /// <summary>An empty one that is ready.</summary>
    Ready,
    /// <summary>A new one, grown.</summary>
    Grown,
}

/// <summary>What there is to choose from.</summary>
/// <param name="OwnCanBeMended">Their body is here, with its head, and not past mending.</param>
/// <param name="Gestators">How many working gestators of the colony's are here, busy or not.</param>
/// <param name="ReadyOnes">How many empty bodies nobody else is promised and their beliefs allow.</param>
/// <param name="GrownAllowed">Their beliefs allow a newly grown one.</param>
public readonly record struct BodiesAtHand(bool OwnCanBeMended, int Gestators, int ReadyOnes, bool GrownAllowed);

/// <summary>An empty body beside the one somebody had.</summary>
public readonly record struct BodyLikeness(bool SameRace, bool SameSex, float YearsApart);

/// <summary>The plain rules of bringing the dead back (docs/development/medical/the-dead-brought-back.md, SV167 to SV175), with no game in them.</summary>
public static class ReturnRule
{
    public static StackWay WayOut(bool canBeMended, bool doctorGoodEnough, float hoursWaited, float hoursToWait) =>
        !canBeMended ? StackWay.Quickly : doctorGoodEnough ? StackWay.WithCare : hoursWaited >= hoursToWait ? StackWay.Quickly : StackWay.WaitForDoctor;

    /// <summary>The best body there is: their own, else one that is ready, else a new one. None where there is nothing to make one in and none ready.</summary>
    public static BodyChoice Choose(in BodiesAtHand at) =>
        at.OwnCanBeMended && at.Gestators > 0 ? BodyChoice.Own
        : at.ReadyOnes > 0 ? BodyChoice.Ready
        : at.Gestators > 0 && at.GrownAllowed ? BodyChoice.Grown
        : BodyChoice.None;

    /// <summary>Which of two empty bodies is nearer to the one they had: race first, then sex, then age. Below zero where the first is.</summary>
    public static int Nearer(in BodyLikeness one, in BodyLikeness other)
    {
        if (one.SameRace != other.SameRace) return one.SameRace ? -1 : 1;
        if (one.SameSex != other.SameSex) return one.SameSex ? -1 : 1;
        return one.YearsApart.CompareTo(other.YearsApart);
    }

    /// <summary>A memory's age once its owner wakes, or null where it would have faded while they were dead.</summary>
    public static int? AgeOnWaking(int ageAtDeath, int ticksDead, int lasts, bool permanent)
    {
        long age = (long)ageAtDeath + (ticksDead > 0 ? ticksDead : 0);
        if (permanent) return ageAtDeath;
        return age < lasts ? (int)age : null;
    }

    /// <summary>How much more a gestator needs than it holds and the store has, rounded up; never below zero.</summary>
    public static int ShortOf(float wholeCost, float progress, float held, int inStore)
    {
        float left = wholeCost * (1f - (progress < 0f ? 0f : progress > 1f ? 1f : progress)) - held - inStore;
        return left <= 0f ? 0 : (int)System.Math.Ceiling(left - 0.001f);
    }

    /// <summary>The age a new body is grown to: theirs, and never below that of a grown person.</summary>
    public static int AgeToGrow(float theirs, int least) => theirs <= least ? least : (int)theirs;
}
