using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a device in a plant does.</summary>
public enum ProcessDeviceKind
{
    /// <summary>Electric heat into <see cref="ProcessDevice.To"/>, up to <see cref="ProcessDevice.SetKelvin"/>.</summary>
    Heater,
    /// <summary>Heat across a wall between <see cref="ProcessDevice.From"/> and <see cref="ProcessDevice.To"/>, whichever is hotter.</summary>
    Wall,
    /// <summary>A pump, blower or compressor: so many moles an hour from one to the other.</summary>
    Mover,
    /// <summary>A valve, flue or relief: flows by itself from higher pressure to lower, above <see cref="ProcessDevice.OpensAtBar"/>.</summary>
    Valve,
    /// <summary>An electric cell: current drives <see cref="ProcessDevice.Reaction"/> uphill.</summary>
    Cell,
    /// <summary>A refrigerator: takes heat out of <see cref="ProcessDevice.From"/> down to <see cref="ProcessDevice.SetKelvin"/> and sheds it outside. The colder it
    /// holds and the hotter the day, the more electricity each bit of cold costs.</summary>
    Chiller,
    /// <summary>An open flame: burns what <see cref="ProcessDevice.From"/> holds with outside air, by <see cref="ProcessDevice.Reaction"/>, and leaves its heat in
    /// <see cref="ProcessDevice.To"/>. The flue gas goes to the open air at that vessel's heat, so the hotter it is kept, the more goes up the flue.</summary>
    Burner,
    /// <summary>
    /// So many moles of neutrons an hour into <see cref="ProcessDevice.From"/> while it has power (Framework 0.1018.0): they drive one nuclear step,
    /// <see cref="ProcessDevice.Reaction"/>, each turning one atom, until its share is turned. What it draws ends as heat outside.
    /// </summary>
    NeutronSource,
    /// <summary>
    /// A join to a heat main (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM102): heat out of <see cref="ProcessDevice.From"/> to
    /// the main while it is hotter, or into it while it is cooler. It moves nothing by itself: the ledger says how much, once a look (<see cref="HeatLedgerRule"/>).
    /// </summary>
    Main,
    /// <summary>
    /// A turbine and its generator (Framework 0.1040.0; docs/development/machines-and-chemistry/works-heat.md, HM128): takes heat from <see cref="ProcessDevice.From"/>,
    /// makes a share of it electricity (<see cref="ProcessDevice.Efficiency"/>) and leaves the rest in <see cref="ProcessDevice.To"/>. It eases off as that nears
    /// <see cref="ProcessDevice.SetKelvin"/>: with nobody to take what it leaves, it stops.
    /// </summary>
    Turbine,
}

/// <summary>
/// One working part of a plant. What it can do is a rating; what it does is that times <see cref="Working"/>, which the game sets from the part's
/// wear, its power and whether it is switched on. Game-free.
/// </summary>
public sealed class ProcessDevice
{
    /// <summary>Stands for the open air, as a place to take from or send to.</summary>
    public const int Air = -1;

    public readonly string Key;
    public readonly ProcessDeviceKind Kind;
    /// <summary>The vessels it works between, or <see cref="Air"/>.</summary>
    public int From = Air, To = Air;
    /// <summary>Its rating. Heater: kilowatts. Wall: kilowatts for each kelvin of difference. Mover: moles an hour. Valve: moles an hour for each bar
    /// of difference. Cell: kilowatts. Burner:
    /// kilowatts of fuel. Chiller: kilowatts of heat taken out. Neutron source: moles of neutrons an hour. Main: kilowatts for each kelvin of difference.
    /// Turbine: kilowatts of heat taken.</summary>
    public double Rating;
    /// <summary>0 to 1: the share of its rating it can do now.</summary>
    public double Working = 1;
    /// <summary>The only substances a mover or valve takes; null for every gas.</summary>
    public int[]? Only;
    /// <summary>Mover and valve: what a membrane holds back of all that would go through, and the share of it, 0 to 1.</summary>
    public int[]? HoldsBack;
    public double HeldBack;
    /// <summary>Heater and chiller: the heat it holds. Wall: it carries heat only while the hotter side is above this (a thermostat), 0 for always. Turbine: it stops when
    /// what it leaves its heat in is this hot.</summary>
    public double SetKelvin;
    /// <summary>Valve: what it opens at.</summary>
    public double OpensAtBar;
    /// <summary>Valve: it lets nothing back.</summary>
    public bool OneWay = true;
    /// <summary>Mover: it stops when what it fills reaches this pressure.</summary>
    public double MostBar = double.PositiveInfinity;
    /// <summary>Mover: below this pressure at its inlet it moves less, in proportion; 0 for no such limit.</summary>
    public double InletBar;
    /// <summary>Mover: it stops when what it fills holds this many moles of what it takes: a hopper's feed kept level.</summary>
    public double MostMoles = double.PositiveInfinity;
    /// <summary>Mover: it stops when solids and liquids take up this share of what it fills, whatever they are: a shaft heaped to its mouth.</summary>
    public double MostFull = double.PositiveInfinity;
    /// <summary>Mover: it leaves this many moles of what it takes behind: an overflow pipe at that level.</summary>
    public double LeastMoles;
    /// <summary>The store that stops it while full, or -1 (Framework 0.1055.0).</summary>
    public int StopsFull = -1;
    /// <summary>Burner: whether it is alight. Someone lights it; it goes out when its fuel runs out or it is shut off, not when it has banked itself by what it
    /// watches.</summary>
    public bool Lit;
    /// <summary>Burner: the air drawn, against the least its fuel needs.</summary>
    public double ExcessAir = 1.5;
    /// <summary>Burner: the share of the flue's heat that warms the air coming in, so less goes up it.</summary>
    public double FlueRecovery;
    /// <summary>Burner: the vessels its flue gas goes through before the open air, in order, and the share it gives each of what it is hotter by (Framework 0.1050.0).</summary>
    public int[] FlueThrough = Array.Empty<int>();
    public double FlueShare;
    /// <summary>Burner: the vessel the air it draws comes through, or -1, and the share of that vessel's heat above the air's that comes with it (Framework 0.1050.0).</summary>
    public int AirThrough = -1;
    public double AirShare;
    /// <summary>Burner: the mover whose air it burns with, or -1; and for that mover, the moles its burners have had of it since it last moved (Framework 0.1053.0).</summary>
    public int AirFrom = -1;
    public double Lent;
    /// <summary>Burner: the heat its flue gas reached the open air at in the last step, kelvin.</summary>
    public double StackKelvin;
    /// <summary>It works only while this vessel is below, or above, a temperature; it eases over <see cref="WatchBand"/>. -1 watches nothing.</summary>
    public int Watch = -1;
    public double WatchBelow = double.PositiveInfinity, WatchAbove;
    /// <summary>
    /// Burner: the heat main it fires for, its place in the plant's list, or -1 (Framework 0.1027.0, HM117). While nobody asks that main for heat
    /// (<see cref="Wanted"/>), it lets what it watches fall to <see cref="RestBelow"/> before it burns more, so its fire is only kept in.
    /// </summary>
    public int Follows = -1;
    public double RestBelow = double.PositiveInfinity;
    /// <summary>Burner: another burner that sets it alight while lit itself, its place in the plant's list, or -1 (Framework 0.1046.0).</summary>
    public int KindledBy = -1;
    /// <summary>Burner: it lights by itself whenever there is fuel for it.</summary>
    public bool Pilot;
    /// <summary>Burner: the least share of its rating it burns while lit, whatever it watches; 0 for a fire that may be banked right down.</summary>
    public double Least;
    /// <summary>Main: the store it draws on for what goes with the heat, steam's own water, and how many kilograms with each kilowatt-hour; -1 for none.</summary>
    public int Feed = -1;
    public double FeedKilograms;
    /// <summary>Main: whether anybody asked for its heat at the last look. Main: kilowatts it gave at the last look, or below nothing, took.</summary>
    public bool Wanted;
    public double MainKilowatts;
    /// <summary>Wall: what it lets go to the air goes straight outdoors, as steam blown off does, and warms no room.</summary>
    public bool Outdoors;
    /// <summary>The kelvin over which a watching device eases off.</summary>
    public const double WatchBand = 10;
    /// <summary>Movers with the same number keep their proportions: when one runs short, all slow alike, so a three to one feed stays one. 0: alone.</summary>
    public int Together;
    /// <summary>Mover: the one above it that it keeps step with, or -1 (Framework 0.1053.0).</summary>
    public int PacedBy = -1;
    /// <summary>Mover: how much of its power ends as squeezing (0 for one that takes no power worth counting), for the work of compressing gas. Chiller: its
    /// share of the best a refrigerator could do (Carnot's). Turbine: the share of the heat it takes that becomes electricity.</summary>
    public double Efficiency;
    /// <summary>Cell, burner and neutron source: the reaction it drives, its place in the plant's list.</summary>
    public int Reaction = -1;
    /// <summary>Cell: kilowatt-hours for each mole of reaction; what the reaction does not hold ends as heat in <see cref="From"/>. Mover: kilowatt-hours
    /// for each mole on top of squeezing it, as parting air takes. Neutron source: kilowatt-hours for each mole of neutrons.</summary>
    public double KilowattHoursPerMole;
    /// <summary>Neutron source: joules its own nuclear changes give for each mole of neutrons, shed outside.</summary>
    public double OwnHeat;
    /// <summary>Cell and neutron source: where each thing it makes goes, by substance; <see cref="From"/> when not named.</summary>
    public (int substance, int vessel)[] Outlets = Array.Empty<(int, int)>();

    /// <summary>Over the last <see cref="ProcessPlant.Advance"/>: kilowatts of electricity, moles an hour moved (or of reaction), kilowatts of heat
    /// carried from <see cref="From"/> to <see cref="To"/> or put in. A turbine's electricity is made, not taken, so it stands by itself.</summary>
    public double Kilowatts, Flow, HeatKilowatts, MadeKilowatts;

    /// <summary>The share its group may do in this step (<see cref="Together"/>).</summary>
    internal double Share = 1;
    /// <summary>Mover: the share of its rating it moved in this step, for one that keeps step with it.</summary>
    internal double Moved;

    public ProcessDevice(string key, ProcessDeviceKind kind) => (Key, Kind) = (key, kind);
}

/// <summary>
/// A chemical plant as chemists and engineers draw one: vessels, the devices that join them, and the reactions that happen wherever their
/// substances meet. It advances in short steps; matter and energy are only ever moved, never made, and what crosses to the open air is counted, so
/// the books always balance. Game-free: any game's plant runs on it with its own lists.
/// </summary>
public sealed class ProcessPlant
{
    /// <summary>The longest step, hours: a minute and a half, as the vehicles' systems use.</summary>
    public const double StepHours = 0.025;
    /// <summary>How much warmer than the air a chiller's outside coil runs, kelvin.</summary>
    const double CoilAbove = 10;
    /// <summary>The share of its top pressure over which a compressor eases off, so two that feed one vessel ease together.</summary>
    const double PressureBand = 0.03;
    /// <summary>The share of a vessel's gas one mover may take in one step, so two on one vessel share it.</summary>
    const double MostTakenInStep = 0.5;
    public const double KilojoulesPerKilowattHour = 3600;

    public readonly IReadOnlyList<Substance> Substances;
    public readonly IReadOnlyList<Reaction> Reactions;
    public readonly IReadOnlyList<ProcessVessel> Vessels;
    public readonly IReadOnlyList<ProcessDevice> Devices;
    public double AirKelvin = Substance.Standard;
    /// <summary>How fast catalysts age, against their own rate; 0 for never.</summary>
    public double CatalystAging = 1;
    public double AirBar = 1.01325;
    /// <summary>The open air's make-up, by substance, as shares.</summary>
    public readonly double[] Air;
    /// <summary>Moles sent to the open air since it was made, less those taken from it.</summary>
    public readonly double[] Sent;
    /// <summary>Joules: electricity in less what turbines made, heat lost to the outside by walls, and the heat carried off with what was sent out less what came in.</summary>
    public double ElectricJoules, LostJoules, CarriedJoules;
    /// <summary>Joules of electricity its turbines made since it was made.</summary>
    public double MadeJoules;
    /// <summary>Joules given to heat mains since it was made, less those taken from them (Framework 0.1027.0).</summary>
    public double MainJoules;
    /// <summary>Joules nuclear changes gave since it was made, and how many of them left as gamma rays: the one energy that comes from the substances' mass.</summary>
    public double NuclearJoules, RadiatedJoules;
    /// <summary>For each reaction, the moles of its nuclear change since it was made: what to take back to find every atom that was ever put in.</summary>
    public readonly double[] Changed;
    /// <summary>For each vessel and reaction, moles of reaction an hour over the last <see cref="Advance"/>.</summary>
    public readonly double[,] Speeds;

    public ProcessPlant(IReadOnlyList<Substance> substances, IReadOnlyList<Reaction> reactions, IReadOnlyList<ProcessVessel> vessels, IReadOnlyList<ProcessDevice> devices,
        params (int substance, double share)[] air)
    {
        Substances = substances;
        Reactions = reactions;
        Vessels = vessels;
        Devices = devices;
        Air = new double[substances.Count];
        Sent = new double[substances.Count];
        foreach ((int substance, double share) in air) Air[substance] = share;
        flue = new double[substances.Count];
        Speeds = new double[vessels.Count, reactions.Count];
        Changed = new double[reactions.Count];
    }

    public void Advance(double hours)
    {
        if (hours <= 0) return;
        Array.Clear(Speeds, 0, Speeds.Length);
        foreach (ProcessDevice device in Devices) device.Kilowatts = device.Flow = device.HeatKilowatts = device.MadeKilowatts = 0;
        foreach (ProcessVessel vessel in Vessels)
        {
            if (!vessel.Store || vessel.Kelvin == AirKelvin) continue;
            // A store keeps the weather's heat; what it gives up or takes as the day turns is counted with the rest.
            LostJoules += vessel.HeatContent();
            vessel.Kelvin = AirKelvin;
            LostJoules -= vessel.HeatContent();
        }
        int steps = Math.Max(1, (int)Math.Ceiling(hours / StepHours - 1e-9));
        double dt = hours / steps;
        for (int s = 0; s < steps; s++)
        {
            Balance(dt);
            foreach (ProcessDevice device in Devices)
            {
                device.Share = device.Together == 0 ? 1 : Math.Min(1, shares[device.Together]);
                if (device.Working > 0 && device.Rating > 0) Work(device, dt);
                else device.Lit = false;
            }
            for (int v = 0; v < Vessels.Count; v++)
            {
                ProcessVessel vessel = Vessels[v];
                if (vessel.Store) continue;
                for (int r = 0; r < Reactions.Count; r++) Speeds[v, r] += ReactionRule.Run(Reactions[r], vessel, dt);
                if (vessel.Catalyst != null) vessel.CatalystActivity *= vessel.Catalyst.Left(vessel.Kelvin, dt * CatalystAging);
            }
        }
        for (int v = 0; v < Vessels.Count; v++)
        {
            for (int r = 0; r < Reactions.Count; r++) Speeds[v, r] /= hours;
        }
        foreach (ProcessDevice device in Devices)
        {
            device.Kilowatts /= hours;
            device.Flow /= hours;
            device.HeatKilowatts /= hours;
            device.MadeKilowatts /= hours;
        }
    }

    /// <summary>The electricity it took over the last <see cref="Advance"/>, kilowatts.</summary>
    public double Kilowatts()
    {
        double sum = 0;
        foreach (ProcessDevice device in Devices) sum += device.Kilowatts;
        return sum;
    }

    readonly Dictionary<int, double> shares = new();

    /// <summary>
    /// For each group of movers that keep their proportions, the share of its rating the shortest can do, by what there is to take and by the pressure of what
    /// they fill: were each to ease off by itself, the first would take the last of the room and the mixture would drift.
    /// </summary>
    void Balance(double dt)
    {
        shares.Clear();
        foreach (ProcessDevice device in Devices)
        {
            if (device.Together == 0) continue;
            double share = device.Working * Watched(device);
            if (device.Kind == ProcessDeviceKind.Mover && device.Rating > 0)
            {
                if (At(device.From) is { } from)
                {
                    double there = 0;
                    for (int i = 0; i < Substances.Count; i++)
                    {
                        if (Takes(device, i)) there += from.Moles[i];
                    }
                    share = Math.Min(share, Offered(device, there) / (device.Rating * dt));
                }
                if (At(device.To) is { Store: false } to && !double.IsInfinity(device.MostBar))
                {
                    double all = 0;
                    foreach (ProcessDevice other in Devices)
                    {
                        if (other.Together == device.Together && other.To == device.To) all += other.Rating;
                    }
                    share = Math.Min(share, Room(device, to, all * share * dt) / (all * dt));
                }
            }
            shares[device.Together] = Math.Min(shares.GetValueOrDefault(device.Together, 1), share);
        }
    }

    /// <summary>The moles of so many wanted that go in before a vessel reaches the mover's top pressure, easing off as it nears.</summary>
    static double Room(ProcessDevice device, ProcessVessel to, double wanted)
    {
        double left = device.MostBar - to.Bar();
        return Math.Min(wanted * Math.Clamp(left / (device.MostBar * PressureBand), 0, 1), Math.Max(0, left / to.BarPerMole()));
    }

    /// <summary>The share of its room at which a store stops what it <see cref="ProcessDevice.StopsFull"/>: short of the brim, for what is still on its way.</summary>
    public const double FullEnough = 0.95;

    /// <summary>The share of its rating a device may do by what it watches.</summary>
    double Watched(ProcessDevice device)
    {
        if (device.StopsFull >= 0 && Vessels[device.StopsFull] is var full && full.AllMoles() >= full.Room * FullEnough) return 0;
        if (device.Watch < 0) return 1;
        double kelvin = Vessels[device.Watch].Kelvin, below = device.WatchBelow;
        if (device.Follows >= 0 && !Devices[device.Follows].Wanted) below = Math.Min(below, device.RestBelow);
        double share = Math.Clamp(Math.Min((below - kelvin) / ProcessDevice.WatchBand, (kelvin - device.WatchAbove) / ProcessDevice.WatchBand), 0, 1);
        return device.Kind == ProcessDeviceKind.Burner ? Math.Max(share, Math.Min(1, device.Least)) : share;
    }

    /// <summary>Takes this many joules out of a main's vessel for the main, or, below nothing, puts them in. Heat moved so is counted by itself, not as lost.</summary>
    public void ToMain(ProcessDevice device, double joules)
    {
        if (joules == 0 || At(device.From) is not { Store: false } from) return;
        from.Warm(-joules);
        MainJoules += joules;
    }

    ProcessVessel? At(int vessel) => vessel == ProcessDevice.Air ? null : Vessels[vessel];

    double BarAt(ProcessVessel? vessel) => vessel?.Bar() ?? AirBar;

    double KelvinAt(ProcessVessel? vessel) => vessel?.Kelvin ?? AirKelvin;

    void Work(ProcessDevice device, double dt)
    {
        switch (device.Kind)
        {
            case ProcessDeviceKind.Heater:
                Heat(device, dt);
                break;
            case ProcessDeviceKind.Wall:
                Carry(device, dt);
                break;
            case ProcessDeviceKind.Mover:
                Move(device, dt);
                break;
            case ProcessDeviceKind.Valve:
                Flow(device, dt);
                break;
            case ProcessDeviceKind.Cell:
                Drive(device, dt);
                break;
            case ProcessDeviceKind.Chiller:
                Chill(device, dt);
                break;
            case ProcessDeviceKind.Burner:
                Burn(device, dt);
                break;
            case ProcessDeviceKind.NeutronSource:
                Irradiate(device, dt);
                break;
            case ProcessDeviceKind.Main:
                // The ledger moves its heat, once for the whole works at each look (PlantRun.SettleHeat).
                break;
            case ProcessDeviceKind.Turbine:
                Spin(device, dt);
                break;
        }
    }

    /// <summary>Heat through a turbine: part becomes electricity, and the rest warms what it leaves it in, never past that vessel's stop or the heat of what gives it.</summary>
    void Spin(ProcessDevice device, double dt)
    {
        if (At(device.From) is not { Store: false } from || At(device.To) is not { Store: false } to) return;
        double open = Math.Clamp((device.SetKelvin - to.Kelvin) / ProcessDevice.WatchBand, 0, 1), left = 1 - device.Efficiency;
        double joules = device.Rating * device.Working * Watched(device) * open * dt * KilojoulesPerKilowattHour * 1000;
        joules = Math.Min(joules, (from.Kelvin - to.Kelvin) / (1 / from.HeatCapacity() + left / to.HeatCapacity()));
        joules = Math.Min(joules, to.HeatCapacity() * (device.SetKelvin - to.Kelvin) / left);
        if (joules <= 0) return;
        double made = joules * device.Efficiency;
        from.Warm(-joules);
        to.Warm(joules - made);
        ElectricJoules -= made;
        MadeJoules += made;
        device.HeatKilowatts += joules / 1000 / KilojoulesPerKilowattHour;
        device.MadeKilowatts += made / 1000 / KilojoulesPerKilowattHour;
    }

    void Heat(ProcessDevice device, double dt)
    {
        ProcessVessel? to = At(device.To);
        if (to == null) return;
        double wanted = to.HeatCapacity() * (device.SetKelvin - to.Kelvin);
        if (wanted <= 0) return;
        double joules = Math.Min(wanted, device.Rating * device.Working * Watched(device) * dt * KilojoulesPerKilowattHour * 1000);
        to.Warm(joules);
        ElectricJoules += joules;
        double kilowattHours = joules / 1000 / KilojoulesPerKilowattHour;
        device.Kilowatts += kilowattHours;
        device.HeatKilowatts += kilowattHours;
    }

    void Chill(ProcessDevice device, double dt)
    {
        if (At(device.From) is not { Store: false } from || device.Efficiency <= 0) return;
        double joules = Math.Min(from.HeatCapacity() * (from.Kelvin - device.SetKelvin), device.Rating * device.Working * Watched(device) * dt * KilojoulesPerKilowattHour * 1000);
        if (joules <= 0) return;
        double power = joules * Math.Max(0, AirKelvin + CoilAbove - from.Kelvin) / from.Kelvin / device.Efficiency;
        from.Warm(-joules);
        ElectricJoules += power;
        LostJoules += joules + power;
        device.Kilowatts += power / 1000 / KilojoulesPerKilowattHour;
        device.HeatKilowatts += joules / 1000 / KilojoulesPerKilowattHour;
    }

    /// <summary>Heat by the exact step of Newton's law, so a thin wall or a long step never carries the two past each other.</summary>
    void Carry(ProcessDevice device, double dt)
    {
        ProcessVessel? from = At(device.From), to = At(device.To);
        double difference = KelvinAt(from) - KelvinAt(to);
        if (difference == 0 || (device.SetKelvin > 0 && Math.Max(KelvinAt(from), KelvinAt(to)) <= device.SetKelvin)) return;
        double a = from is { Store: false } ? from.HeatCapacity() : double.PositiveInfinity, b = to is { Store: false } ? to.HeatCapacity() : double.PositiveInfinity;
        if (double.IsInfinity(a) && double.IsInfinity(b)) return;
        double both = 1 / ((double.IsInfinity(a) ? 0 : 1 / a) + (double.IsInfinity(b) ? 0 : 1 / b));
        double conductance = device.Rating * device.Working * 1000;
        double joules = both * difference * (1 - Math.Exp(-conductance * dt * KilojoulesPerKilowattHour / both));
        if (device.SetKelvin > 0)
        {
            // A thermostat stops at its setting rather than carrying past it within a step.
            ProcessVessel? hot = joules > 0 ? from : to;
            if (hot is { Store: false }) joules = Math.Sign(joules) * Math.Min(Math.Abs(joules), hot.HeatCapacity() * (hot.Kelvin - device.SetKelvin));
        }
        if (from is { Store: false }) from.Warm(-joules);
        else LostJoules -= joules;
        if (to is { Store: false }) to.Warm(joules);
        else if (device.Outdoors) CarriedJoules += joules;
        else LostJoules += joules;
        device.HeatKilowatts += joules / 1000 / KilojoulesPerKilowattHour;
    }

    /// <summary>What a vessel lets one mover have in one step, of what is there.</summary>
    static double Offered(ProcessDevice device, double there) => Math.Min(there * MostTakenInStep, Math.Max(0, there - device.LeastMoles));

    bool Takes(ProcessDevice device, int substance) => device.Only == null ? Substances[substance].Phase == MatterPhase.Gas : Array.IndexOf(device.Only, substance) >= 0;

    void Move(ProcessDevice device, double dt)
    {
        device.Moved = 0;
        ProcessVessel? from = At(device.From), to = At(device.To);
        double there = 0;
        for (int i = 0; i < Substances.Count; i++)
        {
            if (Takes(device, i)) there += from?.Moles[i] ?? Air[i];
        }
        if (there <= 0) return;
        double moles = device.Rating * (device.Together == 0 ? device.Working * Watched(device) : device.Share) * (device.PacedBy < 0 ? 1 : Devices[device.PacedBy].Moved) * dt;
        if (from != null)
        {
            if (device.InletBar > 0) moles *= Math.Min(1, from.Bar() / device.InletBar);
            moles = Math.Min(moles, Offered(device, there));
        }
        double lent = Math.Min(moles, device.Lent);
        (moles, device.Lent) = (moles - lent, 0);
        double work = device.KilowattHoursPerMole * KilojoulesPerKilowattHour * 1000;
        if (to != null)
        {
            if (!double.IsInfinity(device.MostMoles))
            {
                double held = 0;
                for (int i = 0; i < Substances.Count; i++)
                {
                    if (Takes(device, i)) held += to.Moles[i];
                }
                moles = Math.Min(moles, Math.Max(0, device.MostMoles - held));
            }
            if (!double.IsInfinity(device.MostFull)) moles *= Math.Clamp((device.MostFull - to.Filled()) / (device.MostFull * PressureBand), 0, 1);
            if (to.Store) moles = Math.Min(moles, Math.Max(0, to.Room - to.AllMoles()));
            else if (device.Together == 0 && !double.IsInfinity(device.MostBar)) moles = Room(device, to, moles);
            double up = to.Bar() / Math.Max(1e-3, BarAt(from));
            // Squeezing gas at one heat: the least work there is, over how much of the motor's power does it.
            if (device.Efficiency > 0 && up > 1) work += Reaction.GasConstant * KelvinAt(from) * Math.Log(up) / device.Efficiency;
        }
        if (moles <= 0) return;
        moles = Shift(device, from, to, moles / there);
        device.Moved = device.Rating > 0 && dt > 0 ? moles / (device.Rating * dt) : 0;
        device.Flow += moles;
        // The motor's work ends as heat in what it squeezed; a real machine sheds it through its own cooler, so it goes to the outside here.
        // It squeezed what a burner had of its air too.
        double joules = work * (moles + lent);
        ElectricJoules += joules;
        LostJoules += joules;
        device.Kilowatts += joules / 1000 / KilojoulesPerKilowattHour;
    }

    void Flow(ProcessDevice device, double dt)
    {
        ProcessVessel? from = At(device.From), to = At(device.To);
        double difference = BarAt(from) - Math.Max(BarAt(to), device.OpensAtBar);
        if (difference < 0)
        {
            if (device.OneWay || device.OpensAtBar > 0) return;
            (from, to, difference) = (to, from, -difference);
        }
        double there = 0;
        for (int i = 0; i < Substances.Count; i++)
        {
            if (Takes(device, i)) there += from?.Moles[i] ?? Air[i];
        }
        if (there <= 0 || difference <= 0) return;
        double perMole = (from is { Store: false } ? from.BarPerMole() : 0) + (to is { Store: false } ? to.BarPerMole() : 0);
        double level = perMole > 0 ? difference / perMole : double.PositiveInfinity;
        double moles = device.Rating * device.Working * difference * dt;
        if (!double.IsInfinity(level)) moles = level * (1 - Math.Exp(-moles / level));
        if (from != null) moles = Math.Min(moles, there);
        if (to is { Store: true }) moles = Math.Min(moles, Math.Max(0, to.Room - to.AllMoles()));
        if (moles <= 0) return;
        device.Flow += Shift(device, from, to, moles / there);
    }

    /// <summary>Moves a share of everything the device takes, with the heat it holds. Returns the moles that went.</summary>
    double Shift(ProcessDevice device, ProcessVessel? from, ProcessVessel? to, double share)
    {
        double kelvin = KelvinAt(from), heat = 0, gone = 0;
        double arriving = to is { Store: false } ? to.HeatContent() : 0;
        for (int i = 0; i < Substances.Count; i++)
        {
            if (!Takes(device, i)) continue;
            double moles = (from?.Moles[i] ?? Air[i]) * share;
            if (device.HoldsBack != null && Array.IndexOf(device.HoldsBack, i) >= 0) moles *= 1 - device.HeldBack;
            if (moles <= 0) continue;
            gone += moles;
            double joules = moles * Substances[i].Enthalpy(kelvin);
            if (from != null) moles = from.Take(i, moles);
            else
            {
                Sent[i] -= moles;
                CarriedJoules -= joules;
            }
            if (to != null) to.Moles[i] += moles;
            else
            {
                Sent[i] += moles;
                CarriedJoules += joules;
            }
            heat += joules;
            // A store keeps the outside's heat: what the goods brought above it is lost there, and what they lack comes from there.
            if (to is { Store: true }) LostJoules += moles * (Substances[i].Enthalpy(kelvin) - Substances[i].Enthalpy(to.Kelvin));
        }
        if (to is { Store: false }) to.SettleTo(arriving + heat);
        return gone;
    }

    void Drive(ProcessDevice device, double dt)
    {
        device.Moved = 0;
        ProcessVessel? from = At(device.From);
        if (from == null || device.Reaction < 0 || device.KilowattHoursPerMole <= 0) return;
        Reaction reaction = Reactions[device.Reaction];
        double extent = Supplied(device, from, reaction, device.Rating * device.Working * Watched(device) * dt / device.KilowattHoursPerMole);
        if (extent <= 0) return;
        // What keeps step with it (Framework 0.1055.0): the water that goes through a cell's membranes with the sodium.
        device.Moved = device.Rating > 0 && dt > 0 ? extent * device.KilowattHoursPerMole / (device.Rating * dt) : 0;
        double kilowattHours = extent * device.KilowattHoursPerMole, joules = kilowattHours * KilojoulesPerKilowattHour * 1000;
        ElectricJoules += joules;
        Convert(device, from, reaction, extent, joules);
        device.Kilowatts += kilowattHours;
        device.Flow += extent;
    }

    /// <summary>
    /// A source's neutrons into a vessel: each turns one atom of what the step uses, until the step's share is turned, the vessel has none left or it is too
    /// hot to take more. The heat is the mass's; the part that leaves as gamma rays is counted, and what the source draws and gives by itself ends outside.
    /// </summary>
    void Irradiate(ProcessDevice device, double dt)
    {
        if (At(device.From) is not { Store: false } from || device.Reaction < 0 || Reactions[device.Reaction] is not { Nuclear: { } step } reaction) return;
        double neutrons = step.Change.NeutronsIn, extent = device.Rating * device.Working * Watched(device) * dt / neutrons;
        extent = Supplied(device, from, reaction, Math.Min(extent, step.Left(from)));
        // Past the top of the scale heat would vanish, so no step takes the vessel more than half of what is left of the way there.
        if (step.HeatKept > 0) extent = Math.Min(extent, from.HeatCapacity() * (ProcessVessel.HottestKelvin - from.Kelvin) / 2 / step.HeatKept);
        if (extent <= 0) return;
        double kilowattHours = extent * neutrons * device.KilowattHoursPerMole, drawn = kilowattHours * KilojoulesPerKilowattHour * 1000, own = extent * neutrons * device.OwnHeat;
        ElectricJoules += drawn;
        NuclearJoules += extent * step.Change.Heat + own;
        RadiatedJoules += extent * step.Change.Heat * step.Escapes;
        LostJoules += drawn + own;
        Changed[device.Reaction] += extent;
        Convert(device, from, reaction, extent, extent * step.HeatKept);
        device.Kilowatts += kilowattHours;
        device.HeatKilowatts += extent * step.HeatKept / 1000 / KilojoulesPerKilowattHour;
        device.Flow += extent;
    }

    /// <summary>The moles of a driven reaction there is enough to use for, and room for what it makes, of so many wanted.</summary>
    double Supplied(ProcessDevice device, ProcessVessel from, Reaction reaction, double extent)
    {
        foreach (ReactionTerm term in reaction.Terms)
        {
            if (term.Count < 0) extent = Math.Min(extent, from.Moles[term.Substance] / -term.Count);
            else if (At(OutletOf(device, term.Substance)) is { Store: true } full) extent = Math.Min(extent, Math.Max(0, full.Room - full.AllMoles()) / term.Count);
        }
        return extent;
    }

    /// <summary>Uses and makes what a driven reaction does, with so many joules more in the vessel it happens in.</summary>
    void Convert(ProcessDevice device, ProcessVessel from, Reaction reaction, double extent, double joules)
    {
        double heat = from.HeatContent() + joules;
        foreach (ReactionTerm term in reaction.Terms)
        {
            double moles = term.Count * extent;
            if (moles < 0)
            {
                from.Take(term.Substance, -moles);
                continue;
            }
            int outlet = OutletOf(device, term.Substance);
            if (outlet == device.From)
            {
                from.Moles[term.Substance] += moles;
                continue;
            }
            // What leaves takes its own heat with it, at the vessel's temperature; the rest stays as warmth.
            double carried = moles * Substances[term.Substance].Enthalpy(from.Kelvin);
            heat -= carried;
            ProcessVessel? to = At(outlet);
            if (to == null)
            {
                Sent[term.Substance] += moles;
                CarriedJoules += carried;
            }
            else
            {
                if (to.Store) LostJoules += carried - moles * Substances[term.Substance].Enthalpy(to.Kelvin);
                to.Add(term.Substance, moles, from.Kelvin);
            }
        }
        from.SettleTo(heat);
    }

    /// <summary>
    /// A flame, as a steady flow rather than a vessel filling and emptying: the fuel and the air's heat come in at their own temperatures, what is made and what the
    /// air left over go up the flue at the heated vessel's, and the difference stays in it. So it can never heat past its own flame's temperature.
    /// </summary>
    void Burn(ProcessDevice device, double dt)
    {
        ProcessVessel? fuel = At(device.From), to = At(device.To);
        if (!device.Lit && (device.Pilot || (device.KindledBy >= 0 && Devices[device.KindledBy].Lit))) device.Lit = true;
        if (fuel == null || to == null || device.Reaction < 0 || !device.Lit) return;
        Reaction reaction = Reactions[device.Reaction];
        double perMole = -reaction.Heat(Substance.Standard);
        if (perMole <= 0) return;
        double extent = device.Rating * device.Working * Watched(device) * dt * KilojoulesPerKilowattHour * 1000 / perMole, air = 0;
        foreach (ReactionTerm term in reaction.Terms)
        {
            // What the fuel's store does not hold is drawn from the air: its oxygen.
            if (term.Count >= 0) continue;
            if (Air[term.Substance] > 0) air = Math.Max(air, -term.Count / Air[term.Substance]);
            else extent = Math.Min(extent, fuel.Moles[term.Substance] / -term.Count);
        }
        foreach (ReactionTerm term in reaction.Terms)
        {
            if (term.Count < 0 && Air[term.Substance] <= 0 && fuel.Moles[term.Substance] <= -term.Count * extent) device.Lit = false;
        }
        if (extent <= 0) return;
        air *= extent * Math.Max(1, device.ExcessAir);
        if (device.AirFrom >= 0) Devices[device.AirFrom].Lent += air;
        // The air comes in warmer for having passed something hot, which cools by as much; its books are kept as heat moved from one vessel to the other.
        double joules = 0, flueKelvin = to.Kelvin + (AirKelvin - to.Kelvin) * Math.Clamp(device.FlueRecovery, 0, 1), brought = 0;
        ProcessVessel? warmer = device.AirThrough < 0 ? null : Vessels[device.AirThrough];
        double airKelvin = warmer == null ? AirKelvin : AirKelvin + (warmer.Kelvin - AirKelvin) * device.AirShare;
        double[] smoke = flue;
        for (int i = 0; i < Substances.Count; i++)
        {
            double drawn = air * Air[i], made = 0, taken = 0;
            foreach (ReactionTerm term in reaction.Terms)
            {
                if (term.Substance != i) continue;
                if (term.Count > 0 || Air[i] > 0) made += term.Count * extent;
                else taken -= term.Count * extent;
            }
            if (taken > 0) joules += fuel.Take(i, taken) * Substances[i].Enthalpy(fuel.Kelvin);
            double gone = smoke[i] = drawn + made;
            if (drawn == 0 && gone == 0) continue;
            double carried = gone * Substances[i].Enthalpy(flueKelvin) - drawn * Substances[i].Enthalpy(AirKelvin);
            if (warmer != null) brought += drawn * (Substances[i].Enthalpy(airKelvin) - Substances[i].Enthalpy(AirKelvin));
            Sent[i] += gone - drawn;
            CarriedJoules += carried;
            joules -= carried;
        }
        warmer?.Warm(-brought);
        joules += brought;
        to.Warm(joules);
        foreach (int through in device.FlueThrough) flueKelvin = Pass(smoke, flueKelvin, Vessels[through], device.FlueShare);
        device.StackKelvin = flueKelvin;
        device.Flow += extent;
        device.HeatKilowatts += joules / 1000 / KilojoulesPerKilowattHour;
    }

    /// <summary>What goes up the flue in one step, moles by substance: worked out anew each time.</summary>
    readonly double[] flue;

    /// <summary>Flue gas past a vessel: it gives up a share of what it is hotter by, or takes as much from one hotter than it is. Returns the heat it leaves at.</summary>
    double Pass(double[] gas, double kelvin, ProcessVessel by, double share)
    {
        double leaves = kelvin + (by.Kelvin - kelvin) * share, given = 0;
        for (int i = 0; i < gas.Length; i++)
        {
            if (gas[i] > 0) given += gas[i] * (Substances[i].Enthalpy(kelvin) - Substances[i].Enthalpy(leaves));
        }
        by.Warm(given);
        CarriedJoules -= given;
        return leaves;
    }

    static int OutletOf(ProcessDevice device, int substance)
    {
        foreach ((int made, int vessel) in device.Outlets)
        {
            if (made == substance) return vessel;
        }
        return device.From;
    }

    /// <summary>The moles of each element in it and sent from it, with every nuclear change taken back: the same for ever, whatever it does.</summary>
    public SortedDictionary<string, double> Atoms()
    {
        var sum = new SortedDictionary<string, double>(StringComparer.Ordinal);
        for (int i = 0; i < Substances.Count; i++)
        {
            double moles = Sent[i];
            foreach (ProcessVessel vessel in Vessels) moles += vessel.Moles[i];
            foreach (KeyValuePair<string, int> atom in Substances[i].Atoms) sum[atom.Key] = sum.GetValueOrDefault(atom.Key) + moles * atom.Value;
        }
        for (int r = 0; r < Reactions.Count; r++)
        {
            if (Reactions[r].Nuclear is not { } step) continue;
            foreach (KeyValuePair<string, int> atom in step.Atoms) sum[atom.Key] = sum.GetValueOrDefault(atom.Key) - Changed[r] * atom.Value;
        }
        return sum;
    }

    /// <summary>The joules in it, sent from it, given to mains and lost by it, less the electricity it was given and what its nuclear changes gave: the same for ever, while
    /// the air's heat holds.</summary>
    public double Energy()
    {
        double joules = LostJoules + CarriedJoules + RadiatedJoules + MainJoules - ElectricJoules - NuclearJoules;
        foreach (ProcessVessel vessel in Vessels) joules += vessel.HeatContent();
        return joules;
    }
}
