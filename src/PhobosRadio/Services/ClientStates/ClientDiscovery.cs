using System;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Keeps our client faction types out of Vanilla Expanded Framework's "New faction" window (Radio 0.409.1; the owner, 12 Dec 2026: the window
/// should not offer them). VEF offers, on loading a save, every faction type the save has none of, unless that save's list of ignored types holds
/// it, and has no flag a Def can carry to say "never offer this" (config/patch-watch.json, vef-faction-discovery). A client faction is only ever
/// made by founding or taking a town (CS2, CS4): one added from that window would be nobody's client, unknown to the client store. So each load
/// adds our client types to VEF's own ignored list, through its public <c>Ignore</c>, before VEF looks (the game runs game components'
/// FinalizeInit before its LoadedGame, where VEF's check runs). Always, whatever the Client states setting says. Without VEF it does nothing.
/// </summary>
static class ClientDiscovery
{
    const string StateType = "VEF.Factions.NewFactionSpawningState";

    static bool looked;
    static Type? state;
    static MethodInfo? ignore;

    /// <summary>Adds every client faction type of ours to VEF's ignored list for this save.</summary>
    internal static void Hide()
    {
        if (!looked)
        {
            looked = true;
            state = OptionalMods.TypeNamed(StateType);
            ignore = state == null ? null : AccessTools.Method(state, "Ignore", new[] { typeof(FactionDef) });
        }
        if (state == null || ignore == null || AccessTools.Field(state, "Instance")?.GetValue(null) is not { } instance) return;
        for (int tier = 0; tier < ClientStates.TierCount; tier++)
            if (ClientStates.TierDef(tier) is { } def) ignore.Invoke(instance, new object[] { def });
    }
}
