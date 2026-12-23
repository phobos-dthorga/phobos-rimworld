using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Space;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Launch control's filter for what is in orbit (slice lc-s9 of docs/development/launch-control.md, LC49 to LC57, Radio 0.540.0): on the timeline's line
/// of spans, two switches for the commonest (where they fit) and a button that says how many are shown, which unfolds the rest under it. Presentation
/// only: every press is one call to <see cref="LaunchControlFilter"/>.
/// </summary>
public sealed partial class Window_LaunchControl
{
    const float FilterHeads = 62f, FilterRow = KitViews.Height + 4f, FilterButton = KitViews.Height;

    bool filterOpen;

    /// <summary>The spans of the timeline and, at the right of their line, the filter; the filter unfolded under it. Returns the y below.</summary>
    float DrawHead(Rect rect)
    {
        if (KitTimeLanes.SpanChoice(new Rect(rect.x, rect.y, rect.width, KitViews.Height), ref days)) timeline.Stale();
        float bottom = rect.y + KitViews.Height + 4f;
        if (LaunchControlFilter.Current is not { } filter) return bottom;
        string label = "PhobosLaunchCtl_FilterShow".Translate(filter.Shown.Count.Named("SHOWN"), filter.Total.Named("TOTAL")).Resolve();
        if (filter.WorkingHidden > 0) label = label.Colorize(KitColours.Caution);
        float wide = Wide(label), from = rect.x + KitTimeLanes.SpanChoiceWidth() + Gap, x = rect.xMax - wide, y = rect.y;
        if (x < from)
        {
            // The narrow panel, where the words need more room than the spans leave.
            y = bottom;
            bottom += KitViews.Height + 4f;
        }
        string tip = "PhobosLaunchCtl_FilterShowTip".Translate().Resolve();
        if (filter.WorkingHidden > 0) tip += "\n\n" + "PhobosLaunchCtl_FilterWorkingHidden".Translate(filter.WorkingHidden.Named("COUNT")).Resolve();
        if (filter.Faint > 0) tip += "\n\n" + "PhobosLaunchCtl_FilterFaintNow".Translate(filter.Faint.Named("COUNT"), draft.PlaceLabel.Named("PLACE")).Resolve();
        if (KitRows.Switch(new Rect(x, y, wide, KitViews.Height), label, filterOpen, tip))
        {
            filterOpen = !filterOpen;
            if (filterOpen && Seen.Wants("radio.launch-control-filter", null, "opened")) Seen.Note("radio.launch-control-filter", null, "opened", "opened");
        }
        // The two commonest beside it (the owner's card lc-s9-place), only on the wide panel and only where both fit.
        string worn = WornLabel(filter), others = OthersLabel(filter);
        float wornWide = Wide(worn), othersWide = Wide(others);
        if (OnWorld && x - wornWide - othersWide - 2f * KitViews.Gap >= from)
        {
            x -= othersWide + KitViews.Gap;
            OthersSwitch(new Rect(x, y, othersWide, KitViews.Height), others, filter);
            x -= wornWide + KitViews.Gap;
            WornSwitch(new Rect(x, y, wornWide, KitViews.Height), worn, filter);
        }
        return filterOpen ? DrawFilter(new Rect(rect.x, bottom, rect.width, 0f), filter) : bottom;
    }

    /// <summary>The filter unfolded: whose, which kinds (each with its mark beside it, LC76), the chosen place, and each map's lines. Returns the y below it.</summary>
    float DrawFilter(Rect rect, LaunchControlFilter filter)
    {
        float left = rect.x + FilterHeads, x = left, y = rect.y;

        Head("PhobosLaunchCtl_FilterWhose");
        string ours = "PhobosLaunchCtl_FilterOurs".Translate(filter.Ours.Named("COUNT")).Resolve();
        Rect at = Next(ours);
        if (filter.Ours == 0) KitRows.Unusable(at, ours, "PhobosLaunchCtl_FilterNoOurs".Translate());
        else Switch(at, ours, OrbitSwitch.Ours, "PhobosLaunchCtl_FilterOursTip");
        OthersSwitch(Next(OthersLabel(filter)), OthersLabel(filter), filter);
        WornSwitch(Next(WornLabel(filter)), WornLabel(filter), filter);

        if (filter.Kinds.Count > 0)
        {
            if (Seen.Wants("radio.launch-control-marks", null, "filter")) Seen.Note("radio.launch-control-marks", null, filter.Kinds.Count + " kinds marked in the filter", "filter");
            Line();
            Head("PhobosLaunchCtl_FilterKind");
            // The kinds are the player's own, so with those hidden their switches would do nothing.
            foreach ((PhobosSpaceKindDef kind, int count) in filter.Kinds)
            {
                string label = "PhobosLaunchCtl_FilterKindCount".Translate(kind.LabelCap.Named("KIND"), count.Named("COUNT")).Resolve();
                Rect box = Next(label, KitFaces.Size + 4f);
                KitFaces.Draw(new Rect(box.x, box.y + (box.height - KitFaces.Size) / 2f, KitFaces.Size, KitFaces.Size), kind.Mark, kind.plannerColour);
                box.xMin += KitFaces.Size + 4f;
                if (!filter.Is(OrbitSwitch.Ours)) KitRows.Unusable(box, label, "PhobosLaunchCtl_FilterOursHidden".Translate());
                else if (KitRows.Switch(box, label, filter.ShowsKind(kind), "PhobosLaunchCtl_FilterKindTip".Translate())) filter.Press(kind);
            }
        }

        Line();
        Head("PhobosLaunchCtl_FilterPlace");
        string faint = ChosenPlace.Valid ? "PhobosLaunchCtl_FilterFaint".Translate(draft.PlaceLabel.Named("PLACE")).Resolve() : "PhobosLaunchCtl_FilterFaintNoPlace".Translate().Resolve();
        at = Next(faint);
        if (!ChosenPlace.Valid) KitRows.Unusable(at, faint, "PhobosLaunchCtl_FilterNoPlace".Translate());
        else Switch(at, faint.Truncate(at.width - 6f), OrbitSwitch.FaintElsewhere, "PhobosLaunchCtl_FilterFaintTip");

        Line();
        Lines("PhobosLaunchCtl_FilterGlobe", OrbitSwitch.GlobeTracks, OrbitSwitch.GlobeFootprints);
        Line();
        Lines("PhobosLaunchCtl_FilterFlatMap", OrbitSwitch.FlatTracks, OrbitSwitch.FlatFootprints);

        Line();
        Rect all = Next("PhobosLaunchCtl_FilterAll".Translate());
        TooltipHandler.TipRegion(all, "PhobosLaunchCtl_FilterAllTip".Translate());
        Rect first = Next("PhobosLaunchCtl_FilterReset".Translate());
        TooltipHandler.TipRegion(first, "PhobosLaunchCtl_FilterResetTip".Translate());
        using (new TextBlock(GameFont.Tiny))
        {
            if (Widgets.ButtonText(all, "PhobosLaunchCtl_FilterAll".Translate())) filter.ShowAll();
            if (Widgets.ButtonText(first, "PhobosLaunchCtl_FilterReset".Translate())) filter.Reset();
        }
        return y + FilterRow + Gap;

        void Head(string key)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet)) Widgets.Label(new Rect(rect.x, y, FilterHeads - 4f, FilterButton), key.Translate());
        }

        void Line() => (x, y) = (left, y + FilterRow);

        // The next button's place, on a line of its own where this one is full.
        Rect Next(string label, float before = 0f)
        {
            float wide = Mathf.Min(Wide(label) + before, rect.xMax - left);
            if (x > left && x + wide > rect.xMax) Line();
            var box = new Rect(x, y, wide, FilterButton);
            x += wide + KitViews.Gap;
            return box;
        }

        void Switch(Rect box, string label, OrbitSwitch which, string tip)
        {
            if (KitRows.Switch(box, label, filter.Is(which), tip.Translate())) filter.Press(which);
        }

        void Lines(string head, OrbitSwitch tracks, OrbitSwitch footprints)
        {
            Head(head);
            string track = "PhobosLaunchCtl_FilterTracks".Translate(), footprint = "PhobosLaunchCtl_FilterFootprints".Translate();
            Switch(Next(track), track, tracks, "PhobosLaunchCtl_FilterTracksTip");
            Rect box = Next(footprint);
            LaunchTerms.TipOn(box, LaunchTerms.FootprintWord, "PhobosLaunchCtl_FilterFootprintsTip".Translate().Resolve());
            if (KitRows.Switch(box, footprint, filter.Is(footprints))) filter.Press(footprints);
        }
    }

    static float Wide(string label)
    {
        using (new TextBlock(GameFont.Tiny)) return Text.CalcSize(label).x + 16f;
    }

    static string WornLabel(LaunchControlFilter filter) => "PhobosLaunchCtl_FilterWorn".Translate(filter.WornOut.Named("COUNT")).Resolve();
    static string OthersLabel(LaunchControlFilter filter) => "PhobosLaunchCtl_FilterOthers".Translate(filter.Others.Named("COUNT")).Resolve();

    static void WornSwitch(Rect rect, string label, LaunchControlFilter filter)
    {
        if (filter.WornOut == 0) KitRows.Unusable(rect, label, "PhobosLaunchCtl_FilterNoWorn".Translate());
        else if (KitRows.Switch(rect, label, filter.Is(OrbitSwitch.WornOut), "PhobosLaunchCtl_FilterWornTip".Translate())) filter.Press(OrbitSwitch.WornOut);
    }

    static void OthersSwitch(Rect rect, string label, LaunchControlFilter filter)
    {
        if (filter.Others == 0) KitRows.Unusable(rect, label, "PhobosLaunchCtl_FilterNoOthers".Translate());
        else if (KitRows.Switch(rect, label, filter.Is(OrbitSwitch.Others), "PhobosLaunchCtl_FilterOthersTip".Translate())) filter.Press(OrbitSwitch.Others);
    }

    /// <summary>A click on a satellite's lane picks that satellite, on the globe (LC55). The launches' lane is <see cref="ClickOnMissions"/>'s.</summary>
    void ClickOnLanes(Rect lanes)
    {
        var under = new Rect(lanes.x, lanes.y, lanes.width - (laneScroll.Scrolls ? GenUI.ScrollBarWidth : 0f), lanes.height);
        Event now = Event.current;
        if (!Mouse.IsOver(under)) return;
        int at = Mathf.FloorToInt((now.mousePosition.y - under.y + laneScroll.Position.y) / KitTimeLanes.LaneHeight);
        if (at < 0 || at >= timeline.LaneThings.Count) return;
        WorldObject_PhobosSpaceThing thing = timeline.LaneThings[at];
        float top = under.y + at * KitTimeLanes.LaneHeight - laneScroll.Position.y;
        var row = new Rect(under.x, Mathf.Max(top, under.y), under.width, 0f) { yMax = Mathf.Min(top + KitTimeLanes.LaneHeight, under.yMax) };
        Widgets.DrawHighlight(row);
        TooltipHandler.TipRegion(new Rect(row.x, row.y, KitTimeLanes.LabelWidth, row.height), "PhobosLaunchCtl_LanePickTip".Translate(thing.Label.Named("SATELLITE")));
        if (now.type != EventType.MouseDown || now.button != 0) return;
        LaunchControlFilter.Pick(thing);
        now.Use();
    }
}
