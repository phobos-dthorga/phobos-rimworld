using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>
/// Crops that cold or poison kills at a home, for its reports (Framework 0.442.0; docs/development/radio-mail.md, ML19): the game says so in one line at the top of the screen,
/// which a player looking at another map misses. A prefix notes where the plant stood, as a dead one stands nowhere; the postfix counts it. The game has no extension point
/// for a plant that dies of cold.
/// <para>Cost: one comparison for each plant that loses its leaves; for a crop at a home that reports, a look through what waits for its next report.</para>
/// </summary>
[HarmonyPatch(typeof(Plant), nameof(Plant.MakeLeafless), typeof(Plant.LeaflessCause), typeof(bool))]
public static class CropNews
{
    public static void Prefix(Plant __instance, out WorldObject? __state) =>
        __state = PhobosReports.Carrier != null && __instance.Spawned && __instance.IsCrop && PhobosReports.Wants(__instance.Map.Parent) ? __instance.Map.Parent : null;

    public static void Postfix(Plant __instance, Plant.LeaflessCause cause, WorldObject? __state)
    {
        if (__state == null || !__instance.Destroyed) return;
        NamedArgument crop = __instance.def.label.Named("CROP");
        string words = (cause == Plant.LeaflessCause.Cold ? "PhobosReports_CropCold" : "PhobosReports_CropPoison").Translate(crop).Resolve();
        PhobosReports.Post(__state, "crop:" + cause + ":" + __instance.def.defName, words, trouble: true);
    }
}
