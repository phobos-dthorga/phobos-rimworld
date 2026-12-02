using System.Collections.Generic;
using Phobos.BurnsAndSmoke.Defs;
using Phobos.BurnsAndSmoke.Rules;
using RimWorld;
using Verse;

namespace Phobos.BurnsAndSmoke.Services;

/// <summary>
/// Forms a constricting eschar on a limb burned deep enough (see <see cref="EscharRule"/>), and lets it go once the burns on that limb
/// have healed below the mark (agent choice: the crust softens as the skin heals). Run on each burns pass. A limb is a leg or an arm,
/// found by the body part's tags (moving-limb core, manipulation-limb segment), so any race's limbs count without naming them, an
/// animal's among them (Medical 0.44.0); never the body itself, which is what a snake moves on.
/// </summary>
public static class EscharService
{
    static readonly Dictionary<BodyPartRecord, float> burnOnLimb = new();
    static readonly List<Hediff> toRemove = new();

    public static void Apply(Pawn pawn, PhobosBurnRulesDef rules, BurnsAndSmokeSettings settings)
    {
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        if (!settings.eschar)
        {
            Clear(pawn);
            return;
        }
        burnOnLimb.Clear();
        bool formed = false;
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff hediff = hediffs[i];
            if (hediff is not Hediff_Injury || hediff.Part == null || hediff.IsPermanent() || !BurnLoadService.IsBurnLike(hediff.def) || !IsLimb(hediff.Part)) continue;
            burnOnLimb.TryGetValue(hediff.Part, out float damage);
            burnOnLimb[hediff.Part] = damage + hediff.Severity;
        }
        toRemove.Clear();
        for (int i = 0; i < hediffs.Count; i++)
        {
            Hediff hediff = hediffs[i];
            if (hediff.Part == null || (hediff.def != BurnsDefOf.PhobosBurns_Eschar && hediff.def != BurnsDefOf.PhobosBurns_EscharReleased)) continue;
            burnOnLimb.TryGetValue(hediff.Part, out float damage);
            if (!EscharRule.Forms(damage, hediff.Part.def.GetMaxHealth(pawn), rules.escharPartHealthFraction)) toRemove.Add(hediff);
            if (hediff.def == BurnsDefOf.PhobosBurns_Eschar) burnOnLimb.Remove(hediff.Part);
        }
        foreach (Hediff softened in toRemove) pawn.health.RemoveHediff(softened);
        toRemove.Clear();
        foreach (KeyValuePair<BodyPartRecord, float> limb in burnOnLimb)
        {
            float limbHealth = limb.Key.def.GetMaxHealth(pawn);
            bool cut = Has(pawn, BurnsDefOf.PhobosBurns_EscharotomyWound, limb.Key);
            bool remembered = Has(pawn, BurnsDefOf.PhobosBurns_EscharReleased, limb.Key);
            // The cuts heal in days and the burns take longer: the limb remembers it was released until the burns are below the mark.
            if (cut && !remembered && EscharRule.Forms(limb.Value, limbHealth, rules.escharPartHealthFraction)) pawn.health.AddHediff(BurnsDefOf.PhobosBurns_EscharReleased, limb.Key);
            if (!EscharRule.NewEscharForms(limb.Value, limbHealth, rules.escharPartHealthFraction, cut || remembered)) continue;
            pawn.health.AddHediff(BurnsDefOf.PhobosBurns_Eschar, limb.Key);
            formed = true;
        }
        burnOnLimb.Clear();
        if (!formed || pawn.RaceProps.Humanlike) return;
        Phobos.Medical.Seen.Note("medical.animal-eschar", pawn);
        AnimalCare.Tell(pawn, "PhobosBurns_AnimalEschar");
    }

    /// <summary>Switched off: what is already on a limb goes too, or it would go on tightening with nothing to release it.</summary>
    public static void Clear(Pawn pawn)
    {
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = hediffs.Count - 1; i >= 0; i--)
        {
            if (hediffs[i].def == BurnsDefOf.PhobosBurns_Eschar || hediffs[i].def == BurnsDefOf.PhobosBurns_EscharReleased) pawn.health.RemoveHediff(hediffs[i]);
        }
    }

    static bool Has(Pawn pawn, HediffDef def, BodyPartRecord limb)
    {
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i].def == def && hediffs[i].Part == limb) return true;
        }
        return false;
    }

    public static bool IsLimb(BodyPartRecord part)
    {
        if (part.parent == null) return false;
        List<BodyPartTagDef> tags = part.def.tags;
        return tags.Contains(BodyPartTagDefOf.MovingLimbCore) || tags.Contains(BodyPartTagDefOf.ManipulationLimbSegment);
    }
}
