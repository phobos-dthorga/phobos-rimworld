using Phobos.Framework.Rules;
using Phobos.VehicleSystems;

namespace Phobos.Framework.Machines;

/// <summary>
/// While a part's own wear stands in the stage, the part gives this share of its whole (Framework 0.631.0): a computer part slowing at 90% of
/// its life gives three quarters, one worn through gives nothing. The stage is on a reading of a part's wear (a computer's most worn part,
/// <c>computerPartWear</c>); the system that wears the parts reads each part against the same stages (<see cref="MachinePartStages"/>), so
/// the ladder is written once, in the Def.
/// </summary>
public class Effect_PartWorking : MachineEffect
{
    public float factor = 1f;
}

/// <summary>Each part by the stages of its system's wear reading (Framework 0.631.0).</summary>
public static class MachinePartStages
{
    /// <summary>What a part with this much wear still gives of its whole: the factor of the stage its wear stands in, or whole.</summary>
    public static float Working(QuantitySpec wearReading, float wear)
    {
        if (wearReading.stages.Count == 0) return 1f;
        StageBounds bounds = StageBounds.Of(wearReading);
        int index = StageRule.StageIndex(wear, bounds.from, bounds.to);
        if (index < 0 || index >= wearReading.stages.Count) return 1f;
        foreach (MachineEffect effect in wearReading.stages[index].effects)
        {
            if (effect is Effect_PartWorking working) return UnityEngine.Mathf.Clamp01(working.factor);
        }
        return 1f;
    }
}
