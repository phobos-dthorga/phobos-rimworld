using System.Collections.Generic;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Which of a vehicle's standing troubles the "Vehicles need attention" alert carries, and its words for them (Framework 0.585.0; the
/// owner's choice by card, 10 Dec 2026: standing vehicle problems move to one grouped alert). A warning stage (worth a look, not one
/// that stops or harms the vehicle) is said by the alert for as long as it holds, in its stage message's own words, and no longer as a
/// message when it starts: a message comes and goes, and at every load each warning that stood was told again as news. A stage that
/// stops or harms the vehicle still sends its message at once. Loads kept off to save the start are said here too.
/// </summary>
public static class VehicleAttention
{
    /// <summary>Whether this stage's message is said by the alert while it holds, rather than when it starts.</summary>
    public static bool AlertSays(StageSpec stage) => stage.notable && !stage.Severe;

    /// <summary>The quantity stage of this system that holds this effect, or null (a part condition's effect, which keeps its message).</summary>
    public static StageSpec? StageOf(SystemState state, VehicleSystemEffect effect)
    {
        foreach (QuantitySpec quantity in state.Def.quantities)
        {
            foreach (StageSpec stage in quantity.stages)
            {
                if (stage.effects.Contains(effect)) return stage;
            }
        }
        return null;
    }

    /// <summary>What needs seeing to on this vehicle now, a sentence each: its warning stages' messages, then its loads kept off.</summary>
    public static void Troubles(CompPhobosVehicleSystems comp, List<string> into)
    {
        NamedArgument vehicle = comp.Vehicle.LabelShort.Named("VEHICLE");
        foreach (SystemState state in comp.States)
        {
            if (!comp.IsEnabled(state)) continue;
            for (int q = 0; q < state.values.Length; q++)
            {
                StageSpec? stage = state.CurrentStage(q);
                if (stage == null || !AlertSays(stage)) continue;
                foreach (VehicleSystemEffect effect in stage.effects)
                {
                    if (effect is not Effect_Message { message: not "" } said) continue;
                    string sentence = HotAir.Pick(comp, said.message, said.hotAirMessage).Translate(vehicle).Resolve();
                    if (!into.Contains(sentence)) into.Add(sentence);
                }
            }
        }
        if (comp.KeptForStartText is { } kept) into.Add(kept);
    }
}
