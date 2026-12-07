using HarmonyLib;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// News of a life, patch one (Radio 0.301.0; docs/development/radio-mail-answers.md, MA47): a wedding. The game has no event or extension point for it; the ceremony's last step is
/// this method. A postfix that only reads the two who married and writes to those dear to them at other homes.
/// </summary>
[HarmonyPatch(typeof(MarriageCeremonyUtility), nameof(MarriageCeremonyUtility.Married))]
public static class LifeNewsWeddingPatch
{
    public static void Postfix(Pawn firstPawn, Pawn secondPawn) => LifeNews.Happened(LifeEvent.Wedding, firstPawn, secondPawn);
}

/// <summary>
/// Patch two: a birth (Biotech). The game has no event or extension point for a birth; this method makes the baby and returns it. A postfix that only reads the mother. Without
/// Biotech the method is never called.
/// </summary>
[HarmonyPatch(typeof(PregnancyUtility), nameof(PregnancyUtility.ApplyBirthOutcome))]
public static class LifeNewsBirthPatch
{
    public static void Postfix(Thing __result, Thing birtherThing)
    {
        if (__result is Pawn baby && birtherThing is Pawn mother) LifeNews.Happened(LifeEvent.Birth, mother, baby);
    }
}

/// <summary>
/// Patch three: a death. The game tells no listener of ours when a pawn dies; this is the method every death goes through. A postfix that returns at once for anyone not
/// one of the colony's people, and otherwise only writes letters.
/// </summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
public static class LifeNewsDeathPatch
{
    public static void Postfix(Pawn __instance)
    {
        if (__instance.Dead && __instance.Faction is { IsPlayer: true } && __instance.RaceProps.Humanlike) LifeNews.Happened(LifeEvent.Death, __instance);
    }
}
