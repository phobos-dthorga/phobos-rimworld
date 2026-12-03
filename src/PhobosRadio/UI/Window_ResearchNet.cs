using System;
using Phobos.Framework.Interface;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The last evening of the research net as it was heard (Radio 0.176.0; docs/development/radio-data-links.md, DL77): who spoke, how they came in and what they said, the
/// town that wants somebody to work with marked, and when the next one is. Presentation only: <see cref="JointNet"/> keeps it.
/// <para>Cost: nothing while shut. Open, the height of each text is worked out again only when the evening or the width changes.</para>
/// </summary>
public class Window_ResearchNet : Window
{
    const string Key = "The research net window";
    const float Head = 24f, Pad = 8f, IconSize = 20f;
    static readonly Color Soft = new(0.74f, 0.77f, 0.79f), Ours = new(0.36f, 0.62f, 0.82f), Theirs = new(0.85f, 0.68f, 0.23f);

    readonly Map home;
    JointNetEvening? shown;
    float[] heights = Array.Empty<float>();
    float width, total;
    Vector2 scroll;

    public Window_ResearchNet(Map home)
    {
        this.home = home;
        doCloseX = true;
        doCloseButton = true;
        draggable = true;
        resizeable = true;
        closeOnClickedOutside = true;
        absorbInputAroundWindow = false;
        forcePause = false;
    }

    public override Vector2 InitialSize => new(760f, 640f);

    public static void Open(Map home)
    {
        Find.WindowStack.TryRemove(typeof(Window_ResearchNet), doCloseSound: false);
        Find.WindowStack.Add(new Window_ResearchNet(home));
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (!home.IsPlayerHome || !Find.Maps.Contains(home)) { Close(); return; }
        if (UiGuard.Resting(Key)) { UiGuard.Fallback(inRect); return; }
        try { Draw(inRect); } catch (Exception e) { UiGuard.Report(Key, e); }
    }

    void Draw(Rect inRect)
    {
        JointNetEvening? evening = JointNet.LastAt(home);
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 40f, 34f), "PhobosRadioResearchNet_Title".Translate());
        float y = inRect.y + 34f;
        string when = evening == null ? "PhobosRadioResearchNet_None".Translate().Resolve()
            : (evening.Missed ? "PhobosRadioResearchNet_LastMissed" : "PhobosRadioResearchNet_LastHeard").Translate(
                GenDate.DateFullStringAt(evening.at, Find.WorldGrid.LongLatOf(home.Tile)).Named("DATE"), evening.listener.Named("LISTENER")).Resolve();
        string intro = when + " " + JointNet.NextText(home) + "\n" + "PhobosRadioResearchNet_Intro".Translate().Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft))
        {
            float high = Text.CalcHeight(intro, inRect.width);
            Widgets.Label(new Rect(inRect.x, y, inRect.width, high), intro);
            y += high + 8f;
        }
        if (evening == null || evening.turns.Count == 0) return;
        var outer = new Rect(inRect.x, y, inRect.width, inRect.yMax - CloseButSize.y - 10f - y);
        Measure(evening, outer.width - 18f);
        Widgets.BeginScrollView(outer, ref scroll, new Rect(0f, 0f, width, total));
        float top = 0f;
        for (int i = 0; i < evening.turns.Count; i++)
        {
            if (top + heights[i] >= scroll.y && top <= scroll.y + outer.height) Turn(new Rect(0f, top, width, heights[i] - 4f), evening.turns[i]);
            top += heights[i];
        }
        Widgets.EndScrollView();
    }

    void Measure(JointNetEvening evening, float wide)
    {
        if (shown == evening && Mathf.Approximately(width, wide) && heights.Length == evening.turns.Count) return;
        (shown, width, total) = (evening, wide, 0f);
        heights = new float[evening.turns.Count];
        using (new TextBlock(GameFont.Small))
            for (int i = 0; i < heights.Length; i++)
                total += heights[i] = Head + Text.CalcHeight(evening.turns[i].text, wide - 2f * Pad - 6f) + Pad + 4f;
    }

    void Turn(Rect row, JointNetTurn turn)
    {
        bool wants = !turn.ours && JointNet.CallOf(turn.town) != null;
        Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, wants ? 0.08f : 0.04f));
        PhobosRows.Edge(row, turn.ours ? Ours : wants ? Theirs : turn.faint ? PhobosWidgets.Off : PhobosWidgets.Good);
        float x = row.x + Pad + 4f;
        if (turn.field?.Icon is { } icon)
        {
            var spot = new Rect(x, row.y + 3f, IconSize, IconSize);
            GUI.DrawTexture(spot, icon, ScaleMode.ScaleToFit);
            TooltipHandler.TipRegion(spot, turn.field.LabelCap);
            x += IconSize + 6f;
        }
        string name = "PhobosRadioResearchNet_Speaker".Translate(turn.who.Named("WHO"), turn.from.Named("FROM")).Resolve();
        float right = row.xMax - 6f;
        if (wants)
        {
            const float Wide = 150f;
            var button = new Rect(right - Wide, row.y + 2f, Wide, 22f);
            TooltipHandler.TipRegion(button, () => JointNet.CallText(turn.town), 90210177);
            if (Widgets.ButtonText(button, "PhobosRadioResearchNet_Open".Translate())) Window_JointResearch.Open(home, turn.town, JointNet.CallOf(turn.town)?.wanted);
            right = button.x - 8f;
        }
        else if (!turn.ours)
        {
            string how = (turn.faint ? "PhobosRadioResearchNet_Faint" : turn.hearsUs ? "PhobosRadioResearchNet_Clear" : "PhobosRadioResearchNet_OneWay").Translate().Resolve();
            using var block = new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, Soft);
            float wide = Text.CalcSize(how).x + 4f;
            var spot = new Rect(right - wide, row.y + 2f, wide, 22f);
            Widgets.Label(spot, how);
            TooltipHandler.TipRegion(spot, (turn.faint ? "PhobosRadioResearchNet_FaintTip" : turn.hearsUs ? "PhobosRadioResearchNet_ClearTip" : "PhobosRadioResearchNet_OneWayTip").Translate());
            right = spot.x - 8f;
        }
        var title = new Rect(x, row.y + 2f, right - x, 22f);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, turn.ours ? Ours : Theirs)) Widgets.Label(title, name.Truncate(title.width));
        if (!turn.ours && turn.town is { Destroyed: false } town)
        {
            TooltipHandler.TipRegion(title, () => JointFields.Text(town), 90210178);
            Widgets.DrawHighlightIfMouseover(title);
            if (Widgets.ButtonInvisible(title)) CameraJumper.TryJumpAndSelect(new GlobalTargetInfo(town));
        }
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(row.x + Pad + 4f, row.y + Head, row.width - 2f * Pad - 6f, row.height - Head), turn.text);
    }
}
