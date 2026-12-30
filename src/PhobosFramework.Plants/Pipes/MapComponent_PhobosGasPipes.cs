using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;
using RimWorld.Planet;

namespace Phobos.Framework.Plants;

/// <summary>
/// A map's pipes of one kind (Framework 0.425.0 for gas, docs/development/chemistry.md, CH2; liquid since 0.743.0, docs/development/tank-farm.md, TF3). Since
/// 0.805.0 each good has pipes of its own (the owner's direction of 20 Dec 2026: "just like the vanilla game in ALL respects", "a pipe for every kind of liquid,
/// every kind of gas"), so the network is a layer for each good: a pipe joins only the pipes and machines of its good, pipes of different goods may cross on one
/// cell and never meet, and nothing is ever refused where it is laid, as nothing is for the game's own conduits. A machine joins each layer it has a store for
/// at every edge; a holder that takes whatever comes joins one layer, the good it holds or, while empty, the first good it meets.
/// <para>Which pieces are joined is worked out again only when one is built or goes, or a machine with ports does; every 250 ticks each run shares what its ports'
/// stores hold (<see cref="PipeRunRule"/>). Nothing of the network is saved: pipes hold nothing, and a run's good is its pipes'. Only whether an older save's pipes
/// under machines were taken up (Framework 0.777.1) is.</para>
/// </summary>
public abstract class MapComponent_PhobosPipes : MapComponent, ISteadyLook
{
    // The network is derived, worked out again after a load at the first look ([Unsaved] below); only oldPipesTakenUp is saved.
    [Unsaved] readonly Dictionary<(PipeCell cell, string good), Building_PhobosGasPipe> laid = new();
    /// <summary>The single pipes of before on this map, which join nothing and are turned into their goods' pipes at the next look (<see cref="TurnOldPipes"/>).</summary>
    [Unsaved] readonly HashSet<Building_PhobosGasPipe> old = new();
    [Unsaved] readonly List<IPipeJoint> machines = new();
    [Unsaved] readonly List<(IPipeJoint machine, PlantPort port)> ports = new();
    [Unsaved] readonly List<PipePort> places = new();
    [Unsaved] readonly List<(ProcessVessel store, PortRole role)> sharing = new();
    [Unsaved] readonly List<IReadOnlyCollection<string>?> sharingOnly = new();
    [Unsaved] readonly List<double> sharingFloors = new();
    /// <summary>Who each sharing store is, by its place in its plant, and what each held before the share, moles, one store after another. Derived, never saved.</summary>
    readonly List<(CompPhobosPlant machine, PlantRun plant, int vessel)> sharingWho = new();
    readonly List<double> sharingBefore = new();
    /// <summary>A store whose goods do not run now gives nothing, though it may still take (TF8: a cold asphalt tank).</summary>
    static readonly IReadOnlyCollection<string> GivesNothing = System.Array.Empty<string>();
    readonly Dictionary<(PipeCell cell, string good), PipeRun> runOf = new();
    /// <summary>The good each holder's store is joined for, by machine and store. Derived, never saved.</summary>
    readonly Dictionary<(IPipeJoint machine, string vessel), string> holderGood = new();
    /// <summary>The cells whose pipes' arms the last build changed, redrawn again at the next so a machine that went leaves no arm behind. Derived.</summary>
    readonly HashSet<PipeCell> facedBefore = new();
    /// <summary>The goods that have pipes laid on this map, found at the last build. Derived, never saved.</summary>
    readonly HashSet<string> layerGoods = new();
    List<PipeRun> runs = new();
    bool dirty;
    /// <summary>
    /// Whether the network is being worked out for the map's drawing: a pipe's picture asks <see cref="Joined"/> as it prints, and at a load that can be the first
    /// look (Framework 0.777.2). Its redraws then wait in the list below for the next frame (UndersideRule rule 5). A moment's state, never saved.
    /// </summary>
    [Unsaved] bool whileDrawing;
    [Unsaved] readonly HashSet<IntVec3> redrawLater = new();

    protected MapComponent_PhobosPipes(Map map) : base(map) { }

    /// <summary>Which pipe this is.</summary>
    public abstract PipeKind Kind { get; }
    /// <summary>A good of this kind, by its defName; null for "".</summary>
    protected abstract PhobosPipedDef? Good(string name);
    /// <summary>The good of this kind a store holds, by what is in it; null for an empty one.</summary>
    protected abstract PhobosPipedDef? HeldIn(ProcessVessel store);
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
    /// <summary>The machine and port at a run's port index, whatever kind of building it is on.</summary>
    protected (IPipeJoint machine, PlantPort port) JointAt(int i) => ports[i];
    /// <summary>The plant and port at a run's port index, on a pipe that joins only plants' stores.</summary>
    protected (CompPhobosPlant machine, PlantPort port) PortAt(int i) => (ports[i].machine.Plant!, ports[i].port);
    /// <summary>The pipe of a good laid on a cell, or null.</summary>
    protected Building_PhobosGasPipe? PipeOn(PipeCell cell, string good) => laid.GetValueOrDefault((cell, good));
    /// <summary>Every pipe of this kind on the map, but the single pipes of before.</summary>
    protected IEnumerable<Building_PhobosGasPipe> Laid => laid.Values;
    /// <summary>Every machine with a port of this kind on the map.</summary>
    protected IReadOnlyList<IPipeJoint> Machines => machines;
    /// <summary>Works the network out if it has changed, for a kind with a look of its own.</summary>
    protected void BuildIfChanged()
    {
        if (dirty) Build();
    }

    /// <summary>The run a good's pipe on a cell is on, for every good laid there.</summary>
    internal IEnumerable<PipeRun> RunsAt(PipeCell cell)
    {
        if (dirty) Build();
        foreach (string good in layerGoods)
        {
            if (runOf.TryGetValue((cell, good), out PipeRun? run)) yield return run;
        }
    }

    /// <summary>The run a pipe is on, or null where it is on none yet.</summary>
    public PipeRun? RunOf(Building_PhobosGasPipe pipe)
    {
        if (dirty) Build();
        return runOf.GetValueOrDefault((Cell(pipe.Position), pipe.GoodName));
    }

    /// <summary>The pipes of a kind on a map.</summary>
    public static MapComponent_PhobosPipes For(Map map, PipeKind kind) => kind switch
    {
        PipeKind.Liquid => map.GetComponent<MapComponent_PhobosLiquidPipes>(),
        PipeKind.Heated => map.GetComponent<MapComponent_PhobosHeatedPipes>(),
        PipeKind.Heat => map.GetComponent<MapComponent_PhobosHeatMains>(),
        _ => map.GetComponent<MapComponent_PhobosGasPipes>(),
    };

    public static PipeCell Cell(IntVec3 cell) => new(cell.x, cell.z);
    static IntVec3 Cell(PipeCell cell) => new(cell.X, 0, cell.Z);

    // ---- What is there ----

    /// <summary>
    /// A pipe comes. One cell holds one piece of a good: where an older save has a pipe and a valve on one cell (Framework 0.775.0; before it the two did not
    /// replace each other), the valve is the one that counts, as it was put there to part the run, whichever the game puts back first at a load.
    /// </summary>
    public void Add(Building_PhobosGasPipe pipe)
    {
        if (pipe.Good == null)
        {
            old.Add(pipe);
            Changed();
            return;
        }
        (PipeCell, string) key = (Cell(pipe.Position), pipe.GoodName);
        if (!(laid.TryGetValue(key, out Building_PhobosGasPipe? here) && here != pipe && here.Spawned
              && UndersideRule.ValveCounts(here is Building_PhobosGasValve, pipe is Building_PhobosGasValve)))
            laid[key] = pipe;
        Changed();
    }

    /// <summary>A pipe goes; another piece of its good on the same cell, from an older save, takes its place.</summary>
    public void Remove(Building_PhobosGasPipe pipe)
    {
        if (old.Remove(pipe))
        {
            Changed();
            return;
        }
        (PipeCell, string) key = (Cell(pipe.Position), pipe.GoodName);
        if (laid.TryGetValue(key, out Building_PhobosGasPipe? here) && here == pipe)
        {
            laid.Remove(key);
            if (pipe.Spawned)
            {
                foreach (Thing other in pipe.Position.GetThingList(pipe.Map))
                {
                    if (other != pipe && other is Building_PhobosGasPipe { Spawned: true } piece && piece.Kind == Kind && piece.GoodName == pipe.GoodName) { laid[key] = piece; break; }
                }
            }
        }
        Changed();
    }

    public void Add(IPipeJoint machine)
    {
        if (!machines.Contains(machine)) machines.Add(machine);
        Changed();
    }

    public void Remove(IPipeJoint machine)
    {
        machines.Remove(machine);
        Changed();
    }

    void Changed()
    {
        dirty = true;
        // Only a map with a pipe or a port takes a turn among the looks.
        if (laid.Count + old.Count + machines.Count > 0) MapRegistry<ISteadyLook>.Add(map, this);
        else MapRegistry<ISteadyLook>.Remove(map, this);
    }

    public override void MapComponentUpdate()
    {
        // The game updates maps only once no long event runs, so the drawing that left these is over (Root_Play.Update).
        RedrawLeftOver();
        // Once a save is playing, never while it loads (UndersideRule, rule 5): the pipes an older save left under machines, then the single pipes of before.
        if (Current.ProgramState == ProgramState.Playing)
        {
            if (!oldPipesTakenUp && machines.Count > 0) TakeUpOldPipes();
            if (old.Count > 0) TurnOldPipes();
        }
        if (dirty) Build();
        if (machines.Count > 0 && map == Find.CurrentMap) DrawSelectedUndersides();
    }

    bool IsHolder(int i) => ports[i].port.Good == null;

    /// <summary>The good a port is joined for: its own, or the one its holder's store was joined for at the last build; null for none.</summary>
    PhobosPipedDef? GoodOf(IPipeJoint machine, PlantPort port) =>
        port.Good ?? (holderGood.TryGetValue((machine, port.vessel), out string? good) ? Good(good) : null);

    void Build()
    {
        dirty = false;
        ports.Clear();
        places.Clear();
        runOf.Clear();
        holderGood.Clear();
        var cellsOf = new Dictionary<string, HashSet<PipeCell>>();
        foreach (KeyValuePair<(PipeCell cell, string good), Building_PhobosGasPipe> piece in laid)
        {
            if (!cellsOf.TryGetValue(piece.Key.good, out HashSet<PipeCell>? cells)) cellsOf[piece.Key.good] = cells = new HashSet<PipeCell>();
            cells.Add(piece.Key.cell);
            piece.Value.Joins(0);
        }
        // A pipe of this kind under a machine with a port on it is no part of any run (Framework 0.775.0): the machine's underside is its own pipe, so one left
        // under it from before machines took up what they stand on (PipeUndersides) counts for nothing; the machine itself passes its goods through (below).
        foreach (IPipeJoint machine in machines)
        {
            if (UndersideRule.PieceBeneathJoins(UndersideHost.Building, machine.PortsOf(Kind).Any())) continue;
            foreach (IntVec3 under in machine.Building.OccupiedRect())
            {
                foreach (HashSet<PipeCell> cells in cellsOf.Values) cells.Remove(Cell(under));
            }
        }
        // The whole underside of each machine is laid with its pipes (Framework 0.760.0, the owner's direction of 17 Dec 2026): each edge cell is a place where it
        // meets a pipe, for each store it has on this kind of pipe, so a pipe of a store's good beside any edge joins that store. Stores that name their good
        // first; then the holders, which choose by what is beside them.
        foreach (IPipeJoint machine in machines)
        {
            foreach (PlantPort port in machine.PortsOf(Kind))
            {
                if (port.Good is { } good) PlaceAtEdges(machine, port, good.defName);
            }
        }
        foreach (IPipeJoint machine in machines)
        {
            foreach (PlantPort port in machine.PortsOf(Kind))
            {
                if (port.Good != null || holderGood.ContainsKey((machine, port.vessel))) continue;
                if (HolderChooses(machine, port, cellsOf) is not { } chosen) continue;
                holderGood[(machine, port.vessel)] = chosen.defName;
                PlaceAtEdges(machine, port, chosen.defName);
            }
        }
        // Each good's layer by itself: its pipes, and the places of the stores joined for it.
        layerGoods.Clear();
        layerGoods.UnionWith(cellsOf.Keys);
        runs = new List<PipeRun>();
        var goods = new HashSet<string>(cellsOf.Keys);
        foreach (PipePort place in places) goods.Add(place.Gas);
        var mine = new List<int>();
        var subset = new List<PipePort>();
        // The machine each place is on, so a run passes through it from side to side (Framework 0.852.1): silos in a row fill from one pipe.
        List<int>? hosts = UndersideRule.PassesThrough(UndersideHost.Building, Kind == PipeKind.Heated) ? new List<int>() : null;
        foreach (string good in goods)
        {
            mine.Clear();
            subset.Clear();
            hosts?.Clear();
            for (int i = 0; i < places.Count; i++)
            {
                if (places[i].Gas != good) continue;
                mine.Add(i);
                subset.Add(places[i]);
                hosts?.Add(ports[i].machine.Building.thingIDNumber);
            }
            HashSet<PipeCell> cells = cellsOf.GetValueOrDefault(good) ?? new HashSet<PipeCell>();
            foreach (PipeRun run in PipeNetRule.Runs(cells, subset, (a, b) => Open(a, b, good), hosts))
            {
                for (int k = 0; k < run.Ports.Count; k++) run.Ports[k] = mine[run.Ports[k]];
                run.Gas = good;
                runs.Add(run);
            }
        }
        // Two machines side by side meet at each pair of edge cells that touch, but are one join, as one pipe between them would be.
        touchingSeen.Clear();
        runs.RemoveAll(OneMoreTouching);
        foreach (PipeRun run in runs)
        {
            // A machine meets a run at each edge cell beside it, so its machines are counted, not its places.
            machineScratch.Clear();
            foreach (int i in run.Ports)
            {
                // Seen in play (Framework 0.760.0): a machine joined to another by a pipe at its edges, once for each kind of machine.
                if (machineScratch.Add(ports[i].machine) && run.Ports.Count > 1 && Seen.Wants("framework.pipe-any-edge", ports[i].machine.Building, ports[i].machine.Building.def.defName))
                    Seen.Note("framework.pipe-any-edge", ports[i].machine.Building, Kind.ToString(), ports[i].machine.Building.def.defName);
                // Seen in play (Framework 0.760.0, its own layer since 0.805.0): an edge of a machine with several goods on this kind of pipe joined the store for
                // the good of the pipe beside it, once for each store.
                if (run.Ports.Count > 1 && Seen.Wants("framework.pipe-edge-store", ports[i].machine.Building, ports[i].port.vessel) && SeveralGoods(ports[i].machine))
                    Seen.Note("framework.pipe-edge-store", ports[i].machine.Building, run.Gas, ports[i].port.vessel);
            }
            // Seen in play (Framework 0.852.1): a run went on through a machine to others past it, once for each kind of machine and good.
            if (run.Through.Count > 0 && machineScratch.Count > 2)
            {
                foreach (IPipeJoint machine in machineScratch)
                {
                    if (run.Through.Contains(machine.Building.thingIDNumber) && Seen.Wants("framework.pipe-through", machine.Building, run.Gas + " " + machine.Building.def.defName))
                        Seen.Note("framework.pipe-through", machine.Building, machineScratch.Count + " machines", run.Gas + " " + machine.Building.def.defName);
                }
            }
            foreach (PipeCell cell in run.Cells)
            {
                runOf[(cell, run.Gas)] = run;
                laid[(cell, run.Gas)].Joins(machineScratch.Count);
            }
            // Seen in play (Framework 0.805.0): a run of one good's own pipe joined machines, beside or across pipes of other goods, once for each good.
            if (run.Cells.Count > 0 && machineScratch.Count > 0 && Seen.Wants("framework.pipe-own-good", null, run.Gas))
                Seen.Note("framework.pipe-own-good", null, run.Cells.Count + " pipes, " + machineScratch.Count + " machines", run.Gas);
        }
        // A machine that came or went changes the arms of the pipes beside it: those it meets now, and those it met before.
        var faced = new HashSet<PipeCell>();
        foreach (PipePort place in places) faced.Add(place.Faces);
        foreach (PipeCell cell in faced.Concat(facedBefore)) Redraw(Cell(cell));
        facedBefore.Clear();
        facedBefore.UnionWith(faced);
        LayUndersides();
    }

    /// <summary>A store meets the pipes of a good at every edge of its machine.</summary>
    void PlaceAtEdges(IPipeJoint machine, PlantPort port, string good)
    {
        foreach ((PipeCell at, PipeCell faces) in EdgesOf(machine.Building.OccupiedRect()))
        {
            ports.Add((machine, port));
            places.Add(new PipePort(at, faces, good));
        }
    }

    /// <summary>
    /// The good a holder's store is joined for (Framework 0.805.0), from the pipes of goods its plant knows beside its edges, and the stores of machines it touches:
    /// what it holds, the narrowest good that covers it, so a tank of kerosene beside a rocket kerosene pipe and a chemfuel pipe takes rocket kerosene; while it is
    /// empty, the first good beside it with something to give, else the first beside it. Never a good its player switched off at its hatch, and never one while it
    /// is being emptied. Null where none is beside it: it then joins nothing.
    /// </summary>
    PhobosPipedDef? HolderChooses(IPipeJoint joint, PlantPort port, Dictionary<string, HashSet<PipeCell>> cellsOf)
    {
        // Only a plant's store is a holder: a valve or a radiator names what it joins.
        if (joint.Plant is not { } machine) return null;
        ProcessVessel? store = machine.Run?.VesselOf(port.vessel);
        bool holds = store != null && PipeNetRule.HoldsAnything(store);
        List<PhobosPipedDef> goods = GoodsMeeting(machine, cellsOf).ToList();
        var beside = new List<PipeGoodBeside>(goods.Count);
        foreach (PhobosPipedDef good in goods)
        {
            bool gives = places.Where((place, i) => place.Gas == good.defName && ports[i].port.role != PortRole.Holds && ports[i].machine != machine).Any();
            beside.Add(new PipeGoodBeside(good.index, good.substances.Count, machine.PipeTakes(good, port.vessel) || machine.OnlyGives(good, port.vessel), store != null && good.Covers(store), gives));
        }
        int chosen = PipeLayerRule.HolderJoins(beside, holds);
        for (int i = 0; i < goods.Count; i++)
        {
            if (i == chosen) continue;
            // Seen in play (Framework 0.746.0): a tank kept a good off by its switch or while being emptied, once for each good.
            if (!beside[i].Takes) { if (Seen.Wants("framework.pipe-refused", machine.Building, goods[i].defName)) Seen.Note("framework.pipe-refused", machine.Building, null, goods[i].defName); }
            // Seen in play (Framework 0.750.0, TF7): a tank holding one liquid stood apart from the pipe of another beside it, so a chemfuel tank never feeds a
            // kerosene pipe, once for each good.
            else if (holds && !beside[i].Covers && Seen.Wants("framework.pipe-holder-apart", machine.Building, goods[i].defName))
                Seen.Note("framework.pipe-holder-apart", machine.Building, null, goods[i].defName);
        }
        return chosen < 0 ? null : goods[chosen];
    }

    /// <summary>Whether a machine has stores for more than one good on this kind of pipe, named or held.</summary>
    bool SeveralGoods(IPipeJoint machine)
    {
        string? first = null;
        foreach (PlantPort port in machine.PortsOf(Kind))
        {
            string good = port.Good?.defName ?? (holderGood.TryGetValue((machine, port.vessel), out string? held) ? held : "");
            if (good == "") continue;
            if (first == null) first = good;
            else if (first != good) return true;
        }
        return false;
    }

    /// <summary>Every good whose pipe lies beside a machine's edges, or whose store on a machine it touches looks back at it, in no set order.</summary>
    IEnumerable<PhobosPipedDef> GoodsMeeting(IPipeJoint machine, Dictionary<string, HashSet<PipeCell>>? cellsOf)
    {
        var seen = new HashSet<string>();
        CellRect rect = machine.Building.OccupiedRect();
        foreach ((PipeCell at, PipeCell faces) in EdgesOf(rect))
        {
            foreach ((PipeCell cell, string good) key in LayersAt(faces, cellsOf))
            {
                if (Meet(at, faces, key.good) && seen.Add(key.good) && Good(key.good) is { } named) yield return named;
            }
        }
        for (int i = 0; i < places.Count; i++)
        {
            if (ports[i].machine == machine || !rect.Contains(Cell(places[i].Faces))) continue;
            if (seen.Add(places[i].Gas) && Good(places[i].Gas) is { } named) yield return named;
        }
    }

    /// <summary>The pieces of every good on a cell, as cell and good: from the cells a build is using, or all that are laid.</summary>
    IEnumerable<(PipeCell, string)> LayersAt(PipeCell cell, Dictionary<string, HashSet<PipeCell>>? cellsOf)
    {
        if (cellsOf != null)
        {
            foreach (KeyValuePair<string, HashSet<PipeCell>> layer in cellsOf)
            {
                if (layer.Value.Contains(cell)) yield return (cell, layer.Key);
            }
            yield break;
        }
        foreach (string good in layerGoods)
        {
            if (laid.ContainsKey((cell, good))) yield return (cell, good);
        }
    }

    /// <summary>Asks the map to redraw a cell's things: now, or at the next frame while the map is drawn (UndersideRule rule 5).</summary>
    void Redraw(IntVec3 cell)
    {
        if (!cell.InBounds(map)) return;
        if (UndersideRule.RedrawsNow(whileDrawing)) map.mapDrawer.MapMeshDirty(cell, MapMeshFlagDefOf.Things);
        else redrawLater.Add(cell);
    }

    /// <summary>The redraws a network worked out while the map was drawn left for now (Framework 0.777.2): only cells on this map.</summary>
    void RedrawLeftOver()
    {
        if (!UndersideRule.RedrawsLeftOver(redrawLater.Count, whileDrawing)) return;
        // Seen in play (Framework 0.777.2): a network worked out while the map was drawn redrew its pipes at the next frame, once for each kind.
        if (Seen.Wants("framework.pipe-redrawn-later", null, Kind.ToString()))
            Seen.Note("framework.pipe-redrawn-later", null, redrawLater.Count + " redraws", Kind.ToString());
        foreach (IntVec3 cell in redrawLater)
        {
            if (cell.InBounds(map)) map.mapDrawer.MapMeshDirty(cell, MapMeshFlagDefOf.Things);
        }
        redrawLater.Clear();
    }

    /// <summary>
    /// The picture of each machine's underside, cell by cell and good by good (Framework 0.763.0; one layer for each good since 0.806.1, the owner's report of
    /// 20 Dec 2026 that a silo's underside showed kerosene on some cells and liquid oxygen on the rest). Each good a machine's stores have on this pipe has its
    /// own underside, in its colour, joined to the machine's own cells and only to that good's pipes and machines at its edges; a store with no good yet has a
    /// bare one. <c>lane</c> places each good's layer across the cell when all of a machine's goods are shown at once. Derived, never saved.
    /// </summary>
    readonly List<(IPipeJoint machine, IntVec3 cell, LinkDirections links, PhobosPipedDef? good, float lane)> undersides = new();

    void LayUndersides()
    {
        undersides.Clear();
        var placed = new HashSet<(PipeCell at, PipeCell faces, string good)>();
        foreach (PipePort place in places) placed.Add((place.At, place.Faces, place.Gas));
        var goods = new List<PhobosPipedDef?>();
        foreach (IPipeJoint machine in machines)
        {
            goods.Clear();
            foreach (PlantPort port in machine.PortsOf(Kind))
            {
                PhobosPipedDef? good = GoodOf(machine, port);
                if (!goods.Contains(good)) goods.Add(good);
            }
            if (goods.Count == 0) continue;
            // The same order wherever the machine is shown: its goods by their heights, a bare store last.
            goods.Sort((a, b) => a == null ? (b == null ? 0 : 1) : b == null ? -1 : a.index.CompareTo(b.index));
            CellRect rect = machine.Building.OccupiedRect();
            for (int g = 0; g < goods.Count; g++)
            {
                PhobosPipedDef? good = goods[g];
                float lane = PipeLayerRule.LaneOffset(g, goods.Count);
                foreach (IntVec3 cell in rect)
                {
                    PipeCell at = Cell(cell);
                    int links = 0;
                    for (int i = 0, bit = 1; i < 4; i++, bit *= 2)
                    {
                        IntVec3 next = cell + GenAdj.CardinalDirections[i];
                        if (rect.Contains(next) || (good != null && next.InBounds(map) && JoinsOut(at, Cell(next), good.defName, placed))) links += bit;
                    }
                    undersides.Add((machine, cell, (LinkDirections)links, good, lane));
                }
            }
        }
    }

    /// <summary>Whether a machine's edge cell joins out to the cell beside it for one good: a pipe of that good there, or a store of it looking back.</summary>
    bool JoinsOut(PipeCell at, PipeCell faces, string good, HashSet<(PipeCell at, PipeCell faces, string good)> placed) =>
        placed.Contains((at, faces, good)) && Meet(at, faces, good) && (laid.ContainsKey((faces, good)) || placed.Contains((faces, at, good)));

    /// <summary>Draws the underside of each selected machine with a port of this kind.</summary>
    void DrawSelectedUndersides()
    {
        List<object> selected = Find.Selector.SelectedObjectsListForReading;
        if (selected.Count == 0) return;
        foreach (object one in selected)
        {
            if (one is not ThingWithComps thing || thing.Map != map || machines.Find(joint => joint.Building == thing) is not { } machine) continue;
            if (dirty) Build();
            // Seen in play (Framework 0.763.0): a selected machine showed the pipe under it, once for each kind of pipe and machine.
            if (Seen.Wants("framework.pipe-underside", thing, Kind.ToString())) Seen.Note("framework.pipe-underside", thing, thing.def.defName, Kind.ToString());
            foreach ((IPipeJoint owner, IntVec3 cell, LinkDirections links, PhobosPipedDef? good, float lane) in undersides)
            {
                if (owner == machine) PipeMarks.DrawUnderside(Kind, cell, links, good, lane);
            }
        }
    }

    [Unsaved] readonly HashSet<IPipeJoint> machineScratch = new();
    [Unsaved] readonly HashSet<(IPipeJoint, string, IPipeJoint, string)> touchingSeen = new();

    /// <summary>The places around a building's cells where it meets a pipe.</summary>
    static IEnumerable<(PipeCell at, PipeCell faces)> EdgesOf(CellRect rect) => PipeNetRule.Edges(rect.minX, rect.minZ, rect.maxX, rect.maxZ);

    /// <summary>Whether a run is a second touching of the same two stores, which are already joined by another.</summary>
    bool OneMoreTouching(PipeRun run)
    {
        if (run.Cells.Count > 0 || run.Ports.Count != 2) return false;
        (IPipeJoint machine, PlantPort port) a = ports[run.Ports[0]], b = ports[run.Ports[1]];
        if (a.machine.Building.thingIDNumber > b.machine.Building.thingIDNumber) (a, b) = (b, a);
        return !touchingSeen.Add((a.machine, a.port.vessel, b.machine, b.port.vessel));
    }

    /// <summary>
    /// The goods of pipes beside a machine that a store of it is not joined to, for its inspect text: one switched off at its hatch, or one it stands apart from
    /// as it holds something else. Pipes of goods its plant does not know are left out: they only pass by.
    /// </summary>
    public IEnumerable<PhobosPipedDef> GoodsBesideNotJoined(CompPhobosPlant machine, PlantPort port)
    {
        if (dirty) Build();
        PhobosPipedDef? joined = GoodOf(machine, port);
        return GoodsMeeting(machine, null).Where(good => good != joined && machine.Knows(good)).ToList();
    }

    Building_PhobosGasValve? ValveAt(PipeCell cell, string good) => laid.GetValueOrDefault((cell, good)) as Building_PhobosGasValve;

    /// <summary>Whether a good can go from one cell to the one beside it: they meet, and neither is a valve of that good that is shut.</summary>
    bool Open(PipeCell a, PipeCell b, string good) => Meet(a, b, good) && ValveAt(a, good)?.Shut != true && ValveAt(b, good)?.Shut != true;

    /// <summary>Whether two cells side by side are joined at all for a good: a valve lies along its pipe and meets nothing at its sides.</summary>
    bool Meet(PipeCell a, PipeCell b, string good) =>
        SameGround(a, b) && ValveAt(a, good)?.LiesAlong(Cell(b)) != false && ValveAt(b, good)?.LiesAlong(Cell(a)) != false;

    /// <summary>A gravship's floor and the ground beside it are never joined, as the game's own conduits are not: the ship would tear the pipe when it left.</summary>
    bool SameGround(PipeCell a, PipeCell b) =>
        !ModsConfig.OdysseyActive || (map.terrainGrid.FoundationAt(Cell(a))?.IsSubstructure ?? false) == (Cell(b).InBounds(map) && (map.terrainGrid.FoundationAt(Cell(b))?.IsSubstructure ?? false));

    /// <summary>
    /// Works the network out for a pipe's picture as it prints (Framework 0.777.2): at the owner's load of 18 Dec 2026 this was the first look, made while the
    /// game was still making the map's drawing sections, and a redraw asked for then went to a section not yet made. What it changes is redrawn at the next frame.
    /// </summary>
    void BuildWhileDrawing()
    {
        whileDrawing = true;
        try { Build(); }
        finally { whileDrawing = false; }
    }

    /// <summary>Whether the pipe of a good on a cell has an arm towards the cell beside it. A pipe's picture asks it as it prints, so it may work the network out while drawing.</summary>
    public bool Joined(IntVec3 from, IntVec3 to, string good)
    {
        PipeCell a = Cell(from), b = Cell(to);
        if (good == "" || !to.InBounds(map) || !Meet(a, b, good)) return false;
        if (laid.ContainsKey((b, good))) return true;
        if (dirty) BuildWhileDrawing();
        for (int i = 0; i < places.Count; i++)
        {
            if (places[i].At == b && places[i].Faces == a && places[i].Gas == good) return true;
        }
        return false;
    }

    /// <summary>The piece of a good on a cell, or null.</summary>
    public Building_PhobosGasPipe? PieceAt(IntVec3 cell, string good) => laid.GetValueOrDefault((Cell(cell), good));

    /// <summary>The machine standing on a cell whose underside is laid with this kind of pipe, or null (Framework 0.775.0).</summary>
    public IPipeJoint? MachineOver(IntVec3 cell)
    {
        foreach (IPipeJoint machine in machines)
        {
            if (machine.Building.OccupiedRect().Contains(cell) && machine.PortsOf(Kind).Any()) return machine;
        }
        return null;
    }

    // ---- What flows ----

    public virtual void SteadyLook()
    {
        if (dirty) Build();
        BeforeSharing();
        foreach (PipeRun run in runs)
        {
            if (run.Ports.Count < 2 || !Moves(run)) continue;
            sharing.Clear();
            sharingOnly.Clear();
            sharingFloors.Clear();
            sharingWho.Clear();
            sharingBefore.Clear();
            IReadOnlyCollection<string>? runGood = Good(run.Gas)?.substances;
            CompPhobosPlant? fed = null;
            double fedBefore = 0;
            // A bulk store on a gas pipe (a cold sphere of ammonia, Framework 0.858.0) fills the machines on it, as a tank does on the liquid pipe.
            bool fills = HoldersFillTakers || HasBulkStore(run);
            foreach (int i in run.Ports)
            {
                if (ports[i].machine.Plant is not { Run: { } plant } machine) continue;
                PlantPort port = ports[i].port;
                // A machine's store being emptied out takes nothing from its pipe (Framework 0.871.0): a launch silo whose fuel is unloaded.
                if (port.role == PortRole.Takes && machine.Emptying(port.vessel)) continue;
                // A holder now kept for another good only gives what it still holds of this one (Framework 0.858.0), so its pipe can empty it.
                PortRole role = port.role == PortRole.Holds && Good(run.Gas) is { } carried && machine.OnlyGives(carried, port.vessel) ? PortRole.Gives : port.role;
                (ProcessVessel store, PortRole role) end = (plant.VesselOf(port.vessel), role);
                // A holder joined to one run at two of its sides is still one holder.
                if (sharing.Contains(end)) continue;
                sharing.Add(end);
                // A liquid giver sends its own good, and a liquid holder only the run's (TF7): a tank of rocket kerosene with dregs of another cut keeps them.
                // A store whose goods do not run now (a cold asphalt tank, Framework 0.758.0) gives nothing to its pipe, as its hatch gives nothing; it may still take.
                sharingOnly.Add(machine.NotFlowing(port.vessel) != null ? GivesNothing
                    : !PortsGiveOnlyTheirOwn ? null : port.role == PortRole.Gives ? port.Good?.substances : port.role == PortRole.Holds ? runGood : null);
                sharingWho.Add((machine, plant, plant.Spec.Vessel(port.vessel)));
                sharingBefore.AddRange(end.store.Moles);
                sharingFloors.Add(fills && port.role == PortRole.Holds ? machine.PipeFloor(port.vessel) : 0);
                if (fills && port.role == PortRole.Takes)
                {
                    fed ??= machine;
                    fedBefore += end.store.AllMoles();
                }
            }
            if (PipeRunRule.Share(sharing, sharingOnly, sharingFloors, fills) <= 0) continue;
            foreach (int i in run.Ports) ports[i].machine.Plant?.Run?.Touch();
            // What each store gave or took goes in its plant's book (Framework 0.1025.0, HM332): the pipes themselves remember nothing.
            System.ReadOnlySpan<double> before = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(sharingBefore);
            foreach ((CompPhobosPlant machine, PlantRun plant, int vessel) in sharingWho)
            {
                int substances = plant.Spec.substances.Count;
                double gained = plant.Passed(vessel, before[..substances], new Passage(StreamRoute.Pipe, run.Gas));
                before = before[substances..];
                if (gained > 0 && TellsArrivals) Arrived(machine, plant.Spec.vessels[vessel].key, gained, run);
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
        foreach (IPipeJoint machine in machines)
        {
            if (machine.Plant?.HeldChanged(Kind) == true) Changed();
        }
    }

    /// <summary>Whether a bulk store is on a run (<see cref="PlantPort.bulk"/>).</summary>
    bool HasBulkStore(PipeRun run)
    {
        foreach (int i in run.Ports)
        {
            if (ports[i].port.bulk) return true;
        }
        return false;
    }

    /// <summary>What a holder is for has changed, or a valve was turned.</summary>
    public void GasChanged() => Changed();

    /// <summary>Whether a machine's port is joined to another store, by a pipe or straight. A pipe that meets it at two of its own edges and nothing else is no join.</summary>
    public virtual bool IsJoined(IPipeJoint machine, PlantPort port)
    {
        if (dirty) Build();
        foreach (PipeRun run in runs)
        {
            bool mine = false, another = false;
            foreach (int i in run.Ports)
            {
                if (ports[i].machine == machine && ports[i].port == port) mine = true;
                else another = true;
                if (mine && another) return true;
            }
        }
        return false;
    }

    /// <summary>Every run that joins two plants or more, with its good and each store on it once: the lines of the flow sheet (Framework 0.1026.0, HM334).</summary>
    public virtual IEnumerable<(PhobosPipedDef good, List<(CompPhobosPlant machine, PlantPort port)> stores)> Joins()
    {
        if (dirty) Build();
        foreach (PipeRun run in runs)
        {
            if (run.Ports.Count < 2 || Good(run.Gas) is not { } good) continue;
            List<(CompPhobosPlant machine, PlantPort port)> stores = run.Ports.Where(i => ports[i].machine.Plant != null).Select(i => (ports[i].machine.Plant!, ports[i].port)).Distinct().ToList();
            if (stores.Count > 1 && stores.Exists(store => store.machine != stores[0].machine)) yield return (good, stores);
        }
    }

    // ---- A parked vehicle's tank (Framework 0.777.0; the owner's card pu-vehicles-our-pipes, docs/development/pipe-undersides.md, slice 2) ----

    /// <summary>
    /// The runs of a good a vehicle's footprint meets: a pipe beneath it, which stays the player's and part of its run (UndersideRule, rule 6), or one beside any of
    /// its edge cells (rule 1). The vehicle meets each run, but joins no two runs into one through itself: it is a tank on a hose, not a length of pipe.
    /// </summary>
    void RunsMeeting(CellRect footprint, string good, List<PipeRun> found)
    {
        if (UndersideRule.PieceBeneathJoins(UndersideHost.Vehicle, hostOwnsNetwork: false))
        {
            foreach (IntVec3 cell in footprint)
            {
                if (runOf.TryGetValue((Cell(cell), good), out PipeRun? run) && !found.Contains(run)) found.Add(run);
            }
        }
        foreach ((PipeCell at, PipeCell faces) in EdgesOf(footprint))
        {
            if (Meet(at, faces, good) && runOf.TryGetValue((faces, good), out PipeRun? run) && !found.Contains(run)) found.Add(run);
        }
    }

    /// <summary>
    /// What a vehicle's tank meets on our pipes for a good, before anything moves: <see cref="VehiclePipeMeet.NoPipe"/> where no pipe of this kind meets its
    /// footprint, <see cref="VehiclePipeMeet.OtherGood"/> (with a good named) where only pipes of other goods do, and otherwise the runs of its good.
    /// </summary>
    VehiclePipeMeet RunsOfGood(CellRect footprint, PhobosPipedDef good, List<PipeRun> runsOfGood, out PhobosPipedDef? other)
    {
        if (dirty) Build();
        other = null;
        var met = new List<PipeRun>();
        bool metOwn = false;
        foreach (string layer in laid.Keys.Select(key => key.good).Concat(places.Select(place => place.Gas)).Distinct().ToList())
        {
            met.Clear();
            RunsMeeting(footprint, layer, met);
            if (met.Count == 0) continue;
            if (layer != good.defName)
            {
                other ??= Good(layer);
                continue;
            }
            metOwn = true;
            runsOfGood.AddRange(met.Where(Moves));
        }
        // Its good's pipe that moves nothing now (a heated line set solid) has nothing to spare.
        if (runsOfGood.Count > 0) return VehiclePipeMeet.Moved;
        return metOwn ? VehiclePipeMeet.Empty : other != null ? VehiclePipeMeet.OtherGood : VehiclePipeMeet.NoPipe;
    }

    /// <summary>
    /// Takes up to <paramref name="kilograms"/> of a good for a parked vehicle's tank from the stores on the runs its footprint meets: givers and holders, each
    /// above its floor, never one whose goods do not run now. Returns the kilograms taken, and what stood in the way where none were.
    /// </summary>
    public double TakeForVehicle(Thing vehicle, CellRect footprint, PhobosPipedDef good, double kilograms, out VehiclePipeMeet meet, out PhobosPipedDef? other)
    {
        var mine = new List<PipeRun>();
        meet = RunsOfGood(footprint, good, mine, out other);
        if (meet != VehiclePipeMeet.Moved) return 0;
        var stores = new List<ProcessVessel>();
        var floors = new List<double>();
        var touched = new List<CompPhobosPlant>();
        foreach (PipeRun run in mine)
        {
            foreach (int i in run.Ports)
            {
                (CompPhobosPlant machine, PlantPort port) = PortAt(i);
                if (port.role == PortRole.Takes || machine.Run is not { } plant || machine.NotFlowing(port.vessel) != null) continue;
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
        meet = RunsOfGood(footprint, good, mine, out other);
        if (meet == VehiclePipeMeet.Empty) meet = VehiclePipeMeet.Full;
        if (meet != VehiclePipeMeet.Moved) return 0;
        IReadOnlyList<(string substance, double share)> mixture = PipeDrawRule.MixtureOf(good.substances, good.Mixture);
        var stores = new List<ProcessVessel>();
        var touched = new List<CompPhobosPlant>();
        foreach (PipeRun run in mine)
        {
            foreach (int i in run.Ports)
            {
                (CompPhobosPlant machine, PlantPort port) = PortAt(i);
                if (port.role == PortRole.Gives || machine.Run is not { } plant) continue;
                // A store being emptied out takes nothing in, whichever kind of port it has (Framework 0.871.0).
                if (port.role == PortRole.Holds ? !machine.PipeTakes(good, port.vessel) : port.Good != good || machine.Emptying(port.vessel)) continue;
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
        foreach (IPipeJoint machine in machines.ToList())
        {
            if (!machine.Building.Spawned || !UndersideRule.TakesUpOldPiece(UndersideHost.Building, PipeUndersides.Owns(machine.Building.def, Kind), done)) continue;
            int before = count;
            foreach (IntVec3 cell in machine.Building.OccupiedRect())
            {
                if (!cell.InBounds(map)) continue;
                here.Clear();
                here.AddRange(cell.GetThingList(map));
                foreach (Thing thing in here)
                {
                    if (thing is not Building_PhobosGasPipe { Spawned: true } pipe || pipe.Kind != Kind) continue;
                    // The game's own refund for taking it apart, left beside the machine rather than under it.
                    GenLeaving.DoLeavingsFor(pipe, map, DestroyMode.Deconstruct, CellRect.SingleCell(Beside(machine.Building)));
                    pipe.Destroy(DestroyMode.Vanish);
                    count++;
                }
            }
            if (count > before) where.Add(machine.Building);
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

    // ---- The single pipes of before (Framework 0.805.0; the owner's choice of 20 Dec 2026: "Turn into the right pipe") ----

    /// <summary>Whether a valve wants turning, which the game's switch keeps to itself.</summary>
    static readonly AccessTools.FieldRef<CompFlickable, bool> WantsOn = AccessTools.FieldRefAccess<CompFlickable, bool>("wantSwitchOn");

    /// <summary>
    /// Turns each single pipe of before into the pipe of what it carried, as soon as the save plays (the owner's choice of 20 Dec 2026, "Turn into the right
    /// pipe"): each run of them, as it joined before (a valve along its pipe, a shut one parting it), carried the good its machines named, or, where none named
    /// one, the good its holders held. A run of one good becomes that good's pipes, valves and pipes under the floor, each as worn as it was and each valve
    /// turned as it was. A run that carried nothing, or two goods at once, so that nothing flowed, is taken up instead, its steel left where it lay. One
    /// message says how many of each. A piece built later from an old plan is turned at the next look, the same way.
    /// </summary>
    void TurnOldPipes()
    {
        List<Building_PhobosGasPipe> pieces = old.Where(piece => piece.Spawned && piece.Map == map).ToList();
        old.Clear();
        if (pieces.Count == 0) return;
        var onCell = new Dictionary<PipeCell, Building_PhobosGasPipe>();
        foreach (Building_PhobosGasPipe piece in pieces)
        {
            // A valve and a pipe on one cell, from an older save: the valve counts, as it did.
            PipeCell cell = Cell(piece.Position);
            if (!onCell.TryGetValue(cell, out Building_PhobosGasPipe? there) || UndersideRule.ValveCounts(there is Building_PhobosGasValve, piece is Building_PhobosGasValve)) onCell[cell] = piece;
        }
        bool Passes(PipeCell a, PipeCell b) => OldOpen(onCell.GetValueOrDefault(a), b) && OldOpen(onCell.GetValueOrDefault(b), a);
        (List<List<PipeCell>> groups, _) = CellGroupsRule.Groups(new HashSet<PipeCell>(onCell.Keys), Passes);
        int turned = 0, takenUp = 0;
        var where = new List<GlobalTargetInfo>();
        foreach (List<PipeCell> group in groups)
        {
            PhobosPipedDef? good = OldRunsGood(group);
            foreach (PipeCell cell in group)
            {
                foreach (Building_PhobosGasPipe piece in pieces.Where(each => each.Spawned && Cell(each.Position) == cell).ToList())
                {
                    if (good != null && PieceFor(good, piece) is { } becomes)
                    {
                        Turn(piece, becomes);
                        turned++;
                    }
                    else
                    {
                        where.Add(new GlobalTargetInfo(piece.Position, map));
                        GenLeaving.DoLeavingsFor(piece, map, DestroyMode.Deconstruct, CellRect.SingleCell(piece.Position));
                        piece.Destroy(DestroyMode.Vanish);
                        takenUp++;
                    }
                }
            }
        }
        // Seen in play (Framework 0.805.0): an older save's single pipes turned into their goods' pipes, once for each kind.
        if (Seen.Wants("framework.pipe-old-turned", null, Kind.ToString()))
            Seen.Note("framework.pipe-old-turned", null, turned + " turned, " + takenUp + " taken up", Kind.ToString());
        if (turned + takenUp == 0) return;
        Messages.Message("PhobosPipe_OldPipesTurned".Translate(turned.Named("TURNED"), takenUp.Named("TAKEN")), new LookTargets(where), MessageTypeDefOf.NeutralEvent, false);
    }

    /// <summary>Whether a single pipe of before let what it carried through to the cell beside it: a pipe always, a valve only along itself and while open.</summary>
    static bool OldOpen(Building_PhobosGasPipe? piece, PipeCell towards) =>
        piece is not Building_PhobosGasValve valve || (!valve.Shut && valve.LiesAlong(Cell(towards)));

    /// <summary>
    /// The one good a run of single pipes of before carried: the good the stores beside it named, or, where none did, the good its holders held. Null for a run
    /// that carried nothing, or met two goods, so nothing flowed along it.
    /// </summary>
    PhobosPipedDef? OldRunsGood(List<PipeCell> group)
    {
        var cells = new HashSet<PipeCell>(group);
        var named = new HashSet<PhobosPipedDef>();
        var held = new HashSet<PhobosPipedDef>();
        foreach (IPipeJoint machine in machines)
        {
            if (!EdgesOf(machine.Building.OccupiedRect()).Any(edge => cells.Contains(edge.faces))) continue;
            foreach (PlantPort port in machine.PortsOf(Kind))
            {
                if (port.Good is { } good) named.Add(good);
                else if (machine.Plant?.Run?.VesselOf(port.vessel) is { } store && HeldIn(store) is { } holds) held.Add(holds);
            }
        }
        return PipeLayerRule.OldRunCarried(named, held);
    }

    /// <summary>The piece of a good's own that a single piece of before becomes: its pipe, its pipe under the floor, or its valve. Null where the good has none.</summary>
    static ThingDef? PieceFor(PhobosPipedDef good, Building_PhobosGasPipe piece)
    {
        bool valve = piece is Building_PhobosGasValve, under = piece.UnderFloor;
        return DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(def =>
            PhobosPipeCarries.Of(def) == good && def.thingClass != null && typeof(Building_PhobosGasValve).IsAssignableFrom(def.thingClass) == valve
            && (def.drawerType == DrawerType.None) == under);
    }

    /// <summary>One piece of before becomes its good's: on the same cell, turned the same way, as worn, and, for a valve, set as it was.</summary>
    void Turn(Building_PhobosGasPipe piece, ThingDef becomes)
    {
        IntVec3 cell = piece.Position;
        Rot4 rotation = piece.Rotation;
        Faction? faction = piece.Faction;
        float worn = piece.MaxHitPoints > 0 ? (float)piece.HitPoints / piece.MaxHitPoints : 1f;
        CompFlickable? lever = piece.GetComp<CompFlickable>();
        bool? on = lever?.SwitchIsOn, wants = lever == null ? null : WantsOn(lever);
        piece.Destroy(DestroyMode.Vanish);
        Thing made = ThingMaker.MakeThing(becomes);
        if (faction != null) made.SetFaction(faction);
        made.HitPoints = System.Math.Max(1, (int)System.Math.Round(worn * made.MaxHitPoints));
        if (made.TryGetComp<CompFlickable>() is { } turned && on != null)
        {
            turned.SwitchIsOn = on.Value;
            WantsOn(turned) = wants ?? on.Value;
        }
        GenSpawn.Spawn(made, cell, map, rotation, WipeMode.Vanish);
    }

    // ---- What is shown while pipes or machines are placed ----

    /// <summary>
    /// Shows every pipe of this kind, buried or not, and the pipe under every machine with a port of this kind (Framework 0.763.0). Call on a frame while
    /// something that joins pipes is being placed. With <paramref name="only"/>, the pipe of one good being laid (Framework 0.806.1), only that good's layer is
    /// shown, each underside in the middle of its cells where the pipe being laid will meet it; without, every good, side by side under each machine.
    /// </summary>
    public void DrawWhilePlacing(PhobosPipedDef? only = null)
    {
        if (dirty) Build();
        CellRect view = Find.CameraDriver.CurrentViewRect;
        foreach (Building_PhobosGasPipe pipe in laid.Values)
        {
            // Every pipe, over whatever stands on it, as the game shows its conduits (Framework 0.915.0; before it, only what lay under floors). A valve stands
            // in the open and has a picture of its own.
            if (pipe is Building_PhobosGasValve || (only != null && pipe.Good != only) || !view.Contains(pipe.Position)) continue;
            if (pipe.UnderFloor && Seen.Wants("framework.hidden-shown", pipe)) Seen.Note("framework.hidden-shown", pipe, pipe.def.defName, "pipe");
            PipeMarks.DrawLaid(pipe);
        }
        foreach ((IPipeJoint _, IntVec3 cell, LinkDirections links, PhobosPipedDef? good, float lane) in undersides)
        {
            // A store with no good yet may join the pipe being laid, so its bare underside shows too.
            if (only != null && good != only && good != null) continue;
            if (view.Contains(cell)) PipeMarks.DrawUnderside(Kind, cell, links, good, only == null ? lane : 0f);
        }
    }
}

/// <summary>A map's gas pipes (Framework 0.425.0).</summary>
public sealed class MapComponent_PhobosGasPipes : MapComponent_PhobosPipes
{
    public MapComponent_PhobosGasPipes(Map map) : base(map) { }

    public override PipeKind Kind => PipeKind.Gas;
    protected override PhobosPipedDef? Good(string name) => name == "" ? null : DefDatabase<PhobosGasDef>.GetNamedSilentFail(name);
    protected override PhobosPipedDef? HeldIn(ProcessVessel store) => PhobosGasDef.Of(store);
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
    protected override PhobosPipedDef? Good(string name) => name == "" ? null : DefDatabase<PhobosLiquidDef>.GetNamedSilentFail(name) is { heated: false } good ? good : null;
    protected override PhobosPipedDef? HeldIn(ProcessVessel store) => PhobosLiquidDef.Of(store) is { heated: false } good ? good : null;
    protected override bool PortsGiveOnlyTheirOwn => true;
    protected override bool HoldersFillTakers => true;

    protected override void NoteShared(PipeRun run)
    {
        if (Seen.Wants("framework.liquid-shared", null, run.Gas)) Seen.Note("framework.liquid-shared", null, run.Ports.Count + " ports, " + run.Cells.Count + " pipes", run.Gas);
    }
}
