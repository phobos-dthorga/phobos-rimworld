using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Health;
using RimWorld;
using Verse;

namespace Phobos.Medical.Services;

/// <summary>Whoever lies in the beds a bedside machine links to. One copy for every machine (the oxygen supply, the ventilator, the nebuliser).</summary>
public static class LinkedBeds
{
    public static IEnumerable<Pawn> Patients(CompFacility? facility)
    {
        if (facility?.LinkedBuildings == null) yield break;
        foreach (Thing linked in facility.LinkedBuildings)
        {
            if (linked is not Building_Bed bed) continue;
            foreach (Pawn occupant in bed.CurOccupants) yield return occupant;
        }
    }

    /// <summary>
    /// The occupants a bed machine may treat, by the one patient rule (Medical 0.41.0; the owner's card of 1 Dec 2026, "machines respect
    /// No care"): whoever lies there, unless their care setting is no care. The rest go to <paramref name="held"/>, for the inspect line.
    /// </summary>
    public static List<Pawn> MayTreat(IEnumerable<Pawn> occupants, out List<Pawn> held)
    {
        var treatable = new List<Pawn>();
        held = new List<Pawn>();
        foreach (Pawn pawn in occupants.Distinct()) (Phobos.Framework.Health.Patients.MayTreat(pawn, PatientPlace.Lying) ? treatable : held).Add(pawn);
        return treatable;
    }

    /// <summary>The inspect line for occupants the patient rule held back, or nothing.</summary>
    public static string HeldLine(List<Pawn> held) =>
        held.Count == 0 ? "" : "\n" + "PhobosMedical_StatusNoCare".Translate(TreatmentPass.Names(held).Named("PATIENTS")).Resolve();
}
