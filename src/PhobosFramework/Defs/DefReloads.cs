using System;
using HarmonyLib;
using Verse;

namespace Phobos.Framework.Defs;

/// <summary>
/// Says when the game throws its Defs away to load them again (fault-read of 16 Dec 2026, G11): a change of language does, and so does a hot reload.
/// Every Def is then a new object, so anything kept by Def (a list of pages, a word count, the books read as work) must be let go, or it holds the
/// old ones, in the old language, until a restart. A cache keeping such things adds its forgetting to <see cref="Cleared"/>, once.
/// <para>Cost: nothing, but at the reload itself.</para>
/// </summary>
public static class DefReloads
{
    /// <summary>Raised after the game has cleared its Defs and before it loads them again. Each listener is kept for the whole run.</summary>
    public static event Action? Cleared;

    internal static void Raise()
    {
        if (Cleared == null) return;
        foreach (Action forget in Cleared.GetInvocationList())
        {
            try
            {
                forget();
            }
            catch (Exception error)
            {
                FrameworkMod.Logger.Warn("A cache kept by Def could not be let go after the Defs reloaded: " + error.Message);
            }
        }
    }
}

/// <summary>The game clears every Def here before it loads them again, and has no event for it; a postfix that only tells <see cref="DefReloads"/>.</summary>
[HarmonyPatch(typeof(PlayDataLoader), nameof(PlayDataLoader.ClearAllPlayData))]
internal static class Patch_PlayDataLoader_ClearAllPlayData_DefReloads
{
    static void Postfix() => DefReloads.Raise();
}
