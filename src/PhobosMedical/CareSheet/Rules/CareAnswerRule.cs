namespace Phobos.Medical.Care.Rules;

/// <summary>Whose answer a person goes by.</summary>
public enum CareSource
{
    Standing,
    Group,
    Own,
}

/// <summary>
/// Who decides what the doctors do for a person unasked (SV162; docs/development/medical/care-sheet.md): their own answer, then their group's, then their standing's.
/// It knows nothing of RimWorld, so another game's sheet can ask it.
/// </summary>
public static class CareAnswerRule
{
    /// <summary>Nothing was chosen here: the next in line decides.</summary>
    public const int Unset = -1;

    /// <summary>A saved number this order knows, or <see cref="Unset"/> for one it does not: a mod that is gone, or an answer since withdrawn, never reads as the last answer.</summary>
    public static int Known(int saved, int answers) => saved >= 0 && saved < answers ? saved : Unset;

    public static (int Answer, CareSource From) Decide(int own, int group, int standing) =>
        own != Unset ? (own, CareSource.Own) : group != Unset ? (group, CareSource.Group) : (standing, CareSource.Standing);

    /// <summary>How many more of an item to make for everybody who waits for one: never below nothing.</summary>
    public static int ShortOf(int waits, int free) => waits > free ? waits - (free > 0 ? free : 0) : 0;
}
