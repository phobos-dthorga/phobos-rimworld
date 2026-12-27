using HarmonyLib;
using PipeSystem;

namespace Phobos.Factory;

/// <summary>
/// Saves which thing a batch going into a deep hopper is, on the process it belongs to. A process has no field for it, and
/// keeping it here rather than in a game component means removing this mod leaves nothing the game can't load.
/// </summary>
[HarmonyPatch(typeof(Process), nameof(Process.ExposeData))]
public static class ProcessExposeDataPatch
{
    public static void Postfix(Process __instance)
    {
        BillRepair.NoteMissingRecipe(__instance);
        BatchInParts.Expose(__instance);
    }
}

/// <summary>
/// Clears what a batch leaves behind once it ends or the player cancels it, so the next starts clean: which thing it was, and the words
/// "too full", which Pipe System takes back only when it merges into a stack, so a machine went on saying them after the hopper was emptied.
/// </summary>
[HarmonyPatch(typeof(Process), nameof(Process.ResetProcess), new[] { typeof(bool) })]
public static class ProcessResetPatch
{
    public static void Postfix(Process __instance)
    {
        BatchInParts.Forget(__instance);
        __instance.outputFactoryHopperTooFull = false;
    }
}
