using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Launch;
using Phobos.Framework.Space;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>
/// Haulers bring a silo only the satellite chosen for it (LC6a in docs/development/launch-control.md). A silo takes its satellite as fuel, and the
/// game's search takes the nearest item the fuel filter allows, which belongs to the Def: it cannot say what one silo wants. So where a silo has a
/// choice set and the search found another kind, this searches again, by the same tests, for the chosen kind alone. A silo that takes any satellite,
/// and every other building, keeps the game's answer. A silo asked to load for a planned launch (Radio 0.537.0, LC11a) takes only one with the parts
/// planned.
/// <para>Cost: one comp lookup each time a hauler looks for fuel for a building, and a second search only for an empty silo with a choice set.</para>
/// </summary>
[HarmonyPatch(typeof(RefuelWorkGiverUtility), "FindBestFuel")]
public static class SiloFuelPatch
{
    /// <summary>The silo the last search found nothing for because of its choice, for <see cref="SiloNoFuelReasonPatch"/>.</summary>
    internal static Thing? Unmet;

    static void Postfix(Pawn pawn, Thing refuelable, ref Thing? __result)
    {
        Unmet = null;
        if (refuelable.TryGetComp<CompSatelliteSilo>()?.Takes is not { } kind) return;
        IReadOnlyCollection<string>? parts = WorldComponent_PhobosMissions.Current?.PartsAskedFor(refuelable, kind);
        // Radio 0.553.0: one with upgrades still in its queue is not loaded (docs/development/upgrade-queues.md, UQ10).
        bool Fits(Thing one) => LauncherLoading.MayLoad(one) && (parts == null || PackageRule.Fit(kind.defName, CompPhobosLauncher.PartsOn(one), kind.defName, parts) == PackageFit.Fits);
        if (__result?.def != kind || !Fits(__result))
        {
            __result = !refuelable.TryGetComp<CompRefuelable>().Props.fuelFilter.Allows(kind) ? null
                : GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForDef(kind), PathEndMode.ClosestTouch, TraverseParms.For(pawn), 9999f,
                    one => !one.IsForbidden(pawn) && pawn.CanReserve(one) && Fits(one));
        }
        if (__result == null) Unmet = refuelable;
        else if (Seen.Wants("radio.silo-load-chosen", refuelable)) Seen.Note("radio.silo-load-chosen", refuelable, kind.label);
    }
}

/// <summary>
/// Why a silo with a choice set cannot be loaded (LC6a): the game's reason names every satellite the silo could hold, so this names the one it takes.
/// Changes only the words, and only after the search above found none.
/// </summary>
[HarmonyPatch(typeof(RefuelWorkGiverUtility), nameof(RefuelWorkGiverUtility.CanRefuel), new[] { typeof(Pawn), typeof(Thing), typeof(bool) })]
public static class SiloNoFuelReasonPatch
{
    static void Postfix(Thing t, bool __result)
    {
        if (SiloFuelPatch.Unmet == null) return;
        if (!__result && SiloFuelPatch.Unmet == t && t.TryGetComp<CompSatelliteSilo>()?.Takes is { } kind)
            JobFailReason.Is(LauncherLoading.HeldBack(t.Map, kind) ?? "PhobosSatSilo_NoneInStock".Translate(SiloLines.Package(kind, WorldComponent_PhobosMissions.Current?.PartsAskedFor(t, kind)).Named("KIND")).Resolve());
        SiloFuelPatch.Unmet = null;
    }
}
