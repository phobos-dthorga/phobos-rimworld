using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;

namespace Phobos.Framework.Machines;

/// <summary>
/// What a side does when one of its machine's readings changes stage (Framework 0.628.0): a vehicle logs it, chimes and marks its graphs; a
/// building logs it. Called after the old stage's exit effects and the new one's entry effects have run.
/// </summary>
public interface IMachineStageWatcher
{
    void StageChanged(MachineSystemState state, int quantity, StageSpec? old, StageSpec? entered, int index);
}

/// <summary>
/// The stages of a machine's readings (Framework 0.628.0; docs/development/machine-systems.md, slice 2): which stage each reading is in, and
/// the walk that enters, leaves and applies them, moved here from the vehicles' comp so a building's comp runs the very same walk.
/// </summary>
public static class MachineStages
{
    /// <summary>The stage a reading is in now, or -1: none, or its system switched off.</summary>
    public static int StageOf(MachineSystemState state, int quantity, bool enabled)
    {
        QuantitySpec spec = state.Spec.quantities[quantity];
        if (spec.stages.Count == 0 || !enabled) return -1;
        StageBounds bounds = StageBounds.Of(spec);
        return StageRule.StageIndex(state.values[quantity], bounds.from, bounds.to);
    }

    /// <summary>A stable name for the stage a reading is in, for message cooldowns.</summary>
    public static string StageKey(MachineSystemState state, int quantity) => state.Spec.defName + "/" + state.Spec.quantities[quantity].name + "/" + state.stage[quantity];

    /// <summary>
    /// Takes each reading into the stage its value gives (the old stage's exit effects, then the new one's entry effects, each only while
    /// active), then applies every stage in force for the hours that passed. Marks the state staged: only a change after the first walk is an
    /// event a side should note (<see cref="MachineSystemState.staged"/>).
    /// </summary>
    public static void Evaluate(MachineSystemState state, MachineContext context, float hours, bool enabled, IMachineStageWatcher? watcher)
    {
        for (int q = 0; q < state.values.Length; q++)
        {
            int index = StageOf(state, q, enabled);
            if (index != state.stage[q])
            {
                int was = state.stage[q];
                StageSpec? old = state.CurrentStage(q);
                if (old != null)
                {
                    context.StageKey = StageKey(state, q);
                    foreach (MachineEffect effect in old.effects)
                    {
                        if (effect.Active(context)) effect.OnExit(context);
                    }
                }
                state.stage[q] = index;
                StageSpec? entered = state.CurrentStage(q);
                if (entered != null)
                {
                    context.StageKey = StageKey(state, q);
                    // Framework 0.383.1: which way it came, for a warning given only on the way down (When_Falling).
                    StageBounds bounds = StageBounds.Of(state.Spec.quantities[q]);
                    context.StageFalling = StageRule.EnteredFalling(was, index, bounds.from, bounds.to);
                    foreach (MachineEffect effect in entered.effects)
                    {
                        if (effect.Active(context)) effect.OnEnter(context);
                    }
                    context.StageFalling = true;
                }
                watcher?.StageChanged(state, q, old, entered, index);
            }
            StageSpec? current = state.CurrentStage(q);
            if (current == null || hours <= 0f) continue;
            context.StageKey = StageKey(state, q);
            foreach (MachineEffect effect in current.effects)
            {
                if (effect.Active(context)) effect.Apply(context, hours);
            }
        }
        state.staged = true;
    }
}

/// <summary>Each quantity's stage bounds as arrays, built once (moved from the vehicles' comp, Framework 0.628.0).</summary>
public sealed class StageBounds
{
    static readonly Dictionary<QuantitySpec, StageBounds> cache = new();
    public readonly double[] from;
    public readonly double[] to;

    StageBounds(QuantitySpec quantity)
    {
        from = quantity.stages.Select(s => (double)s.from).ToArray();
        to = quantity.stages.Select(s => (double)s.to).ToArray();
    }

    public static StageBounds Of(QuantitySpec quantity)
    {
        if (!cache.TryGetValue(quantity, out StageBounds? bounds)) cache[quantity] = bounds = new StageBounds(quantity);
        return bounds;
    }
}
