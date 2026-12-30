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
    /// <summary>The puddle a length leaves when it is broken while what it holds runs (Framework 0.774.0, TF9, card tf9-line-holds): a patch of spilt asphalt.</summary>
    public ThingDef? spill;
    /// <summary>What a length gives back when it goes set solid, or is taken up by a builder (TF9): asphalt blocks, as many as its kilograms make whole.</summary>
    public ThingDef? blocks;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (HeatedLineRule.Problem(line) is { } problem) yield return "PhobosHeatedPipeExtension " + problem;
        if (line.kilogramsPerCell > 0 && (spill == null || blocks == null)) yield return "PhobosHeatedPipeExtension holds asphalt in each length but names no spill or blocks to give it back as";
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
    /// <summary>
    /// What it holds of what its line carries, kilograms (Framework 0.774.0, TF9; the owner's card tf9-line-holds, "It holds asphalt, and spills"). A length laid
    /// new, or saved before this, holds nothing, and its line fills it before anything reaches the far end.
    /// </summary>
    double heldKilograms;

    /// <summary>What it holds, kilograms.</summary>
    public double HeldKilograms => heldKilograms;

    /// <summary>The kilograms more it can hold.</summary>
    public double Room => HeatedLineRule.Room(Line, heldKilograms);

    /// <summary>Puts this many kilograms into it, no more than its room. Returns what went in.</summary>
    internal double Fill(double kilograms)
    {
        double into = Math.Min(Math.Max(0, kilograms), Room);
        heldKilograms += into;
        return into;
    }

    /// <summary>What a heat main gave its line of what it asked, 0 to 1, the heat it can hold it at, and when (Framework 0.1027.0, HM111). Derived, never saved.</summary>
    [Unsaved]
    internal (double share, double setKelvin, int tick) Steam = NoSteam;
    internal static readonly (double, double, int) NoSteam = (0, double.PositiveInfinity, -1);

    protected override PipeKind ClassKind => PipeKind.Heated;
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
    internal double Look(double heatWatts, double airKelvin, double seconds, double setKelvin = double.PositiveInfinity)
    {
        bool was = Warm;
        double before = Kelvin;
        kelvin = HeatedLineRule.Step(Line, before, airKelvin, heatWatts, seconds, out double took, setKelvin);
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

    /// <summary>
    /// What it held comes out where it lay (TF9, card tf9-line-holds): broken while the asphalt runs, a puddle; set solid, or taken up by a builder, as blocks. A
    /// simplification: a real open end would drain the line and the tank behind it, but the game cannot tell a break from a line being rebuilt.
    /// </summary>
    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        if (Spawned && heldKilograms > HeatedLineRule.FullWithin && def.GetModExtension<PhobosHeatedPipeExtension>() is { } figures) GiveBack(figures, mode, Map, Position);
        base.Destroy(mode);
    }

    void GiveBack(PhobosHeatedPipeExtension figures, DestroyMode mode, Map map, IntVec3 cell)
    {
        float blockMass = figures.blocks?.GetStatValueAbstract(StatDefOf.Mass) ?? 0f;
        int blocks = HeatedLineRule.GivesBack(heldKilograms, blockMass, mode == DestroyMode.KillFinalize, Warm, out bool spills);
        string how = spills ? "spill" : "blocks";
        if (spills && figures.spill != null) FilthMaker.TryMakeFilth(cell, map, figures.spill);
        else if (blocks > 0 && figures.blocks != null)
        {
            Thing made = ThingMaker.MakeThing(figures.blocks);
            made.stackCount = blocks;
            GenPlace.TryPlaceThing(made, cell, map, ThingPlaceMode.Near);
        }
        // Seen in play (row 2702, Framework 0.774.0): a length that held asphalt went, and gave it back as a puddle or as blocks.
        if (Seen.Wants("framework.heated-giveback", this, how))
            Seen.Note("framework.heated-giveback", this, def.defName, how, new[] { new KeyValuePair<string, double>("kilograms", heldKilograms), new KeyValuePair<string, double>("blocks", blocks) });
        heldKilograms = 0;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref kelvin, "PhobosHeatedPipe_kelvin", double.NaN);
        Scribe_Values.Look(ref heldKilograms, "PhobosHeatedPipe_held", 0d);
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
    /// <summary>A heat main's word is good for this long, ticks: two of its looks.</summary>
    const int SteamGoodFor = 500;
    readonly List<CompPhobosPlant> feeders = new();
    readonly List<CompPhobosPlant> joined = new();
    readonly List<double> offered = new();

    public MapComponent_PhobosHeatedPipes(Map map) : base(map) { }

    // ---- What a heat main does for it (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM111) ----

    /// <summary>Whether the map has a heated line at all.</summary>
    public bool AnyLine
    {
        get
        {
            BuildIfChanged();
            return Runs.Count > 0;
        }
    }

    /// <summary>Whether a grade of heat is hot enough to keep a line running.</summary>
    public bool SteamServes(PipeRun line, double gradeKelvin) =>
        FirstOf(line) is { } first && HeatMainRule.Holds(gradeKelvin, double.PositiveInfinity) >= PlantSpec.Kelvin(first.Line.flowsCelsius);

    /// <summary>The kilowatts a line asks of a main: what its lengths need to stand at what the main can hold them at, less their spare heat.</summary>
    public double AsksSteam(PipeRun line, double gradeKelvin)
    {
        spared.TryGetValue(line, out (double perCell, double taken) spare);
        double watts = 0, set = HeatMainRule.Holds(gradeKelvin, double.PositiveInfinity);
        foreach (PipeCell cell in line.Cells)
        {
            if (PipeOn(cell, line.Gas) is Building_PhobosHeatedPipe pipe)
                watts += HeatedLineRule.AsksMain(pipe.Line, pipe.Kelvin, PlantSpec.Kelvin(GridsUtility.GetTemperature(pipe.Position, map)), pipe.CableWatts, spare.perCell, set);
        }
        return watts / 1000;
    }

    /// <summary>What share of what a line asked a main gave it, and the heat it can hold it at. A main with heat to come holds it there too, its cable making up the rest meanwhile.</summary>
    public void TakesSteam(PipeRun line, bool there, double share, double setKelvin)
    {
        (double, double, int) steam = there ? (Math.Min(1, share), setKelvin, Find.TickManager.TicksGame) : Building_PhobosHeatedPipe.NoSteam;
        foreach (PipeCell cell in line.Cells)
        {
            if (PipeOn(cell, line.Gas) is Building_PhobosHeatedPipe pipe) pipe.Steam = steam;
        }
    }

    /// <summary>The share of its asking a main gives a line now, and what it can hold it at; none, and no limit, for one on no main that has heat.</summary>
    (double share, double setKelvin) SteamOf(PipeRun run)
    {
        // Kept by each length, as a line found anew after a change is another run: a length just laid has not heard yet, and any other will do.
        foreach (PipeCell cell in run.Cells)
        {
            if (PipeOn(cell, run.Gas) is Building_PhobosHeatedPipe { Steam: var steam } && steam.tick >= 0 && Find.TickManager.TicksGame - steam.tick <= SteamGoodFor)
                return (steam.share, steam.setKelvin);
        }
        return (0, double.PositiveInfinity);
    }

    public override PipeKind Kind => PipeKind.Heated;
    protected override PhobosPipedDef? Good(string name) => name == "" ? null : DefDatabase<PhobosLiquidDef>.GetNamedSilentFail(name) is { heated: true } good ? good : null;
    protected override PhobosPipedDef? HeldIn(ProcessVessel store) => PhobosLiquidDef.Of(store) is { heated: true } good ? good : null;
    protected override bool PortsGiveOnlyTheirOwn => true;
    protected override bool HoldersFillTakers => true;
    protected override bool TellsArrivals => true;

    /// <summary>Whether every cell of a line is warm enough to run. A line of no cells, two ports joined straight, always runs.</summary>
    public bool Flows(PipeRun run)
    {
        foreach (PipeCell cell in run.Cells)
        {
            if (PipeOn(cell, run.Gas) is Building_PhobosHeatedPipe { Warm: false }) return false;
        }
        return true;
    }

    /// <summary>A line moves its asphalt only while it runs and every length of it is full (TF9): what comes in first fills the line.</summary>
    protected override bool Moves(PipeRun run) => Flows(run) && Full(run);

    /// <summary>Whether every length of a line holds all it can (TF9, card tf9-line-holds). A line of no lengths is always full.</summary>
    public bool Full(PipeRun run)
    {
        foreach (PipeCell cell in run.Cells)
        {
            if (PipeOn(cell, run.Gas) is Building_PhobosHeatedPipe { Room: > HeatedLineRule.FullWithin }) return false;
        }
        return true;
    }

    readonly List<Building_PhobosHeatedPipe> lengths = new();
    readonly List<double> rooms = new();
    readonly List<double> takes = new();
    readonly List<int> goodScratch = new();
    readonly HashSet<(CompPhobosPlant, string)> drawnFrom = new();

    /// <summary>
    /// Fills a running line's empty lengths from the stores on it (Framework 0.774.0; TF9, card tf9-line-holds): first those that give, then the holders, each
    /// above its floor, as a pipe never takes a tank below its Keep at least. Nothing goes into the pipe from a store too cold to run. What goes in stays there,
    /// set solid with the line, until the length goes and gives it back.
    /// </summary>
    void Fill(PipeRun run)
    {
        if (!Flows(run) || Good(run.Gas) is not { } good) return;
        lengths.Clear();
        rooms.Clear();
        double wanted = 0;
        foreach (PipeCell cell in run.Cells)
        {
            if (PipeOn(cell, run.Gas) is not Building_PhobosHeatedPipe pipe || pipe.Room <= HeatedLineRule.FullWithin) continue;
            lengths.Add(pipe);
            rooms.Add(pipe.Room);
            wanted += pipe.Room;
        }
        if (wanted <= HeatedLineRule.FullWithin) return;
        double got = 0;
        drawnFrom.Clear();
        foreach (PortRole role in FillOrder)
        {
            foreach (int i in run.Ports)
            {
                if (got >= wanted - HeatedLineRule.FullWithin) break;
                (CompPhobosPlant machine, PlantPort port) = PortAt(i);
                if (port.role != role || !drawnFrom.Add((machine, port.vessel)) || machine.Run is not { } plant || machine.NotFlowing(port.vessel) != null) continue;
                int vessel = plant.Spec.Vessel(port.vessel);
                goodScratch.Clear();
                foreach (string substance in good.substances)
                {
                    if (plant.SubstanceOf(substance) is var index and >= 0) goodScratch.Add(index);
                }
                if (vessel < 0 || goodScratch.Count == 0) continue;
                double held = plant.Stock(vessel, goodScratch).held, all = plant.VesselOf(port.vessel).AllMoles();
                // A holder's floor is in moles of its room: the same share of what it holds by weight, as it holds one good.
                double floor = role == PortRole.Holds && all > 0 ? machine.PipeFloor(port.vessel) / all * held : 0;
                double give = Math.Min(HeatedLineRule.Givable(held, floor), wanted - got);
                if (give > HeatedLineRule.FullWithin) got += plant.Shovel(vessel, goodScratch, give, new Passage(StreamRoute.Pipe, run.Gas));
            }
        }
        if (got <= 0) return;
        takes.Clear();
        for (int k = 0; k < rooms.Count; k++) takes.Add(0);
        HeatedLineRule.Spread(rooms, got, takes);
        for (int k = 0; k < lengths.Count; k++) lengths[k].Fill(takes[k]);
        // Seen in play (row 2702, Framework 0.774.0): a line took asphalt into its lengths before any reached its far end.
        if (Seen.Wants("framework.heated-fill", lengths[0], Full(run) ? "full" : "filling"))
            Seen.Note("framework.heated-fill", lengths[0], lengths[0].def.defName, Full(run) ? "full" : "filling", new[] { new KeyValuePair<string, double>("kilograms", got) });
    }

    /// <summary>Who fills a line first: what a machine makes, then what a tank holds.</summary>
    static readonly PortRole[] FillOrder = { PortRole.Gives, PortRole.Holds };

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
        int cells = run.Cells.Count(cell => PipeOn(cell, run.Gas) is Building_PhobosHeatedPipe);
        return cells == 0 ? 0 : all / cells;
    }

    /// <summary>A line's figures: its first heated cell's. A line of no cells has none.</summary>
    Building_PhobosHeatedPipe? FirstOf(PipeRun run)
    {
        foreach (PipeCell cell in run.Cells)
        {
            if (PipeOn(cell, run.Gas) is Building_PhobosHeatedPipe pipe) return pipe;
        }
        return null;
    }

    protected override void BeforeSharing()
    {
        int now = Find.TickManager.TicksGame;
        double seconds = ElapsedRule.Hours(now, lookedTick, MostHours) * SecondsPerHour;
        lookedTick = now;
        foreach (IPipeJoint joint in Machines)
        {
            if (joint.Plant is not { } machine) continue;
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
            (double share, double setKelvin) steam = SteamOf(run);
            foreach (PipeCell cell in run.Cells)
            {
                if (PipeOn(cell, run.Gas) is not Building_PhobosHeatedPipe pipe) continue;
                double air = PlantSpec.Kelvin(GridsUtility.GetTemperature(pipe.Position, map)), cable = pipe.CableWatts;
                // A main holds it at what its steam can; the cable then draws only what the main leaves short (HM111).
                double given = steam.share <= 0 ? 0 : steam.share * HeatedLineRule.AsksMain(pipe.Line, pipe.Kelvin, air, cable, spare, steam.setKelvin);
                lost += pipe.Look(HeatedLineRule.Heat(cable, powered, spare + given), air, seconds, steam.setKelvin);
                // Spare heat goes first, and the cable draws only what it leaves. With the power off its cables go on asking for the rest, so the grid sees a
                // line that wants warming, as a heated tank's heater does.
                double takes = double.IsInfinity(steam.setKelvin) ? HeatedLineRule.Takes(pipe.Line, pipe.Kelvin, air, cable)
                    : HeatedLineRule.AsksMain(pipe.Line, pipe.Kelvin, air, cable, 0, steam.setKelvin);
                taken += HeatedLineRule.FromSpare(takes, spare);
                watts += HeatedLineRule.FromGrid(takes, spare) * (1 - steam.share);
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
            Fill(run);
        }
    }

    /// <summary>A line with a machine on it that has just set solid, or run again, says so where the player looks.</summary>
    void Told(PipeRun run, bool ranBefore, bool runsNow)
    {
        if (ranBefore == runsNow || PipeOn(run.Cells[0], run.Gas) is not { } pipe || pipe.Faction != Faction.OfPlayer) return;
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
            if (PipeOn(cell, run.Gas) is not Building_PhobosHeatedPipe pipe) continue;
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
        double coldest = HeatedLineRule.Coldest(run.Cells.Select(cell => PipeOn(cell, run.Gas)).OfType<Building_PhobosHeatedPipe>().Select(each => each.Kelvin));
        if (double.IsInfinity(coldest)) return "";
        double air = PlantSpec.Kelvin(GridsUtility.GetTemperature(pipe.Position, map));
        bool powered = FeedersOf(run), runs = Flows(run);
        NamedArgument now = Celsius(coldest).Named("NOW"), flows = Celsius(PlantSpec.Kelvin(spec.flowsCelsius)).Named("RUNS");
        spared.TryGetValue(run, out (double perCell, double taken) spare);
        // The heat each cell has now: its cable's with power, else its share of the machines' spare heat (card tf8-line-power).
        (double share, double setKelvin) steam = SteamOf(run);
        double steamWatts = steam.share <= 0 ? 0 : steam.share * HeatedLineRule.AsksMain(spec, coldest, air, pipe.CableWatts, spare.perCell, steam.setKelvin);
        double heat = HeatedLineRule.Heat(pipe.CableWatts, powered, spare.perCell + steamWatts);
        var text = new StringBuilder();
        if (feeders.Count == 0 && spare.perCell <= 0 && double.IsInfinity(steam.setKelvin)) text.AppendLine("PhobosHeatedPipe_NoFeeder".Translate().Resolve());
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
        if (!double.IsInfinity(steam.setKelvin)) text.AppendLine().Append((steam.share > 0 || HeatedLineRule.AsksMain(spec, coldest, air, pipe.CableWatts, spare.perCell, steam.setKelvin) <= 0 ? "PhobosHeat_LineSteamed".Translate() : "PhobosHeat_LineWaits".Translate()).Resolve());
        if (spare.taken > 0) text.AppendLine().Append("PhobosHeatedPipe_Spare".Translate(((float)spare.taken).ToString("N0").Named("WATTS")).Resolve());
        if (feeders.Count > 0 && drawn.TryGetValue(run, out double watts) && watts > 0)
            text.AppendLine().Append("PhobosHeatedPipe_Draws".Translate(((float)watts).ToString("N0").Named("WATTS"), run.Cells.Count.Named("CELLS")).Resolve());
        // What the line holds (TF9, card tf9-line-holds): full, or how much more it takes before anything reaches its far end.
        double held = 0, room = 0;
        foreach (PipeCell cell in run.Cells)
        {
            if (PipeOn(cell, run.Gas) is not Building_PhobosHeatedPipe length) continue;
            held += length.HeldKilograms;
            room += length.Room;
        }
        if (spec.kilogramsPerCell > 0)
        {
            NamedArgument good = (Good(run.Gas)?.label ?? pipe.def.label).Named("GOOD"), heldNamed = ((float)held).ToString("0.#").Named("HELD");
            text.AppendLine().Append((room > HeatedLineRule.FullWithin
                ? "PhobosHeatedPipe_Filling".Translate(heldNamed, good, ((float)room).ToString("0.#").Named("LEFT"))
                : "PhobosHeatedPipe_Holds".Translate(heldNamed, good)).Resolve());
        }
        return text.ToString();
    }

    static string Celsius(double kelvin) => CompPhobosHeatedStore.Celsius(kelvin);

    static string Duration(double hours) => CompPhobosHeatedStore.Duration(hours);
}
