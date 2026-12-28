using HarmonyLib;
using Phobos.Framework.Patching;
using Verse;

namespace Phobos.Framework.Tapes;

/// <summary>
/// Nobody reads a tape as a novel (Framework 0.466.0; docs/development/radio-care-mail.md, CL11). A tape is a book to the game so that its shelves and its hauling take it, and the game's
/// search for something to read would pick one up with the rest. One patch says no, before the game works out whether the reader could reach it, so a shelf of tapes costs a search less
/// than a shelf of books does.
/// <para>
/// Cost: one test of a thing's type for each book a search looks at, and the game makes such a search only when somebody wants something to read. The patch is put in when the first tape
/// of a session is made or loaded: a game with no tape in it is left exactly as the game wrote it.
/// </para>
/// </summary>
public static class TapeReading
{
    /// <summary>Whose patch it is, as Harmony names it: D'thorga Signals and Society's since the tapes moved there from the Framework's core (Signals and Society 0.576.0).</summary>
    const string HarmonyId = "PhobosDthorga.RadioFramework.Tapes";

    static SwitchedPatch? patch;
    static bool told;

    /// <summary>There is a tape in the game: the patch goes in, once.</summary>
    public static void Need()
    {
        if (patch is { Applied: true }) return;
        patch ??= new SwitchedPatch(new Harmony(HarmonyId),
            () => AccessTools.Method("Verse.BookUtility:IsValidBook"),
            prefix: AccessTools.Method(typeof(TapeReading), nameof(Prefix)));
        if (patch.Set(true) || told) return;
        told = true;
        Phobos.Radio.RadioMod.Logger.Warn("Tapes: the game's check for a book to read could not be patched (" + patch.Problem + "), so colonists may pick tapes up to read. Nothing else is affected.");
    }

    static bool Prefix(Thing thing, ref bool __result)
    {
        if (thing is not IPhobosNotRead) return true;
        __result = false;
        return false;
    }
}
