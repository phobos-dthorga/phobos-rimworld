using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// Whether a body has nobody in it (Framework 0.914.1; SV24 in docs/development/altered-carbon-tie-ins.md): a living pawn with no mind, such as an
/// empty sleeve of Altered Carbon 2, grown to be moved into. To the game it is a downed person of no faction, so anything of ours that looks for
/// people in need asks here first. The one place that knows how another mod marks one; without such a mod the answer is always no.
/// </summary>
public static class EmptyBodies
{
    /// <summary>Altered Carbon's own mark [C: <c>AC_Utils.MakeEmptySleeve</c> puts it on as a sleeve leaves its gestator, or a needlecast ends in one;
    /// <c>UndoEmptySleeve</c> takes it off when a mind moves in].</summary>
    const string EmptySleeve = "AC_EmptySleeve";

    /// <summary>Whether this body is alive and empty. A dead one is a body like any other.</summary>
    public static bool IsEmpty(Pawn pawn)
    {
        if (pawn.Dead || !OptionalMods.IsActive(OptionalMods.AlteredCarbon)) return false;
        if (OptionalMods.HediffDefNamed(EmptySleeve) is { } mark) return pawn.health?.hediffSet?.HasHediff(mark) == true;
        FrameworkMod.Logger.WarnOnce("Altered Carbon no longer marks its empty sleeves as " + EmptySleeve + ": one lying on the ground is taken for a hurt stranger.");
        return false;
    }
}
