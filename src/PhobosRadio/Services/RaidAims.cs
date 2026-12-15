using HarmonyLib;
using Phobos.Radio.Recon;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// One place a raid is aimed (Radio 0.492.0; FA119 in docs/development/faction-attacks.md, slice 3's fourth step). Where a raid's people go first, and
/// the line its letter gains for it, are asked here in one stated order, the first that claims the raid winning:
/// <list type="number">
/// <item>A jammer, radar or station of the colony's that their direction finders fixed by its signal (<see cref="JammerHunters"/>).</item>
/// <item>What their satellite pictured lately (<see cref="WatcherSightings"/>), which stands aside when the hunt has claimed the raid.</item>
/// </list>
/// Before this they were two patches, ordered by Harmony priority. Gathered, nothing changes in play: the same order, the same lines, the same
/// lords. A plan's own aim (FA18's "food and fuel where they know it is kept", a prize's stores) joins as the third, here, never as a patch of its
/// own; the code guard <c>raid-aims</c> holds it.
/// <para>Only where the raiders go first changes; the raid itself (its time, kind, size and arrival) stays the storyteller's (src/AGENTS.md).</para>
/// <para>Cost: once per raid letter and once per raid made, the two aims' own looks, as before.</para>
/// </summary>
internal static class RaidAims
{
    /// <summary>The letter's lines for the aims, in order; null for none.</summary>
    internal static string? LetterLines(IncidentParms parms)
    {
        string? lines = null;
        if (JammerHunters.LetterLine(parms) is { } hunted) lines = hunted;
        if (WatcherSightings.LetterLine(parms) is { } pictured) lines = lines == null ? pictured : lines + "\n\n" + pictured;
        return lines;
    }

    /// <summary>After the raid's lords are made: each aim, in order, sends the raiders it claimed.</summary>
    internal static void AfterRaid(IncidentParms parms)
    {
        JammerHunters.AfterRaid(parms);
        WatcherSightings.AfterRaid(parms);
    }
}

/// <summary>
/// The aims' lines at the end of the enemy raid's letter (Radio 0.492.0, gathering Radio 0.327.0's and 0.414.0's): a postfix that adds lines and
/// changes nothing about the raid; the letter has no extension point for it, as the Framework's raid-home line (LM1) found. Low priority, after the
/// Framework's lines, as the satellite's line always was.
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_RaidEnemy), "GetLetterText")]
[HarmonyPriority(Priority.Low)]
internal static class Patch_IncidentWorker_RaidEnemy_GetLetterText_RaidAims
{
    static void Postfix(IncidentParms parms, ref string __result)
    {
        if (__result == null || RaidAims.LetterLines(parms) is not { } lines) return;
        __result += "\n\n" + lines;
    }
}

/// <summary>
/// The raid made, its raiders go first where an aim sends them (Radio 0.492.0, gathering Radio 0.330.0's and 0.414.0's): a postfix on the raid's
/// execution, after its lords are made. It changes where they go first, never which raid came; the raid's own method has no extension point after
/// its lords.
/// <para><b>Before VehicleRaid Framework's own postfix</b> here (Harmony id "VRF.VehicleRaidFramework"; found by the session planning its town tie-in,
/// 8 Dec 2026, read in its decompile, not seen in play): it gives a raid's vehicles a parent lord, and sends them home when that lord leaves the
/// map. Running first, ours is the lord it finds, and it stays for the whole raid.</para>
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_Raid), "TryExecuteWorker")]
[HarmonyBefore("VRF.VehicleRaidFramework")]
[HarmonyPriority(Priority.First)]
internal static class Patch_IncidentWorker_Raid_TryExecuteWorker_RaidAims
{
    static void Postfix(IncidentParms parms, bool __result)
    {
        if (__result) RaidAims.AfterRaid(parms);
    }
}
