using System;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Triage.Services;
using RimWorld;
using Verse;

namespace Phobos.Triage.Patches;

/// <summary>
/// A far helper leaves someone downed to be carried by a nearer one (<see cref="NearestHelps"/>; Medical 0.42.0). The game's rescue work
/// has no distance limit and no extension point. A postfix that only ever turns a yes into a no, and never for a player's order.
/// </summary>
[HarmonyPatch(typeof(WorkGiver_RescueDowned), nameof(WorkGiver_RescueDowned.HasJobOnThing))]
public static class RescueLeftToNearerPatch
{
    public static void Postfix(WorkGiver_RescueDowned __instance, Pawn pawn, Thing t, bool forced, ref bool __result)
    {
        if (__result && !forced && NearestHelpsWork.Leaves(__instance, pawn, t, HelpKind.Carry)) __result = false;
    }
}

/// <summary>The same for tending. The game's urgent, routine and animal tending all ask this method first, so one postfix covers them.</summary>
[HarmonyPatch(typeof(WorkGiver_Tend), nameof(WorkGiver_Tend.HasJobOnThing))]
public static class TendLeftToNearerPatch
{
    public static void Postfix(WorkGiver_Tend __instance, Pawn pawn, Thing t, bool forced, ref bool __result)
    {
        if (__result && !forced && NearestHelpsWork.Leaves(__instance, pawn, t, HelpKind.Tend)) __result = false;
    }
}

static class NearestHelpsWork
{
    internal static bool Leaves(WorkGiver giver, Pawn pawn, Thing t, HelpKind kind) =>
        t is Pawn patient && NearestHelps.WorthAsking(pawn, patient) && MapComponent_PhobosTriage.For(pawn.Map) is { } comp
        && comp.Nearest.Leaves(pawn, patient, (int)kind, other => Does(giver, other));

    static bool Does(WorkGiver giver, Pawn other) =>
        other.workSettings.EverWork && other.workSettings.WorkIsActive(giver.def.workType) && !other.WorkTypeIsDisabled(giver.def.workType)
        && (!other.RaceProps.IsMechanoid || giver.def.canBeDoneByMechs) && giver.MissingRequiredCapacity(other) == null;
}

/// <summary>
/// The same for Search and Rescue (ch4acko3.searchandrescue), which shares out field care itself: it weighs only people free at that
/// moment, and its distance cost is too small ever to refuse a trip. Two postfixes by name, read in its alpha.26 source: whether a worker
/// is ready for a patient's stage (treating, capturing and the first pass of carrying), and an edge's weight, where nothing means "not
/// this pair" (the second pass of carrying). A stage is its own enum, taken from the call's arguments. If a name has gone, its sharing is
/// left as it was and the load line says so; the game's own doctor work keeps the rule.
/// </summary>
static class SearchAndRescueNearest
{
    const string CoordinatorName = "SearchAndRescue.SearchAndRescueCoordinator";
    const string EligibilityName = "SearchAndRescue.WorkerEligibility";
    const string StageName = "SearchAndRescue.SearchAndRescueStage";

    static Type? coordinator;
    static MethodInfo? isResponder;
    static MethodInfo? canPerform;
    static object? treat;
    static object? restock;

    /// <summary>Null when Search and Rescue is not active; otherwise whether its field care follows the rule.</summary>
    internal static bool? Applied { get; private set; }
    internal static string? Fault { get; private set; }

    internal static void Start(Harmony harmony)
    {
        if (!OptionalMods.IsActive(OptionalMods.SearchAndRescue)) return;
        try { Fault = Apply(harmony); }
        catch (Exception e) { Fault = e.GetType().Name + ": " + e.Message; }
        Applied = Fault == null;
    }

    static string? Apply(Harmony harmony)
    {
        coordinator = AccessTools.TypeByName(CoordinatorName);
        Type? eligibility = AccessTools.TypeByName(EligibilityName);
        Type? stage = AccessTools.TypeByName(StageName);
        if (coordinator == null || eligibility == null || stage is not { IsEnum: true }) return "its types are not where they were";
        Type[] pair = { typeof(Pawn), typeof(Pawn), stage };
        MethodInfo? ready = AccessTools.DeclaredMethod(coordinator, "WorkerReadyForTargetStage", pair);
        MethodInfo? weight = AccessTools.DeclaredMethod(coordinator, "EdgeWeight", pair);
        isResponder = AccessTools.DeclaredMethod(coordinator, "IsFieldResponder", new[] { typeof(Pawn) });
        canPerform = AccessTools.DeclaredMethod(eligibility, "CanPerformStage", new[] { typeof(Pawn), stage });
        if (ready?.ReturnType != typeof(bool) || weight?.ReturnType != typeof(double) || isResponder == null || canPerform == null)
            return "its scheduler's methods are not where they were";
        treat = Enum.Parse(stage, "Treat");
        restock = Enum.Parse(stage, "Restock");
        harmony.Patch(ready, postfix: new HarmonyMethod(typeof(SearchAndRescueNearest), nameof(ReadyPostfix)));
        harmony.Patch(weight, postfix: new HarmonyMethod(typeof(SearchAndRescueNearest), nameof(WeightPostfix)));
        return null;
    }

    static void ReadyPostfix(Pawn worker, Pawn patient, object[] __args, ref bool __result)
    {
        if (__result && Leaves(worker, patient, __args[2])) __result = false;
    }

    static void WeightPostfix(Pawn worker, Pawn patient, object[] __args, ref double __result)
    {
        if (__result > 0d && Leaves(worker, patient, __args[2])) __result = 0d;
    }

    static bool Leaves(Pawn? worker, Pawn? patient, object stage)
    {
        if (worker == null || patient == null || !NearestHelps.WorthAsking(worker, patient)) return false;
        if (MapComponent_PhobosTriage.For(worker.Map) is not { } comp || worker.Map.GetComponent(coordinator!) is not { } scheduler) return false;
        // Fetching the kit first is the same errand as treating, so both share one wait.
        object errand = stage.Equals(restock) ? treat! : stage;
        return comp.Nearest.Leaves(worker, patient, (int)HelpKind.SearchAndRescue + Convert.ToInt32(errand), other => Does(scheduler, errand, other));
    }

    static bool Does(MapComponent scheduler, object stage, Pawn other) =>
        (bool)isResponder!.Invoke(scheduler, new object[] { other })! && (bool)canPerform!.Invoke(null, new[] { other, stage })!;
}
