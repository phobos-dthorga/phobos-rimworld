using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A map's pipes of one kind (Framework 0.425.0 for gas, docs/development/chemistry.md, CH2; liquid since 0.743.0, docs/development/tank-farm.md, TF3). Which pieces
/// are joined is worked out again only when one is built or goes, or a machine with ports does; every 250 ticks each run shares what its ports' stores hold
/// (<see cref="PipeRunRule"/>). Nothing of the network is saved: pipes hold nothing, and a run's good is its ports'; only whether an older save's pipes under
/// machines were taken up (Framework 0.777.1) is. The gas pipes and the liquid pipes are two of these, and never
/// join, so a pipe of one may cross a pipe of the other.
/// </summary>
public abstract class MapComponent_PhobosPipes : MapComponent, ISteadyLook
{
    // The network is derived, worked out again after a load at the first look ([Unsaved] below); only oldPipesTakenUp is saved.
    [Unsaved] readonly Dictionary<PipeCell, Building_PhobosGasPipe> laid = new();
    [Unsaved] readonly List<CompPhobosPlant> machines = new();
    [Unsaved] readonly List<(CompPhobosPlant machine, PlantPort port)> ports = new();
    [Unsaved] readonly List<PipePort> places = new();
    [Unsaved] readonly List<(ProcessVessel store, PortRole role)> sharing = new();
    [Unsaved] readonly List<IReadOnlyCollection<string>?> sharingOnly = new();
    [Unsaved] readonly List<double> sharingFloors = new();
    /// <summary>Who each sharing store is, and what it held before the share, kilograms, where arrivals are told (<see cref="TellsArrivals"/>). Derived, never saved.</summary>
    readonly List<(CompPhobosPlant machine, string vessel)> sharingWho = new();
    readonly List<double> sharingBefore = new();
    /// <summary>A store whose goods do not run now gives nothing, though it may still take (TF8: a cold asphalt tank).</summary>
    static readonly IReadOnlyCollection<string> GivesNothing = System.Array.Empty<string>();
    readonly Dictionary<PipeCell, PipeRun> runOf = new();
    /// <summary>Holder ports standing apart from the run they meet, as they will not take its good now. Derived, never saved.</summary>
    readonly HashSet<int> refused = new();
    List<PipeRun> runs = new();
    bool dirty;
    /// <summary>
    /// Whether the network is being worked out for the map's drawing: a pipe's picture asks <see cref="Joined"/> as it prints, and at a load that can be the first
    /// look (Framework 0.777.2). Its redraws then wait in the two lists below for the next frame (UndersideRule rule 5). A moment's state, never saved.
    /// </summary>
    [Unsaved] bool whileDrawing;
    [Unsaved] readonly HashSet<Building_PhobosGasPipe> recolourLater = new();
    [Unsaved] readonly HashSet<IntVec3> redrawLater = new();

    protected MapComponent_PhobosPipes(Map map) : base(map) { }

    /// <summary>Which pipe this is.</summary>
    public abstract PipeKind Kind { get; }
    /// <summary>A good of this kind, by its defName; null for "".</summary>
    protected abstract PhobosPipedDef? Good(string name);
    /// <summary>Notes a run seen sharing its good (each kind with its own key, written out where the evidence check can read it).</summary>
    protected abstract void NoteShared(PipeRun run);
    /// <summary>
    /// Whether a port that names its good gives only that good's substances. A liquid drum keeps its off-cut, as its hatch fills flasks with the drum's own
    /// liquid alone; a gas goes with all that is mixed in it, so argon arrives with the nitrogen, as it always has.
    /// </summary>
    protected abstract bool PortsGiveOnlyTheirOwn { get; }
    /// <summary>
    /// Whether the holders on a run fill its takers to full, each keeping its floor (Framework 0.750.0; docs/development/tank-farm.md, TF7): a fuel tank fills
    /// the launch silo's kerosene tank. Gas holders are levelled with their takers instead, as they always have been.
    /// </summary>
    protected abstract bool HoldersFillTakers { get; }

    /// <summary>
    /// Whether what a store takes from a run is told to <see cref="Arrived"/> (Framework 0.758.0, TF8): the heated pipe says at what heat its asphalt comes in,
    /// so a heated tank fed by it is not cooled as if by blocks off a stockpile.
    /// </summary>
    protected virtual bool TellsArrivals => false;
    /// <summary>Whether a run moves anything at this look (TF8: a heated line set solid moves nothing). Every run does, but for the heated pipe's.</summary>
    protected virtual bool Moves(PipeRun run) => true;
    /// <summary>At the start of each look, before any run shares (TF8: the heated pipes warm or cool).</summary>
    protected virtual void BeforeSharing() { }
    /// <summary>A store took this many kilograms from a run at this look (TF8).</summary>
    protected virtual void Arrived(CompPhobosPlant machine, string vessel, double kilograms, PipeRun run) { }

    /// <summary>The runs found at the last build, for a kind's own sums. Derived, never saved.</summary>
    protected IReadOnlyList<PipeRun> Runs => runs;
    /// <summary>The machine and port at a run's port index.</summary>
    protected (CompPhobosPlant machine, PlantPort port) PortAt(int i) => ports[i];
    /// <summary>The pipe laid on a cell, or null.</summary>
    protected Building_PhobosGasPipe? PipeOn(PipeCell cell) => laid.GetValueOrDefault(cell);
    /// <summary>Every pipe of this kind on the map.</summary>
    protected IEnumerable<Building_PhobosGasPipe> Laid => laid.Values;
    /// <summary>Every machine with a port of this kind on the map.</summary>
    protected IReadOnlyList<CompPhobosPlant> Machines => machines;
    /// <summary>The run a pipe is on, or null where it is on none yet.</summary>
    public PipeRun? RunOf(Building_PhobosGasPipe pipe)
    {
        if (dirty) Build();
        return runOf.GetValueOrDefault(Cell(pipe.Position));
    }

    /// <summary>The pipes of a kind on a map.</summary>
    public static MapComponent_PhobosPipes For(Map map, PipeKind kind) => kind switch
    {
        PipeKind.Liquid => map.GetComponent<MapComponent_PhobosLiquidPipes>(),
        PipeKind.Heated => map.GetComponent<MapComponent_PhobosHeatedPipes>(),
        _ => map.GetComponent<MapComponent_PhobosGasPipes>(),
    };

    public static PipeCell Cell(IntVec3 cell) => new(cell.x, cell.z);
    static IntVec3 Cell(PipeCell cell) => new(cell.X, 0, cell.Z);

    // ---- What is there ----

    /// <summary>
    /// A pipe comes. One cell holds one piece of a kind: where an older save has a pipe and a valve on one cell (Framework 0.775.0; before it the two did not
    /// replace each other), the valve is the one that counts, as it was put there to part the run, whichever the game puts back first at a load.
    /// </summary>
    public void Add(Building_PhobosGasPipe pipe)
    {
        PipeCell cell = Cell(pipe.Position);
        if (!(laid.TryGetValue(cell, out Building_PhobosGasPipe? here) && here != pipe && here.Spawned
              && UndersideRule.ValveCounts(here is Building_PhobosGasValve, pipe is Building_PhobosGasValve)))
            laid[cell] = pipe;
        Changed();
    }

    /// <summary>A pipe goes; another piece of its kind on the same cell, from an older save, takes its place.</summary>
    public void Remove(Building_PhobosGasPipe pipe)
    {
        PipeCell cell = Cell(pipe.Position);
        if (laid.TryGetValue(cell, out Building_PhobosGasPipe? here) && here == pipe)
        {
            laid.Remove(cell);
            if (pipe.Spawned)
            {
                foreach (Thing other in pipe.Position.GetThingList(pipe.Map))
                {
                    if (other != pipe && other is Building_PhobosGasPipe { Spawned: true } piece && piece.Kind == Kind) { laid[cell] = piece; break; }
                }
            }
        }
        Changed();
    }

    public void Add(CompPhobosPlant machine)
    {
        if (!machines.Contains(machine)) machines.Add(machine);
        Changed();
    }

    public void Remove(CompPhobosPlant machine)
    {
        machines.Remove(machine);
        Changed();
    }

    void Changed()
    {
        dirty = true;
        // Only a map with a pipe or a port takes a turn among the looks.
        if (laid.Count + machines.Count > 0) MapRegistry<ISteadyLook>.Add(map, this);
        else MapRegistry<ISteadyLook>.Remove(map, this);
    }

    public override void MapComponentUpdate()
    {
        // The game updates maps only once no long event runs, so the drawing that left these is over (Root_Play.Update).
        RedrawLeftOver();
        // Once a save is playing, never while it loads (UndersideRule, rule 5): the pipes an older save left under machines.
        if (!oldPipesTakenUp && machines.Count > 0 && Current.ProgramState == ProgramState.Playing) TakeUpOldPipes();
        if (dirty) Build();
        if (machines.Count > 0 && map == Find.CurrentMap) DrawSelectedUndersides();
    }

    bool IsHolder(int i) => ports[i].port.Good == null;

    void Build()
    {
        dirty = false;
        ports.Clear();
        places.Clear();
        runOf.Clear();
        var cells = new HashSet<PipeCell>(laid.Keys);
        // A pipe of this kind under a machine with a port on it is no part of any run (Framework 0.775.0): the machine's underside is its own pipe, so one left
        // under it from before machines took up what they stand on (PipeUndersides) never joins its far sides past it.
        foreach (CompPhobosPlant machine in machines)
        {
            if (UndersideRule.PieceBeneathJoins(UndersideHost.Building, machine.PortsOf(Kind).Any())) continue;
            foreach (IntVec3 under in machine.parent.OccupiedRect())
            {
                if (cells.Remove(Cell(under))) Recolour(laid[Cell(under)], null, null, 0);
            }
        }
        // The whole underside of each machine is laid with its pipe (Framework 0.760.0, the owner's direction of 17 Dec 2026): each edge cell is a place where it
        // meets a pipe. A machine with one store on this pipe is joined at all of them; one with several, such as the launch silo's kerosene and oxygen, is joined
        // at each edge by the store whose good is on what that edge faces, found once the others are placed.
        severalScratch.Clear();
        foreach (CompPhobosPlant machine in machines)
        {
            portScratch.Clear();
            portScratch.AddRange(machine.PortsOf(Kind));
            if (portScratch.Count == 0) continue;
            if (portScratch.Count > 1)
            {
                severalScratch.Add(machine);
                continue;
            }
            PlantPort port = portScratch[0];
            string good = machine.GoodAt(port)?.defName ?? "";
            foreach ((PipeCell at, PipeCell faces) in EdgesOf(machine.parent.OccupiedRect()))
            {
                ports.Add((machine, port));
                places.Add(new PipePort(at, faces, good));
            }
        }
        if (severalScratch.Count > 0) PlaceMachinesOfSeveral(cells);
        var settled = new HashSet<int>();
        refused.Clear();
        runs = PipeNetRule.Runs(cells, places, Open);
        // A holder that will not take what a run's givers send stands apart from that run, naming nothing at that port, so it never makes the run a clash
        // when it takes another good at its other ports (Framework 0.746.0: a fuel tank with chemfuel switched off, between the still's two drums).
        RefuseWhatHoldersWillNotTake(settled);
        // Bounded: each pass settles at least one holder or stops.
        for (int pass = 0; pass <= ports.Count; pass++)
        {
            runs = PipeNetRule.Runs(cells, places, Open);
            if (!HoldersTakeTheirRunsGood(settled)) break;
        }
        // Two machines side by side meet at each pair of edge cells that touch, but are one join, as one pipe between them would be.
        touchingSeen.Clear();
        runs.RemoveAll(OneMoreTouching);
        foreach (PipeRun run in runs)
        {
            // A holder whose plant does not know the run's good is not joined to it, so nothing of it is lost (a fuel tank and liquid oxygen); nor is one whose
            // player switched that good off at its hatch, or is emptying it (Framework 0.746.0).
            run.Ports.RemoveAll(refused.Contains);
            if (Good(run.Gas) is { } good) run.Ports.RemoveAll(i => IsHolder(i) && !ports[i].machine.PipeTakes(good, ports[i].port.vessel));
            PhobosPipedDef? carried = Good(run.Gas), clash = Good(run.Clash);
            // A machine meets a run at each edge cell beside it, so its machines are counted, not its places.
            machineScratch.Clear();
            foreach (int i in run.Ports)
            {
                // Seen in play (Framework 0.760.0): a machine joined to another by a pipe at its edges, once for each kind of machine.
                if (machineScratch.Add(ports[i].machine) && run.Ports.Count > 1 && Seen.Wants("framework.pipe-any-edge", ports[i].machine.parent, ports[i].machine.parent.def.defName))
                    Seen.Note("framework.pipe-any-edge", ports[i].machine.parent, Kind.ToString(), ports[i].machine.parent.def.defName);
            }
            foreach (PipeCell cell in run.Cells)
            {
                runOf[cell] = run;
                Recolour(laid[cell], carried, clash, machineScratch.Count);
            }
        }
        // A machine that came or went changes the arms of the pipes at its ports, whatever their good.
        foreach (PipePort place in places)
        {
            if (laid.ContainsKey(place.Faces)) Redraw(Cell(place.Faces));
        }
        LayUndersides();
    }

    /// <summary>Gives a pipe what its run carries, and redraws it where its colour changed: now, or at the next frame while the map is drawn (UndersideRule rule 5).</summary>
    void Recolour(Building_PhobosGasPipe pipe, PhobosPipedDef? now, PhobosPipedDef? second, int joined)
    {
        if (!pipe.Carry(now, second, joined)) return;
        if (UndersideRule.RedrawsNow(whileDrawing)) pipe.Notify_ColorChanged();
        else recolourLater.Add(pipe);
    }

    /// <summary>Asks the map to redraw a cell's things: now, or at the next frame while the map is drawn (UndersideRule rule 5).</summary>
    void Redraw(IntVec3 cell)
    {
        if (UndersideRule.RedrawsNow(whileDrawing)) map.mapDrawer.MapMeshDirty(cell, MapMeshFlagDefOf.Things);
        else redrawLater.Add(cell);
    }

    /// <summary>The redraws a network worked out while the map was drawn left for now (Framework 0.777.2): only pipes still on this map, and cells on it.</summary>
    void RedrawLeftOver()
    {
        if (!UndersideRule.RedrawsLeftOver(recolourLater.Count + redrawLater.Count, whileDrawing)) return;
        foreach (Building_PhobosGasPipe pipe in recolourLater)
        {
            if (!pipe.Spawned || pipe.Map != map) continue;
            // Seen in play (Framework 0.777.2): a network worked out while the map was drawn redrew its pipes at the next frame, once for each kind.
            if (Seen.Wants("framework.pipe-redrawn-later", pipe, Kind.ToString()))
                Seen.Note("framework.pipe-redrawn-later", pipe, (recolourLater.Count + redrawLater.Count) + " redraws", Kind.ToString());
            pipe.Notify_ColorChanged();
        }
        foreach (IntVec3 cell in redrawLater)
        {
            if (cell.InBounds(map)) map.mapDrawer.MapMeshDirty(cell, MapMeshFlagDefOf.Things);
        }
        recolourLater.Clear();
        redrawLater.Clear();
    }

    /// <summary>
    /// The picture of each machine's underside, cell by cell (Framework 0.763.0): joined to its own cells and to each pipe or machine it meets at its edges, in
    /// the good of its one store on this pipe, or, on a machine with several, each edge in the good it joins there and the rest bare. Derived, never saved.
    /// </summary>
    readonly List<(CompPhobosPlant machine, IntVec3 cell, LinkDirections links, PhobosPipedDef? good)> undersides = new();

    void LayUndersides()
    {
        undersides.Clear();
        var meets = new HashSet<(PipeCell at, PipeCell faces)>();
        var goodAt = new Dictionary<(CompPhobosPlant, PipeCell), string>();
        for (int i = 0; i < places.Count; i++)
        {
            meets.Add((places[i].At, places[i].Faces));
            if (places[i].Gas != "") goodAt.TryAdd((ports[i].machine, places[i].At), places[i].Gas);
        }
        foreach (CompPhobosPlant machine in machines)
        {
            portScratch.Clear();
            portScratch.AddRange(machine.PortsOf(Kind));
            if (portScratch.Count == 0) continue;
            CellRect rect = machine.parent.OccupiedRect();
            // One store on this pipe: the whole underside is its good, or the good its run brings it while it is empty.
            PhobosPipedDef? whole = null;
            if (portScratch.Count == 1)
            {
                whole = machine.GoodAt(portScratch[0]);
                if (whole == null)
                {
                    foreach (IntVec3 edge in rect.EdgeCells)
                    {
                        if (goodAt.TryGetValue((machine, Cell(edge)), out string? brought) && Good(brought) is { } good) { whole = good; break; }
                    }
                }
            }
            foreach (IntVec3 cell in rect)
            {
                PipeCell at = Cell(cell);
                int links = 0;
                for (int i = 0, bit = 1; i < 4; i++, bit *= 2)
                {
                    IntVec3 next = cell + GenAdj.CardinalDirections[i];
                    PipeCell faces = Cell(next);
                    if (rect.Contains(next) || (next.InBounds(map) && Meet(at, faces) && meets.Contains((at, faces)) && (laid.ContainsKey(faces) || meets.Contains((faces, at)))))
                        links += bit;
                }
                PhobosPipedDef? good = portScratch.Count == 1 ? whole : Good(goodAt.GetValueOrDefault((machine, at), ""));
                undersides.Add((machine, cell, (LinkDirections)links, good));
            }
        }
    }

    /// <summary>Draws the underside of each selected machine with a port of this kind.</summary>
    void DrawSelectedUndersides()
    {
        List<object> selected = Find.Selector.SelectedObjectsListForReading;
        if (selected.Count == 0) return;
        foreach (object one in selected)
        {
            if (one is not ThingWithComps thing || thing.Map != map || thing.GetComp<CompPhobosPlant>() is not { } machine || !machines.Contains(machine)) continue;
            if (dirty) Build();
            // Seen in play (Framework 0.763.0): a selected machine showed the pipe under it, once for each kind of pipe and machine.
            if (Seen.Wants("framework.pipe-underside", thing, Kind.ToString())) Seen.Note("framework.pipe-underside", thing, thing.def.defName, Kind.ToString());
            foreach ((CompPhobosPlant owner, IntVec3 cell, LinkDirections links, PhobosPipedDef? good) in undersides)
            {
                if (owner == machine) PipeMarks.DrawUnderside(Kind, cell, links, good);
            }
        }
    }

    [Unsaved] readonly List<PlantPort> portScratch = new();
    [Unsaved] readonly HashSet<CompPhobosPlant> machineScratch = new();
    [Unsaved] readonly List<CompPhobosPlant> severalScratch = new();
    [Unsaved] readonly List<string> goodScratch = new();
    [Unsaved] readonly List<bool> givesScratch = new();
    [Unsaved] readonly HashSet<(CompPhobosPlant, string, CompPhobosPlant, string)> touchingSeen = new();

    /// <summary>The places around a building's cells where it meets a pipe.</summary>
    static IEnumerable<(PipeCell at, PipeCell faces)> EdgesOf(CellRect rect) => PipeNetRule.Edges(rect.minX, rect.minZ, rect.maxX, rect.maxZ);

    /// <summary>
    /// Places the machines with several stores on this pipe, once those with one are placed: at each edge, the store whose good is on the pipe it faces, or on
    /// the port of the machine it touches; where that has no good yet, the machine's first store that gives. An edge that meets nothing is left out, as is one
    /// that meets a good none of its stores is for.
    /// </summary>
    void PlaceMachinesOfSeveral(HashSet<PipeCell> cells)
    {
        List<PipeRun> first = PipeNetRule.Runs(cells, places, Open);
        var goodOf = new Dictionary<PipeCell, string>();
        foreach (PipeRun run in first)
        {
            foreach (PipeCell cell in run.Cells) goodOf[cell] = run.Gas;
        }
        var portOf = new Dictionary<(PipeCell at, PipeCell faces), string>();
        foreach (PipePort place in places) portOf[(place.At, place.Faces)] = place.Gas;
        foreach (CompPhobosPlant machine in severalScratch)
        {
            portScratch.Clear();
            portScratch.AddRange(machine.PortsOf(Kind));
            goodScratch.Clear();
            givesScratch.Clear();
            foreach (PlantPort port in portScratch)
            {
                goodScratch.Add(machine.GoodAt(port)?.defName ?? "");
                givesScratch.Add(port.role == PortRole.Gives);
            }
            foreach ((PipeCell at, PipeCell faces) in EdgesOf(machine.parent.OccupiedRect()))
            {
                if (!Meet(at, faces)) continue;
                string there;
                if (cells.Contains(faces)) there = goodOf.GetValueOrDefault(faces, "");
                else if (portOf.TryGetValue((faces, at), out string? touching)) there = touching;
                else continue;
                int chosen = PipeNetRule.PortForEdge(goodScratch, givesScratch, there);
                if (chosen < 0) continue;
                // Seen in play (Framework 0.760.0): an edge of a machine with several goods on a pipe joined the store for the good beside it, once for each store.
                if (Seen.Wants("framework.pipe-edge-store", machine.parent, portScratch[chosen].vessel))
                    Seen.Note("framework.pipe-edge-store", machine.parent, there == "" ? "first store, nothing on the pipe yet" : there, portScratch[chosen].vessel);
                ports.Add((machine, portScratch[chosen]));
                places.Add(new PipePort(at, faces, goodScratch[chosen]));
            }
        }
    }

    /// <summary>Whether a run is a second touching of the same two stores, which are already joined by another.</summary>
    bool OneMoreTouching(PipeRun run)
    {
        if (run.Cells.Count > 0 || run.Ports.Count != 2) return false;
        (CompPhobosPlant machine, PlantPort port) a = ports[run.Ports[0]], b = ports[run.Ports[1]];
        if (a.machine.parent.thingIDNumber > b.machine.parent.thingIDNumber) (a, b) = (b, a);
        return !touchingSeen.Add((a.machine, a.port.vessel, b.machine, b.port.vessel));
    }

    /// <summary>
    /// A holder on a run takes the good the run's own ports name, where it is empty or what it holds is of that good: a fuel tank of kerosene on the still's
    /// chemfuel pipe holds chemfuel, whose middle cut kerosene is. An empty holder stands between the runs at its ports, so the first good that comes to one of
    /// them is the good of them all: no second can be laid to its other side. A holder never takes a good its plant does not know, or one its player has switched
    /// off at its hatch.
    /// </summary>
    bool HoldersTakeTheirRunsGood(HashSet<int> settled)
    {
        bool changed = false;
        foreach (PipeRun run in runs)
        {
            string named = NamedBy(run);
            foreach (int i in run.Ports)
            {
                if (!IsHolder(i) || settled.Contains(i)) continue;
                string want = places[i].Gas;
                if (named != "" && named != want && (want == "" || Holds(i, named))) want = named;
                else if (want == "" && run.Gas != "") want = run.Gas;
                if (want == places[i].Gas || Good(want) is not { } good || !ports[i].machine.PipeTakes(good, ports[i].port.vessel)) continue;
                for (int j = 0; j < ports.Count; j++)
                {
                    if (ports[j].machine != ports[i].machine || ports[j].port.vessel != ports[i].port.vessel || !IsHolder(j) || refused.Contains(j)) continue;
                    places[j] = places[j] with { Gas = want };
                    settled.Add(j);
                }
                changed = true;
            }
        }
        return changed;
    }

    /// <summary>The good a run's givers name, or "" where none does.</summary>
    string NamedBy(PipeRun run)
    {
        foreach (int i in run.Ports)
        {
            if (!IsHolder(i) && places[i].Gas != "") return places[i].Gas;
        }
        return "";
    }

    /// <summary>
    /// Marks each holder port on a run whose givers send a good its machine will not take now (<see cref="CompPhobosPlant.PipeTakes"/>), and clears what it
    /// names there, so the port is as if no pipe met it.
    /// </summary>
    void RefuseWhatHoldersWillNotTake(HashSet<int> settled)
    {
        foreach (PipeRun run in runs)
        {
            if (Good(NamedBy(run)) is not { } good) continue;
            foreach (int i in run.Ports)
            {
                if (!IsHolder(i)) continue;
                CompPhobosPlant machine = ports[i].machine;
                if (machine.PipeTakes(good, ports[i].port.vessel))
                {
                    // A liquid goes only as itself (Framework 0.750.0, TF7): a tank of chemfuel stands apart from a pipe of rocket kerosene, so its kerosene cut never
                    // feeds a launch, and the run is not made a clash for the tanks of kerosene on it.
                    if (!PortsGiveOnlyTheirOwn || !machine.HoldsOtherThan(good, ports[i].port.vessel)) continue;
                    if (Seen.Wants("framework.pipe-holder-apart", machine.parent, good.defName)) Seen.Note("framework.pipe-holder-apart", machine.parent, null, good.defName);
                }
                // Seen in play (Framework 0.746.0): a tank kept a good off by its switch or while being emptied, once for each good.
                else if (Seen.Wants("framework.pipe-refused", machine.parent, good.defName)) Seen.Note("framework.pipe-refused", machine.parent, null, good.defName);
                refused.Add(i);
                settled.Add(i);
                places[i] = places[i] with { Gas = "" };
            }
        }
    }

    /// <summary>The good on the pipe a machine's port meets, whether or not the port is joined to it; null where no pipe of a good meets it.</summary>
    public PhobosPipedDef? GoodOnPipeAt(CompPhobosPlant machine, PlantPort port)
    {
        if (dirty) Build();
        foreach ((PipeCell at, PipeCell faces) in EdgesOf(machine.parent.OccupiedRect()))
        {
            if (Meet(at, faces) && runOf.TryGetValue(faces, out PipeRun? run) && Good(run.Gas) is { } good) return good;
        }
        return null;
    }

    /// <summary>Whether what a holder's store holds is all of this good.</summary>
    bool Holds(int i, string good) => Good(good) is { } named && ports[i].machine.Run is { } plant && named.Covers(plant.VesselOf(ports[i].port.vessel));

    Building_PhobosGasValve? ValveAt(PipeCell cell) => laid.GetValueOrDefault(cell) as Building_PhobosGasValve;

    /// <summary>Whether a good can go from one cell to the one beside it: they meet, and neither is a valve that is shut.</summary>
    bool Open(PipeCell a, PipeCell b) => Meet(a, b) && ValveAt(a)?.Shut != true && ValveAt(b)?.Shut != true;

    /// <summary>Whether two cells side by side are joined at all: a valve lies along its pipe and meets nothing at its sides.</summary>
    bool Meet(PipeCell a, PipeCell b) => SameGround(a, b) && ValveAt(a)?.LiesAlong(Cell(b)) != false && ValveAt(b)?.LiesAlong(Cell(a)) != false;

    /// <summary>A gravship's floor and the ground beside it are never joined, as the game's own conduits are not: the ship would tear the pipe when it left.</summary>
    bool SameGround(PipeCell a, PipeCell b) =>
        !ModsConfig.OdysseyActive || (map.terrainGrid.FoundationAt(Cell(a))?.IsSubstructure ?? false) == (Cell(b).InBounds(map) && (map.terrainGrid.FoundationAt(Cell(b))?.IsSubstructure ?? false));

    /// <summary>
    /// Works the network out for a pipe's picture as it prints (Framework 0.777.2): at the owner's load of 18 Dec 2026 this was the first look, made while the
    /// game was still making the map's drawing sections, and a colour change asked for a redraw in one not yet made. What it changes is redrawn at the next frame.
    /// </summary>
    void BuildWhileDrawing()
    {
        whileDrawing = true;
        try { Build(); }
        finally { whileDrawing = false; }
    }

    /// <summary>Whether the pipe on a cell has an arm towards the cell beside it. A pipe's picture asks it as it prints, so it may work the network out while drawing.</summary>
    public bool Joined(IntVec3 from, IntVec3 to)
    {
        PipeCell a = Cell(from), b = Cell(to);
        if (!to.InBounds(map) || !Meet(a, b)) return false;
        if (laid.ContainsKey(b)) return true;
        if (dirty) BuildWhileDrawing();
        for (int i = 0; i < places.Count; i++)
        {
            if (places[i].At == b && places[i].Faces == a) return true;
        }
        return false;
    }

    // ---- Where a new piece may go ----

    /// <summary>Whether a pipe may be laid here: never where it would bring two goods together, or a good to a holder that cannot hold it.</summary>
    /// <param name="valve">How a valve would be turned, if it is one: it brings together only what lies at its ends.</param>
    public AcceptanceReport MayLay(IntVec3 cell, Rot4? valve = null)
    {
        if (dirty) Build();
        PipeCell here = Cell(cell);
        var goods = new List<string>();
        var holders = new List<CompPhobosPlant>();
        bool Ends(PipeCell there) => valve is not { } turned || Building_PhobosGasValve.LiesAlong(turned, cell, Cell(there));
        for (int side = 0; side < 4; side++)
        {
            if (!Ends(here.Beside(side))) continue;
            if (!runOf.TryGetValue(here.Beside(side), out PipeRun? run) || !Open(here, here.Beside(side))) continue;
            goods.Add(run.Gas);
            foreach (int i in run.Ports)
            {
                if (IsHolder(i)) holders.Add(ports[i].machine);
            }
        }
        for (int i = 0; i < places.Count; i++)
        {
            if (places[i].Faces != here || !Ends(places[i].At)) continue;
            goods.Add(places[i].Gas);
            if (IsHolder(i)) holders.Add(ports[i].machine);
        }
        if (Named(PipeNetRule.WouldClash(goods)) is { } clash) return Report(clash);
        return Holdable(goods.FirstOrDefault(good => good != ""), holders.Select(machine => machine.Props.plant!));
    }

    /// <summary>
    /// Whether a machine may stand here: where it has one store on this pipe, its edges never meet a pipe of another good, and a holder finds one good all round,
    /// and one it knows. A machine with several stores on it joins each edge by the good it meets there, so it is never refused for one.
    /// </summary>
    public AcceptanceReport MayPlace(ThingDef thing, PhobosPlantDef def, IntVec3 middle, Rot4 rotation)
    {
        if (dirty) Build();
        List<PlantPort> mine = def.ports.Where(port => port.Kind == Kind).ToList();
        if (mine.Count != 1) return AcceptanceReport.WasAccepted;
        PlantPort port = mine[0];
        string own = port.Good?.defName ?? "";
        var held = new List<string>();
        foreach ((PipeCell at, PipeCell faces) in EdgesOf(GenAdj.OccupiedRect(middle, rotation, thing.size)))
        {
            if (!Meet(at, faces)) continue;
            if (runOf.TryGetValue(faces, out PipeRun? run))
            {
                if (port.Good == null) held.Add(run.Gas);
                else if (Named(PipeNetRule.WouldClash(new[] { own, run.Gas })) is { } clash) return Report(clash);
            }
            for (int i = 0; i < places.Count; i++)
            {
                PipePort other = places[i];
                if (other.At != faces || other.Faces != at) continue;
                if (port.Good == null) held.Add(other.Gas);
                else if (Named(PipeNetRule.WouldClash(new[] { own, other.Gas })) is { } meeting) return Report(meeting);
            }
        }
        if (Named(PipeNetRule.WouldClash(held)) is { } mixed) return Report(mixed);
        return Holdable(held.FirstOrDefault(good => good != ""), new[] { def });
    }

    AcceptanceReport Holdable(string? good, IEnumerable<PhobosPlantDef> holders)
    {
        if (good == null || Good(good) is not { } named) return AcceptanceReport.WasAccepted;
        PhobosPlantDef? cannot = holders.FirstOrDefault(holder => !holder.Knows(named));
        return cannot == null ? AcceptanceReport.WasAccepted : new AcceptanceReport("PhobosPipe_CannotHold".Translate(cannot.label.Named("HOLDER"), named.label.Named("GOOD")));
    }

    static AcceptanceReport Report((PhobosPipedDef one, PhobosPipedDef other) clash) =>
        new("PhobosPipe_WouldJoin".Translate(clash.one.label.Named("ONE"), clash.other.label.Named("OTHER")));

    (PhobosPipedDef, PhobosPipedDef)? Named((string one, string other)? clash) => clash is { } found && Good(found.one) is { } one && Good(found.other) is { } other ? (one, other) : null;

    public bool HasPipe(IntVec3 cell) => laid.ContainsKey(Cell(cell));

    /// <summary>The piece of this kind on a cell, or null.</summary>
    public Building_PhobosGasPipe? PieceAt(IntVec3 cell) => laid.GetValueOrDefault(Cell(cell));

    /// <summary>The machine standing on a cell whose underside is laid with this kind of pipe, or null (Framework 0.775.0).</summary>
    public CompPhobosPlant? MachineOver(IntVec3 cell)
    {
        foreach (CompPhobosPlant machine in machines)
        {
            if (machine.parent.OccupiedRect().Contains(cell) && machine.PortsOf(Kind).Any()) return machine;
        }
        return null;
    }

    // ---- What flows ----

    public void SteadyLook()
    {
        if (dirty) Build();
        BeforeSharing();
        foreach (PipeRun run in runs)
        {
            if (run.Ports.Count < 2 || run.Clash != "" || !Moves(run)) continue;
            sharing.Clear();
            sharingOnly.Clear();
            sharingFloors.Clear();
            sharingWho.Clear();
            sharingBefore.Clear();
            IReadOnlyCollection<string>? runGood = Good(run.Gas)?.substances;
            CompPhobosPlant? fed = null;
            double fedBefore = 0;
            foreach (int i in run.Ports)
            {
                if (ports[i].machine.Run is not { } plant) continue;
                PlantPort port = ports[i].port;
                (ProcessVessel store, PortRole role) end = (plant.VesselOf(port.vessel), port.role);
                // A holder joined to one run at two of its sides is still one holder.
                if (sharing.Contains(end)) continue;
                sharing.Add(end);
                // A liquid giver sends its own good, and a liquid holder only the run's (TF7): a tank of rocket kerosene with dregs of another cut keeps them.
                // A store whose goods do not run now (a cold asphalt tank, Framework 0.758.0) gives nothing to its pipe, as its hatch gives nothing; it may still take.
                sharingOnly.Add(ports[i].machine.NotFlowing(port.vessel) != null ? GivesNothing
                    : !PortsGiveOnlyTheirOwn ? null : port.role == PortRole.Gives ? port.Good?.substances : port.role == PortRole.Holds ? runGood : null);
                if (TellsArrivals)
                {
                    sharingWho.Add((ports[i].machine, port.vessel));
                    sharingBefore.Add(plant.Held(plant.Spec.Vessel(port.vessel)));
                }
                sharingFloors.Add(HoldersFillTakers && port.role == PortRole.Holds ? ports[i].machine.PipeFloor(port.vessel) : 0);
                if (HoldersFillTakers && port.role == PortRole.Takes)
                {
                    fed ??= ports[i].machine;
                    fedBefore += end.store.AllMoles();
                }
            }
            if (PipeRunRule.Share(sharing, sharingOnly, sharingFloors, HoldersFillTakers) <= 0) continue;
            foreach (int i in run.Ports) ports[i].machine.Run?.Touch();
            for (int k = 0; k < sharingWho.Count; k++)
            {
                (CompPhobosPlant machine, string vessel) = sharingWho[k];
                if (machine.Run is not { } plant) continue;
                double gained = plant.Held(plant.Spec.Vessel(vessel)) - sharingBefore[k];
                if (gained > 0) Arrived(machine, vessel, gained, run);
            }
            NoteShared(run);
            // Seen in play (Framework 0.750.0, TF7): a tank fed a machine by pipe, such as the launch silo's propellant tanks.
            if (fed != null && Seen.Wants("framework.pipe-fed", fed.parent, run.Gas))
            {
                double now = sharing.Where(end => end.role == PortRole.Takes).Sum(end => end.store.AllMoles());
                if (now > fedBefore + PipeNetRule.Dregs) Seen.Note("framework.pipe-fed", fed.parent, fed.parent.def.defName, run.Gas);
            }
        }
        // A holder that was empty is now for the good that came, or the other way round.
        foreach (CompPhobosPlant machine in machines)
        {
            if (machine.HeldChanged(Kind)) Changed();
        }
    }

    /// <summary>What a holder is for has changed.</summary>
    public void GasChanged() => Changed();

    /// <summary>Whether a machine's port is joined to another port, by a pipe or straight.</summary>
    public bool IsJoined(CompPhobosPlant machine, PlantPort port)
    {
        if (dirty) Build();
        foreach (PipeRun run in runs)
        {
            if (run.Ports.Count < 2) continue;
            foreach (int i in run.Ports)
            {
                if (ports[i].machine == machine && ports[i].port == port) return true;
            }
        }
        return false;
    }

    // ---- A parked vehicle's tank (Framework 0.777.0; the owner's card pu-vehicles-our-pipes, docs/development/pipe-undersides.md, slice 2) ----

    /// <summary>
    /// The runs of this kind a vehicle's footprint meets: a pipe beneath it, which stays the player's and part of its run (UndersideRule, rule 6), or one beside any
    /// of its edge cells (rule 1). The vehicle meets each run, but joins no two runs into one through itself: it is a tank on a hose, not a length of pipe.
    /// </summary>
    List<PipeRun> RunsMeeting(CellRect footprint)
    {
        if (dirty) Build();
        var found = new List<PipeRun>();
        if (UndersideRule.PieceBeneathJoins(UndersideHost.Vehicle, hostOwnsNetwork: false))
        {
            foreach (IntVec3 cell in footprint)
            {
                if (runOf.TryGetValue(Cell(cell), out PipeRun? run) && !found.Contains(run)) found.Add(run);
            }
        }
        foreach ((PipeCell at, PipeCell faces) in EdgesOf(footprint))
        {
            if (Meet(at, faces) && runOf.TryGetValue(faces, out PipeRun? run) && !found.Contains(run)) found.Add(run);
        }
        return found;
    }

    /// <summary>
    /// What a vehicle's tank meets on our pipes for a good, before anything moves: <see cref="VehiclePipeMeet.NoPipe"/> where no run of this kind meets its
    /// footprint, <see cref="VehiclePipeMeet.OtherGood"/> (with the good named) where every run carries another or two at once, and otherwise the runs of its good.
    /// </summary>
    VehiclePipeMeet RunsOfGood(CellRect footprint, PhobosPipedDef good, bool giving, List<PipeRun> runsOfGood, out PhobosPipedDef? other)
    {
        other = null;
        List<PipeRun> met = RunsMeeting(footprint);
        if (met.Count == 0) return VehiclePipeMeet.NoPipe;
        foreach (PipeRun run in met)
        {
            // A run of nothing yet takes the good it is given, as an empty holder takes the first good that comes.
            if (run.Clash == "" && Moves(run) && (run.Gas == good.defName || giving && run.Gas == "")) runsOfGood.Add(run);
            else other ??= Good(run.Clash != "" ? run.Clash : run.Gas);
        }
        return runsOfGood.Count > 0 ? VehiclePipeMeet.Moved : VehiclePipeMeet.OtherGood;
    }

    /// <summary>
    /// Takes up to <paramref name="kilograms"/> of a good for a parked vehicle's tank from the stores on the runs its footprint meets: givers and holders, each
    /// above its floor, never one whose goods do not run now. Returns the kilograms taken, and what stood in the way where none were.
    /// </summary>
    public double TakeForVehicle(Thing vehicle, CellRect footprint, PhobosPipedDef good, double kilograms, out VehiclePipeMeet meet, out PhobosPipedDef? other)
    {
        var mine = new List<PipeRun>();
        meet = RunsOfGood(footprint, good, giving: false, mine, out other);
        if (meet != VehiclePipeMeet.Moved) return 0;
        var stores = new List<ProcessVessel>();
        var floors = new List<double>();
        var touched = new List<CompPhobosPlant>();
        foreach (PipeRun run in mine)
        {
            foreach (int i in run.Ports)
            {
                (CompPhobosPlant machine, PlantPort port) = ports[i];
                if (port.role == PortRole.Takes || refused.Contains(i) || machine.Run is not { } plant || machine.NotFlowing(port.vessel) != null) continue;
                ProcessVessel store = plant.VesselOf(port.vessel);
                if (stores.Contains(store)) continue;
                stores.Add(store);
                floors.Add(port.role == PortRole.Holds ? machine.PipeFloor(port.vessel) : 0);
                touched.Add(machine);
            }
        }
        double taken = PipeDrawRule.Take(stores, floors, PortsGiveOnlyTheirOwn ? good.substances : null, kilograms);
        if (taken <= 0)
        {
            meet = VehiclePipeMeet.Empty;
            return 0;
        }
        foreach (CompPhobosPlant machine in touched) machine.Run?.Touch();
        // Seen in play (Framework 0.777.0): a parked vehicle's tank filled from our pipe, once for each good.
        if (Seen.Wants("framework.pipe-vehicle", vehicle, "in")) Seen.Note("framework.pipe-vehicle", vehicle, good.defName, "in");
        return taken;
    }

    /// <summary>
    /// Gives up to <paramref name="kilograms"/> of a good from a parked vehicle's tank into the stores on the runs its footprint meets that take it: holders that
    /// may hold it and takers for it, each by its room. Returns the kilograms given, and what stood in the way where none were.
    /// </summary>
    public double GiveFromVehicle(Thing vehicle, CellRect footprint, PhobosPipedDef good, double kilograms, out VehiclePipeMeet meet, out PhobosPipedDef? other)
    {
        var mine = new List<PipeRun>();
        meet = RunsOfGood(footprint, good, giving: true, mine, out other);
        if (meet != VehiclePipeMeet.Moved) return 0;
        IReadOnlyList<(string substance, double share)> mixture = PipeDrawRule.MixtureOf(good.substances, good.Mixture);
        var stores = new List<ProcessVessel>();
        var touched = new List<CompPhobosPlant>();
        foreach (PipeRun run in mine)
        {
            foreach (int i in run.Ports)
            {
                (CompPhobosPlant machine, PlantPort port) = ports[i];
                if (port.role == PortRole.Gives || refused.Contains(i) || machine.Run is not { } plant) continue;
                if (port.role == PortRole.Holds ? !machine.PipeTakes(good, port.vessel) : port.Good != good) continue;
                ProcessVessel store = plant.VesselOf(port.vessel);
                if (stores.Contains(store)) continue;
                stores.Add(store);
                touched.Add(machine);
            }
        }
        double given = PipeDrawRule.Give(stores, mixture, kilograms);
        if (given <= 0)
        {
            meet = VehiclePipeMeet.Full;
            return 0;
        }
        foreach (CompPhobosPlant machine in touched)
        {
            machine.Run?.Touch();
            // An empty holder is now for the good that came, as after a share.
            if (machine.HeldChanged(Kind)) Changed();
        }
        // Seen in play (Framework 0.777.0): a parked vehicle's tank emptied into our pipe, once for each good.
        if (Seen.Wants("framework.pipe-vehicle", vehicle, "out")) Seen.Note("framework.pipe-vehicle", vehicle, good.defName, "out");
        return given;
    }

    // ---- Pipes an older save left under machines (Framework 0.778.0; the owner's card pu-old-pipes) ----

    /// <summary>
    /// Whether this map's pipes of this kind have had their one look for pipes a save from before Framework 0.775.0 left under machines. Saved, so it is done
    /// once and never again; missing from an older save, so such a save looks once.
    /// </summary>
    bool oldPipesTakenUp;
    const string OldPipesKey = "PhobosOldPipesTakenUp";

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref oldPipesTakenUp, OldPipesKey, false);
    }

    /// <summary>
    /// Once, at the first look after a load (never while the map loads): takes up every pipe and valve of this kind a save from before machines took up what
    /// they stand on left under a machine that owns this kind of pipe, as the machine would have taken it as it was built (the owner's card pu-old-pipes of
    /// 18 Dec 2026: "Take them up once, at the next load: Only for buildings though, not for vehicles of any kind"). What taking each apart gives back is left
    /// beside its machine, and one message says how many and where, so nothing happens silently. Pipes under a vehicle are never touched.
    /// </summary>
    void TakeUpOldPipes()
    {
        bool done = oldPipesTakenUp;
        oldPipesTakenUp = true;
        int count = 0;
        var where = new List<Thing>();
        var here = new List<Thing>();
        foreach (CompPhobosPlant machine in machines.ToList())
        {
            if (!machine.parent.Spawned || !UndersideRule.TakesUpOldPiece(UndersideHost.Building, PipeUndersides.Owns(machine.parent.def, Kind), done)) continue;
            int before = count;
            foreach (IntVec3 cell in machine.parent.OccupiedRect())
            {
                if (!cell.InBounds(map)) continue;
                here.Clear();
                here.AddRange(cell.GetThingList(map));
                foreach (Thing thing in here)
                {
                    if (thing is not Building_PhobosGasPipe { Spawned: true } pipe || pipe.Kind != Kind) continue;
                    // The game's own refund for taking it apart, left beside the machine rather than under it.
                    GenLeaving.DoLeavingsFor(pipe, map, DestroyMode.Deconstruct, CellRect.SingleCell(Beside(machine.parent)));
                    pipe.Destroy(DestroyMode.Vanish);
                    count++;
                }
            }
            if (count > before) where.Add(machine.parent);
        }
        if (count == 0) return;
        // Seen in play (Framework 0.778.0): an older save's pipes under machines taken up, once for each kind of pipe.
        if (Seen.Wants("framework.pipe-old-taken-up", where[0], Kind.ToString())) Seen.Note("framework.pipe-old-taken-up", where[0], count + " pieces", Kind.ToString());
        Messages.Message("PhobosPipe_OldPipesTakenUp".Translate(count.Named("COUNT"), where.Count.Named("MACHINES")), new LookTargets(where), MessageTypeDefOf.NeutralEvent, false);
    }

    /// <summary>Where a machine's refund goes: the cell its people stand on to work it, or the first open cell at its side.</summary>
    IntVec3 Beside(Thing machine)
    {
        if (machine.def.hasInteractionCell && machine.InteractionCell.InBounds(map) && machine.InteractionCell.Standable(map)) return machine.InteractionCell;
        foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(machine))
        {
            if (cell.InBounds(map) && cell.Standable(map)) return cell;
        }
        return machine.Position;
    }

    // ---- What is shown while pipes or machines are placed ----

    /// <summary>
    /// Shows the pipes of this kind that lie under floors, and the pipe under every machine with a port of this kind (Framework 0.763.0). Call on a frame while
    /// something that joins pipes is being placed.
    /// </summary>
    public void DrawWhilePlacing()
    {
        if (dirty) Build();
        CellRect view = Find.CameraDriver.CurrentViewRect;
        foreach (Building_PhobosGasPipe pipe in laid.Values)
        {
            if (pipe.UnderFloor && view.Contains(pipe.Position)) PipeMarks.DrawHidden(pipe);
        }
        foreach ((CompPhobosPlant _, IntVec3 cell, LinkDirections links, PhobosPipedDef? good) in undersides)
        {
            if (view.Contains(cell)) PipeMarks.DrawUnderside(Kind, cell, links, good);
        }
    }
}

/// <summary>What a parked vehicle's tank met on our pipes (Framework 0.777.0).</summary>
public enum VehiclePipeMeet
{
    /// <summary>Something moved.</summary>
    Moved,
    /// <summary>No pipe of the kind is under or beside it.</summary>
    NoPipe,
    /// <summary>Every pipe it meets carries another good, or two at once.</summary>
    OtherGood,
    /// <summary>Its good's pipe has nothing to spare.</summary>
    Empty,
    /// <summary>Its good's pipe has no store with room.</summary>
    Full,
}

/// <summary>A map's gas pipes (Framework 0.425.0).</summary>
public sealed class MapComponent_PhobosGasPipes : MapComponent_PhobosPipes
{
    public MapComponent_PhobosGasPipes(Map map) : base(map) { }

    public override PipeKind Kind => PipeKind.Gas;
    protected override PhobosPipedDef? Good(string name) => name == "" ? null : DefDatabase<PhobosGasDef>.GetNamedSilentFail(name);
    protected override bool PortsGiveOnlyTheirOwn => false;
    protected override bool HoldersFillTakers => false;

    protected override void NoteShared(PipeRun run)
    {
        if (Seen.Wants("framework.gas-shared", null, run.Gas)) Seen.Note("framework.gas-shared", null, run.Ports.Count + " ports, " + run.Cells.Count + " pipes", run.Gas);
    }
}

/// <summary>A map's liquid pipes (Framework 0.743.0; docs/development/tank-farm.md, TF3).</summary>
public sealed class MapComponent_PhobosLiquidPipes : MapComponent_PhobosPipes
{
    public MapComponent_PhobosLiquidPipes(Map map) : base(map) { }

    public override PipeKind Kind => PipeKind.Liquid;
    protected override PhobosPipedDef? Good(string name) => name == "" ? null : DefDatabase<PhobosLiquidDef>.GetNamedSilentFail(name);
    protected override bool PortsGiveOnlyTheirOwn => true;
    protected override bool HoldersFillTakers => true;

    protected override void NoteShared(PipeRun run)
    {
        if (Seen.Wants("framework.liquid-shared", null, run.Gas)) Seen.Note("framework.liquid-shared", null, run.Ports.Count + " ports, " + run.Cells.Count + " pipes", run.Gas);
    }
}
