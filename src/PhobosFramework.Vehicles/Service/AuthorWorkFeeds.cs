using System;
using System.Collections.Generic;
using HarmonyLib;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Another mod's buttons that do work our systems must feed (Framework 0.740.0; the owner, 17 Dec 2026: "Give the garbage truck's
/// compactor its own hydraulics"). A loadout names the comp by its full type name (<see cref="PhobosVehicleLoadoutDef.authorWork"/>), the
/// roles whose parts it needs and its feed; while a part is wrecked or the feed is short, every button that comp shows is greyed out with
/// the reason, through the same reasons our own fittings give (<see cref="Feeds"/>). The comp's own code runs unchanged.
/// <para>Reason for the patch: the other mod's comp has no extension point for its buttons, and Vehicle Framework gathers every comp's
/// buttons into one list, so they can only be told apart at the comp's own method. A postfix on each named comp's CompGetGizmosExtra,
/// applied once Defs are loaded, since the names come from loadouts. Matched by name, so no reference to the other mod's assembly is
/// needed, and a comp missing from a later version is said in the log and left alone. Cost: one list walk while the vehicle is selected.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class AuthorWorkFeeds
{
    static readonly HashSet<Type> patched = new();

    static AuthorWorkFeeds()
    {
        var harmony = new Harmony(VehicleSystemsMod.HarmonyId + ".AuthorWork");
        var postfix = new HarmonyMethod(typeof(AuthorWorkFeeds), nameof(Postfix));
        foreach (PhobosVehicleLoadoutDef loadout in DefDatabase<PhobosVehicleLoadoutDef>.AllDefsListForReading)
        {
            foreach (AuthorWorkSpec work in loadout.authorWork)
            {
                Type? type = GenTypes.GetTypeInAnyAssembly(work.comp);
                if (type == null)
                {
                    // The other mod is not loaded, or renamed its comp: nothing of it to feed.
                    VehicleSystemsMod.Logger.Debug($"{loadout.defName}: {work.comp} is not loaded; its buttons are left as they are.");
                    continue;
                }
                if (patched.Contains(type)) continue;
                if (AccessTools.DeclaredMethod(type, nameof(ThingComp.CompGetGizmosExtra)) is not { } method)
                {
                    VehicleSystemsMod.Logger.Warn($"{loadout.defName}: {work.comp} shows no buttons of its own any more; {work.label} is not held by our systems.");
                    continue;
                }
                harmony.Patch(method, postfix: postfix);
                patched.Add(type);
            }
        }
    }

    static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, ThingComp __instance)
    {
        string? why = Refusal(__instance);
        foreach (Gizmo gizmo in __result)
        {
            if (why != null && gizmo is Command { Disabled: false } command) command.Disable(why);
            yield return gizmo;
        }
    }

    /// <summary>Why the comp's work cannot be done now, or null: a needed part wrecked, else what its feed is short of.</summary>
    public static string? Refusal(ThingComp comp)
    {
        if (comp.parent is not VehiclePawn vehicle || vehicle.GetComp<CompPhobosVehicleSystems>() is not { Usable: true } systems) return null;
        AuthorWorkSpec? work = For(systems.Props.loadout, comp.GetType());
        if (work == null) return null;
        string? why = null;
        foreach (string role in work.roles)
        {
            if (systems.PartEfficiency(role, 1f) > 0f) continue;
            why = "PhobosFeeds_PartDown".Translate(work.label.Named("WHAT"), vehicle.LabelShort.Named("VEHICLE")).Resolve();
            break;
        }
        why ??= Feeds.Refusal(systems, work.feed, work.label);
        if (why != null && Seen.Wants("vehicles.author-work-held", vehicle)) Seen.Note("vehicles.author-work-held", vehicle, work.comp);
        return why;
    }

    static AuthorWorkSpec? For(PhobosVehicleLoadoutDef? loadout, Type type)
    {
        if (loadout == null) return null;
        List<AuthorWorkSpec> list = loadout.authorWork;
        string name = type.FullName ?? "";
        for (int i = 0; i < list.Count; i++)
            if (list[i].comp == name) return list[i];
        return null;
    }
}
