using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>One propellant a launcher's rocket burns: the plant store it is kept in, the substance, how much a launch takes, and the good it is brought as (for its name).</summary>
public class LaunchPropellantNeed
{
    [NoTranslate] public string vessel = "";
    [NoTranslate] public string substance = "";
    public float kilograms;
    /// <summary>The good colonists bring it in, whose label the launcher shows.</summary>
    public ThingDef? good;
}

/// <summary>
/// What a launcher's rocket burns (Framework 0.669.0; docs/development/fractional-distillation.md, FD3): kept in the stores of the launcher's own plant
/// (<see cref="CompPhobosPlant"/>), whose hatches colonists fill like any machine's. While a store holds less than a launch takes, the launcher's
/// <see cref="CompPhobosLauncher.Block"/> says <see cref="LaunchBlock.NotFuelled"/>, and a launch spends it. A launcher without this part needs no propellant,
/// so a mod adds it only where something makes the propellant (D'thorga Chemistry patches it onto the Radio's silo).
/// </summary>
public class CompProperties_PhobosLaunchPropellant : CompProperties
{
    public List<LaunchPropellantNeed> needs = new();

    public CompProperties_PhobosLaunchPropellant() => compClass = typeof(CompPhobosLaunchPropellant);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (needs.Count == 0) yield return parentDef.defName + ": a launch propellant part names no propellant";
        if (!parentDef.comps.Any(c => c is CompProperties_PhobosPlant)) yield return parentDef.defName + ": a launch propellant part keeps its propellant in a plant, so it needs a CompProperties_PhobosPlant";
        foreach (LaunchPropellantNeed need in needs)
        {
            if (need.vessel.NullOrEmpty() || need.substance.NullOrEmpty()) yield return parentDef.defName + ": a launch propellant needs a vessel and a substance";
            if (need.kilograms <= 0) yield return parentDef.defName + ": a launch propellant needs kilograms above 0";
        }
    }
}

public class CompPhobosLaunchPropellant : ThingComp, IPhobosLaunchNeeds, Launch.IPhobosLaunchFuel
{
    public CompProperties_PhobosLaunchPropellant Props => (CompProperties_PhobosLaunchPropellant)props;

    PlantRun? Run => parent.TryGetComp<CompPhobosPlant>()?.Run;

    /// <summary>The kilograms of each propellant held now, in the order the part names them; 0 for one the plant does not know.</summary>
    public double[] Held()
    {
        var held = new double[Props.needs.Count];
        if (Run is not { } run) return held;
        for (int i = 0; i < held.Length; i++)
        {
            LaunchPropellantNeed need = Props.needs[i];
            int substance = run.SubstanceOf(need.substance), vessel = run.Spec.Vessel(need.vessel);
            if (substance >= 0 && vessel >= 0) held[i] = run.Stock(vessel, substance).held;
        }
        return held;
    }

    double[] Needed() => Props.needs.Select(need => (double)need.kilograms).ToArray();

    /// <summary>The hatches its propellant is brought in by.</summary>
    IEnumerable<PlantHatch> Inlets(CompPhobosPlant plant) => plant.Hatches.Where(hatch => Props.needs.Any(need => need.vessel == hatch.vessel));

    /// <summary>Whether the player has ordered its propellant unloaded (Framework 0.871.0): haulers carry it out, none comes in by hand or by pipe, and it does
    /// not launch, until the order is taken back.</summary>
    public bool Unloading => parent.TryGetComp<CompPhobosPlant>() is { } plant && Inlets(plant).Any(plant.Emptying);

    /// <summary>Why its propellant cannot be ordered unloaded, or null. An order given can always be taken back.</summary>
    public string? UnloadRefusal => Unloading || Held().Any(static kilograms => kilograms >= 1) ? null : "PhobosSpace_NoFuelToUnload".Translate().Resolve();

    /// <summary>Orders its propellant unloaded, or takes the order back.</summary>
    public void SwitchUnloading()
    {
        if (UnloadRefusal != null || parent.TryGetComp<CompPhobosPlant>() is not { } plant) return;
        bool on = !Unloading;
        foreach (PlantHatch hatch in Inlets(plant).ToList())
            if (plant.Emptying(hatch) != on) plant.SwitchEmptying(hatch);
        if (on && Seen.Wants("framework.launch-fuel-unload", parent)) Seen.Note("framework.launch-fuel-unload", parent, string.Join(", ", Held().Select(static kilograms => kilograms.ToString("0") + " kg")));
    }

    /// <summary>What unloading the propellant does, for its button wherever it stands.</summary>
    public static string UnloadTip => "PhobosSpace_UnloadFuelDesc".Translate().Resolve();
    string Launch.IPhobosLaunchFuel.UnloadTip => UnloadTip;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        var unload = new Command_Toggle
        {
            defaultLabel = "PhobosSpace_UnloadFuel".Translate(),
            defaultDesc = UnloadTip,
            icon = PlantPictures.EmptyOut,
            isActive = () => Unloading,
            toggleAction = SwitchUnloading,
        };
        if (UnloadRefusal is { } why) unload.Disable(why);
        yield return unload;
    }

    /// <summary>Whether it holds enough for a launch, and is not being unloaded.</summary>
    public bool Ready => !Unloading && LaunchPropellantRule.FirstShort(Held(), Needed()) < 0;

    /// <summary>How full it is for a launch, from 0 to 1: its least full store (Framework 0.847.0, launch control's bar).</summary>
    public float Share => LaunchPropellantRule.Share(Held(), Needed());

    /// <summary>Takes a launch's propellant out of its stores; call once the launch is sure.</summary>
    public void Spend()
    {
        if (Run is not { } run) return;
        foreach (LaunchPropellantNeed need in Props.needs)
        {
            int substance = run.SubstanceOf(need.substance), vessel = run.Spec.Vessel(need.vessel);
            if (substance >= 0 && vessel >= 0) run.Shovel(vessel, substance, need.kilograms, new Passage(StreamRoute.Used));
        }
        if (Seen.Wants("framework.launch-fuelled", parent)) Seen.Note("framework.launch-fuelled", parent, string.Join(", ", Props.needs.Select(need => need.kilograms + " kg " + Label(need))));
    }

    /// <summary>The first propellant short, in words: its name, what is held and what a launch takes; null when it holds enough.</summary>
    public string? ShortSays()
    {
        if (Unloading) return UnloadingSays();
        double[] held = Held();
        int i = LaunchPropellantRule.FirstShort(held, Needed());
        if (i < 0) return null;
        LaunchPropellantNeed need = Props.needs[i];
        if (Seen.Wants("framework.launch-not-fuelled", parent, need.substance)) Seen.Note("framework.launch-not-fuelled", parent, held[i].ToString("0") + " of " + need.kilograms + " kg", need.substance);
        return "PhobosSpace_NotFuelled".Translate(Label(need).Named("PROPELLANT"), held[i].ToString("0").Named("HELD"), need.kilograms.ToString("0").Named("NEED")).Resolve();
    }

    /// <summary>That its propellant is on its way out, or is out and kept out.</summary>
    string UnloadingSays() => (Held().Any(static kilograms => kilograms >= 1) ? "PhobosSpace_FuelUnloading" : "PhobosSpace_FuelKeptOut").Translate().Resolve();

    static string Label(LaunchPropellantNeed need) => need.good?.label ?? need.substance;

    public override string CompInspectStringExtra()
    {
        double[] held = Held();
        var text = new StringBuilder("PhobosSpace_Propellant".Translate().Resolve());
        for (int i = 0; i < held.Length; i++)
        {
            LaunchPropellantNeed need = Props.needs[i];
            text.Append(i == 0 ? " " : ", ");
            text.Append("PhobosSpace_PropellantHeld".Translate(Label(need).Named("PROPELLANT"), held[i].ToString("0").Named("HELD"), need.kilograms.ToString("0").Named("NEED")).Resolve());
        }
        if (Unloading) text.Append('\n').Append(UnloadingSays());
        return text.ToString();
    }
}
