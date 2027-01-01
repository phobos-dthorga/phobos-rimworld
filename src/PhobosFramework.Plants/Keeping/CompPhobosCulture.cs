using System;
using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// On a works that keeps something alive in one of its vessels: which vessel, what it eats, and how little of that counts as hungry. What lives there is the vessel's
/// catalyst, so the reaction that needs it runs at its strength and no faster (<see cref="RateBasis.Catalyst"/>).
/// </summary>
public class CompProperties_PhobosCulture : CompProperties
{
    /// <summary>The vessel it lives in, and what it eats there.</summary>
    [NoTranslate] public string vessel = "", eats = "";
    /// <summary>With less than this many kilograms of its food in the vessel, it is hungry.</summary>
    public float hungryBelow = 0.05f;

    public CompProperties_PhobosCulture() => compClass = typeof(CompPhobosCulture);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant is not { } plant)
        {
            yield return parentDef.defName + ": CompProperties_PhobosCulture is on no works";
            yield break;
        }
        int at = plant.Vessel(vessel);
        if (at < 0) yield return parentDef.defName + ": a culture lives in " + vessel + ", which is no vessel of its works";
        else if (plant.vessels[at].catalystKg <= 0) yield return parentDef.defName + ": a culture lives in " + vessel + ", and nothing lies in it (catalystKg)";
        else if (plant.vessels[at].store) yield return parentDef.defName + ": a culture lives in " + vessel + ", which is a store, where nothing reacts";
        if (!plant.substances.Contains(eats)) yield return parentDef.defName + ": a culture eats " + eats + ", which its works has not";
        if (hungryBelow <= 0f) yield return parentDef.defName + ": a culture is hungry below nothing";
    }
}

/// <summary>
/// Something alive that a works keeps (Framework 0.1072.0; docs/development/machines-and-chemistry/fine-chemicals-medicines.md, FC81, and the living half of MS22). Fed, warm
/// and stirred it grows to full strength in three days; left, it comes to no harm for six hours and then falls away over about a day. A dead one begins again by itself from
/// fresh food, three days behind. The figures are <see cref="CultureRule"/>'s. Its strength is the vessel's catalyst activity, which the works saves already; only the hours
/// it has gone unkept are saved here.
/// </summary>
public class CompPhobosCulture : ThingComp, ISteadyLook, IPlantTrouble
{
    const double LookHours = 250.0 / GenDate.TicksPerHour;

    double unkept;

    [Unsaved]
    CompPhobosPlant? plant;

    public CompProperties_PhobosCulture Props => (CompProperties_PhobosCulture)props;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        plant = parent.GetComp<CompPhobosPlant>();
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref unkept, "PhobosCulture_unkept");
    }

    ProcessVessel? Tank => plant?.Run is { } run && run.Spec.Vessel(Props.vessel) >= 0 ? run.VesselOf(Props.vessel) : null;

    /// <summary>How strong it is, 0 to 1.</summary>
    public double Strength => Tank?.CatalystActivity ?? 0;
    public bool Alive => Strength > CultureRule.Faint;

    /// <summary>The kilograms of its food in the tank.</summary>
    double Food => plant?.Run is { } run && Tank is { } tank ? PlantReading.Kilograms(tank, run.SubstanceOf(Props.eats)) : 0;

    public bool Fed => Food >= Props.hungryBelow;
    public bool WarmEnough => Tank is { } tank && CultureRule.Warm(tank.Kelvin - PlantSpec.ZeroCelsius);
    bool Powered => plant is { HasPower: true, Tripped: false };

    public bool Kept => CultureRule.Kept(Fed, (Tank?.Kelvin ?? 0) - PlantSpec.ZeroCelsius, Powered);

    public void SteadyLook()
    {
        if (!parent.Spawned || plant?.Run == null || Tank is not { } tank) return;
        bool kept = Kept;
        double before = tank.CatalystActivity;
        (unkept, tank.CatalystActivity) = CultureRule.Live(unkept, before, LookHours, kept);
        if (Math.Abs(tank.CatalystActivity - before) > 1e-9) plant.Run.Touch();
        if (!kept && Seen.Wants("chemistry.culture", parent, tank.CatalystActivity < before ? "weakens" : "waits"))
            Seen.Note("chemistry.culture", parent, null, tank.CatalystActivity < before ? "weakens" : "waits",
                new[] { new KeyValuePair<string, double>("hoursUnkept", unkept), new KeyValuePair<string, double>("strength", tank.CatalystActivity) });
    }

    /// <summary>Why it is not being kept, for the works' own line and its alert; null while all is well.</summary>
    public string? Why()
    {
        if (Kept) return null;
        if (!Powered) return "PhobosCulture_NoPower".Translate().Resolve();
        if (!Fed) return "PhobosCulture_Hungry".Translate().Resolve();
        return ((Tank?.Kelvin ?? 0) - PlantSpec.ZeroCelsius < CultureRule.ColdestCelsius ? "PhobosCulture_Cold" : "PhobosCulture_Hot")
            .Translate(Mathf.RoundToInt((float)CultureRule.ColdestCelsius).Named("COLDEST"), Mathf.RoundToInt((float)CultureRule.HottestCelsius).Named("HOTTEST")).Resolve();
    }

    public string? Trouble
    {
        get
        {
            if (!parent.Spawned || plant?.Run == null) return null;
            if (Why() is not { } why) return null;
            if (!Alive) return "PhobosCulture_Dead".Translate(why.Named("WHY")).Resolve();
            return CultureRule.HoursOfGrace(unkept) is var grace and > 0
                ? "PhobosCulture_Grace".Translate(why.Named("WHY"), Math.Ceiling(grace).ToString("0").Named("HOURS")).Resolve()
                : "PhobosCulture_Weakening".Translate(why.Named("WHY"), Math.Ceiling(CultureRule.HoursLeft(Strength)).ToString("0").Named("HOURS")).Resolve();
        }
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned || plant?.Run == null) return "";
        if (!Alive) return Why() == null ? "PhobosCulture_Starting".Translate().Resolve() : "";
        return "PhobosCulture_Strength".Translate(Mathf.RoundToInt((float)(100 * Strength)).Named("PERCENT")).Resolve();
    }
}
