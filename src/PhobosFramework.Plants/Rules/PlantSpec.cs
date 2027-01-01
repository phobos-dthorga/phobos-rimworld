using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

// What a plant is, as plain data (Framework 0.423.0; docs/development/building-systems.md, BS1): the game reads these classes straight from a
// mod's XML and the tests read the same files, so what is tested is what ships. Field names are the XML's, so they begin small and stay as they
// are once shipped. Temperatures are written in °C and kept in kelvin.

/// <summary>A heat capacity over a range, as the NIST Chemistry WebBook prints it (<see cref="HeatRange"/>); from and to are in kelvin, as there.</summary>
public class HeatRangeSpec
{
    public double from, to, a, b, c, d, e;
}

/// <summary>A substance and a number of something: moles, a power, a share.</summary>
public class SubstanceAmount
{
    public string substance = "";
    public double amount = 1;
}

/// <summary>The measured figures of one state of one compound (<see cref="Substance"/>).</summary>
public class SubstanceFigures
{
    public string formula = "";
    public MatterPhase phase;
    /// <summary>Formation enthalpy at 25 °C, kJ/mol.</summary>
    public double formationKj;
    /// <summary>Standard entropy at 25 °C and 1 bar, J/(mol K).</summary>
    public double entropy;
    /// <summary>Grams a cubic centimetre, for a liquid or a solid.</summary>
    public double density;
    public List<HeatRangeSpec> heat = new();
    /// <summary>Its share of the open air, by moles.</summary>
    public double airShare;

    public Substance Build(string key)
    {
        var ranges = new HeatRange[heat.Count];
        for (int i = 0; i < ranges.Length; i++) ranges[i] = new HeatRange(heat[i].from, heat[i].to, heat[i].a, heat[i].b, heat[i].c, heat[i].d, heat[i].e);
        return new Substance(key, formula, phase, formationKj, entropy, density, ranges);
    }
}

/// <summary>A reaction's own figures (<see cref="Reaction"/>): what it uses and makes, and how fast. Its heat and where it stops are worked out.</summary>
public class ReactionFigures
{
    public List<SubstanceAmount> uses = new();
    public List<SubstanceAmount> makes = new();
    public RateBasis basis;
    /// <summary>Moles of reaction an hour for each of the basis, at <see cref="rateCelsius"/> and 1 bar. 0 for one that happens only where a device drives it.</summary>
    public double rate;
    public double rateCelsius = 25;
    public double activationKj;
    /// <summary>The rate is the reverse reaction's (<see cref="Reaction.RateOfReverse"/>).</summary>
    public bool rateOfReverse;
    /// <summary>The power of each pressure or strength its speed leans on.</summary>
    public List<SubstanceAmount> leansOn = new();
    /// <summary>Gases that block its catalyst: how much each bar slows it.</summary>
    public List<SubstanceAmount> blockedBy = new();
    /// <summary>A nuclear step (Framework 0.1018.0): the atom that changes, and into what. It has no rate: a neutron source drives it. None for chemistry.</summary>
    public NuclearFigures? nuclear;

    /// <summary>The reaction over a plant's substances, or null with the one it lacks.</summary>
    public Reaction? Build(string key, IReadOnlyList<Substance> substances, out string lacks)
    {
        lacks = "";
        var terms = new List<ReactionTerm>();
        foreach (SubstanceAmount used in uses) terms.Add(new ReactionTerm(Find(substances, used.substance, ref lacks), -used.amount));
        foreach (SubstanceAmount made in makes) terms.Add(new ReactionTerm(Find(substances, made.substance, ref lacks), made.amount));
        var orders = new (int, double)[leansOn.Count];
        for (int i = 0; i < orders.Length; i++) orders[i] = (Find(substances, leansOn[i].substance, ref lacks), leansOn[i].amount);
        // A poison a plant never holds cannot reach it, so it is left out rather than asked for.
        var blockers = new List<(int, double)>();
        foreach (SubstanceAmount blocker in blockedBy)
        {
            string absent = "";
            int at = Find(substances, blocker.substance, ref absent);
            if (absent == "") blockers.Add((at, blocker.amount));
        }
        if (lacks != "") return null;
        return new Reaction(key, substances, terms.ToArray())
        {
            Basis = basis, RateAt = rate, ReferenceKelvin = PlantSpec.Kelvin(rateCelsius), Activation = activationKj * 1000, RateOfReverse = rateOfReverse,
            Orders = orders, Blockers = blockers.ToArray(), Nuclear = nuclear == null ? null : NuclearStep.Make(nuclear, substances, terms, out _),
        };
    }

    static int Find(IReadOnlyList<Substance> substances, string key, ref string lacks)
    {
        for (int i = 0; i < substances.Count; i++)
        {
            if (substances[i].Key == key) return i;
        }
        lacks = key;
        return 0;
    }
}

/// <summary>A space in a plant (<see cref="ProcessVessel"/>).</summary>
public class VesselSpec
{
    public string key = "", label = "";
    public double litres = 1;
    /// <summary>The heat its walls and packing take, kilojoules a kelvin.</summary>
    public double wallKj;
    /// <summary>A tank, hopper or holder: at the outside's heat, nothing reacts, <see cref="room"/> moles at most.</summary>
    public bool store;
    public double room;
    /// <summary>For a store, the share of what it holds lost each day by itself (Framework 0.741.0): a cold sphere's boil-off, vented to the open air.</summary>
    public double lossPerDay;
    /// <summary>The share lost each day of a substance that boils off at another rate than <see cref="lossPerDay"/> (Framework 0.858.0): a cold sphere's ammonia.</summary>
    public List<SubstanceAmount> lossOf = new();
    /// <summary>For a store, what it does once holed (Framework 0.742.0, <see cref="StoreBreachRule"/>): leaks, or vents; none, and it loses nothing to blows.</summary>
    public BreachSpec? breach;
    /// <summary>For a store, a heater of its own that keeps it hot (Framework 0.744.0, <see cref="HeatedStoreRule"/>): an asphalt tank. None, and it keeps the weather's heat.</summary>
    public HeatingSpec? heating;
    /// <summary>
    /// For a store, what it holds goes round and comes back (Framework 0.1069.0), a heavy water plant's gas: the plant works with it and makes none, so a full one
    /// is never why it stands still, and an empty one is.
    /// </summary>
    public bool circulates;
    /// <summary>For a gas store, the bar it reads when full.</summary>
    public double fullBar = 1;
    public double catalystKg;
    /// <summary>The share of its activity a catalyst loses in an hour at <see cref="catalystCelsius"/>, and how steeply that rises with heat.</summary>
    public double catalystPerHour, catalystCelsius = 450, catalystActivationKj;
    /// <summary>What it holds when new, moles.</summary>
    public List<SubstanceAmount> holds = new();
}

/// <summary>A working part of a plant (<see cref="ProcessDevice"/>). A figure left out has no effect.</summary>
public class DeviceSpec
{
    public string key = "";
    /// <summary>
    /// A name it shares with others of the plant (Framework 0.1050.0): whatever changes a figure, or shows or sounds with a device, may name the group instead of each. A boiler's
    /// fires, one for each fuel, wear, foul and are put out alike.
    /// </summary>
    public string group = "";
    public ProcessDeviceKind kind;
    /// <summary>The vessels it works between; none is the open air.</summary>
    public string from = "", to = "";
    /// <summary>Kilowatts for a heater, cell, burner or chiller; kilowatts of heat for a turbine; kilowatts a kelvin for a wall or a heat main; moles an hour for a mover; moles an hour a bar for a valve;
    /// moles of neutrons an hour for a neutron source.</summary>
    public double rating;
    /// <summary>
    /// An upgrade it comes with (Framework 0.774.0): until that is fitted it is not there, so its rating may be 0, and the upgrade sets it. The lime kiln's oil
    /// burner. None, always there.
    /// </summary>
    public string needs = "";
    /// <summary>1 works, 0 does not until something sets it.</summary>
    public double working = 1;
    /// <summary>It needs no electricity: a chute, a hand-worked gate. Heaters, cells, chillers and movers need it otherwise.</summary>
    public bool unpowered;
    public List<string> only = new();
    /// <summary>What a membrane holds back, and the share of it, 0 to 1: what goes out through this device goes without that share of these.</summary>
    public List<string> holdsBack = new();
    public double heldBack;
    public double setCelsius = double.NaN;
    public double opensAtBar;
    public bool oneWay = true;
    public double mostBar, inletBar, mostMoles, mostFull, leastMoles;
    public double excessAir = 1.5, flueRecovery;
    /// <summary>
    /// Burner: the vessels its flue gas goes through once it has left the one it heats, in order, before it reaches the open air (Framework 0.1050.0;
    /// docs/development/machines-and-chemistry/kiln-and-cement.md, HM282): a kiln's zones, back up to its stack. In each it gives up <see cref="flueShare"/> of what it is hotter than
    /// that vessel by, or takes as much from one that is hotter. None, and it goes straight out.
    /// </summary>
    public List<string> flueThrough = new();
    public double flueShare = 0.5;
    /// <summary>Burner: a vessel the air it draws comes through first (Framework 0.1050.0), and the share of that vessel's heat above the air's that it brings back: a clinker cooler, a hot-blast stove.</summary>
    public string airThrough = "";
    public double airShare = 0.5;
    /// <summary>
    /// Burner: a mover that blows in air from outside, whose air it burns with (Framework 0.1053.0): that one brings in so much less, so nothing is blown twice. Oil at a blast
    /// furnace's tuyeres, which takes oxygen the charcoal would have had. None, and it draws its own.
    /// </summary>
    public string airFrom = "";
    /// <summary>Burner: it has a fan, so with the electricity gone it goes out (Framework 0.1050.0). Left out, a burner needs none.</summary>
    public bool fan;
    public string watch = "";
    public double watchBelow = double.NaN, watchAbove = double.NaN;
    public int together;
    /// <summary>
    /// Mover: another mover, or a cell (0.1055.0), above it in the list, that it keeps step with (Framework 0.1053.0): in each step it moves the same share of its rating as that one did of its
    /// own, and nothing while that one stands. Where it has nothing to move the other goes on alone. Slag that goes to the mill with clinker and never without it.
    /// </summary>
    public string pacedBy = "";
    /// <summary>A store that stops it while full (Framework 0.1055.0): the steam to an evaporator whose drum tank nobody has emptied, the gas to a burner whose acid tank is full.</summary>
    public string stopsFull = "";
    public double efficiency;
    public string reaction = "";
    public double kilowattHoursPerMole;
    /// <summary>Cell and neutron source: where each thing made goes; a vessel named "air" is the open air. What is not named stays in the vessel.</summary>
    public List<OutletSpec> outlets = new();
    /// <summary>
    /// Neutron source: how it makes its neutrons, as nuclear changes that happen equally often (Framework 0.1018.0). Their heat is worked out and counted with
    /// what the source must draw. None, for one whose own heat is not worth counting.
    /// </summary>
    public List<NuclearChangeFigures> bornBy = new();
    /// <summary>
    /// Burner: the heat main it fires for (Framework 0.1027.0): while nobody asks that main for heat, what it watches may fall to <see cref="restBelow"/>, °C,
    /// before it burns more. None, and it only follows what it watches.
    /// </summary>
    public string follows = "";
    public double restBelow = double.NaN;
    /// <summary>Burner: the least share of its rating it burns while lit, 0 to 1.</summary>
    public double least;
    /// <summary>Burner: another burner in the same fire box that sets it alight while it burns (Framework 0.1046.0): the leavings a bone works throws on its wood fire.</summary>
    public string kindledBy = "";
    /// <summary>Burner: it keeps a small flame of its own and needs nobody to light it (Framework 0.1053.0): a stove fired by the gas of the furnace it warms.</summary>
    public bool pilot;
    /// <summary>Main: the store it draws on for what goes with the heat (a boiler's water), and the kilograms with each kilowatt-hour. Such a main has a pump, so it needs electricity.</summary>
    public string feed = "";
    public double feedPerKwh;
    /// <summary>Wall: what it lets go to the air goes outdoors and warms no room: steam blown off.</summary>
    public bool outdoors;
    /// <summary>
    /// Heater: an arc that has to be struck (Framework 0.1045.0; docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM306): the kilowatts its power line
    /// must have to spare before it starts. Struck, it burns on at whatever it is turned to; it goes out with the power, and is struck again. 0 for none. One a plant at most.
    /// </summary>
    public double strikes;
    /// <summary>
    /// Neutron source: it stands outside the plant, in a building of its own, and the game says how many neutrons it sends (Framework 0.1069.0; <see cref="PlantRun.Neutrons"/>).
    /// Its rating here is what it is measured against, and its electricity and its heat are that building's. It drives its step while the plant asks and nothing otherwise.
    /// </summary>
    public bool linked;
    /// <summary>It works only while the plant is called for (Framework 0.1069.0; <see cref="PlantRun.Called"/>): a fusor's beam, while a kettle wants its neutrons.</summary>
    public bool onCall;
}

public class OutletSpec
{
    public string substance = "", vessel = "";
}

/// <summary>A figure of a vessel or a device that a control, an upgrade or a worn part may change.</summary>
public enum PlantFigure
{
    Working,
    Rating,
    SetCelsius,
    Efficiency,
    ExcessAir,
    FlueRecovery,
    /// <summary>A burner's: the share its flue gas gives each vessel it goes through (Framework 0.1050.0).</summary>
    FlueShare,
    /// <summary>A burner's: the share of a vessel's heat its air brings back (Framework 0.1050.0).</summary>
    AirShare,
    HeldBack,
    KilowattHoursPerMole,
    MostBar,
    MostMoles,
    LeastMoles,
    WatchBelow,
    WatchAbove,
    /// <summary>A burner's: what it lets fall to while nobody asks for its heat, and the least it burns (Framework 0.1027.0).</summary>
    RestBelow,
    Least,
    /// <summary>A vessel's size.</summary>
    Litres,
    /// <summary>A store's room, moles.</summary>
    Room,
    CatalystKg,
}

/// <summary>One change to one figure: first whatever sets it, then whatever multiplies it.</summary>
public class PlantChange
{
    /// <summary>The vessel or device, or a group of devices.</summary>
    public string at = "";
    public PlantFigure figure;
    public double set = double.NaN;
    public double times = 1;
}

/// <summary>What a part's wear does: between two healths the figure is multiplied by something between two numbers.</summary>
public class PartEffect
{
    public string at = "";
    public PlantFigure figure;
    /// <summary>The health below which it begins, and at which it is complete.</summary>
    public double from = 0.6, to = 0.05;
    /// <summary>What multiplies the figure while the part is sound, and once it has failed.</summary>
    public double sound = 1, failed;
}

/// <summary>What wears a part: work, heat and starting from cold.</summary>
public class WearSpec
{
    /// <summary>The share of its health lost in a day at full work.</summary>
    public double perDay;
    /// <summary>The device whose work counts; none wears it whenever the plant is hot or working.</summary>
    public string device = "";
    /// <summary>It wears faster when this vessel is hotter than <see cref="hardAbove"/>, twice as fast for every <see cref="doublesEvery"/> °C.</summary>
    public string vessel = "";
    public double hardAbove = double.NaN, doublesEvery = 50;
    /// <summary>
    /// Something that settles in it out of that vessel and never leaves (Framework 0.1055.0; docs/development/machines-and-chemistry/cell-hall.md, HM145): it wears twice as fast with this many
    /// moles in each litre of the vessel, three times with twice as many. It goes with the old part when that is mended or changed. The hardness of brine in a cell's membranes.
    /// </summary>
    public SubstanceAmount? harmedBy;
    /// <summary>The share lost each time that vessel heats past <see cref="startAbove"/> from cold.</summary>
    public double perStart;
    public double startAbove = double.NaN;
}

/// <summary>A part with a health: what it is, what wears it and what it does as it wears.</summary>
public class PartSpec
{
    public string key = "", label = "", description = "";
    /// <summary>For a catalyst: the vessel it is in, whose activity is its health.</summary>
    public string catalyst = "";
    public WearSpec wear = new();
    public List<PartEffect> does = new();
}

public class ControlOption
{
    public string key = "", label = "";
    /// <summary>The plant is meant to stand still with it: what it lacks then is no trouble.</summary>
    public bool off;
    /// <summary>
    /// It is kept warm with it in place of being stopped (Framework 0.1036.0; running-a-works.md, HM343): what a control desk sets when a whole works is stopped, so
    /// it starts again without hands or hours of heating.
    /// </summary>
    public bool rests;
    /// <summary>
    /// The defName of an upgrade it needs fitted (Framework 0.677.0; the owner's answer of 14 Dec 2026, "a taller column upgrade unlocks triple"): until then
    /// its button is greyed, and once the upgrade comes off the control goes back to the nearest option before it that needs nothing missing.
    /// </summary>
    public string needs = "";
    public List<PlantChange> changes = new();
    /// <summary>
    /// A store this option keeps for some goods only, and all it may then be given (Framework 0.858.0): a cold sphere kept for liquid oxygen or for ammonia. What
    /// it already holds stays until it is used, carried out or let out. None, and the option says nothing of any store.
    /// </summary>
    public string keeps = "";
    public List<string> keepsFor = new();
    /// <summary>For a plant that works in batches (Framework 0.1022.0): the batch under way is finished with it, and no other begins.</summary>
    public bool lastBatch;
    /// <summary>For a plant that works in batches (Framework 0.1050.0): the steps it goes past at once while this is chosen, by their keys: charcoal drawn before it has cooled.</summary>
    public List<string> skips = new();
    /// <summary>
    /// For a plant that makes more than one kind of batch (Framework 0.1067.0): the kind that begins next while this is chosen, by its key. One under way is finished as
    /// what it is. None, and the option says nothing of it.
    /// </summary>
    public string batch = "";
}

/// <summary>A setting the player chooses by a row of buttons.</summary>
public class ControlSpec
{
    public string key = "", label = "", description = "";
    /// <summary>The option it starts at.</summary>
    public string start = "";
    public List<ControlOption> options = new();
    /// <summary>
    /// The options it turns itself down to as the batteries on its power line run low, first to last (Framework 0.1029.0, HM152): half, then off. None, and it is
    /// never turned down. At most one control of a plant has any.
    /// </summary>
    public List<string> easesTo = new();

    public int Start => Math.Max(0, options.FindIndex(option => option.key == start));

    /// <summary>The option it works at when turned down by some steps from the one the player chose: never one above it, and never from off.</summary>
    public int Eased(int chosen, int steps)
    {
        if (steps <= 0 || easesTo.Count == 0 || options[chosen].off) return chosen;
        // One already standing at a step is turned down only by the steps past it.
        int step = Math.Min(easesTo.Count, Math.Max(steps, easesTo.IndexOf(options[chosen].key) + 1));
        int at = options.FindIndex(option => option.key == easesTo[step - 1]);
        // Options are listed from low to high.
        return at < 0 || at > chosen ? chosen : at;
    }
}

/// <summary>What a reading reads.</summary>
public enum PlantReadingKind
{
    /// <summary>A vessel's heat, °C.</summary>
    Celsius,
    /// <summary>A vessel's pressure, bar.</summary>
    Bar,
    /// <summary>The kilograms of a substance a vessel holds, or of everything.</summary>
    Kilograms,
    /// <summary>How full a store is, per cent.</summary>
    Full,
    /// <summary>A substance's share of a vessel's gas, per cent.</summary>
    GasShare,
    /// <summary>The share it would have were the reaction left to finish at this heat and pressure, per cent.</summary>
    MostGasShare,
    /// <summary>A substance's share of a vessel's liquid and solid, by weight, per cent.</summary>
    MassShare,
    /// <summary>How far a reaction that turns the first substance to the second has gone, per cent.</summary>
    Converted,
    /// <summary>Kilograms a day a device moves, makes or burns, of a substance or of everything.</summary>
    FlowPerDay,
    /// <summary>Kilograms a day of a substance a reaction makes in a vessel.</summary>
    MadePerDay,
    /// <summary>Electricity a device takes, or the whole plant, kilowatts. For a heat main, the heat it gives, or takes where it takes.</summary>
    Kilowatts,
    /// <summary>Kilowatt-hours a device takes for a kilogram of a substance.</summary>
    KilowattHoursPerKilogram,
    /// <summary>The pressure of gas a reaction can hold at a vessel's heat, bar: limestone's, over lime.</summary>
    HoldsBar,
    /// <summary>The share of a burner's heat that stays, per cent.</summary>
    HeatKept,
    /// <summary>How far a nuclear step has come in a vessel, per cent: 100 when it has turned the share it turns (Framework 0.1018.0).</summary>
    Turned,
    /// <summary>The step of the plant's batch (Framework 0.1022.0): 0 for none, else the step's number and how far through it. Its stages are the batch's steps.</summary>
    Step,
    /// <summary>How fouled it is, per cent: at half its turnaround is due (Framework 0.1027.0).</summary>
    Fouled,
    /// <summary>The neutrons a source outside the plant sends it, per cent of its device's rating (Framework 0.1069.0).</summary>
    Neutrons,
    /// <summary>
    /// How active what lies in a vessel is, per cent (Framework 0.1072.0; docs/development/machines-and-chemistry/fine-chemicals-medicines.md, FC81): a catalyst's
    /// activity, or the strength of a culture that lives in it.
    /// </summary>
    Activity,
    /// <summary>
    /// Whether the works must be washed out before the kind of batch a control now asks for, 100 or 0 (Framework 0.1072.0; FC85): the last kind it made is still in
    /// its pipes. A works that makes one kind alone always reads 0.
    /// </summary>
    Washing,
}

public enum ReadingLevel
{
    Fine,
    /// <summary>Worth a look.</summary>
    Watch,
    /// <summary>Something is failing or being harmed.</summary>
    Trouble,
}

public class ReadingStage
{
    public double from = double.NaN, to = double.NaN;
    /// <summary>
    /// A name a plant Def's stage effects find it by (Framework 0.831.0: <c>stageEffects</c>), never shown and never translated; none needed where
    /// nothing names the stage.
    /// </summary>
    public string key = "";
    public string label = "";
    public ReadingLevel level;
    /// <summary>What the plant's log says as it enters this stage; nothing when left out.</summary>
    public string entered = "";

    public bool Holds(double value) => StageRule.Holds(value, from, to);
}

public class ReadingSpec
{
    public string key = "", label = "";
    public PlantReadingKind kind;
    public string vessel = "", device = "", reaction = "", substance = "", second = "";
    public int decimals;
    /// <summary>The range its history is kept over.</summary>
    public double least, most = 100;
    public List<ReadingStage> stages = new();
}

/// <summary>A whole plant: one building's works.</summary>
public class PlantSpec
{
    public const double ZeroCelsius = 273.15;
    /// <summary>The name that stands for the open air where a vessel is wanted.</summary>
    public const string OpenAir = "air";

    public List<string> substances = new();
    public List<string> reactions = new();
    public List<VesselSpec> vessels = new();
    public List<DeviceSpec> devices = new();
    public List<PartSpec> parts = new();
    public List<ControlSpec> controls = new();
    public List<ReadingSpec> readings = new();
    /// <summary>The steps it works through, one batch after another (Framework 0.1022.0); none, and it works always.</summary>
    public PlantBatchSpec? batch;
    /// <summary>
    /// The other kinds of batch it can make (Framework 0.1067.0; docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC71): an arc furnace's calcium carbide beside its
    /// steel. One at a time, and a control's option says which begins next (<see cref="ControlOption.batch"/>). No two steps of a plant share a key, whichever batch they are of.
    /// </summary>
    public List<PlantBatchSpec> batches = new();
    /// <summary>What builds up in it as it works (Framework 0.1027.0); none, and it never fouls.</summary>
    public FoulingSpec? fouling;

    /// <summary>
    /// Makes the batch's steps the stages of the step reading, so they are written once: the first from 1 to 2, the second from 2 to 3, and another kind of batch's
    /// after the last of the one before it. The same steps, not copies, so a translated step is a translated stage. It may be called again.
    /// </summary>
    public void NameSteps()
    {
        if (batch == null) return;
        List<PlantStepSpec> steps = AllSteps();
        for (int i = 0; i < steps.Count; i++) (steps[i].from, steps[i].to) = (i + 1, i + 2);
        foreach (ReadingSpec reading in readings)
        {
            if (reading.kind != PlantReadingKind.Step) continue;
            reading.stages = new List<ReadingStage>(steps);
            (reading.least, reading.most) = (0, steps.Count + 1);
        }
    }

    /// <summary>Every kind of batch it makes, the first the one it makes when no control says otherwise; none for a plant that works always.</summary>
    public List<PlantBatchSpec> AllBatches()
    {
        var all = new List<PlantBatchSpec>();
        if (batch != null) all.Add(batch);
        all.AddRange(batches);
        return all;
    }

    /// <summary>The steps of every kind of batch, one after another.</summary>
    public List<PlantStepSpec> AllSteps()
    {
        var all = new List<PlantStepSpec>();
        foreach (PlantBatchSpec each in AllBatches()) all.AddRange(each.steps);
        return all;
    }

    public static double Kelvin(double celsius) => celsius + ZeroCelsius;
    public static double Celsius(double kelvin) => kelvin - ZeroCelsius;

    public int Vessel(string key) => vessels.FindIndex(vessel => vessel.key == key);
    public int Device(string key) => devices.FindIndex(device => device.key == key);
    /// <summary>The devices a name stands for: the one of that key, or else all of that group (Framework 0.1050.0).</summary>
    public List<int> DevicesAt(string name)
    {
        var found = new List<int>();
        if (Device(name) is >= 0 and var one) found.Add(one);
        else if (name != "")
        {
            for (int i = 0; i < devices.Count; i++) if (devices[i].group == name) found.Add(i);
        }
        return found;
    }
    public int Part(string key) => parts.FindIndex(part => part.key == key);
    public int Control(string key) => controls.FindIndex(control => control.key == key);
    /// <summary>The control it turns itself down by as the batteries run low (Framework 0.1029.0), or -1 for none.</summary>
    public int EaseControl => controls.FindIndex(control => control.easesTo.Count > 0);
    public int Reading(string key) => readings.FindIndex(reading => reading.key == key);
}
