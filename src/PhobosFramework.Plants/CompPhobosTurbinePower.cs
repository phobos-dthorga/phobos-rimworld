using System.Collections.Generic;
using Phobos.Framework.Debug;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// The electricity of a plant's turbine, given to the grid (Framework 0.1040.0; docs/development/machines-and-chemistry/works-heat.md, HM132): the game's own power
/// plant, giving what the steam makes and never what the grid wants. It goes on a building with a <see cref="CompPhobosPlant"/> whose plant has a turbine; its
/// Def's <c>basePowerConsumption</c> is what it makes at most, below nothing, as the game's own generators write it.
/// </summary>
public class CompPhobosTurbinePower : CompPowerPlant
{
    CompPhobosPlant? plant;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        plant = parent.GetComp<CompPhobosPlant>();
    }

    protected override float DesiredPowerOutput => plant?.TurbineWatts ?? 0f;

    public override void UpdateDesiredPowerOutput()
    {
        base.UpdateDesiredPowerOutput();
        if (PowerOutput > 0f && PowerNet != null && Seen.Wants("framework.turbine-power", parent))
            Seen.Note("framework.turbine-power", parent, parent.def.defName, null, new[] { new KeyValuePair<string, double>("watts", PowerOutput) });
    }
}
