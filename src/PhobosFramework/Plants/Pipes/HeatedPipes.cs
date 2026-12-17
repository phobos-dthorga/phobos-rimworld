using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>A heated pipe's figures (Framework 0.758.0; docs/development/tank-farm.md, TF8): its cable, thermostat, lagging and the heat a cell holds.</summary>
public class PhobosHeatedPipeExtension : DefModExtension
{
    public HeatedLineSpec line = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (HeatedLineRule.Problem(line) is { } problem) yield return "PhobosHeatedPipeExtension " + problem;
    }
}

/// <summary>
/// One cell of heated pipe (Framework 0.758.0; docs/development/tank-farm.md, TF8; the owner's card asphalt-tank-piped of 17 Dec 2026): a lagged pipe with a
/// heating cable along it, for asphalt, which runs only while hot. It keeps its own heat, saved, so a length laid new is cold until it is warmed, and its cable
/// draws through the machines its line joins. Without power it cools, and below the heat asphalt runs at, the line it is on has set solid: nothing moves along
/// it until it is warm again. It never joins a gas pipe or a plain liquid pipe.
/// </summary>
public class Building_PhobosHeatedPipe : Building_PhobosGasPipe
{
    /// <summary>The bare lagging, with nothing in it.</summary>
    static readonly Color Unfed = new(0.66f, 0.64f, 0.60f);
    /// <summary>How much darker a line that has set solid is drawn than one that runs (authored): set asphalt is near black.</summary>
    const float SetShade = 0.55f;
    static readonly HeatedLineSpec Default = new();

    /// <summary>Its heat, kelvin; NaN until it is first set down, when it takes the air's.</summary>
    double kelvin = double.NaN;

    public override PipeKind Kind => PipeKind.Heated;
    protected override Color UnfedColour => Unfed;

    /// <summary>Its figures, from its Def.</summary>
    public HeatedLineSpec Line => def.GetModExtension<PhobosHeatedPipeExtension>()?.line ?? Default;

    /// <summary>Its heat now, kelvin.</summary>
    public double Kelvin => double.IsNaN(kelvin) ? PlantSpec.Kelvin(Spawned ? AmbientTemperature : 15f) : kelvin;

    /// <summary>Whether it is warm enough for what it carries to run.</summary>
    public bool Warm => Kelvin >= PlantSpec.Kelvin(Line.flowsCelsius);

    public override Color DrawColor
    {
        get
        {
            Color colour = base.DrawColor;
            return Warm || Carried == null ? colour : new Color(colour.r * SetShade, colour.g * SetShade, colour.b * SetShade, colour.a);
        }
    }

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        // Laid new, it stands at the air's heat: it must be warmed before the line runs.
        if (double.IsNaN(kelvin)) kelvin = PlantSpec.Kelvin(GridsUtility.GetTemperature(Position, map));
        base.SpawnSetup(map, respawningAfterLoad);
    }

    /// <summary>Its cable's rating now, watts, at the player's heater step (the setting Heaters in heated tanks and pipes; card tf8-heater-setting).</summary>
    public double CableWatts => HeatedLineRule.CableWatts(Line, FrameworkMod.Settings.storeHeaterTimes);

    /// <summary>
    /// Warms or cools it over these seconds, given at most <paramref name="heatWatts"/>: its cable's, or the spare heat it has without power. What it lost through its
    /// lagging warms the room over it, under the floor too (Framework 0.771.0, TF9; the owner's card tf9-room-heat, "Lines and the tank both"); outdoors the game
    /// takes it nowhere. Returns the joules it gave.
    /// </summary>
    internal double Look(double heatWatts, double airKelvin, double seconds)
    {
        bool was = Warm;
        double before = Kelvin;
        kelvin = HeatedLineRule.Step(Line, before, airKelvin, heatWatts, seconds, out double took);
        if (Warm != was) Notify_ColorChanged();
        double lost = HeatedLineRule.Lost(Line, before, kelvin, took, seconds);
        if (lost != 0) GenTemperature.PushHeat(Position, Map, (float)lost * CompProperties_PhobosPlant.RoomHeatPerWattSecond);
        return lost;
    }

    public override string GetInspectString()
    {
        var text = new StringBuilder(base.GetInspectString());
        if (Spawned && ((MapComponent_PhobosHeatedPipes)Network(Map)).LineText(this) is { Length: > 0 } line) text.AppendLine().Append(line);
        return text.ToString();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref kelvin, "PhobosHeatedPipe_kelvin", double.NaN);
    }
}

/// <summary>
/// A map's heated pipes (Framework 0.758.0; docs/development/tank-farm.md, TF8): asphalt from the crude column's drum to the heated asphalt tank, and between
/// tanks. At each look its cells warm or cool first (<see cref="HeatedLineRule"/>): each line takes a share of the spare heat its machines lose through their walls
/// first (Framework 0.764.0, card tf8-line-power), and its cables draw only the rest through the machines it joins that have power of their own, shared evenly; then a line that runs shares as the liquid pipe does, and one that has set solid moves nothing. What it brings into a heated
/// tank comes in at the line's heat. Lines are the runs the base finds, so nothing of a line is saved but each cell's heat.
/// </summary>
public sealed class MapComponent_PhobosHeatedPipes : MapComponent_PhobosPipes
{
    /// <summary>How long the pipes left unlooked at are worked out for at most, hours, as the plants are.</summary>
    const double MostHours = 1;
    const double SecondsPerHour = 3600;

    /// <summary>When the pipes were last looked at: not saved, so the first look after a load works out no time, as a plant's does not.</summary>
    int lookedTick = -1;
    /// <summary>What each line's cables asked of the grid at the last look, watts. Derived, never saved.</summary>
    readonly Dictionary<PipeRun, double> drawn = new();
    /// <summary>The spare heat each line was offered for each cell, and what it took in all, watts, at the last look. Derived, never saved.</summary>
    readonly Dictionary<PipeRun, (double perCell, double taken)> spared = new();
    readonly List<CompPhobosPlant> feeders = new();
    readonly List<CompPhobosPlant> joined = new();
    readonly List<double> offered = new();

    public MapComponent_PhobosHeatedPipes(Map map) : base(map) { }

    public override PipeKind Kind => PipeKind.Heated;
    protected override PhobosPipedDef? Good(string name) => name == "" ? null : DefDatabase<PhobosLiquidDef>.GetNamedSilentFail(name) is { heated: true } good ? good : null;
    protected override bool PortsGiveOnlyTheirOwn => true;
    protected override bool HoldersFillTakers => true;
    protected override bool TellsArrivals => true;

    /// <summary>Whether every cell of a line is warm enough to run. A line of no cells, two ports joined straight, always runs.</summary>
    public bool Flows(PipeRun run)
    {
        foreach (PipeCell cell in run.Cells)
        {
            if (PipeOn(cell) is Building_PhobosHeatedPipe { Warm: false }) return false;
        }
        return true;
    }

    protected override bool Moves(PipeRun run) => Flows(run);

    /// <summary>The machines on a line with power of their own, each once, into <see cref="feeders"/>; and whether any has its power now.</summary>
    bool FeedersOf(PipeRun run)
    {
        feeders.Clear();
        bool powered = false;
        foreach (int i in run.Ports)
        {
            CompPhobosPlant machine = PortAt(i).machine;
            if (!machine.FeedsLines || feeders.Contains(machine)) continue;
            feeders.Add(machine);
            powered |= machine.LinesPowered;
        }
        return powered;
    }

    /// <summary>
    /// The spare heat a line is offered for each of its cells, watts (card tf8-line-power): a share of what each machine it joins loses through its walls, less
    /// what other lines took of it first, into <see cref="joined"/> and <see cref="offered"/>, spread over its cells.
    /// </summary>
    double SpareOf(PipeRun run, HeatedLineSpec spec)
    {
        joined.Clear();
        offered.Clear();
        double all = 0;
        foreach (int i in run.Ports)
        {
            CompPhobosPlant machine = PortAt(i).machine;
            if (joined.Contains(machine)) continue;
            double spare = Math.Max(0, HeatedLineRule.Spare(spec, machine.LostWatts) - machine.LineSpareWatts);
            joined.Add(machine);
            offered.Add(spare);
            all += spare;
        }
        int cells = run.Cells.Count(cell => PipeOn(cell) is Building_PhobosHeatedPipe);
        return cells == 0 ? 0 : all / cells;
    }

    /// <summary>A line's figures: its first heated cell's. A line of no cells has none.</summary>
    Building_PhobosHeatedPipe? FirstOf(PipeRun run)
    {
        foreach (PipeCell cell in run.Cells)
        {
            if (PipeOn(cell) is Building_PhobosHeatedPipe pipe) return pipe;
        }
        return null;
    }

    protected override void BeforeSharing()
    {
        int now = Find.TickManager.TicksGame;
        double seconds = ElapsedRule.Hours(now, lookedTick, MostHours) * SecondsPerHour;
        lookedTick = now;
        foreach (CompPhobosPlant machine in Machines)
        {
            machine.LineKilowatts = 0;
            machine.LineSpareWatts = 0;
        }
        drawn.Clear();
        spared.Clear();
        foreach (PipeRun run in Runs)
        {
            bool powered = FeedersOf(run), ranBefore = Flows(run);
            if (FirstOf(run) is not { } first)
            {
                if (run.Ports.Count > 0 && run.Cells.Count > 0) Told(run, ranBefore, Flows(run));
                continue;
            }
            double spare = SpareOf(run, first.Line), watts = 0, taken = 0, lost = 0;
            foreach (PipeCell cell in run.Cells)
            {
                if (PipeOn(cell) is not Building_PhobosHeatedPipe pipe) continue;
                double air = PlantSpec.Kelvin(GridsUtility.GetTemperature(pipe.Position, map)), cable = pipe.CableWatts;
                lost += pipe.Look(HeatedLineRule.Heat(cable, powered, spare), air, seconds);
                // Spare heat goes first, and the cable draws only what it leaves. With the power off its cables go on asking for the rest, so the grid sees a
                // line that wants warming, as a heated tank's heater does.
                double takes = HeatedLineRule.Takes(pipe.Line, pipe.Kelvin, air, cable);
                taken += HeatedLineRule.FromSpare(takes, spare);
                watts += HeatedLineRule.FromGrid(takes, spare);
            }
            drawn[run] = watts;
            spared[run] = (spare, taken);
            // Seen in play (row 2701, Framework 0.771.0): a line's lost heat went to the rooms it runs through.
            if (lost > 0 && seconds > 0 && Seen.Wants("framework.heated-room", first, "line"))
                Seen.Note("framework.heated-room", first, first.def.defName, "line", new[] { new KeyValuePair<string, double>("watts", lost / seconds) });
            double share = HeatedLineRule.Share(watts, feeders.Count) / 1000;
            foreach (CompPhobosPlant feeder in feeders) feeder.LineKilowatts += share;
            // Each machine gives its part of what the line took, by what it offered.
            double all = offered.Sum();
            for (int i = 0; i < joined.Count; i++)
            {
                if (all > 0) joined[i].LineSpareWatts += taken * offered[i] / all;
            }
            if (taken > 0 && Seen.Wants("framework.heated-spare", first, watts > 0 ? "with-power" : "spare-only"))
                Seen.Note("framework.heated-spare", first, first.def.defName, watts > 0 ? "with-power" : "spare-only",
                    new[] { new KeyValuePair<string, double>("spareWatts", taken), new KeyValuePair<string, double>("gridWatts", watts) });
            if (run.Ports.Count > 0 && run.Cells.Count > 0) Told(run, ranBefore, Flows(run));
        }
    }

    /// <summary>A line with a machine on it that has just set solid, or run again, says so where the player looks.</summary>
    void Told(PipeRun run, bool ranBefore, bool runsNow)
    {
        if (ranBefore == runsNow || PipeOn(run.Cells[0]) is not { } pipe || pipe.Faction != Faction.OfPlayer) return;
        NamedArgument good = (Good(run.Gas)?.label ?? pipe.def.label).Named("GOOD");
        if (runsNow) Messages.Message("PhobosHeatedPipe_RunsMessage".Translate(good), new TargetInfo(pipe.Position, map), MessageTypeDefOf.PositiveEvent, historical: false);
        else Messages.Message("PhobosHeatedPipe_SetMessage".Translate(good), new TargetInfo(pipe.Position, map), MessageTypeDefOf.NegativeEvent);
        // Seen in play (row 2682, Framework 0.758.0): a line set solid without power, and one warmed until it ran again.
        string state = runsNow ? "runs" : "set";
        if (Seen.Wants("framework.heated-line", pipe, state)) Seen.Note("framework.heated-line", pipe, pipe.def.defName, state);
    }

    /// <summary>What a heated tank takes from a line comes in at the line's heat, its cells' mean, not the air's.</summary>
    protected override void Arrived(CompPhobosPlant machine, string vessel, double kilograms, PipeRun run)
    {
        if (machine.parent.GetComp<CompPhobosHeatedStore>() is not { } store) return;
        double sum = 0;
        int count = 0;
        foreach (PipeCell cell in run.Cells)
        {
            if (PipeOn(cell) is not Building_PhobosHeatedPipe pipe) continue;
            sum += pipe.Kelvin;
            count++;
        }
        if (count > 0) store.Piped(vessel, kilograms, sum / count);
    }

    protected override void NoteShared(PipeRun run)
    {
        if (Seen.Wants("framework.heated-shared", null, run.Gas)) Seen.Note("framework.heated-shared", null, run.Ports.Count + " ports, " + run.Cells.Count + " pipes", run.Gas);
    }

    /// <summary>The line's state, for a pipe's inspect text: its heat, whether it runs, how long until it sets or runs again, and what it draws.</summary>
    public string LineText(Building_PhobosHeatedPipe pipe)
    {
        if (RunOf(pipe) is not { } run) return "";
        HeatedLineSpec spec = pipe.Line;
        double coldest = HeatedLineRule.Coldest(run.Cells.Select(PipeOn).OfType<Building_PhobosHeatedPipe>().Select(each => each.Kelvin));
        if (double.IsInfinity(coldest)) return "";
        double air = PlantSpec.Kelvin(GridsUtility.GetTemperature(pipe.Position, map));
        bool powered = FeedersOf(run), runs = Flows(run);
        NamedArgument now = Celsius(coldest).Named("NOW"), flows = Celsius(PlantSpec.Kelvin(spec.flowsCelsius)).Named("RUNS");
        spared.TryGetValue(run, out (double perCell, double taken) spare);
        // The heat each cell has now: its cable's with power, else its share of the machines' spare heat (card tf8-line-power).
        double heat = HeatedLineRule.Heat(pipe.CableWatts, powered, spare.perCell);
        var text = new StringBuilder();
        if (feeders.Count == 0 && spare.perCell <= 0) text.AppendLine("PhobosHeatedPipe_NoFeeder".Translate().Resolve());
        if (runs)
        {
            double hours = HeatedLineRule.HoursToSet(spec, coldest, air, heat);
            if (!double.IsInfinity(hours)) text.Append("PhobosHeatedPipe_Cooling".Translate(now, flows, Duration(hours).Named("TIME")).Resolve());
            else text.Append((heat > 0 ? "PhobosHeatedPipe_Held".Translate(now) : "PhobosHeatedPipe_NoPowerWarm".Translate(now)).Resolve());
        }
        else if (heat > 0)
        {
            double hours = HeatedLineRule.HoursToRun(spec, coldest, air, heat);
            text.Append(double.IsInfinity(hours) ? "PhobosHeatedPipe_TooCold".Translate(now, flows).Resolve() : "PhobosHeatedPipe_Warming".Translate(now, flows, Duration(hours).Named("TIME")).Resolve());
        }
        else text.Append("PhobosHeatedPipe_SetNoPower".Translate(now, flows).Resolve());
        if (spare.taken > 0) text.AppendLine().Append("PhobosHeatedPipe_Spare".Translate(((float)spare.taken).ToString("N0").Named("WATTS")).Resolve());
        if (feeders.Count > 0 && drawn.TryGetValue(run, out double watts) && watts > 0)
            text.AppendLine().Append("PhobosHeatedPipe_Draws".Translate(((float)watts).ToString("N0").Named("WATTS"), run.Cells.Count.Named("CELLS")).Resolve());
        return text.ToString();
    }

    static string Celsius(double kelvin) => CompPhobosHeatedStore.Celsius(kelvin);

    static string Duration(double hours) => CompPhobosHeatedStore.Duration(hours);
}
