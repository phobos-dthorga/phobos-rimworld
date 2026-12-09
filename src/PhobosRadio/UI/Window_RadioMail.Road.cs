using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Those of the colony who are away (Radio 0.189.0; docs/development/radio-mail.md, slice 3): under <b>Write</b>, who is on the road, where home last heard them and what can be written to
/// them; on the map, a mark for each, with the trail of the one that is looked at; and under <b>Who writes</b>, how often each of the colony's own reports, and to which home.
/// Presentation only: <see cref="LastHeard"/>, <see cref="RoadPost"/> and <see cref="HomeReports"/> keep and decide it.
/// </summary>
public sealed partial class Window_RadioMail
{
    const int RoadRowsShown = 5;

    static readonly Color OnTheRoad = new(0.55f, 0.78f, 1f);

    sealed record RoadRow(string Key, string Name, string Heard, bool Missed);
    sealed record RoadPage(string Key, string Name, string Heard, string Going, string? Waits, string? WaitsWords, string? Refusal, bool Missed, WorldObject? About, PlanetTile Last, string Signal);

    readonly List<RoadRow> road = new();
    /// <summary>Whom of them the Write pane is open at; null while it is at a place.</summary>
    string? roadKey;
    RoadPage? roadPage;
    int roadVersion = -1;
    Vector2 roadScroll;

    /// <summary>Opens the mail at writing to one of them, at the home that hears them.</summary>
    public static void OpenRoad(string key)
    {
        if (LastHeard.WithKey(key) is not { } track) return;
        Map? at = track.home is { HasMap: true } heard && WorldPlaces.PlayersPlace(heard.Map) ? heard.Map : Find.CurrentMap is { } here && WorldPlaces.PlayersPlace(here) ? here : Find.AnyPlayerHomeMap;
        if (at == null) return;
        Window_RadioMail window = Shown(at);
        window.SetHome(at);
        window.WriteTo(key);
    }

    void WriteTo(string key)
    {
        roadKey = key;
        pane = Pane.Write;
        readTick = -99999;
    }

    // ---- Reading ----

    void ReadRoad()
    {
        roadVersion = LastHeard.Version;
        road.Clear();
        foreach (HeardTrack track in LastHeard.Tracks.OrderByDescending(static track => track.Missed).ThenBy(static track => track.name))
            road.Add(new RoadRow(track.key, track.name, LastHeard.Line(track) ?? "PhobosRadioAway_NeverHeard".Translate().Resolve(), track.Missed));
        roadPage = null;
        if (roadKey == null) return;
        if (LastHeard.WithKey(roadKey) is not { } shown)
        {
            roadKey = null;
            return;
        }
        RoadLetter? letter = RoadPost.WaitingFor(shown).FirstOrDefault();
        string going = shown.heardAt > 0 && shown.going.Valid && shown.expectedAt > 0
            ? "PhobosRadioAway_PageGoing".Translate(WorldDistance.Where(shown.going).Named("PLACE"), LastHeard.DayAndHour(shown.expectedAt, home.Tile).Named("TIME")).Resolve() : "";
        roadPage = new RoadPage(shown.key, shown.name, LastHeard.Line(shown) ?? "PhobosRadioAway_NeverHeard".Translate().Resolve(), going,
            letter == null ? null : "PhobosRadioAway_PageWaits".Translate(letter.signed.Named("WRITER"), RoadPost.Way(letter).Named("WAY")).Resolve(), letter?.words,
            RoadPost.Refusal(shown, home), shown.Missed, shown.about is { Destroyed: false } about ? about : null, shown.Last?.tile ?? PlanetTile.Invalid, SignalBook.Road(shown));
    }

    /// <summary>The marks of those who are away, and the trail of the one that is looked at.</summary>
    void ReadRoadMap()
    {
        trail.Clear();
        string? looked = pane == Pane.Write ? roadKey : pane == Pane.Inbox && selected?.kind is { } kind && (kind == RoadDefOf.PhobosRadio_Overdue || kind == RoadDefOf.PhobosRadio_RoadReport) ? selected.sender : null;
        foreach (HeardTrack track in LastHeard.Tracks)
        {
            if (track.Last is not { } last) continue;
            mapPlaces.Add(new MailMapPlace(null, track.name, track.Missed ? PhobosWidgets.Caution : OnTheRoad, false, 0, "PhobosRadioAway_MapTip".Translate(track.name.Named("NAME"), (LastHeard.Line(track) ?? "").Named("HEARD")).Resolve())
                { Tile = last.tile, Road = track.key });
            if (track.key == looked) trail.AddRange(track.places.Select(static heard => heard.tile));
        }
    }

    // ---- Write ----

    /// <summary>The list of those who are away, at the top of the left column. Returns how much of the column it took.</summary>
    float RoadList(Rect rect)
    {
        if (road.Count == 0) return 0f;
        float listHigh = Mathf.Min(road.Count, RoadRowsShown) * TownHeight, high = KitRows.SectionHeight + 4f + listHigh + 8f;
        Widgets.BeginGroup(new Rect(rect.x, rect.y, rect.width, high));
        float y = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioAway_SectionRoad".Translate(), road.Count.ToString());
        var view = new Rect(0f, 0f, rect.width - 16f, road.Count * TownHeight);
        Widgets.BeginScrollView(new Rect(0f, y, rect.width, listHigh), ref roadScroll, view);
        for (int i = 0; i < road.Count; i++)
        {
            RoadRow each = road[i];
            var row = new Rect(0f, i * TownHeight, view.width, TownHeight - 2f);
            if (each.Key == roadKey) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            MailPaper.Diamond(new Vector2(14f, row.center.y), 9f, each.Missed ? PhobosWidgets.Caution : OnTheRoad);
            GUI.color = Color.white;
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(30f, row.y, row.width - 34f, row.height), each.Name.Truncate(row.width - 36f));
            TooltipHandler.TipRegion(row, each.Heard);
            if (!Widgets.ButtonInvisible(row)) continue;
            roadKey = each.Key;
            readTick = -99999;
        }
        Widgets.EndScrollView();
        Widgets.EndGroup();
        return high;
    }

    /// <summary>One of those who are away: when home last heard them, what is on its way to them, and the button that has somebody write.</summary>
    void RoadDesk(Rect rect, RoadPage page)
    {
        Widgets.BeginGroup(rect);
        float y = KitRows.SectionBar(0f, rect.width, SatelliteTextures.Mail, "PhobosRadioMail_SectionSendTo".Translate(page.Name.Named("TOWN")).Resolve()) + 6f;
        void Line(string text, Color colour)
        {
            if (text.Length == 0) return;
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, colour))
            {
                float high = Text.CalcHeight(text, rect.width - 12f);
                Widgets.Label(new Rect(6f, y, rect.width - 12f, high), text);
                y += high + 6f;
            }
        }
        Line(page.Heard, page.Missed ? PhobosWidgets.Caution : Color.white);
        Line(page.Going, Soft);
        // Radio 0.215.0 (docs/development/history-views.md, HV4): how well its radio got home, over its whole way.
        if (SignalPicture.Draw(new Rect(6f, y, Mathf.Min(rect.width - 12f, 460f), SignalPicture.Height), page.Signal)) y += SignalPicture.Height + 8f;
        Line("PhobosRadioAway_PageAbout".Translate().Resolve(), Soft);
        if (page.Refusal != null && page.Waits == null) Line(page.Refusal, PhobosWidgets.Caution);
        float x = 6f;
        bool Press(string label, string tip, bool able)
        {
            float wide = Mathf.Max(120f, Text.CalcSize(label).x + 26f);
            var box = new Rect(x, y, wide, 30f);
            x += wide + 8f;
            TooltipHandler.TipRegion(box, tip);
            return Widgets.ButtonText(box, label, active: able) && able;
        }
        if (Press("PhobosRadioAway_WriteLabel".Translate().Resolve(), page.Refusal ?? "PhobosRadioAway_WriteTip".Translate(page.Name.Named("NAME")).Resolve(), page.Refusal == null) && LastHeard.WithKey(page.Key) is { } track)
        {
            RoadPost.Write(track, home);
            readTick = -99999;
        }
        if (page.About is { } about && Press("PhobosRadioAway_ShowLabel".Translate().Resolve(), "PhobosRadioAway_ShowTip".Translate(page.Name.Named("NAME")).Resolve(), true)) CameraJumper.TryJumpAndSelect(about);
        else if (page.Missed && page.Last.Valid && Press("PhobosRadioAway_ShowLastLabel".Translate().Resolve(), "PhobosRadioAway_ShowLastTip".Translate().Resolve(), true)) CameraJumper.TryJump(new GlobalTargetInfo(page.Last));
        y += 40f;
        if (page.Waits is { } waits)
        {
            Line(waits, Color.white);
            Line(page.WaitsWords ?? "", Soft);
        }
        Widgets.EndGroup();
    }

    // ---- Under way ----

    void ReadRoadPieces()
    {
        foreach (HeardTrack track in LastHeard.Tracks)
            foreach (RoadLetter letter in RoadPost.WaitingFor(track))
                if (letter.home == home.Parent)
                    pieces.Add(new PieceRow(null, RoadDefOf.PhobosRadio_OwnPost, "PhobosRadioAway_PieceTo".Translate(letter.signed.Named("WRITER"), track.name.Named("NAME")).Resolve(), RoadPost.Way(letter), ""));
    }

    // ---- Who writes ----

    static string OftenText(MailOften often) => often switch
    {
        MailOften.Daily => "PhobosRadioAway_OftenDaily".Translate().Resolve(),
        MailOften.Weekly => "PhobosRadioAway_OftenWeekly".Translate().Resolve(),
        _ => "PhobosRadioAway_OftenTrouble".Translate().Resolve(),
    };

    static string OftenLong(MailOften often) => often switch
    {
        MailOften.Daily => "PhobosRadioAway_OftenDailyLong".Translate().Resolve(),
        MailOften.Weekly => "PhobosRadioAway_OftenWeeklyLong".Translate().Resolve(),
        _ => "PhobosRadioAway_OftenTroubleLong".Translate().Resolve(),
    };

    /// <summary>How often one of the colony's own reports: a press brings up the choices.</summary>
    void Often(Rect box, MailSender sender)
    {
        TooltipHandler.TipRegion(box, "PhobosRadioAway_OftenTip".Translate(sender.name.Named("FROM"), OftenLong(sender.Often).Named("OFTEN")));
        bool pressed;
        using (new TextBlock(GameFont.Tiny)) pressed = Widgets.ButtonText(box, OftenText(sender.Often));
        if (!pressed) return;
        Find.WindowStack.Add(new FloatMenu(new[] { MailOften.OnlyTrouble, MailOften.Daily, MailOften.Weekly }.Select(often => new FloatMenuOption(OftenLong(often), () =>
        {
            PhobosMail.SetOften(sender, often);
            readTick = -99999;
        })).ToList()));
    }

    /// <summary>With homes to spare, the one that the others report to. Returns the y below it.</summary>
    float ReportsTo(Rect rect, float y)
    {
        if (homes < 1 || HomeReports.Main is not { } main) return y;
        string label = "PhobosRadioAway_ReportsTo".Translate(main.LabelCap.Named("HOME")).Resolve();
        var box = new Rect(rect.x + 4f, y, Mathf.Min(rect.width - 8f, Text.CalcSize(label).x + 30f), 28f);
        TooltipHandler.TipRegion(box, "PhobosRadioAway_ReportsToTip".Translate());
        if (Widgets.ButtonText(box, label))
            Find.WindowStack.Add(new FloatMenu(HomeReports.Candidates.Select(each => new FloatMenuOption(each.LabelCap, () =>
            {
                HomeReports.SetMain(each);
                readTick = -99999;
            })).ToList()));
        return y + 36f;
    }
}
