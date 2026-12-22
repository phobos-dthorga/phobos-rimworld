using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A strike in launch control (slice lc-s6 of docs/development/launch-control.md, LC23, Radio 0.539.0): the same four steps as a satellite, with a missile,
/// a target picked on either map, its reach ring, flight time and the warning the target's radar would have, and a time; and the buttons of a planned
/// strike once chosen. Presentation only: <see cref="StrikeTrial"/> works the sums, and planning one is one call.
/// </summary>
public sealed partial class Window_LaunchControl
{
    /// <summary>Whether the steps plan a strike rather than a satellite.</summary>
    bool forStrike;

    /// <summary>The strike being planned, or null until its steps are opened.</summary>
    public StrikeTrial? Strike { get; private set; }

    /// <summary>The strike to draw on the globe: the one being planned, while its steps are what is shown.</summary>
    public StrikeTrial? StrikeShown => forStrike && KitViews.Chosen(ViewStrip, Views) == "plan" ? Strike : null;

    /// <summary>The mission chosen on the timeline or the board.</summary>
    public PhobosMission? Chosen => chosen;

    static string OrderWords(bool strike) => (strike ? "PhobosLaunchCtl_StrikeOrder" : "PhobosSatPlan_Order").Translate().Resolve();
    static string OrderTip(bool strike) => (strike ? "PhobosLaunchCtl_StrikeOrderTip" : "PhobosSatPlan_OrderTip").Translate().Resolve();

    // ===== A planned strike, chosen =====

    static string StrikeLine(PhobosStrikeMission strike, long now)
    {
        float hours = (strike.tick - now) / (float)GenDate.TicksPerHour;
        NamedArgument goes = SiloLines.Goes(strike).CapitalizeFirst().Named("STRIKE"), from = strike.Place.Named("PLACE");
        return (strike.heldSince >= 0
            ? "PhobosLaunchCtl_StrikeLineHeld".Translate(goes, from, Mathf.Max(0f, strike.kind!.Worker.HoldHours(strike) + hours).ToString("0.#").Named("HOURS"))
            : "PhobosLaunchCtl_StrikeLine".Translate(goes, from, hours.ToString("0.#").Named("HOURS"))).Resolve();
    }

    /// <summary>Which silo it goes from, and agreeing to a war it would start since it was planned.</summary>
    void DrawChosenStrike(PhobosStrikeMission strike, float x, float y)
    {
        List<IPhobosLaunchPoint> there = strike.home?.Map is { } map ? LaunchPoints.On(map).Where(point => strike.kind!.Worker.Serves(strike, point)).OrderBy(static point => point.PadNumber).ToList() : new();
        string which = there.FirstOrDefault(strike.IsPinned) is { } only ? "PhobosSatPlan_OnlySilo".Translate(only.PadName.Named("SILO")).Resolve() : "PhobosSatPlan_AnySilo".Translate().Resolve();
        var silo = new Rect(x, y, 140f, 20f);
        TooltipHandler.TipRegion(silo, which + "\n\n" + "PhobosLaunchCtl_StrikeSiloTip".Translate());
        if (Widgets.ButtonText(silo, which.Truncate(130f)))
        {
            var options = new List<FloatMenuOption> { new("PhobosSatPlan_AnySilo".Translate(), () => Keep(null)) };
            options.AddRange(there.Select(point => new FloatMenuOption(BayRow(point), () => Keep(point))));
            Find.WindowStack.Add(new FloatMenu(options));
        }
        if (strike.warAccepted || MissileOrders.WouldStartWar(PhobosLaunchLoadExtension.Of(strike.item), strike.target) is not { } faction) return;
        var agree = new Rect(x + 144f, y, 110f, 20f);
        TooltipHandler.TipRegion(agree, "PhobosLaunchBay_StartsWar".Translate(faction.Name.Named("FACTION")));
        if (Widgets.ButtonText(agree, "PhobosLaunchCtl_StrikeAnyway".Translate().Truncate(100f))) AskWar(faction, () =>
        {
            strike.warAccepted = true;
            board.Stale();
        });

        void Keep(IPhobosLaunchPoint? point)
        {
            WorldComponent_PhobosMissions.Current?.Pin(strike, point);
            board.Stale();
        }
    }

    static void AskWar(Faction faction, System.Action agreed) =>
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosLaunchCtl_WarAsk".Translate(faction.Name.Named("FACTION")), agreed, destructive: true));

    /// <summary>A strike silo's row in a menu: its name, what it holds, and why it cannot launch now.</summary>
    static string BayRow(IPhobosLaunchPoint point)
    {
        string row = point.PadName.CapitalizeFirst() + ": " + (point.Held?.label ?? "PhobosLaunchCtl_Empty".Translate().Resolve());
        return LaunchPoints.Why(point) is { } why ? (row + ". " + why).Colorize(ColoredText.SubtleGrayColor) : row;
    }

    // ===== Planning one, in four steps =====

    /// <summary>A satellite or a strike, at the head of the first step; how tall it is.</summary>
    float DrawKindChoice(Rect rect)
    {
        var satellite = new Rect(rect.x, rect.y, 140f, 24f);
        var strike = new Rect(satellite.xMax + 6f, rect.y, 140f, 24f);
        if (KitRows.Toggle(satellite, "PhobosLaunchCtl_ForSatellite".Translate(), !forStrike)) forStrike = false;
        if (Strike == null && !StrikeTrial.Silos().Any()) KitRows.Unusable(strike, "PhobosLaunchCtl_ForStrike".Translate(), "PhobosLaunchCtl_NoStrikeSilo".Translate());
        else if (KitRows.Toggle(strike, "PhobosLaunchCtl_ForStrike".Translate(), forStrike)) forStrike = true;
        if (forStrike) Strike ??= StrikeTrial.New();
        if (Strike == null) forStrike = false;
        return 30f;
    }

    void DrawStrikeStep(Rect rect)
    {
        // Its last silo may have gone while a later step was shown.
        if ((Strike ??= StrikeTrial.New()) is not { } strike)
        {
            forStrike = false;
            return;
        }
        switch (step)
        {
            case 0: KitText.Quiet(rect, "PhobosLaunchCtl_StrikeNote".Translate(TwoKeys.NeededPlanned.Named("KEYS"))); break;
            case 1: DrawMissiles(rect, strike); break;
            case 2: DrawTarget(rect, strike); break;
            default: DrawStrikeWhen(rect, strike); break;
        }
    }

    /// <summary>The strike's keys: up and down move the time in Where to and When, Enter in When plans.</summary>
    void StrikeKeys(Event now)
    {
        if (Strike is not { } strike || step < 2) return;
        if (now.keyCode is KeyCode.UpArrow or KeyCode.DownArrow)
        {
            strike.Shift(now.keyCode == KeyCode.UpArrow ? 1 : -1);
            now.Use();
        }
        else if (step == 3 && now.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
        {
            PlanStrike(strike);
            now.Use();
        }
    }

    void DrawMissiles(Rect rect, StrikeTrial strike)
    {
        float y = rect.y + KitText.Quiet(new Rect(rect.x, rect.y, rect.width, 60f), "PhobosLaunchCtl_StrikeWhatNote".Translate()) + 4f;
        var loaded = new Dictionary<ThingDef, int>();
        foreach (LaunchBoardPad pad in board.All)
            if (pad.Point is IPhobosStrikePoint && pad.Point.Owner.Map == strike.Home && pad.Point.Held is { } held) loaded[held] = loaded.TryGetValue(held, out int count) ? count + 1 : 1;
        List<ThingDef> kinds = StrikeTrial.Loads().OrderByDescending(loaded.ContainsKey).ThenBy(static kind => kind.label).ToList();
        float bottom = rect.yMax - 40f;
        Rect view = listScroll.Begin(new Rect(rect.x, y, rect.width, bottom - y));
        for (int i = 0; i < kinds.Count; i++)
        {
            ThingDef kind = kinds[i];
            var row = new Rect(0f, i * 26f, view.width, 24f);
            if (!listScroll.InView(row.y, 26f)) continue;
            bool has = loaded.TryGetValue(kind, out int count);
            KitRows.Row(row, i, selected: strike.Load == kind);
            Widgets.DrawTextureFitted(new Rect(row.x + 4f, row.y + 2f, 20f, 20f), kind.uiIcon, 1f);
            TooltipHandler.TipRegion(row, kind.description);
            using (new TextBlock(has ? Color.white : KitColours.Dim))
            {
                Widgets.Label(new Rect(row.x + 30f, row.y + 2f, row.width * 0.45f, 22f), kind.LabelCap.Resolve().Truncate(row.width * 0.45f));
                Widgets.Label(new Rect(row.x + 30f + row.width * 0.45f, row.y + 2f, row.width * 0.25f, 22f), "PhobosLaunchCtl_Km".Translate(PhobosLaunchLoadExtension.Of(kind)!.reachKm.ToString("#,0").Named("KM")));
                Widgets.Label(new Rect(row.x + 30f + row.width * 0.70f, row.y + 2f, row.width * 0.30f - 34f, 22f),
                    (has ? "PhobosLaunchCtl_Loaded".Translate(count.Named("COUNT")) : "PhobosLaunchCtl_NoneLoaded".Translate()).Resolve());
            }
            if (Widgets.ButtonInvisible(row)) strike.SetLoad(kind);
        }
        listScroll.End(kinds.Count * 26f);
        string from = "PhobosSatPlan_TrialSilo".Translate((strike.Only is { } only ? only.PadName : SiloLines.AnyAt(strike.Home)).Named("PLACE")).Resolve();
        var button = new Rect(rect.x, bottom + 6f, 240f, 26f);
        TooltipHandler.TipRegion(button, from);
        if (!Widgets.ButtonText(button, from.Truncate(230f))) return;
        var options = new List<FloatMenuOption>();
        foreach (IGrouping<Map, IPhobosStrikePoint> home in StrikeTrial.Silos().GroupBy(static point => point.Owner.Map))
        {
            Map map = home.Key;
            options.Add(new FloatMenuOption(SiloLines.AnyAt(map).CapitalizeFirst(), () => strike.SetFrom(map, null)));
            foreach (IPhobosStrikePoint point in home) options.Add(new FloatMenuOption(BayRow(point), () => strike.SetFrom(map, point)));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    void DrawTarget(Rect rect, StrikeTrial strike)
    {
        float y = rect.y;
        string at = strike.Target.Valid ? "PhobosLaunchCtl_StrikeAt".Translate(strike.TargetName.Named("TARGET")).Resolve() : "PhobosLaunchCtl_StrikePick".Translate().Resolve();
        Widgets.Label(new Rect(rect.x, y + 3f, rect.width - 190f, 24f), at.Truncate(rect.width - 190f));
        if (Widgets.ButtonText(new Rect(rect.xMax - 180f, y, 180f, 24f), "PhobosLaunchCtl_StrikeOnGlobe".Translate()))
            MissileOrders.Pick(() => strike.Home.Tile, () => PhobosLaunchLoadExtension.Of(strike.Load), strike.SetTarget, closeWorldTab: false);
        y += 28f;
        if (strike.Refusal is { } why)
        {
            KitButtons.Reason(new Rect(rect.x, y, rect.width, 24f), why);
            y += 26f;
        }
        else if (strike.Target.Valid)
        {
            Widgets.Label(new Rect(rect.x, y, rect.width, 22f), Flight(strike).Truncate(rect.width));
            y += 22f;
            string warning = Warning(strike);
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(new Rect(rect.x, y, rect.width, 22f), warning.Truncate(rect.width));
            TooltipHandler.TipRegion(new Rect(rect.x, y, rect.width, 22f), warning + "\n\n" + "PhobosLaunchCtl_WarningTip".Translate());
            y += 24f;
            y += DrawWar(new Rect(rect.x, y, rect.width, 24f), strike);
        }
        if (rect.yMax - y < 80f) return;
        KitMap map = FlatMap;
        map.Show(new[] { strike.Home.Tile });
        (IReadOnlyList<KitGlobeLine> lines, IReadOnlyList<KitGlobeMark> marks) = LaunchControlMarks.ForStrike(strike);
        map.Draw(new Rect(rect.x, y, rect.width, Mathf.Min(rect.yMax - y, rect.width / 2f + KitMap.FootHigh)), (inside, click) =>
        {
            map.Lines(lines, inside);
            if (map.Marks(marks, inside, click) is not { } mark) return false;
            if (mark.Tile != strike.Home.Tile) strike.SetTarget(mark.Tile);
            return true;
        });
    }

    static string Flight(StrikeTrial strike) => "PhobosLaunchCtl_StrikeFlight".Translate(strike.Km.ToString("#,0").Named("KM"), strike.FlightTicks.ToStringTicksToPeriod().Named("TIME")).Resolve();

    static string Warning(StrikeTrial strike) => strike.WarningTicks is not { } ticks ? "PhobosLaunchCtl_WarningNone".Translate().Resolve()
        : ticks <= 0 ? "PhobosLaunchCtl_WarningNever".Translate().Resolve()
        : "PhobosLaunchCtl_Warning".Translate((ticks / BallisticRule.TicksPerMinute).ToString("0.#").Named("MINUTES")).Resolve();

    /// <summary>That it would start a war, where it would; how tall it is.</summary>
    static float DrawWar(Rect rect, StrikeTrial strike)
    {
        if (strike.StartsWarWith is not { } faction) return 0f;
        KitButtons.Reason(rect, "PhobosLaunchBay_StartsWar".Translate(faction.Name.Named("FACTION")).Resolve());
        return rect.height + 2f;
    }

    void DrawStrikeWhen(Rect rect, StrikeTrial strike)
    {
        float y = rect.y;
        if (!strike.Aimed)
        {
            KitText.Empty(new Rect(rect.x, y, rect.width, 60f), strike.Refusal ?? "PhobosLaunchCtl_StrikePickFirst".Translate().Resolve());
            return;
        }
        Widgets.Label(new Rect(rect.x, y, rect.width, 24f), "PhobosLaunchCtl_StrikeAt".Translate(strike.TargetName.Named("TARGET")).Resolve().Truncate(rect.width));
        y += 28f;
        Widgets.Label(new Rect(rect.x, y + 3f, 200f, 24f), strike.HoursAway < 0.05f ? "PhobosSatPlan_TrialLaunchNow".Translate()
            : "PhobosSatPlan_TrialLaunchIn".Translate(strike.HoursAway.ToString("0").Named("HOURS")));
        if (Widgets.ButtonText(new Rect(rect.x + 204f, y, 32f, 24f), "-")) strike.Shift(-1);
        if (Widgets.ButtonText(new Rect(rect.x + 240f, y, 32f, 24f), "+")) strike.Shift(1);
        // The hour at home it launches, and lands if the keys are turned at once.
        float east = Find.WorldGrid.LongLatOf(strike.Home.Tile).x;
        long launch = System.Math.Max(strike.LaunchTick, Find.TickManager.TicksAbs);
        using (new TextBlock(KitColours.Quiet))
            Widgets.Label(new Rect(rect.x + 280f, y + 3f, rect.width - 280f, 24f), "PhobosLaunchCtl_StrikeHours".Translate(GenDate.HourOfDay(launch, east).Named("HOUR"),
                GenDate.HourOfDay(launch + strike.FlightTicks, east).Named("LANDS")));
        y += 32f;
        Widgets.Label(new Rect(rect.x, y + 3f, 200f, 24f), "PhobosLaunchCtl_HoldLabel".Translate());
        var limit = new Rect(rect.x + 204f, y, 120f, 24f);
        TooltipHandler.TipRegion(limit, "PhobosLaunchCtl_StrikeHoldTip".Translate());
        int least = PhobosMissionKindDefOf.PhobosMission_Strike.Worker.LeastHoldHours, hold = Mathf.Max(holdHours, least);
        if (Widgets.ButtonText(limit, HoldWords(hold))) OfferLimits(hours => holdHours = hours, least);
        y += 32f;
        if (KitRows.Switch(new Rect(rect.x, y, 200f, 24f), OrderWords(true), order, OrderTip(true))) order = !order;
        y += 30f;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 60f), "PhobosLaunchCtl_StrikeKeys".Translate(TwoKeys.NeededPlanned.Named("KEYS"))) + 4f;
        y += DrawWar(new Rect(rect.x, y, rect.width, 24f), strike);
        if (Widgets.ButtonText(new Rect(rect.x, y, 200f, 30f), "PhobosLaunchCtl_PlanIt".Translate())) PlanStrike(strike);
    }

    /// <summary>Plans the strike as it stands, once the player has agreed to a war it would start.</summary>
    void PlanStrike(StrikeTrial strike)
    {
        if (!strike.Aimed) return;
        if (strike.StartsWarWith is { } faction) AskWar(faction, Do);
        else Do();

        void Do()
        {
            if (strike.Plan(Mathf.Max(holdHours, PhobosMissionKindDefOf.PhobosMission_Strike.Worker.LeastHoldHours), order) is not { } mission) return;
            Messages.Message("PhobosLaunchCtl_StrikePlanned".Translate(mission.TargetName.Named("TARGET")), MessageTypeDefOf.TaskCompletion, false);
            chosen = mission;
            timeline.Stale();
            board.Stale();
        }
    }
}
