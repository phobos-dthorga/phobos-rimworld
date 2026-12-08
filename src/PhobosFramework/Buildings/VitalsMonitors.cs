using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Buildings;

/// <summary>
/// Whether a bedside facility is a vitals monitor, by what it does rather than its name (Framework 0.549.0): the game's own, and any
/// other mod's that gives a bed the same three things, tend quality, immunity gain and surgery success (a wall-mounted monitor, VFE
/// Medical's vitals centre). Junk props that only look like one give nothing and do not count. Worked out once per Def.
/// </summary>
public static class VitalsMonitors
{
    static readonly Dictionary<ThingDef, bool> known = new();

    /// <summary>Whether things of this Def are vitals monitors.</summary>
    public static bool Is(ThingDef def)
    {
        if (known.TryGetValue(def, out bool answer)) return answer;
        answer = def == ThingDefOf.VitalsMonitor || GivesWhatAMonitorGives(def.GetCompProperties<CompProperties_Facility>());
        known[def] = answer;
        return answer;
    }

    /// <summary>Whether this thing is a vitals monitor that is working: switched on with power, or needing none.</summary>
    public static bool Working(Thing facility) => Is(facility.def) && (facility.TryGetComp<CompPowerTrader>()?.PowerOn ?? true);

    static bool GivesWhatAMonitorGives(CompProperties_Facility? facility)
    {
        if (facility?.statOffsets == null) return false;
        bool tend = false, immunity = false, surgery = false;
        foreach (StatModifier offset in facility.statOffsets)
        {
            if (offset.value <= 0f) continue;
            if (offset.stat == StatDefOf.MedicalTendQualityOffset) tend = true;
            else if (offset.stat == StatDefOf.ImmunityGainSpeedFactor) immunity = true;
            else if (offset.stat == StatDefOf.SurgerySuccessChanceFactor) surgery = true;
        }
        return tend && immunity && surgery;
    }
}
