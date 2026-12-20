using System.Collections.Generic;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Environment;
using Phobos.Framework.Plants;
using Phobos.Framework.Power;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// A cost line for each kind of machine (Framework 0.841.0, slice ms-s6, MS15 of docs/development/machine-systems.md): the labels our buildings'
/// work is timed under with dev mode on, what each counts, and the dev actions that write the timing block to the log, where phobos-modkit's
/// <c>timing read --game-log rimworld</c> reads it. Nothing here runs outside dev mode or a dev action; nothing is saved.
/// </summary>
[StaticConstructorOnStartup]
public static class MachineTiming
{
    public const string LookPrefix = "machine look / ";
    public const string PlantResting = "plant look / at rest";
    public const string PlantWorking = "plant look / working";
    public const string AirPlant = "air plant count";
    public const string StandbyPower = "standby power";

    static MachineTiming() => PhobosTiming.AddCounter(Count);

    /// <summary>A building machine's look label: its kind word from its Def (<see cref="CompProperties_PhobosMachine.costKind"/>), else its defName.</summary>
    public static string LookLabel(string? costKind, string defName) => LookPrefix + (costKind.NullOrEmpty() ? defName : costKind!.Trim());

    /// <summary>
    /// How many things on every map each of our labels ran for, as the report is written: the building machines by their label, the works at rest
    /// and at work as they stand now, and the buildings standby power looks after. The air plants' recount is once a map, so it has no count.
    /// </summary>
    static void Count(Dictionary<string, int> counted)
    {
        foreach (Map map in Find.Maps)
        {
            foreach (CompPhobosMachine machine in MapRegistry<CompPhobosMachine>.On(map)) Add(counted, machine.TimingLabel);
            foreach (ISteadyLook look in MapRegistry<ISteadyLook>.On(map))
            {
                if (look is CompPhobosPlant plant) Add(counted, plant.Run is { Resting: false } ? PlantWorking : PlantResting);
            }
            int standby = MapRegistry<CompPhobosStandby>.On(map).Count;
            if (standby > 0) Add(counted, StandbyPower, standby);
        }
    }

    static void Add(Dictionary<string, int> counted, string label, int by = 1) => counted[label] = (counted.TryGetValue(label, out int had) ? had : 0) + by;

    /// <summary>Writes the timing block to the log: every section timed since the last reset (ours and the vehicles'), the game ticks it covers and how
    /// many things each ran for. Reads only. Dev mode must have been on while the work ran.</summary>
    [DebugAction(DebugCategory.Name, "Machines: timing report", allowedGameStates = AllowedGameStates.Playing)]
    public static void TimingReport() => Log.Message(FrameworkMod.LogPrefix + " " + PhobosTiming.Block());

    /// <summary>Clears the timing counts, so the next timing report starts from now.</summary>
    [DebugAction(DebugCategory.Name, "Machines: reset timing", allowedGameStates = AllowedGameStates.Playing)]
    public static void ResetTiming() => PhobosTiming.Reset();
}
