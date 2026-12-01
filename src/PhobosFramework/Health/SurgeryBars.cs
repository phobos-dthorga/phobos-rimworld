using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// Things that stop the colony's surgeons operating on a patient for now (a patient sealed in a pressure chamber), registered by the mod
/// that owns each one, so a mod that queues operations can hold them and say why without referencing that mod. Each entry returns null
/// when it doesn't apply, or the reason, already translated and in the game's words: what holds it and what to do, never a mod's name.
/// Read through <see cref="Patients.SurgeryBarred"/>, by the game's own surgeons (<see cref="Patch_BillMedical_ShouldDoNow_SurgeryBars"/>) and
/// by Triage alike. Nothing is saved; mods register at start-up.
/// </summary>
public static class SurgeryBars
{
    static readonly List<Func<Pawn, string?>> bars = new();

    public static void Register(Func<Pawn, string?> bar)
    {
        if (!bars.Contains(bar)) bars.Add(bar);
    }

    /// <summary>Whether any mod has registered a bar: with none, nothing need be asked.</summary>
    public static bool Any => bars.Count > 0;

    /// <summary>The first reason any registered bar gives for this patient, or null if none applies.</summary>
    public static string? ReasonFor(Pawn patient)
    {
        for (int i = 0; i < bars.Count; i++)
        {
            string? reason = bars[i](patient);
            if (!string.IsNullOrEmpty(reason)) return reason;
        }
        return null;
    }
}

/// <summary>
/// The game's own surgeons respect every registered surgery bar (Framework 0.399.0; before, D'thorga Medical's patch asked only its pressure
/// chamber, while Triage asked every bar). The game has no extension point for "no operation on this patient for now", and a medical bill's
/// readiness is its virtual ShouldDoNow, so a postfix turns it off for that patient only: the bill stays and runs once the bar lifts.
/// Costs one count when no mod registers a bar.
/// </summary>
[HarmonyPatch(typeof(Bill_Medical), nameof(Bill_Medical.ShouldDoNow))]
public static class Patch_BillMedical_ShouldDoNow_SurgeryBars
{
    public static void Postfix(Bill_Medical __instance, ref bool __result)
    {
        if (__result && SurgeryBars.Any && __instance.GiverPawn is Pawn patient && Patients.SurgeryBarred(patient, out _)) __result = false;
    }
}
