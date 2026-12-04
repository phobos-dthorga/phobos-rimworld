using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// What a home's radars saw over the last fifteen days, as a strip of time (Radio 0.213.0; docs/development/history-views.md, HV2): a row for each regular flight the colony knows, with a question mark where
/// it should have come and did not; then everything else that flew, missiles and shells, and raids.
/// <para>Cost: laid out again when a look changed the tracks, and at most every 250 ticks, while the scope is open.</para>
/// </summary>
sealed class RadarStrip
{
    const float Labels = 190f;

    static readonly Color Caution = new(1f, 0.78f, 0.25f);

    readonly Map map;
    readonly List<StripRow> rows = new();
    (int Version, int Tick) laidOut = (-1, -1);
    Vector2 scroll;

    public RadarStrip(Map map) => this.map = map;

    /// <returns>The tick of the mark that was clicked, or null.</returns>
    public int? Draw(Rect rect, RadarTracks tracks)
    {
        int now = Find.TickManager.TicksGame;
        (int, int) at = (tracks.Version, now / GenTicks.TickRareInterval);
        if (laidOut != at) LayOut(tracks, now);
        laidOut = at;
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft)) Widgets.Label(new Rect(rect.x, rect.y, Labels, TimeStrip.HeadHeight), "PhobosRadar_StripTitle".Translate(RadarTracks.StripDays.Named("DAYS")));
        if (rows.Count == 0)
        {
            GUI.color = ColoredText.SubtleGrayColor;
            Widgets.Label(new Rect(rect.x, rect.y + TimeStrip.HeadHeight + 4f, rect.width, rect.height - TimeStrip.HeadHeight - 4f), "PhobosRadar_StripEmpty".Translate());
            GUI.color = Color.white;
            return null;
        }
        return TimeStrip.Draw(rect, rows, now - RadarTracks.StripDays * GenDate.TicksPerDay, now, Labels, GenDate.TicksPerDay * 5, When, ref scroll, "radar:" + map.uniqueID)?.Tick;

        string When(int tick) => tick == now ? "PhobosRadar_Now".Translate() : "PhobosRadar_DaysAgo".Translate(((now - tick) / GenDate.TicksPerDay).Named("DAYS"));
    }

    void LayOut(RadarTracks tracks, int now)
    {
        rows.Clear();
        List<SkyRoute> routes = GameComponent_PhobosSky.Current?.Routes.Where(static route => route.Known).OrderBy(static route => route.Label).ToList() ?? new List<SkyRoute>();
        foreach (SkyRoute route in routes)
        {
            List<StripMark> marks = tracks.Tracks.Where(track => track.route == route.id).Select(track => Mark(track, StripShape.Stroke)).ToList();
            if (marks.Count == 0) continue;
            marks.AddRange(route.missed.Where(tick => now - tick < GameComponent_PhobosSky.KeepTicks)
                .Select(tick => new StripMark(tick, Caution, StripShape.Missing, "PhobosRadar_StripMissed".Translate(Date(tick).Named("DATE")).Resolve())));
            string state = (route.ended >= 0 ? "PhobosRadar_RouteEnded".Translate(Date(route.ended).Named("DATE"))
                : route.absent && route.missed.Count > 0 ? "PhobosRadar_RouteMissed".Translate(Date(route.missed[route.missed.Count - 1]).Named("DATE"))
                : route.everyDays == 1 ? "PhobosRadar_RouteDaily".Translate() : "PhobosRadar_RouteComes".Translate(route.everyDays.Named("DAYS"))).Resolve();
            rows.Add(new StripRow("route" + route.id, route.Label, state, marks));
        }
        HashSet<int> known = routes.Select(static route => route.id).ToHashSet();
        // Other aircraft come and go all day: a dot for each would say nothing.
        Rest("aircraft", "PhobosRadar_StripAircraft", StripShape.Stroke, false, tracks.Tracks.Where(track => track.kind == RadarContactKind.Aircraft && !known.Contains(track.route)));
        Rest("missiles", "PhobosRadar_StripMissiles", StripShape.Diamond, true, tracks.Tracks.Where(static track => track.kind is RadarContactKind.Missile or RadarContactKind.Shell));
        Rest("raids", "PhobosRadar_StripRaids", StripShape.Diamond, true, tracks.Tracks.Where(static track => track.kind == RadarContactKind.Raid));
        Rest("falling", "PhobosRadar_StripFalling", StripShape.Diamond, false, tracks.Tracks.Where(static track => track.kind == RadarContactKind.Falling));
    }

    void Rest(string key, string label, StripShape shape, bool dots, IEnumerable<RadarTrack> which)
    {
        List<RadarTrack> found = which.ToList();
        if (found.Count == 0) return;
        string state = dots ? "PhobosRadar_StripLast".Translate(Date(found.Max(static track => track.first)).Named("DATE")).Resolve() : "";
        rows.Add(new StripRow(key, label.Translate(), state, found.ConvertAll(track => Mark(track, shape))));
    }

    StripMark Mark(RadarTrack track, StripShape shape)
    {
        string tip = "PhobosRadar_StripSeen".Translate(track.label.Named("WHAT"), Date(track.first).Named("DATE"), track.nearestKm.ToString("0").Named("KM")).Resolve();
        if (track.burst) tip += "\n" + "PhobosRadar_StripBurst".Translate().Resolve();
        if (track.line.Points.Count > 0) tip += "\n\n" + "PhobosRadar_StripClick".Translate().Resolve();
        return new StripMark(track.first + (track.last - track.first) / 2, RadarSymbols.ColourOf(track.identity), shape, tip);
    }

    string Date(int tick) => LastHeard.DayAndHour(GenDate.TickGameToAbs(tick), map.Tile);
}
