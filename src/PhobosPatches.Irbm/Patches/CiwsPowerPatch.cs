using System.Collections.Generic;
using HarmonyLib;
using IRBM;
using Phobos.Framework.Persistence;
using RimWorld;

namespace Phobos.MissilePatches.Patches;

/// <summary>
/// IRBM's close-in guns check their power without walking the whole grid every tick (Patches 0.64.1; performance-savings.md, P3; the
/// owner's card perf-ciws-power of 18 Dec 2026, "Patch it"). IRBM's <c>Building_CIWS.HasSufficientPower</c> runs each tick for every gun
/// before it looks for a target, and each time adds up what every close-in gun on its power net needs for a burst by going through every
/// powered thing on that net. That sum is kept here per power net for half a second (<see cref="NeedTicks"/>); the net's stored energy is
/// still read fresh every call, so a drained grid stops the guns at once. A gun just built or cut off counts up to half a second late.
/// A prefix that skips the original, by necessity: the walk is the cost, and the answer is IRBM's own rule, written again unchanged.
/// InterRim Ballistic Missile is abandoned (updated 30 Jun 2026, 1.6 only, its uploader silent in the newest 50 comments), so
/// another-author-fault rules allow the patch.
/// </summary>
[HarmonyPatch(typeof(Building_CIWS), "HasSufficientPower")]
public static class CiwsPowerPatch
{
    /// <summary>How long a net's summed burst need is kept: half a second at normal speed.</summary>
    public const int NeedTicks = 30;

    static readonly TickCache<PowerNet, float> need = new(NeedTicks, maxCount: 64);

    public static bool Prefix(Building_CIWS __instance, ref bool __result)
    {
        __result = Sufficient(__instance);
        return false;
    }

    static bool Sufficient(Building_CIWS ciws)
    {
        CompPowerTrader comp = ciws.GetComp<CompPowerTrader>();
        if (comp == null || !comp.PowerOn) return false;
        if (ciws.Extension is not { burstPowerConsumption: > 0f }) return true;
        PowerNet net = comp.PowerNet;
        if (net == null) return false;
        return net.CurrentStoredEnergy() >= need.Get(net, BurstNeed);
    }

    /// <summary>IRBM's own sum: each burst-drawing gun's burst, plus a tick of its running draw.</summary>
    static float BurstNeed(PowerNet net)
    {
        float total = 0f;
        List<CompPowerTrader> comps = net.powerComps;
        for (int i = 0; i < comps.Count; i++)
        {
            if (comps[i].parent is Building_CIWS { Extension: { burstPowerConsumption: > 0f } extension })
                total += extension.burstPowerConsumption + comps[i].Props.PowerConsumption / 60000f;
        }
        return total;
    }
}
