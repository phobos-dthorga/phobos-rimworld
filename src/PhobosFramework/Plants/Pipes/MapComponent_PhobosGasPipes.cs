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
                places.Add(PlaceOf(port, machine.parent.Position, machine.parent.Rotation));
            }
        }
        runs = PipeNetRule.Runs(new HashSet<PipeCell>(laid.Keys), places, Open);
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

    static PipePort PlaceOf(PlantPort port, IntVec3 middle, Rot4 rotation)
    {
        IntVec3 at = port.At(middle, rotation);
        return new PipePort(Cell(at), Cell(at + port.Side(rotation).FacingCell), port.gas?.defName ?? "");
    }

    /// <summary>A gravship's floor and the ground beside it are never joined, as the game's own conduits are not: the ship would tear the pipe when it left.</summary>
    bool Open(PipeCell a, PipeCell b) =>
        !ModsConfig.OdysseyActive || (map.terrainGrid.FoundationAt(Cell(a))?.IsSubstructure ?? false) == (Cell(b).InBounds(map) && (map.terrainGrid.FoundationAt(Cell(b))?.IsSubstructure ?? false));

    /// <summary>Whether the pipe on a cell has an arm towards the cell beside it.</summary>
    public bool Joined(IntVec3 from, IntVec3 to)
    {
        PipeCell a = Cell(from), b = Cell(to);
        if (!to.InBounds(map) || !Open(a, b)) return false;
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
        PipePort place = PlaceOf(port, middle, rotation);
        return Open(place.At, place.Faces) ? laid.GetValueOrDefault(place.Faces) : null;
    }

    // ---- Where a new piece may go ----

    /// <summary>The two gases a pipe here would bring together, or null.</summary>
    public (PhobosGasDef one, PhobosGasDef other)? ClashAt(IntVec3 cell)
    {
        if (dirty) Build();
        PipeCell here = Cell(cell);
        var gases = new List<string>();
        for (int side = 0; side < 4; side++)
        {
            if (runOf.TryGetValue(here.Beside(side), out PipeRun? run) && Open(here, here.Beside(side))) gases.Add(run.Gas);
        }
        foreach (PipePort place in places)
        {
            if (place.Faces == here) gases.Add(place.Gas);
        }
        return Named(PipeNetRule.WouldClash(gases));
    }

    /// <summary>The two gases a machine here would bring together at one of its ports, or null.</summary>
    public (PhobosGasDef one, PhobosGasDef other)? ClashAt(IReadOnlyList<PlantPort> machine, IntVec3 middle, Rot4 rotation)
    {
        if (dirty) Build();
        foreach (PlantPort port in machine)
        {
            PipePort place = PlaceOf(port, middle, rotation);
            if (runOf.TryGetValue(place.Faces, out PipeRun? run) && Named(PipeNetRule.WouldClash(new[] { place.Gas, run.Gas })) is { } clash) return clash;
            foreach (PipePort other in places)
            {
                if (other.At == place.Faces && other.Faces == place.At && Named(PipeNetRule.WouldClash(new[] { place.Gas, other.Gas })) is { } meeting) return meeting;
            }
        }
        return null;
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
                if (ports[i].machine.Run is { } plant) sharing.Add((plant.VesselOf(ports[i].port.vessel), ports[i].port.role));
            }
            if (PipeRunRule.Share(sharing) <= 0) continue;
            foreach (int i in run.Ports) ports[i].machine.Run?.Touch();
        }
    }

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
            if (machine.parent.Spawned && view.Contains(machine.parent.Position)) PipeMarks.Draw(port, machine.parent.Position, machine.parent.Rotation);
        }
        foreach (Building_PhobosGasPipe pipe in laid.Values)
        {
            if (pipe.UnderFloor && view.Contains(pipe.Position)) PipeMarks.DrawHidden(pipe);
        }
    }
}
