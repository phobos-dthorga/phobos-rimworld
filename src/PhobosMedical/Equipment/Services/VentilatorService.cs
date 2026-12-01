using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Defs;
using Phobos.Framework.Health;
using Phobos.Medical.Comps;
using Phobos.Medical.Defs;
using Phobos.Medical.Rules;
using RimWorld;
using Verse;

namespace Phobos.Medical.Services;

/// <summary>Decides and does the ventilating: its pass is the bed machines' shared one, with those who need a breathing tube first as its
/// waiting list. The comp and its inspect text only call this.</summary>
public static class VentilatorService
{
    public static TreatmentPass Supply(CompPhobosVentilator machine)
    {
        if (!Working(machine)) return TreatmentPass.None;
        var rules = PhobosRulesDef.Current<PhobosMedicalRulesDef>();
        var treated = new List<Pawn>();
        var needingTube = new List<Pawn>();
        var notNeeding = new List<Pawn>();
        List<Pawn> occupants = LinkedBeds.MayTreat(LinkedBeds.Patients(machine.Facility), out List<Pawn> held);
        foreach (Pawn patient in occupants)
        {
            if (!patient.RaceProps.IsFlesh || patient.Dead || !VentilatorRule.Needs(Hediff_PhobosOnOxygen.BreathingWithoutTreatments(patient), rules.ventilatorBreathingFloor))
                notNeeding.Add(patient);
            else if (!AirwayTubes.HasTube(patient))
                needingTube.Add(patient);
            else if (treated.Count < machine.Props.maxPatients)
                treated.Add(patient);
        }
        LinkedBeds.Give(treated, machine.Props.treatment ?? MedicalDefOf.PhobosMedical_Ventilated);
        return new TreatmentPass(treated, notNeeding, held, waiting: needingTube);
    }

    public static VentilatorStatus StatusOf(CompPhobosVentilator machine, TreatmentPass pass)
    {
        int beds = machine.Facility?.LinkedBuildings?.Count ?? 0;
        return VentilatorRule.Status(FlickUtility.WantsToBeOn(machine.parent), LinkedBeds.Powered(machine.parent), beds,
            pass.Treated.Count, pass.Waiting.Count, pass.NotNeeding.Count);
    }

    /// <summary>Whether this patient lies in a bed with a working ventilator that would breathe for them once a tube is in.</summary>
    public static bool WaitingForTube(Pawn patient)
    {
        if (AirwayTubes.HasTube(patient)) return false;
        Building_Bed? bed = patient.CurrentBed();
        List<Thing>? facilities = bed?.TryGetComp<CompAffectedByFacilities>()?.LinkedFacilitiesListForReading;
        if (facilities == null) return false;
        var rules = PhobosRulesDef.Current<PhobosMedicalRulesDef>();
        if (!VentilatorRule.Needs(Hediff_PhobosOnOxygen.BreathingWithoutTreatments(patient), rules.ventilatorBreathingFloor)) return false;
        for (int i = 0; i < facilities.Count; i++)
        {
            CompPhobosVentilator? machine = facilities[i].TryGetComp<CompPhobosVentilator>();
            if (machine != null && Working(machine)) return true;
        }
        return false;
    }

    static bool Working(CompPhobosVentilator machine)
    {
        return machine.parent.Spawned && machine.Facility != null && FlickUtility.WantsToBeOn(machine.parent) && LinkedBeds.Powered(machine.parent);
    }

}
