using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A machine's report on paper (Radio 0.314.0; docs/development/radio-mail-answers.md, MA52): its figures as a small bar graph under the words, in the paper's own ink, with the
/// marked part of each bar (unknown contacts) in red. The figures are read from the letter once, when it is first drawn.
/// </summary>
public sealed class RadioMachineMailWorker : PhobosMailWorker, IMailDrawing
{
    const float GraphHigh = 64f, LabelHigh = 18f;
    static readonly Color Marked = new(0.62f, 0.12f, 0.10f);

    int readId = -1;
    List<int> bars = new(), marked = new();
    bool days;

    void Read(PhobosMessage message)
    {
        if (readId == message.id) return;
        readId = message.id;
        bars = MailFactsRule.Numbers(message.data, MachineMail.FactBars);
        marked = MailFactsRule.Numbers(message.data, MachineMail.FactMarked);
        days = MailFactsRule.Get(message.data, MachineMail.FactBarsOf).Contains(MachineMail.BarsDays);
    }

    public float High(PhobosMessage message, float width)
    {
        Read(message);
        return bars.Count == 0 ? 0f : GraphHigh + LabelHigh;
    }

    public void Draw(Rect rect, PhobosMessage message, Color ink, Color paper)
    {
        Read(message);
        if (bars.Count == 0) return;
        int most = 1;
        foreach (int bar in bars) most = Mathf.Max(most, bar);
        var graph = new Rect(rect.x, rect.y, Mathf.Min(rect.width, bars.Count * 14f), GraphHigh);
        float step = graph.width / bars.Count;
        Widgets.DrawBoxSolid(new Rect(graph.x, graph.yMax, graph.width, 1f), new Color(ink.r, ink.g, ink.b, 0.5f));
        for (int i = 0; i < bars.Count; i++)
        {
            float high = graph.height * bars[i] / most, red = i < marked.Count ? graph.height * Mathf.Min(marked[i], bars[i]) / most : 0f;
            var bar = new Rect(graph.x + i * step + 1f, graph.yMax - high, Mathf.Max(1f, step - 2f), high);
            Widgets.DrawBoxSolid(bar, new Color(ink.r, ink.g, ink.b, 0.8f));
            if (red > 0f) Widgets.DrawBoxSolid(new Rect(bar.x, graph.yMax - red, bar.width, red), Marked);
        }
        string first = (days ? "PhobosRadioMachine_FirstDay" : "PhobosRadioMachine_FirstHour").Translate().Resolve();
        string last = (days ? "PhobosRadioMachine_LastDay" : "PhobosRadioMachine_LastHour").Translate().Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, new Color(ink.r, ink.g, ink.b, 0.75f))) Widgets.Label(new Rect(graph.x, graph.yMax + 2f, graph.width / 2f, LabelHigh), first);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, new Color(ink.r, ink.g, ink.b, 0.75f))) Widgets.Label(new Rect(graph.center.x, graph.yMax + 2f, graph.width / 2f, LabelHigh), last);
    }

    public void Free()
    {
        readId = -1;
        bars = new List<int>();
        marked = new List<int>();
    }
}
