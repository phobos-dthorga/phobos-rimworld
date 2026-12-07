using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.CombatExtendedPatches;

/// <summary>
/// <b>Temporary</b> (Patches 0.61.2; docs/development/temporary-patches.md, row 31): turrets left "already reloading" for good.
/// Combat Extended saves a turret's <c>isReloading</c> mark, sets it when a pawn starts the reload's wait (or an autoloader starts loading)
/// and clears it only from that reload job's own end or a finished load. When the job is lost any other way (one dropped while a save loads,
/// for one), the mark stays: every pawn is refused with "Already reloading turret", and the turret's own tick skips manned and autoloader
/// reloads, so it stays empty until the player notices. Seen in the owner's colony on 8 Dec 2026: three turrets (a 57mm autocannon, a
/// railgun and a spaceship heavy turret) marked for about 71 days with nobody and no autoloader reloading them.
///
/// This postfix on the turret's tick looks once an in-game hour at a marked turret. If no spawned pawn's current job is Combat Extended's
/// turret reload on it and no autoloader is loading it, two looks running, it clears the mark, so the game's own reloading takes over. It
/// saves nothing and never touches a turret that is really being reloaded. It reaches Combat Extended by name and references no assembly of it.
/// It stands down by itself in effect once Combat Extended clears the mark itself, as there is then nothing to find.
/// </summary>
[HarmonyPatch]
public static class StuckReloadGuard
{
    const string TurretType = "CombatExtended.Building_TurretGunCE";
    const string AutoloaderType = "CombatExtended.Building_AutoloaderCE";
    const string TrackerType = "CombatExtended.AutoLoaderTracker";
    const string ReloadJobDefName = "ReloadTurret";

    /// <summary>One in-game hour between looks at a marked turret (authored: a stuck turret is freed within two hours).</summary>
    public const int LookEveryTicks = GenDate.TicksPerHour;

    static AccessTools.FieldRef<object, bool>? isReloading;
    static FieldInfo? autoloaderTarget, trackerLoaders;
    static Type? trackerType;
    static JobDef? reloadJob;

    /// <summary>Turrets found marked with nobody reloading them at the last look, by thing ID; cleared at the second look running.</summary>
    static readonly HashSet<int> suspects = new();
    static Game? suspectsFor;

    public static bool Active { get; private set; }

    public static bool Prepare()
    {
        Type? turret = AccessTools.TypeByName(TurretType);
        Type? autoloader = AccessTools.TypeByName(AutoloaderType);
        trackerType = AccessTools.TypeByName(TrackerType);
        if (turret == null || autoloader == null || trackerType == null) return false;
        if (AccessTools.Field(turret, "isReloading") == null) return false;
        autoloaderTarget = AccessTools.Field(autoloader, "TargetTurret");
        trackerLoaders = AccessTools.Field(trackerType, "AutoLoaders");
        if (autoloaderTarget == null || trackerLoaders == null) return false;
        isReloading = AccessTools.FieldRefAccess<bool>(turret, "isReloading");
        Active = true;
        return true;
    }

    public static MethodBase TargetMethod() => AccessTools.Method("CombatExtended.Building_TurretGunCE:Tick");

    /// <summary>Typed <c>object</c>: the turret class is Combat Extended's, reached by name, and Harmony 3 wants the exact type or object.</summary>
    public static void Postfix(object __instance)
    {
        if (__instance is not Building_Turret turret || !turret.IsHashIntervalTick(LookEveryTicks) || !isReloading!(turret)
            || turret.Map is not { } map) return;
        Clear(turret, map);
    }

    /// <summary>Clears the mark at the second look running that finds nobody reloading the turret.</summary>
    static void Clear(Building_Turret turret, Map map)
    {
        // A new or loaded game starts with no suspects: thing IDs are only unique within one game.
        if (!ReferenceEquals(suspectsFor, Current.Game))
        {
            suspects.Clear();
            suspectsFor = Current.Game;
        }
        int id = turret.thingIDNumber;
        if (BeingReloaded(turret, map))
        {
            suspects.Remove(id);
            return;
        }
        if (suspects.Add(id)) return;
        suspects.Remove(id);
        isReloading!(turret) = false;
        CombatExtendedPatchesMod.Logger.Info("Cleared Combat Extended's lasting \"reloading\" mark on " + turret.LabelCap + " at " + turret.Position
            + ": no one and no autoloader was reloading it, so it was refusing every reload.");
        if (Seen.Wants("patches.ce-stuck-reload.cleared", turret))
            Seen.Note("patches.ce-stuck-reload.cleared", turret, turret.LabelCap + " at " + turret.Position + " can be reloaded again");
    }

    /// <summary>Whether a spawned pawn is on Combat Extended's turret reload for this turret, or an autoloader on this map is loading it.</summary>
    static bool BeingReloaded(Building_Turret turret, Map map)
    {
        reloadJob ??= DefDatabase<JobDef>.GetNamedSilentFail(ReloadJobDefName);
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            Job? job = pawns[i].CurJob;
            if (job != null && job.def == reloadJob && job.targetA.Thing == turret) return true;
        }
        foreach (MapComponent component in map.components)
        {
            if (!trackerType!.IsInstanceOfType(component)) continue;
            if (trackerLoaders!.GetValue(component) is not IEnumerable loaders) break;
            foreach (object loader in loaders)
            {
                if (autoloaderTarget!.GetValue(loader) == turret) return true;
            }
            break;
        }
        return false;
    }
}
