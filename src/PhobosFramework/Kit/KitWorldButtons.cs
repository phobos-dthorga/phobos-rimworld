using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>One of the world map's small buttons at its foot (Framework 0.847.0): its icon, its tooltip, what it does, and whether it is shown now.</summary>
/// <param name="Key">Its name, so it is added once however often a mod asks.</param>
/// <param name="Icon">Its picture, never null: give a visible one of yours where a lookup can fail.</param>
/// <param name="Tip">Its tooltip, asked as it is drawn.</param>
/// <param name="Act">What a click does.</param>
/// <param name="Shown">Whether it is shown now; null for always. Asked every frame the world map is drawn, so keep it cheap.</param>
/// <param name="Lit">Whether it is drawn as on, for a button that opens something already open; null for never.</param>
public sealed record KitWorldButton(string Key, Texture2D Icon, Func<string> Tip, Action Act, Func<bool>? Shown = null, Func<bool>? Lit = null);

/// <summary>
/// The world map's small buttons at its foot, by the date and the speed buttons (Framework 0.847.0; LC15 in docs/development/launch-control.md): a short
/// list any part or mod adds to with <see cref="Add"/>, drawn by the Framework's one patch of the game's row there
/// (<see cref="Patch_PlaySettings_DoPlaySettingsGlobalControls_WorldButtons"/>). So two mods of ours never patch that row twice. Territory's own button
/// is one of them since Framework 0.957.0, added first by the Framework's world part.
/// <para>Cost: each button's <see cref="KitWorldButton.Shown"/> and its icon, every frame the world map is drawn; nothing on a colony's map.</para>
/// </summary>
public static class KitWorldButtons
{
    static readonly List<KitWorldButton> buttons = new();

    /// <summary>Adds a button, or puts it in the place of one with the same key. Call it once, from a static constructor or the mod's own.
    /// <paramref name="first"/>: before those added so far, for a button that has always stood first (territory's).</summary>
    public static void Add(KitWorldButton button, bool first = false)
    {
        int at = buttons.FindIndex(one => one.Key == button.Key);
        if (at >= 0) buttons[at] = button;
        else if (first) buttons.Insert(0, button);
        else buttons.Add(button);
    }

    /// <summary>Draws the buttons shown now, in their order, on the game's own row; from the Framework's patch alone.</summary>
    internal static void Draw(WidgetRow row)
    {
        foreach (KitWorldButton button in buttons)
        {
            if (button.Shown?.Invoke() == false) continue;
            bool lit = button.Lit?.Invoke() == true, was = lit;
            row.ToggleableIcon(ref lit, button.Icon, button.Tip(), SoundDefOf.Mouseover_ButtonToggle);
            if (lit != was) button.Act();
        }
    }
}

/// <summary>
/// Draws every button a part or mod has added to <see cref="KitWorldButtons"/> on the world map's own overlay buttons, bottom right. A postfix: the game
/// has no way to add a button there. It was territory's patch until Framework 0.957.0, when territory moved to the Framework's world part and its button
/// became one of the list; the patch stays in the core, so a button another author adds is drawn with the Framework alone.
/// <para>Cost: with no button added, one check each frame the buttons are drawn.</para>
/// </summary>
[HarmonyPatch(typeof(PlaySettings), nameof(PlaySettings.DoPlaySettingsGlobalControls), new[] { typeof(WidgetRow), typeof(bool) })]
public static class Patch_PlaySettings_DoPlaySettingsGlobalControls_WorldButtons
{
    public static void Postfix(WidgetRow row, bool worldView)
    {
        if (worldView && row != null) KitWorldButtons.Draw(row);
    }
}
