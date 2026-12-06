using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Breathing;
using Phobos.Framework.Defs;
using Phobos.Framework.Health;
using Phobos.Medical.Comps;
using Phobos.Medical.Defs;
using Phobos.Medical.Rules;
using RimWorld;
using Verse;

namespace Phobos.Medical.Services;

/// <summary>Decides and does the supplying. The comps and the inspect text only call this and read what it reports.</summary>
public static class OxygenService
{
    /// <summary>One machine's pass: find who needs oxygen in its beds, serve the worst off, and burn the fuel. Returns who it served
    /// and who it left alone because they breathe well enough. The condition sets its own effect on breathing.</summary>
    public static TreatmentPass Supply(CompPhobosOxygenSupply machine, int intervalTicks)
    {
        if (!CanSupply(machine)) return TreatmentPass.None;
        var rules = PhobosRulesDef.Current<PhobosMedicalRulesDef>();
        List<Pawn> occupants = LinkedBeds.MayTreat(Occupants(machine), out List<Pawn> held);
        List<Pawn> needing = occupants.Where(pawn => NeedsOxygen(pawn, rules)).ToList();
        List<Pawn> notNeeding = occupants.Where(pawn => !needing.Contains(pawn)).ToList();
        List<Pawn> patients = OxygenRule.WorstFirst(needing, Breathing, machine.Props.maxPatients);
        LinkedBeds.Give(patients, machine.Props.treatment ?? MedicalDefOf.PhobosMedical_OnOxygen, machine.Fuel, machine.Props.fuelPerPatientHour, intervalTicks);
        return new TreatmentPass(patients, notNeeding, held);
    }

    /// <summary>
    /// Oxygen for patients carried by something with oxygen to give (slice 27 of the 6 Dec 2026 round; FDP7): a vehicle's litters under its
    /// cabin oxygen. Each patient who needs it, by the same rule as a bed's (<see cref="NeedsOxygen"/>), is put on oxygen for the pass; the
    /// concentrator needs no fuel, only the vehicle's power and running engine, which the vehicle has checked.
    /// </summary>
    public static void GiveCarried(Thing carrier, IReadOnlyList<Pawn> patients, Phobos.Framework.Health.CarriedCareKind care, int intervalTicks)
    {
        if ((care & Phobos.Framework.Health.CarriedCareKind.Oxygen) == 0) return;
        var rules = PhobosRulesDef.Current<PhobosMedicalRulesDef>();
        List<Pawn>? needing = null;
        for (int i = 0; i < patients.Count; i++)
            if (NeedsOxygen(patients[i], rules)) (needing ??= new List<Pawn>()).Add(patients[i]);
        if (needing == null) return;
        LinkedBeds.Give(needing, MedicalDefOf.PhobosMedical_OnOxygen);
        if (Seen.Wants("medical.litter-oxygen", carrier))
            Seen.Note("medical.litter-oxygen", carrier, string.Join(", ", needing.Select(static p => p.LabelShort)), null,
                new[] { new KeyValuePair<string, double>("patients", needing.Count) });
    }

    public static OxygenStatus StatusOf(CompPhobosOxygenSupply machine, TreatmentPass pass) =>
        StatusOf(machine, pass.Treated.Count, pass.NotNeeding.Count);

    static OxygenStatus StatusOf(CompPhobosOxygenSupply machine, int patients, int notNeeding)
    {
        bool hasOxygen = machine.Fuel == null || machine.Fuel.HasFuel;
        int beds = machine.parent is Building_Bed || machine.Props.servesAdjacent ? 1 : machine.Facility?.LinkedBuildings?.Count ?? 0;
        return OxygenRule.Status(FlickUtility.WantsToBeOn(machine.parent), LinkedBeds.Powered(machine.parent), beds, hasOxygen, patients, notNeeding);
    }

    public static bool NeedsOxygen(Pawn pawn, PhobosMedicalRulesDef rules) =>
        pawn.RaceProps.IsFlesh && !pawn.Dead
        // Measured without the treatment: read with it, a patient it is helping looks well enough to be taken off it.
        && OxygenRule.NeedsOxygen(Hediff_PhobosOnOxygen.BreathingWithoutTreatments(pawn), PhobosBreathing.HasOxygenResponsiveCondition(pawn), rules.breathingNeedThreshold);

    static bool CanSupply(CompPhobosOxygenSupply machine) =>
        machine.parent.Spawned && (machine.parent is Building_Bed || machine.Facility != null || machine.Props.servesAdjacent)
        && StatusOf(machine, 0, 0) == OxygenStatus.Waiting;

    public static float Breathing(Pawn pawn) => pawn.health.capacities.GetLevel(PawnCapacityDefOf.Breathing);

    /// <summary>Whoever lies in the machine, if it is a bed (a pressure chamber); whoever lies beside it, for a trolley; else whoever lies
    /// in the beds it links to.</summary>
    static IEnumerable<Pawn> Occupants(CompPhobosOxygenSupply machine)
    {
        if (machine.parent is Building_Bed own) return own.CurOccupants;
        return machine.Props.servesAdjacent ? PatientsLyingBeside(machine.parent) : LinkedBeds.Patients(machine.Facility);
    }

    static IEnumerable<Pawn> PatientsLyingBeside(Thing machine)
    {
        Map map = machine.Map;
        foreach (IntVec3 cell in GenAdj.CellsAdjacent8Way(machine))
        {
            if (!cell.InBounds(map)) continue;
            List<Thing> things = cell.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Pawn pawn && Patients.IsFleshPerson(pawn) && Patients.IsLyingDown(pawn)) yield return pawn;
            }
        }
    }

}
