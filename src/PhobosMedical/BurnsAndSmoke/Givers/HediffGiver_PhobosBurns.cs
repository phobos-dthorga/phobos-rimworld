using Phobos.BurnsAndSmoke.Defs;
using Phobos.BurnsAndSmoke.Services;
using Phobos.Framework.Gases;
using RimWorld;
using Verse;

namespace Phobos.BurnsAndSmoke.Givers;

/// <summary>
/// The one engine hook: the game calls every hediff giver in a race's giver sets every 60 ticks per pawn, and tells it about
/// every condition added. This one is patched into the OrganicStandard set, so it reaches every flesh race, and works on people,
/// and on animals and insects while their setting is on (Medical 0.43.0; airway burns and eschar for animals from 0.44.0, caustic gas
/// for people only), that have burns, are burning, carry one of our conditions, or stand in smoke or carbon monoxide: everyone else costs a few
/// comparisons. Every pass recomputes the burn load and shock, applies smoke and carbon monoxide, rolls the airway burn, and forms or releases eschar on deeply burned limbs.
/// </summary>
public class HediffGiver_PhobosBurns : HediffGiver
{
    const int GiverIntervalTicks = 60;

    public override void OnIntervalPassed(Pawn pawn, Hediff cause)
    {
        if (pawn.Dead || pawn.health?.hediffSet == null) return;
        bool person = pawn.RaceProps.Humanlike;
        if (!person && !BadAir.HasLungs(pawn) && !BadAir.IsInsect(pawn)) return;
        PhobosBurnRulesDef rules = PhobosBurnRulesDef.Current;
        int interval = rules.recomputeIntervalTicks < GiverIntervalTicks ? GiverIntervalTicks : rules.recomputeIntervalTicks;
        // The game calls this once per 60 ticks, on a tick near the pawn's hash phase; one call in each interval lands here.
        if ((Find.TickManager.TicksGame + pawn.HashOffset()) % interval >= GiverIntervalTicks) return;
        BurnsAndSmokeSettings settings = BurnsAndSmokeMod.Settings;
        if (!person && !settings.creatures)
        {
            BurnLoadService.Clear(pawn);
            EscharService.Clear(pawn);
            return;
        }
        if (BadAir.IsInsect(pawn))
        {
            SmokeExposureService.ApplyToInsect(pawn, rules, settings, interval / 2500f);
            return;
        }
        if (!Interesting(pawn, person)) return;
        float days = interval / 60000f;
        float hours = interval / 2500f;
        BurnLoadService.Recompute(pawn, rules, settings, days);
        SmokeExposureService.Apply(pawn, rules, settings, hours);
        AirwayService.Apply(pawn, rules, settings);
        EscharService.Apply(pawn, rules, settings);
        if (!person) return;
        CausticService.Apply(pawn, rules, settings, interval);
        CausticService.CheckWashing(pawn, settings);
    }

    public override bool OnHediffAdded(Pawn pawn, Hediff hediff)
    {
        if (!pawn.RaceProps.Humanlike)
        {
            if (BurnsAndSmokeMod.Settings.creatures && BadAir.HasLungs(pawn)) AirwayService.NoteHediffAdded(pawn, hediff);
            return false;
        }
        AirwayService.NoteHediffAdded(pawn, hediff);
        ChemicalService.NoteHediffAdded(pawn, hediff);
        return false;
    }

    static bool Interesting(Pawn pawn, bool person)
    {
        HediffSet set = pawn.health.hediffSet;
        if (set.HasHediff(BurnsDefOf.PhobosBurns_BurnLoad) || set.HasHediff(BurnsDefOf.PhobosBurns_BurnShock)
            || set.HasHediff(BurnsDefOf.PhobosBurns_AirwayBurn) || set.HasHediff(BurnsDefOf.PhobosBurns_CarbonMonoxide)
            || set.HasHediff(BurnsDefOf.PhobosBurns_LungInjury) || set.HasHediff(BurnsDefOf.PhobosBurns_SmokeInhalation)
            || set.HasHediff(BurnsDefOf.PhobosBurns_Eschar) || set.HasHediff(BurnsDefOf.PhobosBurns_EscharReleased) || set.HasHediff(BurnsDefOf.PhobosBurns_CausticExposure))
        {
            return true;
        }
        if (BurnLoadService.HasBurn(pawn) || pawn.IsBurning()) return true;
        if (!person) return SmokeExposureService.Exposed(pawn);
        if (set.HasHediff(BurnsDefOf.PhobosBurns_ChemicalOnSkin)) return true;
        if (BurnsAndSmokeMod.Settings.causticStripAndRinse && CausticService.WearsContaminated(pawn)) return true;
        return SmokeExposureService.Exposed(pawn) || CausticService.InToxGas(pawn);
    }
}
