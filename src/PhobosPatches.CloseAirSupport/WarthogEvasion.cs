using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Phobos.VehicleSystems;
using Vehicles;
using Verse;

namespace Phobos.CloseAirSupportPatches;

/// <summary>
/// The A-10's and Su-25's dodge chance follows their flight controls and warning receiver, and a salvo of chaff and flares adds to it for a
/// few seconds, as the Harrier's and the Prowler's do (Patches 0.67.3; docs/development/potemkinvillager-updates-2026-12-29.md, PV1).
/// From its build of 29 Dec 2026 Close Air Support gives both jets a dodge of their own (WarthogExtension.flightEvasion, 0.4), asked through
/// its static FlareMiss.ChanceFor(target, launcher) on both its own and its Combat Extended paths (read from a decompile of that build;
/// the Su-25 uses the same class). Until then they had none, and carried one of ours (mapEvasion, Framework 0.203.0), which D'thorga Vehicles
/// 0.193.2 takes off them: with both, every shot was dodged twice. A sound jet with a working receiver dodges exactly as its author set.
/// <para>A postfix, so the author's figure is always worked out first and nothing is skipped. It runs last: Supplemental Framework for VTOL
/// Vehicle postfixes the same method at start-up, after our Mod constructor, and puts its own figure (its evasion sliders) in place of
/// whatever is there; last, ours scales what his sliders leave. Reached by name: this assembly does not reference the jets'. On a build of
/// the jets from before 29 Dec 2026 the method still exists and answers with its flares' figure alone, which is then scaled the same way.</para>
/// </summary>
[HarmonyPatch]
public static class WarthogEvasionPatch
{
    public static bool Found => TargetMethod() != null;

    static bool Prepare() => TargetMethod() != null;

    static MethodBase? TargetMethod() => AccessTools.Method("A10Warthog.FlareMiss:ChanceFor");

    [HarmonyPriority(Priority.Last)]
    public static void Postfix(Thing __0, Thing __1, ref float __result)
    {
        if (__result <= 0f || __0 is not VehiclePawn vehicle) return;
        NoteOnce(vehicle, __result);
        __result = AirCombat.Evasion(vehicle, __result, __1);
    }

    /// <summary>Test row 3458: a jet that dodges by its author's figure carries none of ours, read back from its loadout.</summary>
    static void NoteOnce(VehiclePawn vehicle, float authors)
    {
        float ours = AirCombat.Systems(vehicle)?.Props.loadout?.avionics?.mapEvasion ?? 0f;
        bool held = ours <= 0f;
        if (Seen.WantsResult("patches.cas-dodges-once", held, vehicle))
            Seen.Result("patches.cas-dodges-once", held, vehicle, authors.ToString("0.00") + " by its author, " + ours.ToString("0.00") + " of ours");
    }
}
