using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The colony's old treaties (Radio 0.449.0; MV4, the owner's card of 13 Dec 2026 "Kept as a record"): what each was, with whom, and when it began
/// and would have ended. Presentation only: the record is <see cref="GameComponent_PhobosWars.Treaties"/>, worded once when the window opens.
/// </summary>
public class Dialog_PhobosTreatyRecord : KitDialog
{
    const float LineHeight = 22f;

    readonly KitScroll scroll = new();
    readonly List<string> lines = new();
    readonly List<float> heights = new();
    float measuredWidth = -1f;

    protected override Vector2 WantedSize => new(700f, 560f);

    protected override string? Title => "PhobosRadioTreaties_Title".Translate();

    public Dialog_PhobosTreatyRecord()
    {
        IReadOnlyList<PhobosTreatyRecord> record = GameComponent_PhobosWars.Current?.Treaties ?? new List<PhobosTreatyRecord>();
        lines.Add("PhobosRadioTreaties_Intro".Translate(record.Count.Named("COUNT")).Resolve());
        foreach (PhobosTreatyRecord treaty in record)
        {
            string with = treaty.faction?.Name ?? treaty.factionName;
            string began = Date(treaty.began);
            lines.Add("• " + (treaty.ends < 0
                ? "PhobosRadioTreaties_Open".Translate(treaty.label.CapitalizeFirst().Named("TREATY"), with.Named("WITH"), began.Named("BEGAN"))
                : "PhobosRadioTreaties_Ending".Translate(treaty.label.CapitalizeFirst().Named("TREATY"), with.Named("WITH"), began.Named("BEGAN"),
                    Date(treaty.ends).Named("ENDS"))).Resolve());
        }
        if (Seen.Wants("radio.treaty-record"))
            Seen.Note("radio.treaty-record", null, record.Count + " treaties", null,
                new[] { new KeyValuePair<string, double>("treaties", record.Count) });
    }

    /// <summary>A tick as the game writes a date, at the longitude of the colony's home being looked at, or of none.</summary>
    static string Date(int tick)
    {
        if (tick < 0) return "?";
        Vector2 place = Find.CurrentMap is { } map ? Find.WorldGrid.LongLatOf(map.Tile) : Vector2.zero;
        return GenDate.DateFullStringAt(GenDate.TickGameToAbs(tick), place);
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        float width = body.width - 20f;
        if (!Mathf.Approximately(width, measuredWidth))
        {
            measuredWidth = width;
            heights.Clear();
            using (new TextBlock(GameFont.Small))
                foreach (string text in lines) heights.Add(Mathf.Max(LineHeight, Text.CalcHeight(text, width - 12f) + 2f));
        }
        Rect view = scroll.Begin(body);
        float y = 0f;
        for (int i = 0; i < lines.Count; i++)
        {
            if (scroll.InView(y, heights[i]))
                using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(i == 0 ? 0f : 12f, y, view.width - 12f, heights[i]), lines[i]);
            y += heights[i];
        }
        scroll.End(y);
    }
}
