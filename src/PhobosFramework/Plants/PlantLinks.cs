using System.Collections.Generic;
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
    /// <summary>Why it gives the building nothing though it may hold enough, in the player's words, or null (Framework 0.894.0): water gone bad.</summary>
    string? Refusal(Thing building) => null;
}

/// <summary>The networks the loaded tie-ins offer, by name.</summary>
public static class PlantNetworks
{
    static readonly Dictionary<string, IPlantNetwork> all = new();

    /// <summary>Called by a tie-in as it loads.</summary>
    public static void Register(string name, IPlantNetwork network) => all[name] = network;

    public static IPlantNetwork? Of(string name) => all.TryGetValue(name, out IPlantNetwork? network) ? network : null;

    /// <summary>The Framework's plants part, while it is loaded (Framework 0.958.0): it sets this as it starts. Null with no mod that makes plants.</summary>
    public static IPhobosPlantsPart? Part { get; set; }
}

/// <summary>How a parked vehicle's tank, or a pump standing on our pipes, met them.</summary>
public enum VehiclePipeMeet
{
    /// <summary>Something moved.</summary>
    Moved,
    /// <summary>No pipe of the kind is under or beside it.</summary>
    NoPipe,
    /// <summary>Every pipe it meets carries another good.</summary>
    OtherGood,
    /// <summary>Its good's pipe has nothing to spare.</summary>
    Empty,
    /// <summary>Its good's pipe has no store with room.</summary>
    Full,
}

/// <summary>
/// What the Framework's plants part gives the rest of our code (Framework 0.958.0; docs/development/framework-homes.md, slice fh-s7): process plants and our
/// own gas, liquid and heated pipes are a part of their own, loaded only while a mod that makes plants is active (D'thorga Chemistry), and nothing outside it
/// names its classes. A vehicle's tank, the world line pump and the settings window ask here instead, through <see cref="PlantNetworks.Part"/>, which is null
/// without the part: there are then no plants and no pipes of ours to meet.
/// </summary>
public interface IPhobosPlantsPart
{
    /// <summary>Joins every works' readings to the machine model, before the machine tab is given out; how many kinds of works joined.</summary>
    int JoinMachines();
    /// <summary>Whether some mod has a plant at all.</summary>
    bool AnyPlant { get; }
    /// <summary>Whether this building's plant is a works, with machinery of its own, and not only a tank or a holder (Framework 0.994.0).</summary>
    bool IsWorks(ThingDef building);
    /// <summary>Whether some plant has a store kept hot by a heater of its own, or some pipe a heating cable.</summary>
    bool AnyHeating { get; }
    /// <summary>
    /// Whether some mod has a works that takes bodies (Framework 0.1047.0, widened in 0.1072.0 from the bone works alone to any works that takes the dead, as the
    /// fermenter does): the one setting that governs them all is shown only then.
    /// </summary>
    bool AnyWorksTakeTheDead { get; }
    /// <summary>Whether some mod has a rotary kiln (Framework 0.1050.0): its setting is shown only then.</summary>
    bool AnyRotaryKiln { get; }
    /// <summary>Whether some mod has a blast furnace (Framework 0.1053.0): its setting is shown only then.</summary>
    bool AnyBlastFurnace { get; }
    /// <summary>Whether some mod has a neutron source (Framework 0.1069.0): its dose's setting, and that of the batches it serves, are shown only then.</summary>
    bool AnyNeutronSource { get; }
    /// <summary>Whether some mod has a works whose smoke hangs about at home (Framework 0.1048.0): its setting is shown only then.</summary>
    bool AnySmoky { get; }
    /// <summary>How many times its rating a heated store's heater may be made: the steps the settings window offers, the last the most.</summary>
    float[] HeaterSteps { get; }
    /// <summary>Whether some mod has a piped good (a PhobosLiquidDef or a PhobosGasDef) of that defName.</summary>
    bool KnowsGood(string good);
    /// <summary>
    /// Takes up to that many kilograms of a piped good, by its defName, from the stores on our pipes the footprint meets. Returns the kilograms taken, how it
    /// met the pipes, and the label of the other good its pipes carry where that stood in the way.
    /// </summary>
    double TakeFromPipes(Thing by, CellRect footprint, string good, double kilograms, out VehiclePipeMeet meet, out string? otherGood);
    /// <summary>Gives up to that many kilograms of a piped good into the stores on our pipes the footprint meets; as <see cref="TakeFromPipes"/>.</summary>
    double GiveToPipes(Thing by, CellRect footprint, string good, double kilograms, out VehiclePipeMeet meet, out string? otherGood);
    /// <summary>
    /// The button on a computer somebody can sit at that opens its control desk (Framework 0.1036.0; running-a-works.md, HM340): the works joined to it by data
    /// cable, watched and run. Greyed with its reason while it reaches none; null for anything else, and on a map with no works.
    /// </summary>
    Gizmo? DeskButton(Thing computer);
    /// <summary>What is wrong with a building's Def as something that fills that store of its plant with that substance, or null.</summary>
    string? StoreError(ThingDef building, string vessel, string substance);
}

/// <summary>
/// One store of a plant, as a tie-in that fills it from another mod's network sees it (Framework 0.958.0): the plant's own part implements it, so a tie-in
/// loaded without the plants part names none of its classes. Amounts are kilograms.
/// </summary>
public interface IPlantStoreFeed
{
    /// <summary>Whether the plant runs and has power now.</summary>
    bool TakesFeed { get; }
    /// <summary>The kilograms more of the substance the store could take; 0 where the plant has no such store or substance.</summary>
    double RoomFor(string vessel, string substance);
    /// <summary>Puts that many kilograms of the substance into the store.</summary>
    void Feed(string vessel, string substance, double kilograms);
}
