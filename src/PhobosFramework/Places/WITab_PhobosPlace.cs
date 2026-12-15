using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Settling;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Places;

/// <summary>
/// "Resting" on a resting place's world-map pane (Framework 0.728.0; PS14 in docs/development/places-that-sleep.md): since when it rests, its
/// people and animals, the days of food and feed its stores held when it went to rest, and what will be settled when it wakes and what waits
/// (SB4's list). Presentation only: the figures are the census kept at rest, and the list is <see cref="SettleUpRule"/>'s.
/// <para>Cost: nothing unless it is open; then a few kept figures. The game has no tab of its own on a map, so the place's tab is here.</para>
/// </summary>
public class WITab_PhobosPlace : KitWorldTab
{
    const float Line = 24f, HeadHeight = 32f, Gap = 8f;

    public WITab_PhobosPlace() => labelKey = "PhobosPlaces_Tab";

    Map? RestingMap => SelObject is MapParent { HasMap: true, Map: { } map } && PlaceRest.IsResting(map) ? map : null;

    public override bool IsVisible => RestingMap != null;

    protected override float Width => 420f;

    protected override float WantedHeight => KitTab.Margin * 2f + HeadHeight + Line * (Lines().Count + 2) + Gap * 3f;

    /// <summary>The tab's lines, from the kept census and the settling list.</summary>
    List<(string text, bool head)> Lines()
    {
        var lines = new List<(string, bool)>();
        if (RestingMap is not { } map) return lines;
        lines.Add((PlaceButtons.SinceLine(map), false));
        PhobosPlace? place = GameComponent_PhobosPlaces.Current?.Of(map);
        RoomCensus census = place?.census ?? default;
        lines.Add((SettleWords.Food(census) ?? "PhobosPlaces_NobodyEats".Translate().Resolve(), false));
        if (SettleWords.Feed(census) is { } feed) lines.Add((feed, false));
        SettleLines chosen = PlaceRest.SettleLinesNow;
        lines.Add(("PhobosPlaces_TabSettled".Translate().Resolve(), true));
        var waiting = new List<string>();
        foreach (SettleEntry entry in SettleUpRule.List(chosen))
        {
            if (entry.Settled) lines.Add(("  " + SettleWords.Line(entry.Line), false));
            else waiting.Add(SettleWords.Line(entry.Line));
        }
        foreach (WaitingLine line in SettleUpRule.AlwaysWaiting) waiting.Add(SettleWords.Waiting(line));
        lines.Add(("PhobosPlaces_TabWaits".Translate().Resolve(), true));
        foreach (string line in waiting) lines.Add(("  " + line, false));
        return lines;
    }

    protected override void DrawTab(Rect rect)
    {
        if (RestingMap is not { } map) return;
        using (new TextBlock(GameFont.Medium))
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, HeadHeight), PlaceRest.PlaceName(map).Truncate(rect.width));
        float y = rect.y + HeadHeight;
        foreach ((string text, bool head) in Lines())
        {
            if (head) y += Gap;
            float height = Mathf.Max(Line, Text.CalcHeight(text, rect.width));
            if (head) GUI.color = ColoredText.SubtleGrayColor;
            Widgets.Label(new Rect(rect.x, y, rect.width, height), text);
            GUI.color = Color.white;
            y += height;
        }
    }
}
