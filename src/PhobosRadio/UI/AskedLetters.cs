using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>Something drawn on a letter's paper under its words (Radio 0.191.0), by its kind's worker: a list of prices, a week of HF, a sketch of where.</summary>
public interface IMailDrawing
{
    /// <summary>How high it is at this width; nought for a letter with nothing to draw.</summary>
    float High(PhobosMessage message, float width);

    void Draw(Rect rect, PhobosMessage message, Color ink, Color paper);

    /// <summary>The window is shut: what was made to draw it is let go.</summary>
    void Free();
}

/// <summary>An answer to something the colony asked for: the same can be asked for again from the letter itself.</summary>
public abstract class RadioMailAsked : PhobosMailWorker
{
    protected abstract SatelliteMailDef Asks { get; }

    public override IEnumerable<MailAction> Actions(PhobosMessage message)
    {
        if (message.home is { HasMap: true } home && SatelliteMail.OwnHome(home) && message.place is Settlement { Destroyed: false } town)
            yield return new MailAction("PhobosRadioAsk_AgainLabel".Translate().Resolve(), () => SatelliteMail.Send(Asks, home.Map, town, grade: message.grade), SatelliteMail.Refusal(Asks, home.Map, town),
                "PhobosRadioAsk_AgainTip".Translate(Asks.label.Named("KIND"), town.LabelCap.Named("TOWN")).Resolve());
        foreach (MailAction action in base.Actions(message)) yield return action;
    }

    protected static Color Faded(Color colour, float share) => new(colour.r, colour.g, colour.b, share);
}

public class RadioMailNews : RadioMailAsked
{
    protected override SatelliteMailDef Asks => AskedMailDefOf.PhobosRadio_AskNews;
}

/// <summary>A town's prices: the first few of what it sells and what it pays, in two columns on its paper.</summary>
public class RadioMailPrices : RadioMailAsked, IMailDrawing
{
    const float RowHigh = 24f, HeadHigh = 28f;

    string read = "";
    List<PriceLine> sells = new(), pays = new();

    protected override SatelliteMailDef Asks => AskedMailDefOf.PhobosRadio_AskPrices;

    public override IEnumerable<MailAction> Actions(PhobosMessage message)
    {
        if (message.home is { HasMap: true } home)
            yield return new MailAction("PhobosRadioAsk_CompareLabel".Translate().Resolve(), () => Window_PriceList.Open(home.Map), null, "PhobosRadioAsk_CompareTip".Translate().Resolve());
        foreach (MailAction action in base.Actions(message)) yield return action;
    }

    void Read(PhobosMessage message)
    {
        if (ReferenceEquals(read, message.data)) return;
        read = message.data;
        (sells, pays) = TownPrices.Of(message);
    }

    public float High(PhobosMessage message, float width)
    {
        Read(message);
        return HeadHigh + Mathf.Max(1, sells.Count, pays.Count) * RowHigh + 4f;
    }

    public void Draw(Rect rect, PhobosMessage message, Color ink, Color paper)
    {
        Read(message);
        float half = (rect.width - 24f) / 2f;
        Column(new Rect(rect.x, rect.y, half, rect.height), "PhobosRadioAsk_TheySell".Translate().Resolve(), sells, ink, buying: true);
        Column(new Rect(rect.x + half + 24f, rect.y, half, rect.height), "PhobosRadioAsk_TheyPay".Translate().Resolve(), pays, ink, buying: false);
    }

    static void Column(Rect rect, string head, List<PriceLine> lines, Color ink, bool buying)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, ink)) Widgets.Label(new Rect(rect.x, rect.y, rect.width, HeadHigh - 4f), "<b>" + head + "</b>");
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + HeadHigh - 3f, rect.width, 1f), Faded(ink, 0.5f));
        if (lines.Count == 0)
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Faded(ink, 0.75f))) Widgets.Label(new Rect(rect.x, rect.y + HeadHigh, rect.width, RowHigh), "PhobosRadioAsk_NoLines".Translate());
        for (int i = 0; i < lines.Count; i++)
        {
            PriceLine line = lines[i];
            var row = new Rect(rect.x, rect.y + HeadHigh + i * RowHigh, rect.width, RowHigh);
            if (i > 0) Widgets.DrawBoxSolid(new Rect(row.x, row.y, row.width, 1f), Faded(ink, 0.12f));
            Widgets.DefIcon(new Rect(row.x, row.y + 2f, 20f, 20f), line.thing!);
            string price = (line.from ? "PhobosRadioAsk_PriceFrom" : "PhobosRadioAsk_Price").Translate(TownPrices.Text(line.price).Named("PRICE")).Resolve();
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleRight, ink)) Widgets.Label(new Rect(row.xMax - 90f, row.y, 90f, row.height), price);
            string name = line.thing!.LabelCap.Resolve() + (line.count > 0 ? " x" + line.count.ToString("N0") : "");
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, ink)) Widgets.Label(new Rect(row.x + 26f, row.y, row.width - 118f, row.height), name.Truncate(row.width - 120f));
            if (Mouse.IsOver(row))
                TooltipHandler.TipRegion(row, (buying ? "PhobosRadioAsk_SellTip" : "PhobosRadioAsk_PayTip").Translate(line.thing.LabelCap.Named("THING"), price.Named("PRICE"), line.count.ToString("N0").Named("COUNT")));
        }
    }

    public void Free()
    {
        read = "";
        sells = new List<PriceLine>();
        pays = new List<PriceLine>();
    }
}

/// <summary>A week of HF: for each place a row for each day and a box for each two hours, full where speech gets through and half where only Morse does, with the band in it.</summary>
public class RadioMailOpenings : RadioMailAsked, IMailDrawing
{
    const float CellHigh = 18f, HeadHigh = 40f, HoursHigh = 16f, DayWide = 58f, Between = 18f, LegendHigh = 24f;
    const float BlockHigh = HeadHigh + HoursHigh + AskedRule.Days * CellHigh + 12f;

    string read = "";
    HfWeek? week;
    int worked = -1;

    protected override SatelliteMailDef Asks => AskedMailDefOf.PhobosRadio_AskOpenings;

    void Read(PhobosMessage message)
    {
        if (ReferenceEquals(read, message.data)) return;
        read = message.data;
        week = HfWeek.Of(message);
    }

    static int Across(float width) => width >= 620f ? 2 : 1;

    public float High(PhobosMessage message, float width)
    {
        Read(message);
        return week == null ? 0f : LegendHigh + Mathf.CeilToInt(week.Places.Count / (float)Across(width)) * BlockHigh;
    }

    public void Draw(Rect rect, PhobosMessage message, Color ink, Color paper)
    {
        Read(message);
        if (week == null) return;
        if (Event.current.type == EventType.Repaint && !week.Work() && worked != message.id)
        {
            worked = message.id;
            if (Seen.Wants("radio.mail-openings"))
                Seen.Note("radio.mail-openings", null, string.Join(", ", week.Places.Select(static place => place.Name)), null,
                    new[] { new KeyValuePair<string, double>("open", week.Places.Sum(static place => place.Looks.Count(static look => look != HfCarry.None))), new KeyValuePair<string, double>("places", week.Places.Count) });
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Faded(ink, 0.85f))) Widgets.Label(new Rect(rect.x, rect.y, rect.width, LegendHigh), "PhobosRadioAsk_OpeningsLegend".Translate().Resolve().Truncate(rect.width));
        int across = Across(rect.width);
        float wide = (rect.width - (across - 1) * Between) / across;
        for (int i = 0; i < week.Places.Count; i++)
            Place(new Rect(rect.x + i % across * (wide + Between), rect.y + LegendHigh + i / across * BlockHigh, wide, BlockHigh), week.Places[i], message.home?.Tile ?? PlanetTile.Invalid, ink, paper);
    }

    void Place(Rect rect, HfWeekPlace place, PlanetTile home, Color ink, Color paper)
    {
        long start = week!.Start, now = Find.TickManager.TicksAbs;
        int current = (int)Math.Clamp((now - start) / (GenDate.TicksPerDay / AskedRule.Slots), -1, AskedRule.Looks);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, ink))
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, 22f), "<b>" + "PhobosRadioAsk_OpeningsPlace".Translate(place.Name.Named("PLACE"), place.Km.ToString("N0").Named("KM")).Resolve().Truncate(rect.width - 16f) + "</b>");
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Faded(ink, 0.85f))) Widgets.Label(new Rect(rect.x, rect.y + 20f, rect.width, 18f), Best(place, start, home, Math.Max(0, current)).Truncate(rect.width));
        float cell = Mathf.Floor((rect.width - DayWide) / AskedRule.Slots), top = rect.y + HeadHigh + HoursHigh;
        // The hour stands at the line it is, every four hours.
        using (new TextBlock(GameFont.Tiny, TextAnchor.LowerLeft, Faded(ink, 0.7f)))
            for (int slot = 0; slot < AskedRule.Slots; slot += 2) Widgets.Label(new Rect(rect.x + DayWide + slot * cell, top - HoursHigh - 2f, cell * 2f, HoursHigh + 2f), (slot * 24 / AskedRule.Slots).ToString("00"));
        for (int day = 0; day < AskedRule.Days; day++)
        {
            float y = top + day * CellHigh;
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Faded(ink, 0.85f))) Widgets.Label(new Rect(rect.x, y, DayWide, CellHigh), MailPaper.DayAt(start + day * GenDate.TicksPerDay + GenDate.TicksPerDay / 2, home));
            for (int slot = 0; slot < AskedRule.Slots; slot++)
            {
                int look = day * AskedRule.Slots + slot;
                var box = new Rect(rect.x + DayWide + slot * cell, y, cell - 1f, CellHigh - 1f);
                Widgets.DrawBoxSolid(box, Faded(ink, 0.07f));
                if (day >= place.Days) continue;
                float strong = look < current ? 0.30f : 0.82f;
                HfCarry carry = place.Looks[look];
                if (carry == HfCarry.Speech) Widgets.DrawBoxSolid(box, Faded(ink, strong));
                else if (carry == HfCarry.Morse) Widgets.DrawBoxSolid(new Rect(box.x, box.yMax - 5f, box.width, 5f), Faded(ink, strong));
                if (look == current)
                {
                    // Radio 0.316.0: red as far as the paper lets it show (it was lost on hide).
                    GUI.color = PaperStock.ToColour(ContrastRule.Readable(new Rgb(0.72f, 0.12f, 0.10f), PaperStock.ToRgb(paper), ContrastRule.Marks));
                    Widgets.DrawBox(box, 2);
                    GUI.color = Color.white;
                }
                if (place.Bands[look] is not { } band) continue;
                // The band's number alone: there is no room for the unit, and the words above have it.
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, carry == HfCarry.Speech && look >= current ? paper : ink))
                    Widgets.Label(new Rect(box.x - 4f, box.y - (carry == HfCarry.Morse ? 3f : 0f), box.width + 8f, box.height), Short(band));
                if (Mouse.IsOver(box))
                    TooltipHandler.TipRegion(box, (carry == HfCarry.Speech ? "PhobosRadioAsk_OpeningsSpeechTip" : "PhobosRadioAsk_OpeningsMorseTip").Translate(place.Name.Named("PLACE"), band.ShortLabel.Named("BAND"), Hours(slot, 1).Named("HOURS")));
            }
        }
    }

    static string Short(BandDef band) => band.ShortLabel.Split(' ')[0];

    static string Hours(int slot, int looks) => (slot * 24 / AskedRule.Slots).ToString("00") + ":00 - " + ((slot + looks) * 24 / AskedRule.Slots % 24).ToString("00") + ":00";

    static string Best(HfWeekPlace place, long start, PlanetTile home, int from)
    {
        if (place.Days < AskedRule.Days) return "PhobosRadioAsk_OpeningsWorking".Translate().Resolve();
        HfCarry what = HfCarry.Speech;
        (int first, int count) = AskedRule.LongestOpen(place.Looks, from, what);
        if (count == 0) (first, count) = AskedRule.LongestOpen(place.Looks, from, what = HfCarry.Morse);
        if (count == 0) return "PhobosRadioAsk_OpeningsNever".Translate().Resolve();
        string bands = Enumerable.Range(first, count).Select(look => place.Bands[look]).OfType<BandDef>().Distinct().Select(static band => band.ShortLabel).ToCommaList(useAnd: true);
        long at = AskedRule.TickOf(start, first);
        return (what == HfCarry.Speech ? "PhobosRadioAsk_OpeningsBest" : "PhobosRadioAsk_OpeningsBestMorse").Translate(MailPaper.DayAt(at, home).Named("DAY"), Hours(first % AskedRule.Slots, count).Named("HOURS"), bands.Named("BANDS")).Resolve();
    }

    public void Free()
    {
        read = "";
        week = null;
        worked = -1;
    }
}

/// <summary>A lead: the quest is a press away, and where it is stands on a sketch.</summary>
public class RadioMailLead : RadioMailAsked, IMailDrawing
{
    SketchMap? map;

    protected override SatelliteMailDef Asks => AskedMailDefOf.PhobosRadio_AskLead;

    public override IEnumerable<MailAction> Actions(PhobosMessage message)
    {
        Quest? quest = TownLeads.Of(message);
        yield return new MailAction("PhobosRadioAsk_OpenQuestLabel".Translate().Resolve(), () => TownLeads.Open(quest!), quest == null ? "PhobosRadioAsk_QuestGone".Translate().Resolve() : null, "PhobosRadioAsk_OpenQuestTip".Translate().Resolve());
        if (quest != null && TownLeads.SiteOf(quest) is { } site)
            yield return new MailAction("PhobosRadioAsk_ShowSiteLabel".Translate().Resolve(), () => CameraJumper.TryJumpAndSelect(site), null, "PhobosRadioAsk_ShowSiteTip".Translate(site.LabelCap.Named("PLACE")).Resolve());
        foreach (MailAction action in base.Actions(message)) yield return action;
    }

    /// <summary>The sketch, while the place it shows is there: made anew for another letter, or when it is there no more.</summary>
    SketchMap? MapOf(PhobosMessage message)
    {
        Quest? quest = TownLeads.Of(message);
        if (map != null && quest != null && map.Quest == quest.id) return map;
        Free();
        if (quest == null || message.home is not { Destroyed: false } home || TownLeads.SiteOf(quest) is not { } site) return null;
        return map = new SketchMap(quest.id, home, message.homeName, message.place, site);
    }

    public float High(PhobosMessage message, float width) => MapOf(message) == null ? 0f : Mathf.Min(width, SketchMap.Wide) * SketchMap.High / SketchMap.Wide + 8f;

    public void Draw(Rect rect, PhobosMessage message, Color ink, Color paper)
    {
        if (MapOf(message) is { } sketch) sketch.Draw(new Rect(rect.x, rect.y, Mathf.Min(rect.width, SketchMap.Wide), rect.height - 8f), ink);
    }

    public void Free()
    {
        map?.Free();
        map = null;
    }
}

/// <summary>What is asked for, where a letter asks for it again.</summary>
[DefOf]
public static class AskedMailDefOf
{
    public static SatelliteMailDef PhobosRadio_AskPrices = null!;
    public static SatelliteMailDef PhobosRadio_AskNews = null!;
    public static SatelliteMailDef PhobosRadio_AskOpenings = null!;
    public static SatelliteMailDef PhobosRadio_AskLead = null!;

    static AskedMailDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(AskedMailDefOf));
}
