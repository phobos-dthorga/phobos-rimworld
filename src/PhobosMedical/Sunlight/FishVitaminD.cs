using RimWorld;
using Verse;

namespace Phobos.Medical.Sunlight;

/// <summary>
/// Fish counts as the day's vitamin D (Medical 0.56.0; the owner's card pe-vd-fish, "Fish counts", 20 Dec 2026): raw fish, or a meal with a
/// fish among its ingredients, gives the same day's dose a vitamin D tablet does (<c>PhobosMedical_VitaminDDose</c>). Fish are what the game
/// files under its "Fish" category (Odyssey's, and any mod's that uses it); with no such category, nothing is added. Oily fish is the one food
/// with real vitamin D in it; counting every fish alike is a gameplay simplification [A].
/// <para>Cost: at start-up, one pass over the ThingDefs; then, with the setting on, one look at a meal's ingredients each time it is eaten.
/// With the setting off, nothing but the check.</para>
/// </summary>
public sealed class IngestionOutcomeDoer_PhobosFishVitaminD : IngestionOutcomeDoer
{
    protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
    {
        if (!GameComponent_PhobosVitaminD.Enabled || ingestedCount <= 0 || !pawn.RaceProps.Humanlike) return;
        if (!FishVitaminD.HasFish(ingested)) return;
        if (pawn.health.hediffSet.HasHediff(VitaminDDefOf.PhobosMedical_VitaminDDose)) return;
        pawn.health.AddHediff(VitaminDDefOf.PhobosMedical_VitaminDDose);
        if (Seen.Wants("medical.vitamin-d-fish", pawn)) Seen.Note("medical.vitamin-d-fish", pawn, ingested.def.defName);
    }
}

/// <summary>Adds <see cref="IngestionOutcomeDoer_PhobosFishVitaminD"/> to every fish and every meal made from ingredients, once at start-up.</summary>
[StaticConstructorOnStartup]
public static class FishVitaminD
{
    static readonly ThingCategoryDef? Fish = DefDatabase<ThingCategoryDef>.GetNamedSilentFail("Fish");

    static FishVitaminD()
    {
        if (Fish == null) return;
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.ingestible == null || def.IsDrug) continue;
            if (!IsFish(def) && !def.HasComp(typeof(CompIngredients))) continue;
            def.ingestible.outcomeDoers ??= new System.Collections.Generic.List<IngestionOutcomeDoer>();
            def.ingestible.outcomeDoers.Add(new IngestionOutcomeDoer_PhobosFishVitaminD());
        }
    }

    static bool IsFish(ThingDef def) => Fish != null && def.IsWithinCategory(Fish);

    /// <summary>Whether this is a fish, or holds one among its ingredients.</summary>
    public static bool HasFish(Thing thing)
    {
        if (IsFish(thing.def)) return true;
        if (thing.TryGetComp<CompIngredients>() is not { } comp) return false;
        foreach (ThingDef ingredient in comp.ingredients)
            if (IsFish(ingredient)) return true;
        return false;
    }
}
