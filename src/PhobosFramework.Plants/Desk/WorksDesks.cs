using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Computing;
using Phobos.Framework.Environment;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// The control desk (Framework 0.1036.0; docs/development/machines-and-chemistry/running-a-works.md, HM340 to HM343): any computer somebody can sit at, joined by
/// data cable to any one machine of a works, reaches the whole of it. Which works a computer reaches, why it reaches none, and the order a whole works is stopped or
/// started in. The figures are <see cref="WorksOrderRule"/>'s, and what is under way <see cref="MapComponent_PhobosWorksDesks"/>'s.
/// </summary>
public static class WorksDesks
{
    /// <summary>A computer of the colony's that somebody can sit at: a server rack has no seat.</summary>
    public static bool Is(Thing thing) => thing.def.hasInteractionCell && thing.Faction == Faction.OfPlayer && thing.TryGetComp<CompPhobosDataPort>() is { Props.kind: DataDeviceKind.Machine };

    /// <summary>The computers on a map that could be a control desk.</summary>
    public static IEnumerable<Thing> On(Map map) =>
        map.GetComponent<MapComponent_PhobosDataNet>()?.Ports.Where(port => Is(port.parent)).Select(port => (Thing)port.parent) ?? Enumerable.Empty<Thing>();

    /// <summary>Whether the colony has a machine that does something on this map: no control desk is offered without one.</summary>
    static bool AnyWorks(Map map)
    {
        IReadOnlyList<CompPhobosPlant> plants = MapRegistry<CompPhobosPlant>.On(map);
        for (int i = 0; i < plants.Count; i++)
        {
            if (plants[i].HasSwitch && plants[i].parent.Faction == Faction.OfPlayer) return true;
        }
        return false;
    }

    /// <summary>The works this computer reaches now, each the whole of it; none, with why.</summary>
    public static (IReadOnlyList<List<CompPhobosPlant>> works, string? why) Reach(Thing desk) =>
        desk is { Spawned: true } && MapComponent_PhobosWorksDesks.For(desk.Map) is { } desks ? desks.Reach(desk) : (Array.Empty<List<CompPhobosPlant>>(), "PhobosDesk_Off".Translate().Resolve());

    /// <summary>The same, worked out afresh.</summary>
    internal static (IReadOnlyList<List<CompPhobosPlant>> works, string? why) ReachNow(Thing desk)
    {
        var works = new List<List<CompPhobosPlant>>();
        if (!desk.Spawned || (desk.TryGetComp<CompPhobosMachine>() is { } machine && (!machine.Running || machine.Shed))) return (works, "PhobosDesk_Off".Translate().Resolve());
        if (desk.TryGetComp<CompPhobosDataPort>() is not { } port || desk.Map.GetComponent<MapComponent_PhobosDataNet>() is not { } net) return (works, "PhobosDesk_NoCable".Translate().Resolve());
        if (port.Network(out DataDeviceFault fault) is not { } network)
        {
            return (works, (fault == DataDeviceFault.NoCard ? "PhobosDesk_NoCard".Translate() : fault == DataDeviceFault.SwitchOff ? "PhobosDesk_SwitchOff".Translate() : "PhobosDesk_NoCable".Translate()).Resolve());
        }
        foreach (CompPhobosDataPort other in net.On(network))
        {
            if (other.Props.kind != DataDeviceKind.Works || other.parent.GetComp<CompPhobosPlant>() is not { Run: not null } plant || plant.parent.Faction != desk.Faction) continue;
            if (!works.Exists(one => one.Contains(plant))) works.Add(WorksSheet.Members(plant));
        }
        // A tank by itself is no works.
        works.RemoveAll(one => !one.Exists(plant => plant.HasSwitch));
        return works.Count > 0 ? (works, null) : (works, "PhobosDesk_NoWorks".Translate().Resolve());
    }

    // ---- The button ----

    public static Gizmo? Button(Thing computer)
    {
        if (!computer.Spawned || !Is(computer) || !AnyWorks(computer.Map)) return null;
        string? why = Reach(computer).why;
        return new Command_Action
        {
            defaultLabel = "PhobosDesk_Button".Translate(),
            defaultDesc = "PhobosDesk_ButtonDesc".Translate(),
            icon = PlantPictures.Button,
            Disabled = why != null,
            disabledReason = why,
            action = () => Window_PhobosWorksDesk.Toggle(computer),
        };
    }

    // ---- A whole works ----

    /// <summary>
    /// The steps in which a works would be stopped or started now, only the machines there is something to do at. A start sets going what a desk stopped; where a desk
    /// stopped nothing, everything that is switched off.
    /// </summary>
    public static List<List<CompPhobosPlant>> Steps(List<CompPhobosPlant> works, bool starts)
    {
        if (works.Count == 0 || !works[0].parent.Spawned) return new List<List<CompPhobosPlant>>();
        WorksSheet sheet = WorksSheet.Of(works[0]);
        bool any = starts && sheet.Faces.Exists(face => face.Plant is { StoppedFromDesk: true });
        bool Wanted(CompPhobosPlant plant) => starts ? any ? plant.StoppedFromDesk : plant.SwitchedRightOff && plant.DeskStart != null : plant.DeskStop != null;
        List<OrderTurn?> turns = sheet.Faces.ConvertAll(face => face.Plant is { Run: { } run } plant && Wanted(plant) ? WorksOrderRule.Turn(run.Spec) : (OrderTurn?)null);
        List<List<int>> steps = WorksOrderRule.Steps(turns, sheet.Streams);
        if (starts) steps.Reverse();
        return steps.ConvertAll(step => step.ConvertAll(unit => sheet.Faces[unit].Plant!));
    }

    // ---- Words ----

    /// <summary>"about 3 hours", to the quarter hour under two.</summary>
    public static string TimeWords(double hours) =>
        ((int)(GenDate.TicksPerHour * (hours < 2 ? Math.Max(0.25, Math.Round(hours * 4) / 4) : Math.Round(hours)))).ToStringTicksToPeriod(allowSeconds: false);

    /// <summary>A works by its machines: "lime kiln and 6 more".</summary>
    public static string Name(List<CompPhobosPlant> works)
    {
        string first = (works.Find(plant => plant.HasSwitch) ?? works[0]).parent.def.label.CapitalizeFirst();
        return works.Count == 1 ? first : "PhobosDesk_WorksName".Translate(first.Named("UNIT"), (works.Count - 1).Named("MORE")).Resolve();
    }

    /// <summary>The machines of one step by name, those of a kind counted.</summary>
    public static string StepWords(IEnumerable<string> names) =>
        names.GroupBy(name => name).Select(alike => alike.Count() == 1 ? alike.Key : alike.Key + " x" + alike.Count()).ToCommaList(useAnd: true);
}
