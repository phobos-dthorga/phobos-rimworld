using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A burner fed by pipe (Framework 0.774.0; docs/development/tank-farm.md, TF9, the owner's card tf9-asphalt-user, "Generator Hall burns it"): what comes into
/// one store of the building's plant (its day tank) goes into its fuel tank, counted by its energy as the item it stands for would be (<see cref="FuelShares"/>),
/// as far as the fuel tank has room. A mod adds it, with the plant, to a burner whose fuel its pipe carries: D'thorga Chemistry to the generator halls, for asphalt.
/// </summary>
public class CompProperties_PhobosPipedFuel : CompProperties
{
    /// <summary>The store of the building's plant the pipe fills.</summary>
    [NoTranslate] public string vessel = "";
    /// <summary>The fuel item what is in the store stands for, by whose energy and weight it is counted: asphalt blocks for asphalt.</summary>
    public ThingDef? good;

    public CompProperties_PhobosPipedFuel() => compClass = typeof(CompPhobosPipedFuel);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (!parentDef.comps.Any(c => c is CompProperties_PhobosPlant)) yield return parentDef.defName + ": a piped fuel part keeps its fuel in a plant's store, so it needs a CompProperties_PhobosPlant";
        if (!parentDef.comps.Any(c => c is CompProperties_Refuelable)) yield return parentDef.defName + ": a piped fuel part fills a fuel tank, so it needs a CompProperties_Refuelable";
        if (vessel.NullOrEmpty()) yield return parentDef.defName + ": a piped fuel part names no store";
        if (good == null) yield return parentDef.defName + ": a piped fuel part names no fuel item to count its fuel by";
        else if (FuelShares.Of(parentDef, good) is not > 0f) yield return parentDef.defName + ": a piped fuel part's " + good.defName + " gives this burner no fuel";
    }
}

public class CompPhobosPipedFuel : ThingComp, ISteadyLook
{
    CompPhobosPlant? plant;
    CompRefuelable? fuel;
    readonly List<int> substances = new();

    public CompProperties_PhobosPipedFuel Props => (CompProperties_PhobosPipedFuel)props;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        plant = parent.GetComp<CompPhobosPlant>();
        fuel = parent.GetComp<CompRefuelable>();
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    /// <summary>The fuel units one kilogram of what the store holds gives this burner: its item's, by the item's weight.</summary>
    double UnitsPerKilogram()
    {
        if (Props.good is not { } good || FuelShares.Of(parent.def, good) is not { } perItem) return 0;
        float mass = good.GetStatValueAbstract(StatDefOf.Mass);
        return mass > 0f ? perItem / mass : 0;
    }

    public void SteadyLook()
    {
        if (!parent.Spawned || plant?.Run is not { } run || fuel == null) return;
        int vessel = run.Spec.Vessel(Props.vessel);
        if (vessel < 0) return;
        substances.Clear();
        ProcessVessel store = run.VesselOf(Props.vessel);
        for (int i = 0; i < store.Moles.Length; i++)
        {
            if (store.Moles[i] > 0) substances.Add(i);
        }
        if (substances.Count == 0) return;
        double perKilogram = UnitsPerKilogram(), held = run.Held(vessel), room = Math.Max(0, fuel.Props.fuelCapacity - fuel.Fuel);
        double kilograms = PipedFuelRule.Kilograms(held, room, perKilogram);
        if (kilograms <= 0) return;
        double taken = run.Shovel(vessel, substances, kilograms, new Passage(StreamRoute.Used));
        if (taken <= 0) return;
        fuel.Refuel((float)(taken * perKilogram));
        // Seen in play (row 2703, Framework 0.774.0): a burner's fuel tank topped up from its day tank by pipe.
        if (Seen.Wants("framework.piped-fuel", parent))
            Seen.Note("framework.piped-fuel", parent, parent.def.defName, null, new[] { new KeyValuePair<string, double>("kilograms", taken), new KeyValuePair<string, double>("units", taken * perKilogram) });
    }
}
