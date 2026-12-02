using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Phobos.BurnsAndSmoke.Comps;
using Phobos.BurnsAndSmoke.Defs;
using Phobos.BurnsAndSmoke.Rules;
using Phobos.Framework.Gases;
using RimWorld;
using Verse;

namespace Phobos.BurnsAndSmoke.Services;

/// <summary>
/// The upper airway: a pawn that burns, or takes burn damage to the head or neck, may get an airway burn whose swelling builds
/// over hours. Fresh head and neck burn damage is noted as burns are added (the giver's hook) and consumed at the next pass. Animals with
/// lungs get it too from Medical 0.44.0 (the owner's answer of 3 Dec 2026); the player is told of their own, whose operation they order.
/// </summary>
public static class AirwayService
{
    sealed class FreshDamage
    {
        public float amount;
    }

    // Weak, so a load does not keep the last game's pawns.
    static readonly ConditionalWeakTable<Pawn, FreshDamage> freshHeadNeckDamage = new();
    /// <summary>Where each kind of body's airway is; worked out once for each, null for a body with neither a neck nor a head.</summary>
    static readonly Dictionary<BodyDef, BodyPartRecord?> airways = new();
    static BodyPartDef? neck;

    /// <summary>Called for every hediff the game adds to a pawn; notes burn damage on the head group or the neck.</summary>
    public static void NoteHediffAdded(Pawn pawn, Hediff hediff)
    {
        if (hediff is not Hediff_Injury || hediff.Part == null || !BurnLoadService.IsBurnLike(hediff.def)) return;
        if (!IsHeadOrNeck(pawn, hediff.Part)) return;
        freshHeadNeckDamage.GetOrCreateValue(pawn).amount += hediff.Severity;
    }

    static bool IsHeadOrNeck(Pawn pawn, BodyPartRecord part)
    {
        if (part.IsInGroup(BodyPartGroupDefOf.FullHead) || part.IsInGroup(BodyPartGroupDefOf.UpperHead)) return true;
        // An animal's head is in none of those groups: what counts is hanging from the neck, or from the head of a body without one.
        BodyPartRecord? airway = AirwayOf(pawn.RaceProps.body);
        if (airway == null) return false;
        for (BodyPartRecord? up = part; up != null; up = up.parent)
        {
            if (up == airway) return true;
        }
        return false;
    }

    /// <summary>The neck; on a body without one (a snake, a tortoise) the head, which is the branch of the body that holds the brain.</summary>
    static BodyPartRecord? AirwayOf(BodyDef body)
    {
        if (airways.TryGetValue(body, out BodyPartRecord? known)) return known;
        neck ??= DefDatabase<BodyPartDef>.GetNamedSilentFail("Neck");
        BodyPartRecord? found = null;
        foreach (BodyPartRecord part in body.AllParts)
        {
            if (neck != null && part.def == neck)
            {
                found = part;
                break;
            }
            if (found != null || !part.def.tags.Contains(BodyPartTagDefOf.ConsciousnessSource)) continue;
            BodyPartRecord branch = part;
            while (branch.parent is { parent: not null }) branch = branch.parent;
            if (branch.parent != null) found = branch;
        }
        airways[body] = found;
        return found;
    }

    public static void Apply(Pawn pawn, PhobosBurnRulesDef rules, BurnsAndSmokeSettings settings)
    {
        float fresh = 0f;
        if (freshHeadNeckDamage.TryGetValue(pawn, out FreshDamage? damage))
        {
            fresh = damage.amount;
            freshHeadNeckDamage.Remove(pawn);
        }
        if (!settings.airway || pawn.health.hediffSet.HasHediff(BurnsDefOf.PhobosBurns_AirwayBurn)) return;
        bool onFire = pawn.IsBurning();
        float chance = AirwayRule.OnsetChance(onFire, fresh, rules.airwayBaseChance, rules.airwayReferenceDamage, rules.airwayChanceAtReferenceDamage);
        if (chance <= 0f || !Rand.Chance(chance)) return;
        float exposure = onFire ? 1f : fresh / rules.airwayReferenceDamage;
        float smoke = pawn.Spawned ? PhobosGases.Breathed(pawn, GasKind.Smoke) : 0f;
        if (smoke > exposure) exposure = smoke;
        Start(pawn, exposure);
    }

    /// <summary>Only keeps the condition alive until its comp sets the real severity on its first check; not a tuning figure.</summary>
    const float StartingSeverity = 0.001f;

    public static void Start(Pawn pawn, float exposure)
    {
        BodyPartRecord? part = AirwayOf(pawn.RaceProps.body);
        if (part != null && pawn.health.hediffSet.PartIsMissing(part)) part = null;
        Hediff hediff = HediffMaker.MakeHediff(BurnsDefOf.PhobosBurns_AirwayBurn, pawn, part);
        hediff.Severity = StartingSeverity;
        var comp = hediff.TryGetComp<HediffComp_PhobosRiseThenFall>();
        if (comp != null) comp.peak = AirwayRule.Peak(exposure, PhobosBurnRulesDef.Current.airwayLightestPeak);
        pawn.health.AddHediff(hediff, part);
        if (pawn.RaceProps.Humanlike) return;
        Phobos.Medical.Seen.Note("medical.animal-airway", pawn);
        AnimalCare.Tell(pawn, "PhobosBurns_AnimalAirway");
    }
}
