using System.Collections.Generic;
using Phobos.Framework.Kit;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// "Who may raid" on one of the player's colonies on the world map (Framework 0.499.0; docs/development/location-matters-lessons.md, LM6): the
/// hostile towns whose raids may come to it, most likely first, as <see cref="RaidReach"/> lists them, and a line to each on the globe while it is
/// open. Clicking a town shows it on the globe. Presentation only. Added at start-up to every kind of settlement; it shows on the player's own.
/// <para>Cost: nothing unless the tab is open; then the kept list, worked out at most once a game hour.</para>
/// </summary>
public class WITab_PhobosRaidReach : KitWorldTab
{
    const float RowHeight = 48f, Gap = 6f, HeadHeight = 32f;

    static readonly KitTabState<KitScroll> scrolls = new();

    public WITab_PhobosRaidReach() => labelKey = "PhobosRaidReach_Tab";

    Settlement? Colony => SelObject is Settlement { Faction.IsPlayer: true } colony ? colony : null;

    public override bool IsVisible => Colony != null;

    protected override float Width => 520f;

    protected override float WantedHeight
    {
        get
        {
            if (Colony is not { } colony) return 300f;
            using var small = new TextBlock(GameFont.Small);
            int count = RaidReach.For(colony).Count;
            return KitTab.Margin * 2f + HeadHeight + Text.CalcHeight(Hint(), Width - KitTab.Margin * 2f) + Gap + Mathf.Max(1, count) * RowHeight;
        }
    }

    static string Hint() => "PhobosRaidReach_Hint".Translate();

    protected override void DrawTab(Rect rect)
    {
        if (Colony is not { } colony) return;
        RaidReach.TabShown(colony);
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(rect.x, rect.y, rect.width, HeadHeight), "PhobosRaidReach_Title".Translate(colony.LabelCap.Named("COLONY")).Resolve().Truncate(rect.width));
        float y = rect.y + HeadHeight;
        string hint = Hint();
        float hintHeight = Text.CalcHeight(hint, rect.width);
        GUI.color = ColoredText.SubtleGrayColor;
        Widgets.Label(new Rect(rect.x, y, rect.width, hintHeight), hint);
        GUI.color = Color.white;
        y += hintHeight + Gap;
        IReadOnlyList<RaidReachRow> rows = RaidReach.For(colony);
        var listArea = new Rect(rect.x, y, rect.width, rect.yMax - y);
        if (rows.Count == 0)
        {
            Widgets.Label(listArea, "PhobosRaidReach_None".Translate());
            return;
        }
        KitScroll scroll = scrolls.Get(colony.ID);
        Rect view = scroll.Begin(listArea);
        float at = 0f;
        for (int i = 0; i < rows.Count; i++)
        {
            if (scroll.InView(at, RowHeight)) DrawRow(new Rect(0f, at, view.width, RowHeight - 2f), rows[i], i);
            at += RowHeight;
        }
        scroll.End(at);
    }

    static void DrawRow(Rect row, RaidReachRow town, int index)
    {
        KitRows.Row(row, index);
        KitRows.Edge(row, town.Town.Faction.Color);
        var inner = new Rect(row.x + 8f, row.y + 2f, row.width - 10f, row.height - 4f);
        string share = "PhobosRaidReach_Share".Translate(Mathf.RoundToInt((float)(town.Share * 100.0)).Named("PERCENT"), town.Town.Faction.Name.Named("FACTION")).Resolve();
        Widgets.Label(new Rect(inner.x, inner.y, inner.width, 22f), (town.Town.LabelCap + "  " + share.Colorize(town.Town.Faction.Color)).Truncate(inner.width));
        string size = town.Kind != null
            ? "PhobosRaidReach_Size".Translate(town.Kind.Named("KIND"), town.People.Named("PEOPLE")).Resolve()
            : "PhobosRaidReach_SizeUnknown".Translate().Resolve();
        string where = "PhobosRaidReach_Where".Translate(WorldPlaces.DistanceText(town.Tiles).Named("DISTANCE"), WorldPlaces.Compass(town.Heading).Named("DIRECTION")).Resolve();
        string line = size + ", " + where;
        if (town.Felt >= 0.5) line += ". " + "PhobosRaidReach_Losses".Translate(Mathf.RoundToInt((float)town.Felt).Named("COUNT")).Resolve();
        GUI.color = ColoredText.SubtleGrayColor;
        Widgets.Label(new Rect(inner.x, inner.y + 22f, inner.width, 22f), line.Truncate(inner.width));
        GUI.color = Color.white;
        if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
        TooltipHandler.TipRegion(row, "PhobosRaidReach_RowTip".Translate(town.Town.LabelCap.Named("TOWN")));
        if (Widgets.ButtonInvisible(row)) KitGlobe.JumpTo(town.Town.Tile);
    }
}
