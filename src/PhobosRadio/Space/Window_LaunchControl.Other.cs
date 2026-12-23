using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Launch;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The steps of a kind of mission that is neither a satellite nor a strike (slice lc-s11 of docs/development/launch-control.md, LC84, Radio 0.550.0),
/// another author's or a later one of ours: what the steps say is the kind's own (<see cref="MissionPlanning"/>), and the list of loads, the time, the wait and
/// Plan it are drawn here as for the other two. Also the pieces all the kinds' steps share. Presentation only.
/// </summary>
public sealed partial class Window_LaunchControl
{
    static List<PhobosMissionKindDef>? otherKinds;

    /// <summary>The kinds of mission that bring steps of their own, found once.</summary>
    static List<PhobosMissionKindDef> OtherKinds => otherKinds ??= DefDatabase<PhobosMissionKindDef>.AllDefsListForReading
        .Where(static kind => kind != PhobosMissionKindDefOf.PhobosMission_Orbit && kind != PhobosMissionKindDefOf.PhobosMission_Strike && kind.Worker.OffersPlanning).ToList();

    /// <summary>The mission of another kind the steps plan, or null while they plan a satellite or a strike.</summary>
    MissionPlanning? Other => draft.Kind != null && draft.Kind == draft.Other?.Kind ? draft.Other : null;

    /// <summary>The same while its steps are what is shown, for the globe.</summary>
    public MissionPlanning? OtherShown => OnWorld && KitViews.Chosen(ViewStrip, Views) == "plan" ? Other : null;

    /// <summary>What the steps plan: a satellite, a strike, or a kind of mission that brings its own steps (LC84); at the head of the first step. Returns how tall
    /// it is.</summary>
    float DrawKindChoice(Rect rect)
    {
        const float wide = 140f, gap = 6f;
        float x = rect.x, y = rect.y;
        if (KitRows.Toggle(Next(), "PhobosLaunchCtl_ForSatellite".Translate(), draft.Kind == null)) draft.Kind = null;
        Rect strike = Next();
        if (Strike == null && !StrikeTrial.Silos().Any() && StrikeTrial.Boats().Count == 0) KitRows.Unusable(strike, "PhobosLaunchCtl_ForStrike".Translate(), "PhobosLaunchCtl_NoStrikeSilo".Translate());
        else if (KitRows.Toggle(strike, "PhobosLaunchCtl_ForStrike".Translate(), ForStrike)) draft.Kind = PhobosMissionKindDefOf.PhobosMission_Strike;
        if (ForStrike) Strike ??= StrikeTrial.New();
        if (ForStrike && Strike == null) draft.Kind = null;
        foreach (PhobosMissionKindDef kind in OtherKinds)
        {
            Rect at = Next();
            string label = kind.LabelCap.Resolve();
            if (kind.Worker.WhyNoPlanning is { } why) KitRows.Unusable(at, label, why);
            else if (KitRows.Toggle(at, label, draft.Kind == kind, kind.description) && (draft.Other?.Kind == kind ? draft.Other : kind.Worker.NewPlanning()) is { } planning)
                (draft.Kind, draft.Other) = (kind, planning);
        }
        return y + KitViews.Height + gap - rect.y;

        // The next button's place, on a line of its own where this one is full.
        Rect Next()
        {
            if (x > rect.x && x + wide > rect.xMax) (x, y) = (rect.x, y + KitViews.Height + KitViews.Gap);
            var at = new Rect(x, y, wide, KitViews.Height);
            x += wide + gap;
            return at;
        }
    }

    void DrawOtherStep(Rect rect, MissionPlanning planning)
    {
        switch (draft.Step)
        {
            case 0: KitText.Quiet(rect, planning.Note); break;
            case 1: DrawOtherWhat(rect, planning); break;
            case 2:
                // Its own picture, with its key at the foot.
                IReadOnlyList<KitKeyEntry> entries = planning.KeyEntries;
                float key = KitKey.HeightOf(rect.width, entries);
                planning.DrawWhere(new Rect(rect.x, rect.y, rect.width, rect.height - (key > 0f ? key + 4f : 0f)));
                KitKey.Draw(new Rect(rect.x, rect.yMax - key, rect.width, key), entries);
                break;
            default: DrawOtherWhen(rect, planning); break;
        }
    }

    void DrawOtherWhat(Rect rect, MissionPlanning planning)
    {
        var list = new Rect(rect.x, rect.y, rect.width, rect.height - 34f);
        DrawLoads(list, planning.Loads().ToList(), Loaded(static _ => true), planning.Load, planning.SetLoad);
        if (planning.Load == null) return;
        var from = new Rect(rect.x, rect.yMax - 28f, 240f, 26f);
        string label = "PhobosSatPlan_TrialSilo".Translate((planning.Home?.LabelCap ?? "?").Named("PLACE")).Resolve();
        TooltipHandler.TipRegion(from, label);
        if (!Widgets.ButtonText(from, label.Truncate(230f))) return;
        List<FloatMenuOption> homes = planning.Homes().Select(home => new FloatMenuOption(home.LabelCap, () => planning.SetHome(home))).ToList();
        if (homes.Count > 0) Find.WindowStack.Add(new FloatMenu(homes));
        else Messages.Message(planning.WhyNot ?? label, MessageTypeDefOf.RejectInput, false);
    }

    void DrawOtherWhen(Rect rect, MissionPlanning planning)
    {
        if (planning.WhyNot is { } why)
        {
            KitText.Empty(new Rect(rect.x, rect.y, rect.width, 60f), why);
            return;
        }
        float y = rect.y + Words(new Rect(rect.x, rect.y, rect.width, 0f), planning.Sentence, Color.white) + 8f;
        y += DrawTimeRow(new Rect(rect.x, y, rect.width, KitViews.Height), planning.HoursAway, planning.Shift) + 4f;
        y += DrawHoldRow(new Rect(rect.x, y, rect.width, KitViews.Height), null, planning.Kind.Worker.LeastHoldHours) + 8f;
        if (OrderSwitch(new Rect(rect.x, y, 200f, KitViews.Height), draft.Order, false)) draft.Order = !draft.Order;
        if (Widgets.ButtonText(new Rect(rect.x, y + 36f, 200f, 30f), "PhobosLaunchCtl_PlanIt".Translate())) PlanOther(planning);
    }

    void PlanOther(MissionPlanning planning)
    {
        if (planning.Plan(Mathf.Max(draft.HoldHours, planning.Kind.Worker.LeastHoldHours), draft.Order) is not { } mission) return;
        Messages.Message("PhobosSatPlan_Planned".Translate((mission.item?.LabelCap ?? planning.Kind.LabelCap).Named("KIND")), MessageTypeDefOf.TaskCompletion, false);
        chosen = mission;
        NotePlanned(planning, planning.Version);
        timeline.Stale();
        board.Stale();
    }

    /// <summary>The keys of another kind's steps: left and right are its own in Where to, up and down move the time, Enter in When plans.</summary>
    void OtherKeys(Event now, MissionPlanning planning)
    {
        if (draft.Step < 2) return;
        bool did = false;
        if (now.keyCode is KeyCode.UpArrow or KeyCode.DownArrow)
        {
            planning.Shift(now.keyCode == KeyCode.UpArrow ? 1 : -1);
            did = true;
        }
        else if (draft.Step == 2 && now.keyCode is KeyCode.LeftArrow or KeyCode.RightArrow) did = planning.Turn(now.keyCode == KeyCode.LeftArrow ? -1 : 1);
        else if (draft.Step == 3 && now.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
        {
            PlanOther(planning);
            did = true;
        }
        if (did) now.Use();
    }

    // ===== What the steps of every kind share =====

    /// <summary>How many of each load the board's pads hold, of those <paramref name="counts"/> takes.</summary>
    Dictionary<ThingDef, int> Loaded(System.Func<LaunchBoardPad, bool> counts)
    {
        var loaded = new Dictionary<ThingDef, int>();
        foreach (LaunchBoardPad pad in board.All)
            if (pad.Point.Held is { } held && counts(pad)) loaded[held] = loaded.TryGetValue(held, out int count) ? count + 1 : 1;
        return loaded;
    }

    /// <summary>The list of what may go: what is loaded first, each with how many are, the rest greyed; <paramref name="figure"/> gives a column between, such as how
    /// far a missile reaches.</summary>
    void DrawLoads(Rect rect, List<ThingDef> kinds, Dictionary<ThingDef, int> loaded, ThingDef? chosenLoad, System.Action<ThingDef> choose, System.Func<ThingDef, string>? figure = null)
    {
        kinds = kinds.OrderByDescending(loaded.ContainsKey).ThenBy(static kind => kind.label).ToList();
        Rect view = listScroll.Begin(rect);
        for (int i = 0; i < kinds.Count; i++)
        {
            ThingDef kind = kinds[i];
            var row = new Rect(0f, i * 26f, view.width, 24f);
            if (!listScroll.InView(row.y, 26f)) continue;
            bool has = loaded.TryGetValue(kind, out int count);
            float name = row.width * (figure == null ? 0.55f : 0.45f), after = row.x + 30f + name + (figure == null ? 0f : row.width * 0.25f);
            KitRows.Row(row, i, selected: chosenLoad == kind);
            Widgets.DrawTextureFitted(new Rect(row.x + 4f, row.y + 2f, 20f, 20f), kind.uiIcon, 1f);
            if (figure != null) TooltipHandler.TipRegion(row, kind.description);
            using (new TextBlock(has ? Color.white : KitColours.Dim))
            {
                Widgets.Label(new Rect(row.x + 30f, row.y + 2f, name, 22f), kind.LabelCap.Resolve().Truncate(name));
                if (figure != null) Widgets.Label(new Rect(row.x + 30f + name, row.y + 2f, row.width * 0.25f, 22f), figure(kind));
                Widgets.Label(new Rect(after, row.y + 2f, row.xMax - after - 4f, 22f),
                    (has ? "PhobosLaunchCtl_Loaded".Translate(count.Named("COUNT")) : "PhobosLaunchCtl_NoneLoaded".Translate()).Resolve());
            }
            if (Widgets.ButtonInvisible(row)) choose(kind);
        }
        listScroll.End(kinds.Count * 26f);
    }

    /// <summary>When it launches, with a button each way. Returns its height.</summary>
    static float DrawTimeRow(Rect rect, float hoursAway, System.Action<int> shift)
    {
        Widgets.Label(new Rect(rect.x, rect.y + 3f, 200f, 24f), hoursAway < 0.05f ? "PhobosSatPlan_TrialLaunchNow".Translate()
            : "PhobosSatPlan_TrialLaunchIn".Translate(hoursAway.ToString("0.#").Named("HOURS")));
        if (Widgets.ButtonText(new Rect(rect.x + 204f, rect.y, 32f, KitViews.Height), "-")) shift(-1);
        if (Widgets.ButtonText(new Rect(rect.x + 240f, rect.y, 32f, KitViews.Height), "+")) shift(1);
        return KitViews.Height;
    }

    /// <summary>How long it may wait past its time; <paramref name="tip"/> where a kind waits for something of its own. Returns its height.</summary>
    float DrawHoldRow(Rect rect, string? tip, int least = 0)
    {
        Widgets.Label(new Rect(rect.x, rect.y + 3f, 200f, 24f), "PhobosLaunchCtl_HoldLabel".Translate());
        var limit = new Rect(rect.x + 204f, rect.y, 120f, KitViews.Height);
        if (tip != null) TooltipHandler.TipRegion(limit, tip);
        else LaunchTerms.TipOn(limit, LaunchTerms.HoldWord);
        if (Widgets.ButtonText(limit, HoldWords(Mathf.Max(draft.HoldHours, least)))) OfferLimits(hours => draft.HoldHours = hours, least);
        return KitViews.Height;
    }

    /// <summary>The switch for whether it launches without the player; true when pressed.</summary>
    static bool OrderSwitch(Rect rect, bool on, bool strike)
    {
        if (!strike) LaunchTerms.TipOn(rect, LaunchTerms.OrderWord);
        return KitRows.Switch(rect, OrderWords(strike), on, strike ? "PhobosLaunchCtl_StrikeOrderTip".Translate().Resolve() : null);
    }

    readonly List<float> wides = new();
    readonly List<Rect> flowed = new();

    /// <summary>Places buttons as wide as <see cref="wides"/> says from left to right, on to a further line where one is full, into <see cref="flowed"/>. Returns how
    /// tall they are together.</summary>
    float Flow(float left, float top, float width)
    {
        flowed.Clear();
        float x = left, y = top;
        foreach (float wide in wides)
        {
            if (x > left && x + wide > left + width) (x, y) = (left, y + KitViews.Height + KitViews.Gap);
            flowed.Add(new Rect(x, y, wide, KitViews.Height));
            x += wide + KitViews.Gap;
        }
        return y + KitViews.Height - top;
    }
}
