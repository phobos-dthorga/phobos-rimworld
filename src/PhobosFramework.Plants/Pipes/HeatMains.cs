using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Debug;
using Phobos.Framework.Environment;
using Phobos.Framework.Interface;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A building our pipes join at every edge (Framework 0.1027.0): a plant by its stores, and on the heat mains a let-down valve and a radiator too, which have none.
/// </summary>
public interface IPipeJoint
{
    ThingWithComps Building { get; }
    /// <summary>Its joins to one kind of pipe.</summary>
    IEnumerable<PlantPort> PortsOf(PipeKind kind);
    /// <summary>The plant it is, or null for a building with no stores.</summary>
    CompPhobosPlant? Plant { get; }
}

/// <summary>A building with no plant that asks a heat main for heat: a radiator.</summary>
public interface IHeatTaker : IPipeJoint
{
    /// <summary>Who is served first when heat is short (<see cref="HeatTaker.Rank"/>).</summary>
    int HeatRank { get; }
    /// <summary>The kilowatts it asks for over these seconds; <paramref name="warmed"/> holds the degrees those before it bring to each room, and it adds its own.</summary>
    double AsksHeat(PhobosHeatGradeDef grade, double seconds, Dictionary<Room, float> warmed);
    /// <summary>What it was given of what it last asked for, kilowatts, over these seconds.</summary>
    void GetsHeat(double kilowatts, double seconds);
}

/// <summary>Marks the comps that join a building with no plant to the heat mains, so its ground is cleared of heat pipes and the pipes show while it is placed.</summary>
public interface IPhobosHeatJointProperties
{
}

/// <summary>One cell of a heat main (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM101): lagged pipe for one grade of heat.</summary>
public class Building_PhobosHeatPipe : Building_PhobosGasPipe
{
    protected override PipeKind ClassKind => PipeKind.Heat;

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        return Spawned && ((MapComponent_PhobosHeatMains)Network(Map)).NetText(this) is { Length: > 0 } net ? text + "\n" + net : text;
    }
}

/// <summary>
/// A map's heat mains (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM100 to HM109): steam and warm water as a ledger. At each look it
/// asks every giver what it can give and every taker what it wants, settles it all at once (<see cref="HeatLedgerRule"/>), and moves the heat. There is no pressure and
/// no rate, and a pipe holds nothing, so nothing of it is saved.
/// </summary>
public sealed class MapComponent_PhobosHeatMains : MapComponent_PhobosPipes
{
    /// <summary>The longest time one look settles, hours, as the plants work.</summary>
    const double MostHours = 1;
    /// <summary>Less heat than this, kilowatts, is not worth a line of the test list.</summary>
    const double WorthNoting = 0.01;

    /// <summary>The time a first look goes by, ticks: it moves no heat, but what stands on a main hears of it, and asks its cable for no more than it needs.</summary>
    const int FirstLookTicks = 250;

    int lookedTick = -1; // Not saved: the first look after a load settles no time, as a plant's does not.

    // One look's sum, made anew each time: none of it is saved.
    readonly List<HeatNet> nets = new();
    readonly List<HeatGiver> givers = new();
    readonly List<HeatTaker> takers = new();
    readonly List<HeatStep> steps = new();
    readonly List<(CompPhobosPlant plant, PlantPort port)> whoGives = new();
    readonly List<(IPipeJoint? joint, PlantPort? port, PipeRun? line)> whoTakes = new();
    readonly Dictionary<CompPhobosLetDownValve, List<int>> valves = new();
    readonly Dictionary<PipeRun, HeatNet> netOf = new();
    /// <summary>The mains each heated line is wrapped with, of those hot enough for it.</summary>
    readonly Dictionary<PipeRun, List<int>> lines = new();
    readonly Dictionary<Room, float> warmed = new();
    readonly HashSet<(IPipeJoint, PlantPort)> met = new();
    /// <summary>What each cell of each net loses, watts, net after net.</summary>
    readonly List<(IntVec3 cell, int net, double watts)> losses = new();

    public MapComponent_PhobosHeatMains(Map map) : base(map) { }

    public override PipeKind Kind => PipeKind.Heat;
    protected override PhobosPipedDef? Good(string name) => name == "" ? null : DefDatabase<PhobosHeatGradeDef>.GetNamedSilentFail(name);
    protected override PhobosPipedDef? HeldIn(ProcessVessel store) => null;
    protected override bool PortsGiveOnlyTheirOwn => false;
    protected override bool HoldersFillTakers => false;
    protected override void NoteShared(PipeRun run) { }

    public override void SteadyLook()
    {
        BuildIfChanged();
        int now = Find.TickManager.TicksGame;
        double seconds = ElapsedRule.Hours(now, lookedTick, MostHours) * 3600;
        bool first = lookedTick < 0;
        lookedTick = now;
        if (seconds <= 0 && !first) return;
        using (PhobosTiming.Measure("Heat mains"))
        {
            Gather(first ? ElapsedRule.Hours(FirstLookTicks, 0, MostHours) * 3600 : seconds);
            HeatLedgerRule.Settle(nets, givers, takers, steps);
            if (first) Tell(heated: map.GetComponent<MapComponent_PhobosHeatedPipes>());
            else Hand(seconds);
        }
    }

    /// <summary>
    /// After a load, before any time has passed: the lines and stores kept hot learn that their main has heat, so they do not ask the grid for all of it meanwhile.
    /// </summary>
    void Tell(MapComponent_PhobosHeatedPipes heated)
    {
        for (int t = 0; t < takers.Count; t++)
        {
            (IPipeJoint? joint, PlantPort? port, PipeRun? line) = whoTakes[t];
            HeatTaker taker = takers[t];
            if (line != null) Told(heated, line, taker);
            else joint!.Plant?.StoreHears(port!, taker.There, taker.Asks, taker.Got);
        }
    }

    void Told(MapComponent_PhobosHeatedPipes heated, PipeRun line, HeatTaker taker) =>
        heated.TakesSteam(line, taker.There, taker.Asks <= 0 ? 0 : taker.Got / taker.Asks, HeatMainRule.Holds(nets[taker.Net].Kelvin, double.PositiveInfinity));

    /// <summary>A heated line wrapped with a main is a use for it, though it is no building with a port.</summary>
    public override bool IsJoined(IPipeJoint machine, PlantPort port)
    {
        if (base.IsJoined(machine, port)) return true;
        MapComponent_PhobosHeatedPipes heated = map.GetComponent<MapComponent_PhobosHeatedPipes>();
        if (port.heat is not { } grade || !heated.AnyLine) return false;
        foreach (PipeRun run in Runs)
        {
            if (run.Ports.Any(p => JointAt(p) == (machine, port)) && run.Cells.Any(cell => heated.RunsAt(cell).Any(line => heated.SteamServes(line, grade.Kelvin)))) return true;
        }
        return false;
    }

    /// <summary>
    /// Every main that joins two plants, for the flow sheet: mains with a let-down valve between them are one line there, named by the hottest, as the valve is no
    /// plant and has no place on it.
    /// </summary>
    public override IEnumerable<(PhobosPipedDef good, List<(CompPhobosPlant machine, PlantPort port)> stores)> Joins()
    {
        BuildIfChanged();
        var left = new List<PipeRun>(Runs);
        while (left.Count > 0)
        {
            var whole = new List<PipeRun> { left[0] };
            left.RemoveAt(0);
            for (int i = 0; i < whole.Count; i++)
            {
                List<IPipeJoint> on = whole[i].Ports.Select(p => JointAt(p).machine).Where(joint => joint is CompPhobosLetDownValve).ToList();
                if (on.Count == 0) continue;
                List<PipeRun> beyond = left.FindAll(run => run.Ports.Any(p => on.Contains(JointAt(p).machine)));
                whole.AddRange(beyond);
                left.RemoveAll(beyond.Contains);
            }
            List<(CompPhobosPlant machine, PlantPort port)> stores = whole.SelectMany(run => run.Ports).Select(JointAt).Where(at => at.machine.Plant != null).Select(at => (at.machine.Plant!, at.port)).Distinct().ToList();
            if (stores.Select(store => store.machine).Distinct().Count() < 2) continue;
            if (whole.Select(run => Good(run.Gas)).OfType<PhobosHeatGradeDef>().OrderByDescending(grade => grade.celsius).FirstOrDefault() is { } hottest) yield return (hottest, stores);
        }
    }

    // ---- What there is ----

    void Gather(double seconds)
    {
        nets.Clear();
        givers.Clear();
        takers.Clear();
        steps.Clear();
        whoGives.Clear();
        whoTakes.Clear();
        valves.Clear();
        netOf.Clear();
        lines.Clear();
        warmed.Clear();
        met.Clear();
        losses.Clear();
        MapComponent_PhobosHeatedPipes heated = map.GetComponent<MapComponent_PhobosHeatedPipes>();
        bool anyLine = heated.AnyLine;
        foreach (PipeRun run in Runs)
        {
            if (Good(run.Gas) is not PhobosHeatGradeDef grade) continue;
            int at = nets.Count;
            var net = new HeatNet { Kelvin = grade.Kelvin };
            nets.Add(net);
            netOf[run] = net;
            foreach (PipeCell cell in run.Cells)
            {
                var place = new IntVec3(cell.X, 0, cell.Z);
                double watts = Math.Max(0, grade.lossWattsPerKelvin * (grade.celsius - GridsUtility.GetTemperature(place, map)));
                net.Loses += watts / 1000;
                losses.Add((place, at, watts));
                if (anyLine) MeetLines(heated, cell, at, grade.Kelvin);
            }
            foreach (int p in run.Ports)
            {
                (IPipeJoint joint, PlantPort port) = JointAt(p);
                if (met.Add((joint, port))) Meet(joint, port, grade, at, seconds);
            }
        }
        foreach (List<int> on in valves.Values)
        {
            foreach (int from in on)
            {
                foreach (int to in on)
                {
                    // Two valves between the same mains are one way down.
                    if (nets[from].Kelvin > nets[to].Kelvin && !steps.Exists(step => step.From == from && step.To == to)) steps.Add(new HeatStep { From = from, To = to });
                }
            }
        }
        if (lines.Count == 0) return;
        bool[] fed = HeatLedgerRule.Fed(nets, givers, steps);
        foreach ((PipeRun line, List<int> on) in lines)
        {
            int net = HeatLedgerRule.Best(on, nets, fed);
            takers.Add(new HeatTaker { Net = net, Asks = heated.AsksSteam(line, nets[net].Kelvin) });
            whoTakes.Add((null, null, line));
        }
    }

    /// <summary>A heated line whose pipe shares a cell with a main is wrapped with it there (HM111): of several mains that are hot enough, <see cref="HeatLedgerRule.Best"/> serves it.</summary>
    void MeetLines(MapComponent_PhobosHeatedPipes heated, PipeCell cell, int net, double gradeKelvin)
    {
        foreach (PipeRun line in heated.RunsAt(cell))
        {
            if (!heated.SteamServes(line, gradeKelvin)) continue;
            if (!lines.TryGetValue(line, out List<int>? on)) lines[line] = on = new List<int>();
            if (!on.Contains(net)) on.Add(net);
        }
    }

    void Meet(IPipeJoint joint, PlantPort port, PhobosHeatGradeDef grade, int net, double seconds)
    {
        if (joint is CompPhobosLetDownValve valve)
        {
            if (!valves.TryGetValue(valve, out List<int>? on)) valves[valve] = on = new List<int>();
            on.Add(net);
            return;
        }
        if (joint is IHeatTaker taker)
        {
            takers.Add(new HeatTaker { Net = net, Asks = taker.AsksHeat(grade, seconds, warmed), Rank = taker.HeatRank });
            whoTakes.Add((joint, port, null));
            return;
        }
        if (joint.Plant is not { Run: { } run } plant) return;
        if (port.role != PortRole.Takes)
        {
            double offers = port.main == "" ? plant.WasteOffer(port, grade) : run.HeatOffer(run.Spec.Device(port.main), grade.Kelvin, seconds);
            givers.Add(new HeatGiver { Net = net, Offers = offers, Burns = plant.FiredMain(port), Loose = port.main == "", Able = port.main != "" && run.FireIn(run.Spec.Device(port.main)) });
            whoGives.Add((plant, port));
        }
        if (port.role == PortRole.Gives) return;
        double asks = port.main == "" ? plant.StoreAsks(port, grade) : run.HeatAsk(run.Spec.Device(port.main), grade.Kelvin, seconds);
        takers.Add(new HeatTaker { Net = net, Asks = asks, Rank = plant.HeatRank, Spare = port.spare });
        whoTakes.Add((joint, port, null));
    }

    // ---- What passes ----

    static readonly List<int> NoMains = new();

    void Hand(double seconds)
    {
        foreach (IPipeJoint joint in Machines) joint.Plant?.BeginHeat();
        for (int g = 0; g < givers.Count; g++)
        {
            HeatGiver giver = givers[g];
            (CompPhobosPlant plant, PlantPort port) = whoGives[g];
            plant.GaveHeat(port, giver.Offers, giver.Gave, giver.Wanted, seconds);
            string grade = port.heat!.defName;
            if (giver.Gave > 0 && Seen.Wants("framework.heat-given", plant.parent, grade))
                Seen.Note("framework.heat-given", plant.parent, plant.parent.def.defName, grade, Figure("kilowatts", giver.Gave));
        }
        MapComponent_PhobosHeatedPipes heated = map.GetComponent<MapComponent_PhobosHeatedPipes>();
        for (int t = 0; t < takers.Count; t++)
        {
            HeatTaker taker = takers[t];
            (IPipeJoint? joint, PlantPort? port, PipeRun? line) = whoTakes[t];
            if (line != null)
            {
                Told(heated, line, taker);
                continue;
            }
            if (joint is IHeatTaker other) other.GetsHeat(taker.Got, seconds);
            else joint!.Plant!.TookHeat(port!, taker.There, taker.Asks, taker.Got, seconds);
            string grade = port!.heat!.defName;
            if (taker.Got > WorthNoting && Seen.Wants("framework.heat-taken", joint!.Building, grade))
                Seen.Note("framework.heat-taken", joint.Building, joint.Building.def.defName, grade, Figure("kilowatts", taker.Got));
            // Seen in play (row 3976): a tower takes spare heat, with the water that carries it off.
            if (taker.Spare && taker.Got > WorthNoting && Seen.Wants("framework.heat-shed", joint!.Building)) Seen.Note("framework.heat-shed", joint.Building, joint.Building.def.defName, null,
                new[] { new KeyValuePair<string, double>("kilowatts", taker.Got), new KeyValuePair<string, double>("outside", joint.Building.Map.mapTemperature.OutdoorTemp) });
        }
        foreach (IPipeJoint joint in Machines) joint.Plant?.EndHeat(seconds);
        // One with no pipe left beside it is on no main, and hears that too.
        foreach (IPipeJoint joint in Machines)
        {
            if (joint is CompPhobosLetDownValve valve) valve.Passes(steps, valves.TryGetValue(valve, out List<int>? on) ? on : NoMains, nets);
        }
        // What the pipes lost warms the rooms they run through, under the floor too; outdoors the game takes it nowhere.
        foreach ((IntVec3 cell, int n, double watts) in losses)
        {
            HeatNet net = nets[n];
            if (net.Lost > 0 && watts > 0) GenTemperature.PushHeat(cell, map, (float)(watts * net.Lost / net.Loses * seconds) * CompProperties_PhobosPlant.RoomHeatPerWattSecond);
        }
        Check();
    }

    /// <summary>For the test list: nothing is made or lost in the sum, and the pipes' ledger says so.</summary>
    void Check()
    {
        double given = 0, spent = 0;
        foreach (HeatNet net in nets)
        {
            given += net.Given;
            spent += net.Granted + net.Lost;
        }
        if (given <= WorthNoting) return;
        bool held = Math.Abs(given - spent) < 1e-6;
        if (Seen.WantsResult("framework.heat-balance", held, null))
            Seen.Result("framework.heat-balance", held, null, nets.Count + " mains", null, new[] { new KeyValuePair<string, double>("given", given), new KeyValuePair<string, double>("spent", spent) });
    }

    static KeyValuePair<string, double>[] Figure(string name, double value) => new[] { new KeyValuePair<string, double>(name, value) };

    /// <summary>What a pipe's main did at the last look, for its inspect text.</summary>
    public string NetText(Building_PhobosGasPipe pipe)
    {
        if (RunOf(pipe) is not { } run || !netOf.TryGetValue(run, out HeatNet? net)) return "";
        var text = new StringBuilder("PhobosHeat_Main".Translate(PlantHeatWords.Kilowatts(net.Asked).Named("ASKED"), PlantHeatWords.Kilowatts(net.Granted).Named("GIVEN")).Resolve());
        if (net.Lost > 0) text.AppendLine().Append("PhobosHeat_MainLoses".Translate(PlantHeatWords.Kilowatts(net.Lost).Named("LOST")).Resolve());
        return text.ToString();
    }
}

/// <summary>A let-down valve's properties: what they mark is all they hold.</summary>
public class CompProperties_PhobosLetDownValve : CompProperties, IPhobosHeatJointProperties
{
    public CompProperties_PhobosLetDownValve() => compClass = typeof(CompPhobosLetDownValve);
}

/// <summary>
/// The step from a hotter main to a cooler one (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM118): it joins the pipe of every grade
/// that touches it, and what the hotter has to spare goes down to the cooler. Heat never goes up.
/// </summary>
public sealed class CompPhobosLetDownValve : ThingComp, IPipeJoint
{
    static List<PlantPort>? ports;
    /// <summary>The mains it is on, the hottest first, and what went down it at the last look. Worked out at each look, so not saved.</summary>
    [Unsaved]
    readonly List<string> grades = new();
    [Unsaved]
    double passed;

    public ThingWithComps Building => parent;
    public CompPhobosPlant? Plant => null;

    public IEnumerable<PlantPort> PortsOf(PipeKind kind) => kind != PipeKind.Heat ? Enumerable.Empty<PlantPort>()
        : ports ??= DefDatabase<PhobosHeatGradeDef>.AllDefsListForReading.OrderByDescending(grade => grade.celsius)
            .Select(grade => new PlantPort { vessel = grade.defName, heat = grade, role = PortRole.Holds }).ToList();

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapComponent_PhobosPipes.For(parent.Map, PipeKind.Heat).Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapComponent_PhobosPipes.For(map, PipeKind.Heat).Remove(this);
        base.PostDeSpawn(map, mode);
    }

    internal void Passes(List<HeatStep> steps, List<int> on, List<HeatNet> nets)
    {
        grades.Clear();
        foreach (PlantPort port in PortsOf(PipeKind.Heat))
        {
            if (on.Exists(net => nets[net].Kelvin == port.heat!.Kelvin)) grades.Add(port.heat!.label);
        }
        passed = 0;
        foreach (HeatStep step in steps)
        {
            if (on.Contains(step.From) && on.Contains(step.To)) passed += step.Passed;
        }
        if (passed > 0 && Seen.Wants("framework.heat-let-down", parent))
            Seen.Note("framework.heat-let-down", parent, string.Join(" to ", grades), null, new[] { new KeyValuePair<string, double>("kilowatts", passed) });
    }

    public override string CompInspectStringExtra()
    {
        if (grades.Count < 2) return "PhobosHeat_ValveAlone".Translate().Resolve();
        return passed > 0 ? "PhobosHeat_ValvePasses".Translate(PlantHeatWords.Kilowatts(passed).Named("HEAT"), grades[0].Named("FROM"), grades[^1].Named("TO")).Resolve()
            : "PhobosHeat_ValveIdle".Translate(grades[0].Named("FROM"), grades[^1].Named("TO")).Resolve();
    }
}

/// <summary>A radiator's figures (<see cref="CompPhobosRadiator"/>). Its heat for the room, <c>energyPerSecond</c>, is the game's own field, in the game's own units.</summary>
public class CompProperties_PhobosRadiator : CompProperties_TempControl, IPhobosHeatJointProperties
{
    public PhobosHeatGradeDef? grade;
    /// <summary>The kilowatts it takes from its main when it gives the room all it can, in a room at 20 °C.</summary>
    public double kilowatts = 0.5;

    public CompProperties_PhobosRadiator() => compClass = typeof(CompPhobosRadiator);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (grade == null) yield return parentDef.defName + ": CompProperties_PhobosRadiator names no grade of heat";
        if (kilowatts <= 0 || energyPerSecond <= 0f) yield return parentDef.defName + ": CompProperties_PhobosRadiator takes or gives nothing";
    }
}

/// <summary>
/// Warms its room with warm water (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM120), to the heat its player sets as they set the
/// game's own heater's, taking only what the room needs. Its room is worked out through the game's own temperature system.
/// </summary>
public sealed class CompPhobosRadiator : CompTempControl, IHeatTaker, IBuildingMachine
{
    /// <summary>How long it goes without before the alert names it.</summary>
    const int TroubleTicks = GenDate.TicksPerHour;

    int rank = HeatTaker.UsualRank;
    // Worked out at each look: not saved.
    [Unsaved]
    double asked, got;
    [Unsaved]
    float degrees;
    [Unsaved]
    int coldSince = -1, lookedAt = -1;
    [Unsaved]
    List<PlantPort>? ports;

    public new CompProperties_PhobosRadiator Props => (CompProperties_PhobosRadiator)props;
    public ThingWithComps Building => parent;
    public CompPhobosPlant? Plant => null;
    public int HeatRank => rank;

    public IEnumerable<PlantPort> PortsOf(PipeKind kind) => kind != PipeKind.Heat ? Enumerable.Empty<PlantPort>()
        : ports ??= new List<PlantPort> { new() { vessel = "room", heat = Props.grade, role = PortRole.Takes } };

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapComponent_PhobosPipes.For(parent.Map, PipeKind.Heat).Add(this);
        MapRegistry<IBuildingMachine>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapComponent_PhobosPipes.For(map, PipeKind.Heat).Remove(this);
        MapRegistry<IBuildingMachine>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    /// <summary>
    /// What the room needs, in the game's own heater's sum (its heat is for each of the game's seconds), so a room warms from it as from the game's heater. What the
    /// radiators before it bring counts as there already, as several of the game's heaters work one after another.
    /// </summary>
    public double AsksHeat(PhobosHeatGradeDef grade, double seconds, Dictionary<Room, float> warmed)
    {
        lookedAt = Find.TickManager.TicksGame;
        float limit = (float)(Props.energyPerSecond * HeatMainRule.RadiatorShare(parent.AmbientTemperature, grade.celsius) * seconds / CompProperties_PhobosPlant.GameSecond);
        Room? room = parent.GetRoom();
        float before = room != null && warmed.TryGetValue(room, out float others) ? others : 0f;
        degrees = limit <= 0f ? 0f : Mathf.Max(0f, GenTemperature.ControlTemperatureTempChange(parent.Position, parent.Map, limit, TargetTemperature - before));
        if (room != null) warmed[room] = before + degrees;
        asked = degrees <= 0f || room == null ? 0 : Props.kilowatts * degrees * room.CellCount / (Props.energyPerSecond * seconds / CompProperties_PhobosPlant.GameSecond);
        return asked;
    }

    public void GetsHeat(double kilowatts, double seconds)
    {
        got = kilowatts;
        if (asked > 0 && got > 0 && parent.GetRoom() is { UsesOutdoorTemperature: false } room) room.Temperature += degrees * (float)(got / asked);
        if (asked > 0 && got <= 0)
        {
            if (coldSince < 0) coldSince = Find.TickManager.TicksGame;
        }
        else coldSince = -1;
        operatingAtHighPower = got > 0;
    }

    bool Joined => lookedAt >= 0 && Find.TickManager.TicksGame - lookedAt <= GenTicks.TickLongInterval;

    public void Troubles(List<string> into)
    {
        if (parent.Faction != Faction.OfPlayer || !Joined || coldSince < 0 || Find.TickManager.TicksGame - coldSince < TroubleTicks) return;
        into.Add("PhobosHeat_RadiatorCold".Translate(Props.grade!.label.Named("GRADE")).Resolve());
        if (Seen.Wants("framework.heat-short", parent, "radiator")) Seen.Note("framework.heat-short", parent, parent.def.defName, "radiator");
    }

    public bool Says(MachineLine line, out string? words)
    {
        words = null;
        return false;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        yield return new Command_Action
        {
            defaultLabel = PlantHeatWords.Served(rank),
            defaultDesc = "PhobosHeat_ServedDesc".Translate(),
            icon = PlantPictures.Served,
            action = () => Find.WindowStack.Add(new FloatMenu(PlantHeatWords.Ranks.Select(each => new FloatMenuOption(PlantHeatWords.Rank(each).CapitalizeFirst(), () => rank = each)).ToList())),
        };
    }

    public override string CompInspectStringExtra()
    {
        var text = new StringBuilder("PhobosHeat_RadiatorTarget".Translate(TargetTemperature.ToStringTemperature("F0").Named("TARGET")).Resolve());
        text.AppendLine().Append((!Joined ? "PhobosHeat_NotJoined".Translate(Props.grade!.label.Named("GRADE"))
            : asked <= 0 ? "PhobosHeat_RadiatorRests".Translate()
            : got <= 0 ? "PhobosHeat_RadiatorNone".Translate(PlantHeatWords.Kilowatts(asked).Named("ASKED"))
            : "PhobosHeat_RadiatorGets".Translate(PlantHeatWords.Kilowatts(got).Named("GOT"), PlantHeatWords.Kilowatts(asked).Named("ASKED"))).Resolve());
        return text.ToString();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref rank, "PhobosRadiator_rank", HeatTaker.UsualRank);
    }
}
