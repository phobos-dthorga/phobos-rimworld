using System.Collections.Generic;
using System.Linq;
using System.Text;

using Phobos.Framework.Debug;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Phobos.Framework.Kit;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Computing;

/// <summary>
/// For modders (Framework 0.637.0; docs/development/computers-kit.md, CK19 to CK21, CK28): a building on the data network. A computer
/// (<c>Machine</c>) joins through a cable card fitted in its machine; a switch (<c>Switch</c>) carries the cable on while it has power and stops it without; a way
/// out (<c>Gateway</c>, a radio station of the Radio Framework's) and a machine of a works (<c>Works</c>, Framework 0.1036.0) are on the network whenever cable touches them.
/// </summary>
public class CompProperties_PhobosDataPort : CompProperties
{
    public DataDeviceKind kind = DataDeviceKind.Machine;

    public CompProperties_PhobosDataPort() => compClass = typeof(CompPhobosDataPort);
}

/// <summary>
/// A building's place on its map's data network (Framework 0.637.0). It tells the network when it comes, goes, has a card fitted or taken out, or,
/// for a switch, when its power comes or goes; the network works itself out again only when asked after such a change. Saves nothing.
/// </summary>
public class CompPhobosDataPort : ThingComp, IMachinePartsWatcher
{
    CompPowerTrader? power;
    CompFlickable? flick;
    CompPhobosMachine? machine;
    bool lastJoins;

    public CompProperties_PhobosDataPort Props => (CompProperties_PhobosDataPort)props;

    MapComponent_PhobosDataNet? Net => parent.MapHeld?.GetComponent<MapComponent_PhobosDataNet>();

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        flick = parent.GetComp<CompFlickable>();
        machine = parent.GetComp<CompPhobosMachine>();
        lastJoins = Joins;
        Net?.Add(this);
    }

    /// <summary>A switch watches its power, and a computer its cards' wear, once in 250 ticks: one comparison.</summary>
    public override void CompTickRare()
    {
        base.CompTickRare();
        Watch();
    }

    public override void CompTick()
    {
        base.CompTick();
        if (parent.IsHashIntervalTick(GenTicks.TickRareInterval)) Watch();
    }

    void Watch()
    {
        if (Props.kind is DataDeviceKind.Gateway or DataDeviceKind.Works) return;
        bool joins = Joins;
        if (joins == lastJoins) return;
        lastJoins = joins;
        Net?.Changed();
    }

    public void PartsChanged() => Net?.Changed();

    /// <summary>Whether it joins at all: a computer with a cable card, a switch with power and switched on, a way out and a machine of a works always.</summary>
    public bool Joins => Props.kind switch
    {
        DataDeviceKind.Machine => CardMbitPerSecond() > 0,
        DataDeviceKind.Switch => (power == null || power.PowerOn) && (flick == null || flick.SwitchIsOn),
        _ => true,
    };

    /// <summary>The fastest cable card fitted, in megabits a second; nought with none. A part that has failed of wear gives nothing.</summary>
    double CardMbitPerSecond()
    {
        if (machine == null) return 0;
        double best = 0;
        foreach (MachinePart part in machine.Parts)
        {
            if (part.def?.GetModExtension<PhobosComputerPartExtension>() is { role: PartRole.Network, networkKind: DataLinkKind.Cable } card && part.working > 0f)
                best = System.Math.Max(best, card.networkMbitPerSecond * part.working);
        }
        return best;
    }

    internal DataDevice Device()
    {
        var cells = new List<PipeCell>();
        foreach (IntVec3 cell in parent.OccupiedRect()) cells.Add(MapComponent_PhobosDataNet.Cell(cell));
        double mbit = Props.kind == DataDeviceKind.Machine ? CardMbitPerSecond() : DataNetFigures.Cable.CableMbitPerSecond;
        return new DataDevice(cells, Props.kind, Joins, mbit);
    }

    /// <summary>The network it is on, or null with the reason it is not.</summary>
    public DataNetwork? Network(out DataDeviceFault why)
    {
        why = DataDeviceFault.NoCable;
        return Net?.NetworkOf(this, out why);
    }

    MapComponent_PhobosDataStore? Store => parent.MapHeld?.GetComponent<MapComponent_PhobosDataStore>();

    public override string CompInspectStringExtra()
    {
        string line = Net?.Line(this) ?? "";
        if (Store is { } store && store.IsStore(parent)) line = (line.Length > 0 ? line + "\n" : "") + store.Line();
        else if (Store is { } home && home.IsCopyRack(parent) && home.CopiesLine() is { } copies) line = (line.Length > 0 ? line + "\n" : "") + copies;
        return line;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Props.kind == DataDeviceKind.Machine && Plants.PlantNetworks.Part?.DeskButton(parent) is { } desk) yield return desk;
        if (parent.def.GetModExtension<PhobosComputerChassisExtension>() is not { holdsStore: true } || parent.Faction != Faction.OfPlayer || Store is not { } store) yield break;
        bool isStore = store.IsStore(parent);
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosComputing_StoreMark".Translate(),
            defaultDesc = "PhobosComputing_StoreMarkDesc".Translate(),
            icon = parent.def.uiIcon,
            isActive = () => isStore,
            toggleAction = () =>
            {
                if (store.IsStore(parent)) store.Unmark(parent);
                else store.Mark(parent);
            },
        };
        if (!isStore)
        {
            // Framework 0.1064.0 (files-and-sizes.md, DF10): a second rack may hold copies of what is on the store.
            bool holds = store.IsCopyRack(parent);
            var copies = new Command_Toggle
            {
                defaultLabel = "PhobosCopies_Mark".Translate(),
                defaultDesc = "PhobosCopies_MarkDesc".Translate(),
                icon = Interface.PhobosMarks.Pages,
                isActive = () => holds,
                toggleAction = () =>
                {
                    if (store.IsCopyRack(parent)) store.StopCopies(parent);
                    else store.KeepCopiesOn(parent);
                },
            };
            if (!holds && store.CannotCopyTo(parent) is { } cannot) copies.Disable(cannot);
            yield return copies;
            yield break;
        }
        // Framework 0.1064.0 (files-and-sizes.md, DF7): what it keeps, file by file.
        yield return new Command_Action
        {
            defaultLabel = "PhobosFiles_Button".Translate(),
            defaultDesc = "PhobosFiles_ButtonDesc".Translate(),
            icon = Interface.PhobosMarks.Page,
            action = () => DataFiles.ShowFiles(parent.Map),
        };
        // Framework 0.661.0 (CK37, the owner's card "A button on the rack"): how its disks are joined. Each choice shows, greyed with its reason.
        var join = new Command_Action
        {
            defaultLabel = "PhobosComputing_ArrayJoin".Translate(MapComponent_PhobosDataStore.ArrayWord(store.Array).Named("ARRAY")),
            defaultDesc = "PhobosComputing_ArrayJoinDesc".Translate(),
            icon = DiskIcon(),
            action = () => Find.WindowStack.Add(new FloatMenu(ArrayOptions(store).ToList())),
        };
        if (store.Array == DiskArray.Separate && store.CannotJoin(DiskArray.Mirrored) is { } why && store.CannotJoin(DiskArray.Striped) != null) join.Disable(why);
        yield return join;
    }

    static IEnumerable<FloatMenuOption> ArrayOptions(MapComponent_PhobosDataStore store)
    {
        foreach (DiskArray kind in new[] { DiskArray.Separate, DiskArray.Mirrored, DiskArray.Checked, DiskArray.Striped })
        {
            string label = MapComponent_PhobosDataStore.ArrayWord(kind).CapitalizeFirst() + ": " + ArrayWhat(kind);
            if (kind == store.Array) yield return new FloatMenuOption(label + " (" + "PhobosComputing_ArrayNow".Translate() + ")", null);
            else if (store.CannotJoin(kind) is { } why) yield return new FloatMenuOption(label + " (" + why + ")", null);
            else yield return new FloatMenuOption(label, () => store.Join(kind));
        }
    }

    static string ArrayWhat(DiskArray kind) => kind switch
    {
        DiskArray.Mirrored => "PhobosComputing_ArrayWhatMirrored".Translate().Resolve(),
        DiskArray.Checked => "PhobosComputing_ArrayWhatChecked".Translate().Resolve(),
        DiskArray.Striped => "PhobosComputing_ArrayWhatStriped".Translate().Resolve(),
        _ => "PhobosComputing_ArrayWhatSeparate".Translate().Resolve(),
    };

    /// <summary>The picture of its first disk, or of the rack where it has none.</summary>
    UnityEngine.Texture2D DiskIcon()
    {
        if (parent.TryGetComp<Machines.CompPhobosMachine>() is { } machine)
            foreach (Machines.MachinePart part in machine.Parts)
                if (part.def?.GetModExtension<PhobosComputerPartExtension>() is { role: PartRole.Storage } && part.def.uiIcon is { } icon) return icon;
        return parent.def.uiIcon;
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        map.GetComponent<MapComponent_PhobosDataNet>()?.Remove(this);
        if (map.GetComponent<MapComponent_PhobosDataStore>() is not { } store) return;
        store.Unmark(parent);
        store.StopCopies(parent);
    }
}

/// <summary>
/// One cell of data cable (Framework 0.637.0; CK20): laid like a power conduit, under walls and doors, or in a trench under the floor where nobody sees
/// it but while cable or things on the network are being placed. It joins the cable beside it. Since 0.915.0 it is the game's power conduit in every respect but what
/// it carries (the owner's direction of 28 Dec 2026): its kinds replace one another, and its picture reaches out to what it joins. It saves nothing of its own.
/// </summary>
public class Building_PhobosDataCable : Building
{
    /// <summary>It lies under the floor, and is seen only while cable or things on the network are being placed.</summary>
    public bool UnderFloor => def.drawerType == DrawerType.None;

    /// <summary>Whether a Def is data cable, of any kind.</summary>
    public static bool Is(ThingDef? def) => typeof(Building_PhobosDataCable).IsAssignableFrom(def?.thingClass);

    Graphic? linked;
    public override Graphic Graphic => linked ??= base.Graphic is Graphic_Linked own ? new Graphic_PhobosDataCable(own.SubGraphic) : base.Graphic;

    public override void Notify_ColorChanged()
    {
        linked = null;
        base.Notify_ColorChanged();
    }

    /// <summary>The map's network while it lies on one, kept (Framework 0.958.3): its picture asks four times for each cable drawn, and the game
    /// finds a map's component by walking all of them.</summary>
    internal MapComponent_PhobosDataNet? Net { get; private set; }

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        Net = map.GetComponent<MapComponent_PhobosDataNet>();
        Net.Add(this);
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        (Net ?? Map.GetComponent<MapComponent_PhobosDataNet>()).Remove(this);
        Net = null;
        base.DeSpawn(mode);
    }

    public override string GetInspectString()
    {
        var text = new StringBuilder(base.GetInspectString());
        if (text.Length > 0) text.AppendLine();
        text.Append(Map.GetComponent<MapComponent_PhobosDataNet>().RunLine(Position));
        return text.ToString();
    }
}

/// <summary>The cable's picture, joined to the cable beside it and to the machines on the network it lies against, as a conduit's is to a battery (Framework 0.915.0).</summary>
public sealed class Graphic_PhobosDataCable : Graphic_Linked
{
    public Graphic_PhobosDataCable(Graphic subGraphic) : base(subGraphic) { }

    public override bool ShouldLinkWith(IntVec3 c, Thing parent) =>
        parent.Spawned && c.InBounds(parent.Map)
        && ((parent as Building_PhobosDataCable)?.Net ?? parent.Map.GetComponent<MapComponent_PhobosDataNet>()).Meets(c);
}

/// <summary>
/// A map's data network (Framework 0.637.0; CK19): which things on its cable reach one another, by <see cref="DataNetRule"/>. Worked out again only when
/// asked after a change (cable laid or taken up, a thing on the network built or gone, a card fitted or taken out, a switch's power), so a map with no
/// cable costs nothing and one with cable costs a walk of its cells at each change. Nothing is saved: everything is read from what stands on the map.
/// </summary>
public sealed class MapComponent_PhobosDataNet : MapComponent
{
    readonly Dictionary<PipeCell, Building_PhobosDataCable> laid = new();
    readonly List<CompPhobosDataPort> ports = new();
    readonly Dictionary<CompPhobosDataPort, int> indexOf = new();
    /// <summary>The cells things on the network stand on, for the cable's picture. Derived, never saved.</summary>
    readonly HashSet<IntVec3> portCells = new();
    DataNetResult? result;
    bool dirty = true;

    public MapComponent_PhobosDataNet(Map map) : base(map) { }

    public static PipeCell Cell(IntVec3 cell) => new(cell.x, cell.z);
    static IntVec3 Cell(PipeCell cell) => new(cell.X, 0, cell.Z);

    // ---- What is there ----

    public void Add(Building_PhobosDataCable cable)
    {
        laid[Cell(cable.Position)] = cable;
        Changed();
    }

    public void Remove(Building_PhobosDataCable cable)
    {
        if (laid.TryGetValue(Cell(cable.Position), out Building_PhobosDataCable? here) && here == cable) laid.Remove(Cell(cable.Position));
        Changed();
    }

    public void Add(CompPhobosDataPort port)
    {
        if (!ports.Contains(port)) ports.Add(port);
        foreach (IntVec3 cell in port.parent.OccupiedRect()) portCells.Add(cell);
        RedrawAround(port);
        Changed();
    }

    public void Remove(CompPhobosDataPort port)
    {
        ports.Remove(port);
        portCells.Clear();
        foreach (CompPhobosDataPort other in ports) portCells.UnionWith(other.parent.OccupiedRect());
        RedrawAround(port);
        Changed();
    }

    /// <summary>The cable beside a thing that came or went reaches out to it, or no longer does.</summary>
    void RedrawAround(CompPhobosDataPort port)
    {
        foreach (IntVec3 cell in port.parent.OccupiedRect().ExpandedBy(1))
        {
            if (laid.ContainsKey(Cell(cell)) && cell.InBounds(map)) map.mapDrawer.MapMeshDirty(cell, MapMeshFlagDefOf.Things);
        }
    }

    /// <summary>Whether cable beside this cell joins something on it: more cable, or a thing on the network.</summary>
    public bool Meets(IntVec3 cell) => HasCable(cell) || portCells.Contains(cell);

    public void Changed() => dirty = true;

    public bool HasCable(IntVec3 cell) => laid.ContainsKey(Cell(cell));

    public IReadOnlyList<CompPhobosDataPort> Ports => ports;

    DataNetResult Result()
    {
        if (!dirty && result != null) return result;
        dirty = false;
        using (PhobosTiming.Measure("data network"))
        {
            var devices = new List<DataDevice>(ports.Count);
            indexOf.Clear();
            for (int i = 0; i < ports.Count; i++)
            {
                indexOf[ports[i]] = i;
                devices.Add(ports[i].Device());
            }
            result = DataNetRule.Work(new HashSet<PipeCell>(laid.Keys), devices, DataNetFigures.Cable);
        }
        Note(result);
        return result;
    }

    void Note(DataNetResult worked)
    {
        foreach (DataNetwork network in worked.Networks)
        {
            Thing first = ports[network.Devices[0]].parent;
            if (network.Machines >= 2 && Seen.Wants("computing.network-joined", first))
                Seen.Note("computing.network-joined", first, network.Machines + " computers, " + network.Runs.Count + " runs", values: new[] { new KeyValuePair<string, double>("computers", network.Machines) });
            if (network.Switches > 0 && network.Machines >= 3 && Seen.Wants("computing.network-switch", first))
                Seen.Note("computing.network-switch", first, network.Machines + " computers through " + network.Switches + " switches");
            if (network.Gateways > 0 && network.Machines > 0 && Seen.Wants("computing.network-way-out", first))
                Seen.Note("computing.network-way-out", first, network.Gateways + " ways out");
        }
        if (worked.Networks.Count > 1)
        {
            for (int d = 0; d < worked.Why.Length; d++)
            {
                if (worked.Why[d] is DataDeviceFault.SwitchOff && ports[d].Props.kind == DataDeviceKind.Switch && Seen.Wants("computing.network-switch-off", ports[d].parent))
                    Seen.Note("computing.network-switch-off", ports[d].parent, worked.Networks.Count + " networks, with a switch without power");
            }
        }
        foreach (DataRun run in worked.Runs)
        {
            // Framework 0.915.0: longer than a run could be before, and more on it than could share one.
            int joining = run.Devices.Count(d => ports[d].Joins), switches = run.Devices.Count(d => ports[d].Props.kind == DataDeviceKind.Switch);
            if (joining < 2 || switches > 0) continue;
            Thing first = ports[run.Devices[0]].parent;
            if (joining > 2 && Seen.Wants("computing.network-shared", first))
                Seen.Note("computing.network-shared", first, joining + " on one run with no switch", values: new[] { new KeyValuePair<string, double>("things", joining) });
            if (run.Cells.Count > 100 && Seen.Wants("computing.network-long", first))
                Seen.Note("computing.network-long", first, run.Cells.Count + " cells", values: new[] { new KeyValuePair<string, double>("cells", run.Cells.Count) });
        }
    }

    /// <summary>The network a thing is on, or null with why not.</summary>
    public DataNetwork? NetworkOf(CompPhobosDataPort port, out DataDeviceFault why)
    {
        DataNetResult worked = Result();
        if (!indexOf.TryGetValue(port, out int i))
        {
            why = DataDeviceFault.NoCable;
            return null;
        }
        why = worked.Why[i];
        return worked.NetworkOf[i] >= 0 ? worked.Networks[worked.NetworkOf[i]] : null;
    }

    /// <summary>The things on a network.</summary>
    public IEnumerable<CompPhobosDataPort> On(DataNetwork network)
    {
        foreach (int d in network.Devices) yield return ports[d];
    }

    // ---- What the player reads ----

    /// <summary>A thing's line in its inspect pane: its network, or the one thing it waits for.</summary>
    public string Line(CompPhobosDataPort port)
    {
        DataNetwork? network = NetworkOf(port, out DataDeviceFault why);
        if (network != null && port.Props.kind == DataDeviceKind.Works) return "PhobosComputing_NetWorksOn".Translate(network.Machines.Named("MACHINES")).Resolve();
        if (network != null) return NetworkWords(network);
        return why switch
        {
            DataDeviceFault.NoCard => "PhobosComputing_NetNoCard".Translate().Resolve(),
            DataDeviceFault.SwitchOff when port.Props.kind == DataDeviceKind.Switch => "PhobosComputing_NetSwitchNoPower".Translate().Resolve(),
            DataDeviceFault.SwitchOff => "PhobosComputing_NetSwitchOff".Translate().Resolve(),
            // A way out with no cable says nothing: most radio stations are on no network, and need none. Nor does a machine of a works.
            _ => port.Props.kind is DataDeviceKind.Gateway or DataDeviceKind.Works ? "" : "PhobosComputing_NetNoCable".Translate().Resolve(),
        };
    }

    static string NetworkWords(DataNetwork network)
    {
        string line = "PhobosComputing_NetOn".Translate(network.Machines.Named("MACHINES"), DataWords.Speed(network.SlowestMbitPerSecond * 1e6).Named("SPEED")).Resolve();
        string way = network.Gateways > 0 ? "PhobosComputing_NetWayOut".Translate(network.Gateways.Named("COUNT")).Resolve() : "PhobosComputing_NetNoWayOut".Translate().Resolve();
        string works = network.Works > 0 ? "\n" + "PhobosComputing_NetWorks".Translate(network.Works.Named("COUNT")).Resolve() : "";
        return line + "\n" + way + works;
    }

    /// <summary>A cable's line: the run it is in, how long, and what it joins; or that the switch over it lets nothing past.</summary>
    public string RunLine(IntVec3 cell)
    {
        DataNetResult worked = Result();
        if (!worked.RunOf.TryGetValue(Cell(cell), out int r)) return "PhobosComputing_RunSwitchOff".Translate().Resolve();
        DataRun run = worked.Runs[r];
        return "PhobosComputing_RunJoins".Translate(run.Cells.Count.Named("CELLS"), run.Devices.Count.Named("COUNT")).Resolve();
    }

    // ---- What is shown while cable or things on the network are placed ----

    /// <summary>
    /// Shows every run of cable over whatever stands on it, buried or not, as the game shows its conduits (Framework 0.915.0; before it, only what lay under
    /// floors). Call on a frame while cable or something that joins it is being placed or taken up.
    /// </summary>
    public void DrawWhilePlacing()
    {
        CellRect view = Find.CameraDriver.CurrentViewRect;
        foreach (Building_PhobosDataCable cable in laid.Values)
        {
            if (!view.Contains(cable.Position)) continue;
            if (cable.UnderFloor && Seen.Wants("framework.hidden-shown", cable)) Seen.Note("framework.hidden-shown", cable, cable.def.defName, "data cable");
            Graphics.DrawMesh(MeshPool.plane10, cable.Position.ToVector3ShiftedWithAltitude(AltitudeLayer.MetaOverlays), Quaternion.identity, cable.Graphic.MatSingleFor(cable), 0);
        }
    }
}

/// <summary>
/// Where data cable may go, as the game's own conduits: anywhere but on cable of its own kind, laid or planned. Another kind takes its place (their shared replace
/// tag): a cable sunk under the floor, or brought back up. While it is placed, all the cable shows.
/// </summary>
public class PlaceWorker_PhobosDataCable : PlaceWorker
{
    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        List<Thing> here = loc.GetThingList(map);
        for (int i = 0; i < here.Count; i++)
        {
            if (here[i] == thingToIgnore) continue;
            ThingDef? built = here[i].def.entityDefToBuild as ThingDef ?? here[i].def;
            if (Building_PhobosDataCable.Is(built) && UndersideRule.Meets(sameNetworkHere: true, GenConstruct.CanReplace(checkingDef, here[i].def)) == PieceMeeting.Refused)
                return new AcceptanceReport("PhobosComputing_CableHere".Translate());
        }
        return AcceptanceReport.WasAccepted;
    }

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null) =>
        Find.CurrentMap.GetComponent<MapComponent_PhobosDataNet>().DrawWhilePlacing();
}

/// <summary>On a thing that joins the data network: while it is placed, all the cable shows.</summary>
public class PlaceWorker_PhobosDataPort : PlaceWorker
{
    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null) =>
        Find.CurrentMap.GetComponent<MapComponent_PhobosDataNet>().DrawWhilePlacing();
}
