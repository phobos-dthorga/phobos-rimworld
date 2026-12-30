using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// One button inside a tile, for every selected vehicle that has it: what the game would have drawn as one button. A press acts on them all, by the
/// game's own rules (the first that can act leads, and the others follow it).
/// </summary>
public sealed class BarEntry
{
    public readonly string Id;
    /// <summary>A job asked for (Service, Diagnose), not a state: presets leave it alone, and it does not count as on.</summary>
    public readonly bool Request;
    public readonly List<Gizmo> Gizmos = new(1);

    public BarEntry(string id, bool request, Gizmo first)
    {
        Id = id;
        Request = request;
        Gizmos.Add(first);
    }

    public bool TakesIn(string id, Gizmo gizmo) => id == Id && Gizmos[0].GroupsWith(gizmo);

    /// <summary>The one drawn and pressed: the first that can act; of several switches, one still off, so a press turns them all on.</summary>
    public Gizmo Lead
    {
        get
        {
            Gizmo? lead = null;
            foreach (Gizmo gizmo in Gizmos)
            {
                if (gizmo.Disabled) continue;
                lead ??= gizmo;
                if (lead is not Command_Toggle { activateIfAmbiguous: true } first || !first.isActive()) break;
                if (gizmo is Command_Toggle toggle && !toggle.isActive()) return gizmo;
            }
            return lead ?? Gizmos[0];
        }
    }

    public bool Disabled => Lead.Disabled;
    public string? Reason => Lead.disabledReason;
    public string Label => Lead is Command command ? command.LabelCap : Id;
    public Command_Toggle? Toggle => Lead as Command_Toggle;
    public bool On => Toggle is { } toggle && toggle.isActive();

    /// <summary>Presses it, as the game's bar would; or says why it cannot be pressed.</summary>
    public void Press(Event ev)
    {
        Gizmo lead = Lead;
        if (lead.Disabled)
        {
            if (!lead.disabledReason.NullOrEmpty()) Messages.Message("DisabledCommand".Translate() + ": " + lead.disabledReason, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        foreach (Gizmo other in Gizmos)
        {
            if (other != lead && !other.Disabled && lead.InheritInteractionsFrom(other)) other.ProcessInput(ev);
        }
        lead.ProcessInput(ev);
        lead.ProcessGroupInput(ev, Gizmos);
    }
}
