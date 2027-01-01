using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.PowerLines;
using Phobos.Industry.OwnHalls;
using Phobos.Industry.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.ScaleUp;

/// <summary>A line of the window: what it is, its figure in words, and whether it is one to mind.</summary>
public sealed record PlansLine(string Label, string Figure, bool Mind = false);

/// <summary>What the window shows for one size: words only, so it can be drawn without a game.</summary>
/// <param name="Heats">Size costs it something, so extra cooling can be asked for.</param>
public sealed record PlansShown(string Size, IReadOnlyList<PlansLine> Works, IReadOnlyList<PlansLine> Market, string Sum, bool Heats);

/// <summary>What is said of plans and of the works they would make (D'thorga Industry 0.30.0; scale-up.md, "Screens"). Words only.</summary>
static class PlansWords
{
    static string Count(double pieces) => pieces.ToString(pieces < 10.0 ? "0.##" : "#,0");

    static string Goods(IEnumerable<(ThingDef Thing, double PerDay)> goods) => goods.Select(static good => Count(good.PerDay) + " " + good.Thing.label).ToCommaList(useAnd: true) is { Length: > 0 } said ? said : "PhobosGreatWorks_Nothing".Translate().Resolve();

    static string Hours(float hours) => "PhobosGreatWorks_HoursADay".Translate(hours.ToString("0.#").Named("HOURS")).Resolve();

    static PlansLine Line(string key, string figure, bool mind = false) => new(key.Translate().Resolve(), figure, mind);

    /// <summary>What a works takes and makes in a day of full work: "40 quicklime a day, from 75 limestone chunks and 12 coal".</summary>
    public static string ADay(WorksDesign design) => "PhobosGreatWorks_ADay".Translate(Goods(design.Plans.makes.SelectMany(static good => good.picks).Select(pick => (pick.thing, design.Made(pick)))).Named("MADE"),
        Goods(design.Plans.takes.Where(static good => good.Usual != null).Select(good => (good.Usual!.thing, design.Taken(good, good.Usual)))).Named("GOODS")).Resolve();

    /// <summary>The pilot's year, as it was written down.</summary>
    public static List<PlansLine> Pilot(WorksPlans plans) => new()
    {
        Line("PhobosGreatWorks_LineDrawn", CompPhobosPlans.DrawnOn(plans)),
        Line("PhobosGreatWorks_LineWorked", "PhobosGreatWorks_WorkedShare".Translate(plans.worked.ToStringPercent().Named("SHARE")).Resolve()),
        Line("PhobosGreatWorks_LineTook", Goods(plans.takes.Where(static good => good.Usual != null).Select(static good => (good.Usual!.thing, (double)good.Usual.perDay)))),
        Line("PhobosGreatWorks_LineMade", Goods(plans.makes.SelectMany(static good => good.picks).Select(static pick => (pick.thing, (double)pick.perDay)))),
        Line("PhobosGreatWorks_LinePower", plans.watts > 0f ? LineText.Watts(plans.watts) : "PhobosGreatWorks_NoPower".Translate().Resolve()),
        Line("PhobosGreatWorks_LineHands", Hours(plans.hands)),
    };

    /// <summary>The works of a size, and what the towns near <paramref name="near"/> would make of it.</summary>
    public static PlansShown Shown(WorksDesign design, List<TradingTown>? near, string? noTowns, OwnHallFigures f)
    {
        WorksPlans plans = design.Plans;
        List<(ThingDef, double)> takes = plans.takes.Where(static good => good.Usual != null).Select(good => (good.Usual!.thing, design.Taken(good, good.Usual))).ToList();
        List<(ThingDef, double)> makes = plans.makes.SelectMany(static good => good.picks).Select(pick => (pick.thing, design.Made(pick))).ToList();
        string power = design.Watts > 0f ? LineText.Watts(design.Watts) : "PhobosGreatWorks_NoPower".Translate().Resolve();
        string people = (design.Hands == 1 ? "PhobosGreatWorks_OnePerson" : "PhobosGreatWorks_People").Translate(design.Hands.Named("COUNT")).Resolve(), cost = HallWords.Goods(design.Cost);
        var works = new List<PlansLine>
        {
            Line("PhobosGreatWorks_LineTakes", Goods(takes)),
            Line("PhobosGreatWorks_LineMakes", Goods(makes)),
            Line("PhobosGreatWorks_LinePower", power),
            Line("PhobosGreatWorks_LineHands", people),
        };
        if (design.GivesHeat) works.Add(design.Cooled ? Line("PhobosGreatWorks_LineHeat", "PhobosGreatWorks_HeatCooled".Translate().Resolve()) : Line("PhobosGreatWorks_LineHeat", "PhobosGreatWorks_HeatLost".Translate(((float)design.Lost).ToStringPercent("0.#").Named("SHARE")).Resolve(), mind: true));
        else if (design.Saved > 0.0005) works.Add(Line("PhobosGreatWorks_LineHeat", "PhobosGreatWorks_HeatSaved".Translate(((float)design.Saved).ToStringPercent("0.#").Named("SHARE")).Resolve()));
        if (design.Components > 0) works.Add(Line("PhobosGreatWorks_LineWear", "PhobosGreatWorks_WearEach".Translate(design.Components.Named("COUNT")).Resolve()));
        works.Add(Line("PhobosGreatWorks_LineCost", "PhobosGreatWorks_CostStages".Translate(cost.Named("COST"), ScaleUpRule.Stages.Named("STAGES"), design.StageDays.ToString("0").Named("DAYS")).Resolve()));

        double quadrum = GenDate.DaysPerQuadrum;
        ThingDef main = plans.Main!;
        double made = design.Made(plans.makes[0].picks[0]) * quadrum;
        var market = new List<PlansLine>
        {
            Line("PhobosGreatWorks_LineWorth", "PhobosGreatWorks_WorthEach".Translate(Count(makes.Sum(static one => one.Item2 * HallGoods.Worth(one.Item1)) * quadrum).Named("MADE"), Count(takes.Sum(static one => one.Item2 * HallGoods.Worth(one.Item1)) * quadrum).Named("TAKEN")).Resolve()),
        };
        if (noTowns != null) market.Add(Line("PhobosGreatWorks_LineTowns", noTowns));
        else if (near != null)
        {
            int wants = WorldObject_PhobosHall.Buyers(main, null, int.MaxValue / 4, 0.0, near, f).Sum(static deal => deal.Pieces);
            market.Add(Line("PhobosGreatWorks_LineTowns", "PhobosGreatWorks_TownsTake".Translate(near.Count.Named("TOWNS"), wants.ToString("#,0").Named("COUNT"), main.label.Named("WHAT"), Count(made).Named("MADE")).Resolve()));
            if (made > wants) market.Add(new PlansLine("", "PhobosGreatWorks_TooMuch".Translate().Resolve(), Mind: true));
        }
        string sum = "PhobosGreatWorks_Sum".Translate(design.Title.Named("TITLE"), Goods(makes).Named("MADE"), power.Named("POWER"), people.Named("PEOPLE"), cost.Named("COST"), ScaleUpRule.Stages.Named("STAGES")).Resolve();
        return new PlansShown(SizeText(design.Size), works, market, sum, design.GivesHeat);
    }

    public static string SizeText(int size) => "PhobosGreatWorks_Size".Translate(size.Named("SIZE")).Resolve();
}

/// <summary>
/// A roll of plans, read (D'thorga Industry 0.30.0; docs/development/world/scale-up.md, "Screens"): the pilot's year, a works of any size copied from it, and what the towns near by would make of that.
/// The left and right keys change the size. Cost: worked out as it opens and when the size or the cooling changes.
/// </summary>
public sealed class Dialog_PhobosPlans : KitDialog
{
    const float LabelWide = 130f, SizeWide = 130f, StepWide = 30f, LineGap = 3f, PartGap = 8f, SumGap = 6f, ControlHigh = 28f, BuildWide = 180f;

    readonly string title;
    readonly IReadOnlyList<PlansLine> pilot;
    readonly Func<int, bool, PlansShown> ask;
    readonly Func<string?>? refused;
    readonly Action<int, bool>? build;
    readonly KitScroll scroll = new();
    PlansShown shown;
    int step;
    bool cooled;

    /// <param name="caravan">Whoever carries them: a works can then be begun where it stands.</param>
    public Dialog_PhobosPlans(WorksPlans plans, PlanetTile at, Caravan? caravan = null) : this(plans.Name.CapitalizeFirst(), PlansWords.Pilot(plans), Asker(plans, at), 10,
        caravan == null || !WorksFounding.Possible ? null : () => WorksFounding.Refusal(caravan), caravan == null ? null : (size, cooled) => WorksFounding.Ask(caravan, new WorksDesign(plans, size, cooled))) { }

    /// <summary>For a picture of it with no game.</summary>
    /// <param name="refused">Why it cannot be built here, or null where it can; no button with nothing to ask.</param>
    public Dialog_PhobosPlans(string title, IReadOnlyList<PlansLine> pilot, Func<int, bool, PlansShown> ask, int size, Func<string?>? refused = null, Action<int, bool>? build = null)
    {
        (this.title, this.pilot, this.ask, this.refused, this.build) = (title, pilot, ask, refused, build);
        step = ScaleUpRule.Sizes.ToList().IndexOf(ScaleUpRule.Nearest(size));
        shown = ask(ScaleUpRule.Sizes[step], cooled);
    }

    static Func<int, bool, PlansShown> Asker(WorksPlans plans, PlanetTile at)
    {
        string? none = TownTrade.Refusal ?? (at.Valid ? null : "PhobosGreatWorks_NoTile".Translate().Resolve());
        List<TradingTown>? near = none == null ? TownTrade.Near(at) : null;
        OwnHallFigures f = HallFounding.Costs?.figures ?? new OwnHallFigures();
        if (Seen.Wants("industry.plans-read"))
            Seen.Note("industry.plans-read", null, plans.Name, null, new[] { new KeyValuePair<string, double>("towns", near?.Count ?? 0), new KeyValuePair<string, double>("tenfold", Worth(1000) / Math.Max(1f, Worth(100))) });
        return (size, cooled) => PlansWords.Shown(new WorksDesign(plans, size, cooled), near, none, f);

        float Worth(int size) => new WorksDesign(plans, size, cooled: false).Cost.Sum(static good => good.thingDef.BaseMarketValue * good.count);
    }

    protected override Vector2 WantedSize => new(680f, refused == null ? 800f : 840f);

    protected override string? Title => title;

    protected override string? GuideName => nameof(Dialog_PhobosPlans);

    void Turn(int to, bool cool)
    {
        to = Mathf.Clamp(to, 0, ScaleUpRule.Sizes.Count - 1);
        if (to == step && cool == cooled) return;
        (step, cooled) = (to, cool);
        shown = ask(ScaleUpRule.Sizes[step], cooled);
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode is KeyCode.LeftArrow or KeyCode.RightArrow)
        {
            Turn(step + (Event.current.keyCode == KeyCode.RightArrow ? 1 : -1), cooled);
            Event.current.Use();
        }
        float button = refused == null ? 0f : ControlHigh + SumGap, foot = Text.CalcHeight(shown.Sum, body.width) + SumGap * 2f + button;
        Rect view = scroll.Begin(new Rect(body.x, body.y, body.width, body.height - foot));
        float y = Part(0f, view.width, "PhobosGreatWorks_PartPilot", pilot);
        y = KitRows.SectionBar(new Rect(0f, y, view.width, KitRows.SectionHeight), null, "PhobosGreatWorks_PartWorks".Translate()) + LineGap;
        y = Controls(new Rect(0f, y, view.width, ControlHigh)) + LineGap;
        y = Lines(y, view.width, shown.Works) + PartGap;
        y = Part(y, view.width, "PhobosGreatWorks_PartMarket", shown.Market);
        scroll.End(y);
        Widgets.DrawLineHorizontal(body.x, body.yMax - foot + SumGap / 2f, body.width);
        Widgets.Label(new Rect(body.x, body.yMax - foot + SumGap, body.width, foot - SumGap - button), shown.Sum);
        if (refused != null && KitButtons.Act(new Rect(body.xMax - BuildWide, body.yMax - ControlHigh, BuildWide, ControlHigh), "PhobosGreatWorks_Build".Translate(), refused(), "PhobosGreatWorks_BuildTip".Translate())) build?.Invoke(ScaleUpRule.Sizes[step], cooled);
    }

    /// <summary>The size, smaller and larger beside a slider, and the extra cooling under it where it would do anything.</summary>
    float Controls(Rect row)
    {
        string tip = "PhobosGreatWorks_SizeTip".Translate().Resolve();
        KitText.Cut(new Rect(row.x, row.y, SizeWide, row.height), shown.Size);
        var less = new Rect(row.x + SizeWide, row.y, StepWide, row.height);
        var more = new Rect(row.xMax - StepWide, row.y, StepWide, row.height);
        int to = step;
        if (KitButtons.Act(less, "-", null, tip)) to--;
        if (KitButtons.Act(more, "+", null, tip)) to++;
        float slid = Widgets.HorizontalSlider(new Rect(less.xMax + 8f, row.y + 6f, more.x - less.xMax - 16f, 16f), step, 0f, ScaleUpRule.Sizes.Count - 1, middleAlignment: true, roundTo: 1f);
        if (to == step) to = Mathf.RoundToInt(slid);
        bool cool = cooled;
        float y = row.yMax + KitText.Quiet(new Rect(row.x, row.yMax, row.width, 0f), "PhobosGreatWorks_SizeKeys".Translate(), GameFont.Tiny);
        if (shown.Heats)
        {
            var tick = new Rect(row.x, y + 2f, row.width, 24f);
            Widgets.CheckboxLabeled(tick, "PhobosGreatWorks_Cooling".Translate(((float)new ScaleUpFigures().coolingCost).ToStringPercent().Named("SHARE")), ref cool);
            TooltipHandler.TipRegion(tick, "PhobosGreatWorks_CoolingTip".Translate());
            y = tick.yMax;
        }
        Turn(to, cool);
        return y;
    }

    static float Part(float y, float width, string heading, IReadOnlyList<PlansLine> lines) => Lines(KitRows.SectionBar(new Rect(0f, y, width, KitRows.SectionHeight), null, heading.Translate()) + LineGap, width, lines) + PartGap;

    static float Lines(float y, float width, IReadOnlyList<PlansLine> lines)
    {
        foreach (PlansLine line in lines)
        {
            float left = line.Label.Length == 0 ? 0f : LabelWide, high = Text.CalcHeight(line.Figure, width - left);
            if (left > 0f) KitText.Cut(new Rect(0f, y, LabelWide - 6f, Text.LineHeight), line.Label, colour: KitColours.Quiet);
            using (new TextBlock(line.Mind ? KitColours.Caution : Color.white)) Widgets.Label(new Rect(left, y, width - left, high), line.Figure);
            y += high + LineGap;
        }
        return y;
    }
}
