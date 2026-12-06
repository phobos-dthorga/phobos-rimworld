using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Ties (Radio 0.274.0; docs/development/radio-mail-answers.md, MA58, MA59 and MA68): who is tied to whom by the mail. The map above draws a line for every tie, not every letter: its
/// colour is its kind and its width how close the two are, and it brightens while a letter is on its way along it. A click on a place fans its ties out and dims the rest; a click
/// on a row lights its line. Below, every tie is listed, those that cannot be drawn yet faint with why.
/// <para>Cost: the list is read only while this tab is open, with the window's own reading (<see cref="MailTieList"/>); the map draws one bowed line a tie.</para>
/// </summary>
public sealed partial class Window_RadioMail
{
    const float TieRowHigh = 40f;

    static readonly Dictionary<TieKind, Color> TieColours = new()
    {
        [TieKind.Friend] = new Color(0.55f, 0.80f, 1f),
        [TieKind.Sweetheart] = new Color(1f, 0.52f, 0.72f),
        [TieKind.Frenemy] = new Color(0.95f, 0.55f, 0.30f),
        [TieKind.Counsellor] = new Color(0.60f, 0.90f, 0.50f),
        [TieKind.Research] = new Color(0.75f, 0.62f, 1f),
        [TieKind.Town] = new Color(0.95f, 0.85f, 0.45f),
        [TieKind.Homes] = new Color(1f, 0.90f, 0.62f),
    };

    List<TieLine> ties = new();
    TieLine? tieShown;
    /// <summary>The place clicked on the map, whose ties stand out.</summary>
    WorldObject? tieFocus;
    Vector2 tieScroll;

    static string TieKindLabel(TieKind kind) => ("PhobosRadioTies_Kind" + kind).Translate().Resolve();

    void ReadTies()
    {
        ties = MailTieList.Read();
        if (tieShown != null) tieShown = ties.FirstOrDefault(line => line.Kind == tieShown.Kind && line.Who == tieShown.Who);
        if (ties.Count > 0 && Seen.Wants("radio.mail-ties", null, "some"))
            Seen.Note("radio.mail-ties", null, ties.Count + " ties, " + ties.Count(static line => !line.OnMap) + " not on the map", "some");
    }

    /// <summary>The ties, as the map's lines: a click on a place, or a row, lights its own and dims the rest.</summary>
    void ReadTieMap(System.Action<WorldObject, bool> town)
    {
        mapWays.Clear();
        shownWay = null;
        foreach (TieLine line in ties)
        {
            if (!line.OnMap) continue;
            // Radio 0.278.0 (MA62): back in a past season, a tie as it stood then.
            TieReplay? then = ThenOf(line);
            if (then is { Shown: false }) continue;
            town(line.Near!, false);
            town(line.Far!, false);
            bool lit = tieShown == line || tieFocus != null && (line.Near == tieFocus || line.Far == tieFocus);
            bool dim = !lit && (tieShown != null || tieFocus != null);
            Color kind = TieColours[line.Kind];
            bool faint = then?.Faded ?? line.Faint, busy = then == null && line.Busy;
            float alpha = dim ? 0.25f : faint ? 0.45f : busy || lit ? 1f : 0.75f;
            var leg = new MailMapLeg(line.Near!.Tile, line.Far!.Tile, new Color(kind.r, kind.g, kind.b, alpha), false, Width: 1.2f + 3.2f * line.Closeness * (then?.Share ?? 1f));
            var way = new MailMapWay(new List<MailMapLeg> { leg }, null, null, TieTip(line));
            mapWays.Add(way);
            if (tieShown == line) shownWay = way;
        }
    }

    static string TieTip(TieLine line) => "PhobosRadioTies_Tip".Translate(TieKindLabel(line.Kind).Named("KIND"), line.Who.Named("WHO"),
        (line.StageLabel.Length > 0 ? line.StageLabel : "PhobosRadioTies_NoStage".Translate().Resolve()).Named("STAGE")).Resolve() + (line.Why is { } why ? "\n\n" + why : "")
        + (line.Busy ? "\n\n" + "PhobosRadioTies_Busy".Translate().Resolve() : "");

    /// <summary>What the colours mean, under the map, in place of the ways the mail travels.</summary>
    void TieLegend(Rect foot)
    {
        float x = foot.x + 8f;
        foreach (TieKind kind in System.Enum.GetValues(typeof(TieKind)))
        {
            bool used = ties.Any(line => line.Kind == kind);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, used ? Color.white : new Color(1f, 1f, 1f, 0.45f)))
            {
                string word = TieKindLabel(kind);
                float wide = Text.CalcSize(word).x;
                Color colour = TieColours[kind];
                Widgets.DrawBoxSolid(new Rect(x, foot.y + 11f, 16f, 3f), used ? colour : new Color(colour.r, colour.g, colour.b, 0.5f));
                Widgets.Label(new Rect(x + 20f, foot.y + 2f, wide + 6f, 20f), word);
                x += wide + 32f;
            }
        }
    }

    /// <summary>A place clicked on the map while the ties are shown: its ties stand out; clicked again, all are shown alike.</summary>
    void TieClicked(MailMapPlace clicked)
    {
        tieFocus = clicked.Place == tieFocus ? null : clicked.Place;
        tieShown = null;
        readTick = -99999;
    }

    void Ties(Rect rect)
    {
        if (ties.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Soft)) Widgets.Label(rect.ContractedBy(40f), "PhobosRadioTies_None".Translate());
            return;
        }
        var head = new Rect(rect.x, rect.y, rect.width, 22f);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft))
        {
            string said = tieFocus is { } focus ? "PhobosRadioTies_Focused".Translate(focus.LabelCap.Named("PLACE")).Resolve() : "PhobosRadioTies_Head".Translate().Resolve();
            float room = head.width - (Window_TownSheet.Has(tieFocus) ? 470f : 350f);
            Widgets.Label(new Rect(head.x, head.y, room, head.height), said.Truncate(room));
        }
        // Radio 0.280.0 (MA64): a town chosen on the map opens its sheet.
        if (Window_TownSheet.Has(tieFocus) && Widgets.ButtonText(new Rect(head.xMax - 460f, head.y, 110f, head.height), "PhobosRadioSheet_Open".Translate()))
            Window_TownSheet.Open((Settlement)tieFocus!);
        if (tieFocus != null || tieShown != null)
            if (Widgets.ButtonText(new Rect(head.xMax - 110f, head.y, 110f, head.height), "PhobosRadioTies_ShowAll".Translate()))
            {
                (tieFocus, tieShown) = (null, null);
                readTick = -99999;
            }
        // Radio 0.275.0 (MA58, MA60): the list or the ring; the map above shows the same ties either way.
        if (KitRows.Toggle(new Rect(head.xMax - 340f, head.y, 105f, head.height), "PhobosRadioTies_AsList".Translate().Resolve(), !tieRing)) tieRing = false;
        if (KitRows.Toggle(new Rect(head.xMax - 230f, head.y, 105f, head.height), "PhobosRadioTies_AsRing".Translate().Resolve(), tieRing, "PhobosRadioTies_AsRingTip".Translate().Resolve())) tieRing = true;
        // Radio 0.278.0 (MA62): the seasons, under the head, for the map and either view.
        Seasons(new Rect(rect.x, head.yMax + 4f, rect.width, SeasonsHigh));
        var list = new Rect(rect.x, head.yMax + SeasonsHigh + 8f, rect.width, rect.height - head.height - SeasonsHigh - 8f);
        if (tieRing)
        {
            Ring(list);
            return;
        }
        // Radio 0.277.0 (MA61): the story of the tie clicked, under the list.
        if (tieShown != null && list.height > StoryHigh + 2f * TieRowHigh)
        {
            Story(new Rect(list.x, list.yMax - StoryHigh, list.width, StoryHigh), tieShown);
            list.height -= StoryHigh + 4f;
        }
        var view = new Rect(0f, 0f, list.width - 16f, ties.Count * (TieRowHigh + 3f));
        Widgets.BeginScrollView(list, ref tieScroll, view);
        try
        {
            float y = 0f;
            foreach (TieLine line in ties)
            {
                var box = new Rect(0f, y, view.width, TieRowHigh);
                y += TieRowHigh + 3f;
                if (!KitRows.InView(box.y, box.height, tieScroll, list.height)) continue;
                TieRow(box, line);
            }
        }
        finally
        {
            Widgets.EndScrollView();
        }
    }

    void TieRow(Rect box, TieLine line)
    {
        bool chosen = tieShown == line, about = tieFocus != null && (line.Near == tieFocus || line.Far == tieFocus);
        Widgets.DrawBoxSolid(box, new Color(1f, 1f, 1f, chosen ? 0.09f : about ? 0.06f : 0.035f));
        Color colour = TieColours[line.Kind];
        float ink = line.Faint ? 0.5f : 1f;
        KitRows.Edge(box, new Color(colour.r, colour.g, colour.b, ink));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, new Color(colour.r, colour.g, colour.b, ink)))
            Widgets.Label(new Rect(box.x + 10f, box.y + 3f, 110f, 18f), TieKindLabel(line.Kind));
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, ink)))
            Widgets.Label(new Rect(box.x + 124f, box.y + 2f, box.width * 0.45f, 22f), line.Who.Truncate(box.width * 0.45f));
        float meterX = box.x + 124f + box.width * 0.45f + 8f;
        if (line.Stages > 0)
            KitRows.SegmentMeter(new Rect(meterX, box.y + 8f, 90f, 8f), line.Stage, line.Stages, line.Stages + 1, new Color(colour.r, colour.g, colour.b, ink), colour, new Color(1f, 1f, 1f, 0.12f));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.75f * ink)))
            Widgets.Label(new Rect(meterX + 98f, box.y + 3f, box.xMax - meterX - 104f, 18f), line.StageLabel.Length > 0 ? line.StageLabel.CapitalizeFirst() : "PhobosRadioTies_NoStage".Translate().Resolve());
        // MA68: why it is faint or off the map, in place of leaving it out.
        string under = line.Why ?? (line.Busy ? "PhobosRadioTies_Busy".Translate().Resolve() : "");
        if (under.Length > 0)
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, line.Why != null ? PhobosWidgets.Caution : Soft))
                Widgets.Label(new Rect(box.x + 124f, box.y + 21f, box.width - 132f, 18f), under.Truncate(box.width - 132f));
        TooltipHandler.TipRegion(box, TieTip(line));
        if (Widgets.ButtonInvisible(box))
        {
            tieShown = chosen ? null : line;
            tieFocus = null;
            readTick = -99999;
            if (tieShown != null && Seen.Wants("radio.mail-ties", null, "row")) Seen.Note("radio.mail-ties", null, line.Kind + ": " + line.Who, "row");
        }
    }
}
