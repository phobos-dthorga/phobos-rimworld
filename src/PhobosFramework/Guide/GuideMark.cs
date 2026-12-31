using System;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Guide;

/// <summary>
/// The guide's "?" (Framework 0.870.0; IG19 and IG21 in docs/development/in-game-guide.md): drawn the same on a window's title, on a machine's
/// main button and beside the info card's Guide button, with one tip, which names the D'thorga Guide and its key as bound, so each use teaches
/// where the rest is. The tip's words are put together only while the pointer rests on one.
/// </summary>
public static class GuideMark
{
    /// <summary>A mark's side.</summary>
    public const float Size = 20f;

    const int TipId = 723190871;
    static readonly Func<string> TipWords = Tip;

    /// <summary>What every way into the guide says: that it opens the D'thorga Guide here, and the key that opens it anywhere.</summary>
    public static string Tip() => "PhobosGuide_MarkTip".Translate().Resolve() + "\n\n" + KeyLine();

    /// <summary>The key's own line, with the key as the player has bound it, or how to give it one.</summary>
    public static string KeyLine() => Key is { } key
        ? "PhobosGuide_KeyLine".Translate(key.Named("KEY")).Resolve()
        : "PhobosGuide_KeyLineNone".Translate().Resolve();

    /// <summary>The guide's key as bound, in the game's own words for it, or null when the player has cleared it.</summary>
    public static string? Key => GuideDefOf.PhobosGuide_Open.MainKey == KeyCode.None ? null : GuideDefOf.PhobosGuide_Open.MainKeyLabel;

    /// <summary>Gives <paramref name="rect"/> the shared tip.</summary>
    public static void TipOn(Rect rect) => TooltipHandler.TipRegion(rect, TipWords, TipId);

    /// <summary>The mark as a button of its own; true when pressed.</summary>
    public static bool Button(Rect rect)
    {
        TipOn(rect);
        return Widgets.ButtonText(rect, "?");
    }

    /// <summary>
    /// The mark for a Def, at the top right of <paramref name="rect"/> (Framework 0.1039.0): pressed, it opens the Def's page. Draws nothing where no
    /// page covers it.
    /// </summary>
    public static void ForDef(Def? def, Rect rect, string from)
    {
        if (ModGuide.PlaceOf(def) is not { } place) return;
        if (Button(new Rect(rect.xMax - Size, rect.y, Size, Size))) ModGuide.Open(place.Page, place.Section, from: from, what: def!.defName);
    }
}

/// <summary>
/// The "?" in the corner of a machine's main button (GB7 in docs/development/gizmo-crowding.md, IG15): it takes no tile, and opens the guide at
/// the machine's page. The corner is the top left one: a switch keeps its tick at the top right. Nothing is drawn where no page covers the
/// machine and no page was given to fall back on, nor on a button squeezed small. It works on a greyed button too.
/// </summary>
public sealed class GuideCorner
{
    const float Inset = 4f;

    readonly Rules.GuidePlace? place;
    readonly string? seenOn;
    Rect at;

    /// <param name="of">The machine whose page opens.</param>
    /// <param name="fallbackPage">The page for a machine no page names, such as another author's vehicle; null for none.</param>
    public GuideCorner(Def? of, string? fallbackPage = null)
    {
        place = ModGuide.PlaceOf(of) ?? (ModGuide.Page(fallbackPage) != null ? new Rules.GuidePlace(fallbackPage!, "") : null);
        seenOn = of?.defName;
    }

    /// <summary>Whether the pointer is on the mark, so the button beneath leaves its own tip out.</summary>
    public bool Hovered => place != null && Mouse.IsOver(at);

    /// <summary>Before the button is drawn, so a press on the mark is the mark's and never the button's. True when pressed.</summary>
    public bool Pressed(Vector2 topLeft)
    {
        if (place == null) return false;
        at = new Rect(topLeft.x + Inset, topLeft.y + Inset, GuideMark.Size, GuideMark.Size);
        return Widgets.ButtonInvisible(at);
    }

    /// <summary>After the button is drawn: the mark over it, then the guide, if the mark was pressed.</summary>
    public GizmoResult Finish(GizmoResult result, bool pressed)
    {
        if (place == null) return result;
        GUI.color = Mouse.IsOver(at) ? GenUI.MouseoverColor : Color.white;
        GUI.DrawTexture(at, TexUI.GrayTextBG);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter)) Widgets.Label(at, "?");
        GUI.color = Color.white;
        GuideMark.TipOn(at);
        if (!pressed) return result;
        SoundDefOf.Click.PlayOneShotOnCamera();
        ModGuide.Open(place.Page, place.Section, from: "corner", what: seenOn);
        return new GizmoResult(GizmoState.Clear);
    }
}

/// <summary>A machine's main button with the guide's "?" in its corner (Framework 0.870.0): <see cref="Command_Action"/> in every other way.</summary>
public class Command_PhobosGuided : Command_Action
{
    readonly GuideCorner corner;

    public Command_PhobosGuided(Def? of, string? fallbackPage = null) => corner = new GuideCorner(of, fallbackPage);

    protected override bool DoTooltip => !corner.Hovered;

    public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
    {
        bool pressed = corner.Pressed(topLeft);
        return corner.Finish(base.GizmoOnGUI(topLeft, maxWidth, parms), pressed);
    }
}

/// <summary>As <see cref="Command_PhobosGuided"/>, for a machine whose main button is a switch.</summary>
public class Command_PhobosGuidedToggle : Command_Toggle
{
    readonly GuideCorner corner;

    public Command_PhobosGuidedToggle(Def? of, string? fallbackPage = null) => corner = new GuideCorner(of, fallbackPage);

    protected override bool DoTooltip => !corner.Hovered;

    public override GizmoResult GizmoOnGUI(Vector2 topLeft, float maxWidth, GizmoRenderParms parms)
    {
        bool pressed = corner.Pressed(topLeft);
        return corner.Finish(base.GizmoOnGUI(topLeft, maxWidth, parms), pressed);
    }
}
