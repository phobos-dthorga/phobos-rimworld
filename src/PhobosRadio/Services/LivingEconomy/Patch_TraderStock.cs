using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Traders' stock and silver by their town's goods (Radio 0.529.0; world industry slice 2, piece 3, EC9; docs/development/world-industry-slice-2.md): a
/// postfix on the game's one stock maker, which every town's restock, every visiting caravan, a visitor's small trader, our road parties and trade ships
/// all go through, with the tile and faction given. It changes how many of each line the made stock holds, and how much silver, by
/// <see cref="GoodsPrices.Restock"/>; trade ships in orbit are left alone there. No other active mod patches this method in the owner's game
/// (<c>query-patches.py who "ThingSetMaker_TraderStock.*"</c>, 20 Dec 2026); RimPacts, when on, patches it too, and then our silver stands down.
/// </summary>
[HarmonyPatch(typeof(ThingSetMaker_TraderStock), "Generate", typeof(ThingSetMakerParams), typeof(List<Thing>))]
internal static class Patch_ThingSetMaker_TraderStock_Generate
{
    static void Postfix(ThingSetMakerParams parms, List<Thing> outThings) => GoodsPrices.Restock(parms, outThings);
}
