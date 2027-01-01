using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Debug;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.Machines;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using Phobos.Framework.Upgrades;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>Puts a plant (<see cref="PhobosPlantDef"/>) to work on a building. The building's own power comp, switch and upgrades are used where it has them.</summary>
public class CompProperties_PhobosPlant : CompProperties
{
    public PhobosPlantDef? plant;
    /// <summary>
    /// The game's heat units given to the room for each watt-second the plant gives off. As the game's own electric smelter, which draws 700 W and gives 9 a
    /// second: a works is a machine in a shed, not the little heater beside it, which the game makes nearly ten times as strong for its power.
    /// </summary>
    public float roomHeatPerWattSecond = RoomHeatPerWattSecond;

    /// <summary>Who it is among those a heat main serves, until its player chooses (Framework 0.1040.0): 3 first, 1 last. A turbine is last, so it runs on what the works leaves.</summary>
    public int heatRank = Rules.HeatTaker.UsualRank;

    /// <summary>
    /// What this building's plant has that is not as its Def says (Framework 0.1050.0): one plant on buildings of several sizes, as a kiln of 18, 24 or 30 cells is.
    /// Each figure as an upgrade changes it, and before any upgrade does.
    /// </summary>
    public List<PlantChange> changes = new();

    /// <summary>The default of <see cref="roomHeatPerWattSecond"/>, which the heated pipes use too (Framework 0.771.0, TF9), so one figure sets both.</summary>
    public const float RoomHeatPerWattSecond = (float)(9 / 700.0 / GameSecond);
    /// <summary>
    /// The seconds our plants count in one of the game's own: the game gives a heater's heat for each 60 ticks, while a plant's hour is the clock's, 3,600 seconds in
    /// 2,500 ticks. Before Framework 0.1027.0 this was left out, so a plant indoors heated its room 86 times too much.
    /// </summary>
    public const double GameSecond = 60 * 3600.0 / GenDate.TicksPerHour;

    public CompProperties_PhobosPlant() => compClass = typeof(CompPhobosPlant);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (heatRank is < Rules.HeatTaker.LastRank or > Rules.HeatTaker.FirstRank) yield return parentDef.defName + ": CompProperties_PhobosPlant has a heat rank that is not 1, 2 or 3";
        if (plant != null && plant.plant.devices.Exists(device => device.kind == Rules.ProcessDeviceKind.Turbine) && !parentDef.comps.Exists(comp => typeof(CompPhobosTurbinePower).IsAssignableFrom(comp.compClass)))
            yield return parentDef.defName + ": its plant has a turbine, and no CompPhobosTurbinePower gives its electricity to the grid";
        if (plant != null && changes.Count > 0)
        {
            var problems = new List<string>();
            PlantCheck.CheckChanges(plant.plant, changes, "this building", problems);
            foreach (string problem in problems) yield return parentDef.defName + ": " + problem;
        }
        if (plant == null) yield return parentDef.defName + ": CompProperties_PhobosPlant names no plant";
        // Framework 0.1015.0 (HM86): a picture laid out in parts may say which vessel each part is, so a drawing of the works can find it.
        else if (parentDef.GetModExtension<PhobosPictureLayoutExtension>() is { } picture)
        {
            foreach (PhobosPicturePiece piece in picture.pieces)
            {
                if (piece.vessel.Length > 0 && !plant.plant.vessels.Exists(vessel => vessel.key == piece.vessel))
                    yield return parentDef.defName + ": its picture's part " + piece.part + " is of the vessel " + piece.vessel + ", which its plant does not have";
            }
        }
    }
}

/// <summary>
/// A building's works, run once every 250 ticks (Framework 0.423.0; docs/development/building-systems.md, BS2 and BS13). The sums are <see cref="PlantRun"/>'s;
/// this gives them the weather or the room's heat, the power, the fitted upgrades and their place in the save, and gives back to the room the heat they lose. A plant
/// without power still keeps its heat and runs what needs none. It asks for no more power than it last used, so a works at rest takes only its idle draw.
/// Since Framework 0.812.0 (docs/development/machine-systems.md, slice 4, MS12) a works is one kind of building machine (<see cref="IBuildingMachine"/>):
/// named by the one alert, its lines in the building's one log (<see cref="MachineLog{TLine}"/>, shared with a machine on the model where the building has
/// one), and its parts mended by the one rule (<see cref="MendRule"/>). Its sums stay <see cref="PlantRun"/>'s, and its painted cutaway stays.
/// Since Framework 0.831.0 (the owner's card ms-plant-readings-as-quantities, "Move them now") its readings are quantities of the shared machine model
/// (<see cref="PlantReadingsWorker"/>): the model walks their stages, which may carry its effects (a message, a letter, a stop, a slowdown), and the works
/// has a Machine tab. Every works with readings carries a machine comp for this, given at start-up (<see cref="PlantMachines"/>), so its log is always the
/// machine's. Its graphs stay its own, a sample each look, under their old keys.
/// </summary>
public partial class CompPhobosPlant : ThingComp, ISteadyLook, IBuildingMachine, IPlantStoreFeed, ITrippable, IPipeJoint
{
    /// <summary>How long a plant left unlooked at is worked out for at most, hours; longer away, it has gone cold (a building packed up and set down again).</summary>
    const double MostHours = 1;
    /// <summary>The surroundings' heat the sums are given, whatever burns around the building, °C.</summary>
    const float LeastCelsius = -100f, MostCelsius = 150f;
    const int LookTicks = 250;
    /// <summary>How long each reading is remembered, hours.</summary>
    public const int HistoryHours = 48;
    /// <summary>How long trouble lasts before anybody is called: a game hour.</summary>
    const int TroubleTicks = GenDate.TicksPerHour;
    /// <summary>The health below which a part that waits for the plant to cool is worth calling about: half way down its fall, by then it has done less for days.</summary>
    const double BadlyWorn = 0.35;

    PlantRun? run;
    bool tried;
    List<string>? saved;
    /// <summary>Its book as the save held it, until the plant is made (Framework 0.1025.0).</summary>
    List<string>? savedBook;
    int lookedTick = -1;
    HistoryRing?[] histories = Array.Empty<HistoryRing?>();
    /// <summary>Since when each reading has been in its stage, and what it last read. Derived, never saved; the stages are the machine model's (Framework 0.831.0).</summary>
    int[] stageSince = Array.Empty<int>();
    /// <summary>Whether a reading moved at this look, so the machine model must look again; not saved.</summary>
    bool readingsMoved;
    double[] readings = Array.Empty<double>();
    double demandKilowatts;

    /// <summary>What the player has changed at the hatches from how they were made: a hatch by its vessel, one of its goods by the vessel and the thing.</summary>
    List<string> switched = new();
    /// <summary>The player's levels for each store with a hatch both ways, by its vessel; one never changed is not kept.</summary>
    Dictionary<string, HatchLevels> levels = new();
    /// <summary>
    /// The good each store with a hatch both ways was last filled with, by its vessel and the thing's defName (Framework 0.744.0, TF5): where goods are made alike
    /// (limestone blocks and chunks), what is in it cannot say which went in.
    /// </summary>
    Dictionary<string, string> filledWith = new();
    /// <summary>The stores the player has ordered emptied out, by their vessel (Framework 0.746.0): one with a hatch both ways until it is empty, an inlet's until the
    /// player takes the order back (Framework 0.871.0).</summary>
    List<string> emptying = new();
    /// <summary>What sibling comps say of whether a store's goods run now (a heated store's asphalt), found when it is set down, so not saved.</summary>
    List<IPlantStoreFlow> flows = new();

    /// <summary>The sibling comps with a trouble of their own to tell (Framework 0.1050.0), found when it is set down, so not saved.</summary>
    [Unsaved]
    List<IPlantTrouble> troubles = new();
    /// <summary>What makes it heard by people, on a loud one (Framework 0.1050.0: a cement mill), found when it is set down, so not saved.</summary>
    [Unsaved]
    CompPhobosLoud? loud;

    CompPowerTrader? power;
    PlantMapLooks? looks;
    PlantSounds? sounds;
    CompPhobosPlantGlower? glower;
    CompPhobosBuildingUpgrades? upgrades;

    public CompProperties_PhobosPlant Props => (CompProperties_PhobosPlant)props;
    /// <summary>The mending of its parts.</summary>
    public readonly PlantMending Mending;
    /// <summary>The seeing to its adjustment.</summary>
    public readonly PlantTending Tending;
    /// <summary>Its turnaround (Framework 0.1027.0).</summary>
    public readonly PlantTurnaround Turnaround;
    /// <summary>How much of its stone was broken to one size (Framework 0.1068.0).</summary>
    public readonly PlantSizing Sizing;

    public CompPhobosPlant()
    {
        Mending = new PlantMending(this);
        Tending = new PlantTending(this);
        Turnaround = new PlantTurnaround(this);
        Sizing = new PlantSizing(this);
    }

    /// <summary>How fast parts wear, as the player has it (Framework 0.438.0).</summary>
    static double WearFactor => Machines.MachineWear.Factor;

    /// <summary>The plant at work, or null where its Def is wrong (the log says how at startup).</summary>
    public PlantRun? Run
    {
        get
        {
            if (!tried) Build();
            return run;
        }
    }

    public IReadOnlyList<ReadingSpec> Readings => Props.plant?.plant.readings ?? (IReadOnlyList<ReadingSpec>)Array.Empty<ReadingSpec>();
    /// <summary>Its ports that are open: every one its blueprint has, less those whose upgrade is not fitted (Framework 0.774.0).</summary>
    public IReadOnlyList<PlantPort> Ports => open ??= OpenPorts();
    /// <summary>The open ports, worked out again whenever its upgrades change or it is set down; not saved.</summary>
    [Unsaved]
    List<PlantPort>? open;

    List<PlantPort> OpenPorts() => (Props.plant?.ports ?? new List<PlantPort>()).Where(port => port.needs == "" || Fitted(port.needs)).ToList();
    public IReadOnlyList<PlantHatch> Hatches => Props.plant?.hatches ?? (IReadOnlyList<PlantHatch>)Array.Empty<PlantHatch>();
    /// <summary>How often the plant has been looked at since the game was loaded: what is shown need be made again only when this changes.</summary>
    public int Looks { get; private set; }
    /// <summary>What it is in plain words, by its plant's own label and not the maker's name on the building (Framework 0.1053.0): for lists and boxes, where a long name is
    /// cut short and loses the one word that says what it is.</summary>
    public string PlainName => Props.plant?.label ?? parent.def.label;
    /// <summary>Whether it has its electricity, or an engine of its own that stands in for it; a building that takes none always has.</summary>
    public bool HasPower => power == null || power.PowerOn || StandbyDrives;
    bool StandbyDrives => (standby ??= parent.AllComps.OfType<IPlantStandby>().ToArray()) is { Length: > 0 } && standby[0].Drives;
    [Unsaved]
    IPlantStandby[]? standby;
    /// <summary>What it draws while it works, kilowatts, as it last reckoned it.</summary>
    internal double DemandKilowatts => demandKilowatts;

    /// <summary>The timing report counts a works as working or at rest (the core asks every steady look, Framework 0.958.0).</summary>
    string? ISteadyLook.TimingLabel => Run is { Resting: false } ? MachineTiming.PlantWorking : MachineTiming.PlantResting;

    // A tie-in that fills a store from another mod's network (Dubs Bad Hygiene's plumbing) asks through the core's interface, so it names no class of this part.
    bool IPlantStoreFeed.TakesFeed => Run != null && HasPower;

    double IPlantStoreFeed.RoomFor(string vessel, string substance)
    {
        if (Run is not { } run) return 0;
        int store = run.Spec.Vessel(vessel), what = run.SubstanceOf(substance);
        return store < 0 || what < 0 ? 0 : run.Stock(store, what).room;
    }

    void IPlantStoreFeed.Feed(string vessel, string substance, double kilograms)
    {
        if (Run is not { } run) return;
        int store = run.Spec.Vessel(vessel), what = run.SubstanceOf(substance);
        if (store >= 0 && what >= 0) run.Put(store, what, kilograms, new Passage(StreamRoute.Network, substance));
    }
    /// <summary>What a reading read at the last look.</summary>
    public double Reading(int reading) => reading < readings.Length ? readings[reading] : 0;
    /// <summary>The stage a reading is in: its quantity's on the machine model (Framework 0.831.0), whose stages are the reading's, in the same order.</summary>
    public ReadingStage? Stage(int reading)
    {
        if (ReadingsState is not { } state || reading >= state.stage.Length || reading >= Readings.Count) return null;
        int index = state.stage[reading];
        return index >= 0 && index < Readings[reading].stages.Count ? Readings[reading].stages[index] : null;
    }

    /// <summary>Its readings as a system of the machine model, and that system's place among the machine's (Framework 0.831.0); found once, not saved.</summary>
    [Unsaved]
    MachineSystemState? readingsState;
    [Unsaved]
    int readingsSystem = -1;

    MachineSystemState? ReadingsState
    {
        get
        {
            if (readingsState != null || Model is not { } model || PlantMachines.SystemOf(Props.plant) is not { } system) return readingsState;
            IReadOnlyList<MachineSystemState> states = model.States;
            for (int s = 0; s < states.Count; s++)
            {
                if (states[s].Spec != system) continue;
                readingsSystem = s;
                return readingsState = states[s];
            }
            return null;
        }
    }

    /// <summary>Its trip comp, or null (a cache of the building's own comp, found as it is set down; not saved).</summary>
    [Unsaved]
    CompPhobosTrip? trip;

    /// <summary>
    /// Whether a hard hit aboard a ship has tripped it (Framework 0.994.0; docs/development/secured-aboard.md, SA11): it then stops as at a power cut, whatever
    /// its stages say. A tank on a generator hall is no works, and goes on.
    /// </summary>
    public bool Tripped => trip is { Tripped: true } && Props.plant is { plant.devices.Count: > 0 };

    /// <summary>The electricity its turbine makes, in the game's watts, at the last look: none while it stands (Framework 0.1040.0).</summary>
    public float TurbineWatts => (float)PowerUnits.ToGameWatts((Run?.Electricity ?? 0) * 1000);

    /// <summary>A works is at work while it draws electricity of its own, or makes some: one that does neither has nothing to trip.</summary>
    bool ITrippable.AtWork => HasPower && (demandKilowatts > 0 || TurbineWatts > 0);

    void ITrippable.TripChanged(bool tripped)
    {
        if (tripped && Tripped) sounds?.Tripped();
    }

    /// <summary>
    /// Whether a stage of its readings stops it now (<see cref="Effect_StopMachine"/>, Framework 0.831.0): it then runs as it does without power, and asks for
    /// none. With figures only, it stands down, as every stop does.
    /// </summary>
    bool StoppedByStage()
    {
        if (Tripped) return true;
        if (ReadingsState is not { } state || Model is not { } model) return false;
        MachineContext context = model.ContextOf(readingsSystem);
        for (int q = 0; q < state.values.Length; q++)
        {
            if (state.CurrentStage(q) is not { effects.Count: > 0 } stage) continue;
            foreach (MachineEffect effect in stage.effects)
            {
                if (effect is Effect_StopMachine && effect.Active(context)) return true;
            }
        }
        return false;
    }

    /// <summary>
    /// A reading came into another stage, as the machine model walked it (<see cref="PlantReadingsWorker"/>): since when it has been there, the plant's log
    /// line for it and the trip sound of trouble, as a works has always had. The first walk after a load or a build takes the stages quietly.
    /// </summary>
    internal void StageEntered(int reading, int index)
    {
        if (reading >= stageSince.Length || reading >= Readings.Count) return;
        stageSince[reading] = Find.TickManager.TicksGame;
        if (index < 0 || index >= Readings[reading].stages.Count) return;
        ReadingStage stage = Readings[reading].stages[index];
        if (stage.entered != "") Record(Readings[reading].key, index);
        if (stage.level == ReadingLevel.Trouble && HasPower) sounds?.Moment(PlantSoundKind.Trips);
    }
    /// <summary>Two days of a reading, a sample a look.</summary>
    public HistoryRing? History(int reading) => reading < histories.Length ? histories[reading] : null;
    /// <summary>What a line of the building's log holds in its system's place when a works wrote it (Framework 0.812.0): a building has one works at most.</summary>
    public const string LogSystem = "PhobosPlant";

    /// <summary>
    /// Its own log, as many lines as a works always kept, every one (the plant's log since Framework 0.427.0): used where the building has no machine on
    /// the model, whose log it shares otherwise.
    /// </summary>
    readonly MachineLog<MachineLine> ownLog = new(PlantLog.Most);
    /// <summary>The log as saved before Framework 0.812.0 (<c>PhobosPlant_log</c>), read once and put into the one log after the load.</summary>
    List<string>? oldLog;
    /// <summary>A cache of the building's own comp, found again after a load; not saved.</summary>
    [Unsaved]
    CompPhobosMachine? model;
    [Unsaved]
    bool modelFound;

    /// <summary>The machine on the shared model the building also carries (a generator hall with a day tank), or null.</summary>
    CompPhobosMachine? Model
    {
        get
        {
            if (modelFound || parent == null) return model;
            modelFound = true;
            return model = parent.GetComp<CompPhobosMachine>();
        }
    }

    /// <summary>The building's one log, oldest first: the machine's where it has one, else the works' own.</summary>
    public MachineLog<MachineLine> Log => Model?.Log ?? ownLog;

    /// <summary>A reading came into a stage, or (<see cref="MachineLine.ServicedStage"/>) a part was mended or tended: recorded in the building's one log.</summary>
    void Record(string key, int stage)
    {
        int now = Find.TickManager.TicksGame;
        Log.Record(new MachineLine(now, LogSystem, key, stage), now);
    }

    /// <summary>A part was mended or set right again (<see cref="PlantMending"/>, <see cref="PlantTending"/>).</summary>
    public void LogMended(string part) => Record(part, MachineLine.ServicedStage);
    /// <summary>What a line of the log is about when it is the whole plant's turnaround, or a part that failed of what built up (Framework 0.1027.0).</summary>
    const string TurnaroundLine = "PhobosTurnaround", FailedLine = "PhobosFailed.";
    internal void LogTurnaround() => Record(TurnaroundLine, MachineLine.ServicedStage);
    internal void LogFailed(string part) => Record(FailedLine + part, MachineLine.ServicedStage);
    /// <summary>What stopped each link at the last look; nothing is kept in the save, as the next look finds it again.</summary>
    [Unsaved]
    string?[] linkTrouble = Array.Empty<string?>();

    // ---- A holder of any gas, or of any liquid it knows ----

    /// <summary>What its holder ports were last found to be for, gas and liquid. Worked out again after a load, not saved.</summary>
    [Unsaved]
    PhobosPipedDef? heldGas, heldLiquid, heldHeated;

    /// <summary>Its ports on one kind of pipe.</summary>
    public IEnumerable<PlantPort> PortsOf(PipeKind kind) => Ports.Where(port => port.Kind == kind);

    /// <summary>Its first port that takes whatever gas comes, or null: a gas holder's. A tank of liquids is no gas holder, and is never let out.</summary>
    PlantPort? GasHolderPort => Ports.FirstOrDefault(port => port.Kind == PipeKind.Gas && port.Good == null && !port.bulk);

    /// <summary>The port whose gas the player may let out to the air: a gas holder's, or a bulk store's while it holds a gas (Framework 0.858.0); else null.</summary>
    PlantPort? LetOutPort => GasHolderPort ?? Ports.FirstOrDefault(port => port.bulk && GoodAt(port) != null);

    /// <summary>It has ports for whatever gas comes: a gas holder.</summary>
    public bool HoldsAnyGas => GasHolderPort != null;

    /// <summary>Whether its plant knows every substance of a good, so a holder of it loses none of what a pipe brings.</summary>
    public bool Knows(PhobosPipedDef good) => Props.plant?.Knows(good) == true;

    /// <summary>The good a port is for now: its own, or what its store holds, of the port's kind.</summary>
    public PhobosPipedDef? GoodAt(PlantPort port)
    {
        if (port.Good is { } own) return own;
        if (Run is not { } plant) return null;
        ProcessVessel store = plant.VesselOf(port.vessel);
        return port.Kind == PipeKind.Gas ? PhobosGasDef.Of(store) : PhobosLiquidDef.Of(store);
    }

    /// <summary>
    /// Whether what its holder on one kind of pipe is for has changed since this was last asked. Its other kinds of pipe are then joined again too: a cold sphere
    /// that has run out of oxygen may take ammonia from the gas pipe now (Framework 0.858.0).
    /// </summary>
    public bool HeldChanged(PipeKind kind)
    {
        if (!HeldMoved(kind)) return false;
        if (parent.Spawned)
        {
            foreach (PipeKind other in PipeKinds)
            {
                if (other != kind) MapComponent_PhobosPipes.For(parent.Map, other).GasChanged();
            }
        }
        return true;
    }

    bool HeldMoved(PipeKind kind)
    {
        PlantPort? holder = PortsOf(kind).FirstOrDefault(port => port.Good == null);
        if (holder == null) return false;
        PhobosPipedDef? now = GoodAt(holder);
        if (kind == PipeKind.Heated)
        {
            if (now == heldHeated) return false;
            heldHeated = now;
            if (now != null && Seen.Wants("framework.liquid-holder", parent, now.defName)) Seen.Note("framework.liquid-holder", parent, now.label, now.defName);
            return true;
        }
        if (kind == PipeKind.Liquid)
        {
            if (now == heldLiquid) return false;
            heldLiquid = now;
            if (now != null && Seen.Wants("framework.liquid-holder", parent, now.defName)) Seen.Note("framework.liquid-holder", parent, now.label, now.defName);
            return true;
        }
        if (now == heldGas) return false;
        heldGas = now;
        // Seen in play (Framework 0.858.0): a bulk store took in a gas from its pipe, once for each gas.
        if (holder.bulk && now != null && Seen.Wants("framework.bulk-gas", parent, now.defName)) Seen.Note("framework.bulk-gas", parent, parent.def.defName, now.defName);
        if (now != null && Seen.Wants("framework.gas-holder", parent, "takes a gas")) Seen.Note("framework.gas-holder", parent, now.label, "takes a gas");
        return true;
    }

    /// <summary>Lets all a gas holder has go to the open air.</summary>
    public void LetGasOut()
    {
        if (Run is not { } plant) return;
        foreach (PlantPort port in PortsOf(PipeKind.Gas))
        {
            // A bulk store that holds a liquid, not a gas, keeps it.
            if (port.Good != null || (port.bulk && GoodAt(port) == null)) continue;
            ProcessVessel vessel = plant.VesselOf(port.vessel);
            // FX3 (Framework 0.810.0): gas let out is seen as gas really is, fog if colder than the air, shimmer if hotter, a jet at its heat.
            double moles = 0;
            foreach (double m in vessel.Moles) moles += Math.Max(0, m);
            if (parent.Spawned && moles > 0)
            {
                Effects.BuildingFx.Vent(parent, vessel.Kelvin, SurroundingsKelvin(), moles);
                if (Seen.Wants("framework.gas-let-out-seen", parent))
                    Seen.Note("framework.gas-let-out-seen", parent, null, VentLookRule.Look(vessel.Kelvin, SurroundingsKelvin()).ToString());
            }
            int at = plant.Spec.Vessel(port.vessel);
            double toxic = ToxicRelease.CellsOf(plant, at, plant.Held(at));
            plant.Drain(at, plant.Held(at));
            Array.Clear(vessel.Moles);
            if (parent.Spawned) ToxicRelease.Let(parent, parent.Map, toxic, atOnce: true);
        }
        plant.Touch();
        sounds?.Moment(PlantSoundKind.LetOut);
        Seen.Note("framework.gas-holder", parent, null, "let out");
        if (parent.Spawned && HeldChanged(PipeKind.Gas)) parent.Map.GetComponent<MapComponent_PhobosGasPipes>().GasChanged();
    }

    /// <summary>Each kind of pipe it has ports on.</summary>
    IEnumerable<PipeKind> PipeKinds => (Props.plant?.ports ?? new List<PlantPort>()).Select(port => port.Kind).Distinct();

    void Build()
    {
        tried = true;
        if (Props.plant is not { } def) return;
        run = PlantRun.Make(def.plant, PhobosSubstanceDef.FiguresOf, PhobosReactionDef.FiguresOf, SurroundingsKelvin(), out _);
        if (run == null) return;
        Refit();
        if (saved != null) PlantRecord.Read(run, saved);
        saved = null;
        if (savedBook != null) run.Book.Read(savedBook);
        savedBook = null;
        KeepAllowed();
        int count = def.plant.readings.Count;
        if (histories.Length != count) histories = new HistoryRing?[count];
        readings = new double[count];
        stageSince = new int[count];
        // A stage held since before the load counts from now, as it did: trouble waits its hour again before anybody is called.
        int now = Current.Game != null ? Find.TickManager.TicksGame : 0;
        for (int i = 0; i < count; i++)
        {
            stageSince[i] = now;
            histories[i] ??= new HistoryRing(HistoryRing.SamplesFor(HistoryHours, LookTicks));
        }
    }

    /// <summary>Gives the plant what the fitted upgrades change, all together.</summary>
    internal void Refit()
    {
        OpenPortsAgain();
        if (run == null) return;
        var changes = new List<PlantChange>(Props.changes);
        foreach (PhobosBuildingUpgradeDef def in upgrades?.Fitted ?? (IReadOnlyList<PhobosBuildingUpgradeDef>)Array.Empty<PhobosBuildingUpgradeDef>())
        {
            if (def?.GetModExtension<PhobosPlantChangesExtension>() is { } extension && extension.plants.Contains(Props.plant!)) changes.AddRange(extension.changes);
        }
        changes.AddRange(Sizing.Changes);
        run.Fit(changes);
        KeepAllowed();
    }

    /// <summary>Works out again which ports are open; where that changed on the map, its pipes look again, so a port an upgrade opens joins at once.</summary>
    void OpenPortsAgain()
    {
        int before = open?.Count ?? -1;
        open = null;
        if (before < 0 || !parent.Spawned || Ports.Count == before) return;
        foreach (PipeKind kind in PipeKinds) MapComponent_PhobosPipes.For(parent.Map, kind).Add(this);
        // Seen in play (row 2704, Framework 0.774.0): an upgrade opened a port, as the lime kiln's oil burner opens its asphalt pipe.
        if (Ports.Count > before && Seen.Wants("framework.upgrade-port", parent, parent.def.defName))
            Seen.Note("framework.upgrade-port", parent, Ports.Count + " ports", parent.def.defName);
    }

    /// <summary>
    /// A control standing at an option whose upgrade has come off goes back to the nearest option before it that needs nothing missing, else to where it starts.
    /// Before it is set down its upgrades are not known yet, so nothing is moved then.
    /// </summary>
    void KeepAllowed()
    {
        if (run == null || (upgrades == null && !parent.Spawned)) return;
        for (int c = 0; c < run.Chosen.Length; c++)
        {
            ControlSpec control = run.Spec.controls[c];
            if (Allows(control.options[run.Chosen[c]])) continue;
            int back = run.Chosen[c] - 1;
            while (back >= 0 && !Allows(control.options[back])) back--;
            run.Choose(c, back >= 0 ? back : control.Start);
        }
    }

    /// <summary>Whether an option may be chosen: one that needs an upgrade has it fitted.</summary>
    public bool Allows(ControlOption option) => option.needs == "" || Fitted(option.needs);

    /// <summary>Whether it glows enough to light the ground round it.</summary>
    public bool Shines => Run is { } plant && Props.plant!.map.Shines(plant);

    /// <summary>Whether an upgrade is fitted, by its defName.</summary>
    public bool Fitted(string upgrade) => upgrades?.Fitted.Any(def => def.defName == upgrade) == true;

    double SurroundingsKelvin() => PlantSpec.Kelvin(parent.Spawned ? Math.Clamp(parent.AmbientTemperature, LeastCelsius, MostCelsius) : 15f);

    // ---- The player's choices ----

    /// <summary>Chooses a control's option, unless it needs an upgrade not fitted.</summary>
    public void Choose(int control, int option)
    {
        if (Run is not { } plant || !Allows(plant.Spec.controls[control].options[option])) return;
        plant.Choose(control, option);
        ChosenByHand(control);
        // An option that keeps a store for some goods changes what its pipes may bring (Framework 0.858.0).
        if (!plant.Spec.controls[control].options.Any(each => each.keeps != "")) return;
        PipesChanged();
        string chosen = plant.Spec.controls[control].options[option].key;
        if (Seen.Wants("framework.store-kept", parent, chosen)) Seen.Note("framework.store-kept", parent, parent.def.defName, chosen);
    }

    /// <summary>Whether a store may be given one of its hatch's goods, as its controls keep it now (Framework 0.858.0).</summary>
    public bool KeptFor(PlantHatch hatch, PlantGood good) =>
        Run is { } plant && plant.MayBeGiven(hatch.vessel, hatch.MadeOf(plant, good).Select(at => plant.Spec.substances[at]));

    /// <summary>
    /// Whether a store still holds a good its controls no longer keep it for (Framework 0.858.0): it then gives that good to its pipe and takes no more, until it
    /// is empty. Never while it is being emptied out by hand.
    /// </summary>
    public bool OnlyGives(PhobosPipedDef good, string vessel) =>
        Run is { } plant && !plant.MayBeGiven(vessel, good.substances) && Knows(good) && PipeNetRule.HoldsAnything(plant.VesselOf(vessel))
        && good.Covers(plant.VesselOf(vessel)) && !emptying.Contains(vessel);

    /// <summary>Whether there is anything in it to look into: a gas holder has only its gauge.</summary>
    public bool HasWindow => Props.plant is { } blueprint && (blueprint.plant.devices.Count > 0 || blueprint.plant.readings.Count > 0 || TwoWay != null);

    static string KeyOf(PlantHatch hatch, PlantGood good) => hatch.vessel + " " + good.thing!.defName;

    /// <summary>Whether haulers see to this hatch by themselves: the player has not stopped them, and the store is used as the controls stand.</summary>
    public bool Keeps(PlantHatch hatch) => !switched.Contains(hatch.vessel) && InUse(hatch);

    /// <summary>Whether a hatch's store is used as the player's choices stand (Framework 0.1029.0): one kept for one option of a control is not, under another.</summary>
    public bool InUse(PlantHatch hatch)
    {
        if (hatch.needs != "" && !Fitted(hatch.needs)) return false;
        if (hatch.control == "" || Run is not { } plant || plant.Spec.Control(hatch.control) is not (>= 0 and var control)) return true;
        return plant.Spec.controls[control].options[plant.Chosen[control]].key == hatch.option;
    }
    /// <summary>Whether these goods are brought to it.</summary>
    public bool Uses(PlantHatch hatch, PlantGood good) => good.startOff == switched.Contains(KeyOf(hatch, good));
    public void SwitchKeeping(PlantHatch hatch) => Switch(hatch.vessel);
    public void SwitchUse(PlantHatch hatch, PlantGood good)
    {
        Switch(KeyOf(hatch, good));
        // A pipe sends only the goods switched on too.
        if (hatch.both) PipesChanged();
    }

    /// <summary>Whether haulers are emptying this store out (Framework 0.746.0): every whole thing goes out, whatever the levels, and nothing comes in.</summary>
    public bool Emptying(PlantHatch hatch) => Emptying(hatch.vessel);

    /// <summary>The same by the store's key.</summary>
    public bool Emptying(string vessel) => emptying.Contains(vessel);

    /// <summary>Orders a store emptied out, or takes the order back. One with a hatch both ways ends the order itself once it is empty; an inlet's store (Framework
    /// 0.871.0, a launch silo's propellant) stays empty until the order is taken back, or haulers and pipes would fill it again at once.</summary>
    public void SwitchEmptying(PlantHatch hatch)
    {
        if (!emptying.Remove(hatch.vessel)) emptying.Add(hatch.vessel);
        PipesChanged();
    }

    /// <summary>
    /// Whether a pipe may bring this good into a store now (Framework 0.746.0): its plant knows it, and, for a store with a hatch both ways, it is not being
    /// emptied and the player has not switched that good off at the hatch. A piped good none of the hatch's goods is made as (the heavy cut) is never
    /// switched off.
    /// </summary>
    public bool PipeTakes(PhobosPipedDef good, string vessel)
    {
        if (!Knows(good) || Run?.MayBeGiven(vessel, good.substances) == false) return false;
        if (Emptying(vessel)) return false;
        if (Run is not { } plant || Hatches.FirstOrDefault(each => each.both && each.vessel == vessel) is not { } hatch) return true;
        var made = new List<IReadOnlyList<int>>();
        foreach (PlantGood each in hatch.goods) made.Add(hatch.MadeOf(plant, each));
        int at = OneGoodRule.Match(made, good.substances.Select(plant.SubstanceOf).ToList());
        return at < 0 || Uses(hatch, hatch.goods[at]);
    }

    /// <summary>
    /// The moles a store keeps back from the machines its pipes feed (Framework 0.750.0; docs/development/tank-farm.md, TF7): its hatch's <b>Keep at least</b>
    /// while it keeps by levels, as haulers never take it below that either; 0 for a store with no hatch both ways, or one left alone. Moles stand for
    /// kilograms here: a store holds one good, so a share of its room is the same share of its weight.
    /// </summary>
    public double PipeFloor(string vessel)
    {
        if (Run is not { } plant || Hatches.FirstOrDefault(each => each.both && each.vessel == vessel) is not { } hatch || !Keeps(hatch)) return 0;
        double room = plant.VesselOf(vessel).Room;
        return double.IsInfinity(room) ? 0 : LevelsOf(hatch).keepAtLeast * room;
    }

    /// <summary>
    /// Whether a store holds something other than a good (Framework 0.750.0, TF7): a fuel tank of chemfuel holds more than rocket kerosene, so it gives
    /// none of its kerosene cut to a pipe that wants rocket kerosene. An empty store holds nothing else.
    /// </summary>
    public bool HoldsOtherThan(PhobosPipedDef good, string vessel) =>
        Run is { } plant && PipeNetRule.HoldsAnything(plant.VesselOf(vessel)) && !good.Covers(plant.VesselOf(vessel));

    /// <summary>What a store takes from its pipes has changed: its pipes are joined again.</summary>
    void PipesChanged()
    {
        if (!parent.Spawned) return;
        foreach (PipeKind kind in PipeKinds) MapComponent_PhobosPipes.For(parent.Map, kind).GasChanged();
    }

    /// <summary>
    /// Each store being emptied out that is done: less than one whole good is left, so what is left drains away, the store is free for another good, and the
    /// player is told.
    /// </summary>
    void SeeEmptied(PlantRun plant)
    {
        foreach (PlantHatch hatch in Hatches)
        {
            if (!hatch.both || !Emptying(hatch)) continue;
            int heldFor = HeldFor(hatch);
            // What none of its goods is made of cannot be carried out, so the order could never finish: the button refuses it, and so does this.
            if (heldFor == OneGoodRule.None) continue;
            if (heldFor >= 0)
            {
                PlantGood good = hatch.goods[heldFor];
                if (!TwoWayHatchRule.Emptied(PlantHands.StockOf(this, hatch, good).held, good.Kilograms)) continue;
                double left = PlantHands.Stock(this, hatch).held;
                if (left > 0) plant.Shovel(plant.Spec.Vessel(hatch.vessel), hatch.Substances(plant), left, Passage.Lost);
            }
            emptying.Remove(hatch.vessel);
            filledWith.Remove(hatch.vessel);
            PipesChanged();
            Messages.Message("PhobosPlant_Emptied".Translate(parent.LabelCap.Named("TANK")), parent, MessageTypeDefOf.TaskCompletion, historical: false);
            if (Seen.Wants("framework.store-emptied", parent)) Seen.Note("framework.store-emptied", parent, null, parent.def.defName);
            return;
        }
    }

    void Switch(string key)
    {
        if (!switched.Remove(key)) switched.Add(key);
    }

    /// <summary>The levels haulers keep a hatch both ways by: the player's, or as it was made.</summary>
    public HatchLevels LevelsOf(PlantHatch hatch) => levels.TryGetValue(hatch.vessel, out HatchLevels? kept) ? kept : new HatchLevels { keepOut = hatch.keepOut };

    public void SetFillTo(PlantHatch hatch, float share) => Kept(hatch).fillTo = share;
    public void SetKeepAtLeast(PlantHatch hatch, float share) => Kept(hatch).keepAtLeast = share;
    public void SetKeepOut(PlantHatch hatch, int count) => Kept(hatch).keepOut = count;
    public void SetPipeline(PlantHatch hatch, LinkShare way) => Kept(hatch).pipeline = way;

    /// <summary>The link both ways on a hatch's store whose network's tie-in is loaded (Framework 0.745.0, TF6), or null: the window offers its switch only then.</summary>
    public PlantLink? JoinedBothWays(PlantHatch hatch) =>
        Props.plant?.links.FirstOrDefault(link => link.both && link.vessel == hatch.vessel && PlantNetworks.Of(link.network) != null);

    HatchLevels Kept(PlantHatch hatch)
    {
        if (!levels.TryGetValue(hatch.vessel, out HatchLevels? kept)) levels[hatch.vessel] = kept = LevelsOf(hatch);
        return kept;
    }

    /// <summary>Which of a hatch's goods its store holds (<see cref="OneGoodRule"/>): an index, Any while it is empty, or None.</summary>
    public int HeldFor(PlantHatch hatch)
    {
        if (Run is not { } plant) return OneGoodRule.None;
        var made = new List<IReadOnlyList<int>>();
        foreach (PlantGood good in hatch.goods) made.Add(hatch.MadeOf(plant, good));
        int remembered = filledWith.TryGetValue(hatch.vessel, out string? thing) ? hatch.goods.FindIndex(good => good.thing?.defName == thing) : OneGoodRule.Any;
        return OneGoodRule.For(plant.VesselOf(hatch.vessel).Moles, made, PipeNetRule.Dregs, remembered);
    }

    /// <summary>A store with a hatch both ways has had this good put in: it holds that one until it is empty, even where another is made alike.</summary>
    public void Filled(PlantHatch hatch, PlantGood good)
    {
        if (hatch.both && good.thing != null) filledWith[hatch.vessel] = good.thing.defName;
    }

    /// <summary>Kilowatts a sibling comp draws through the building's power, beside the works' own (Framework 0.744.0): a heated store's heater.</summary>
    public double SideKilowatts { get; set; }

    /// <summary>
    /// Kilowatts the heated pipes joined to it draw through its power, its share of their cable's (Framework 0.758.0; docs/development/tank-farm.md, TF8): set at
    /// each look of the heated pipes, worked out again from them, so not saved.
    /// </summary>
    public double LineKilowatts { get; set; }

    /// <summary>
    /// The heat it loses through its walls, watts, over its last look (Framework 0.764.0; card tf8-line-power): what the heated pipes joined to it may take up
    /// before they draw power. Kept from the last look that worked anything out, as a plant at rest loses what it did; worked out again, so not saved.
    /// </summary>
    public double LostWatts { get; private set; }

    /// <summary>The share of <see cref="LostWatts"/> the heated pipes joined to it took at their last look, watts, which the room round it does not get. Not saved.</summary>
    public double LineSpareWatts { get; set; }

    /// <summary>Whether it has a power connection of its own, so the heated pipes joined to it may draw through it (TF8).</summary>
    public bool FeedsLines => power != null;

    /// <summary>Whether its own power is on now, so the heated pipes joined to it are warmed (TF8). A building with no power connection feeds none.</summary>
    public bool LinesPowered => power is { PowerOn: true };

    /// <summary>Why a store's goods cannot be drawn off or run out now, or null (Framework 0.744.0): asphalt gone too cold to run.</summary>
    public string? NotFlowing(string vessel)
    {
        for (int i = 0; i < flows.Count; i++)
        {
            if (flows[i].NotFlowing(vessel) is { } why) return why;
        }
        return null;
    }

    /// <summary>The hatch both ways, if the plant has one.</summary>
    public PlantHatch? TwoWay => Hatches.FirstOrDefault(hatch => hatch.both);

    // ---- Its time ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        // A plant on a power plant (a generator hall's day tank, Framework 0.774.0, TF9) never sets its output, which is the generator's: it counts as a plant with
        // no power connection of its own, so it runs whatever needs none and feeds no heated pipe's cable.
        power = parent.GetComp<CompPowerTrader>() is { } trader and not CompPowerPlant ? trader : null;
        upgrades = parent.GetComp<CompPhobosBuildingUpgrades>();
        trip = parent.GetComp<CompPhobosTrip>();
        open = null;
        glower = parent.GetComp<CompPhobosPlantGlower>();
        flows = parent.AllComps.OfType<IPlantStoreFlow>().ToList();
        troubles = parent.AllComps.OfType<IPlantTrouble>().ToList();
        loud = parent.GetComp<CompPhobosLoud>();
        looks = Props.plant is { map.looks.Count: > 0 } def ? new PlantMapLooks(this, def.map) : null;
        if (tried) Refit();
        sounds = Props.plant is { sounds.Count: > 0 } heard && Run is { } plant ? new PlantSounds(parent, heard.sounds, plant) : null;
        // Packed up and set down again long after: whatever was hot is not, and no fire was kept in.
        if (lookedTick >= 0 && ElapsedRule.Hours(Find.TickManager.TicksGame, lookedTick, double.MaxValue) > MostHours) Run?.GoCold(SurroundingsKelvin());
        if (lookedTick < 0 || !respawningAfterLoad) lookedTick = Find.TickManager.TicksGame;
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
        MapRegistry<CompPhobosPlant>.Add(parent.Map, this);
        MapRegistry<IBuildingMachine>.Add(parent.Map, this);
        MapRegistry<IBuildingWork>.Add(parent.Map, Mending);
        Turnaround.Register();
        foreach (PipeKind kind in PipeKinds) MapComponent_PhobosPipes.For(parent.Map, kind).Add(this);
        if (looks is { Puffs: true }) MapComponent_PhobosFx.For(parent.Map)?.AddSource(parent, looks);
        if (looks is { SeenFromFar: true }) Buildings.Plumes.Join(looks);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        MapRegistry<CompPhobosPlant>.Remove(map, this);
        MapRegistry<IBuildingMachine>.Remove(map, this);
        MapRegistry<IBuildingWork>.Remove(map, Mending);
        // Lifted to be set down again, mending under way goes along (Framework 0.959.0).
        if (!BuildingWorks.GoesAlong(parent)) Mending.StopWork(map);
        Turnaround.Despawned(map);
        Tending.Keeping.Gone();
        sounds?.End();
        foreach (PipeKind kind in PipeKinds) MapComponent_PhobosPipes.For(map, kind).Remove(this);
        MapComponent_PhobosFx.For(map)?.RemoveSource(parent);
        if (looks != null) Buildings.Plumes.Leave(looks, map);
        base.PostDeSpawn(map, mode);
    }

    public override void ReceiveCompSignal(string signal)
    {
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal) Refit();
        else if (signal == CompPowerTrader.PowerTurnedOffSignal && parent.Spawned) sounds?.PowerLost();
    }

    public void SteadyLook()
    {
        // Timed apart at rest and at work (Framework 0.841.0, slice ms-s6), by how it stood as the look began; its machine's look runs inside it.
        using (PhobosTiming.Measure(Run is { Resting: false } ? MachineTiming.PlantWorking : MachineTiming.PlantResting)) LookNow();
    }

    void LookNow()
    {
        int now = Find.TickManager.TicksGame;
        double hours = ElapsedRule.Hours(now, lookedTick, MostHours);
        lookedTick = now;
        if (hours <= 0 || !parent.Spawned || Run is not { } plant) return;
        PlantBooks.Turn(plant.Book, parent.Map);
        Turnaround.Look();
        // Shut for its turnaround it is stopped as by a trip, and more: nothing in it works, whether or not that needs power.
        bool stopped = StoppedByStage() || plant.Stopped;
        bool hasPower = HasPower && !stopped;
        LookAtBatteries(plant, stopped);
        Sizing.Look();
        foreach (PlantWell well in Props.plant!.wells)
        {
            if (!hasPower && !well.unpowered || well.needs != "" && !Fitted(well.needs)) continue;
            double share = well.drying ? CompPhobosDryingPan.Share(parent) : 1;
            plant.Put(plant.Spec.Vessel(well.vessel), plant.SubstanceOf(well.substance), well.kilogramsPerDay * share * hours / 24, new Passage(StreamRoute.Well, well.substance));
        }
        List<PlantLink> links = Props.plant.links;
        if (linkTrouble.Length != links.Count) linkTrouble = new string?[links.Count];
        // A link's pumps are the plant's own, and stop with its power.
        for (int i = 0; i < links.Count; i++) linkTrouble[i] = hasPower ? links[i].Move(plant, parent, hours) : null;
        if (emptying.Count > 0) SeeEmptied(plant);
        // A cold sphere's boil-off needs no power and goes on whatever else the plant does.
        if (plant.Lose(hours) > 0 && Seen.Wants("framework.store-loss", parent)) Seen.Note("framework.store-loss", parent, null, parent.def.defName);
        // A stage of its readings that stops it (Framework 0.831.0), or a trip (0.994.0), stops it as a power cut does, and it asks for nothing while it lasts.
        if (stopped) demandKilowatts = 0;
        plant.WearFactor = WearFactor;
        (int stepBefore, int finishedBefore) = (plant.Batch?.Step ?? 0, plant.Batch?.Finished ?? 0);
        LookAtArc(plant, hasPower);
        plant.Advance(hours, SurroundingsKelvin(), hasPower);
        if (plant.JustFailed >= 0) Turnaround.PartFailed(plant);
        if (plant.Batch is { } batch) SeeBatch(batch, stepBefore, finishedBefore);
        // With the power off it goes on asking for what it last used, so the grid does not see a works that wants nothing, start it, and fail again.
        if (hasPower) demandKilowatts = plant.Resting ? 0 : plant.Plant.Kilowatts();
        if (hasPower && demandKilowatts > 0) loud?.Running();
        if (power != null) power.PowerOutput = -(power.Props.PowerConsumption + (float)((demandKilowatts + SideKilowatts + LineKilowatts) * 1000 / PowerUnits.RealWattsPerGameWatt));
        SeeStanding(plant, hours, hasPower, stopped);
        double seconds = hours * 3600;
        if (!plant.Resting || plant.GivenOff != 0) LostWatts = Math.Max(0, plant.GivenOff / seconds);
        // What the heated pipes took of its spare heat went into them, not the room (card tf8-line-power).
        // Nor what a heat main took of it (Framework 0.1027.0, HM109).
        double toRoom = plant.GivenOff - Math.Min(Math.Max(0, plant.GivenOff), (LineSpareWatts + MainSpareWatts) * seconds);
        if (toRoom != 0) GenTemperature.PushHeat(parent, (float)toRoom * Props.roomHeatPerWattSecond);
        readingsMoved = false;
        for (int i = 0; i < readings.Length; i++) Look(plant, i);
        Looks++;
        LookAtDrifts();
        // Its readings are quantities of the machine model (Framework 0.831.0): the model walks their stages now, unless they hold still and it rests.
        // A building whose machine looks at itself (a generator hall with a day tank) has it walk them at its own look.
        if (Model is { Props.lookedBySibling: true } model) model.LookFor(still: !readingsMoved && plant.Resting);
        else if (readingsMoved) Model?.Wake();
        TroubleLamp();
        sounds?.Look(hours);
        if (!plant.Stopped) Mending.Look();
        Tending.Keeping.Look((int)(hours * GenDate.TicksPerHour));
        if (glower is { } light && light.Glows != Shines) light.UpdateLit(parent.Map);
    }

    /// <summary>How it stands now, and since when, game ticks (Framework 0.1025.0, HM330): since a load at the earliest, as neither is saved.</summary>
    [Unsaved]
    PlantStanding standing;
    [Unsaved]
    int standingSince = -1;
    public PlantStanding Standing => standing;
    /// <summary>The hours it has stood so.</summary>
    public double StandingHours => standingSince < 0 ? 0 : (Find.TickManager.TicksGame - standingSince) / (double)GenDate.TicksPerHour;

    /// <summary>Works out whether it works or what stops it, and writes these hours and its electricity in the book.</summary>
    void SeeStanding(PlantRun plant, double hours, bool hasPower, bool stopped)
    {
        PlantStanding now = PlantStandingRule.Of(plant, hours, hasPower, stopped);
        // What it lacks lies about the map: it waits for somebody to bring it.
        if (now is { Cause: PlantCause.NoFeed, Vessel: >= 0 } && PlantHands.CouldBring(this, plant.Spec.vessels[now.Vessel].key)) now = now with { Cause = PlantCause.Hands };
        if (now != standing || standingSince < 0) standingSince = Find.TickManager.TicksGame;
        standing = now;
        plant.Book.Stood(now.Cause, hours);
        // All it draws: its own devices, a heated store's heater, its share of a heated line, and what it draws idle.
        if (power is { PowerOn: true } && hasPower) plant.Book.Used(PowerUnits.FromGameWatts(-power.PowerOutput) / 1000 * hours);
        // Seen in play (row 3900): a plant's hours written in its book, once for each cause.
        if (now.Cause != PlantCause.None && Seen.Wants("framework.plant-book", parent, now.Cause.ToString()))
            Seen.Note("framework.plant-book", parent, parent.def.defName, now.Cause.ToString());
    }

    /// <summary>Notes a batch moving on, for the test list (Framework 0.1023.0): each step as it is entered, a batch finished, and what one waits for.</summary>
    void SeeBatch(PlantBatch batch, int stepBefore, int finishedBefore)
    {
        string? seen = batch.Finished > finishedBefore ? "finished" : batch.Waiting != null ? "waits" : batch.Step != stepBefore ? batch.Now?.key : null;
        if (seen != null && Seen.Wants("framework.plant-batch", parent, seen)) Seen.Note("framework.plant-batch", parent, parent.def.defName + (seen == "waits" ? ": " + batch.Waiting!.waits : ""), seen);
    }

    /// <summary>
    /// The amber lamp of a works in trouble (Framework 0.810.0, FX2 of docs/development/more-effects.md): lit while a reading stays in a Trouble
    /// stage and the works has its power, from the same moment as the trip sound, flashing for its first seconds, then steady.
    /// </summary>
    void TroubleLamp()
    {
        int since = int.MaxValue;
        for (int i = 0; i < stageSince.Length; i++)
        {
            if (Stage(i) is { level: ReadingLevel.Trouble }) since = Math.Min(since, stageSince[i]);
        }
        // One tripped by a hard hit shows that lamp, the same one, instead.
        if (since == int.MaxValue || !HasPower || Tripped)
        {
            Effects.BuildingFx.DropLamp(parent, TroubleLampKey);
            return;
        }
        Effects.PhobosBuildingFxRulesDef fx = Effects.PhobosBuildingFxRulesDef.Rules;
        Effects.BuildingFx.Lamp(parent, TroubleLampKey, Effects.FxLamp.Flashing(fx.tripLamp, fx.tripSize, fx.tripPeriodTicks, fx.tripLitShare, since + fx.tripFlashTicks));
        if (Seen.Wants("framework.plant-trip-lamp", parent)) Seen.Note("framework.plant-trip-lamp", parent, null, parent.def.defName);
    }

    static readonly object TroubleLampKey = new();

    /// <summary>A blow to the building lands on one of its parts; a catalyst is safe in its vessel. Where parts do not wear, blows spare them too.</summary>
    public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        base.PostPostApplyDamage(dinfo, totalDamageDealt);
        if (totalDamageDealt <= 0f || dinfo.Def == DamageDefOf.Deterioration || !FrameworkMod.Settings.plantPartsWear || Run is not { } plant) return;
        List<PartSpec> parts = plant.Spec.parts;
        int hit = Rand.Range(0, parts.Count);
        if (parts.Count > 0 && parts[hit].catalyst == "") plant.SetHealth(hit, PlantMendRule.AfterHit(plant.HealthOf(hit), totalDamageDealt, parent.MaxHitPoints));
    }

    void Look(PlantRun plant, int reading)
    {
        ReadingSpec spec = plant.Spec.readings[reading];
        double value = PlantReading.Read(plant, spec);
        // Its stage is the machine model's to walk (Framework 0.831.0, StageEntered); a reading that moved wakes the model from its rest.
        if (value != readings[reading] || Looks == 0) readingsMoved = true;
        readings[reading] = value;
        histories[reading]!.Push((float)value);
    }

    // ---- What it says ----

    /// <summary>What is wrong that will not come right by itself, or null.</summary>
    public string? Trouble()
    {
        // It has switched itself off for the batteries' sake: the power needs seeing to (HM152).
        if (Run is { EasedOff: true, Stopped: false }) return EasedLineNow();
        // At its turnaround it is seen to, whatever its readings say.
        if (Run is not { ShutOff: false, Stopped: false } plant) return null;
        for (int i = 0; i < stageSince.Length; i++)
        {
            if (Stage(i) is { level: ReadingLevel.Trouble } stage && Find.TickManager.TicksGame - stageSince[i] >= TroubleTicks)
                return "PhobosPlant_ReadingLine".Translate(Readings[i].label.CapitalizeFirst().Named("READING"), stage.label.Named("STAGE")).Resolve();
        }
        for (int p = 0; p < plant.Spec.parts.Count; p++)
        {
            PartSpec part = plant.Spec.parts[p];
            if (plant.HealthOf(p) < BadlyWorn && Mending.IsWanted(part.key, plant.HealthOf(p)) && !Mending.CanBeTouched(part.key))
                return "PhobosPlant_TroubleHot".Translate(part.label.CapitalizeFirst().Named("PART")).Resolve();
        }
        for (int i = 0; i < troubles.Count; i++)
        {
            if (troubles[i].Trouble is { } sibling) return sibling;
        }
        return Turnaround.Trouble(plant) ?? HeatTrouble();
    }

    // ---- As a building machine (IBuildingMachine) ----

    public ThingWithComps Building => parent;

    /// <summary>What needs seeing to, for the one alert: at most one sentence, as a works has always said (<see cref="Trouble"/>).</summary>
    public void Troubles(List<string> into)
    {
        if (parent.Faction == Faction.OfPlayer && Trouble() is { } trouble) into.Add(trouble);
    }

    /// <summary>A line of the building's log in words, if the works wrote it; null words for one about something the plant no longer has.</summary>
    public bool Says(MachineLine line, out string? words)
    {
        words = null;
        if (line.system != LogSystem) return false;
        if (Props.plant is not { } def) return true;
        PlantSpec spec = def.plant;
        if (line.stage >= 0)
        {
            int reading = spec.Reading(line.quantity);
            if (reading >= 0 && line.stage < spec.readings[reading].stages.Count) words = spec.readings[reading].stages[line.stage].entered;
            return true;
        }
        if (line.quantity == TurnaroundLine) words = "PhobosTurnaround_LogDone".Translate().Resolve();
        else if (line.quantity.StartsWith(FailedLine) && spec.Part(line.quantity[FailedLine.Length..]) is var broken and >= 0)
            words = "PhobosTurnaround_LogFailed".Translate(spec.parts[broken].label.Named("PART")).Resolve();
        else if (EasedWords(spec, line.quantity) is { } eased) words = eased;
        else if (DeskWords(line.quantity) is { } fromDesk) words = fromDesk;
        int part = spec.Part(line.quantity);
        if (part >= 0) words = Tending.ByHand && Tending.Is(line.quantity) ? Tending.Words(static care => care.done, "PhobosPlant_LogTended")
            : (Tending.Is(line.quantity) ? "PhobosPlant_LogTended" : "PhobosPlant_LogMended").Translate(spec.parts[part].label.Named("PART")).Resolve();
        return true;
    }

    /// <summary>The log as saved before Framework 0.812.0, put into the building's one log, each line where it falls by time; a part's line as a service done.</summary>
    void TakeInOldLog()
    {
        if (oldLog == null) return;
        var old = new PlantLog();
        old.Read(oldLog);
        oldLog = null;
        if (old.Lines.Count == 0) return;
        MachineLog<MachineLine> log = Log;
        var merged = new List<MachineLine>(log.lines ?? new List<MachineLine>());
        for (int i = old.Lines.Count - 1; i >= 0; i--)
        {
            PlantLog.Line line = old.Lines[i];
            merged.Add(new MachineLine(line.Tick, LogSystem, line.Key, line.Stage >= 0 ? line.Stage : MachineLine.ServicedStage));
        }
        // Stable, so lines of the same tick keep the order they had.
        var ordered = merged.OrderBy(line => line.Tick).ToList();
        log.lines ??= new List<MachineLine>();
        log.Load(ordered);
        if (Seen.Wants("framework.plant-old-log", parent)) Seen.Note("framework.plant-old-log", parent, old.Lines.Count + " lines", parent.def.defName);
    }

    /// <summary>The scaffold of its turnaround, over its own picture (Framework 0.1027.0).</summary>
    public override void PostPrintOnto(SectionLayer layer)
    {
        base.PostPrintOnto(layer);
        Turnaround.Print(layer);
    }

    public override void PostDraw()
    {
        base.PostDraw();
        if (looks != null && Run is { } plant) looks.Draw(plant);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || Run == null) yield break;
        if (LetOutPort is { } holder)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosPipe_LetOut".Translate(),
                defaultDesc = "PhobosPipe_LetOutDesc".Translate(),
                icon = PlantPictures.LetOut,
                Disabled = GoodAt(holder) == null,
                disabledReason = "PhobosPipe_HolderEmpty".Translate(),
                action = () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(LetOutQuestion(holder), LetGasOut, destructive: true)),
            };
        }
        // A holder has nothing at work to look into; a tank has its readings and its hatch's levels.
        if (HasWindow) yield return new Phobos.Framework.Guide.Command_PhobosGuided(parent.def)
        {
            defaultLabel = "PhobosPlant_Button".Translate(),
            defaultDesc = "PhobosPlant_ButtonDesc".Translate(),
            icon = PlantPictures.Button,
            action = () => Window_PhobosPlant.Toggle(this),
        };
        if (TwoWay is { } tank) yield return EmptyCommand(tank);
    }

    /// <summary>
    /// Empty out (Framework 0.746.0): haulers take every whole good out, whatever the levels, to a stockpile or the ground beside it, and nothing comes in by hand
    /// or by pipe, until it is empty. Greyed with its reason while there is nothing a hauler could carry out.
    /// </summary>
    Command_Toggle EmptyCommand(PlantHatch hatch)
    {
        int heldFor = HeldFor(hatch);
        bool on = Emptying(hatch);
        return new Command_Toggle
        {
            defaultLabel = "PhobosPlant_EmptyOut".Translate(),
            defaultDesc = "PhobosPlant_EmptyOutDesc".Translate(),
            icon = PlantPictures.EmptyOut,
            isActive = () => Emptying(hatch),
            toggleAction = () => SwitchEmptying(hatch),
            Disabled = !on && heldFor < 0,
            disabledReason = heldFor == OneGoodRule.None ? (LetOutPort != null ? "PhobosPlant_EmptyOutPiped".Translate() : "PhobosPlant_TankOther".Translate()).Resolve() : "PhobosPlant_EmptyOutNothing".Translate().Resolve(),
        };
    }

    /// <summary>The question before a gas is let out: one that poisons the air says so (Framework 0.859.0).</summary>
    TaggedString LetOutQuestion(PlantPort holder)
    {
        bool toxic = Run is { } plant && ToxicRelease.CellsOf(plant, plant.Spec.Vessel(holder.vessel), 1) > 0;
        return toxic ? "PhobosPipe_LetOutConfirmToxic".Translate(HeldText().Named("HELD")) : "PhobosPipe_LetOutConfirm".Translate(HeldText().Named("HELD"));
    }

    /// <summary>What a holder has, as "12 kg of nitrogen, 40% full".</summary>
    string HeldText()
    {
        if (Run is not { } plant || LetOutPort is not { } holder || GoodAt(holder) is not { } gas) return "PhobosPipe_HolderEmpty".Translate().Resolve();
        ProcessVessel store = plant.VesselOf(holder.vessel);
        double kilograms = 0;
        for (int i = 0; i < store.Moles.Length; i++) kilograms += store.Substances[i].Kilograms(store.Moles[i]);
        return "PhobosPipe_HolderHolds".Translate(kilograms.ToString(kilograms < 10 ? "0.0" : "0").Named("KG"), gas.label.Named("GAS"), ((float)PlantReading.Full(store)).ToStringPercent().Named("FULL")).Resolve();
    }

    /// <summary>What a tank with a hatch both ways holds, or what it would take while it is empty.</summary>
    string TankText(PlantHatch hatch)
    {
        int heldFor = HeldFor(hatch);
        if (heldFor == OneGoodRule.None)
        {
            // A good that comes and goes by pipe alone (Framework 0.858.0): a cold sphere's ammonia.
            if (Run is not { } plant || LetOutPort is not { } piped || GoodAt(piped) is not { } gas) return "PhobosPlant_TankOther".Translate().Resolve();
            return "PhobosPlant_TankHolds".Translate(plant.Held(plant.Spec.Vessel(piped.vessel)).ToString("N0").Named("KG"), gas.label.Named("GOOD"),
                ((float)PlantReading.Full(plant.VesselOf(piped.vessel))).ToStringPercent().Named("FULL")).Resolve();
        }
        if (heldFor == OneGoodRule.Any)
        {
            if (Run?.KeptBy(hatch.vessel) is { } kept) return "PhobosPlant_TankEmptyKept".Translate(kept.label.Named("GOOD")).Resolve();
            List<string> takes = hatch.goods.Where(good => Uses(hatch, good)).Select(good => good.thing!.label).ToList();
            return takes.Count == 0 ? "PhobosPlant_TankEmptyNothing".Translate().Resolve() : "PhobosPlant_TankEmpty".Translate(takes.ToCommaListOr().Named("GOODS")).Resolve();
        }
        PlantGood held = hatch.goods[heldFor];
        (double kilograms, double room) = PlantHands.Stock(this, hatch);
        return "PhobosPlant_TankHolds".Translate(kilograms.ToString("N0").Named("KG"), held.thing!.label.Named("GOOD"), ((float)(kilograms / Math.Max(1e-6, kilograms + room))).ToStringPercent().Named("FULL")).Resolve();
    }

    /// <summary>The choice a store waits to change to, while it still holds something its controls no longer keep it for (Framework 0.858.0); or null.</summary>
    ControlOption? ChangingTo(PlantHatch hatch)
    {
        if (Run is not { } plant || plant.KeptBy(hatch.vessel) is not { } kept) return null;
        ProcessVessel store = plant.VesselOf(hatch.vessel);
        return PipeNetRule.HoldsAnything(store) && !PipeNetRule.IsAll(store, kept.keepsFor) ? kept : null;
    }

    /// <summary>A good on a pipe at one of the store's ports that it will not take, because the player switched it off at its hatch; or null.</summary>
    PhobosPipedDef? RefusedOnPipe(PlantHatch hatch)
    {
        if (!parent.Spawned) return null;
        foreach (PlantPort port in Ports)
        {
            if (port.vessel != hatch.vessel || port.Good != null) continue;
            if (MapComponent_PhobosPipes.For(parent.Map, port.Kind).GoodsBesideNotJoined(this, port).FirstOrDefault(good => !PipeTakes(good, port.vessel)) is { } good) return good;
        }
        return null;
    }

    /// <summary>A liquid on a pipe at one of the store's ports that it stands apart from, as it holds something else (Framework 0.750.0, TF7); or null.</summary>
    PhobosPipedDef? ApartOnPipe(PlantHatch hatch)
    {
        if (!parent.Spawned) return null;
        foreach (PlantPort port in Ports)
        {
            if (port.vessel != hatch.vessel || port.Good != null || (port.Kind == PipeKind.Gas && !port.bulk)) continue;
            if (MapComponent_PhobosPipes.For(parent.Map, port.Kind).GoodsBesideNotJoined(this, port).FirstOrDefault(good => HoldsOtherThan(good, port.vessel)) is { } good) return good;
        }
        return null;
    }

    /// <summary>Each reading that is not as it should be, and whether somebody must light it.</summary>
    public override string CompInspectStringExtra()
    {
        var text = new StringBuilder();
        if (Run is not { } plant) return "";
        for (int i = 0; i < stageSince.Length; i++)
        {
            if (Stage(i) is { level: not ReadingLevel.Fine } stage)
            {
                text.AppendLine("PhobosPlant_ReadingLine".Translate(Readings[i].label.CapitalizeFirst().Named("READING"), stage.label.Named("STAGE")).Resolve());
            }
        }
        if (plant.WantsLighting()) text.AppendLine("PhobosPlant_WantsLighting".Translate().Resolve());
        if (EasedLineNow() is { } eased) text.AppendLine(eased);
        if (Sizing.On) text.AppendLine("PhobosStacker_Sized".Translate().Resolve());
        // A works that goes in batches says where its batch stands, and the one thing it waits for (Framework 0.1022.0).
        if (plant.Batch is { } batch)
        {
            if (batch.Now is { } step) text.AppendLine("PhobosPlant_BatchLine".Translate(step.label.Named("STEP"), ((float)StepRule.Share(batch.At)).ToStringPercent().Named("SHARE")).Resolve());
            if ((batch.Waiting?.waits ?? ArcWaits) is { } waits) text.AppendLine(waits);
        }
        if (TwoWay is { } tank)
        {
            text.AppendLine(TankText(tank));
            if (Emptying(tank)) text.AppendLine("PhobosPlant_BeingEmptied".Translate().Resolve());
            else if (ChangingTo(tank) is { } next) text.AppendLine("PhobosPlant_TankChanging".Translate(next.label.Named("GOOD")).Resolve());
            else if (RefusedOnPipe(tank) is { } refused)
            {
                text.AppendLine((Run?.KeptBy(tank.vessel) is { } kept && !plant.MayBeGiven(tank.vessel, refused.substances)
                    ? "PhobosPlant_PipeKeptFor".Translate(refused.label.Named("GOOD"), kept.label.Named("KEPT")) : "PhobosPlant_PipeGoodOff".Translate(refused.label.Named("GOOD"))).Resolve());
            }
            else if (ApartOnPipe(tank) is { } apart) text.AppendLine("PhobosPlant_PipeHoldsOther".Translate(apart.label.Named("GOOD")).Resolve());
        }
        if (looks is { SeenFromFar: true } && Buildings.Plumes.Watch?.InspectLine(looks) is { } seen) text.AppendLine(seen);
        if (looks is { Smokes: true } && MapComponent_PhobosStacks.InspectLine(looks) is { } smoke) text.AppendLine(smoke);
        if (Turnaround.StageLine() is { } turnaround) text.AppendLine(turnaround);
        if (Mending.InspectLine() is { } mending) text.AppendLine(mending);
        if (Tending.InspectLine() is { } tending) text.AppendLine(tending);
        if (Tending.Keeping.InspectLine() is { } keeper) text.AppendLine(keeper);
        foreach (string? trouble in linkTrouble)
        {
            if (trouble != null) text.AppendLine(trouble);
        }
        if (parent.Spawned && Ports.Count > 0)
        {
            MapComponent_PhobosPipes gasPipes = parent.Map.GetComponent<MapComponent_PhobosGasPipes>();
            if (HoldsAnyGas)
            {
                text.AppendLine(HeldText().CapitalizeFirst());
                if (!PortsOf(PipeKind.Gas).Any(port => gasPipes.IsJoined(this, port))) text.AppendLine("PhobosPipe_HolderUnjoined".Translate().Resolve());
            }
            // A port whose store has a hatch, or that holds whatever comes, needs no pipe: haulers see to it.
            else foreach (PlantPort port in Ports)
            {
                // A heat main is a use for waste heat, not something the plant waits for: the window's own part says when it is on none. A boiler is for its main.
                if (port.Good == null || Hatches.Any(hatch => hatch.vessel == port.vessel) || (port.heat != null && !FiredMain(port))) continue;
                if (!MapComponent_PhobosPipes.For(parent.Map, port.Kind).IsJoined(this, port))
                    text.AppendLine("PhobosPipe_Unjoined".Translate(plant.Spec.vessels[plant.Spec.Vessel(port.vessel)].label.CapitalizeFirst().Named("PORT")).Resolve());
            }
        }
        return text.ToString().TrimEndNewlines();
    }

    // ---- The save ----

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lookedTick, "PhobosPlant_looked", -1);
        Scribe_Values.Look(ref demandKilowatts, "PhobosPlant_demand");
        Scribe_Collections.Look(ref switched, "PhobosPlant_switched", LookMode.Value);
        Scribe_Collections.Look(ref levels, "PhobosPlant_levels", LookMode.Value, LookMode.Deep);
        Scribe_Collections.Look(ref filledWith, "PhobosPlant_filledWith", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref emptying, "PhobosPlant_emptying", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            switched ??= new List<string>();
            levels ??= new Dictionary<string, HatchLevels>();
            filledWith ??= new Dictionary<string, string>();
            emptying ??= new List<string>();
        }
        ExposeHeat();
        ExposeEasing();
        ExposeArc();
        ExposeDesk();
        Mending.ExposeData();
        Tending.ExposeData();
        Turnaround.ExposeData();
        Sizing.ExposeData();
        // The one log (Framework 0.812.0): saved where a machine on the model saves its own, by the machine where the building has one, else by the works.
        // The old key is only ever read, once, and the lines it held go into the one log after the load.
        if (Scribe.mode != LoadSaveMode.Saving) Scribe_Collections.Look(ref oldLog, "PhobosPlant_log", LookMode.Value);
        if (Model == null)
        {
            Scribe_Collections.Look(ref ownLog.lines, "PhobosMachine_Log", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                ownLog.lines ??= new List<MachineLine>();
                ownLog.lines.RemoveAll(line => line == null);
            }
        }
        if (Scribe.mode == LoadSaveMode.PostLoadInit) TakeInOldLog();
        List<string>? lines = Scribe.mode == LoadSaveMode.Saving && run != null ? PlantRecord.Write(run) : saved;
        Scribe_Collections.Look(ref lines, "PhobosPlant_state", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.Saving) saved = lines;
        List<string>? book = Scribe.mode == LoadSaveMode.Saving && run != null ? run.Book.Write() : savedBook;
        Scribe_Collections.Look(ref book, "PhobosPlant_book", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.Saving) savedBook = book;
        IReadOnlyList<ReadingSpec> specs = Readings;
        if (histories.Length != specs.Count) histories = new HistoryRing?[specs.Count];
        for (int i = 0; i < specs.Count; i++)
        {
            ScribeHistory.Look(ref histories[i], "PhobosPlant_history_" + specs[i].key, HistoryRing.SamplesFor(HistoryHours, LookTicks), (float)specs[i].least, (float)specs[i].most);
        }
    }
}
