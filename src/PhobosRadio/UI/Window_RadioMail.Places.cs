using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Places and hours (Radio 0.188.0; docs/development/radio-mail.md, ML8 and ML11): at which hours the stations connect by themselves, which places hold the colony's mail, and for
/// each the hours of this home's day at which HF reaches it, one box an hour and brighter the faster. <see cref="MailPlaces"/> decides.
/// <para>Cost: a place's day is asked for only while its row is on screen, and worked out a look a frame (<see cref="HfMail.Work"/>).</para>
/// </summary>
public sealed partial class Window_RadioMail
{
    const float HolderHigh = 46f, HourWide = 17f, HourGap = 2f, HoursWide = 24f * (HourWide + HourGap);

    static readonly Color Shut = new(0.10f, 0.12f, 0.14f), NowEdge = new(1f, 0.90f, 0.62f);

    /// <summary>The list of places that hold mail's name, as saves and other mods know it (<see cref="PhobosLists"/>); its rows are <see cref="PlaceRow"/>.</summary>
    public const string PlacesList = "PhobosRadio.Mail.Places";

    /// <param name="Chosen">It holds the colony's mail; one that is not could.</param>
    /// <param name="Tiles">How far it is from the home whose desk this is.</param>
    public sealed record PlaceRow(WorldObject Place, string Name, string State, bool Chosen, bool Passes, float Tiles);

    readonly List<PlaceRow> placeRows = new();
    PhobosListBar<PlaceRow>? placesBar;
    int placeRowsVersion;

    PhobosListBar<PlaceRow> PlacesBar
    {
        get
        {
            if (placesBar != null) return placesBar;
            placesBar = new PhobosListBar<PlaceRow>(PlacesList, new[]
            {
                // As it always was: those chosen first, then the colony's own, each by how near it is.
                ListOrder<PlaceRow>.Given("usual", "PhobosRadioList_ChosenFirst".Translate()),
                new("nearest", "PhobosRadioList_ByNearest".Translate(), static (a, b) => a.Tiles.CompareTo(b.Tiles)),
                new("name", "PhobosRadioList_ByName".Translate(), static (a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase)),
            }, static (row, looked) => ListViewRule.Matches(looked, row.Name, row.State), changed: () => holdersScroll = Vector2.zero);
            var filters = new List<ListFilter<PlaceRow>>();
            ListViewRule.AddPair(filters, "chosen", "PhobosRadioList_GroupChosen".Translate(), "PhobosRadioList_Holds".Translate(), "PhobosRadioList_CouldHold".Translate(), static row => row.Chosen);
            ListViewRule.AddPair(filters, "whose", "PhobosRadioList_GroupWhose".Translate(), "PhobosRadioList_Ours".Translate(), "PhobosRadioList_Towns".Translate(), static row => row.Place.Faction is not { IsPlayer: false });
            placesBar.SetFilters(filters);
            return placesBar;
        }
    }
    /// <summary>The code books there are (Radio 0.197.0, ML28).</summary>
    readonly List<(CodePair Pair, string Title, string State)> codeRows = new();
    Vector2 holdersScroll, codesScroll;

    void ReadPlaces()
    {
        placeRows.Clear();
        placeRowsVersion++;
        codeRows.Clear();
        foreach (CodePair pair in CodeBooks.All)
        {
            (string title, string state) = CodeBooks.Row(pair);
            codeRows.Add((pair, title, state));
        }
        foreach (WorldObject place in MailPlaces.Holders) placeRows.Add(RowOf(place, chosen: true));
        foreach (WorldObject place in MailPlaces.Candidates(home)) placeRows.Add(RowOf(place, chosen: false));
    }

    PlaceRow RowOf(WorldObject place, bool chosen)
    {
        bool passes = place == home.Parent ? SatelliteMail.HasStation(home) : MailPlaces.Passes(place);
        int held = MailSteps.HeldAt(place);
        string state = MailPlaces.HoldsInOrbit(place) ? "PhobosRadioSteps_KindOrbit".Translate().Resolve()
            : place is IMailboxSite ? "PhobosRadioSteps_KindMailbox".Translate().Resolve()
            : place.Faction is { IsPlayer: false } faction ? "PhobosRadioSteps_KindTown".Translate(faction.Name.Named("FACTION"), faction.PlayerGoodwill.ToStringWithSign().Named("GOODWILL")).Resolve()
            : "PhobosRadioSteps_KindHome".Translate().Resolve();
        if (held > 0) state += " " + "PhobosRadioSteps_Holds".Translate(held.Named("COUNT")).Resolve();
        if (chosen && !passes) state = "PhobosRadioSteps_NotNow".Translate().Resolve() + " " + state;
        return new PlaceRow(place, place.LabelCap, state, chosen, passes, Find.WorldGrid.ApproxDistanceInTiles(home.Tile, place.Tile));
    }

    void Places(Rect rect)
    {
        Widgets.BeginGroup(rect);
        try
        {
            float y = KitRows.SectionBar(0f, rect.width, SatelliteTextures.Mail, "PhobosRadioSteps_SectionHours".Translate(), MailPlaces.Hours.Count + " / " + RadioRulesDef.Current.mailHours);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(6f, y, rect.width - HoursWide - 30f, 34f), "PhobosRadioSteps_HoursText".Translate());
            SetHours(new Rect(rect.width - HoursWide - 16f, y + 5f, HoursWide, 22f));
            y += 40f;
            float codes = codeRows.Count == 0 ? KitRows.SectionHeight + 40f : Mathf.Min(KitRows.SectionHeight + 6f + codeRows.Count * CodeHigh, (rect.height - y) / 3f);
            Codes(new Rect(0f, rect.height - codes, rect.width, codes));
            rect.height -= codes + 8f;
            int chosen = MailPlaces.Chosen.Count;
            y = KitRows.SectionBar(y, rect.width, null, "PhobosRadioSteps_SectionPlaces".Translate(), chosen + " / " + RadioRulesDef.Current.mailHolders);
            var outer = new Rect(0f, y, rect.width, rect.height - y);
            if (placeRows.Count == 0)
            {
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft))
                    Widgets.Label(outer.ContractedBy(6f), "PhobosRadioSteps_NoPlaces".Translate(RadioRulesDef.Current.mailHolderGoodwill.Named("GOODWILL")));
                return;
            }
            PhobosListBar<PlaceRow> bar = PlacesBar;
            bar.Refresh(placeRows, placeRowsVersion);
            IReadOnlyList<PlaceRow> shown = bar.Shown;
            float used = bar.Draw(new Rect(0f, y, Mathf.Min(rect.width, 520f), 0f));
            outer.yMin += used;
            if (shown.Count == 0)
            {
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), "PhobosRadioList_NoneShownRows".Translate());
                return;
            }
            var view = new Rect(0f, 0f, rect.width - 16f, shown.Count * HolderHigh);
            Widgets.BeginScrollView(outer, ref holdersScroll, view);
            int first = Mathf.Max(0, (int)(holdersScroll.y / HolderHigh)), last = Mathf.Min(shown.Count - 1, (int)((holdersScroll.y + outer.height) / HolderHigh));
            for (int i = first; i <= last; i++)
                if (Holder(new Rect(0f, i * HolderHigh, view.width, HolderHigh - 4f), shown[i])) break;
            Widgets.EndScrollView();
        }
        finally
        {
            Widgets.EndGroup();
        }
    }

    const float CodeHigh = 28f;

    /// <summary>Who has a code book of the colony's, and where those are that are on their way; or how to come by one.</summary>
    void Codes(Rect rect)
    {
        float y = KitRows.SectionBar(rect.y, rect.width, MailEyesDefOf.PhobosRadio_CodeBook.uiIcon, "PhobosRadioSeal_Section".Translate(), codeRows.Count.ToString());
        var outer = new Rect(rect.x, y, rect.width, rect.yMax - y);
        if (codeRows.Count == 0)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f, 2f), "PhobosRadioSeal_None".Translate());
            return;
        }
        var view = new Rect(0f, 0f, rect.width - 16f, codeRows.Count * CodeHigh);
        CodePair? done = null;
        Widgets.BeginScrollView(outer, ref codesScroll, view);
        for (int i = 0; i < codeRows.Count; i++)
        {
            (CodePair pair, string title, string state) = codeRows[i];
            var row = new Rect(0f, i * CodeHigh, view.width, CodeHigh - 3f);
            Widgets.DrawBoxSolid(row, RowFill);
            KitRows.Edge(row, pair.inUse ? PhobosWidgets.Good : PhobosWidgets.Caution);
            float left = row.width * 0.42f;
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(10f, row.y, left - 12f, row.height), title.Truncate(left - 14f));
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(left, row.y, row.width - left - 100f, row.height), state.Truncate(row.width - left - 102f));
            if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, title + "\n\n" + state + "\n\n" + "PhobosRadioSeal_RowTip".Translate().Resolve());
            if (Widgets.ButtonText(new Rect(row.xMax - 92f, row.y + 1f, 88f, row.height - 2f), "PhobosRadioSeal_GiveUp".Translate())) done = pair;
        }
        Widgets.EndScrollView();
        if (done == null) return;
        CodeBooks.GiveUp(done);
        readTick = -99999;
    }

    /// <summary>The hour of the day at this home's own clock now, and since the year nought.</summary>
    (int Local, long Now) Clock()
    {
        long now = MailStepRule.HourOf(Find.TickManager.TicksAbs);
        return (MailPlaces.LocalHour(home.Parent, now), now);
    }

    /// <summary>The day's hours as 24 boxes: those set are lit, and a click sets one or takes it out.</summary>
    void SetHours(Rect rect)
    {
        int local = Clock().Local;
        for (int hour = 0; hour < 24; hour++)
        {
            var box = new Rect(rect.x + hour * (HourWide + HourGap), rect.y, HourWide, rect.height);
            bool set = MailStepRule.Connects(MailPlaces.Hours, hour);
            Widgets.DrawBoxSolid(box, set ? RadioMailDefOf.PhobosRadio_ByHF.colour : Shut);
            Widgets.DrawHighlightIfMouseover(box);
            GUI.color = hour == local ? NowEdge : new Color(1f, 1f, 1f, 0.2f);
            Widgets.DrawBox(box);
            GUI.color = Color.white;
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, set ? Color.black : Soft)) Widgets.Label(box.ExpandedBy(2f, 0f), hour.ToString());
            if (Mouse.IsOver(box))
                TooltipHandler.TipRegion(box, (set ? "PhobosRadioSteps_HourSetTip" : "PhobosRadioSteps_HourTip").Translate(hour.ToString("00").Named("HOUR"), RadioRulesDef.Current.mailHours.Named("MOST")).Resolve());
            if (!Widgets.ButtonInvisible(box)) continue;
            MailPlaces.ToggleHour(hour);
            readTick = -99999;
        }
    }

    /// <summary>One place; true when its button was pressed, and the list has changed.</summary>
    bool Holder(Rect row, PlaceRow each)
    {
        Widgets.DrawBoxSolid(row, RowFill);
        if (each.Chosen) KitRows.Edge(row, each.Passes ? PhobosWidgets.Good : PhobosWidgets.Caution);
        GUI.color = each.Place.ExpandingIconColor;
        GUI.DrawTexture(new Rect(9f, row.y + 9f, 24f, 24f), each.Place.ExpandingIcon, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
        float right = row.xMax - HoursWide, words = right - 150f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(42f, row.y + 1f, words, 24f), each.Name.Truncate(words));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(42f, row.y + 23f, words, 20f), each.State.Truncate(words));
        if (Mouse.IsOver(new Rect(0f, row.y, right - 100f, row.height))) TooltipHandler.TipRegion(row.LeftPartPixels(right - 100f), each.Name + "\n\n" + each.State + "\n\n" + "PhobosRadioSteps_PlaceTip".Translate().Resolve());
        Day(new Rect(right, row.y + 10f, HoursWide, 20f), each.Place);
        var button = new Rect(right - 100f, row.y + 8f, 88f, 26f);
        if (each.Chosen && !MailPlaces.Chosen.Contains(each.Place))
        {
            // Radio 0.258.0 (OH5): a home in orbit holds mail by itself; its button stays, greyed out, saying why.
            TooltipHandler.TipRegion(button, "PhobosRadioSteps_OrbitHoldsAlways".Translate(each.Name.Named("PLACE")).Resolve());
            Widgets.ButtonText(button, "PhobosRadioSteps_Remove".Translate(), active: false);
            return false;
        }
        if (each.Chosen)
        {
            if (!Widgets.ButtonText(button, "PhobosRadioSteps_Remove".Translate())) return false;
            MailPlaces.Remove(each.Place);
        }
        else
        {
            if (MailPlaces.Full) TooltipHandler.TipRegion(button, "PhobosRadioSteps_HoldersFull".Translate(RadioRulesDef.Current.mailHolders.Named("MOST")).Resolve());
            if (!Widgets.ButtonText(button, "PhobosRadioSteps_Add".Translate(), active: !MailPlaces.Full) || MailPlaces.Full) return false;
            MailPlaces.Add(each.Place);
        }
        readTick = -99999;
        return true;
    }

    /// <summary>The day between this home and a place, an hour a box; where no HF joins them, what does.</summary>
    void Day(Rect rect, WorldObject place)
    {
        if (place == home.Parent)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(rect, "PhobosRadioSteps_ThisHome".Translate());
            return;
        }
        HfDay? day = HfMail.Day(home.Parent, place);
        if (day is not { Ready: true })
        {
            string joined = day == null ? joinedBy.Get((home, place), static key => MailPlaces.JoinedBy(key.Home, key.Place)) : "";
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft))
                Widgets.Label(rect, day != null ? "PhobosRadioSteps_WorkingOut".Translate() : joined.Length > 0 ? "PhobosRadioSteps_JoinedBy".Translate(joined.Named("WAYS")) : "PhobosRadioSteps_NotJoined".Translate());
            return;
        }
        (int local, long now) = Clock();
        for (int hour = 0; hour < 24; hour++)
        {
            HfHour look = day.At(home.Parent, now + hour - local);
            var box = new Rect(rect.x + hour * (HourWide + HourGap), rect.y, HourWide, rect.height);
            Widgets.DrawBoxSolid(box, look.Open ? SpeedColour(look.SlowerBps) : Shut);
            if (hour == local)
            {
                GUI.color = NowEdge;
                Widgets.DrawBox(box);
                GUI.color = Color.white;
            }
            // Not told by colour alone: a mark in each open hour, taller the faster.
            if (look.Open) Widgets.DrawBoxSolid(new Rect(box.x + 6f, box.yMax - 2f - SpeedShare(look.SlowerBps) * 14f, 5f, SpeedShare(look.SlowerBps) * 14f), new Color(0f, 0f, 0f, 0.55f));
            if (Mouse.IsOver(box)) TooltipHandler.TipRegion(box, look.Open ? "PhobosRadioSteps_DayOpen".Translate(hour.ToString("00").Named("HOUR"), (look.Band?.label ?? "?").Named("BAND"), RadioData.Speed(look.SlowerBps).Named("SPEED")).Resolve()
                : "PhobosRadioSteps_DayShut".Translate(hour.ToString("00").Named("HOUR")).Resolve());
        }
    }

    readonly Phobos.Framework.Persistence.TickCache<(Map Home, WorldObject Place), string> joinedBy = new(KindsTicks, 64);

    /// <summary>How fast, from 0 at the slowest a way may run to 1 at the modem's top.</summary>
    static float SpeedShare(double bps) => Mathf.Clamp(Mathf.Log((float)(bps / DataWayRule.LeastBps)) / Mathf.Log(HfMail.Mode.modem!.topBitsPerSecond / (float)DataWayRule.LeastBps), 0.15f, 1f);

    static Color SpeedColour(double bps) => Color.Lerp(new Color(0.36f, 0.25f, 0.15f), RadioMailDefOf.PhobosRadio_ByHF.colour, SpeedShare(bps));
}
