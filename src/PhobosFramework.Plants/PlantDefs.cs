using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// One state of one compound (Framework 0.423.0; docs/development/building-systems.md, BS1): water and steam are two. Other mods add their own in XML, with
/// measured figures and where they come from; what a reaction gives and where it stops is worked out from them. Saves hold its defName.
/// </summary>
public class PhobosSubstanceDef : Def
{
    public SubstanceFigures figures = new();
    /// <summary>Its colour in pipes, in the building's window and through its porthole.</summary>
    public Color colour = Color.white;
    /// <summary>
    /// For what poisons whoever breathes it once it is let into the air (Framework 0.859.0, <see cref="ToxicRelease"/>): the kilograms that fill one cell as
    /// thick as gas goes. 0, and it harms nobody. Ammonia.
    /// </summary>
    public float toxicKilogramsPerCell;
    /// <summary>
    /// The older way to say where the figures come from: one line for all of them. Still read, for another mod's real compound; ours, and every invented
    /// substance, say it figure by figure in <see cref="sources"/>.
    /// </summary>
    [NoTranslate] public string source = "";
    /// <summary>
    /// It does not exist (Framework 0.1001.0; docs/development/chemistry-fine-chemicals.md, FC2): its figures are ours or an estimate, and each says which. Nothing
    /// in play reads this; the gate's "substances" step does, and the modder pages show it.
    /// </summary>
    public bool invented;
    /// <summary>Its structure as SMILES, for a substance with an estimated figure: what the kit's substance-estimate works the figure out from again.</summary>
    [NoTranslate] public string structure = "";
    /// <summary>Where each figure came from: measured, estimated or authored, with its citation, or its method and library.</summary>
    public SubstanceSources? sources;

    public static SubstanceFigures? FiguresOf(string name) => DefDatabase<PhobosSubstanceDef>.GetNamedSilentFail(name)?.figures;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        var problems = new List<string>();
        PlantCheck.Make(defName, figures, problems);
        foreach (string problem in problems) yield return problem;
        if (toxicKilogramsPerCell < 0f) yield return "has a toxicKilogramsPerCell below nothing";
        foreach (string problem in SubstanceSourceRule.Problems(figures, invented, structure, source, sources)) yield return problem;
    }
}

/// <summary>A reaction: what it uses and makes and how fast (<see cref="ReactionFigures"/>). One whose atoms do not balance is a config error.</summary>
public class PhobosReactionDef : Def
{
    public ReactionFigures figures = new();
    [NoTranslate] public string source = "";

    public static ReactionFigures? FiguresOf(string name) => DefDatabase<PhobosReactionDef>.GetNamedSilentFail(name)?.figures;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        var problems = new List<string>();
        var substances = new List<Substance>();
        foreach (string name in figures.uses.Concat(figures.makes).Concat(figures.leansOn).Select(amount => amount.substance).Distinct())
        {
            SubstanceFigures? found = PhobosSubstanceDef.FiguresOf(name);
            if (found == null) problems.Add("no substance is called " + name);
            // A substance with figures that are wrong says so itself.
            else if (PlantCheck.Make(name, found, new List<string>()) is { } made) substances.Add(made);
        }
        if (problems.Count == 0) PlantCheck.CheckReaction(defName, figures, substances, problems);
        foreach (string problem in problems) yield return problem;
        if (source.NullOrEmpty()) yield return "does not say where its figures come from (source)";
    }
}

/// <summary>
/// One building's works (<see cref="PlantSpec"/>): its vessels, devices, parts, controls and readings, named by a building's
/// <see cref="CompProperties_PhobosPlant"/>. Everything wrong with it is said when the game starts.
/// </summary>
public class PhobosPlantDef : Def
{
    public PlantSpec plant = new();
    /// <summary>The live picture in the building's window; none, and the window has its figures alone.</summary>
    public PlantViewSpec view = new();
    /// <summary>What the building shows on the map while it works (Framework 0.432.0).</summary>
    public PlantMapSpec map = new();
    /// <summary>What it sounds like (Framework 0.435.0), and the sound of somebody lighting its fire.</summary>
    public List<PlantSound> sounds = new();
    public SoundDef? lightSound;
    /// <summary>Where its stores join our gas pipes.</summary>
    public List<PlantPort> ports = new();
    /// <summary>Where people bring goods and take them away, and which stores fill themselves (Framework 0.426.0).</summary>
    public List<PlantHatch> hatches = new();
    public List<PlantWell> wells = new();
    /// <summary>Stores joined to another mod's own network (Framework 0.670.0): Rimefeller's crude in, its chemfuel out.</summary>
    public List<PlantLink> links = new();
    /// <summary>What mending each part takes. A part with none could never be mended, so every one has it.</summary>
    public List<PlantPartService> services = new();
    /// <summary>How it is taken down and made good at once (Framework 0.1027.0, HM349); none, and its parts are only ever mended one by one.</summary>
    public PlantTurnaroundSpec? turnaround;
    /// <summary>The part that is an adjustment, which somebody sees to with their head (Framework 0.438.0); none, and it needs nobody.</summary>
    public PlantCare? care;
    /// <summary>
    /// What a reading's stages do while they hold (Framework 0.831.0; docs/development/machine-systems.md, card ms-plant-readings-as-quantities): the
    /// shared machine model's effects, a message, a letter, a stop or a slowdown, since a works' readings are quantities of that model. Each names its
    /// reading and the stage's key.
    /// </summary>
    public List<PlantStageEffects> stageEffects = new();

    /// <summary>The effects named for one stage of one reading, or none.</summary>
    public List<Machines.MachineEffect> EffectsOf(string reading, string stage)
    {
        if (stage == "") return NoEffects;
        foreach (PlantStageEffects each in stageEffects)
        {
            if (each.reading == reading && each.stage == stage) return each.effects;
        }
        return NoEffects;
    }

    static readonly List<Machines.MachineEffect> NoEffects = new();

    /// <summary>A batch's steps are the stages of its step reading from here on (Framework 0.1022.0), for the checks, the machine model and the window alike.</summary>
    public override void ResolveReferences()
    {
        base.ResolveReferences();
        plant.NameSteps();
    }

    /// <summary>An option that needs an upgrade needs one that exists and changes this plant, and a control cannot start at it.</summary>
    IEnumerable<string> NeededUpgradeProblems()
    {
        foreach (ControlSpec control in plant.controls)
        {
            foreach (ControlOption option in control.options.Where(option => option.needs != ""))
            {
                string where = "control " + control.key + "'s option " + option.key;
                PhobosBuildingUpgradeDef? upgrade = DefDatabase<PhobosBuildingUpgradeDef>.GetNamedSilentFail(option.needs);
                if (upgrade == null) yield return where + " needs an upgrade no Def is called: " + option.needs;
                else if (upgrade.GetModExtension<PhobosPlantChangesExtension>()?.plants.Contains(this) != true) yield return where + " needs " + option.needs + ", which does not change this plant";
                if (option.key == control.start) yield return where + " needs an upgrade, so the control cannot start at it";
            }
        }
        foreach (DeviceSpec device in plant.devices.Where(device => device.needs != ""))
        {
            PhobosBuildingUpgradeDef? upgrade = DefDatabase<PhobosBuildingUpgradeDef>.GetNamedSilentFail(device.needs);
            if (upgrade == null) yield return "the device " + device.key + " needs an upgrade no Def is called: " + device.needs;
            else if (upgrade.GetModExtension<PhobosPlantChangesExtension>()?.changes.Any(change => change.at == device.key && change.figure == PlantFigure.Rating) != true)
                yield return "the device " + device.key + " needs " + device.needs + ", which never gives it a rating";
        }
        foreach (PlantPort port in ports.Where(port => port.needs != ""))
        {
            PhobosBuildingUpgradeDef? upgrade = DefDatabase<PhobosBuildingUpgradeDef>.GetNamedSilentFail(port.needs);
            if (upgrade == null) yield return "the port of " + port.vessel + " needs an upgrade no Def is called: " + port.needs;
            else if (upgrade.GetModExtension<PhobosPlantChangesExtension>()?.plants.Contains(this) != true) yield return "the port of " + port.vessel + " needs " + port.needs + ", which does not change this plant";
        }
    }

    /// <summary>A hatch that comes with an upgrade names one there is. It need not change the plant: a tank of its own may be all it brings.</summary>
    IEnumerable<string> HatchUpgradeProblems() => hatches.Where(hatch => hatch.needs != "" && DefDatabase<PhobosBuildingUpgradeDef>.GetNamedSilentFail(hatch.needs) == null)
        .Select(hatch => "the hatch on " + hatch.vessel + " needs an upgrade no Def is called: " + hatch.needs);

    /// <summary>A control that turns itself down names its own options, in their order down, and none that needs an upgrade (Framework 0.1029.0).</summary>
    IEnumerable<string> EaseProblems()
    {
        if (plant.controls.Count(control => control.easesTo.Count > 0) > 1) yield return "more than one control has easesTo: a plant turns itself down by one";
        foreach (ControlSpec control in plant.controls)
        {
            foreach (string step in control.easesTo)
            {
                ControlOption? option = control.options.Find(each => each.key == step);
                if (option == null) yield return "control " + control.key + " eases to " + step + ", which is none of its options";
                else if (option.needs != "") yield return "control " + control.key + " eases to " + step + ", which needs an upgrade";
                else if (option.off && step != control.easesTo[^1]) yield return "control " + control.key + " eases to " + step + ", which is off, before its last step";
            }
        }
    }

    /// <summary>Whether the plant knows every substance of a good, so that a holder of it loses none of what a pipe brings.</summary>
    public bool Knows(PhobosPipedDef good) => good.substances.All(plant.substances.Contains);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (string problem in PlantCheck.Problems(plant, PhobosSubstanceDef.FiguresOf, PhobosReactionDef.FiguresOf)) yield return problem;
        foreach (string problem in view.Problems(plant)) yield return problem;
        foreach (string problem in map.Problems(plant)) yield return problem;
        foreach (string problem in sounds.SelectMany(sound => sound.ConfigErrors(plant))) yield return problem;
        foreach (string problem in hatches.SelectMany(hatch => hatch.ConfigErrors(plant))) yield return problem;
        foreach (string problem in NeededUpgradeProblems()) yield return problem;
        foreach (string problem in HatchUpgradeProblems()) yield return problem;
        foreach (string problem in EaseProblems()) yield return problem;
        foreach (string problem in wells.SelectMany(well => well.ConfigErrors(plant))) yield return problem;
        foreach (string problem in links.SelectMany(link => link.ConfigErrors(plant))) yield return problem;
        foreach (string problem in links.SelectMany(link => link.HatchErrors(hatches))) yield return problem;
        foreach (string problem in services.SelectMany(service => service.ConfigErrors(plant))) yield return problem;
        foreach (string problem in care?.ConfigErrors(plant) ?? Enumerable.Empty<string>()) yield return problem;
        foreach (string problem in turnaround?.ConfigErrors(plant) ?? Enumerable.Empty<string>()) yield return problem;
        foreach (PlantStageEffects each in stageEffects)
        {
            int reading = plant.Reading(each.reading);
            if (reading < 0) yield return "stage effects name a reading the plant has not: " + each.reading;
            else if (!plant.readings[reading].stages.Any(stage => stage.key != "" && stage.key == each.stage)) yield return "stage effects name a stage the reading " + each.reading + " has not: " + each.stage;
            if (each.effects.Count == 0) yield return "stage effects for " + each.reading + "/" + each.stage + " do nothing";
        }
        foreach (ReadingSpec reading in plant.readings)
        {
            foreach (IGrouping<string, ReadingStage> same in reading.stages.Where(stage => stage.key != "").GroupBy(stage => stage.key).Where(group => group.Count() > 1))
                yield return "the reading " + reading.key + " has two stages keyed " + same.Key;
        }
        foreach (PartSpec part in plant.parts)
        {
            if (part.key != care?.part && !services.Any(service => service.part == part.key)) yield return "nothing says what mending the part " + part.key + " takes";
        }
        // The whole underside joins each pipe, so one port is all a store needs on it (Framework 0.760.0).
        foreach (IGrouping<(string, PipeKind), PlantPort> same in ports.Where(port => port.heat == null).GroupBy(port => (port.vessel, port.Kind)).Where(group => group.Count() > 1))
        {
            yield return "the store " + same.Key.Item1 + " has " + same.Count() + " ports on the " + same.Key.Item2.ToString().ToLowerInvariant() + " pipe, and one is enough: its whole underside joins it";
        }
        foreach (IGrouping<PhobosHeatGradeDef, PlantPort> same in ports.Where(port => port.heat != null && port.main == "").GroupBy(port => port.heat!).Where(group => group.Count() > 1))
            yield return "has " + same.Count() + " ports with no Main on " + same.Key.defName + ", and one is enough";
        foreach (PlantPort port in ports)
        {
            if (port.heat != null)
            {
                foreach (string problem in port.HeatErrors(plant)) yield return problem;
                // What a Main can give is worked out for one main: on two it would be promised twice.
                if (port.main != "" && ports.Find(other => other.main == port.main) != port) yield return "two ports go through " + port.main + ", and a Main device serves one";
                continue;
            }
            int vessel = plant.Vessel(port.vessel);
            if (vessel < 0 || !plant.vessels[vessel].store) yield return "a port is on " + port.vessel + ", which is no store of the plant";
            if (port.gas != null && port.liquid != null) yield return "the port on " + port.vessel + " names a gas and a liquid, and a port joins one pipe";
            if (port.gas != null && port.pipe != PipeKind.Gas) yield return "the port on " + port.vessel + " names a gas but joins the " + port.pipe.ToString().ToLowerInvariant() + " pipe";
            if (port.liquid != null && port.pipe != PipeKind.Gas && port.pipe != port.Kind) yield return "the port on " + port.vessel + " names " + port.liquid.defName + ", which goes along the " + port.Kind.ToString().ToLowerInvariant() + " pipe, but says it joins the " + port.pipe.ToString().ToLowerInvariant() + " pipe";
            if (port.bulk && (port.Good != null || port.Kind != PipeKind.Gas)) yield return "the port on " + port.vessel + " is a bulk store's, and only a holder of whatever gas comes may be";
            if (port.Good == null)
            {
                if (port.role != PortRole.Holds) yield return "the port on " + port.vessel + " names no good, and only a holder's may";
                // A liquid holder takes only the liquids its plant knows (a fuel tank no liquid oxygen); a gas holder takes every gas.
                else if (port.bulk && !DefDatabase<PhobosGasDef>.AllDefsListForReading.Any(Knows)) yield return "the port on " + port.vessel + " is a bulk store's, but the plant knows no gas";
                else if (port.Kind == PipeKind.Gas && !port.bulk) foreach (PhobosGasDef gas in DefDatabase<PhobosGasDef>.AllDefsListForReading)
                {
                    if (!Knows(gas)) yield return "the port on " + port.vessel + " takes any gas, but the plant does not know all that comes in " + gas.defName;
                }
            }
            // What comes along a pipe is kept by name, so a port that did not know a part of the good would lose it.
            else if (port.Good.substances.FirstOrDefault(name => !plant.substances.Contains(name)) is { } unknown) yield return "the port on " + port.vessel + " joins " + port.Good.defName + ", but the plant has no " + unknown;
        }
    }
}

/// <summary>What one stage of one of a plant's readings does while it holds (Framework 0.831.0), by the reading's key and the stage's.</summary>
public class PlantStageEffects
{
    public string reading = "";
    public string stage = "";
    public List<Machines.MachineEffect> effects = new();
}

/// <summary>
/// On a <see cref="PhobosBuildingUpgradeDef"/>: the figures of the plant it changes while fitted (BS7). It gives no bonus of its own; a second stack is a
/// stack's rating doubled, and what that is worth depends on what holds the works back.
/// </summary>
public class PhobosPlantChangesExtension : DefModExtension
{
    public List<PhobosPlantDef> plants = new();
    public List<PlantChange> changes = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (plants.Count == 0 || changes.Count == 0) yield return "PhobosPlantChangesExtension names no plant or changes nothing";
        foreach (PhobosPlantDef plant in plants)
        {
            if (plant == null) continue;
            var problems = new List<string>();
            PlantCheck.CheckChanges(plant.plant, changes, "an upgrade", problems);
            foreach (string problem in problems) yield return plant.defName + ": " + problem;
        }
    }
}

/// <summary>
/// Which of our pipes a port or a pipe belongs to (Framework 0.743.0; docs/development/tank-farm.md, TF3; the heated pipe since 0.758.0, TF8). They never join
/// one another, so they may cross.
/// </summary>
public enum PipeKind
{
    Gas,
    Liquid,
    /// <summary>The heated pipe, for a liquid that runs only while it is hot: asphalt (TF8).</summary>
    Heated,
    /// <summary>A heat main: steam or warm water, one pipe for each grade of heat (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM101).</summary>
    Heat,
}

/// <summary>
/// One good our pipes carry: its name, its colour on the pipes, and all it may have in it (Framework 0.425.0 for gases; 0.743.0 for liquids). A store holds the
/// good of a kind that covers all it holds, the narrowest where several do, so a drum of kerosene holds rocket kerosene, not chemfuel.
/// </summary>
public abstract class PhobosPipedDef : Def
{
    public Color colour = Color.white;
    /// <summary>The defNames of everything that may come along with it: argon in the nitrogen.</summary>
    [NoTranslate] public List<string> substances = new();
    /// <summary>
    /// What it is made of by mass where it is more than one substance (Framework 0.777.0): what a vehicle's tank pumps into a pipe is given as this, as a hatch
    /// takes in an item of it. Chemfuel is its light, middle and heavy cuts, as the still's hatch takes them. None, for a good of one substance.
    /// </summary>
    public List<PlantGoodPart> mixture = new();

    /// <summary>The <see cref="mixture"/> as substance and share.</summary>
    public IReadOnlyList<(string substance, double share)> Mixture => mixtureShares ??= mixture.ConvertAll(part => (part.substance, (double)part.share));
    List<(string substance, double share)>? mixtureShares;

    /// <summary>Whether it is a thing with a make-up: a grade of heat is not.</summary>
    protected virtual bool NeedsSubstances => true;

    /// <summary>Whether all a store holds is of this good, but for dregs.</summary>
    public bool Covers(ProcessVessel store) => PipeNetRule.IsAll(store, substances);

    /// <summary>The good of this kind a store holds, by what is in it; null for an empty one, or one that no good of the kind covers.</summary>
    protected static T? Of<T>(ProcessVessel store) where T : PhobosPipedDef
    {
        if (!PipeNetRule.HoldsAnything(store)) return null;
        T? best = null;
        foreach (T good in DefDatabase<T>.AllDefsListForReading)
        {
            if (good.Covers(store) && (best == null || good.substances.Count < best.substances.Count)) best = good;
        }
        return best;
    }

    /// <summary>The good a store holds, gas or liquid: the colour of a gauge.</summary>
    public static PhobosPipedDef? AnyOf(ProcessVessel store) => (PhobosPipedDef?)PhobosGasDef.Of(store) ?? PhobosLiquidDef.Of(store);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (substances.Count == 0 && NeedsSubstances) yield return "has no substances";
        foreach (string name in substances)
        {
            if (PhobosSubstanceDef.FiguresOf(name) == null) yield return "no substance is called " + name;
        }
        foreach (PlantGoodPart part in mixture)
        {
            if (!substances.Contains(part.substance)) yield return "its mixture names " + part.substance + ", which is not among its substances";
        }
    }
}

/// <summary>One gas our gas pipes carry (Framework 0.425.0).</summary>
public class PhobosGasDef : PhobosPipedDef
{
    public static PhobosGasDef? Of(ProcessVessel store) => Of<PhobosGasDef>(store);
}

/// <summary>One liquid our liquid pipes carry (Framework 0.743.0; docs/development/tank-farm.md, TF3): rocket kerosene, chemfuel, the heavy cut, liquid oxygen.</summary>
public class PhobosLiquidDef : PhobosPipedDef
{
    /// <summary>
    /// It runs only while hot, so it goes along the heated pipe and never the plain liquid pipe (Framework 0.758.0; docs/development/tank-farm.md, TF8):
    /// asphalt. A port that names it joins the heated pipe.
    /// </summary>
    public bool heated;

    public static PhobosLiquidDef? Of(ProcessVessel store) => Of<PhobosLiquidDef>(store);
}

/// <summary>
/// One grade of heat our heat mains carry (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM100 and HM106): high steam, low steam, warm
/// water. It is no substance: a main is a ledger of kilowatts, and holds nothing.
/// </summary>
public class PhobosHeatGradeDef : PhobosPipedDef
{
    /// <summary>Its heat, °C: a giver must be 20 K hotter, and a taker cooler.</summary>
    public double celsius = 100;
    /// <summary>What each cell of its pipe loses through its lagging while the main carries heat, watts for each kelvin it is above the air there. Authored.</summary>
    public double lossWattsPerKelvin = 0.06;

    public double Kelvin => PlantSpec.Kelvin(celsius);
    protected override bool NeedsSubstances => false;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (celsius is <= 0 or > 1000) yield return "has a heat of " + celsius + " degrees, which is no heat a main could carry";
        if (lossWattsPerKelvin < 0) yield return "loses less than nothing";
        if (substances.Count > 0) yield return "names substances, and a grade of heat has none";
    }
}

/// <summary>
/// What a pipe, a pipe under the floor or a valve carries (Framework 0.805.0; the owner's direction of 20 Dec 2026: pipes "just like the vanilla game in ALL
/// respects", "a pipe for every kind of liquid, every kind of gas"). Each good has pieces of its own, as the game has one conduit for power: a piece joins only
/// pieces and machines of its own good, so pipes of different goods may run beside each other or cross on one cell and never meet. A piece that names no good
/// is one of the single pipes of before, which turns into its good's pipe at the next look (<see cref="MapComponent_PhobosPipes"/>).
/// </summary>
public class PhobosPipeCarries : DefModExtension
{
    /// <summary>The good, by its defName: a PhobosGasDef, a PhobosLiquidDef or a PhobosHeatGradeDef.</summary>
    [NoTranslate] public string good = "";

    PhobosPipedDef? found;
    bool looked;

    /// <summary>The good named, once the Defs are loaded; null where none is called so.</summary>
    public PhobosPipedDef? Good
    {
        get
        {
            if (looked) return found;
            looked = true;
            found = (PhobosPipedDef?)DefDatabase<PhobosGasDef>.GetNamedSilentFail(good) ?? (PhobosPipedDef?)DefDatabase<PhobosLiquidDef>.GetNamedSilentFail(good)
                ?? DefDatabase<PhobosHeatGradeDef>.GetNamedSilentFail(good);
            return found;
        }
    }

    /// <summary>The good a pipe Def carries, or null for one of the single pipes of before.</summary>
    public static PhobosPipedDef? Of(BuildableDef? def) => (def as ThingDef)?.GetModExtension<PhobosPipeCarries>()?.Good;

    /// <summary>Which pipe a good goes along.</summary>
    public static PipeKind KindOf(PhobosPipedDef good) =>
        good is PhobosHeatGradeDef ? PipeKind.Heat : good is PhobosLiquidDef liquid ? (liquid.heated ? PipeKind.Heated : PipeKind.Liquid) : PipeKind.Gas;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (good == "") yield return "PhobosPipeCarries names no good";
        else if (Good == null) yield return "PhobosPipeCarries names " + good + ", which is no gas, liquid or grade of heat our pipes carry";
    }
}

/// <summary>
/// One store's join to a pipe. The whole underside of the building is laid with that pipe (Framework 0.760.0, the owner's direction of 17 Dec 2026, as the game's
/// own conduits and pipes are): a pipe beside any of its edge cells joins it, and nothing marks where (<see cref="MapComponent_PhobosPipes"/>).
/// </summary>
public class PlantPort
{
    [NoTranslate] public string vessel = "";
    /// <summary>The gas it is for. None, for a holder: it takes whatever comes while it is empty, and then is for the gas it holds (Framework 0.432.0).</summary>
    public PhobosGasDef? gas;
    /// <summary>The liquid it is for, on our liquid pipes (Framework 0.743.0). None, with <see cref="pipe"/> Liquid, for a holder of any liquid its plant knows.</summary>
    public PhobosLiquidDef? liquid;
    /// <summary>
    /// The grade of heat it is for, on our heat mains (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM102). Such a port says how the
    /// heat goes: through <see cref="main"/>, as a share of what the plant loses (<see cref="ofLosses"/>), or, with neither, into a store with a heater.
    /// </summary>
    public PhobosHeatGradeDef? heat;
    /// <summary>The Main device between the vessel and the heat main: it gives heat, takes it, or, with the role Holds, does either as the vessel is hotter or cooler.</summary>
    [NoTranslate] public string main = "";
    /// <summary>
    /// The share of what the whole plant loses to the air that a heat exchanger could catch for the main instead, 0 to 1, given only while the vessel named is hot
    /// enough: what goes to a main then warms no room. Nothing in the plant itself changes.
    /// </summary>
    public float ofLosses;
    /// <summary>
    /// It is only there to be rid of heat (Framework 0.1040.0; docs/development/machines-and-chemistry/works-heat.md, HM123): a cooling tower. It gets what is left
    /// once everybody else on the main is served, no fire is burned for it, and getting none is no trouble.
    /// </summary>
    public bool spare;
    /// <summary>Which pipe a holder joins when it names no good: the gas pipe unless it says otherwise.</summary>
    public PipeKind pipe;
    public PortRole role;
    /// <summary>
    /// For a holder on the gas pipe, a bulk store beside the works (Framework 0.858.0): it takes only the gases its plant knows, and fills the machines on its pipe
    /// to full, as a fuel tank does on the liquid pipe, where a gas holder is only levelled with them. A store hundreds of times a machine's inlet would
    /// otherwise leave that inlet as empty as itself. A cold sphere of ammonia.
    /// </summary>
    public bool bulk;
    /// <summary>An upgrade the store joins its pipe only with (Framework 0.774.0): the lime kiln's oil burner takes asphalt only once it is fitted. None, always.</summary>
    [NoTranslate] public string needs = "";

    public PipeKind Kind => heat != null ? PipeKind.Heat : liquid != null ? (liquid.heated ? PipeKind.Heated : PipeKind.Liquid) : gas != null ? PipeKind.Gas : pipe;
    /// <summary>The good it is for, gas, liquid or a grade of heat; null for a holder.</summary>
    public PhobosPipedDef? Good => heat != null ? heat : liquid != null ? liquid : gas;

    /// <summary>What is wrong with a port on a heat main.</summary>
    internal IEnumerable<string> HeatErrors(PlantSpec plant)
    {
        string where = "the port of " + vessel + " on " + heat!.defName;
        int at = plant.Vessel(vessel);
        if (at < 0) yield return where + " is on no vessel of the plant";
        if (gas != null || liquid != null) yield return where + " names a gas or a liquid too, and a port joins one pipe";
        if (spare && (main == "" || role != PortRole.Takes)) yield return where + " takes spare heat only, so its role must be Takes and it goes through a Main";
        if (main != "")
        {
            int device = plant.Device(main);
            if (device < 0 || plant.devices[device].kind != ProcessDeviceKind.Main) yield return where + " goes through " + main + ", which is no Main device of the plant";
            else if (plant.devices[device].from != vessel) yield return where + " goes through " + main + ", which is on another vessel";
            if (ofLosses != 0) yield return where + " has a Main and a share of losses, and one is enough";
        }
        else if (ofLosses != 0)
        {
            if (ofLosses is < 0f or > 1f) yield return where + " gives a share of losses that is not from 0 to 1";
            if (role != PortRole.Gives) yield return where + " gives a share of losses, so its role must be Gives";
            if (at >= 0 && plant.vessels[at].store) yield return where + " is a share of losses while a store is hot, and a store has no heat of its own";
        }
        else if (role != PortRole.Takes || (at >= 0 && plant.vessels[at].heating == null)) yield return where + " has no Main and no share of losses, so it can only take, for a store with heating figures";
    }
}
