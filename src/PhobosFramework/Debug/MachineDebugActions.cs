using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Machines;
using Phobos.VehicleSystems;
using RimWorld;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>
/// Dev-mode actions for a building's machine (Framework 0.723.0): set a reading, so a fault that takes weeks of play (a generator hall's main
/// bearings failing) can be tried at once (docs/development/walk-in-machines.md, step 3). Changes only the reading chosen; the machine's own
/// stages then do what they do.
/// </summary>
public static class MachineDebugActions
{
    /// <summary>The shares of a reading's range offered, low to high.</summary>
    static readonly float[] Shares = { 0f, 0.5f, 0.75f, 0.9f, 1f };

    [DebugAction(DebugCategory.Name, "Machines: set a reading of the selected machine...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void SetReading() => DebugChoices.Open(Choices(), "Select one building with a machine of ours first.");

    /// <summary>Starts a run on a machine that works in steps, as its mod's own job or button would.</summary>
    [DebugAction(DebugCategory.Name, "Machines: start the selected machine's steps", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void StartSteps()
    {
        bool started = Find.Selector.SingleSelectedThing is ThingWithComps thing && thing.GetComp<CompPhobosMachine>()?.Steps is { } steps && SteppedWorker.Start(steps);
        if (!started) Messages.Message("Select one machine that works in steps and is not at work.", MessageTypeDefOf.RejectInput, false);
    }

    static IEnumerable<FloatMenuOption> Choices()
    {
        if (Find.Selector.SingleSelectedThing is not ThingWithComps thing || thing.GetComp<CompPhobosMachine>() is not { } machine) yield break;
        foreach (MachineSystemState state in machine.States)
        {
            for (int q = 0; q < state.values.Length; q++)
            {
                QuantitySpec quantity = state.Spec.quantities[q];
                if (quantity.Derived) continue;
                double min = state.min[q], max = state.max[q];
                yield return DebugChoices.Submenu(quantity.name, () => Shares.Select(share =>
                {
                    float value = (float)(min + (max - min) * share);
                    return DebugChoices.Choice(share.ToStringPercent() + " (" + value.ToString("0.###") + ")", () =>
                    {
                        machine.SetQuantity(quantity.name, value);
                        machine.UpdateNow();
                        Log.Message(FrameworkMod.LogPrefix + " " + thing.LabelShort + ": " + quantity.name + " set to " + value.ToString("0.###"));
                    });
                }), "Nothing to set.");
            }
        }
    }
}
