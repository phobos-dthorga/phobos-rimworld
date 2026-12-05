using HarmonyLib;
using RimWorld;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// The raid letter names the town the raid came from (Framework 0.476.0; LM1): a postfix on the enemy raid's letter text, which adds one
/// line at the end and changes nothing else. The letter has no extension point for a line of its own; nothing about the raid changes.
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "GetLetterText")]
internal static class Patch_IncidentWorker_RaidEnemy_GetLetterText_RaidHome
{
    static void Postfix(IncidentParms parms, ref string __result)
    {
        if (__result == null || RaidHomes.LetterLine(parms) is not { } line) return;
        __result += "\n\n" + line;
    }
}
