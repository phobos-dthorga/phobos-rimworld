namespace Phobos.Framework.Rules;

/// <summary>When the Learning Helper may offer one of our lessons (Framework 0.1039.0; IG14): one at a time, and seldom.</summary>
public static class LessonRule
{
    /// <summary>Seconds of the player's own time between one lesson and the next: a quarter of an hour, as the game leaves between its own.</summary>
    public const float Gap = 900f;
    /// <summary>Seconds after a colony starts or loads before the first.</summary>
    public const float FirstAfter = 90f;
    /// <summary>Seconds between two looks.</summary>
    public const float LookEvery = 5f;

    /// <summary>Whether another may be offered: none of ours on show, and long enough since the last.</summary>
    public static bool MayOffer(bool oneShown, float sinceLast) => !oneShown && sinceLast >= Gap;
}
