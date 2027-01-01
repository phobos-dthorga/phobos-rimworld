using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using System.Xml.XPath;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The substances, reactions and plants our mods ship, read from their own XML as the game would read them: so what is tested is what ships. A field the
/// classes have not, or a number that is not one, fails the read. Our own patches that add to a plant's Def are laid on first (Framework 0.774.0), so a plant
/// that a tie-in gives more to (the lime kiln's oil burner, with Rimefeller) is tested as it ships with that mod; a patch that removes or replaces is not.
/// </summary>
public static class ShippedPlants
{
    public static readonly Dictionary<string, SubstanceFigures> Substances = new();
    public static readonly Dictionary<string, ReactionFigures> Reactions = new();
    /// <summary>For each substance: whether it is marked invented, its structure, and where each figure came from (none, for one that says it in one line).</summary>
    public static readonly Dictionary<string, (bool Invented, string Structure, SubstanceSources? Sources)> SubstanceSources = new();
    public static readonly Dictionary<string, PlantSpec> Plants = new();
    /// <summary>The live picture of each plant that has one.</summary>
    public static readonly Dictionary<string, PlantViewSpec> Views = new();
    public static readonly Dictionary<string, SceneColour> Colours = new();
    /// <summary>For each gas of the pipes, everything that may come along in it.</summary>
    public static readonly Dictionary<string, List<string>> Gases = new();
    /// <summary>What each plant that shows anything on the map shows there.</summary>
    public static readonly Dictionary<string, PlantMapSpec> Maps = new();
    /// <summary>What each plant that sounds like anything sounds like, and the game's sounds it names, at its hatches and its fire too.</summary>
    public static readonly Dictionary<string, List<PlantSoundSpec>> Sounds = new();
    public static readonly HashSet<string> SoundDefs = new(), SoundsNamed = new();
    /// <summary>For each plant, the stores that join a gas pipe, and which gas; "" for a holder's, which takes any.</summary>
    public static readonly Dictionary<string, List<(string vessel, string gas, PortRole role)>> Ports = new();
    /// <summary>For each liquid of the pipes (Framework 0.743.0, TF3), everything that may come along in it.</summary>
    public static readonly Dictionary<string, List<string>> Liquids = new();
    /// <summary>For each plant, the stores that join a liquid pipe or the heated pipe (TF8), and which liquid; "" for a holder's, which takes any its plant knows.</summary>
    public static readonly Dictionary<string, List<(string vessel, string liquid, PortRole role)>> LiquidPorts = new();
    /// <summary>For each plant, its joins to heat mains (Framework 0.1027.0): the vessel, the grade, the Main device or "", the share of its losses, and the way.</summary>
    public static readonly Dictionary<string, List<(string vessel, string grade, string main, double ofLosses, PortRole role)>> HeatPorts = new();
    /// <summary>For each grade of heat, its degrees and what a cell of its pipe loses, watts a kelvin.</summary>
    public static readonly Dictionary<string, (double celsius, double loses)> Grades = new();
    /// <summary>The plants with a bulk store on the gas pipe (Framework 0.858.0), which takes only the gases its plant knows.</summary>
    public static readonly HashSet<string> BulkStores = new();
    /// <summary>For each plant, its hatches and wells: the store, the substance and whether goods come out of it.</summary>
    public static readonly Dictionary<string, List<(string vessel, string substance, bool gives)>> Hatches = new();
    /// <summary>For each plant, the parts that can be mended and the vessel each waits for to cool, or none.</summary>
    public static readonly Dictionary<string, List<(string part, string cools, bool whole)>> Services = new();
    /// <summary>For each plant that needs a head for it, the part that is its adjustment.</summary>
    public static readonly Dictionary<string, string> Cares = new();
    /// <summary>For each upgrade, the plants it fits and what it changes.</summary>
    public static readonly Dictionary<string, (List<string> plants, List<PlantChange> changes)> Upgrades = new();
    /// <summary>For each building that is a plant's smaller or larger make, the plant and what it changes (Framework 0.1050.0): the shorter rotary kilns.</summary>
    public static readonly Dictionary<string, (string plant, List<PlantChange> changes)> Makes = new();
    /// <summary>For each building that sends neutrons to a works beside it (Framework 0.1069.0): how many moles an hour, and the nuclear changes that make them.</summary>
    public static readonly Dictionary<string, (double perHour, List<NuclearChangeFigures> bornBy)> NeutronSources = new();
    /// <summary>What each named Def says its figures come from.</summary>
    public static readonly Dictionary<string, string> Sources = new();

    static ShippedPlants()
    {
        // In one order on every system: a tie-in's patches put their fuels in the order they are laid.
        // A mod being built waits beside the finished ones (mods-in-progress/README.md), and its figures are held to the same.
        string[] files = new[] { "mods", "mods-in-progress" }.Select(folder => Path.Combine(Root(), folder)).Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.xml", SearchOption.AllDirectories)).Order(StringComparer.Ordinal).ToArray();
        var defs = new XDocument(new XElement("Defs"));
        foreach (string file in files)
        {
            if (!file.Contains(Path.DirectorySeparatorChar + "Defs" + Path.DirectorySeparatorChar)) continue;
            string text = File.ReadAllText(file);
            if (!text.Contains("Phobos.Framework.Plants.") && !text.Contains("<SoundDef ")) continue;
            defs.Root!.Add(XDocument.Parse(text).Root!.Elements());
        }
        foreach (string file in files.Where(file => file.Contains(Path.DirectorySeparatorChar + "Patches" + Path.DirectorySeparatorChar)))
        {
            string text = File.ReadAllText(file);
            if (text.Contains("Phobos.Framework.Plants.PhobosPlantDef[")) Patch(defs, XDocument.Parse(text).Root!);
        }
        foreach (XElement def in defs.Root!.Elements()) Def(def);
    }

    /// <summary>Lays a patch file's adds and inserts on the plants' Defs, as the game would with its mod active.</summary>
    static void Patch(XDocument defs, XElement patch)
    {
        foreach (XElement operation in patch.DescendantsAndSelf().Where(element => element.Attribute("Class") is { } kind && kind.Value is "PatchOperationAdd" or "PatchOperationInsert"))
        {
            string xpath = operation.Element("xpath")?.Value.Trim().TrimStart('/') ?? "";
            if (!xpath.StartsWith("Defs/Phobos.Framework.Plants.", StringComparison.Ordinal) || operation.Element("value") is not { } value) continue;
            List<XElement> found = defs.XPathSelectElements("/" + xpath).ToList();
            if (found.Count == 0) throw new InvalidOperationException("A patch finds nothing at " + xpath);
            foreach (XElement at in found)
            {
                IEnumerable<XElement> added = value.Elements().Select(element => new XElement(element));
                if (operation.Attribute("Class")!.Value == "PatchOperationAdd") at.Add(added);
                else at.AddBeforeSelf(added);
            }
        }
    }

    static double Figure(XElement li, string field) => double.Parse(li.Element(field)?.Value ?? "0", CultureInfo.InvariantCulture);

    static void Def(XElement def)
    {
        string name = def.Element("defName")?.Value ?? "";
        if (def.Element("source") is { } source) Sources[name] = source.Value;
        switch (def.Name.LocalName)
        {
            case "Phobos.Framework.Plants.PhobosSubstanceDef":
                Substances[name] = Read<SubstanceFigures>(def.Element("figures")!);
                SubstanceSources[name] = (def.Element("invented")?.Value.Trim() == "true", def.Element("structure")?.Value.Trim() ?? "",
                    def.Element("sources") is { } sources ? Read<SubstanceSources>(sources) : null);
                double[] colour = def.Element("colour")!.Value.Trim('(', ')', ' ').Split(',').Select(part => double.Parse(part, CultureInfo.InvariantCulture) / 255).ToArray();
                Colours[name] = new SceneColour(colour[0], colour[1], colour[2]);
                break;
            case "Phobos.Framework.Plants.PhobosReactionDef":
                Reactions[name] = Read<ReactionFigures>(def.Element("figures")!);
                break;
            case "Phobos.Framework.Plants.PhobosPlantDef":
                Plants[name] = Read<PlantSpec>(def.Element("plant")!);
                HeatPorts[name] = def.Elements("ports").Elements("li").Where(li => li.Element("heat") != null)
                    .Select(li => (li.Element("vessel")!.Value, li.Element("heat")!.Value, li.Element("main")?.Value ?? "", Figure(li, "ofLosses"), Enum.Parse<PortRole>(li.Element("role")!.Value))).ToList();
                bool Liquid(XElement li) => li.Element("liquid") != null || li.Element("pipe")?.Value is "Liquid" or "Heated";
                Ports[name] = def.Elements("ports").Elements("li").Where(li => !Liquid(li) && li.Element("heat") == null).Select(li => (li.Element("vessel")!.Value, li.Element("gas")?.Value ?? "", Enum.Parse<PortRole>(li.Element("role")!.Value))).ToList();
                if (def.Elements("ports").Elements("li").Any(li => li.Element("bulk")?.Value == "true")) BulkStores.Add(name);
                LiquidPorts[name] = def.Elements("ports").Elements("li").Where(Liquid).Select(li => (li.Element("vessel")!.Value, li.Element("liquid")?.Value ?? "", Enum.Parse<PortRole>(li.Element("role")!.Value))).ToList();
                Hatches[name] = def.Elements("hatches").Concat(def.Elements("wells")).Elements("li")
                    .Select(li => (li.Element("vessel")!.Value, li.Element("substance")!.Value, li.Element("gives")?.Value == "true")).ToList();
                Services[name] = def.Elements("services").Elements("li")
                    .Select(li => (li.Element("part")!.Value, li.Element("coolVessel")?.Value ?? "", li.Element("whole")?.Value == "true")).ToList();
                if (def.Element("view") is { } view) Views[name] = Read<PlantViewSpec>(view);
                if (def.Element("map") is { } map) Maps[name] = Read<PlantMapSpec>(map);
                Sound(name, def);
                if (def.Element("care")?.Element("part") is { } care) Cares[name] = care.Value;
                break;
            case "SoundDef":
                SoundDefs.Add(name);
                break;
            case "Phobos.Framework.Plants.PhobosGasDef":
                Gases[name] = def.Element("substances")!.Elements("li").Select(li => li.Value).ToList();
                break;
            case "Phobos.Framework.Plants.PhobosHeatGradeDef":
                Grades[name] = (double.Parse(def.Element("celsius")!.Value, CultureInfo.InvariantCulture), double.Parse(def.Element("lossWattsPerKelvin")!.Value, CultureInfo.InvariantCulture));
                break;
            case "Phobos.Framework.Plants.PhobosLiquidDef":
                Liquids[name] = def.Element("substances")!.Elements("li").Select(li => li.Value).ToList();
                break;
            default:
                foreach (XElement comp in def.Elements("comps").Elements("li").Where(li => li.Element("neutronsPerHour") != null))
                {
                    NeutronSources[name] = (Figure(comp, "neutronsPerHour"), comp.Element("bornBy") is { } born ? Read<List<NuclearChangeFigures>>(born) : new List<NuclearChangeFigures>());
                }
                foreach (XElement comp in def.Elements("comps").Elements("li").Where(li => li.Element("plant") != null && li.Element("changes") != null))
                {
                    Makes[name] = (comp.Element("plant")!.Value, Read<List<PlantChange>>(comp.Element("changes")!));
                }
                foreach (XElement extension in def.Descendants("li").Where(li => (string?)li.Attribute("Class") == "Phobos.Framework.Plants.PhobosPlantChangesExtension"))
                {
                    Upgrades[name] = (extension.Elements("plants").Elements("li").Select(li => li.Value).ToList(), Read<List<PlantChange>>(extension.Element("changes")!));
                }
                break;
        }
    }

    /// <summary>The game's sound beside each, and the sign seen with it, are the game side's to read (PlantSound).</summary>
    static void Sound(string name, XElement def)
    {
        SoundsNamed.UnionWith(def.Descendants("sound").Where(sound => !sound.HasElements && sound.Parent!.Name.LocalName == "li" && sound.Parent.Parent!.Name.LocalName is "sounds" or "hatches")
            .Concat(def.Elements("lightSound")).Select(sound => sound.Value));
        if (def.Element("sounds") is not { } sounds) return;
        var copy = new XElement(sounds);
        copy.Elements("li").Elements("sound").Remove();
        copy.Elements("li").Elements("sign").Remove();
        Sounds[name] = Read<List<PlantSoundSpec>>(copy);
    }

    public static PlantRun Make(string plant, double celsius = 15)
    {
        PlantRun? run = PlantRun.Make(Plants[plant], key => Substances.GetValueOrDefault(key), key => Reactions.GetValueOrDefault(key), PlantSpec.Kelvin(celsius), out string error);
        return run ?? throw new InvalidOperationException(plant + ": " + error);
    }

    /// <summary>Gives a plant all it wants and takes away what it makes, as a well-run colony would: what it keeps is what it holds itself.</summary>
    public static void Feed(string plant, PlantRun run)
    {
        void Fill(string vessel, string substance, double moles) => run.VesselOf(vessel).Moles[run.SubstanceOf("PhobosMatter_" + substance)] = moles;
        switch (plant)
        {
            case "PhobosPlant_LimeKiln":
                Fill("stone", "Limestone", 900);
                Fill("wood", "Wood", 380);
                Fill("gas", "CarbonDioxide", 0);
                break;
            case "PhobosPlant_HydrogenCell":
                Fill("water", "Water", 5500);
                Fill("gas", "Hydrogen", 0);
                // What its heavy water cascade draws from, once it is fitted.
                Fill("trace", "HeavyWater", 15);
                break;
            case "PhobosPlant_Fusor":
                Fill("water", "HeavyWater", 599);
                run.Called = true;
                break;
            case "PhobosPlant_HeavyWaterPlant":
                Fill("water", "Water", 3300);
                Fill("trace", "HeavyWater", 50);
                Fill("gas", "HydrogenSulphide", 290);
                Array.Clear(run.VesselOf("tank").Moles);
                break;
            case "PhobosPlant_AirSeparator":
                Array.Clear(run.VesselOf("gas").Moles);
                break;
            case "PhobosPlant_AmmoniaConverter":
                Fill("hydrogen", "Hydrogen", 100);
                Fill("nitrogen", "Nitrogen", 49.4);
                Fill("nitrogen", "Argon", 0.6);
                Fill("ammonia", "LiquidAmmonia", 0);
                break;
            case "PhobosPlant_UreaWorks":
                Fill("gas", "CarbonDioxide", 110);
                Fill("ammonia", "LiquidAmmonia", 700);
                Array.Clear(run.VesselOf("sacks").Moles);
                break;
            case "PhobosPlant_LeachingTank":
                Fill("ore", "Colemanite", 180);
                Fill("water", "Water", 5500);
                Fill("gas", "CarbonDioxide", 110);
                Array.Clear(run.VesselOf("acid").Moles);
                Array.Clear(run.VesselOf("lime").Moles);
                break;
            case "PhobosPlant_RoastingFurnace":
                Fill("acid", "BoricAcid", 800);
                Array.Clear(run.VesselOf("glass").Moles);
                break;
            case "PhobosPlant_HydrideLine":
                Fill("glass", "BoronGlass", 250);
                Fill("charcoal", "Charcoal", 1000);
                Fill("chlorine", "Chlorine", 390);
                Fill("hydrogen", "Hydrogen", 90);
                Fill("water", "Water", 2900);
                Array.Clear(run.VesselOf("acid").Moles);
                Array.Clear(run.VesselOf("hydride").Moles);
                break;
            case "PhobosPlant_CageReactor":
                Fill("hydride", "Decaborane", 49);
                Fill("carbide", "CalciumCarbide", 94);
                Fill("water", "Water", 540);
                Array.Clear(run.VesselOf("cage").Moles);
                break;
            case "PhobosPlant_NeutroamineKettle":
                // Begun as soon as it can be, shone on as the fusor would whenever it asks, and emptied when it is ready.
                Fill("cage", "Carborane", 20);
                Fill("oxygen", "LiquidOxygen", 312);
                Fill("ammonia", "LiquidAmmonia", 700);
                run.Batch!.Begin();
                run.Neutrons = run.WantsNeutrons ? 0.000026 : 0;
                if (run.Batch.Now?.key == "ready") Array.Clear(run.VesselOf("pot").Moles);
                break;
            case "PhobosPlant_Fermenter":
                // Its hopper kept full of protein, a culture at full strength, and the drum emptied as a hauler would.
                Fill("hopper", "Lysine", 20);
                run.VesselOf("tank").CatalystActivity = 1;
                Fill("drum", "Cadaverine", 0);
                break;
            case "PhobosPlant_Extractor":
                // All three goods and its solvent to hand, a batch of neutroamine begun, and the tank emptied when it is ready.
                Fill("feed", "Cadaverine", 30);
                Fill("amine", "Cadaverine", 15);
                Fill("yayo", "Stimulant", 2);
                Fill("solvent", "Kerosene", 110);
                run.Batch!.Begin();
                if (run.Batch.Now?.key == "ready") Array.Clear(run.VesselOf("tank").Moles);
                break;
            case "PhobosPlant_RotaryKiln":
                // Its hoppers and its chemfuel tank kept full, the tank split as its hatch splits it; what it makes taken away, and its steam used.
                Fill("stone", "Limestone", 7000);
                Fill("sand", "Silica", 3000);
                Fill("chemfuel", "Naphtha", 300);
                Fill("chemfuel", "Kerosene", 264);
                Fill("chemfuel", "GasOil", 110);
                foreach (string store in new[] { "clinker", "lime" }) Array.Clear(run.VesselOf(store).Moles);
                Take(run, 10, on: "steam");
                break;
            case "PhobosPlant_BlastFurnace":
                // Its bins kept full, and everything it makes carried off. Tapping it is Tap's.
                Fill("ore", "Haematite", 5800);
                Fill("ore", "Silica", 1160);
                Fill("flux", "Limestone", 1450);
                Fill("charcoal", "Charcoal", 5400);
                foreach (string store in new[] { "pigs", "slag", "gas" }) Array.Clear(run.VesselOf(store).Moles);
                break;
            case "PhobosPlant_SteelConverter":
                Fill("pigs", "PigIron", 2600);
                Fill("scrap", "Steel", 4500);
                Fill("charcoal", "Charcoal", 850);
                Fill("oxygen", "LiquidOxygen", 5000);
                Array.Clear(run.VesselOf("billets").Moles);
                Take(run, 20, on: "steam");
                break;
            case "PhobosPlant_OpenHearth":
                Fill("pigs", "PigIron", 2600);
                Fill("scrap", "Steel", 8800);
                Fill("gas", "CarbonMonoxide", 185);
                Array.Clear(run.VesselOf("billets").Moles);
                break;
            case "PhobosPlant_CellHall":
                // Full brine, and everything it makes taken away. Its evaporator has steam once it is fitted.
                Fill("brine", "Salt", 2300);
                Fill("brine", "Water", 21000);
                Fill("brine", "Hardness", 0.5);
                foreach (string store in new[] { "chlorine", "hydrogen", "strong" }) Array.Clear(run.VesselOf(store).Moles);
                // The evaporator is before the pipe.
                if (run.DeviceOf("panIn").Working <= 0) Array.Clear(run.VesselOf("liquor").Moles);
                Gets(run, "steamIn", 1000);
                break;
            case "PhobosPlant_MercuryHall":
                // As the membrane hall's, on brine as hard as it comes.
                Fill("brine", "Salt", 1500);
                Fill("brine", "Water", 11900);
                Fill("brine", "Hardness", 6);
                foreach (string store in new[] { "chlorine", "hydrogen", "liquor" }) Array.Clear(run.VesselOf(store).Moles);
                break;
            case "PhobosPlant_BrineSaturator":
                Fill("salt", "Salt", 9000);
                Fill("salt", "Hardness", 19);
                Fill("ash", "SodaAsh", 370);
                Fill("water", "Water", 15000);
                Array.Clear(run.VesselOf("brine").Moles);
                break;
            case "PhobosPlant_ChlorineAbsorber":
                Fill("caustic", "CausticSoda", 690);
                Fill("caustic", "Water", 3250);
                Fill("chlorine", "Chlorine", 95);
                Fill("water", "Water", 5500);
                Array.Clear(run.VesselOf("bleach").Moles);
                break;
            case "PhobosPlant_AcidBurner":
                Fill("hydrogen", "Hydrogen", 38);
                Fill("chlorine", "Chlorine", 38);
                Fill("water", "Water", 2900);
                Array.Clear(run.VesselOf("acid").Moles);
                break;
            case "PhobosPlant_CementMill":
                Fill("clinker", "Clinker", 620);
                Array.Clear(run.VesselOf("cement").Moles);
                break;
            case "PhobosPlant_CharcoalRetort":
                Fill("wood", "Wood", 3700);
                foreach (string store in new[] { "charcoal", "tar", "acid", "spirit" }) Array.Clear(run.VesselOf(store).Moles);
                break;
            case "PhobosPlant_BoneWorks":
                Bodies(run, 300);
                Fill("wood", "Wood", 380);
                foreach (string store in new[] { "tallow", "meal" }) Array.Clear(run.VesselOf(store).Moles);
                break;
            case "PhobosPlant_KeroseneStill":
                // 135 kg of chemfuel in its tank, split as the still's hatch splits it; both drums emptied.
                Fill("feed", "Naphtha", 404);
                Fill("feed", "Kerosene", 357);
                Fill("feed", "GasOil", 149);
                Array.Clear(run.VesselOf("kerosene").Moles);
                Array.Clear(run.VesselOf("ends").Moles);
                break;
            case "PhobosPlant_CrudeColumn":
                // 300 kg of crude in its tank, split as its pipeline link splits it; every drum emptied, as the pipeline, the gas pipes and haulers would.
                Fill("feed", "Propane", 136);
                Fill("feed", "Naphtha", 599);
                Fill("feed", "Kerosene", 211);
                Fill("feed", "GasOil", 305);
                Fill("feed", "Residue", 305);
                foreach (string drum in new[] { "kerosene", "ends", "residue", "gas" }) Array.Clear(run.VesselOf(drum).Moles);
                break;
            case "PhobosPlant_WorksBoiler":
                Fill("wood", "Wood", 950);
                Fill("water", "Water", 5500);
                Take(run, 20);
                break;
            case "PhobosPlant_BoilerHouse":
                Fill("wood", "Wood", 3800);
                Fill("water", "Water", 22000);
                Take(run, 80);
                break;
            case "PhobosPlant_TurbineHouse":
                // All the high steam it asks for, and somebody to take all it gives on, whichever way.
                Gets(run, "steamIn", 1000);
                Take(run, 1000, on: "lowOut");
                Take(run, 1000, on: "warmOut");
                break;
            case "PhobosPlant_CoolingTower":
                Fill("basin", "Water", 80000);
                Gets(run, "take", 1000);
                break;
            case "PhobosPlant_ArcFurnace":
                Fill("basket", "Steel", 13400);
                Array.Clear(run.VesselOf("billets").Moles);
                run.Struck = true;
                break;
            case "PhobosPlant_CryogenicAirPlant":
                Array.Clear(run.VesselOf("nitrogen").Moles);
                Array.Clear(run.VesselOf("oxygen").Moles);
                break;
            default:
                throw new InvalidOperationException("nobody has said how to feed " + plant);
        }
    }

    /// <summary>Taps a blast furnace once it asks for it, as whoever does basic work would (Framework 0.1053.0); nothing on any other plant.</summary>
    public static void Tap(PlantRun run)
    {
        if (run.Spec != Plants[Furnace]) return;
        int hole = run.Spec.Part(Cares[Furnace]);
        if (run.HealthOf(hole) <= 0.35) run.SetHealth(hole, 1);
    }

    /// <summary>The one machine whose care is hands' work (Framework 0.1053.0): left alone it stops, where the others only cost a little more.</summary>
    public const string Furnace = "PhobosPlant_BlastFurnace";

    /// <summary>So many kilograms of bodies on a bone works' loading floor, lean ones unless said otherwise, in place of what lay there.</summary>
    public static void Bodies(PlantRun run, double kilograms, double fat = BodyRule.UsualFat, double bone = BodyRule.UsualBone, bool dried = false)
    {
        BodyParts parts = BodyRule.Of(kilograms, fat, bone, dried);
        double[] moles = run.VesselOf("bodies").Moles;
        void Lay(string substance, double kg)
        {
            int at = run.SubstanceOf("PhobosMatter_" + substance);
            moles[at] = kg * 1000 / run.Plant.Substances[at].MolarMass;
        }
        Lay("Tallow", parts.Tallow);
        Lay("BoneMeal", parts.Bone);
        Lay("Water", parts.Water);
        Lay("Leavings", parts.Leavings);
    }

    /// <summary>
    /// Settles a plant's own heat main, or the one named, for one look, as its net would with these kilowatts asked of it, or with nobody asking; what it gave,
    /// in kilowatts.
    /// </summary>
    public static double Take(PlantRun run, double kilowatts, double hours = 0.1, string on = "")
    {
        int main = on == "" ? run.HeatProduct : run.Spec.Device(on);
        double given = Math.Min(kilowatts, run.HeatOffer(main, Grade(run, main), hours * 3600));
        run.SettleHeat(main, given, kilowatts > 0, hours * 3600);
        return given;
    }

    /// <summary>Settles a main that takes, for one look, with so many kilowatts there for it; what it took.</summary>
    public static double Gets(PlantRun run, string main, double kilowatts, double hours = 0.1)
    {
        int at = run.Spec.Device(main);
        double taken = Math.Min(kilowatts, run.HeatAsk(at, Grade(run, at), hours * 3600));
        run.SettleHeat(at, -taken, true, hours * 3600);
        return taken;
    }

    /// <summary>The heat of the net a plant's main joins, kelvin.</summary>
    static double Grade(PlantRun run, int main)
    {
        string plant = Plants.First(each => each.Value == run.Spec).Key;
        return PlantSpec.Kelvin(Grades[HeatPorts[plant].Single(port => port.main == run.Spec.devices[main].key).grade].celsius);
    }

    /// <summary>Somebody who knows their work sees to its adjustment, where it has one.</summary>
    public static void Tend(PlantRun run)
    {
        if (Cares.GetValueOrDefault(Plants.First(plant => plant.Value == run.Spec).Key) is { } part) run.SetHealth(run.Spec.Part(part), PlantCareRule.After(run.HealthOf(run.Spec.Part(part)), 10));
    }

    static T Read<T>(XElement element) => (T)Read(typeof(T), element);

    static object Read(Type type, XElement element)
    {
        string text = element.Value.Trim();
        if (type == typeof(string)) return text;
        if (type == typeof(double)) return double.Parse(text, CultureInfo.InvariantCulture);
        if (type == typeof(int)) return int.Parse(text, CultureInfo.InvariantCulture);
        if (type == typeof(bool)) return bool.Parse(text);
        if (type.IsEnum) return Enum.Parse(type, text);
        object made = Activator.CreateInstance(type)!;
        if (made is IList list)
        {
            foreach (XElement li in element.Elements()) list.Add(Read(type.GetGenericArguments()[0], li));
            return made;
        }
        foreach (XElement child in element.Elements())
        {
            FieldInfo field = type.GetField(child.Name.LocalName) ?? throw new InvalidDataException(type.Name + " has no field called " + child.Name.LocalName);
            field.SetValue(made, Read(field.FieldType, child));
        }
        return made;
    }

    static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));
}
