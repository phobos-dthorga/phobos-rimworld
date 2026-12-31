using System.Collections.Generic;
using Phobos.Framework.Health;
using Phobos.Triage.Rules;
using RimWorld;
using Verse;

namespace Phobos.Triage.Services;

/// <summary>
/// Which doctors are good enough for an operation nobody needs (Medical 0.59.0): on healthy people a poor surgeon is a harm, and the
/// limit on the chance of death says nothing where the game gives an operation no such chance.
/// </summary>
public static class Surgeons
{
    static readonly List<(int Level, float Success)> doctors = new();

    /// <summary>
    /// The least Medicine level to ask of the surgeon so that the operation is as likely to succeed as the player wants, or -1 when the
    /// map has no doctor that good. Someone asleep or busy counts, so the answer does not change with the hour. A doctor who is waiting for
    /// such an operation themself does not: two good doctors would each lie in bed waiting for the other. The bed and the medicine are left
    /// out, as in every planning estimate here.
    /// </summary>
    public static int LeastLevel(Map map, RecipeDef recipe, Pawn patient, float leastSuccess) => LeastLevel(map, recipe, patient, leastSuccess, out _);

    /// <summary>The same, with the best chance among them all, asleep or not, before the operation's own factor; negative where there is no doctor.</summary>
    public static int LeastLevel(Map map, RecipeDef recipe, Pawn patient, float leastSuccess, out float best)
    {
        best = -1f;
        doctors.Clear();
        Gather(map.mapPawns.FreeColonistsSpawned, recipe, patient);
        if (ModsConfig.BiotechActive) Gather(map.mapPawns.SpawnedColonyMechs, recipe, patient);
        for (int i = 0; i < doctors.Count; i++) best = System.Math.Max(best, doctors[i].Success);
        if (best > 0f && recipe.surgerySuccessChanceFactor > 0f) best /= recipe.surgerySuccessChanceFactor;
        return SurgeonRule.LeastLevel(doctors, leastSuccess);
    }

    static void Gather(List<Pawn> pawns, RecipeDef recipe, Pawn patient)
    {
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn doctor = pawns[i];
            if (doctor == patient || !HasTheWork(doctor) || !recipe.PawnSatisfiesSkillRequirements(doctor) || TriagePlanner.AwaitsElective(doctor)) continue;
            doctors.Add((Doctors.MedicineLevel(doctor), recipe.surgerySuccessChanceFactor * doctor.GetStatValue(StatDefOf.MedicalSurgerySuccessChance)));
        }
    }

    /// <summary>Whether this person is one of the map's own doctors, so that who may operate on them must be asked for them alone.</summary>
    public static bool MightDo(Pawn pawn) => (pawn.IsFreeColonist || pawn.IsColonyMech) && HasTheWork(pawn);

    /// <summary>Doctor work switched on; for a mechanoid, also one the player controls and has set to work.</summary>
    static bool HasTheWork(Pawn doctor)
    {
        if (doctor.workSettings == null || doctor.WorkTypeIsDisabled(WorkTypeDefOf.Doctor) || !doctor.workSettings.WorkIsActive(WorkTypeDefOf.Doctor)) return false;
        return !doctor.IsColonyMech || (doctor.IsColonyMechPlayerControlled && doctor.GetMechWorkMode() == MechWorkModeDefOf.Work);
    }
}
