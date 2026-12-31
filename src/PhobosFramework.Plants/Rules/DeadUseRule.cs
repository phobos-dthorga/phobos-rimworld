namespace Phobos.Framework.Rules;

/// <summary>Whose a dead person was, to the colony that would use their body.</summary>
public enum DeadSide
{
    /// <summary>One of the colony's own: a colonist or a slave.</summary>
    Ours,
    /// <summary>A guest under the colony's roof, but not its prisoner.</summary>
    Guest,
    /// <summary>Of a side that is not at war with the colony.</summary>
    Peace,
    /// <summary>Of no side at all.</summary>
    Nobody,
    /// <summary>Of a side at war with the colony.</summary>
    Enemy,
}

/// <summary>What seeing it does to a person. The worst that fits is the one they have.</summary>
public enum DeadUseFelt
{
    /// <summary>They saw it.</summary>
    Saw,
    /// <summary>They did it with their own hands.</summary>
    Loaded,
    /// <summary>They saw it, or did it, and knew the dead.</summary>
    Knew,
}

/// <summary>
/// The rules for the human dead in a bone works (Framework 0.1047.0; docs/development/machines-and-chemistry/works-grim-side.md, HM481 to HM484). No dice: who saw it, knows.
/// Every figure is authored.
/// </summary>
public static class DeadUseRule
{
    /// <summary>How far somebody who is not in the same room sees what goes in, in cells, with nothing between.</summary>
    public const float SightCells = 20f;
    /// <summary>An opinion of the dead from which somebody counts as having known and liked them; family always does.</summary>
    public const int LikedFrom = 20;
    /// <summary>What a side at peace thinks less of the colony, once it learns its own dead were used; and any other side that hears of it.</summary>
    public const int OwnDeadGoodwill = -30, HeardGoodwill = -8;
    /// <summary>Several people who saw the same thing tell it once: a side that has been told is not told again for this many days.</summary>
    public const int ToldForDays = 3;

    /// <summary>Whether a bill may take them. The colony's own, its guests and those of a side at peace go in only by an order on that one body.</summary>
    public static bool ByBill(DeadSide side) => side is DeadSide.Enemy or DeadSide.Nobody;

    public static DeadSide Side(bool ours, bool guest, bool anySide, bool atWar) =>
        ours ? DeadSide.Ours : guest ? DeadSide.Guest : !anySide ? DeadSide.Nobody : atWar ? DeadSide.Enemy : DeadSide.Peace;

    /// <summary>Whether somebody saw it: awake, able to see, and in the same closed room or within sight.</summary>
    public static bool Sees(bool awake, bool canSee, bool sameRoom, float cells, bool clear) => awake && canSee && (sameRoom || cells <= SightCells && clear);

    public static bool Knew(bool family, int opinion) => family || opinion >= LikedFrom;

    public static DeadUseFelt Felt(bool loader, bool knew) => knew ? DeadUseFelt.Knew : loader ? DeadUseFelt.Loaded : DeadUseFelt.Saw;

    public static int Goodwill(bool ownDead) => ownDead ? OwnDeadGoodwill : HeardGoodwill;
}
