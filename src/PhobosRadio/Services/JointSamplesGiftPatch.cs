using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;

namespace Phobos.Radio.Services;

/// <summary>
/// Takes the samples a town's researcher asked for (Radio 0.165.0; docs/development/radio-data-links.md, DL67), and the case of papers meant for them (0.168.0, DL71), out of
/// a gift that reaches the town, before the game
/// counts and takes the rest. The game has one call for every gift that lands, and drop pods, airdrops and supply runs all end in it, so no way of sending them needs
/// to know of samples. Nothing else is changed; a town nobody waits in costs one look through the towns worked with.
/// </summary>
[HarmonyPatch(typeof(FactionGiftUtility), nameof(FactionGiftUtility.GiveGift), new[] { typeof(List<ActiveTransporterInfo>), typeof(Settlement) })]
public static class JointSamplesGiftPatch
{
    public static void Prefix(List<ActiveTransporterInfo> pods, Settlement giveTo)
    {
        JointAsks.FromGift(pods, giveTo);
        JointJourneys.FromGift(pods, giveTo);
        // Radio 0.196.0 (docs/development/radio-mail.md, ML29 and ML33): goods somebody there wrote for. They stay in the gift.
        WorldPost.FromGift(pods, giveTo);
        // Radio 0.197.0 (ML28): a code book that is for them. Last, as it is used up.
        CodeBooks.FromGift(pods, giveTo);
        // Radio 0.208.0 (docs/development/living-region.md, LR4 and LR29): what is left is a radio for them, or silver towards one. It stays in the gift.
        TownSavings.FromGift(pods, giveTo);
    }
}
