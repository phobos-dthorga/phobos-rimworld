using System.Collections.Generic;
using HarmonyLib;
using Verse;

namespace Phobos.Framework.News;

/// <summary>
/// A News button on the game's main menu, right under Mods, that opens every mod's news (Framework 0.611.0; the owner's card of 11 Dec
/// 2026, N3). The game builds its menu as a fresh list each frame and has no way in for another entry, so one prefix adds ours to that list
/// before it is drawn, as UI Rethemed's main bar adds its own after Options (read in its code); both insert by the game's own labels, so
/// they sit side by side. Only on the main menu: the menu in a running game is left as it is. If the game's Mods entry cannot be found
/// (another mod rebuilt the menu), nothing is added. Text only, as the game's own entries are.
/// </summary>
public static class MainMenuNews
{
    static ListableOption? button;
    static string? modsLabel;
    static LoadedLanguage? labelsIn;

    /// <summary>Puts the News button after the game's Mods entry, once, in a list being drawn on the main menu.</summary>
    public static void Add(List<ListableOption>? list)
    {
        if (Current.ProgramState != ProgramState.Entry || list == null) return;
        if (labelsIn != LanguageDatabase.activeLanguage || button == null)
        {
            labelsIn = LanguageDatabase.activeLanguage;
            modsLabel = "Mods".Translate();
            button = new ListableOption("PhobosNews_MenuButton".Translate(), ModNews.OpenArchive);
        }
        if (list.Contains(button)) return;
        int mods = list.FindIndex(option => option.label == modsLabel && option is not ListableOption_WebLink);
        if (mods < 0) return;
        list.Insert(mods + 1, button);
    }
}

/// <summary>Adds the News button to the main menu's list before the game draws it (<see cref="MainMenuNews"/>). UI only.</summary>
[HarmonyPatch(typeof(OptionListingUtility), nameof(OptionListingUtility.DrawOptionListing), typeof(UnityEngine.Rect), typeof(List<ListableOption>))]
public static class Patch_OptionListingUtility_DrawOptionListing
{
    public static void Prefix(List<ListableOption> optList) => MainMenuNews.Add(optList);
}
