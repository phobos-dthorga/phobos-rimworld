namespace Phobos.MissilePatches.Rules;

// ShelterMode, FragmentMode, CorpseMode, ThingHit, ShelterRule and HitRule moved to D'thorga Framework's core in Patches 0.64.0
// (Framework 0.757.0, Phobos.Framework.Rules.NuclearStrikeRule), shared with a warhead of ours.

/// <summary>Frame budgets of a strategic blast. Game-free.</summary>
public static class IrbmBudgetRule
{
    /// <summary>The player's frame budget, in milliseconds of real time (agent defaults, for the owner to tune).</summary>
    public const float MinFrameBudgetMs = 2f;
    public const float MaxFrameBudgetMs = 50f;
    public const float DefaultFrameBudgetMs = 12f;

    /// <summary>Above this the settings window warns of stutter (agent's estimate: two frames at 60 frames a second, less a margin).</summary>
    public const float StutterWarningMs = 25f;

    /// <summary>
    /// While the screen is white or fading back (the missile mod fades over 5 s), a slice may take this much: the player sees nothing
    /// but white, so a slower frame costs nothing (agent default).
    /// </summary>
    public const float WhiteScreenBudgetMs = 40f;
    public const float WhiteScreenSeconds = 5f;

    /// <summary>A slice always hits at least this many things, so a blast can't creep when one thing is slow (agent default).</summary>
    public const int MinimumThingsPerSlice = 8;

    /// <summary>A blast still running after this many seconds says so in a message, and again when it ends.</summary>
    public const float LongBlastSeconds = 2f;

    public static float FrameBudget(float setting, bool whiteScreenBudget, float secondsSinceStart)
    {
        float normal = setting < MinFrameBudgetMs ? MinFrameBudgetMs : setting > MaxFrameBudgetMs ? MaxFrameBudgetMs : setting;
        if (whiteScreenBudget && secondsSinceStart < WhiteScreenSeconds && normal < WhiteScreenBudgetMs) return WhiteScreenBudgetMs;
        return normal;
    }
}

/// <summary>
/// Things are hit from the map's centre outward, so a blast that takes a moment reads as a wave crossing the map (agent choice; the
/// mod's own order was the order things were spawned in). Lower ranks go first.
/// </summary>
public static class SweepOrderRule
{
    public static long Rank(int x, int z, int centreX, int centreZ)
    {
        long dx = x - centreX;
        long dz = z - centreZ;
        return dx * dx + dz * dz;
    }
}
