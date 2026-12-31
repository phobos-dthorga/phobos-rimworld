using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Guide;

/// <summary>
/// "D'thorga Guide" on the bottom bar (Framework 0.870.0; IG17 in docs/development/in-game-guide.md; the owner's card of 23 Dec 2026, "Yes,
/// always shown"): opens the guide at what is selected, or at its list, and closes it when it is open. It has no tab of its own.
/// </summary>
public sealed class MainButtonWorker_PhobosGuide : MainButtonWorker
{
    string? words;

    public override void Activate() => ModGuide.Toggle();

    public override void DoButton(Rect rect)
    {
        if (Mouse.IsOver(rect)) RefreshWords();
        base.DoButton(rect);
    }

    /// <summary>Puts the key, as bound now, under the button's own words. Also done as a colony loads, for a mod that draws the bar itself.</summary>
    public void RefreshWords()
    {
        words ??= def.description;
        def.description = words + "\n\n" + GuideMark.KeyLine();
    }
}

/// <summary>
/// The <b>Guide</b> button in the info card's top line, on a thing the guide has a page for (Framework 0.870.0; IG7). The card's tabs are built
/// inside one method with no list to add to, so this draws after it; where no page covers the thing it does nothing.
/// </summary>
[HarmonyPatch(typeof(Dialog_InfoCard), nameof(Dialog_InfoCard.DoWindowContents), typeof(Rect))]
static class Patch_InfoCard_GuideButton
{
    const float Width = 120f;
    const float Height = 28f;
    /// <summary>Room for the card's close X.</summary>
    const float CloseRoom = 34f;

    static void Postfix(Rect inRect, Thing ___thing, Def ___def)
    {
        Def? shown = ___thing != null ? ModGuide.DefOf(___thing) : ___def;
        if (ModGuide.PlaceOf(shown) is not { } place) return;
        var rect = new Rect(inRect.xMax - CloseRoom - Width, inRect.y + 18f, Width, Height);
        GuideMark.TipOn(rect);
        using (new TextBlock(GameFont.Small))
            if (Widgets.ButtonText(rect, "PhobosGuide_CardButton".Translate())) ModGuide.Open(place.Page, place.Section, from: "info-card", what: shown!.defName);
    }
}

/// <summary>
/// The guide's "?" beside a research project's name in the game's research window, for a project the guide has a page for (Framework 0.1039.0).
/// Nothing else in that window names the project as a Def with a card, so without this its page had no way in.
/// </summary>
[HarmonyPatch(typeof(MainTabWindow_Research), "DrawProjectPrimaryInfo")]
static class Patch_ResearchWindow_GuideMark
{
    /// <summary>Down from the top of the name's line, to stand level with its first words.</summary>
    const float Down = 4f;

    static void Prefix(float y, out float __state) => __state = y;

    static void Postfix(Rect rect, ResearchProjectDef? ___selectedProject, float __state) =>
        GuideMark.ForDef(___selectedProject, new Rect(0f, __state + Down, rect.width, GuideMark.Size), "research");
}

/// <summary>
/// The first-steps letter with <b>Read the guide</b> among its answers (Framework 0.870.0; IG8). Reading leaves the letter in place. It holds
/// nothing of its own in a save.
/// </summary>
public sealed class ChoiceLetter_PhobosFirstSteps : StandardLetter
{
    public override IEnumerable<DiaOption> Choices
    {
        get
        {
            if (ModGuide.Pages.Count > 0)
                yield return new DiaOption("PhobosGuide_Read".Translate()) { action = () => ModGuide.Open(from: "letter"), resolveTree = true };
            foreach (DiaOption choice in base.Choices) yield return choice;
        }
    }
}
