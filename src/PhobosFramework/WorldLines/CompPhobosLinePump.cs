using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Plants;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>What a pump at the end of a pipe does for its home.</summary>
public enum LinePumpMode
{
    Off,
    Send,
    Take,
}

/// <summary>
/// A pump at the end of a pipe across the world map (Framework 0.894.0; docs/development/world-lines.md, WL13). The building needs the game's power too, and may have the game's own fuel tank
/// (CompProperties_Refuelable), which haulers fill; without one it holds <see cref="tank"/>.
/// </summary>
public class CompProperties_PhobosLinePump : CompProperties
{
    /// <summary>The pipe it is for.</summary>
    public PhobosWorldLineDef line = null!;
    public float tank;
    /// <summary>What it draws from and gives to at home, by the names the tie-ins gave them (<see cref="PlantNetworks"/>).</summary>
    [NoTranslate] public List<string> networks = new();
    /// <summary>Our own pipes' good, by its defName, as another of our mods brings it, and the kilograms of one unit.</summary>
    [NoTranslate] public string pipedGood = "";
    public float kilogramsPerUnit = 1f;
    /// <summary>The power it draws standing ready, more while it sends, and more again for each pump on the way.</summary>
    public float idleWatts = 50f;
    public float sendWatts = 400f;
    public float onTheWayWatts = 200f;
    /// <summary>What it may be told to leave the home, in its own units.</summary>
    public List<int> keeps = new() { 0, 100, 250, 500, 1000, 2500 };
    [NoTranslate] public string modeIcon = "";
    [NoTranslate] public string keepIcon = "";

    public CompProperties_PhobosLinePump() => compClass = typeof(CompPhobosLinePump);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (line == null) yield return "a pump must name its line";
        else if (!typeof(WorldPipeWorker).IsAssignableFrom(line.workerClass)) yield return line.defName + " is no pipe: its workerClass must be a WorldPipeWorker";
        else if (!typeof(PipeStretch).IsAssignableFrom(line.stretchClass)) yield return line.defName + " is no pipe: its stretchClass must be a PipeStretch";
        if (parentDef.GetCompProperties<CompProperties_Power>() == null) yield return "a pump needs CompProperties_Power";
        if (tank <= 0f && parentDef.GetCompProperties<CompProperties_Refuelable>() == null) yield return "a pump needs a tank, or CompProperties_Refuelable";
        if (kilogramsPerUnit <= 0f) yield return "kilogramsPerUnit must be above 0";
    }
}

/// <summary>
/// The end of a pipe at home (Framework 0.894.0). One that sends fills its tank from the pipes it stands on, or haulers do, and the line empties it; one that takes gives what arrives to those pipes, or sets it
/// out beside itself where there are none. <see cref="WorldPipeWorker"/> says once an hour what flows.
/// </summary>
public class CompPhobosLinePump : ThingComp, IPhobosPipeEnd
{
    LinePumpMode mode;
    int keep;
    float own;
    float flowed;
    bool reached;
    [Unsaved] string? trouble;

    [Unsaved] CompRefuelable? fuel;
    [Unsaved] CompPowerTrader? power;

    public CompProperties_PhobosLinePump Props => (CompProperties_PhobosLinePump)props;
    public LinePumpMode Mode => mode;
    PhobosWorldLineDef IPhobosPipeEnd.PipeLine => Props.line;
    public PlanetTile Tile => parent.MapHeld?.Tile ?? PlanetTile.Invalid;
    bool Works => parent.Spawned && power is { PowerOn: true } && !parent.IsBrokenDown();
    public bool Sends => mode == LinePumpMode.Send && Works;
    public bool Takes => mode == LinePumpMode.Take && Works;

    public float Capacity => fuel?.Props.fuelCapacity ?? Props.tank;
    public float Held => fuel?.Fuel ?? own;
    public float Room => Mathf.Max(0f, Capacity - Held);
    /// <summary>What it sent or got in the last hour.</summary>
    public float Flowed => flowed;

    WorldLineNet? Net => WorldComponent_PhobosWorldLines.Of(Props.line);

    void Add(float units)
    {
        if (units <= 0f) return;
        if (fuel != null) fuel.Refuel(units / fuel.Props.FuelMultiplierCurrentDifficulty);
        else own = Mathf.Min(Capacity, own + units);
    }

    void Drop(float units)
    {
        if (units <= 0f) return;
        if (fuel != null) fuel.ConsumeFuel(units);
        else own = Mathf.Max(0f, own - units);
    }

    // ---- The hour ----

    IEnumerable<IPlantNetwork> Joined => Props.networks.Select(PlantNetworks.Of).OfType<IPlantNetwork>().Where(net => net.Joined(parent));

    /// <summary>Our own pipes, where the plants part is loaded and knows this pump's good (Framework 0.958.0: it is asked through the core's interface).</summary>
    IPhobosPlantsPart? OwnPipes => !Props.pipedGood.NullOrEmpty() && PlantNetworks.Part is { } part && part.KnowsGood(Props.pipedGood) ? part : null;

    /// <summary>One that sends fills its tank from the pipes at home, leaving there what it was told to.</summary>
    public void Fetch()
    {
        trouble = null;
        if (!Sends) return;
        foreach (IPlantNetwork net in Joined)
        {
            if (Room <= 0f) return;
            if (net.Refusal(parent) is { } why)
            {
                trouble = why;
                continue;
            }
            Add((float)net.Take(parent, Math.Min(Room, Math.Max(0, net.Has(parent) - keep))));
        }
        // Our own pipes' tanks each have a level of their own that they keep.
        if (Room > 0f && OwnPipes is { } pipes)
            Add((float)pipes.TakeFromPipes(parent, parent.OccupiedRect(), Props.pipedGood, Room * Props.kilogramsPerUnit, out _, out _) / Props.kilogramsPerUnit);
    }

    public void Sent(double units, int onTheWay)
    {
        flowed = (float)units;
        Drop(flowed);
        Draw(units > 0 ? Props.idleWatts + Props.sendWatts + onTheWay * Props.onTheWayWatts : Props.idleWatts);
    }

    public void Got(double units, bool joined)
    {
        (flowed, reached) = ((float)units, joined);
        Add(flowed);
        Draw(Props.idleWatts);
    }

    /// <summary>It neither sent nor took this hour (no power, broken down): nothing flowed, and it draws what it does standing by
    /// (Framework 0.958.3; before, it kept the last working hour's flow and draw).</summary>
    public void Stood()
    {
        flowed = 0f;
        Draw(Props.idleWatts);
    }

    void Draw(float watts)
    {
        if (power != null) power.PowerOutput = -watts;
    }

    /// <summary>Gives what it holds to the pipes at home, or sets it out beside itself where it stands on none.</summary>
    public void Deliver()
    {
        bool piped = false;
        foreach (IPlantNetwork net in Joined)
        {
            piped = true;
            Drop((float)net.Give(parent, Math.Min(Held, net.Room(parent))));
        }
        if (OwnPipes is { } pipes && Held > 0f)
        {
            Drop((float)pipes.GiveToPipes(parent, parent.OccupiedRect(), Props.pipedGood, Held * Props.kilogramsPerUnit, out VehiclePipeMeet meet, out _) / Props.kilogramsPerUnit);
            piped |= meet is VehiclePipeMeet.Moved or VehiclePipeMeet.Full;
        }
        if (!piped) SetOut();
    }

    /// <summary>Stacks on the cells round it, and no farther: when they are full the pump keeps the rest, and then takes no more.</summary>
    void SetOut()
    {
        if (fuel?.Props.fuelFilter.AllowedThingDefs.FirstOrDefault() is not { } what) return;
        Map map = parent.Map;
        foreach (IntVec3 cell in GenAdj.CellsAdjacent8Way(parent))
        {
            int left = Mathf.FloorToInt(Held);
            if (left <= 0) return;
            if (!cell.InBounds(map) || !cell.Standable(map)) continue;
            Thing? there = cell.GetFirstItem(map);
            int fits = Mathf.Min(left, there == null ? what.stackLimit : there.def == what ? what.stackLimit - there.stackCount : 0);
            if (fits <= 0) continue;
            Thing stack = ThingMaker.MakeThing(what);
            stack.stackCount = fits;
            if (GenPlace.TryPlaceThing(stack, cell, map, ThingPlaceMode.Direct)) Drop(fits);
            else if (!stack.Destroyed) stack.Destroy();
        }
    }

    // ---- The game's calls ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        fuel = parent.GetComp<CompRefuelable>();
        power = parent.GetComp<CompPowerTrader>();
        MapRegistry<CompPhobosLinePump>.Add(parent.Map, this);
        AskHaulers();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<CompPhobosLinePump>.Remove(map, this);
        flowed = 0f;
    }

    /// <summary>Haulers fill one that sends, and nothing else: they would carry back what has just arrived.</summary>
    void AskHaulers()
    {
        if (fuel != null) fuel.TargetFuelLevel = mode == LinePumpMode.Send ? Capacity : 0f;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref mode, "PhobosLinePumpMode");
        Scribe_Values.Look(ref keep, "PhobosLinePumpKeep");
        Scribe_Values.Look(ref own, "PhobosLinePumpHeld");
        Scribe_Values.Look(ref flowed, "PhobosLinePumpFlowed");
        Scribe_Values.Look(ref reached, "PhobosLinePumpReached");
    }

    // ---- What the player sees ----

    string Of(string name, params NamedArgument[] args) => Props.line.Texts.Of(name, args);

    string Amount(double units) => (Net?.Worker as WorldPipeWorker)?.Amount(units) ?? units.ToString("0");

    string ModeLabel(LinePumpMode one) => Of(one switch { LinePumpMode.Send => "PumpSend", LinePumpMode.Take => "PumpTake", _ => "PumpOff" });

    string KeepLabel(int one) => one == 0 ? Of("PumpKeepNone") : Of("PumpKeep", Amount(one).Named("AMOUNT"));

    public override string CompInspectStringExtra()
    {
        var lines = new List<string>();
        if (fuel == null) lines.Add(Of("PumpHolds", Amount(own).Named("AMOUNT"), Amount(Capacity).Named("MOST")));
        lines.Add(State());
        if (trouble != null) lines.Add(trouble);
        return string.Join("\n", lines);
    }

    string State()
    {
        if (mode == LinePumpMode.Off) return Of("PumpStateOff");
        if (Net is not { } net || !net.TouchingAll(Tile).Any(static stretch => stretch.built)) return Of("PumpStateNoLine");
        if (!Works) return Of("PumpStateNoPower");
        NamedArgument much = Amount(flowed * GenDate.HoursPerDay).Named("AMOUNT");
        if (mode == LinePumpMode.Send) return flowed > 0f ? Of("PumpStateSends", much) : Held < 1f ? Of("PumpStateEmpty") : Of("PumpStateNobody");
        return flowed > 0f ? Of("PumpStateTakes", much) : Room < 1f ? Of("PumpStateFull") : reached ? Of("PumpStateWaits") : Of("PumpStateUnreached");
    }

    static FloatMenu Menu<T>(IEnumerable<T> all, Func<T, string> label, Action<T> choose) => new(all.Select(one => new FloatMenuOption(label(one), () => choose(one))).ToList());

    static Texture2D Icon(string path, Texture2D otherwise) => path.NullOrEmpty() ? otherwise : ContentFinder<Texture2D>.Get(path, reportFailure: false) ?? otherwise;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || Net is not { } net) yield break;
        yield return new Phobos.Framework.Guide.Command_PhobosGuided(parent.def)
        {
            defaultLabel = ModeLabel(mode),
            defaultDesc = Of("PumpModeDesc"),
            icon = Icon(Props.modeIcon, net.Kind.pictures.Window),
            action = () => Find.WindowStack.Add(Menu(new[] { LinePumpMode.Off, LinePumpMode.Send, LinePumpMode.Take }, ModeLabel, one =>
            {
                (mode, flowed) = (one, 0f);
                AskHaulers();
                Draw(Props.idleWatts);
            })),
        };
        if (Props.networks.Count > 0)
        {
            var leave = new Command_Action
            {
                defaultLabel = KeepLabel(keep),
                defaultDesc = Of("PumpKeepDesc"),
                icon = Icon(Props.keepIcon, net.Kind.pictures.Window),
                action = () => Find.WindowStack.Add(Menu(Props.keeps, KeepLabel, one => keep = one)),
            };
            if (mode != LinePumpMode.Send) leave.Disable(Of("PumpKeepOnlySends"));
            else if (!Joined.Any()) leave.Disable(Of("PumpKeepNoPipe"));
            yield return leave;
        }
        yield return WorldLineButtons.Plan(net, Tile, net.PlanRefusal(Tile));
        yield return new Command_Action
        {
            defaultLabel = net.Texts.Of("Open"),
            defaultDesc = net.Texts.Of("OpenDesc"),
            icon = net.Kind.pictures.Window,
            action = () => Window_PhobosWorldLines.Open(net),
        };
    }
}
