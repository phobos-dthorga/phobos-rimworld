using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Debug;
using Phobos.Framework.Defs;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Conditions given or changed outside an update: a condition added to a role's part, set by the dev action, cleared by a repair (on a map
/// or away from one), and what follows at once: stages, stat factors, refusals and circuits. Split out of <see
/// cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.4, the owner's card rv-systems-file); the comp holds one and forwards
/// what other code reads.
/// </summary>
internal sealed class VehicleConditionChanges
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleConditionChanges(CompPhobosVehicleSystems comp) => this.comp = comp;

    /// <summary>A part mended away from a map (a garage), where no update will see its health rise: what a repair clears, clears now.</summary>
    public void Notify_RepairedAway(VehicleComponent part, float healthBefore)
    {
        if (healthBefore <= 0f) comp.fittings?.LoseWith(part);
        comp.PartWatch.RememberPartHealth(part);
        if (comp.conditions == null || comp.conditions.Count == 0) return;
        comp.conditions.OnHealthRose(part, healthBefore, part.Health);
        AfterConditionsChanged();
    }

    /// <summary>Gives a part of the role the condition with a cause already written (Framework 0.187.0: a surge from the grid).</summary>
    public void AddCondition(string role, PhobosVehicleConditionDef def, float amount, string system, Phobos.Framework.Persistence.CauseNote cause)
    {
        if (!comp.Usable || amount <= 0f) return;
        VehicleComponent? chosen = comp.PartsOf(role).FirstOrDefault();
        if (chosen == null) return;
        comp.Conditions.Add(def, chosen, role, system, amount, cause);
        AfterConditionsChanged();
    }

    /// <summary>Gives a part of the role the condition, or adds to it where a part already has it (Effect_AddCondition). The stage that
    /// gave it is kept as its cause (Framework 0.181.0, EM24).</summary>
    public void AddCondition(string role, PhobosVehicleConditionDef def, float amount, string system, string? causeKey = null)
    {
        if (!comp.Usable || amount <= 0f) return;
        VehicleComponent? chosen = null;
        foreach (VehicleComponent part in comp.PartsOf(role))
        {
            chosen ??= part;
            if (comp.conditions != null && comp.conditions.Holds(def, part.props.key))
            {
                chosen = part;
                break;
            }
        }
        if (chosen != null) comp.Conditions.Add(def, chosen, role, system, amount, causeKey == null ? null : Phobos.Framework.Persistence.CauseNote.Strain(causeKey, comp.Vehicle.Tile));
    }

    /// <summary>A repair finished: what depends on the parts and conditions follows now.</summary>
    internal void AfterRepair()
    {
        comp.UpdateNow();
        AfterConditionsChanged();
    }

    /// <summary>For the dev action: sets the condition on the role's first part to a severity (0 removes it) and says what it did.</summary>
    public string DebugSetCondition(string role, PhobosVehicleConditionDef def, float severity)
    {
        comp.UpdateNow();
        VehicleComponent? part = comp.PartsOf(role).FirstOrDefault();
        if (part == null || comp.states == null) return comp.Vehicle.LabelShort + " has no part playing " + role + ".";
        comp.Conditions.Set(def, part, role, comp.states.Count > 0 ? comp.states[0].Def.defName : "", severity);
        AfterConditionsChanged();
        return comp.Vehicle.LabelShort + ": " + def.defName + " on " + part.props.key + " at " + severity.ToString("0.##") + ".";
    }

    /// <summary>A condition came, grew or went outside an update: its stages, the stat factors, the refusals and the tab follow now.</summary>
    internal void AfterConditionsChanged()
    {
        if (comp.states == null) return;
        comp.Conditions.EvaluateAll();
        comp.Factors.RecacheStatFactors();
        comp.MoveRefusal = comp.FirstRefusal(draft: false);
        comp.StartRefusal = comp.FirstRefusal(draft: true);
        comp.WorkTripRefusal = comp.FirstWorkTripRefusal();
        comp.HealthViewVersion++;
        // A hit that shorts the wiring (G12, Framework 0.123.0) puts its circuits out at once, not at the next update; a repair brings them back.
        if (comp.Tier != DetailTier.Full || comp.states.Count == 0) return;
        comp.Switches.RefreshShortedLoads();
        comp.loadAmps = comp.EngineLoads.SumLoads(comp.ReadingContext(comp.states[0]));
        comp.Beams.Update();
        comp.spot?.Update();
    }
}
