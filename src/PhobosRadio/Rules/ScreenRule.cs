namespace Phobos.Framework.Rules;

/// <summary>
/// Whether a thing is a screen a recording with pictures can be watched on, game-free (Framework 0.466.0; docs/development/radio-care-mail.md, CL20). A thing that says so for itself is
/// believed; otherwise the list of kinds decides. Anything with a power connection must have it on.
/// </summary>
public static class ScreenRule
{
    /// <param name="own">What the thing says for itself, or null where it says nothing.</param>
    /// <param name="listed">Whether a line of the list names its kind.</param>
    /// <param name="hasPower">Whether it has a power connection at all.</param>
    /// <param name="powerOn">Whether that connection has power now.</param>
    public static bool IsScreen(bool? own, bool listed, bool hasPower, bool powerOn)
    {
        if (!(own ?? listed)) return false;
        // A listed kind is a powered kind: one with no connection is the simple, unpowered form of it. One that speaks for itself (a pocket set on a table) may run on its own cells.
        return hasPower ? powerOn : own == true;
    }
}
