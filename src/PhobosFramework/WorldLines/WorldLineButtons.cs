using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>The pictures of a kind of line's work buttons.</summary>
public sealed record WorldLineIcons(Texture2D Lay, Texture2D Mend, Texture2D Tend, Texture2D TakeDown, Texture2D Stop)
{
    public Texture2D Of(LineWorkKind kind) => kind switch { LineWorkKind.Lay => Lay, LineWorkKind.Mend => Mend, LineWorkKind.Tend => Tend, _ => TakeDown };
}

[StaticConstructorOnStartup]
public static class WorldLineTextures
{
    public static readonly Texture2D Machines = ContentFinder<Texture2D>.Get("Phobos/Framework/UI/PowerLines/LineMachines", reportFailure: false) ?? BaseContent.WhiteTex;
}

/// <summary>A caravan's buttons for the work along any kind of line (Framework 0.849.0; docs/development/world-lines.md, WL9). Presentation only: <see cref="WorldLineWorks{TStretch}"/> decides.</summary>
public static class WorldLineButtons
{
    public static IEnumerable<Gizmo> ForCaravan<TStretch>(WorldLineWorks<TStretch> works, Caravan caravan, WorldLineIcons icons) where TStretch : class, IWorldStretch
    {
        LineJob? busy = works.JobOf(caravan);
        if (busy != null)
        {
            yield return new Command_Action
            {
                defaultLabel = works.Say("Stop"),
                // What it does now stands here too: not every caravan panel shows the line of text about it.
                defaultDesc = works.Say("StopDesc") + "\n\n" + works.JobText(busy),
                icon = icons.Stop,
                action = () => works.Stop(caravan),
            };
            yield return new Command_Toggle
            {
                defaultLabel = "PhobosLines_Machines".Translate(),
                defaultDesc = "PhobosLines_MachinesDesc".Translate(PhobosWorldLineRulesDef.Current.fuelKept.ToStringPercent().Named("SHARE")).Resolve() + (busy.machines == null ? "" : "\n\n" + busy.machines),
                icon = WorldLineTextures.Machines,
                isActive = () => !busy.byHand,
                toggleAction = () => works.UseMachines(busy, busy.byHand),
            };
        }
        foreach (LineWorkKind kind in works.Open())
        {
            if (busy?.kind == kind) continue;
            (string label, string text) = works.WorkText(kind);
            var command = new Command_Action
            {
                defaultLabel = label,
                defaultDesc = text,
                icon = icons.Of(kind),
                action = () => works.Begin(caravan, kind),
            };
            if (works.Refusal(caravan, kind) is { } why)
            {
                // Going over a line is offered only where one is at hand: on any other tile it would be one more grey button.
                if (kind == LineWorkKind.Tend) continue;
                command.Disable(why);
            }
            yield return command;
        }
    }
}
