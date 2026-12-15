using HarmonyLib;
using Phobos.Framework.Operations;
using RimWorld;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// The raid letter names the town the raid came from (Framework 0.476.0; LM1): a postfix on the enemy raid's letter text, which adds one
/// line at the end and changes nothing else. The letter has no extension point for a line of its own; nothing about the raid changes. Since
/// Framework 0.701.0 (FA10, FA83) the same line goes on to say why they came, and opens the raid's short account (<see cref="RaidAccounts"/>).
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "GetLetterText")]
internal static class Patch_IncidentWorker_RaidEnemy_GetLetterText_RaidHome
{
    static void Postfix(IncidentParms parms, ref string __result)
    {
        if (__result == null || RaidHomes.LetterLine(parms) is not { } line) return;
        if (RaidHomes.Known(parms) is { } home && RaidAccounts.LetterLine(parms, home) is { } cause) line += " " + cause;
        __result += "\n\n" + line;
    }
}
