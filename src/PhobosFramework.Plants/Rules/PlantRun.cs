using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// One plant at work, made from its <see cref="PlantSpec"/>: the sums, with the parts' wear, the controls, the fitted upgrades and the power joined to
/// them (Framework 0.423.0). A worn part never changes a result: it changes the device it is part of, and the plant answers by itself. Game-free; a game
/// saves <see cref="Health"/>, <see cref="Chosen"/> and the vessels' contents and calls <see cref="Advance"/>.
/// </summary>
public sealed class PlantRun
{
    /// <summary>How far the outside's heat may drift before a plant at rest is worked out again, kelvin.</summary>
    const double RestDrift = 1;
    /// <summary>How near the outside's heat a vessel must be for the plant to rest, kelvin.</summary>
    const double RestKelvin = 0.5;
    /// <summary>The share of a part's starting heat its vessel must cool below before the next heating counts as a start.</summary>
    const double CooledShare = 0.7;

    /// <summary>One figure something may change, with what it is when nothing does.</summary>
    sealed class Slot
    {
        public int Target;
        public bool Vessel;
        public PlantFigure Figure;
        public double Base, Value;
    }

    readonly struct Change
    {
        public readonly int Slot;
        public readonly double Set, Times;

        public Change(int slot, double set, double times) => (Slot, Set, Times) = (slot, set, times);
    }

    public readonly PlantSpec Spec;
    public readonly ProcessPlant Plant;
    /// <summary>Each part's health, 1 sound to 0 gone. A catalyst's is its vessel's activity: read it with <see cref="HealthOf"/>.</summary>
    public readonly double[] Health;
    /// <summary>For each control, the option the player chose. What it works at is <see cref="Option"/>.</summary>
    public readonly int[] Chosen;
    /// <summary>The steps it has turned itself down to spare the batteries (Framework 0.1029.0, HM152): 0 for none. Set at each look, so not saved here.</summary>
    public int EasedSteps { get; private set; }
    /// <summary>How fast parts wear and catalysts age, as a setting: 0 not at all, 1 as written.</summary>
    public double WearFactor { get => Plant.CatalystAging; set => Plant.CatalystAging = value; }
    /// <summary>The joules given to the surroundings over the last <see cref="Advance"/>: walls, coolers and motors, not what went up a flue.</summary>
    public double GivenOff { get; private set; }
    /// <summary>Nothing is hot, moving or changing: it costs nothing until something is.</summary>
    public bool Resting { get; private set; }
    /// <summary>The batch it works through (Framework 0.1022.0), or null for a plant that always works.</summary>
    public PlantBatch? Batch { get; }
    /// <summary>What came in, went out and was used, quadrum by quadrum (Framework 0.1025.0, HM330). Whatever puts into a store or takes from one says by which way.</summary>
    public readonly PlantBook Book = new();
    /// <summary>The stores its own devices make into, and those they draw from (<see cref="PlantStandingRule.StoresOf"/>).</summary>
    public readonly int[] Products, Feeds;
    /// <summary>Its first turbine, or -1: such a plant works while it makes electricity (Framework 0.1040.0).</summary>
    public readonly int Turbine;
    /// <summary>The main of a plant that only takes heat, to be rid of it, or -1: a cooling tower. It makes nothing, burns nothing, and water goes with the heat.</summary>
    public readonly int Sheds;
    /// <summary>The kilograms made over the last <see cref="Advance"/>: what came into its product stores or, for a plant with none, left its feeds.</summary>
    public double Made { get; private set; }

    readonly List<Slot> slots = new();
    readonly Change[][][] controls;
    /// <summary>What each step of a batch changes, in the steps' order; none for a plant that always works.</summary>
    readonly Change[][] steps = Array.Empty<Change[]>();
    Change[] fitted = Array.Empty<Change>();
    /// <summary>For each device: whether it is dead without electricity, and whether some change already switches it.</summary>
    readonly bool[] needsPower, switched;
    readonly List<(int slot, PartEffect effect)>[] effects;
    readonly int[] partCatalyst, wearVessel;
    readonly bool[] started;
    readonly (int slot, double times)[] fouled = Array.Empty<(int, double)>();
    readonly int foulingDevice = -1, failsPart = -1;
    bool powered = true;
    double ranAirKelvin;
    /// <summary>The device that has to be struck, or -1 (Framework 0.1045.0, HM306).</summary>
    public readonly int Strikes;
    /// <summary>What it would do were it struck, 0 to 1.</summary>
    double strikeWorking;
    bool struck;
    /// <summary>Whether its arc burns. The game strikes it (<see cref="ArcStrikeRule"/>), saves it, and puts it out with the power.</summary>
    public bool Struck
    {
        get => struck;
        set
        {
            if (Strikes < 0 || struck == value) return;
            struck = value;
            Tune();
        }
    }

    double neutrons;
    /// <summary>
    /// The moles of neutrons an hour that a source outside it sends into its linked device (Framework 0.1069.0; <see cref="DeviceSpec.linked"/>). The game sets it at each look,
    /// so it is not saved.
    /// </summary>
    public double Neutrons
    {
        get => neutrons;
        set
        {
            if (neutrons == value) return;
            neutrons = Math.Max(0, value);
            Tune();
        }
    }

    bool called;
    /// <summary>Whether something outside it wants what it does (Framework 0.1069.0): its devices that wait for a call work only then. Set at each look, so not saved.</summary>
    public bool Called
    {
        get => called;
        set
        {
            if (called == value) return;
            called = value;
            Tune();
        }
    }

    /// <summary>Whether it is a plant that waits to be called, and nobody calls.</summary>
    public bool Uncalled => !called && Spec.devices.Exists(static device => device.onCall);

    /// <summary>Whether its linked source is wanted now: the step that uses neutrons runs, and it has its electricity.</summary>
    public bool WantsNeutrons
    {
        get
        {
            for (int d = 0; d < Spec.devices.Count; d++)
            {
                if (Spec.devices[d].linked && Plant.Devices[d].Working > 0) return true;
            }
            return false;
        }
    }

    /// <summary>Whether it is set to work now, struck or not.</summary>
    public bool WantsArc => Strikes >= 0 && strikeWorking > 0;

    PlantRun(PlantSpec spec, ProcessPlant plant)
    {
        Spec = spec;
        Plant = plant;
        (Products, Feeds) = PlantStandingRule.StoresOf(spec);
        Turbine = spec.devices.FindIndex(device => device.kind == ProcessDeviceKind.Turbine);
        Sheds = Products.Length > 0 || HeatProduct >= 0 || Turbine >= 0 ? -1 : spec.devices.FindIndex(device => device.kind == ProcessDeviceKind.Main && device.feed != "");
        Health = new double[spec.parts.Count];
        Array.Fill(Health, 1);
        Chosen = new int[spec.controls.Count];
        for (int i = 0; i < Chosen.Length; i++) Chosen[i] = spec.controls[i].Start;
        needsPower = new bool[spec.devices.Count];
        for (int i = 0; i < needsPower.Length; i++) needsPower[i] = NeedsPower(spec.devices[i]);
        switched = new bool[spec.devices.Count];
        controls = new Change[spec.controls.Count][][];
        for (int c = 0; c < controls.Length; c++)
        {
            controls[c] = new Change[spec.controls[c].options.Count][];
            for (int o = 0; o < controls[c].Length; o++) controls[c][o] = Resolve(spec.controls[c].options[o].changes);
        }
        effects = new List<(int, PartEffect)>[spec.parts.Count];
        partCatalyst = new int[spec.parts.Count];
        wearVessel = new int[spec.parts.Count];
        started = new bool[spec.parts.Count];
        for (int p = 0; p < effects.Length; p++)
        {
            PartSpec part = spec.parts[p];
            effects[p] = new List<(int, PartEffect)>();
            foreach (PartEffect effect in part.does)
            {
                foreach (int slot in SlotsFor(effect.at, effect.figure)) effects[p].Add((slot, effect));
            }
            partCatalyst[p] = part.catalyst == "" ? -1 : spec.Vessel(part.catalyst);
            wearVessel[p] = part.wear.vessel == "" ? -1 : spec.Vessel(part.wear.vessel);
        }
        if (spec.batch != null)
        {
            Batch = new PlantBatch(this, spec.AllBatches());
            steps = spec.AllSteps().ConvertAll(step => Resolve(step.changes)).ToArray();
        }
        if (spec.fouling is { } fouling)
        {
            var all = new List<(int, double)>();
            foreach (FoulingEffect effect in fouling.does)
            {
                foreach (int slot in SlotsFor(effect.at, effect.figure)) all.Add((slot, effect.times));
            }
            fouled = all.ToArray();
            foulingDevice = spec.Device(fouling.device);
            failsPart = spec.Part(fouling.fails);
        }
        Strikes = spec.devices.FindIndex(device => device.strikes > 0);
        NoteStarts();
        Tune();
    }

    /// <summary>Whether a device is dead without electricity. A turbine counts as one: it asks for none, but what stops a works (a trip, a stage) stops it too.</summary>
    public static bool NeedsPower(DeviceSpec device) =>
        !device.unpowered && (device.fan || device.kind is ProcessDeviceKind.Heater or ProcessDeviceKind.Mover or ProcessDeviceKind.Cell or ProcessDeviceKind.Chiller
            or ProcessDeviceKind.NeutronSource or ProcessDeviceKind.Turbine || (device.kind == ProcessDeviceKind.Main && device.feed != ""));

    /// <summary>A new plant, or null with the first thing wrong with its blueprint (<see cref="PlantCheck"/> says all of them).</summary>
    public static PlantRun? Make(PlantSpec spec, Func<string, SubstanceFigures?> substance, Func<string, ReactionFigures?> reaction, double airKelvin, out string error)
    {
        List<string> problems = PlantCheck.Problems(spec, substance, reaction);
        if (problems.Count > 0)
        {
            error = problems[0];
            return null;
        }
        error = "";
        spec.NameSteps();
        var substances = new Substance[spec.substances.Count];
        var air = new List<(int, double)>();
        for (int i = 0; i < substances.Length; i++)
        {
            SubstanceFigures figures = substance(spec.substances[i])!;
            substances[i] = figures.Build(spec.substances[i]);
            if (figures.airShare > 0) air.Add((i, figures.airShare));
        }
        var reactions = new Reaction[spec.reactions.Count];
        for (int i = 0; i < reactions.Length; i++) reactions[i] = reaction(spec.reactions[i])!.Build(spec.reactions[i], substances, out _)!;
        var vessels = new ProcessVessel[spec.vessels.Count];
        for (int i = 0; i < vessels.Length; i++) vessels[i] = Vessel(spec, spec.vessels[i], substances, airKelvin);
        var devices = new ProcessDevice[spec.devices.Count];
        for (int i = 0; i < devices.Length; i++) devices[i] = Device(spec, spec.devices[i]);
        return new PlantRun(spec, new ProcessPlant(substances, reactions, vessels, devices, air.ToArray()) { AirKelvin = airKelvin });
    }

    static ProcessVessel Vessel(PlantSpec plant, VesselSpec spec, IReadOnlyList<Substance> substances, double airKelvin)
    {
        var vessel = new ProcessVessel(spec.key, substances, spec.litres, spec.wallKj * 1000, airKelvin, spec.store)
        {
            Room = spec.store && spec.room > 0 ? spec.room : double.PositiveInfinity, FullBar = spec.fullBar, CatalystKilograms = spec.catalystKg,
        };
        if (spec.catalystPerHour > 0)
        {
            vessel.Catalyst = new CatalystSpec
            {
                AgePerHour = spec.catalystPerHour, ReferenceKelvin = PlantSpec.Kelvin(spec.catalystCelsius), Activation = spec.catalystActivationKj * 1000,
            };
        }
        foreach (SubstanceAmount held in spec.holds) vessel.Moles[plant.substances.IndexOf(held.substance)] = held.amount;
        return vessel;
    }

    static ProcessDevice Device(PlantSpec plant, DeviceSpec spec)
    {
        var device = new ProcessDevice(spec.key, spec.kind)
        {
            From = Place(plant, spec.from), To = Place(plant, spec.to), Rating = spec.rating, OpensAtBar = spec.opensAtBar, OneWay = spec.oneWay,
            InletBar = spec.inletBar, MostBar = spec.mostBar > 0 ? spec.mostBar : double.PositiveInfinity,
            MostMoles = spec.mostMoles > 0 ? spec.mostMoles : double.PositiveInfinity, MostFull = spec.mostFull > 0 ? spec.mostFull : double.PositiveInfinity,
            LeastMoles = spec.leastMoles, StopsFull = spec.stopsFull == "" ? -1 : plant.Vessel(spec.stopsFull), ExcessAir = spec.excessAir,
            FlueRecovery = spec.flueRecovery, HeldBack = spec.heldBack, Together = spec.together, PacedBy = spec.pacedBy == "" ? -1 : plant.Device(spec.pacedBy), Efficiency = spec.efficiency, KilowattHoursPerMole = spec.kilowattHoursPerMole,
            SetKelvin = double.IsNaN(spec.setCelsius) ? 0 : PlantSpec.Kelvin(spec.setCelsius), Watch = spec.watch == "" ? -1 : plant.Vessel(spec.watch),
            Reaction = spec.reaction == "" ? -1 : plant.reactions.IndexOf(spec.reaction), OwnHeat = NeutronSourceRule.OwnHeat(spec, out _),
            Follows = spec.follows == "" ? -1 : plant.Device(spec.follows), KindledBy = spec.kindledBy == "" ? -1 : plant.Device(spec.kindledBy), Pilot = spec.pilot, AirFrom = spec.airFrom == "" ? -1 : plant.Device(spec.airFrom), Least = spec.least, Outdoors = spec.outdoors,
            Feed = spec.feed == "" ? -1 : plant.Vessel(spec.feed), FeedKilograms = spec.feedPerKwh,
        };
        device.FlueThrough = spec.flueThrough.ConvertAll(plant.Vessel).ToArray();
        (device.FlueShare, device.AirThrough, device.AirShare) = (spec.flueShare, spec.airThrough == "" ? -1 : plant.Vessel(spec.airThrough), spec.airShare);
        if (!double.IsNaN(spec.restBelow)) device.RestBelow = PlantSpec.Kelvin(spec.restBelow);
        if (!double.IsNaN(spec.watchBelow)) device.WatchBelow = PlantSpec.Kelvin(spec.watchBelow);
        if (!double.IsNaN(spec.watchAbove)) device.WatchAbove = PlantSpec.Kelvin(spec.watchAbove);
        if (spec.only.Count > 0)
        {
            device.Only = new int[spec.only.Count];
            for (int i = 0; i < spec.only.Count; i++) device.Only[i] = plant.substances.IndexOf(spec.only[i]);
        }
        if (spec.holdsBack.Count > 0) device.HoldsBack = spec.holdsBack.ConvertAll(held => plant.substances.IndexOf(held)).ToArray();
        device.Outlets = new (int, int)[spec.outlets.Count];
        for (int i = 0; i < spec.outlets.Count; i++) device.Outlets[i] = (plant.substances.IndexOf(spec.outlets[i].substance), Place(plant, spec.outlets[i].vessel));
        return device;
    }

    static int Place(PlantSpec plant, string vessel) => vessel == "" || vessel == PlantSpec.OpenAir ? ProcessDevice.Air : plant.Vessel(vessel);

    public ProcessVessel VesselOf(string key) => Plant.Vessels[Spec.Vessel(key)];
    public ProcessDevice DeviceOf(string key) => Plant.Devices[Spec.Device(key)];
    public int SubstanceOf(string key) => Spec.substances.IndexOf(key);

    // ---- The figures ----

    /// <summary>The figures a name stands for: a vessel's, a device's, or one for each device of a group.</summary>
    List<int> SlotsFor(string at, PlantFigure figure) =>
        PlantFigures.OfVessel(figure) ? new List<int> { SlotFor(Spec.Vessel(at), figure) } : Spec.DevicesAt(at).ConvertAll(device => SlotFor(device, figure));

    int SlotFor(int target, PlantFigure figure)
    {
        bool vessel = PlantFigures.OfVessel(figure);
        int found = slots.FindIndex(slot => slot.Target == target && slot.Vessel == vessel && slot.Figure == figure);
        if (found >= 0) return found;
        slots.Add(new Slot
        {
            Target = target, Vessel = vessel, Figure = figure,
            Base = vessel ? PlantFigures.Written(Spec.vessels[target], figure) : PlantFigures.Written(Spec.devices[target], figure),
        });
        return slots.Count - 1;
    }

    Change[] Resolve(IReadOnlyList<PlantChange> changes)
    {
        var found = new List<Change>(changes.Count);
        foreach (PlantChange change in changes)
        {
            foreach (int slot in SlotsFor(change.at, change.figure)) found.Add(new Change(slot, change.set, change.times));
        }
        return found.ToArray();
    }

    /// <summary>Sets what the fitted upgrades change. One that names what this plant has not is found by <see cref="PlantCheck.Changes"/>, not here.</summary>
    public void Fit(IReadOnlyList<PlantChange> changes)
    {
        fitted = Resolve(changes);
        Tune();
    }

    /// <summary>Chooses a control's option.</summary>
    public void Choose(int control, int option)
    {
        Chosen[control] = option;
        Tune();
    }

    /// <summary>Turns itself down by some steps to spare the batteries, or back up (Framework 0.1029.0).</summary>
    public void EaseTo(int steps)
    {
        if (steps == EasedSteps) return;
        EasedSteps = steps;
        Tune();
    }

    /// <summary>The option a control works at now: the player's, or the one it has turned itself down to.</summary>
    public int Option(int control) => EasedSteps == 0 ? Chosen[control] : Spec.controls[control].Eased(Chosen[control], EasedSteps);

    ControlOption OptionOf(int control) => Spec.controls[control].options[Option(control)];

    /// <summary>It works at less than the player chose, to spare the batteries.</summary>
    public bool Eased => EasedSteps > 0 && Spec.EaseControl is var control and >= 0 && Option(control) != Chosen[control];

    /// <summary>It has turned itself off to spare the batteries.</summary>
    public bool EasedOff => Eased && OptionOf(Spec.EaseControl).off;

    /// <summary>The option that keeps a store for some goods only, as the controls stand now (Framework 0.858.0), or null where none does.</summary>
    public ControlOption? KeptBy(string vessel)
    {
        for (int c = 0; c < Chosen.Length; c++)
        {
            ControlOption option = OptionOf(c);
            if (option.keeps != "" && option.keeps == vessel) return option;
        }
        return null;
    }

    /// <summary>Whether a store may be given all of these substances, as the controls stand now: always, where no control keeps it for some goods only.</summary>
    public bool MayBeGiven(string vessel, IEnumerable<string> substances)
    {
        if (KeptBy(vessel) is not { } option) return true;
        foreach (string substance in substances)
        {
            if (!option.keepsFor.Contains(substance)) return false;
        }
        return true;
    }

    /// <summary>A control stands at an option that shuts the plant down.</summary>
    public bool ShutOff => AnyChosen(option => option.off);

    /// <summary>A control stands at an option that asks for no batch after the one under way.</summary>
    public bool NoMoreBatches => AnyChosen(option => option.lastBatch);

    /// <summary>Whether a control stands at an option that goes past a step of the batch (Framework 0.1050.0).</summary>
    public bool Skips(string step) => AnyChosen(option => option.skips.Contains(step));

    /// <summary>The kind of batch that begins next, as the controls stand (Framework 0.1067.0): the first, unless an option names another.</summary>
    public int NextBatch
    {
        get
        {
            for (int c = 0; c < Chosen.Length && Spec.batches.Count > 0; c++)
            {
                if (OptionOf(c).batch is not ("" or null) and var wanted && Spec.batches.FindIndex(each => each.key == wanted) is var found and >= 0) return found + 1;
            }
            return 0;
        }
    }

    bool AnyChosen(Predicate<ControlOption> test)
    {
        for (int c = 0; c < Chosen.Length; c++)
        {
            if (test(OptionOf(c))) return true;
        }
        return false;
    }

    /// <summary>Works every changed figure out again: the blueprint's, then what sets it (controls, the batch's step, then upgrades), then what multiplies it, then the power.</summary>
    public void Tune()
    {
        foreach (Slot slot in slots) slot.Value = slot.Base;
        // A plant shut off does nothing of its step: the option's own changes stand.
        Change[] step = Batch is { StepOfAll: var at and > 0 } && !ShutOff ? steps[at - 1] : Array.Empty<Change>();
        for (int c = 0; c < controls.Length; c++) Set(controls[c][Option(c)]);
        Set(step);
        Set(fitted);
        for (int c = 0; c < controls.Length; c++) Multiply(controls[c][Option(c)]);
        Multiply(step);
        Multiply(fitted);
        for (int p = 0; p < effects.Length; p++)
        {
            double health = HealthOf(p);
            foreach ((int slot, PartEffect effect) in effects[p]) slots[slot].Value *= Effect(effect, health);
        }
        foreach ((int slot, double times) in fouled) slots[slot].Value *= FoulingRule.Effect(times, Runs);
        tunedRuns = Runs;
        Array.Clear(switched, 0, switched.Length);
        foreach (Slot slot in slots)
        {
            if (slot.Vessel)
            {
                PlantFigures.Write(Plant.Vessels[slot.Target], slot.Figure, slot.Value);
                continue;
            }
            if (slot.Figure == PlantFigure.Working)
            {
                switched[slot.Target] = true;
                if (!powered && needsPower[slot.Target]) slot.Value = 0;
            }
            PlantFigures.Write(Plant.Devices[slot.Target], slot.Figure, slot.Value);
        }
        // A device nothing else switches is switched by the power alone.
        for (int d = 0; d < switched.Length; d++)
        {
            if (!switched[d]) Plant.Devices[d].Working = powered || !needsPower[d] ? Spec.devices[d].working : 0;
            // Shut for its turnaround, nothing in it works but its walls and its reliefs.
            if (Stopped && Plant.Devices[d].Kind is not (ProcessDeviceKind.Wall or ProcessDeviceKind.Valve)) Plant.Devices[d].Working = 0;
            if (Spec.devices[d].onCall && !called) Plant.Devices[d].Working = 0;
            if (Spec.devices[d].linked) Plant.Devices[d].Rating = neutrons;
            if (d != Strikes) continue;
            strikeWorking = Plant.Devices[d].Working;
            if (!struck) Plant.Devices[d].Working = 0;
        }
        Resting = false;
    }

    void Set(Change[] changes)
    {
        foreach (Change change in changes)
        {
            if (!double.IsNaN(change.Set)) slots[change.Slot].Value = change.Set;
        }
    }

    void Multiply(Change[] changes)
    {
        foreach (Change change in changes) slots[change.Slot].Value *= change.Times;
    }

    /// <summary>What a part's health multiplies a figure by.</summary>
    public static double Effect(PartEffect effect, double health)
    {
        if (health >= effect.from) return effect.sound;
        if (health <= effect.to) return effect.failed;
        return effect.failed + (effect.sound - effect.failed) * (health - effect.to) / (effect.from - effect.to);
    }

    // ---- Fouling and the turnaround (Framework 0.1027.0; docs/development/machines-and-chemistry/running-a-works.md, HM345 to HM353) ----

    /// <summary>What has built up in it since it was last clean, in runs between turnarounds (<see cref="FoulingRule"/>), how often its foulest part has failed since, and its pace, runs a day.</summary>
    public double Runs { get; private set; }
    public int Failures { get; private set; }
    public double RunsPerDay { get; private set; } = -1;
    double tunedRuns;
    /// <summary>The part that failed of its dirt in the last <see cref="Advance"/>, or -1.</summary>
    public int JustFailed { get; private set; } = -1;
    /// <summary>Less than this many runs changes no figure worth working out again.</summary>
    const double RunsWorthTuning = 0.005;

    /// <summary>Whether it is shut for its turnaround: its fires go out, nothing in it works, and it is cooled.</summary>
    public bool Stopped { get; private set; }

    public void Stop(bool stopped)
    {
        if (Stopped == stopped) return;
        Stopped = stopped;
        if (stopped)
        {
            foreach (ProcessDevice device in Plant.Devices) device.Lit = false;
        }
        Tune();
    }

    /// <summary>The heat of its hottest vessel that is no store, kelvin.</summary>
    public double Hottest()
    {
        double hottest = Plant.AirKelvin;
        foreach (ProcessVessel vessel in Plant.Vessels)
        {
            if (!vessel.Store) hottest = Math.Max(hottest, vessel.Kelvin);
        }
        return hottest;
    }

    /// <summary>Its turnaround is done: every part is as new and nothing has built up.</summary>
    public void MakeGood()
    {
        for (int p = 0; p < Health.Length; p++)
        {
            if (partCatalyst[p] >= 0) Plant.Vessels[partCatalyst[p]].CatalystActivity = 1;
            else
            {
                CarryOff(p, 1);
                Health[p] = 1;
            }
        }
        Runs = 0;
        Failures = 0;
        Tune();
    }

    public void RestoreFouling(double runs, int failures, double pace) => (Runs, Failures, RunsPerDay) = (Math.Max(0, runs), Math.Max(0, failures), pace);

    /// <summary>What these hours of work left in it; the foulest part fails when its day has come.</summary>
    void Foul(double hours)
    {
        if (foulingDevice < 0 || Stopped) return;
        ProcessDevice works = Plant.Devices[foulingDevice];
        double pace = WearFactor * (works.Kind == ProcessDeviceKind.Main ? Math.Max(0, works.MainKilowatts) / Spec.fouling!.fullKilowatts : Duty(foulingDevice) * works.Rating / Spec.devices[foulingDevice].rating),
            brings = FoulingRule.Brings(Spec.fouling!, pace, hours);
        RunsPerDay = FoulingRule.Smoothed(RunsPerDay, brings * 24 / hours, hours);
        Runs += brings;
        Book.Aged(brings, 0);
        if (Runs >= FoulingRule.FailsAt(Failures) && WearFactor > 0)
        {
            Failures++;
            JustFailed = failsPart;
            SetHealth(failsPart, 0);
        }
        else if (Runs - tunedRuns >= RunsWorthTuning) Tune();
    }

    /// <summary>Drained and blown through, a shut plant cools faster than its walls alone would let it. Its heat goes where theirs does.</summary>
    void CoolShut(double hours)
    {
        double share = 1 - Math.Exp(-hours / TurnaroundRule.CoolHours);
        foreach (ProcessVessel vessel in Plant.Vessels)
        {
            if (vessel.Store || vessel.Kelvin <= Plant.AirKelvin) continue;
            double joules = vessel.HeatCapacity() * (vessel.Kelvin - Plant.AirKelvin) * share;
            vessel.Warm(-joules);
            Plant.LostJoules += joules;
        }
    }

    // ---- The parts ----

    public double HealthOf(int part) => partCatalyst[part] >= 0 ? Plant.Vessels[partCatalyst[part]].CatalystActivity : Health[part];

    /// <summary>Mends a part, breaks it, or puts back what a save held.</summary>
    public void SetHealth(int part, double health)
    {
        health = Math.Clamp(health, 0, 1);
        if (partCatalyst[part] >= 0) Plant.Vessels[partCatalyst[part]].CatalystActivity = health;
        else
        {
            // What had settled in the old part goes with as much of it as is made new.
            if (health > Health[part]) CarryOff(part, (health - Health[part]) / (1 - Health[part]));
            Health[part] = health;
        }
        Tune();
    }

    /// <summary>What harms a part that has settled in its vessel, moles (Framework 0.1055.0, <see cref="WearSpec.harmedBy"/>).</summary>
    double Settled(int part) => Spec.parts[part].wear.harmedBy is { } harm && wearVessel[part] >= 0 ? Plant.Vessels[wearVessel[part]].Moles[SubstanceOf(harm.substance)] : 0;

    void CarryOff(int part, double share)
    {
        double settled = Settled(part);
        if (settled <= 0) return;
        int substance = SubstanceOf(Spec.parts[part].wear.harmedBy!.substance);
        double gone = Plant.Vessels[wearVessel[part]].Take(substance, settled * Math.Clamp(share, 0, 1));
        Booked(wearVessel[part], substance, -Plant.Substances[substance].Kilograms(gone), Passage.Lost);
    }

    /// <summary>Notes which vessels are already past their parts' starting heat, so loading a save is not a start.</summary>
    public void NoteStarts()
    {
        for (int p = 0; p < started.Length; p++)
        {
            double above = Spec.parts[p].wear.startAbove;
            started[p] = wearVessel[p] >= 0 && !double.IsNaN(above) && Plant.Vessels[wearVessel[p]].Kelvin > PlantSpec.Kelvin(above);
        }
    }

    /// <summary>The devices each name asked for stands for, found once: a map's looks ask every frame.</summary>
    readonly Dictionary<string, int[]> named = new();

    /// <summary>Of the devices a name stands for, the one that worked hardest over the last <see cref="Advance"/>: of a group of fires, the one that burns.</summary>
    public int Busiest(string name)
    {
        if (!named.TryGetValue(name, out int[]? devices)) named[name] = devices = Spec.DevicesAt(name).ToArray();
        int best = devices[0];
        for (int i = 1; i < devices.Length; i++) if (Duty(devices[i]) > Duty(best)) best = devices[i];
        return best;
    }

    /// <summary>How hard a device worked over the last <see cref="Advance"/>, 0 to 1.</summary>
    public double Duty(int device)
    {
        ProcessDevice d = Plant.Devices[device];
        if (d.Rating <= 0) return 0;
        double share = d.Kind switch
        {
            ProcessDeviceKind.Mover => d.Flow / d.Rating,
            ProcessDeviceKind.Heater or ProcessDeviceKind.Cell => d.Kilowatts / d.Rating,
            ProcessDeviceKind.Chiller or ProcessDeviceKind.Turbine => d.HeatKilowatts / d.Rating,
            ProcessDeviceKind.Burner => PlantReading.BurnedKilowatts(Plant, d) / d.Rating,
            // A main has no most: its work is counted as either going or not.
            ProcessDeviceKind.Main => d.MainKilowatts != 0 ? 1 : 0,
            ProcessDeviceKind.NeutronSource => d.Flow * Plant.Reactions[d.Reaction].Nuclear!.Change.NeutronsIn / d.Rating,
            _ => d.HeatKilowatts != 0 || d.Flow > 0 ? 1 : 0,
        };
        return Math.Clamp(share, 0, 1);
    }

    void Wear(double hours)
    {
        List<string>? spared = Batch?.Now?.spares;
        for (int p = 0; p < Health.Length; p++)
        {
            WearSpec wear = Spec.parts[p].wear;
            double lost = wear.perDay * hours / 24 * (wear.device == "" ? 1 : Duty(Busiest(wear.device)));
            if (wearVessel[p] >= 0)
            {
                double celsius = Plant.Vessels[wearVessel[p]].Kelvin - PlantSpec.ZeroCelsius;
                if (!double.IsNaN(wear.hardAbove) && celsius > wear.hardAbove && spared?.Contains(Spec.parts[p].key) != true) lost *= Math.Pow(2, (celsius - wear.hardAbove) / wear.doublesEvery);
                if (wear.harmedBy != null) lost *= 1 + Settled(p) / (wear.harmedBy.amount * Plant.Vessels[wearVessel[p]].Litres);
                if (!double.IsNaN(wear.startAbove)) lost += Start(p, celsius, wear);
            }
            if (partCatalyst[p] >= 0) continue;
            double before = Health[p];
            Health[p] = Math.Max(0, before - lost * WearFactor);
            Book.Aged(0, before - Health[p]);
        }
    }

    double Start(int part, double celsius, WearSpec wear)
    {
        if (!started[part] && celsius > wear.startAbove)
        {
            started[part] = true;
            return wear.perStart;
        }
        if (started[part] && celsius < wear.startAbove * CooledShare) started[part] = false;
        return 0;
    }

    // ---- Its time ----

    /// <summary>Lights every burner that is not shut off and has fuel.</summary>
    public void Light()
    {
        foreach (ProcessDevice device in Plant.Devices)
        {
            if (Lightable(device)) device.Lit = true;
        }
        Resting = false;
    }

    /// <summary>Whether a burner is out, has fuel, and is not shut off: somebody should light it.</summary>
    public bool WantsLighting()
    {
        foreach (ProcessDevice device in Plant.Devices)
        {
            if (!device.Lit && Lightable(device)) return true;
        }
        return false;
    }

    bool Lightable(ProcessDevice device)
    {
        // A burner with no size is not there yet (an upgrade gives the lime kiln's oil burner its size, Framework 0.774.0), so nobody is asked to light it.
        if (device.Kind != ProcessDeviceKind.Burner || device.Pilot || device.Working <= 0 || device.Rating <= 0) return false;
        foreach (ReactionTerm term in Plant.Reactions[device.Reaction].Terms)
        {
            if (term.Count < 0 && Plant.Air[term.Substance] <= 0 && Plant.Vessels[device.From].Moles[term.Substance] <= 0) return false;
        }
        return true;
    }

    /// <summary>It was taken down and set up again: every fire is out and everything in it is at the surroundings' heat.</summary>
    public void GoCold(double airKelvin)
    {
        foreach (ProcessDevice device in Plant.Devices) device.Lit = false;
        foreach (ProcessVessel vessel in Plant.Vessels) vessel.Kelvin = airKelvin;
        NoteStarts();
        Resting = false;
    }

    /// <summary>Something was put in or taken out, by hand or by pipe: a plant at rest looks again.</summary>
    public void Touch() => Resting = false;

    /// <summary>The kilograms of a substance a store holds, and the kilograms more it has room for.</summary>
    public (double held, double room) Stock(int vessel, int substance)
    {
        ProcessVessel store = Plant.Vessels[vessel];
        Substance what = Plant.Substances[substance];
        return (what.Kilograms(store.Moles[substance]), double.IsInfinity(store.Room) ? double.PositiveInfinity : what.Kilograms(Math.Max(0, store.Room - store.AllMoles())));
    }

    /// <summary>Writes in the book what passed a store: kilograms of one substance, in above nothing and out below it.</summary>
    void Booked(int vessel, int substance, double kilograms, Passage by) =>
        Book.Passed(Spec.vessels[vessel].key, Spec.substances[substance], kilograms, Plant.Substances[substance].MolesIn(kilograms), by);

    /// <summary>
    /// Writes in the book what a store gained and lost since its moles were copied, by one way: for the pipes, which share many stores out at once. Returns the
    /// kilograms gained, less those lost.
    /// </summary>
    public double Passed(int vessel, ReadOnlySpan<double> before, Passage by)
    {
        double[] now = Plant.Vessels[vessel].Moles;
        double gained = 0;
        for (int i = 0; i < now.Length; i++)
        {
            if (now[i] == before[i]) continue;
            double kilograms = Plant.Substances[i].Kilograms(now[i] - before[i]);
            Booked(vessel, i, kilograms, by);
            gained += kilograms;
        }
        return gained;
    }

    /// <summary>
    /// Puts a substance into a store, by hand or from a well, as much as there is room for. Returns the kilograms that went in. The book is told the way it came.
    /// </summary>
    public double Put(int vessel, int substance, double kilograms, Passage by = default)
    {
        double into = Math.Min(kilograms, Stock(vessel, substance).room);
        if (into <= 0) return 0;
        ProcessVessel store = Plant.Vessels[vessel];
        store.Add(substance, into / Plant.Substances[substance].Kilograms(1), store.Kelvin);
        Booked(vessel, substance, into, by);
        Touch();
        return into;
    }

    /// <summary>
    /// The kilograms of several substances a store holds as one good, and the kilograms more of it there is room for (Framework 0.669.0, a still's chemfuel:
    /// light, middle and heavy cuts together). The room is the free moles at the good's mean weight, its substances in the shares given (by mass), or equal
    /// shares where none are.
    /// </summary>
    public (double held, double room) Stock(int vessel, IReadOnlyList<int> substances, IReadOnlyList<double>? shares = null)
    {
        if (substances.Count == 1) return Stock(vessel, substances[0]);
        ProcessVessel store = Plant.Vessels[vessel];
        double held = 0, molesPerKilogram = 0, whole = 0;
        for (int i = 0; i < substances.Count; i++)
        {
            Substance what = Plant.Substances[substances[i]];
            held += what.Kilograms(store.Moles[substances[i]]);
            double share = shares != null && i < shares.Count ? shares[i] : 1;
            molesPerKilogram += share * what.MolesIn(1);
            whole += share;
        }
        if (double.IsInfinity(store.Room)) return (held, double.PositiveInfinity);
        double free = Math.Max(0, store.Room - store.AllMoles());
        return (held, whole <= 0 || molesPerKilogram <= 0 ? 0 : free * whole / molesPerKilogram);
    }

    /// <summary>Takes several substances out of a store by the shovel as one good, and the same share of whatever else lies in it (Framework 0.669.0).</summary>
    public double Shovel(int vessel, IReadOnlyList<int> substances, double kilograms, Passage by = default) =>
        Shovel(vessel, Stock(vessel, substances).held, kilograms, by);

    /// <summary>Takes a substance out of a store by the shovel, and the same share of whatever else lies in it: wet fertiliser is taken with its water.</summary>
    public double Shovel(int vessel, int substance, double kilograms, Passage by = default) => Shovel(vessel, Stock(vessel, substance).held, kilograms, by);

    /// <summary>Takes a share of all a store holds but gas: the kilograms wanted of those it holds of the good.</summary>
    double Shovel(int vessel, double held, double kilograms, Passage by)
    {
        ProcessVessel store = Plant.Vessels[vessel];
        if (held <= 0 || kilograms <= 0) return 0;
        double share = Math.Min(1, kilograms / held);
        for (int i = 0; i < store.Moles.Length; i++)
        {
            if (store.Moles[i] > 0 && Plant.Substances[i].Phase != MatterPhase.Gas)
                Booked(vessel, i, -Plant.Substances[i].Kilograms(store.Take(i, store.Moles[i] * share)), by);
        }
        Touch();
        return held * share;
    }

    /// <summary>Every store that loses a share of what it holds by itself loses it for these hours (Framework 0.741.0, <see cref="StoreLossRule"/>). Returns the kilograms lost.</summary>
    public double Lose(double hours)
    {
        double lost = 0;
        for (int v = 0; v < Spec.vessels.Count; v++)
        {
            VesselSpec spec = Spec.vessels[v];
            if (!spec.store || (spec.lossPerDay <= 0 && spec.lossOf.Count == 0)) continue;
            double usual = StoreLossRule.Share(spec.lossPerDay, hours);
            ProcessVessel store = Plant.Vessels[v];
            for (int i = 0; i < store.Moles.Length; i++)
            {
                if (store.Moles[i] <= 0) continue;
                // A substance that boils off at its own rate (Framework 0.858.0), else the store's.
                double share = usual;
                for (int s = 0; s < spec.lossOf.Count; s++)
                {
                    if (spec.lossOf[s].substance == Spec.substances[i]) share = StoreLossRule.Share(spec.lossOf[s].amount, hours);
                }
                if (share <= 0) continue;
                double gone = Plant.Substances[i].Kilograms(store.Take(i, store.Moles[i] * share));
                Booked(v, i, -gone, Passage.Lost);
                lost += gone;
            }
        }
        return lost;
    }

    /// <summary>
    /// How fast a holed store leaks now, kilograms an hour (Framework 0.742.0, <see cref="StoreBreachRule"/>), at this share of the building's hit points: none
    /// for a vessel that is no store or has no breach figures.
    /// </summary>
    public double LeakRate(int vessel, double hitPointShare)
    {
        VesselSpec spec = Spec.vessels[vessel];
        if (!spec.store || spec.breach is not { } breach) return 0;
        double holed = StoreBreachRule.Holed(hitPointShare, breach.below), worn = SealsWorn(breach);
        if (holed <= 0 && worn <= 0) return 0;
        ProcessVessel store = Plant.Vessels[vessel];
        double full = double.IsInfinity(store.Room) || store.Room <= 0 ? 0 : store.AllMoles() / store.Room;
        return StoreBreachRule.KilogramsPerHour(Held(vessel), full, holed, breach.fullPerHour, breach.dry) + StoreBreachRule.KilogramsPerHour(Held(vessel), full, worn, breach.sealsPerHour, breach.dry);
    }

    /// <summary>How far a store's seals let it leak, 0 sound to 1 gone (Framework 0.1055.0, HM158).</summary>
    double SealsWorn(BreachSpec breach) => breach.seals == "" ? 0 : StoreBreachRule.Holed(HealthOf(Spec.Part(breach.seals)), breach.sealsBelow);

    /// <summary>Whether a store leaks by its worn seals while the building itself is whole enough to hold.</summary>
    public bool LeaksBySeals(int vessel, double hitPointShare) => Spec.vessels[vessel].breach is { } breach && SealsWorn(breach) > 0 && StoreBreachRule.Holed(hitPointShare, breach.below) <= 0;

    /// <summary>
    /// The share by weight of what a store holds that makes fires near it fiercer once it is let out (Framework 0.858.0, <see cref="BreachSpec.feeds"/>): all of
    /// it where the breach names nothing, none for a cold sphere of ammonia or an empty store.
    /// </summary>
    public double FeedsFires(int vessel)
    {
        if (Spec.vessels[vessel].breach is not { } breach) return 0;
        double held = Held(vessel);
        if (held <= 0) return 0;
        if (breach.feeds.Count == 0) return 1;
        ProcessVessel store = Plant.Vessels[vessel];
        double feeding = 0;
        for (int i = 0; i < store.Moles.Length; i++)
        {
            if (store.Moles[i] > 0 && breach.feeds.Contains(Spec.substances[i])) feeding += Plant.Substances[i].Kilograms(store.Moles[i]);
        }
        return feeding / held;
    }

    /// <summary>
    /// The heat a store and all in it hold, joules a kelvin, at this heat (Framework 0.744.0, <see cref="HeatedStoreRule"/>): its walls' and each substance's, by
    /// its own heat capacity there.
    /// </summary>
    public double HeatHeld(int vessel, double kelvin)
    {
        ProcessVessel store = Plant.Vessels[vessel];
        double joules = Spec.vessels[vessel].wallKj * 1000;
        for (int i = 0; i < store.Moles.Length; i++)
        {
            if (store.Moles[i] > 0) joules += store.Moles[i] * Plant.Substances[i].Cp(kelvin);
        }
        return joules;
    }

    /// <summary>The kilograms of everything a vessel holds.</summary>
    public double Held(int vessel)
    {
        ProcessVessel store = Plant.Vessels[vessel];
        double kilograms = 0;
        for (int i = 0; i < store.Moles.Length; i++)
        {
            if (store.Moles[i] > 0) kilograms += Plant.Substances[i].Kilograms(store.Moles[i]);
        }
        return kilograms;
    }

    /// <summary>Lets this many kilograms out of a vessel, a like share of all it holds (Framework 0.742.0): a holed tank's leak. Returns the kilograms that went.</summary>
    public double Drain(int vessel, double kilograms) => Drain(vessel, kilograms, Passage.Lost);

    /// <summary>The same by a way the book is told: fuel a building's own engine burns (Framework 0.1050.0).</summary>
    public double Drain(int vessel, double kilograms, Passage by)
    {
        double held = Held(vessel);
        if (held <= 0 || kilograms <= 0) return 0;
        double share = Math.Min(1, kilograms / held);
        ProcessVessel store = Plant.Vessels[vessel];
        for (int i = 0; i < store.Moles.Length; i++)
        {
            if (store.Moles[i] > 0) Booked(vessel, i, -Plant.Substances[i].Kilograms(store.Take(i, store.Moles[i] * share)), by);
        }
        Touch();
        return held * share;
    }

    // ---- Heat mains (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md) ----

    /// <summary>The kilowatt-hours it gave to heat mains between the last two looks: what a plant whose only product is heat has made.</summary>
    public double HeatGiven { get; private set; }
    /// <summary>The kilowatt-hours it took from them, likewise: what a cooling tower does (Framework 0.1040.0).</summary>
    public double HeatTaken { get; private set; }
    double heatGivenSince, heatTakenSince;
    /// <summary>The kilowatts of electricity its turbines made over the last <see cref="Advance"/> (Framework 0.1040.0).</summary>
    public double Electricity { get; private set; }

    /// <summary>The main a plant makes heat for by a fire of its own while it makes nothing else, or -1: a works boiler.</summary>
    public int HeatProduct
    {
        get
        {
            if (Products.Length > 0) return -1;
            for (int d = 0; d < Spec.devices.Count; d++)
            {
                if (Fired(d)) return d;
            }
            return -1;
        }
    }

    /// <summary>Whether a main's heat comes from a fire lit for it, so it is asked only for what waste heat does not give.</summary>
    public bool Fired(int device)
    {
        DeviceSpec main = Spec.devices[device];
        return main.kind == ProcessDeviceKind.Main && Spec.devices.Exists(other => other.kind == ProcessDeviceKind.Burner && other.follows == main.key);
    }

    /// <summary>Whether a main's fire is in, with fuel under it and what goes with its heat there too: it can give when asked, if not at once.</summary>
    public bool FireIn(int device)
    {
        ProcessDevice main = Plant.Devices[device];
        if (main.Working <= 0 || (main.Feed >= 0 && Held(main.Feed) <= 0)) return false;
        for (int d = 0; d < Plant.Devices.Count; d++)
        {
            if (Plant.Devices[d] is { Kind: ProcessDeviceKind.Burner, Lit: true, Working: > 0, Rating: > 0 } fire && fire.Follows == device && Held(fire.From) > 0) return true;
        }
        return false;
    }

    /// <summary>The kilowatts a main can give to a grade over these seconds (<see cref="HeatMainRule.Gives"/>), no more than its feed's water goes with.</summary>
    public double HeatOffer(int device, double gradeKelvin, double seconds)
    {
        ProcessDevice main = Plant.Devices[device];
        if (main.Working <= 0 || main.Rating <= 0 || seconds <= 0) return 0;
        ProcessVessel vessel = Plant.Vessels[main.From];
        return Fed(main, HeatMainRule.Gives(vessel.HeatCapacity(), vessel.Kelvin, gradeKelvin, main.SetKelvin, main.Rating * main.Working, seconds) / seconds / 1000, seconds);
    }

    /// <summary>The kilowatts a main would take from a grade over these seconds, no more than its feed's water carries off.</summary>
    public double HeatAsk(int device, double gradeKelvin, double seconds)
    {
        ProcessDevice main = Plant.Devices[device];
        if (main.Working <= 0 || main.Rating <= 0 || seconds <= 0) return 0;
        ProcessVessel vessel = Plant.Vessels[main.From];
        return Fed(main, HeatMainRule.Takes(vessel.HeatCapacity(), vessel.Kelvin, gradeKelvin, main.SetKelvin, main.Rating * main.Working, seconds) / seconds / 1000, seconds);
    }

    /// <summary>So many kilowatts, or as many as its feed's water goes with over these seconds.</summary>
    double Fed(ProcessDevice main, double kilowatts, double seconds) => main.Feed < 0 ? kilowatts : Math.Min(kilowatts, Held(main.Feed) / main.FeedKilograms / (seconds / 3600));

    /// <summary>
    /// What the ledger settled for a main over these seconds: kilowatts given above nothing, taken below it. The heat leaves or enters its vessel, what goes with
    /// it leaves its feed, and the book is told. <paramref name="wanted"/> says whether anybody asked for its heat, whether or not it could give any.
    /// </summary>
    public void SettleHeat(int device, double kilowatts, bool wanted, double seconds)
    {
        ProcessDevice main = Plant.Devices[device];
        if (main.Wanted != wanted) Touch();
        main.Wanted = wanted;
        main.MainKilowatts = kilowatts;
        double kilowattHours = kilowatts * seconds / 3600;
        if (kilowattHours == 0) return;
        Plant.ToMain(main, kilowattHours * 1000 * ProcessPlant.KilojoulesPerKilowattHour);
        if (main.Feed >= 0) Drain(main.Feed, main.FeedKilograms * Math.Abs(kilowattHours), new Passage(StreamRoute.Used));
        if (kilowattHours > 0) heatGivenSince += kilowattHours;
        else heatTakenSince -= kilowattHours;
        Book.Mains(kilowattHours);
        Touch();
    }

    /// <summary>Heat that would have gone through its walls went to a main instead (HM111): only the book is told, as its vessels are cooled by their walls already.</summary>
    public void GaveWaste(double kilowattHours) => Book.Mains(Math.Max(0, kilowattHours));

    /// <summary>Notes what a main gave a store that is kept hot: the store's own figures move its heat (<see cref="HeatedStoreRule"/>).</summary>
    public void TookForStore(double kilowattHours) => Book.Mains(-Math.Max(0, kilowattHours));

    /// <summary>The kilograms in its product stores or, for a plant that makes into none, those gone from its feeds: what grows as it makes.</summary>
    double MadeSoFar()
    {
        double sum = 0;
        foreach (int product in Products) sum += Held(product);
        if (Products.Length > 0) return sum;
        foreach (int feed in Feeds) sum -= Held(feed);
        return sum;
    }

    /// <summary>Works it out for a span, and writes in the book the fuel it burnt and the heat it gave.</summary>
    void Work(double hours)
    {
        Tune();
        Plant.Advance(hours);
        double burnt = 0;
        foreach (ProcessDevice device in Plant.Devices)
        {
            if (device.Kind == ProcessDeviceKind.Burner) burnt += PlantReading.BurnedKilowatts(Plant, device);
        }
        Book.Burnt(burnt * hours);
    }

    public void Advance(double hours, double airKelvin, bool hasPower)
    {
        if (hours <= 0) return;
        Made = 0;
        JustFailed = -1;
        Electricity = 0;
        (HeatGiven, heatGivenSince) = (heatGivenSince, 0);
        (HeatTaken, heatTakenSince) = (heatTakenSince, 0);
        if (Resting && hasPower == powered && Math.Abs(airKelvin - ranAirKelvin) < RestDrift)
        {
            GivenOff = 0;
            return;
        }
        powered = hasPower;
        ranAirKelvin = airKelvin;
        Plant.AirKelvin = airKelvin;
        double before = Plant.LostJoules, electricBefore = Plant.MadeJoules, madeBefore = MadeSoFar();
        if (Batch == null || Stopped) Work(hours);
        // A long look is caught up a quarter of an hour at a time, each step following the last.
        else for (double left = hours; left > 1e-9; left -= StepRule.LongestMove)
        {
            Work(Math.Min(left, StepRule.LongestMove));
            Batch.Move(Math.Min(left, StepRule.LongestMove), hasPower);
        }
        if (Stopped) CoolShut(hours);
        GivenOff = Plant.LostJoules - before;
        Made = MadeSoFar() - madeBefore;
        double generated = (Plant.MadeJoules - electricBefore) / 1000 / ProcessPlant.KilojoulesPerKilowattHour;
        Electricity = generated / hours;
        Book.Generated(generated);
        Book.Heat(GivenOff / 1000 / ProcessPlant.KilojoulesPerKilowattHour);
        Resting = Still() && Batch is null or { Stands: true };
        if (!Resting)
        {
            Wear(hours);
            Foul(hours);
        }
    }

    /// <summary>Whether the last step found nothing hot, nothing moving and nothing reacting.</summary>
    bool Still()
    {
        foreach (ProcessDevice device in Plant.Devices)
        {
            if (device.Flow > 1e-6 || device.Kilowatts > 1e-6 || device.Lit) return false;
        }
        foreach (ProcessVessel vessel in Plant.Vessels)
        {
            if (!vessel.Store && Math.Abs(vessel.Kelvin - Plant.AirKelvin) > RestKelvin) return false;
        }
        foreach (double speed in Plant.Speeds)
        {
            if (Math.Abs(speed) > 1e-6) return false;
        }
        return true;
    }
}
