using System.Collections.Generic;
using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>How well a net can be heard in one hour to come.</summary>
public enum HearingHour { No, Faint, Fair, Good }

/// <summary>One net in the intercept desk's window, in words.</summary>
public sealed class DeskNetRow
{
    public string Name = "", Detail = "", Reading = "", ReadingTip = "", HoursTip = "";
    /// <summary>Where it is sent from as far as it is placed, or empty; every station placed, for the tooltip; and why the button for it cannot be used, or null (Radio 0.611.0).</summary>
    public string Place = "", PlaceTip = "";
    public string? PlaceRefused;
    public Color Colour = Color.white;
    /// <summary>The hours to come, from this one on; null while they are worked out, or where nobody can say (<see cref="NoHours"/>).</summary>
    public IReadOnlyList<HearingHour>? Hours;
    public string NoHours = "";
    public bool Followed;
    public string? FollowRefused;
}

/// <summary>All the intercept desk's window shows, in words and numbers, so that it can be drawn without a game.</summary>
public sealed class DeskPicture
{
    public string Now = "";
    public Color NowColour = Color.white;
    public bool On;
    /// <summary>Why the watch cannot be set here, or null.</summary>
    public string? Refused;
    public IReadOnlyList<string> Bands = new List<string>(), Kinds = new List<string>(), Hours = new List<string>();
    /// <summary>Which of each is chosen; -1 for none, as while a net is followed.</summary>
    public int Band = -1, Kind = -1, Hour = -1;
    /// <summary>What the watch does as set, in one sentence.</summary>
    public string Sum = "";
    public List<DeskNetRow> Nets = new();
    public string Foot = "";
    /// <summary>The towns' papers' button, with how many are new; and why there is nothing to open, or null (Radio 0.617.0).</summary>
    public string Papers = "";
    public string? PapersRefused;
}

/// <summary>What was clicked: <paramref name="Index"/> is the choice's or the row's.</summary>
public readonly record struct DeskClick(DeskPart Part, int Index);

public enum DeskPart { None, On, Band, Kind, Hours, Follow, Place, Papers }

/// <summary>
/// Draws the intercept desk (Radio 0.610.0; docs/development/signals-intelligence-desk.md, SI6, SI18 and SI28): who listens now, the three steps of the watch with what they come to, and the
/// nets heard with their reading, the hours they can be heard in and, since Radio 0.611.0, where they are sent from. Presentation only; no game in it.
/// </summary>
public sealed class InterceptDeskView
{
    const float RowHeight = 66f, PillWidth = 118f, HourWidth = 11f, FollowWidth = 92f, Gap = 10f, StepLabel = 128f, HoursHeight = 30f, PapersWidth = 190f;
    const int HoursShown = 24;

    static float HoursWidth => HoursShown * HourWidth;

    readonly KitScroll scroll = new();

    public DeskClick Draw(Rect rect, DeskPicture desk)
    {
        DeskClick click = default;
        float y = rect.y;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, desk.NowColour))
        {
            float words = rect.width - 150f - PapersWidth - Gap, high = Text.CalcHeight(desk.Now, words);
            Widgets.Label(new Rect(rect.x, y, words, high), desk.Now);
            var toggle = new Rect(rect.xMax - 140f, y, 140f, 28f);
            GUI.color = Color.white;
            if (KitButtons.Act(toggle, (desk.On ? "PhobosRadioDesk_TurnOff" : "PhobosRadioDesk_TurnOn").Translate(), desk.Refused)) click = new DeskClick(DeskPart.On, desk.On ? 0 : 1);
            if (KitButtons.Act(new Rect(toggle.x - PapersWidth - Gap, y, PapersWidth, 28f), desk.Papers, desk.PapersRefused, "PhobosPaper_DeskTip".Translate())) click = new DeskClick(DeskPart.Papers, 0);
            y += Mathf.Max(high, 28f) + 8f;
        }
        if (desk.Refused == null)
        {
            y = Step(rect, y, "PhobosRadioDesk_StepBand".Translate(), desk.Bands, desk.Band, DeskPart.Band, ref click);
            y = Step(rect, y, "PhobosRadioDesk_StepKind".Translate(), desk.Kinds, desk.Kind, DeskPart.Kind, ref click);
            y = Step(rect, y, "PhobosRadioDesk_StepHours".Translate(), desk.Hours, desk.Hour, DeskPart.Hours, ref click);
            y += KitText.Quiet(new Rect(rect.x, y, rect.width, 0f), desk.Sum) + 8f;
        }
        y = Heads(new Rect(rect.x, y, rect.width, 0f), y);
        float footHeight;
        using (new TextBlock(GameFont.Tiny)) footHeight = Text.CalcHeight(desk.Foot, rect.width) + 4f;
        IReadOnlyList<KitKeyEntry> key = Key();
        float keyHeight = KitKey.HeightOf(rect.width, key);
        var list = new Rect(rect.x, y, rect.width, rect.yMax - y - footHeight - keyHeight - 8f);
        if (desk.Nets.Count == 0) KitText.Empty(list, "PhobosRadioDesk_NoNets".Translate());
        else click = Nets(list, desk, click);
        KitKey.Draw(new Rect(rect.x, list.yMax + 4f, rect.width, keyHeight), key);
        KitText.Quiet(new Rect(rect.x, rect.yMax - footHeight, rect.width, footHeight), desk.Foot, GameFont.Tiny);
        return click;
    }

    static float Step(Rect rect, float y, string label, IReadOnlyList<string> answers, int chosen, DeskPart part, ref DeskClick click)
    {
        float wide = rect.width - StepLabel, high = KitChoice.StripHeight(wide, answers);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(rect.x, y, StepLabel - 6f, 24f), label);
        int picked = KitChoice.Strip(new Rect(rect.x + StepLabel, y, wide, high), answers, chosen);
        if (picked >= 0) click = new DeskClick(part, picked);
        return y + high + 6f;
    }

    static IReadOnlyList<KitKeyEntry> Key() => new[]
    {
        new KitKeyEntry(ColourOf(HearingHour.Good), "PhobosRadioDesk_KeyGood".Translate()),
        new KitKeyEntry(ColourOf(HearingHour.Fair), "PhobosRadioDesk_KeyFair".Translate()),
        new KitKeyEntry(ColourOf(HearingHour.Faint), "PhobosRadioDesk_KeyFaint".Translate()),
        new KitKeyEntry(Empty, "PhobosRadioDesk_KeyNo".Translate()),
    };

    static readonly Color Empty = new(1f, 1f, 1f, 0.12f);

    static Color ColourOf(HearingHour hour) => hour switch
    {
        HearingHour.Good => KitColours.Good,
        HearingHour.Fair => KitColours.Planned,
        HearingHour.Faint => KitColours.Caution,
        _ => Empty,
    };

    static float HoursX(Rect row) => row.xMax - FollowWidth - Gap - HoursWidth;

    static float PillX(Rect row) => HoursX(row) - Gap - PillWidth;

    static float Heads(Rect rect, float y)
    {
        // As wide as the rows, whose list keeps room for its scrollbar.
        var row = new Rect(rect.x, y, rect.width - GenUI.ScrollBarWidth, 18f);
        KitText.Cut(new Rect(row.x + 6f, y, PillX(row) - row.x - 12f, 18f), "PhobosRadioDesk_HeadNets".Translate(), GameFont.Tiny, KitColours.Quiet);
        KitText.Cut(new Rect(PillX(row), y, PillWidth, 18f), "PhobosRadioDesk_HeadReading".Translate(), GameFont.Tiny, KitColours.Quiet);
        for (int hour = 0; hour < HoursShown; hour += 6)
            KitText.Cut(new Rect(HoursX(row) + hour * HourWidth, y, 6f * HourWidth, 18f),
                hour == 0 ? "PhobosRadioDesk_HeadNow".Translate() : "PhobosRadioDesk_HeadHours".Translate(hour.Named("HOURS")), GameFont.Tiny, KitColours.Quiet);
        Widgets.DrawBoxSolid(new Rect(rect.x, y + 19f, rect.width, 1f), new Color(1f, 1f, 1f, 0.2f));
        return y + 22f;
    }

    DeskClick Nets(Rect list, DeskPicture desk, DeskClick click)
    {
        Rect view = scroll.Begin(list);
        float y = 0f, wide = list.width - GenUI.ScrollBarWidth;
        for (int i = 0; i < desk.Nets.Count; i++, y += RowHeight)
        {
            if (!scroll.InView(y, RowHeight)) continue;
            DeskNetRow net = desk.Nets[i];
            var row = new Rect(view.x, y, wide, RowHeight);
            KitRows.Row(row, i, net.Followed);
            float words = PillX(row) - row.x - 6f - Gap;
            KitText.Cut(new Rect(row.x + 6f, y + 4f, words, 22f), net.Name);
            KitText.Cut(new Rect(row.x + 6f, y + 26f, words, 20f), net.Detail, GameFont.Tiny, KitColours.Quiet);
            var pill = new Rect(PillX(row), y + (RowHeight - 18f) / 2f, PillWidth, 18f);
            KitRows.Pill(pill, net.Reading, net.Colour);
            if (net.ReadingTip.Length > 0) TooltipHandler.TipRegion(pill, net.ReadingTip);
            Hours(new Rect(HoursX(row), y + (RowHeight - HoursHeight) / 2f, HoursWidth, HoursHeight), net);
            if (net.Place.Length > 0)
            {
                var place = new Rect(row.x + 6f, y + 44f, words, 20f);
                KitText.Cut(place, net.Place, GameFont.Tiny, KitColours.Planned);
                if (net.PlaceTip.Length > 0) TooltipHandler.TipRegion(place, net.PlaceTip);
            }
            if (KitButtons.Act(new Rect(row.xMax - FollowWidth, y + 35f, FollowWidth, 27f), "PhobosRadioDesk_Where".Translate(), net.PlaceRefused, "PhobosRadioDesk_WhereTip".Translate()))
                click = new DeskClick(DeskPart.Place, i);
            var follow = new Rect(row.xMax - FollowWidth, y + 4f, FollowWidth, 27f);
            if (KitButtons.Act(follow, (net.Followed ? "PhobosRadioDesk_Unfollow" : "PhobosRadioDesk_Follow").Translate(), net.FollowRefused, "PhobosRadioDesk_FollowTip".Translate()))
                click = new DeskClick(DeskPart.Follow, i);
        }
        scroll.End(y);
        return click;
    }

    /// <summary>One bar for each hour to come: as tall as it is well heard, so colour never speaks alone.</summary>
    static void Hours(Rect rect, DeskNetRow net)
    {
        if (net.Hours == null)
        {
            KitText.Cut(rect, net.NoHours, GameFont.Tiny, KitColours.Quiet);
            return;
        }
        for (int i = 0; i < net.Hours.Count && i < HoursShown; i++)
        {
            HearingHour hour = net.Hours[i];
            float high = hour == HearingHour.No ? 2f : rect.height * (int)hour / 3f;
            Widgets.DrawBoxSolid(new Rect(rect.x + i * HourWidth, rect.yMax - high, HourWidth - 2f, high), ColourOf(hour));
        }
        if (net.HoursTip.Length > 0) TooltipHandler.TipRegion(rect, net.HoursTip);
    }
}
