using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Work;

/// <summary>
/// Split attention (Framework 0.399.0; the owner's card of 1 Dec 2026, for the radio: a call that needs close attention, such as talking
/// someone through surgery, slows the caller's own work a little): a visible condition a person has while they do something beside their
/// work. Any mod may hold it under its own key; it stays while any key holds it, and goes with the last. What it costs is its Def's stage,
/// in XML, so it reads in the health tab and the work-speed explanation as the game's own conditions do.
/// <para>Cost: one condition added and one removed per hold; the game's stat cache does the rest.</para>
/// </summary>
public static class SplitAttention
{
    /// <summary>The person now has their attention split by <paramref name="key"/> (a stable, prefixed key). Safe to call again.</summary>
    public static void Begin(Pawn pawn, string key)
    {
        if (pawn.health == null || pawn.Dead || SplitAttentionDefOf.PhobosSplitAttention is not { } def) return;
        if (pawn.health.hediffSet.GetFirstHediffOfDef(def) is not Hediff_SplitAttention held)
        {
            held = (Hediff_SplitAttention)HediffMaker.MakeHediff(def, pawn);
            pawn.health.AddHediff(held);
        }
        held.Hold(key);
    }

    /// <summary><paramref name="key"/> no longer splits the person's attention; the condition goes when no key holds it.</summary>
    public static void End(Pawn pawn, string key)
    {
        if (pawn.health?.hediffSet is not { } set || SplitAttentionDefOf.PhobosSplitAttention is not { } def) return;
        if (set.GetFirstHediffOfDef(def) is not Hediff_SplitAttention held) return;
        held.Release(key);
        if (!held.Held) pawn.health.RemoveHediff(held);
    }

    /// <summary>Whether <paramref name="key"/> splits the person's attention now.</summary>
    public static bool Holds(Pawn pawn, string key) =>
        SplitAttentionDefOf.PhobosSplitAttention is { } def && pawn.health?.hediffSet?.GetFirstHediffOfDef(def) is Hediff_SplitAttention held && held.HeldBy(key);
}

/// <summary>The condition itself: the keys holding it, saved, so a save keeps it as long as what holds it.</summary>
public class Hediff_SplitAttention : HediffWithComps
{
    private List<string> keys = new();

    public bool Held => keys.Count > 0;

    public bool HeldBy(string key) => keys.Contains(key);

    internal void Hold(string key)
    {
        if (!keys.Contains(key)) keys.Add(key);
    }

    internal void Release(string key) => keys.Remove(key);

    /// <summary>Held by nothing after a load (a holder that saved nothing, or a mod removed): it goes by itself.</summary>
    public override bool ShouldRemove => !Held || base.ShouldRemove;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref keys, "PhobosSplitAttentionKeys", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) keys ??= new List<string>();
    }
}

[DefOf]
public static class SplitAttentionDefOf
{
    public static HediffDef? PhobosSplitAttention;

    static SplitAttentionDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SplitAttentionDefOf));
}
