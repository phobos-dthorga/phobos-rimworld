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
    /// <summary>For each control, the option in use.</summary>
    public readonly int[] Chosen;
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
    /// <summary>The kilograms made over the last <see cref="Advance"/>: what came into its product stores or, for a plant with none, left its feeds.</summary>
    public double Made { get; private set; }

    readonly List<Slot> slots = new();
    readonly Change[][][] controls;
    /// <summary>What each step of a batch changes, in the steps' order; none for a plant that always works.</summary>
    readonly Change[][] steps = Array.Empty<Change[]>();
    Change[] fitted = Array.Empty<Change>();
    /// <summary>For each device: whether it is dead without electricity, and whether some change already switches it.</summary>
    readonly bool[] needsPower, switched;
    readonly (int slot, PartEffect effect)[][] effects;
    readonly int[] partCatalyst, wearDevice, wearVessel;
    readonly bool[] started;
    bool powered = true;
    double ranAirKelvin;

    PlantRun(PlantSpec spec, ProcessPlant plant)
    {
        Spec = spec;
        Plant = plant;
        (Products, Feeds) = PlantStandingRule.StoresOf(spec);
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
        effects = new (int, PartEffect)[spec.parts.Count][];
        partCatalyst = new int[spec.parts.Count];
        wearDevice = new int[spec.parts.Count];
        wearVessel = new int[spec.parts.Count];
        started = new bool[spec.parts.Count];
        for (int p = 0; p < effects.Length; p++)
        {
            PartSpec part = spec.parts[p];
            effects[p] = new (int, PartEffect)[part.does.Count];
            for (int e = 0; e < effects[p].Length; e++) effects[p][e] = (SlotFor(part.does[e].at, part.does[e].figure), part.does[e]);
            partCatalyst[p] = part.catalyst == "" ? -1 : spec.Vessel(part.catalyst);
            wearDevice[p] = part.wear.device == "" ? -1 : spec.Device(part.wear.device);
            wearVessel[p] = part.wear.vessel == "" ? -1 : spec.Vessel(part.wear.vessel);
        }
        if (spec.batch != null)
        {
            Batch = new PlantBatch(this, spec.batch);
            steps = spec.batch.steps.ConvertAll(step => Resolve(step.changes)).ToArray();
        }
        NoteStarts();
        Tune();
    }

    /// <summary>Whether a device is dead without electricity.</summary>
    public static bool NeedsPower(DeviceSpec device) =>
        !device.unpowered && (device.kind is ProcessDeviceKind.Heater or ProcessDeviceKind.Mover or ProcessDeviceKind.Cell or ProcessDeviceKind.Chiller
            or ProcessDeviceKind.NeutronSource);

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
            LeastMoles = spec.leastMoles, ExcessAir = spec.excessAir,
            FlueRecovery = spec.flueRecovery, HeldBack = spec.heldBack, Together = spec.together, Efficiency = spec.efficiency, KilowattHoursPerMole = spec.kilowattHoursPerMole,
            SetKelvin = double.IsNaN(spec.setCelsius) ? 0 : PlantSpec.Kelvin(spec.setCelsius), Watch = spec.watch == "" ? -1 : plant.Vessel(spec.watch),
            Reaction = spec.reaction == "" ? -1 : plant.reactions.IndexOf(spec.reaction), OwnHeat = NeutronSourceRule.OwnHeat(spec, out _),
        };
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

    int SlotFor(string at, PlantFigure figure)
    {
        bool vessel = PlantFigures.OfVessel(figure);
        int target = vessel ? Spec.Vessel(at) : Spec.Device(at);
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
        var found = new Change[changes.Count];
        for (int i = 0; i < found.Length; i++) found[i] = new Change(SlotFor(changes[i].at, changes[i].figure), changes[i].set, changes[i].times);
        return found;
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

    /// <summary>The option that keeps a store for some goods only, as the controls stand now (Framework 0.858.0), or null where none does.</summary>
    public ControlOption? KeptBy(string vessel)
    {
        for (int c = 0; c < Chosen.Length; c++)
        {
            ControlOption option = Spec.controls[c].options[Chosen[c]];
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

    bool AnyChosen(Predicate<ControlOption> test)
    {
        for (int c = 0; c < Chosen.Length; c++)
        {
            if (test(Spec.controls[c].options[Chosen[c]])) return true;
        }
        return false;
    }

    /// <summary>Works every changed figure out again: the blueprint's, then what sets it (controls, the batch's step, then upgrades), then what multiplies it, then the power.</summary>
    public void Tune()
    {
        foreach (Slot slot in slots) slot.Value = slot.Base;
        // A plant shut off does nothing of its step: the option's own changes stand.
        Change[] step = Batch is { Step: var at and > 0 } && !ShutOff ? steps[at - 1] : Array.Empty<Change>();
        for (int c = 0; c < controls.Length; c++) Set(controls[c][Chosen[c]]);
        Set(step);
        Set(fitted);
        for (int c = 0; c < controls.Length; c++) Multiply(controls[c][Chosen[c]]);
        Multiply(step);
        Multiply(fitted);
        for (int p = 0; p < effects.Length; p++)
        {
            double health = HealthOf(p);
            foreach ((int slot, PartEffect effect) in effects[p]) slots[slot].Value *= Effect(effect, health);
        }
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

    // ---- The parts ----

    public double HealthOf(int part) => partCatalyst[part] >= 0 ? Plant.Vessels[partCatalyst[part]].CatalystActivity : Health[part];

    /// <summary>Mends a part, breaks it, or puts back what a save held.</summary>
    public void SetHealth(int part, double health)
    {
        health = Math.Clamp(health, 0, 1);
        if (partCatalyst[part] >= 0) Plant.Vessels[partCatalyst[part]].CatalystActivity = health;
        else Health[part] = health;
        Tune();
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

    /// <summary>How hard a device worked over the last <see cref="Advance"/>, 0 to 1.</summary>
    public double Duty(int device)
    {
        ProcessDevice d = Plant.Devices[device];
        if (d.Rating <= 0) return 0;
        double share = d.Kind switch
        {
            ProcessDeviceKind.Mover => d.Flow / d.Rating,
            ProcessDeviceKind.Heater or ProcessDeviceKind.Cell => d.Kilowatts / d.Rating,
            ProcessDeviceKind.Chiller => d.HeatKilowatts / d.Rating,
            ProcessDeviceKind.Burner => PlantReading.BurnedKilowatts(Plant, d) / d.Rating,
            ProcessDeviceKind.NeutronSource => d.Flow * Plant.Reactions[d.Reaction].Nuclear!.Change.NeutronsIn / d.Rating,
            _ => d.HeatKilowatts != 0 || d.Flow > 0 ? 1 : 0,
        };
        return Math.Clamp(share, 0, 1);
    }

    void Wear(double hours)
    {
        for (int p = 0; p < Health.Length; p++)
        {
            WearSpec wear = Spec.parts[p].wear;
            double lost = wear.perDay * hours / 24 * (wearDevice[p] < 0 ? 1 : Duty(wearDevice[p]));
            if (wearVessel[p] >= 0)
            {
                double celsius = Plant.Vessels[wearVessel[p]].Kelvin - PlantSpec.ZeroCelsius;
                if (!double.IsNaN(wear.hardAbove) && celsius > wear.hardAbove) lost *= Math.Pow(2, (celsius - wear.hardAbove) / wear.doublesEvery);
                if (!double.IsNaN(wear.startAbove)) lost += Start(p, celsius, wear);
            }
            if (partCatalyst[p] < 0) Health[p] = Math.Max(0, Health[p] - lost * WearFactor);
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
        if (device.Kind != ProcessDeviceKind.Burner || device.Working <= 0 || device.Rating <= 0) return false;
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
        double holed = StoreBreachRule.Holed(hitPointShare, breach.below);
        if (holed <= 0) return 0;
        ProcessVessel store = Plant.Vessels[vessel];
        double full = double.IsInfinity(store.Room) || store.Room <= 0 ? 0 : store.AllMoles() / store.Room;
        return StoreBreachRule.KilogramsPerHour(Held(vessel), full, holed, breach.fullPerHour, breach.dry);
    }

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
    public double Drain(int vessel, double kilograms)
    {
        double held = Held(vessel);
        if (held <= 0 || kilograms <= 0) return 0;
        double share = Math.Min(1, kilograms / held);
        ProcessVessel store = Plant.Vessels[vessel];
        for (int i = 0; i < store.Moles.Length; i++)
        {
            if (store.Moles[i] > 0) Booked(vessel, i, -Plant.Substances[i].Kilograms(store.Take(i, store.Moles[i] * share)), Passage.Lost);
        }
        Touch();
        return held * share;
    }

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
        if (Resting && hasPower == powered && Math.Abs(airKelvin - ranAirKelvin) < RestDrift)
        {
            GivenOff = 0;
            return;
        }
        powered = hasPower;
        ranAirKelvin = airKelvin;
        Plant.AirKelvin = airKelvin;
        double before = Plant.LostJoules, madeBefore = MadeSoFar();
        if (Batch == null) Work(hours);
        // A long look is caught up a quarter of an hour at a time, each step following the last.
        else for (double left = hours; left > 1e-9; left -= StepRule.LongestMove)
        {
            Work(Math.Min(left, StepRule.LongestMove));
            Batch.Move(Math.Min(left, StepRule.LongestMove), hasPower);
        }
        GivenOff = Plant.LostJoules - before;
        Made = MadeSoFar() - madeBefore;
        Book.Heat(GivenOff / 1000 / ProcessPlant.KilojoulesPerKilowattHour);
        Resting = Still() && Batch is null or { Stands: true };
        if (!Resting) Wear(hours);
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
