using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Verse;

namespace Phobos.Framework.WorldLines;

[StaticConstructorOnStartup]
public static class WorldLineTextures
{
    public static readonly Texture2D Machines = ContentFinder<Texture2D>.Get("Phobos/Framework/UI/PowerLines/LineMachines", reportFailure: false) ?? BaseContent.WhiteTex;
    public static readonly Texture2D Fetch = ContentFinder<Texture2D>.Get("Phobos/Framework/UI/PowerLines/LineFetch", reportFailure: false) ?? BaseContent.WhiteTex;
}

/// <summary>The buttons for any kind of line (Framework 0.849.0; docs/development/world-lines.md, WL4 and WL9). Presentation only: <see cref="WorldLineNet{TStretch}"/> decides.</summary>
public static class WorldLineButtons
{
    /// <summary>Plans a line from a tile. Greyed out with <paramref name="refusal"/>, where there is one.</summary>
    public static Command_Action Plan(IWorldLineNet net, PlanetTile from, string? refusal = null)
    {
        WorldLineTexts texts = net.Kind.Texts;
        var command = new Command_Action
        {
            defaultLabel = texts.Of("Plan"),
            defaultDesc = texts.Of("PlanDesc"),
            icon = net.Kind.pictures.Plan,
            action = () => WorldLinePlanner.Begin(net, from),
        };
        if (refusal != null) command.Disable(refusal);
        else if (!WorldPlaces.OnSurface(from)) command.Disable(texts.Of("NoGround"));
        else if (net.Kind.ground.water == LineWater.Only && !WorldLineRoutes.CanEnd(net.Kind, from)) command.Disable(texts.Of("NoShore"));
        return command;
    }

    /// <summary>A caravan's buttons for the work along a kind of line.</summary>
    public static IEnumerable<Gizmo> ForCaravan<TStretch>(WorldLineNet<TStretch> net, Caravan caravan) where TStretch : WorldStretch, new()
    {
        LineJob? busy = net.JobOf(caravan);
        if (busy != null)
        {
            yield return new Command_Action
            {
                defaultLabel = net.Texts.Of("Stop"),
                // What it does now stands here too: not every caravan panel shows the line of text about it.
                defaultDesc = net.Texts.Of("StopDesc") + "\n\n" + net.JobText(busy),
                icon = net.Kind.pictures.Stop,
                action = () => net.Stop(caravan),
            };
            yield return new Command_Toggle
            {
                defaultLabel = "PhobosLines_Machines".Translate(),
                defaultDesc = "PhobosLines_MachinesDesc".Translate(PhobosWorldLineRulesDef.Current.fuelKept.ToStringPercent().Named("SHARE")).Resolve() + (busy.machines == null ? "" : "\n\n" + busy.machines),
                icon = WorldLineTextures.Machines,
                isActive = () => !busy.byHand,
                toggleAction = () => net.UseMachines(busy, busy.byHand),
            };
            if (CrewFetch.HasAny(caravan))
                yield return new Command_Toggle
                {
                    defaultLabel = "PhobosLines_Fetch".Translate(),
                    defaultDesc = "PhobosLines_FetchDesc".Translate().Resolve() + (busy.fetching == null ? "" : "\n\n" + busy.fetching),
                    icon = WorldLineTextures.Fetch,
                    isActive = () => !busy.staysTogether,
                    toggleAction = () => net.SendForMore(busy, busy.staysTogether),
                };
        }
        foreach (LineWorkKind kind in net.Open())
        {
            if (busy?.kind == kind) continue;
            var command = new Command_Action
            {
                defaultLabel = net.Texts.Work(kind),
                defaultDesc = net.Texts.WorkDesc(kind),
                icon = net.Kind.pictures.Of(kind),
                action = () => net.Begin(caravan, kind),
            };
            if (net.Refusal(caravan, kind) is { } why)
            {
                // Going over a line is offered only where one is at hand: on any other tile it would be one more grey button.
                if (kind == LineWorkKind.Tend) continue;
                command.Disable(why);
            }
            yield return command;
        }
    }
}

public class WorldObjectCompProperties_PhobosWorldLines : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosWorldLines() => compClass = typeof(WorldObjectComp_PhobosWorldLines);
}

/// <summary>Puts the buttons of the lines written in XML on a caravan and on a home, and a caravan's work on its line of text (Framework 0.853.0). It saves nothing and does nothing each tick.</summary>
public class WorldObjectComp_PhobosWorldLines : WorldObjectComp
{
    public override IEnumerable<Gizmo> GetGizmos()
    {
        if (parent.Faction != Faction.OfPlayer || Find.WorldSelector.SingleSelectedObject != parent || WorldComponent_PhobosWorldLines.Current is not { } lines) yield break;
        foreach (WorldLineNet net in lines.Nets)
        {
            if (!net.Offered) continue;
            if (net.InUse && parent is Caravan caravan)
                foreach (Gizmo gizmo in WorldLineButtons.ForCaravan(net, caravan)) yield return gizmo;
            yield return WorldLineButtons.Plan(net, parent.Tile, net.PlanRefusal(parent.Tile));
            if (net.All.Count == 0) continue;
            yield return new Command_Action
            {
                defaultLabel = net.Texts.Of("Open"),
                defaultDesc = net.Texts.Of("OpenDesc"),
                icon = net.Kind.pictures.Window,
                action = () => Window_PhobosWorldLines.Open(net),
            };
        }
    }

    public override string CompInspectStringExtra() =>
        parent is Caravan caravan && WorldComponent_PhobosWorldLines.Current is { } lines
            ? string.Join("\n", lines.Nets.Select(net => net.JobOf(caravan) is { } job ? net.JobText(job) : null).Where(static text => text != null)) : "";
}
