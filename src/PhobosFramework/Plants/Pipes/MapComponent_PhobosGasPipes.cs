using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A map's gas pipes (Framework 0.425.0; docs/development/chemistry.md, CH2). Which pieces are joined is worked out again only when one is built or goes, or a machine with
/// ports does; every 250 ticks each run shares what its ports' stores hold (<see cref="PipeRunRule"/>). Nothing is saved: pipes hold nothing, and a run's gas is its ports'.
/// </summary>
public sealed class MapComponent_PhobosGasPipes : MapComponent, ISteadyLook
{
    readonly Dictionary<PipeCell, Building_PhobosGasPipe> laid = new();
    readonly List<CompPhobosPlant> machines = new();
    readonly List<(CompPhobosPlant machine, PlantPort port)> ports = new();
    readonly List<PipePort> places = new();
    readonly List<(ProcessVessel store, PortRole role)> sharing = new();
    readonly Dictionary<PipeCell, PipeRun> runOf = new();
    List<PipeRun> runs = new();
    bool dirty;

    public MapComponent_PhobosGasPipes(Map map) : base(map) { }

    public static PipeCell Cell(IntVec3 cell) => new(cell.x, cell.z);
    static IntVec3 Cell(PipeCell cell) => new(cell.X, 0, cell.Z);
    static PhobosGasDef? Gas(string name) => name == "" ? null : DefDatabase<PhobosGasDef>.GetNamedSilentFail(name);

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

    void Build()
    {
        dirty = false;
        ports.Clear();
        places.Clear();
        runOf.Clear();
        foreach (CompPhobosPlant machine in machines)
        {
            foreach (PlantPort port in machine.Ports)
            {
                ports.Add((machine, port));
                places.Add(PlaceOf(port, machine.parent.Position, machine.parent.Rotation, machine.GasAt(port)));
            }
        }
        var cells = new HashSet<PipeCell>(laid.Keys);
        do runs = PipeNetRule.Runs(cells, places, Open); while (EmptyHoldersTakeTheirRunsGas());
        foreach (PipeRun run in runs)
        {
            PhobosGasDef? gas = Gas(run.Gas), clash = Gas(run.Clash);
            foreach (PipeCell cell in run.Cells)
            {
                runOf[cell] = run;
                laid[cell].Carry(gas, clash, run.Ports.Count);
            }
        }
        // A machine that came or went changes the arms of the pipes at its ports, whatever their gas.
        foreach (PipePort place in places)
        {
            if (laid.ContainsKey(place.Faces)) map.mapDrawer.MapMeshDirty(Cell(place.Faces), MapMeshFlagDefOf.Things);
        }
        // And a pipe that came or went changes the leg of the machine it meets.
        foreach (CompPhobosPlant machine in machines)
        {
            if (machine.Ports.Any(port => port.HasLeg)) machine.parent.DirtyMapMesh(map);
        }
    }

    /// <summary>An empty holder stands between the runs at its ports, so the first gas that comes to one of them is the gas of them all: no second can be laid to its other side.</summary>
    bool EmptyHoldersTakeTheirRunsGas()
    {
        bool changed = false;
        foreach (PipeRun run in runs)
        {
            if (run.Gas == "") continue;
            foreach (int i in run.Ports)
            {
                if (places[i].Gas != "") continue;
                for (int j = 0; j < ports.Count; j++)
                {
                    if (ports[j].machine != ports[i].machine || ports[j].port.vessel != ports[i].port.vessel || places[j].Gas != "") continue;
                    places[j] = places[j] with { Gas = run.Gas };
                    changed = true;
                }
            }
        }
        return changed;
    }

    static PipePort PlaceOf(PlantPort port, IntVec3 middle, Rot4 rotation, PhobosGasDef? gas)
    {
        IntVec3 at = port.At(middle, rotation);
        return new PipePort(Cell(at), Cell(at + port.Side(rotation).FacingCell), gas?.defName ?? "");
    }

    Building_PhobosGasValve? ValveAt(PipeCell cell) => laid.GetValueOrDefault(cell) as Building_PhobosGasValve;

    /// <summary>Whether gas can go from one cell to the one beside it: they meet, and neither is a valve that is shut.</summary>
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
        PipePort place = PlaceOf(port, middle, rotation, port.gas);
        return Meet(place.At, place.Faces) ? laid.GetValueOrDefault(place.Faces) : null;
    }

    // ---- Where a new piece may go ----

    /// <summary>The two gases a pipe here would bring together, or null.</summary>
    /// <param name="valve">How a valve would be turned, if it is one: it brings together only what lies at its ends.</param>
    public (PhobosGasDef one, PhobosGasDef other)? ClashAt(IntVec3 cell, Rot4? valve = null)
    {
        if (dirty) Build();
        PipeCell here = Cell(cell);
        var gases = new List<string>();
        bool Ends(PipeCell there) => valve is not { } turned || Building_PhobosGasValve.LiesAlong(turned, cell, Cell(there));
        for (int side = 0; side < 4; side++)
        {
            if (!Ends(here.Beside(side))) continue;
            if (runOf.TryGetValue(here.Beside(side), out PipeRun? run) && Open(here, here.Beside(side))) gases.Add(run.Gas);
        }
        foreach (PipePort place in places)
        {
            if (place.Faces == here && Ends(place.At)) gases.Add(place.Gas);
        }
        return Named(PipeNetRule.WouldClash(gases));
    }

    /// <summary>The two gases a machine here would bring together at one of its ports, or null.</summary>
    public (PhobosGasDef one, PhobosGasDef other)? ClashAt(IReadOnlyList<PlantPort> machine, IntVec3 middle, Rot4 rotation)
    {
        if (dirty) Build();
        // A holder must find one gas, or none, at all its ports together.
        var held = new List<string>();
        foreach (PlantPort port in machine)
        {
            PipePort place = PlaceOf(port, middle, rotation, port.gas);
            if (port.gas == null && runOf.TryGetValue(place.Faces, out PipeRun? beside)) held.Add(beside.Gas);
            if (runOf.TryGetValue(place.Faces, out PipeRun? run) && Named(PipeNetRule.WouldClash(new[] { place.Gas, run.Gas })) is { } clash) return clash;
            foreach (PipePort other in places)
            {
                if (other.At == place.Faces && other.Faces == place.At && Named(PipeNetRule.WouldClash(new[] { place.Gas, other.Gas })) is { } meeting) return meeting;
            }
        }
        return Named(PipeNetRule.WouldClash(held));
    }

    static (PhobosGasDef, PhobosGasDef)? Named((string one, string other)? clash) => clash is { } found && Gas(found.one) is { } one && Gas(found.other) is { } other ? (one, other) : null;

    public bool HasPipe(IntVec3 cell) => laid.ContainsKey(Cell(cell));

    // ---- What flows ----

    public void SteadyLook()
    {
        if (dirty) Build();
        foreach (PipeRun run in runs)
        {
            if (run.Ports.Count < 2 || run.Clash != "") continue;
            sharing.Clear();
            foreach (int i in run.Ports)
            {
                if (ports[i].machine.Run is not { } plant) continue;
                (ProcessVessel store, PortRole role) end = (plant.VesselOf(ports[i].port.vessel), ports[i].port.role);
                // A holder joined to one run at two of its sides is still one holder.
                if (!sharing.Contains(end)) sharing.Add(end);
            }
            if (PipeRunRule.Share(sharing) <= 0) continue;
            foreach (int i in run.Ports) ports[i].machine.Run?.Touch();
            if (Seen.Wants("framework.gas-shared", null, run.Gas)) Seen.Note("framework.gas-shared", null, run.Ports.Count + " ports, " + run.Cells.Count + " pipes", run.Gas);
        }
        // A holder that was empty is now for the gas that came, or the other way round.
        foreach (CompPhobosPlant machine in machines)
        {
            if (machine.HeldGasChanged()) Changed();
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

    /// <summary>Marks every port on the map, and shows the pipes that lie under floors. Call on a frame while something that joins pipes is being placed.</summary>
    public void DrawWhilePlacing()
    {
        CellRect view = Find.CameraDriver.CurrentViewRect;
        foreach ((CompPhobosPlant machine, PlantPort port) in ports)
        {
            if (machine.parent.Spawned && view.Contains(machine.parent.Position)) PipeMarks.Draw(port, machine.parent.Position, machine.parent.Rotation, machine.GasAt(port));
        }
        foreach (Building_PhobosGasPipe pipe in laid.Values)
        {
            if (pipe.UnderFloor && view.Contains(pipe.Position)) PipeMarks.DrawHidden(pipe);
        }
    }
}
