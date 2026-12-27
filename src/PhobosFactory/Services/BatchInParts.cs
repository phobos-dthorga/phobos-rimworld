using System.Runtime.CompilerServices;
using PipeSystem;
using Verse;

namespace Phobos.Factory;

/// <summary>
/// Which thing a batch is, while <see cref="OutputGuard.FillHopper"/> is part-way through putting it into a deep hopper. How much is
/// left is Pipe System's own count (from 0.23.2), but it keeps no name with it and asks the bill again at each try, and a drill's answer is
/// random: what was left of a batch of steel would come out as gold. Saved as one value on the process, and only while a batch is
/// part-way out: the game ignores it if this mod is removed, and Pipe System then puts out the rest by itself.
/// </summary>
public static class BatchInParts
{
    private static readonly ConditionalWeakTable<Process, ThingDef> Kinds = new();

    public static bool TryGet(Process process, out ThingDef? output) => Kinds.TryGetValue(process, out output);

    public static void Remember(Process process, ThingDef output) => Kinds.AddOrUpdate(process, output);

    public static void Forget(Process process) => Kinds.Remove(process);

    /// <summary>Runs after Pipe System has read or written the process itself, so its own count is in place.</summary>
    public static void Expose(Process process)
    {
        bool known = Kinds.TryGetValue(process, out var output);
        if (Scribe.mode == LoadSaveMode.Saving && !known) return;
        Scribe_Defs.Look(ref output, "PhobosFactory_BatchLeftThing");
        if (Scribe.mode != LoadSaveMode.LoadingVars) return;
        // Versions before 0.23.2 kept the count too. It is read once and never written again.
        int oldCount = 0;
        Scribe_Values.Look(ref oldCount, "PhobosFactory_BatchLeftCount");
        OutputGuard.HandOver(process, output, oldCount);
        if (output != null) Remember(process, output);
    }
}
