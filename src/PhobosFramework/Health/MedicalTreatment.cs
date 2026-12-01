using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>One pass of a treating building: who it treated, who it found in its beds but left alone because they don't need it, who the
/// patient rule held back (<see cref="Patients.MayTreat"/>: set to no care), and who needs something else first (a ventilator's breathing
/// tube). The other lists are what let the inspect text say why a patient gets nothing. Derived, so never saved.</summary>
public sealed class TreatmentPass
{
    public static readonly TreatmentPass None = new(new List<Pawn>(), new List<Pawn>());

    public readonly List<Pawn> Treated;
    public readonly List<Pawn> NotNeeding;
    public readonly List<Pawn> Held;
    public readonly List<Pawn> Waiting;

    public TreatmentPass(List<Pawn> treated, List<Pawn> notNeeding, List<Pawn>? held = null, List<Pawn>? waiting = null)
    {
        Treated = treated;
        NotNeeding = notNeeding;
        Held = held ?? new List<Pawn>();
        Waiting = waiting ?? new List<Pawn>();
    }

    public static string Names(List<Pawn> pawns) => string.Join(", ", pawns.Select(p => p.LabelShort));
}

/// <summary>Starting or keeping up a treatment condition. It lapses by itself once nothing refreshes it (<see cref="HediffComp_PhobosTreatment"/>).</summary>
public static class MedicalTreatment
{
    /// <summary>Gives the condition or keeps it going, and returns it. A condition saved under an older class is replaced, so a Def's
    /// class can change between versions; the replacement is idempotent and the condition is only ever the caller's own.</summary>
    public static Hediff? GiveOrRefresh(Pawn patient, HediffDef treatment)
    {
        Hediff? condition = patient.health.hediffSet.GetFirstHediffOfDef(treatment);
        if (condition != null && condition.GetType() != treatment.hediffClass)
        {
            patient.health.RemoveHediff(condition);
            condition = null;
        }
        condition ??= patient.health.AddHediff(treatment);
        condition?.TryGetComp<HediffComp_PhobosTreatment>()?.Refresh();
        return condition;
    }
}

/// <summary>A treatment condition's clock: it lapses unless its source keeps refreshing it, so it cannot outlive that source.</summary>
public class HediffCompProperties_PhobosTreatment : HediffCompProperties
{
    /// <summary>How long the condition lingers after its last refresh, in ticks. 600 is a machine pass of 250 with room to spare (authored).</summary>
    public int lingerTicks = 600;

    public HediffCompProperties_PhobosTreatment() => compClass = typeof(HediffComp_PhobosTreatment);
}

public class HediffComp_PhobosTreatment : HediffComp
{
    int lastSupplyTick = -1;

    public HediffCompProperties_PhobosTreatment TreatmentProps => (HediffCompProperties_PhobosTreatment)props;

    public void Refresh() => lastSupplyTick = Find.TickManager.TicksGame;

    public override bool CompShouldRemove =>
        lastSupplyTick >= 0 && Find.TickManager.TicksGame > lastSupplyTick + TreatmentProps.lingerTicks;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref lastSupplyTick, "PhobosMedical_LastSupplyTick", -1);
    }
}
