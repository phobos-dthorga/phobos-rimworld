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
/// (<see cref="PipeRunRule"/>). Nothing is saved: pipes hold nothing, and a run's good is its ports'. The gas pipes and the liquid pipes are two of these, and never
/// join, so a pipe of one may cross a pipe of the other.
/// </summary>
public abstract class MapComponent_PhobosPipes : MapComponent, ISteadyLook
{
    readonly Dictionary<PipeCell, Building_PhobosGasPipe> laid = new();
    readonly List<CompPhobosPlant> machines = new();
    readonly List<(CompPhobosPlant machine, PlantPort port)> ports = new();
    readonly List<PipePort> places = new();
    readonly List<(ProcessVessel store, PortRole role)> sharing = new();
    readonly List<IReadOnlyCollection<string>?> sharingOnly = new();
    readonly List<double> sharingFloors = new();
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

    public void Add(Building_PhobosGasPipe pipe)
    {
        laid[Cell(pipe.Position)] = pipe;
        Changed();
    }

    public void Remove(Building_PhobosGasPipe pipe)
    {
        if (laid.TryGetValue(Cell(pipe.Position), out Building_PhobosGasPipe? here) && here == pipe) laid.Remove(Cell(pipe.Position));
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
        if (dirty) Build();
    }

    bool IsHolder(int i) => ports[i].port.Good == null;

    void Build()
    {
        dirty = false;
        ports.Clear();
        places.Clear();
        runOf.Clear();
        foreach (CompPhobosPlant machine in machines)
        {
            foreach (PlantPort port in machine.PortsOf(Kind))
            {
                ports.Add((machine, port));
                places.Add(PlaceOf(port, machine.parent.Position, machine.parent.Rotation, machine.GoodAt(port)));
            }
        }
        var cells = new HashSet<PipeCell>(laid.Keys);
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
        foreach (PipeRun run in runs)
        {
            // A holder whose plant does not know the run's good is not joined to it, so nothing of it is lost (a fuel tank and liquid oxygen); nor is one whose
            // player switched that good off at its hatch, or is emptying it (Framework 0.746.0).
            run.Ports.RemoveAll(refused.Contains);
            if (Good(run.Gas) is { } good) run.Ports.RemoveAll(i => IsHolder(i) && !ports[i].machine.PipeTakes(good, ports[i].port.vessel));
            PhobosPipedDef? carried = Good(run.Gas), clash = Good(run.Clash);
            foreach (PipeCell cell in run.Cells)
            {
                runOf[cell] = run;
                laid[cell].Carry(carried, clash, run.Ports.Count);
            }
        }
        // A machine that came or went changes the arms of the pipes at its ports, whatever their good.
        foreach (PipePort place in places)
        {
            if (laid.ContainsKey(place.Faces)) map.mapDrawer.MapMeshDirty(Cell(place.Faces), MapMeshFlagDefOf.Things);
        }
        // And a pipe that came or went changes the leg of the machine it meets.
        foreach (CompPhobosPlant machine in machines)
        {
            if (machine.PortsOf(Kind).Any(port => port.HasLeg)) machine.parent.DirtyMapMesh(map);
        }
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
        PipePort place = PlaceOf(port, machine.parent.Position, machine.parent.Rotation, port.Good);
        return Meet(place.At, place.Faces) && runOf.TryGetValue(place.Faces, out PipeRun? run) ? Good(run.Gas) : null;
    }

    /// <summary>Whether what a holder's store holds is all of this good.</summary>
    bool Holds(int i, string good) => Good(good) is { } named && ports[i].machine.Run is { } plant && named.Covers(plant.VesselOf(ports[i].port.vessel));

    static PipePort PlaceOf(PlantPort port, IntVec3 middle, Rot4 rotation, PhobosPipedDef? good)
    {
        IntVec3 at = port.At(middle, rotation);
        return new PipePort(Cell(at), Cell(at + port.Side(rotation).FacingCell), good?.defName ?? "");
    }

    Building_PhobosGasValve? ValveAt(PipeCell cell) => laid.GetValueOrDefault(cell) as Building_PhobosGasValve;

    /// <summary>Whether a good can go from one cell to the one beside it: they meet, and neither is a valve that is shut.</summary>
    bool Open(PipeCell a, PipeCell b) => Meet(a, b) && ValveAt(a)?.Shut != true && ValveAt(b)?.Shut != true;

    /// <summary>Whether two cells side by side are joined at all: a valve lies along its pipe and meets nothing at its sides.</summary>
    bool Meet(PipeCell a, PipeCell b) => SameGround(a, b) && ValveAt(a)?.LiesAlong(Cell(b)) != false && ValveAt(b)?.LiesAlong(Cell(a)) != false;

    /// <summary>A gravship's floor and the ground beside it are never joined, as the game's own conduits are not: the ship would tear the pipe when it left.</summary>
    bool SameGround(PipeCell a, PipeCell b) =>
        !ModsConfig.OdysseyActive || (map.terrainGrid.FoundationAt(Cell(a))?.IsSubstructure ?? false) == (Cell(b).InBounds(map) && (map.terrainGrid.FoundationAt(Cell(b))?.IsSubstructure ?? false));

    /// <summary>Whether the pipe on a cell has an arm towards the cell beside it.</summary>
    public bool Joined(IntVec3 from, IntVec3 to)
    {
        PipeCell a = Cell(from), b = Cell(to);
        if (!to.InBounds(map) || !Meet(a, b)) return false;
        if (laid.ContainsKey(b)) return true;
        if (dirty) Build();
        for (int i = 0; i < places.Count; i++)
        {
            // A port with a leg of its own meets the pipe at the pipe's middle.
            if (places[i].At == b && places[i].Faces == a && !ports[i].port.HasLeg) return true;
        }
        return false;
    }

    /// <summary>The pipe a machine's port meets, or null.</summary>
    public Building_PhobosGasPipe? PipeAt(PlantPort port, IntVec3 middle, Rot4 rotation)
    {
        PipePort place = PlaceOf(port, middle, rotation, port.Good);
        return Meet(place.At, place.Faces) ? laid.GetValueOrDefault(place.Faces) : null;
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

    /// <summary>Whether a machine may stand here: its ports never meet a pipe of another good, a holder finds one good at all its ports, and one it knows.</summary>
    public AcceptanceReport MayPlace(PhobosPlantDef def, IntVec3 middle, Rot4 rotation)
    {
        if (dirty) Build();
        var held = new List<string>();
        foreach (PlantPort port in def.ports.Where(port => port.Kind == Kind))
        {
            PipePort place = PlaceOf(port, middle, rotation, port.Good);
            if (port.Good == null && runOf.TryGetValue(place.Faces, out PipeRun? beside)) held.Add(beside.Gas);
            if (runOf.TryGetValue(place.Faces, out PipeRun? run) && Named(PipeNetRule.WouldClash(new[] { place.Gas, run.Gas })) is { } clash) return Report(clash);
            for (int i = 0; i < places.Count; i++)
            {
                PipePort other = places[i];
                if (other.At != place.Faces || other.Faces != place.At) continue;
                if (Named(PipeNetRule.WouldClash(new[] { place.Gas, other.Gas })) is { } meeting) return Report(meeting);
                if (port.Good == null) held.Add(other.Gas);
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

    // ---- What is shown while pipes or machines are placed ----

    /// <summary>Marks every port of this kind on the map, and shows the pipes that lie under floors. Call on a frame while something that joins pipes is being placed.</summary>
    public void DrawWhilePlacing()
    {
        CellRect view = Find.CameraDriver.CurrentViewRect;
        foreach ((CompPhobosPlant machine, PlantPort port) in ports)
        {
            if (machine.parent.Spawned && view.Contains(machine.parent.Position)) PipeMarks.Draw(port, machine.parent.Position, machine.parent.Rotation, machine.GoodAt(port));
        }
        foreach (Building_PhobosGasPipe pipe in laid.Values)
        {
            if (pipe.UnderFloor && view.Contains(pipe.Position)) PipeMarks.DrawHidden(pipe);
        }
    }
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
