using Phobos.Framework.Health;
using System.Collections.Generic;
using System.Linq;
using Phobos.Medical.Rules;
using Phobos.Medical.Services;
using RimWorld;
using Verse;

namespace Phobos.Medical.Comps;

/// <summary>A bed that gives a treatment condition to a burned occupant while its power is on. Other mods can add beds with this in XML.</summary>
public class CompProperties_PhobosBurnCare : CompProperties
{
    /// <summary>The condition an occupant with an open burn gets. Its effects are on its own Def, so they tune in XML.</summary>
    public HediffDef treatment = null!;

    public CompProperties_PhobosBurnCare() => compClass = typeof(CompPhobosBurnCare);
}

public class CompPhobosBurnCare : CompPhobosBedMachine
{
    public CompProperties_PhobosBurnCare Props => (CompProperties_PhobosBurnCare)props;

    protected override TreatmentPass Treat() => BurnCareService.Care(this);

    protected override string StatusLine() => (BurnCareService.StatusOf(this, pass) switch
    {
        BurnCareStatus.SwitchedOff => "PhobosMedical_BurnBedSwitchedOff".Translate(),
        BurnCareStatus.NoPower => "PhobosMedical_BurnBedNoPower".Translate(),
        BurnCareStatus.Treating => "PhobosMedical_BurnBedTreating".Translate(TreatmentPass.Names(pass.Treated).Named("PATIENTS")),
        BurnCareStatus.NotNeeded => "PhobosMedical_BurnBedNotNeeded".Translate(TreatmentPass.Names(pass.NotNeeding).Named("PATIENTS")),
        _ => "PhobosMedical_BurnBedWaiting".Translate(),
    }).Resolve();
}
