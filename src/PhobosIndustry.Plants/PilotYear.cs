using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Plants;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.Industry.OwnHalls;
using Phobos.Industry.Rules;
using Phobos.Industry.ScaleUp;
using RimWorld;
using Verse;

namespace Phobos.Industry.Pilots;

/// <summary>
/// A plant's working year turned into plans (D'thorga Industry 0.30.0; docs/development/world/scale-up.md, HM440 to HM442). The book counts kilograms of substances; a works far away is fed by caravans, so
/// each becomes the things people carry it as: those of the plant's own hatch, or of any plant's that carries the same substance. Water, and what the open air holds, are had anywhere and cost nothing.
/// </summary>
static class PilotYear
{
    static readonly ScaleUpFigures F = new();

    /// <summary>A substance that is this share of the air, by moles, is drawn from it.</summary>
    const double AirLeast = 1e-4;
    /// <summary>What it takes to boil a kilogram of water and heat it from cold, in kilowatt-hours: for a plant that is fed steam by pipe.</summary>
    const double SteamKilowattHours = 0.75;
    const string Water = "H2O";
    /// <summary>Less than this in a day is a trace: neither asked for nor sold, kilograms.</summary>
    const double Trace = 0.02;

    /// <summary>Whether a plant could ever have plans: it works, and gives goods people can carry.</summary>
    public static bool Could(CompPhobosPlant plant) => plant.Props.plant is { } blueprint && blueprint.plant.devices.Count > 0 && blueprint.hatches.Exists(static hatch => hatch.gives);

    /// <summary>How many quadrums count towards its working year.</summary>
    public static int Counted(CompPhobosPlant plant) => plant.Run is { } run ? ScaleUpRule.Counted(Hours(run.Book), F) : 0;
    public static int Wanted => F.workingQuadrums;

    static List<double> Hours(PlantBook book) => book.Pages.Select(static page => page.HoursOf(PlantCause.Working)).ToList();

    /// <summary>The plans of a plant's working year, or null with why there are none.</summary>
    public static WorksPlans? Plans(CompPhobosPlant plant, out string why)
    {
        why = "PhobosGreatWorks_DrawQuadrums".Translate(Counted(plant).Named("COUNT"), Wanted.Named("ALL")).Resolve();
        if (plant.Run is not { } run || plant.Props.plant is not { } blueprint) return null;
        IReadOnlyList<int> which = ScaleUpRule.Year(Hours(run.Book), F);
        if (which.Count == 0) return null;
        var year = new BookPage();
        foreach (int at in which) year.Add(run.Book.Pages[at]);
        double hours = year.AllHours(), days = hours / GenDate.HoursPerDay;

        // What came out first: what it is for decides which of its reactions counts.
        List<PlanGood> makes = Goods(year.Out, blueprint, gives: true, days, out _);
        foreach (PlanGood good in makes) good.picks.RemoveAll(static pick => pick.perDay * ScaleUpRule.LongestRun * ScaleUpRule.Sizes[0] < 1f);
        makes.RemoveAll(static good => good.picks.Count == 0);
        makes.SortByDescending(static good => good.picks[0].perDay * HallGoods.Worth(good.picks[0].thing));
        if (makes.Count == 0)
        {
            why = "PhobosGreatWorks_DrawNoGood".Translate().Resolve();
            return null;
        }
        List<string> main = Carries(makes[0].picks[0].thing, blueprint, gives: true);
        (Reaction? reaction, double heat) = Makes(run, main);
        HashSet<string> burnt = Burnt(blueprint, reaction);
        List<PlanGood> takes = Goods(year.In, blueprint, gives: false, days, out string? cannot, burnt);
        if (cannot != null)
        {
            why = "PhobosGreatWorks_DrawNoCarry".Translate(cannot.Named("GOOD")).Resolve();
            return null;
        }
        why = "";
        double steam = year.In.Sum(static one => PhobosSubstanceDef.FiguresOf(one.Key) is { formula: Water, phase: MatterPhase.Gas } ? one.Value * SteamKilowattHours : 0.0);
        // Heat that came by main it must make for itself, and it has the good of what its turbines made.
        double kilowatts = Math.Max(0.0, year.Power + year.FromMains + steam - year.MadePower) / hours;
        bool fire = blueprint.plant.devices.Exists(static device => device.kind == ProcessDeviceKind.Burner);
        return new WorksPlans
        {
            pilot = plant.PlainName, building = plant.parent.def, drawn = Find.TickManager.TicksAbs, worked = (float)(year.HoursOf(PlantCause.Working) / hours), takes = takes, makes = makes,
            watts = (float)PowerUnits.ToGameWatts(kilowatts * 1000.0), hands = (float)((year.HandHours + year.MendHours) / days), worn = (float)(year.Worn / days),
            heat = (float)heat, wantsHeat = heat < 0.0 || heat <= 0.0 && (fire || year.FromMains > 0.0), cost = Cost(plant),
        };
    }

    /// <summary>The substances a thing of the plant's stands for.</summary>
    static List<string> Carries(ThingDef thing, PhobosPlantDef blueprint, bool gives) => blueprint.hatches.Where(hatch => (hatch.gives || hatch.both) == gives && hatch.goods.Exists(good => good.thing == thing)).SelectMany(static hatch => hatch.with.Prepend(hatch.substance)).ToList();

    /// <summary>The reaction that makes what the plant is for, and the heat it gives for each kilogram of it, in megajoules; below 0 it takes heat. None where nothing is made anew, as in a still.</summary>
    static (Reaction?, double) Makes(PlantRun run, List<string> main)
    {
        Reaction? found = null;
        double heat = 0.0, most = 0.0;
        foreach (Reaction reaction in run.Plant.Reactions)
        {
            if (reaction.Nuclear != null) continue;
            double grams = reaction.Terms.Where(term => term.Count > 0.0 && main.Contains(reaction.Substances[term.Substance].Key)).Sum(term => term.Count * reaction.Substances[term.Substance].MolarMass);
            if (grams <= most) continue;
            // Joules a gram are kilojoules a kilogram.
            (found, most, heat) = (reaction, grams, -reaction.Heat(Substance.Standard) / grams / 1000.0);
        }
        return (found, heat);
    }

    /// <summary>What is only burnt: what its fires draw on, but for what its own goods are made from.</summary>
    static HashSet<string> Burnt(PhobosPlantDef blueprint, Reaction? makes)
    {
        var fires = new HashSet<string>(blueprint.plant.devices.Where(static device => device.kind == ProcessDeviceKind.Burner).Select(static device => device.from), StringComparer.Ordinal);
        var burnt = new HashSet<string>(blueprint.hatches.Where(hatch => !hatch.gives && fires.Contains(hatch.vessel)).SelectMany(static hatch => hatch.with.Prepend(hatch.substance)), StringComparer.Ordinal);
        if (makes != null) burnt.RemoveWhere(name => makes.Terms.Any(term => term.Count < 0.0 && makes.Substances[term.Substance].Key == name));
        return burnt;
    }

    static bool Free(string name) => PhobosSubstanceDef.FiguresOf(name) is { } figures && (figures.formula == Water || figures.phase == MatterPhase.Gas && figures.airShare > AirLeast);

    /// <summary>What passed the plant one way, as the things people carry.</summary>
    /// <param name="cannot">The first that no caravan can carry, in words.</param>
    static List<PlanGood> Goods(Dictionary<string, double> kilograms, PhobosPlantDef blueprint, bool gives, double days, out string? cannot, HashSet<string>? burnt = null)
    {
        cannot = null;
        var goods = new List<PlanGood>();
        var done = new HashSet<string>(StringComparer.Ordinal);
        IEnumerable<PlantHatch> own = blueprint.hatches.Where(hatch => hatch.both || hatch.gives == gives);
        foreach (KeyValuePair<string, double> one in kilograms.OrderByDescending(static one => one.Value))
        {
            if (done.Contains(one.Key) || one.Value / days < Trace || Free(one.Key)) continue;
            bool Has(PlantHatch hatch) => hatch.substance == one.Key || hatch.with.Contains(one.Key);
            PlantHatch? by = own.FirstOrDefault(Has) ?? DefDatabase<PhobosPlantDef>.AllDefsListForReading.SelectMany(static each => each.hatches).FirstOrDefault(Has);
            List<PlantGood> forms = by?.goods.Where(static good => good.thing != null && !good.startOff && good.Kilograms > 0.0).ToList() ?? new List<PlantGood>();
            if (forms.Count == 0)
            {
                done.Add(one.Key);
                cannot ??= DefDatabase<PhobosSubstanceDef>.GetNamedSilentFail(one.Key)?.label ?? one.Key;
                continue;
            }
            // One thing may stand for several substances: chemfuel is a light, a middle and a heavy cut.
            double all = 0.0;
            foreach (string name in by!.with.Prepend(by.substance))
                if (done.Add(name)) all += kilograms.GetValueOrDefault(name);
            goods.Add(new PlanGood(forms.Select(good => new PlanPick(good.thing!, all / good.Kilograms / days)), burnt?.Contains(one.Key) == true));
        }
        return goods;
    }

    /// <summary>What the pilot was built from, with every stage it was raised in and every upgrade it has: its figures are theirs too.</summary>
    static List<ThingDefCountClass> Cost(CompPhobosPlant plant)
    {
        ThingDef def = plant.parent.def;
        IEnumerable<ThingDefCountClass> cost = def.CostListAdjusted(plant.parent.Stuff);
        foreach (ThingDef frame in DefDatabase<ThingDef>.AllDefsListForReading)
            if (frame.GetModExtension<PhobosStagedBuildExtension>() is { } build && build.becomes == def) cost = cost.Concat(build.stages.SelectMany(static stage => stage.cost));
        if (plant.parent.TryGetComp<CompPhobosBuildingUpgrades>() is { } upgrades) cost = cost.Concat(upgrades.Fitted.SelectMany(static upgrade => upgrade.costList));
        return cost.Where(static one => one.thingDef != null && one.count > 0).GroupBy(static one => one.thingDef).Select(static same => new ThingDefCountClass(same.Key, same.Sum(static one => one.count))).ToList();
    }
}
