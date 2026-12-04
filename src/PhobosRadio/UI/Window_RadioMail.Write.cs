using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>Writing (Radio 0.144.0, a pane since 0.184.0): the places mail could go to, what can be sent there and how long it would take, and how urgent it is.</summary>
public sealed partial class Window_RadioMail
{
    const float TownHeight = 30f, KindHeight = 118f, TownsWidth = 270f;

    /// <param name="Bag">Nothing on the air takes it, and it could go by hand (Radio 0.197.0).</param>
    sealed record KindRow(SatelliteMailDef Def, string? Refusal, string Takes, bool Bag, string? BagRefusal);

    readonly List<KindRow> kinds = new();
    MapParent? place;
    /// <summary>How urgent what is sent next is: that of the letter being answered, or routine.</summary>
    MailGrade grade;
    int kindsTick = -99999;
    Vector2 townsScroll, kindsScroll;

    void WriteTo(MapParent to, MailGrade urgent)
    {
        (place, roadKey) = (to, null);
        grade = urgent;
        pane = Pane.Write;
        kindsTick = readTick = -99999;
        int row = places.IndexOf(to);
        if (row >= 0) townsScroll.y = Mathf.Max(0f, (row - 3) * TownHeight);
    }

    void ReadKinds(int now)
    {
        kindsTick = now;
        kinds.Clear();
        if (place != null)
            foreach (SatelliteMailDef def in SatelliteMail.KindsFor(place))
            {
                bool bag = Mailbags.Offers(def, home, place);
                kinds.Add(new KindRow(def, SatelliteMail.Refusal(def, home, place), SatelliteMail.Estimate(def, home, place) is { } ticks
                    ? "PhobosRadioMail_Takes".Translate(ticks.ToStringTicksToPeriod().Named("TIME")).Resolve() : "PhobosRadioMail_TakesNever".Translate().Resolve(), bag, bag ? Mailbags.Refusal(def, home, place) : null));
            }
    }

    void Write(Rect rect)
    {
        Widgets.BeginGroup(rect);
        try
        {
            float y = 0f;
            if (refusal != null)
                using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, PhobosWidgets.Caution))
                {
                    float high = Text.CalcHeight(refusal, rect.width - 12f);
                    Widgets.Label(new Rect(6f, 0f, rect.width - 12f, high), refusal);
                    y = high + 6f;
                }
            float away = RoadList(new Rect(0f, y, TownsWidth, rect.height - y));
            Towns(new Rect(0f, y + away, TownsWidth, rect.height - y - away));
            var desk = new Rect(TownsWidth + 10f, y, rect.width - TownsWidth - 10f, rect.height - y);
            if (roadKey != null && roadPage is { } page) RoadDesk(desk, page);
            else Kinds(desk);
        }
        finally
        {
            Widgets.EndGroup();
        }
    }

    /// <param name="from">Where in the list it begins: past the colony's own homes, where only a town will do.</param>
    void Towns(Rect rect, int from = 0)
    {
        Widgets.BeginGroup(rect);
        float y = PhobosRows.SectionBar(0f, rect.width, null, "PhobosRadioMail_SectionTowns".Translate(), (places.Count - from).ToString());
        var outer = new Rect(0f, y, rect.width, rect.height - y);
        if (places.Count <= from)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), "PhobosRadioMail_NoTowns".Translate());
            Widgets.EndGroup();
            return;
        }
        var view = new Rect(0f, 0f, rect.width - 16f, (places.Count - from) * TownHeight);
        Widgets.BeginScrollView(outer, ref townsScroll, view);
        int first = from + Mathf.Max(0, (int)(townsScroll.y / TownHeight)), last = Mathf.Min(places.Count - 1, from + (int)((townsScroll.y + outer.height) / TownHeight));
        for (int i = first; i <= last; i++)
        {
            MapParent each = places[i];
            bool ours = i < homes;
            var row = new Rect(0f, (i - from) * TownHeight, view.width, TownHeight - 2f);
            if (each == place && (roadKey == null || from > 0)) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            if ((ours ? each.ExpandingIcon : each.Faction?.def.FactionIcon) is { } icon)
            {
                GUI.color = ours ? each.ExpandingIconColor : each.Faction!.Color;
                GUI.DrawTexture(new Rect(4f, row.y + 4f, 20f, 20f), icon);
                GUI.color = Color.white;
            }
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(30f, row.y, row.width - 70f, row.height), each.Label.Truncate(row.width - 72f));
            int goodwill = ours ? 0 : each.Faction?.PlayerGoodwill ?? 0;
            if (ours)
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, PhobosWidgets.Good))
                    Widgets.Label(new Rect(row.xMax - 42f, row.y, 38f, row.height), "PhobosRadioHomes_Ours".Translate());
            else
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, each.Faction?.PlayerRelationKind.GetColor() ?? Color.white))
                    Widgets.Label(new Rect(row.xMax - 42f, row.y, 38f, row.height), goodwill.ToStringWithSign());
            if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, ours ? "PhobosRadioHomes_HomeTip".Translate(each.LabelCap.Named("HOME")) : "PhobosRadioMail_TownTip".Translate(each.LabelCap.Named("TOWN"), (each.Faction?.Name ?? "").Named("FACTION"), goodwill.ToStringWithSign().Named("GOODWILL")));
            if (!Widgets.ButtonInvisible(row)) continue;
            (place, roadKey) = (each, null);
            kindsTick = asksTick = readTick = -99999;
            break;
        }
        Widgets.EndScrollView();
        Widgets.EndGroup();
    }

    void Kinds(Rect rect)
    {
        Widgets.BeginGroup(rect);
        bool joint = JointResearch.Offered;
        float y = PhobosRows.SectionBar(0f, rect.width, SatelliteTextures.Mail, place == null ? "PhobosRadioMail_SectionSend".Translate().Resolve()
            : "PhobosRadioMail_SectionSendTo".Translate(place.LabelCap.Named("TOWN")).Resolve(), rightReserve: joint ? 160f : 0f);
        // Radio 0.160.0: research together with a town has a window of its own, opened at the town chosen here.
        if (joint)
        {
            var open = new Rect(rect.width - 154f, 1f, 150f, 23f);
            if (Widgets.ButtonText(open, "PhobosRadioJoint_Button".Translate())) Window_JointResearch.Open(home, place as Settlement);
            TooltipHandler.TipRegion(open, "PhobosRadioJoint_ButtonTip".Translate());
        }
        if (place != null) y = Grades(y);
        var outer = new Rect(0f, y, rect.width, rect.height - y);
        var view = new Rect(0f, 0f, rect.width - 16f, kinds.Count * KindHeight);
        Widgets.BeginScrollView(outer, ref kindsScroll, view);
        for (int i = 0; i < kinds.Count && place != null; i++)
        {
            KindRow kind = kinds[i];
            var row = new Rect(0f, i * KindHeight, view.width, KindHeight - 6f);
            Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.03f));
            GUI.DrawTexture(new Rect(8f, row.y + 8f, 34f, 34f), kind.Def.Icon, ScaleMode.ScaleToFit);
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(50f, row.y + 4f, 200f, 24f), "<b>" + kind.Def.LabelCap + "</b>");
            float x = 50f;
            void Pill(string text, Color colour) => x += PhobosRows.Pill(x, row.yMax - PhobosRows.PillHeight - 5f, text, colour) + 5f;
            Pill(kind.Def.oneWay ? RadioData.Size(kind.Def.RequestBits)
                : "PhobosRadioMail_PillSize".Translate(RadioData.Size(kind.Def.RequestBits).Named("THERE"), RadioData.Size(kind.Def.ReplyBits).Named("BACK")).Resolve(), SkyArc.DownColour);
            Pill(kind.Takes, Soft);
            if (kind.Def.goodwillGain > 0) Pill("PhobosRadioMail_PillGoodwill".Translate(kind.Def.goodwillGain.ToStringWithSign().Named("GOODWILL")).Resolve(), PhobosWidgets.Good);
            if (kind.Def.goodwillCost > 0) Pill("PhobosRadioMail_PillGoodwill".Translate((-kind.Def.goodwillCost).ToStringWithSign().Named("GOODWILL")).Resolve(), PhobosWidgets.Caution);
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(50f, row.y + 27f, row.width - 160f, 62f), kind.Def.description);
            var button = new Rect(row.xMax - 96f, row.y + 8f, 88f, 30f);
            if (Widgets.ButtonText(button, "PhobosRadioMail_Send".Translate(), active: kind.Refusal == null) && kind.Refusal == null)
            {
                Send(kind.Def, place);
                break;
            }
            TooltipHandler.TipRegion(kind.Refusal == null ? row : button, kind.Refusal ?? kind.Def.description);
            if (!kind.Bag || !BagButton(new Rect(row.xMax - 96f, row.y + 43f, 88f, 30f), place, kind.BagRefusal)) continue;
            Pack(kind.Def, place);
            break;
        }
        Widgets.EndScrollView();
        Widgets.EndGroup();
    }

    /// <summary>How urgent it is, as four toggles with a word each. Returns the y below them.</summary>
    float Grades(float y)
    {
        float x;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            string label = "PhobosRadioPost_HowUrgent".Translate().Resolve();
            x = Text.CalcSize(label).x + 14f;
            Widgets.Label(new Rect(4f, y, x, 24f), label);
        }
        foreach (MailGrade each in GradeSteps)
        {
            var box = new Rect(x, y, 92f, 24f);
            if (PhobosRows.Toggle(box, GradeText(each), grade == each, "PhobosRadioPost_HowUrgentTip".Translate().Resolve())) grade = each;
            Widgets.DrawBoxSolid(new Rect(box.x, box.yMax - 3f, box.width, 3f), GradeColour(each));
            x += 96f;
        }
        // Radio 0.197.0 (ML28): whether anybody on the way could read it.
        if (place != null)
        {
            bool closed = CodeBooks.Between(home.Parent, place);
            var pill = new Rect(x + 8f, y, 0f, 24f);
            pill.width = PhobosRows.Pill(pill.x, y + (24f - PhobosRows.PillHeight) / 2f, (closed ? "PhobosRadioSeal_PillSealed" : "PhobosRadioSeal_PillPlain").Translate().Resolve(), closed ? PhobosWidgets.Good : Soft);
            TooltipHandler.TipRegion(pill, (closed ? "PhobosRadioSeal_PillSealedTip" : "PhobosRadioSeal_PillPlainTip").Translate(place.LabelCap.Named("PLACE")).Resolve());
        }
        return y + 32f;
    }

    /// <summary>The button that sends something by hand instead (ML13), with why not.</summary>
    static bool BagButton(Rect rect, MapParent far, string? why)
    {
        TooltipHandler.TipRegion(rect, why ?? (SatelliteMail.OwnHome(far) ? "PhobosRadioBag_ButtonHomeTip" : "PhobosRadioBag_ButtonTip").Translate(far.LabelCap.Named("PLACE")).Resolve());
        return Widgets.ButtonText(rect, "PhobosRadioBag_Button".Translate(), active: why == null) && why == null;
    }

    void Pack(SatelliteMailDef def, MapParent far) => Choose(def, thing => Mailbags.PackFor(def, home, far, thing));

    static readonly MailGrade[] GradeSteps = { MailGrade.Routine, MailGrade.Priority, MailGrade.Immediate, MailGrade.Flash };

    /// <summary>Sends it; where its kind sends a thing, the things there are come up to choose from first.</summary>
    void Send(SatelliteMailDef def, MapParent far) => Choose(def, thing => SatelliteMail.Send(def, home, far, thing, grade));

    void Choose(SatelliteMailDef def, System.Action<Thing?> then)
    {
        if (def.Worker.Choices(home) is not { } choices)
        {
            then(null);
            ReadAll();
            return;
        }
        if (choices.Count == 0) return;
        Find.WindowStack.Add(new FloatMenu(choices.Select(choice => new FloatMenuOption(choice.Label, () =>
        {
            then(choice.Thing);
            ReadAll();
        }, choice.Thing, Color.white)).ToList()));
    }
}
