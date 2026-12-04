using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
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

    sealed record PlaceRow(WorldObject Place, string Name, string State, bool Chosen, bool Passes);

    readonly List<PlaceRow> placeRows = new();
    Vector2 holdersScroll;

    void ReadPlaces()
    {
        placeRows.Clear();
        foreach (WorldObject place in MailPlaces.Holders) placeRows.Add(RowOf(place, chosen: true));
        foreach (WorldObject place in MailPlaces.Candidates(home)) placeRows.Add(RowOf(place, chosen: false));
    }

    PlaceRow RowOf(WorldObject place, bool chosen)
    {
        bool passes = place == home.Parent ? SatelliteMail.HasStation(home) : MailPlaces.Passes(place);
        int held = MailSteps.HeldAt(place);
        string state = place is IMailboxSite ? "PhobosRadioSteps_KindMailbox".Translate().Resolve()
            : place.Faction is { IsPlayer: false } faction ? "PhobosRadioSteps_KindTown".Translate(faction.Name.Named("FACTION"), faction.PlayerGoodwill.ToStringWithSign().Named("GOODWILL")).Resolve()
            : "PhobosRadioSteps_KindHome".Translate().Resolve();
        if (held > 0) state += " " + "PhobosRadioSteps_Holds".Translate(held.Named("COUNT")).Resolve();
        if (chosen && !passes) state = "PhobosRadioSteps_NotNow".Translate().Resolve() + " " + state;
        return new PlaceRow(place, place.LabelCap, state, chosen, passes);
    }

    void Places(Rect rect)
    {
        Widgets.BeginGroup(rect);
        try
        {
            float y = PhobosRows.SectionBar(0f, rect.width, SatelliteTextures.Mail, "PhobosRadioSteps_SectionHours".Translate(), MailPlaces.Hours.Count + " / " + RadioRulesDef.Current.mailHours);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(6f, y, rect.width - HoursWide - 30f, 34f), "PhobosRadioSteps_HoursText".Translate());
            SetHours(new Rect(rect.width - HoursWide - 16f, y + 5f, HoursWide, 22f));
            y += 40f;
            int chosen = MailPlaces.Holders.Count;
            y = PhobosRows.SectionBar(y, rect.width, null, "PhobosRadioSteps_SectionPlaces".Translate(), chosen + " / " + RadioRulesDef.Current.mailHolders);
            var outer = new Rect(0f, y, rect.width, rect.height - y);
            if (placeRows.Count == 0)
            {
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft))
                    Widgets.Label(outer.ContractedBy(6f), "PhobosRadioSteps_NoPlaces".Translate(RadioRulesDef.Current.mailHolderGoodwill.Named("GOODWILL")));
                return;
            }
            var view = new Rect(0f, 0f, rect.width - 16f, placeRows.Count * HolderHigh);
            Widgets.BeginScrollView(outer, ref holdersScroll, view);
            int first = Mathf.Max(0, (int)(holdersScroll.y / HolderHigh)), last = Mathf.Min(placeRows.Count - 1, (int)((holdersScroll.y + outer.height) / HolderHigh));
            for (int i = first; i <= last; i++)
                if (Holder(new Rect(0f, i * HolderHigh, view.width, HolderHigh - 4f), placeRows[i])) break;
            Widgets.EndScrollView();
        }
        finally
        {
            Widgets.EndGroup();
        }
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
        if (each.Chosen) PhobosRows.Edge(row, each.Passes ? PhobosWidgets.Good : PhobosWidgets.Caution);
        GUI.color = each.Place.ExpandingIconColor;
        GUI.DrawTexture(new Rect(9f, row.y + 9f, 24f, 24f), each.Place.ExpandingIcon, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
        float right = row.xMax - HoursWide, words = right - 150f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(42f, row.y + 1f, words, 24f), each.Name.Truncate(words));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(42f, row.y + 23f, words, 20f), each.State.Truncate(words));
        if (Mouse.IsOver(new Rect(0f, row.y, right - 100f, row.height))) TooltipHandler.TipRegion(row.LeftPartPixels(right - 100f), each.Name + "\n\n" + each.State + "\n\n" + "PhobosRadioSteps_PlaceTip".Translate().Resolve());
        Day(new Rect(right, row.y + 10f, HoursWide, 20f), each.Place);
        var button = new Rect(right - 100f, row.y + 8f, 88f, 26f);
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
