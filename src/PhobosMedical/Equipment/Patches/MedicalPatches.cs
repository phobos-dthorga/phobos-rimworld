using HarmonyLib;
using Phobos.Medical.Comps;
using Phobos.Medical.Services;
using PipeSystem;
using RimWorld;
using Verse;

namespace Phobos.Medical.Patches;

/// <summary>
/// An unpowered liquid oxygen store takes in no more oxygen (the owner, 7 Nov 2026). Vanilla Expanded Framework's pipe network asks
/// each storage how much it can accept before filling it, and that getter is not virtual, so a building can't answer for itself: a
/// postfix sets the answer to nothing while <see cref="CompPhobosBoilOff"/> says the store is refusing. It only ever lowers the
/// answer, so the store still gives out what it holds. Runs on every pipe-network pass, so the check is one set lookup.
/// </summary>
[HarmonyPatch(typeof(CompResourceStorage), nameof(CompResourceStorage.AmountCanAccept), MethodType.Getter)]
public static class StoreAcceptPatch
{
    public static void Postfix(CompResourceStorage __instance, ref float __result)
    {
        if (__result > 0f && CompPhobosBoilOff.RefusesFilling(__instance)) __result = 0f;
    }
}

/// <summary>
/// The one-time letter recommending Vanilla Gravship Expanded (the owner, 7 Nov 2026). A postfix on the game's last start-up step
/// shows it once a colony is ready, new or loaded, with nothing saved in the game: a game component would leave a class name in the
/// save. <see cref="RecommendationService"/> decides whether it is due. The same step mends what an older version left in a save
/// (Medical 0.57.5: cataracts and tumours on artificial parts).
/// </summary>
[HarmonyPatch(typeof(Game), nameof(Game.FinalizeInit))]
public static class RecommendationLetterPatch
{
    public static void Postfix()
    {
        RecommendationService.ShowOnceIfDue();
        Phobos.Radiation.Services.LateEffects.MendArtificialParts();
    }
}
