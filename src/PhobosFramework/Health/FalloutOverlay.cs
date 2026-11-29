using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// The fallout overlay (Framework 0.390.0; docs/development/ground-fallout.md, slice 1): a toggle among the game's own map overlays, bottom
/// right, shown only on a map with fallout of ours and once the colony can measure it (<see cref="Dosimeter.CanSeeFallout"/>: Rimatomics'
/// Geiger research, or always without Rimatomics; the owner's card of 30 Nov 2026), which colours each cell by its rate in the open and
/// gives the reading under the cursor.
/// The toggle is the player's view only: off at every load, never saved. Its icon is ours once drawn
/// (<see cref="IconPath"/>), the game's pollution overlay icon until then.
/// </summary>
public static class FalloutOverlay
{
    /// <summary>Where our own icon will ship; the game's pollution overlay icon stands in until a picture is there.</summary>
    public const string IconPath = "Phobos/Framework/Radiation/FalloutOverlay";
    public const float Opacity = 0.4f;

    public static bool Shown;

    /// <summary>Whether the overlay draws now: on, and the colony able to measure radiation.</summary>
    public static bool Drawing => Shown && Dosimeter.CanSeeFallout;

    static Texture2D? icon;

    public static Texture2D Icon => icon ??= ContentFinder<Texture2D>.Get(IconPath, false) ?? TexButton.ShowPollutionOverlay;

    // Five bands of the rate in the open, grays an hour, from the negligible floor up; each ten times the last (authored colours).
    static readonly Color Faint = new(0.55f, 0.8f, 0.45f);
    static readonly Color Low = new(0.95f, 0.9f, 0.3f);
    static readonly Color Raised = new(0.95f, 0.65f, 0.15f);
    static readonly Color High = new(0.95f, 0.35f, 0.1f);
    static readonly Color Severe = new(0.75f, 0.1f, 0.1f);

    public static Color ColourFor(float graysPerHour) =>
        graysPerHour >= 0.1f ? Severe : graysPerHour >= 0.01f ? High : graysPerHour >= 0.001f ? Raised : graysPerHour >= 0.0001f ? Low : Faint;

    /// <summary>The reading under the cursor: the rate in the open, in grays, milligrays or micrograys an hour.</summary>
    public static string Reading(float graysPerHour)
    {
        string amount = graysPerHour >= 1f
            ? "PhobosFramework_FalloutGrays".Translate(graysPerHour.ToString("0.0").Named("AMOUNT"))
            : graysPerHour >= 0.001f
                ? "PhobosFramework_FalloutMilligrays".Translate((graysPerHour * 1000f).ToString(graysPerHour >= 0.01f ? "0" : "0.0").Named("AMOUNT"))
                : "PhobosFramework_FalloutMicrograys".Translate((graysPerHour * 1e6f).ToString("0").Named("AMOUNT"));
        return "PhobosFramework_FalloutReading".Translate(amount.Named("RATE"));
    }
}

/// <summary>
/// Adds the fallout overlay's toggle to the game's map overlay toggles (bottom right), on a map with fallout of ours only, as the game shows
/// its pollution toggle only where pollution can be, and only once the colony can measure radiation. A postfix: the game has no way to add
/// a toggle there.
/// </summary>
[HarmonyPatch(typeof(PlaySettings), nameof(PlaySettings.DoPlaySettingsGlobalControls), new[] { typeof(WidgetRow), typeof(bool) })]
public static class Patch_PlaySettings_DoPlaySettingsGlobalControls_FalloutOverlay
{
    public static void Postfix(WidgetRow row, bool worldView)
    {
        if (worldView || row == null || !FalloutFields.Active(Find.CurrentMap) || !Dosimeter.CanSeeFallout) return;
        row.ToggleableIcon(ref FalloutOverlay.Shown, FalloutOverlay.Icon, "PhobosFramework_FalloutOverlayToggle".Translate(), SoundDefOf.Mouseover_ButtonToggle);
    }
}
