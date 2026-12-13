using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// Another mod's own network that a plant's store can join (Framework 0.670.0; fractional-distillation.md, FD4): Rimefeller's oil pipeline, its crude and its
/// chemfuel each one network. A tie-in loaded only with that mod registers it under a name (<see cref="PlantNetworks.Register"/>), and a plant's Def names it;
/// without the tie-in the link does nothing. Amounts are in the network's own units, which the link turns into kilograms.
/// </summary>
public interface IPlantNetwork
{
    /// <summary>Whether the building is on the network at all.</summary>
    bool Joined(Thing building);
    /// <summary>The units the network could give the building now.</summary>
    double Has(Thing building);
    /// <summary>The units more the network could store from the building now.</summary>
    double Room(Thing building);
    /// <summary>Takes up to that many units from the network; returns those taken.</summary>
    double Take(Thing building, double units);
    /// <summary>Stores up to that many units in the network; returns those stored.</summary>
    double Give(Thing building, double units);
    /// <summary>The network's name as players read it: "Rimefeller's oil pipeline".</summary>
    string Label { get; }
}

/// <summary>The networks the loaded tie-ins offer, by name.</summary>
public static class PlantNetworks
{
    static readonly Dictionary<string, IPlantNetwork> all = new();

    /// <summary>Called by a tie-in as it loads.</summary>
    public static void Register(string name, IPlantNetwork network) => all[name] = network;

    public static IPlantNetwork? Of(string name) => all.TryGetValue(name, out IPlantNetwork? network) ? network : null;
}

/// <summary>
/// A store joined to a network (Framework 0.670.0): what comes in fills it, or what it holds goes out. One unit of the network is <see cref="kilograms"/> of the
/// store's substances, in the <see cref="mixture"/>'s shares by mass when it is more than one.
/// </summary>
public class PlantLink
{
    [NoTranslate] public string vessel = "";
    [NoTranslate] public string network = "";
    /// <summary>What goes out, or what comes in when there is no mixture.</summary>
    [NoTranslate] public string substance = "";
    /// <summary>More substances that go out with <see cref="substance"/>, as a hatch's.</summary>
    [NoTranslate] public List<string> with = new();
    /// <summary>What one unit coming in is made of, by mass; none, and it is all <see cref="substance"/>.</summary>
    public List<PlantGoodPart> mixture = new();
    public float kilograms = 1f;
    /// <summary>Out of the plant into the network; otherwise into the plant.</summary>
    public bool gives;
    public float unitsPerHour = 10f;

    public IEnumerable<string> ConfigErrors(PlantSpec plant)
    {
        int at = plant.Vessel(vessel);
        string who = "the link on " + vessel;
        if (at < 0 || !plant.vessels[at].store) yield return who + " is on no store of the plant";
        if (network == "") yield return who + " names no network";
        if (kilograms <= 0f || unitsPerHour <= 0f) yield return who + " moves nothing";
        foreach (string name in new[] { substance }.Concat(with).Concat(mixture.Select(part => part.substance)))
        {
            if (!plant.substances.Contains(name)) yield return who + " is for " + name + ", which the plant has not";
        }
        if (mixture.Count > 0 && Math.Abs(mixture.Sum(part => part.share) - 1f) > 0.001f) yield return who + " has a mixture whose shares do not make one";
    }

    List<int> Substances(PlantRun run) => new[] { substance }.Concat(with).Select(run.SubstanceOf).ToList();

    /// <summary>
    /// Moves what the hours allow, and says what stops it when something does: not on the network, nothing there or no room. Null when it moved, or when the
    /// network's tie-in is not loaded (the link is then simply not there).
    /// </summary>
    public string? Move(PlantRun run, Thing building, double hours)
    {
        if (PlantNetworks.Of(network) is not { } net) return null;
        if (!net.Joined(building)) return "PhobosPlant_LinkUnjoined".Translate(net.Label.Named("NETWORK")).Resolve();
        int store = run.Spec.Vessel(vessel);
        if (gives)
        {
            List<int> what = Substances(run);
            double units = PlantLinkRule.Units(unitsPerHour, hours, run.Stock(store, what).held / kilograms, net.Room(building));
            if (units <= 0) return run.Stock(store, what).held / kilograms < 1 ? null : "PhobosPlant_LinkFull".Translate(net.Label.Named("NETWORK")).Resolve();
            double stored = net.Give(building, units);
            if (stored > 0) run.Shovel(store, what, stored * kilograms);
            Noted(building, net, stored, "out");
            return null;
        }
        (double held, double room) = mixture.Count == 0
            ? run.Stock(store, run.SubstanceOf(substance))
            : run.Stock(store, mixture.Select(part => run.SubstanceOf(part.substance)).ToList(), mixture.Select(part => (double)part.share).ToList());
        double wanted = PlantLinkRule.Units(unitsPerHour, hours, net.Has(building), room / kilograms);
        if (wanted <= 0) return room / kilograms < 1 ? null : "PhobosPlant_LinkEmpty".Translate(net.Label.Named("NETWORK")).Resolve();
        double taken = net.Take(building, wanted);
        if (taken <= 0) return null;
        if (mixture.Count == 0) run.Put(store, run.SubstanceOf(substance), taken * kilograms);
        else foreach (PlantGoodPart part in mixture) run.Put(store, run.SubstanceOf(part.substance), taken * kilograms * part.share);
        Noted(building, net, taken, "in");
        return null;
    }

    /// <summary>Seen in play (Framework 0.670.0, FD4): something came in from, or went out to, another mod's network; one note for each way of each network.</summary>
    void Noted(Thing building, IPlantNetwork net, double units, string way)
    {
        if (units > 0 && Seen.Wants("framework.plant-linked", building, network + " " + way))
            Seen.Note("framework.plant-linked", building, units.ToString("0.#") + " " + way + ", " + net.Label, network + " " + way);
    }
}
