using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Power;
using Phobos.Radio.UI;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Packed generators left at a relay mast or a radar site by a caravan, and taken back (Radio 0.488.0; docs/development/rtg-carried.md, step 7). The
/// radar sites had these buttons alone since Radio 0.200.0; every mast has them now, and the place says what its generators do
/// (<see cref="WorldObject_PhobosRelayMast.GeneratorButtonDesc"/>): a radar site runs on them, a mast's relay radios run their amplifiers.
/// <para>Cost: nothing each tick; a mast's generators are read when a call works out its route, as its radios are.</para>
/// </summary>
public static class MastGenerators
{
    /// <summary>The watts a packed generator gives now: ours by its age, another mod's by its Def.</summary>
    public static float WattsOf(Thing packed)
    {
        Thing inner = packed is MinifiedThing { InnerThing: { } inside } ? inside : packed;
        if (inner.TryGetComp<CompPhobosRadioisotope>() is { } ours) return ours.WattsNow;
        return Mathf.Max(0f, -(inner.def.GetCompProperties<CompProperties_Power>()?.PowerConsumption ?? 0f));
    }

    static string Label(Thing packed) => PackedThings.CountsAs(packed)!.LabelCap + " (" + WattsOf(packed).ToString("0") + " W)";

    static List<Thing> Carried(Caravan caravan, WorldObject_PhobosRelayMast mast) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(mast.TakesGenerator).ToList();

    static void SetUp(WorldObject_PhobosRelayMast mast, IEnumerable<Thing> packs)
    {
        int count = 0;
        foreach (Thing packed in packs.ToList())
        {
            if (mast.GeneratorRoom <= 0) break;
            Thing one = packed.SplitOff(1);
            one.holdingOwner?.Remove(one);
            mast.AddGenerator(one);
            count++;
        }
        if (count == 0) return;
        Messages.Message("PhobosRadarSite_GeneratorsSet".Translate(count.Named("COUNT"), mast.Label.Named("SITE"), mast.GeneratorWatts.ToString("0").Named("WATTS")), mast,
            MessageTypeDefOf.TaskCompletion, historical: false);
        mast.NoteGeneratorsSet();
    }

    static void TakeBack(Caravan caravan, WorldObject_PhobosRelayMast mast, Thing packed)
    {
        if (mast.TakeGenerator(packed) is not { } taken) return;
        CaravanInventoryUtility.GiveThing(caravan, taken);
        Messages.Message("PhobosRadarSite_GeneratorTaken".Translate(Label(taken).Named("GENERATOR"), mast.Label.Named("SITE")), caravan, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>The buttons a caravan of the colony's has at a mast or a radar site: leave a generator, and take one back while any is there.</summary>
    public static IEnumerable<Gizmo> ForMast(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        if (!caravan.IsPlayerControlled) yield break;
        List<Thing> packs = Carried(caravan, mast);
        var set = new Command_Action
        {
            defaultLabel = "PhobosRadarSite_SetGenerator".Translate(),
            defaultDesc = mast.GeneratorButtonDesc,
            icon = RadarSiteTextures.Generator,
            action = () =>
            {
                var options = packs.GroupBy(Label).Select(kind => new FloatMenuOption(kind.Key, () => SetUp(mast, kind.Take(1)))).ToList();
                if (packs.Count > 1) options.Insert(0, new FloatMenuOption("PhobosRadarSite_AllGenerators".Translate(packs.Count.Named("COUNT")), () => SetUp(mast, packs)));
                if (options.Count == 1) options[0].action();
                else Find.WindowStack.Add(new FloatMenu(options));
            },
        };
        if (mast.GeneratorRoom <= 0) set.Disable("PhobosRadarSite_NoRoom".Translate(mast.MostGenerators.Named("COUNT")));
        else if (packs.Count == 0) set.Disable("PhobosRadarSite_NoneCarried".Translate());
        yield return set;
        if (mast.PackedGenerators.Count == 0) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadarSite_TakeGenerator".Translate(),
            defaultDesc = "PhobosRadarSite_TakeGeneratorDesc".Translate(mast.Label.Named("SITE")),
            icon = RadarSiteTextures.TakeGenerator,
            action = () => Find.WindowStack.Add(new FloatMenu(mast.PackedGenerators.GroupBy(Label)
                .Select(kind => new FloatMenuOption(kind.Key, () => TakeBack(caravan, mast, kind.First()))).ToList())),
        };
    }

    // ---- A weather station (RC10) ----

    static RadioRulesDef Rules => RadioRulesDef.Current;

    static string CostText() => Rules.mastWeatherStationCosts.Select(static line => line.Summary).ToCommaList(useAnd: true);

    /// <summary>Why a caravan cannot fit a weather station to this mast now, or null.</summary>
    public static string? WeatherRefusal(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        if (mast.WeatherStation) return "PhobosRadio_MastWeatherFittedAlready".Translate().Resolve();
        return Rules.mastWeatherStationCosts.Any(line => Stacks.Count(CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == line.thingDef)) < line.count)
            ? "PhobosRadio_DataRelayShort".Translate(CostText().Named("COST")).Resolve() : null;
    }

    static void FitWeather(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        if (WeatherRefusal(caravan, mast) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        foreach (ThingDefCountClass line in Rules.mastWeatherStationCosts)
            Stacks.Spend(CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == line.thingDef), line.count);
        mast.FitWeatherStation();
        Messages.Message("PhobosRadio_MastWeatherFitted".Translate(mast.LabelCap.Named("MAST")), mast, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>The button to fit a weather station, at a mast that is not a radar site; once fitted it stays, greyed out, saying so.</summary>
    public static IEnumerable<Gizmo> WeatherButton(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        if (!caravan.IsPlayerControlled || mast is WorldObject_PhobosRadarSite) yield break;
        var fit = new Command_Action
        {
            defaultLabel = "PhobosRadio_MastWeatherFit".Translate(),
            defaultDesc = "PhobosRadio_MastWeatherFitDesc".Translate(mast.LabelCap.Named("MAST"), CostText().Named("COST"), Rules.mastWeatherStationWatts.ToString("0").Named("WATTS")),
            icon = Phobos.Framework.Kit.KitIcons.Get("Phobos/Radio/World/RelayMast"),
            action = () => FitWeather(caravan, mast),
        };
        if (WeatherRefusal(caravan, mast) is { } why) fit.Disable(why);
        yield return fit;
    }

    /// <summary>The mast's line about its weather station once it has one.</summary>
    public static string? WeatherLine(WorldObject_PhobosRelayMast mast) => !mast.WeatherStation ? null
        : (mast.WeatherStationRuns ? "PhobosRadio_MastWeatherLine" : "PhobosRadio_MastWeatherNoPower").Translate(Rules.mastWeatherStationWatts.ToString("0").Named("WATTS")).Resolve();

    /// <summary>A mast's line about its generators while it has any; a radar site tells its power its own way.</summary>
    public static string? Line(WorldObject_PhobosRelayMast mast)
    {
        if (mast.PackedGenerators.Count == 0 || mast is WorldObject_PhobosRadarSite) return null;
        string watts = mast.GeneratorWatts.ToString("0");
        if (!mast.SecondRadio) return "PhobosRadio_MastGeneratorOneRadio".Translate(watts.Named("WATTS")).Resolve();
        float need = mast.AmplifierWattsNeeded;
        float made = need <= 0f ? 1f : Mathf.Clamp01(mast.AmplifierWatts / need);
        return "PhobosRadio_MastGeneratorAmplified".Translate(watts.Named("WATTS"), mast.AmplifierWattsNeeded.ToString("0").Named("NEED"), made.ToStringPercent().Named("SHARE")).Resolve();
    }
}
