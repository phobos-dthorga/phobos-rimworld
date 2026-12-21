namespace Phobos.Framework.Rules;

/// <summary>
/// How much of one drawn frame a long job may take (FrameWorkQueue). Game-free: compiled into the tests without the game.
/// </summary>
public static class SliceBudgetRule
{
    /// <summary>A modest default for work that runs while the player plays on (agent default).</summary>
    public const float DefaultBudgetMs = 12f;

    /// <summary>
    /// Whether a slice may take one more step: always up to <paramref name="minimumSteps"/>, so a job can't creep when single steps
    /// are slow, then only while the budget lasts.
    /// </summary>
    public static bool MayContinue(double elapsedMs, float budgetMs, int doneThisSlice, int minimumSteps) =>
        doneThisSlice < minimumSteps || elapsedMs < budgetMs;

    /// <summary>Seconds a job has to have run, and seconds it has to have left, before it is said to be slow (authored, the mail map's).</summary>
    public const float SlowAfterSeconds = 0.35f, SlowLeftSeconds = 0.5f;

    /// <summary>
    /// Whether a job is slow: it has run for <see cref="SlowAfterSeconds"/>, and as it is getting on it has more than
    /// <see cref="SlowLeftSeconds"/> still to go. <paramref name="done"/> is the share done, from 0 to 1.
    /// </summary>
    public static bool IsSlow(float seconds, float done) => seconds > SlowAfterSeconds && seconds * (1f - done) > SlowLeftSeconds * done;

    public static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
}
