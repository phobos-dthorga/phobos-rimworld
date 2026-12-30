using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>
/// A pit's page on the world map (D'thorga Industry 0.12.0; docs/development/world/open-cut.md, "Its screens"): Digging, Store, Hands and Coal left. It only shows; the pit's buttons decide.
/// <para>Cost: nothing unless it is open.</para>
/// </summary>
public class WITab_PhobosPit : KitWorldTab
{
    public const float PageWidth = 440f;
    const float HeadHeight = 34f, Gap = 8f, LineGap = 3f;

    public WITab_PhobosPit() => labelKey = "PhobosPit_Tab";

    WorldObject_PhobosPit? Pit => SelObject as WorldObject_PhobosPit;

    public override bool IsVisible => Pit != null;

    protected override float Width => PageWidth;

    protected override float WantedHeight => Pit is { } pit ? HeightOf(PitWords.Page(pit), PageWidth - KitTab.Margin * 2f) + KitTab.Margin * 2f : 0f;

    /// <summary>How tall a page is at a width.</summary>
    public static float HeightOf(PitPage page, float width)
    {
        float height = HeadHeight;
        foreach (PitPagePart part in page.Parts)
        {
            height += KitRows.SectionHeight + LineGap + Gap;
            foreach (string line in part.Lines) height += Text.CalcHeight(line, width) + LineGap;
        }
        return height;
    }

    protected override void DrawTab(Rect rect)
    {
        if (Pit is { } pit) Draw(rect, PitWords.Page(pit));
    }

    public static void Draw(Rect rect, PitPage page)
    {
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(rect.x, rect.y, rect.width, HeadHeight), page.Title.Truncate(rect.width));
        float y = rect.y + HeadHeight;
        foreach (PitPagePart part in page.Parts)
        {
            y = KitRows.SectionBar(new Rect(rect.x, y, rect.width, KitRows.SectionHeight), null, part.Heading) + LineGap;
            foreach (string line in part.Lines)
            {
                float height = Text.CalcHeight(line, rect.width);
                Widgets.Label(new Rect(rect.x, y, rect.width, height), line);
                y += height + LineGap;
            }
            y += Gap;
        }
    }
}
