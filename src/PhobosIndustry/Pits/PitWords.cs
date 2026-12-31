using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.PowerLines;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>What is said of a pit (D'thorga Industry 0.12.0): figures in words, its lines and its page. Words only: nothing here changes a pit.</summary>
static class PitWords
{
    /// <summary>A weight in tonnes, or in kilograms below one.</summary>
    public static string Tonnes(double kilograms) => kilograms < 999.5 ? "PhobosPit_Kilograms".Translate(kilograms.ToString("0").Named("COUNT")).Resolve()
        : "PhobosPit_Tonnes".Translate((kilograms / 1000.0).ToString(kilograms < 99_950.0 ? "0.#" : "#,0").Named("COUNT")).Resolve();

    /// <summary>A good that is counted, by its name for many: "coal briquettes".</summary>
    public static string Many(ThingDef good) => Find.ActiveLanguageWorker.Pluralize(good.label);

    public static string Goods(IEnumerable<ThingDefCountClass> goods) => goods.Select(static one => one.count + " " + one.thingDef.label).ToCommaList(useAnd: true);

    /// <summary>How long the rest lasts at so much a day, in the game's own words for a time; "for ever" is never said: with nothing dug it says so.</summary>
    public static string Lasts(double left, double perDay) => PitRule.DaysLeft(left, perDay) is { } days
        ? ((int)System.Math.Min(int.MaxValue, days * GenDate.TicksPerDay)).ToStringTicksToPeriod(allowSeconds: false) : "PhobosPit_LastsUnknown".Translate().Resolve();

    /// <summary>What is left in the ground, and how long that lasts at the pace of late; nothing about time while nothing is dug.</summary>
    static string Ground(double left, double lately) => lately < 1.0 ? "PhobosPit_LineLeftOnly".Translate(Tonnes(left).Named("TONNES")).Resolve()
        : "PhobosPit_LineLeft".Translate(Tonnes(left).Named("TONNES"), Lasts(left, lately).Named("TIME")).Resolve();

    /// <summary>Whether a seam's coal can be pressed, as a sentence after another.</summary>
    public static string Pressing(bool presses) => " " + (presses ? "PhobosPit_Presses" : "PhobosPit_PressesNot").Translate().Resolve();

    public static void Letter(string label, TaggedString text, LetterDef kind, WorldObject about) => Find.LetterStack.ReceiveLetter(label.Translate(), text, kind, about);

    /// <summary>Why it digs nothing now, or null while it does.</summary>
    public static string? Idle(WorldObject_PhobosPit pit) => pit.Burning ? "PhobosPit_IdleBurning".Translate().Resolve()
        : pit.Left <= 0.0 ? "PhobosPit_IdleEnded".Translate().Resolve()
        : !pit.Digs ? "PhobosPit_IdleBuilding".Translate().Resolve()
        : pit.Store >= pit.Holds - 0.5 ? "PhobosPit_IdleFull".Translate().Resolve()
        : pit.OnlyCovering ? "PhobosPit_IdleCovering".Translate().Resolve()
        : pit.PerDayNow < 1.0 ? "PhobosPit_IdleNobody".Translate().Resolve() : null;

    static string Since(int? since) => since is not { } at ? "" : " " + (at < 0 ? "PhobosPit_NeverHeard".Translate() : "PhobosPit_AsOf".Translate((Find.TickManager.TicksGame - at).ToStringTicksToPeriod(allowSeconds: false).Named("AGO"))).Resolve();

    /// <summary>The short lines of its pane.</summary>
    public static IEnumerable<string> Lines(WorldObject_PhobosPit pit)
    {
        PitKnown known = pit.Known;
        (double store, double lately, int? since) = (known.Store, known.Lately, known.Since);
        string good = pit.Kind.good.label;
        if (pit.Holds > 0.0) yield return "PhobosPit_LineStore".Translate(Tonnes(store).Named("TONNES"), good.Named("WHAT"), Tonnes(pit.Holds).Named("MOST")).Resolve() + Since(since);
        foreach (string line in Beside(pit, known)) yield return line;
        if (pit.Burning) yield return Fire(pit);
        else if (pit.VeryDry) yield return "PhobosPit_LineDry".Translate().Resolve();
        // What it does now is for those who can hear of it.
        if (since == null) yield return Idle(pit) ?? "PhobosPit_LineDigs".Translate(Tonnes(pit.PerDayNow).Named("TONNES"), Tonnes(lately).Named("LATELY")).Resolve();
        yield return Ground(pit.Left, lately);
    }

    /// <summary>What stands beside it, a line each (0.13.0).</summary>
    static IEnumerable<string> Beside(WorldObject_PhobosPit pit, PitKnown known)
    {
        int? since = known.Since;
        if (pit.HasPress && pit.Press is { } press)
            yield return (pit.PressOff ? "PhobosPit_LinePressOff" : "PhobosPit_LinePress").Translate(Tonnes(known.Made).Named("TONNES"), Many(press.makes).Named("MADE"), Tonnes(press.holds).Named("MOST")).Resolve() + Since(since);
        if (pit.HasGas && pit.Gas is { } gas)
        {
            // Char only where some was ever made: a works that makes gas has none to speak of.
            if (pit.MakesChar || known.Charred >= 1.0) yield return "PhobosPit_LineChar".Translate(Tonnes(known.Charred).Named("TONNES"), gas.makes.label.Named("CHAR"), Tonnes(gas.holds).Named("MOST")).Resolve() + Since(since);
            if (since == null) yield return pit.GasIdle is { } idle ? "PhobosPit_LineGasIdle".Translate(idle.Named("WHY")).Resolve()
                : (pit.MakesChar ? "PhobosPit_LineGasChar" : "PhobosPit_LineGas").Translate(Percent(pit.Powered).Named("POWER")).Resolve();
            if (since == null && gas.gasLine != null) yield return "PhobosPit_LineGasHeld".Translate(pit.GasHeld.ToString("0").Named("HELD"), gas.gasHolds.ToString("0").Named("MOST"), pit.GasSentPerDay.ToString("0").Named("SENT")).Resolve();
        }
        if (pit.HasDredger && since == null && pit.Dredger is { } dredger)
            yield return pit.DredgerIdle is { } still ? "PhobosPit_LineDredgerIdle".Translate(still.Named("WHY")).Resolve()
                : "PhobosPit_LineDredger".Translate(dredger.crew.ToString("0").Named("CREW"), dredger.times.ToString("0.#").Named("TIMES"), Percent(pit.Powered).Named("POWER"), Percent(pit.Teeth).Named("TEETH")).Resolve();
        if (!pit.HasStation || since != null) yield break;
        yield return pit.StationOff ? "PhobosPit_LinePowerOff".Translate().Resolve()
            : pit.PowerWatts + pit.OwnWatts <= 0f ? "PhobosPit_LinePowerNone".Translate(pit.Kind.good.label.Named("WHAT")).Resolve()
            : (pit.OwnWatts > 0f ? "PhobosPit_LinePowerOwn" : "PhobosPit_LinePower").Translate(LineText.Watts(pit.PowerWatts + pit.OwnWatts).Named("WATTS"), LineText.Watts(pit.PowerSends).Named("SENT"), LineText.Watts(pit.OwnWatts).Named("OWN")).Resolve();
    }

    /// <summary>The parts of its page (docs/development/world/open-cut.md, "Its screens"): each a heading and its lines.</summary>
    public static PitPage Page(WorldObject_PhobosPit pit)
    {
        PitKnown known = pit.Known;
        (double store, double lately, int? since) = (known.Store, known.Lately, known.Since);
        PhobosPitExtension kind = pit.Kind;
        string good = kind.good.label;
        var parts = new List<PitPagePart>();
        string? stage = pit.Site == null ? null : pit.StageLine;
        var digging = new List<string>();
        if (since != null) digging.Add("PhobosPit_Silent".Translate(Goods(kind.radioCost).Named("COST")).Resolve());
        else digging.Add(Idle(pit) ?? "PhobosPit_PageNow".Translate(Tonnes(pit.PerDayNow).Named("TONNES")).Resolve());
        if (lately >= 1.0) digging.Add("PhobosPit_PageLately".Translate(Tonnes(lately).Named("TONNES")).Resolve() + Since(since));
        if (stage != null) digging.Add(stage);
        parts.Add(new PitPagePart("PhobosPit_PartDigging".Translate().Resolve(), digging));

        parts.Add(new PitPagePart("PhobosPit_PartStore".Translate().Resolve(), new List<string>
        {
            pit.Holds <= 0.0 ? "PhobosPit_PageNoStore".Translate().Resolve()
                : "PhobosPit_LineStore".Translate(Tonnes(store).Named("TONNES"), good.Named("WHAT"), Tonnes(pit.Holds).Named("MOST")).Resolve() + Since(since),
        }));

        List<string> beside = Beside(pit, known).ToList();
        if (beside.Count > 0) parts.Add(new PitPagePart("PhobosPit_PartBeside".Translate().Resolve(), beside));

        if (pit.CanBurn)
        {
            var bare = new List<string> { "PhobosPit_LineBare".Translate(Percent(pit.KnownBare).Named("BARE")).Resolve() + Since(since), "PhobosPit_LineOrder".Translate(Order(pit.Cover).Named("ORDER")).Resolve() };
            if (pit.Burning) bare.Insert(0, Fire(pit));
            else if (pit.VeryDry) bare.Insert(0, "PhobosPit_LineDry".Translate().Resolve());
            parts.Add(new PitPagePart("PhobosPit_PartBare".Translate().Resolve(), bare));
        }

        var hands = new List<string>
        {
            pit.Hired == 0 && pit.Wanted == 0 ? "PhobosPit_PageHiredNone".Translate(pit.Hireable.Named("MOST")).Resolve()
                : "PhobosPit_PageHired".Translate(pit.Hired.Named("COUNT"), pit.Wanted.Named("WANTED"), pit.Hireable.Named("MOST")).Resolve(),
        };
        if (pit.Wanted > 0 || pit.Purse > 0) hands.Add("PhobosPit_PagePurse".Translate(pit.Purse.Named("SILVER"), PurseLasts(pit).Named("TIME")).Resolve());
        if (pit.Lodgers.Count == 0) hands.Add("PhobosPit_PageNobodyLives".Translate().Resolve());
        else
        {
            hands.Add("PhobosPit_PageLives".Translate(pit.Lodgers.Count.Named("COUNT"), pit.Lodgers.Select(static pawn => pawn.LabelShortCap).ToCommaList(useAnd: true).Named("PEOPLE")).Resolve());
            hands.Add("PhobosPit_PageLarder".Translate(FoodDays(pit).ToString("0.#").Named("DAYS")).Resolve());
        }
        parts.Add(new PitPagePart("PhobosPit_PartHands".Translate().Resolve(), hands));

        parts.Add(new PitPagePart("PhobosPit_PartLeft".Translate().Resolve(), new List<string>
        {
            Ground(pit.Left, lately) + Pressing(pit.Presses),
        }));
        return new PitPage(pit.LabelCap, parts);
    }

    static string Fire(WorldObject_PhobosPit pit) => (pit.Water ? "PhobosPit_LineBurningWater" : "PhobosPit_LineBurning").Translate((pit.FireDays + 1).Named("DAY"), Days(pit.FireLeft).Named("TIME")).Resolve();

    public static string Percent(double share) => ((float)share).ToStringPercent("0");

    /// <summary>So many days, in the game's own words.</summary>
    public static string Days(double days) => Mathf.RoundToInt((float)(Math.Ceiling(days) * GenDate.TicksPerDay)).ToStringTicksToPeriod(allowSeconds: false);

    /// <summary>What the people do about bare faces, as a choice.</summary>
    public static string Order(PitCover order) => ("PhobosPit_Cover" + order).Translate().Resolve();

    public static float FoodDays(WorldObject_PhobosPit pit) => pit.EatsPerDay is > 0f and float eat ? pit.Larder / eat : 0f;

    static string PurseLasts(WorldObject_PhobosPit pit) => pit.Wanted <= 0 || pit.Kind.payPerDay <= 0f ? "PhobosPit_LastsUnknown".Translate().Resolve()
        : ((int)System.Math.Min(int.MaxValue, pit.Purse / (pit.Kind.payPerDay * (double)pit.Wanted) * GenDate.TicksPerDay)).ToStringTicksToPeriod(allowSeconds: false);
}

/// <summary>One part of a pit's page: its heading and its lines.</summary>
public sealed record PitPagePart(string Heading, IReadOnlyList<string> Lines);

/// <summary>A pit's page as it is drawn: words only, so it can be drawn without a game.</summary>
public sealed record PitPage(string Title, IReadOnlyList<PitPagePart> Parts);
