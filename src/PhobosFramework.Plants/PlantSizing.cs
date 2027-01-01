using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// How much of a plant's stone was broken to one size by a crusher (Framework 0.1068.0; docs/development/machines-and-chemistry/heavy-lifts.md, HM255). Even lumps heat through
/// evenly, so while most of the store is crushed the changes of its hatch stand (<see cref="PlantHatch.sized"/>). The sum is <see cref="SizedRule"/>'s.
/// <para>Cost: nothing for a plant that was never given any.</para>
/// </summary>
public sealed class PlantSizing
{
    static readonly IReadOnlyList<PlantChange> None = Array.Empty<PlantChange>();

    readonly CompPhobosPlant plant;
    SizedStock stock;
    bool on;

    public PlantSizing(CompPhobosPlant plant) => this.plant = plant;

    /// <summary>It works faster now for it.</summary>
    public bool On => on;
    internal IReadOnlyList<PlantChange> Changes => on && Hatch is { } hatch ? hatch.sized : None;

    PlantHatch? Hatch
    {
        get
        {
            IReadOnlyList<PlantHatch> hatches = plant.Hatches;
            for (int i = 0; i < hatches.Count; i++) if (hatches[i].sized.Count > 0) return hatches[i];
            return null;
        }
    }

    /// <summary>Stone went into a store that held so much before it, in kilograms.</summary>
    internal void Fed(PlantHatch hatch, double held, double kilograms, bool sized)
    {
        if (hatch.sized.Count == 0 || (!sized && stock.Sized <= 0)) return;
        stock = stock.At(held).With(kilograms, sized);
        Decide();
    }

    internal void Look()
    {
        if (stock.Sized <= 0 || Hatch is not { } hatch) return;
        stock = stock.At(PlantHands.Stock(plant, hatch).held);
        Decide();
    }

    void Decide()
    {
        bool now = SizedRule.Counts(stock, on);
        if (now == on) return;
        on = now;
        plant.Refit();
        if (Seen.Wants("framework.plant-sized", plant.parent, on ? "on" : "off"))
            Seen.Note("framework.plant-sized", plant.parent, plant.parent.def.defName, on ? "on" : "off", new[] { new KeyValuePair<string, double>("share", stock.Share) });
    }

    internal void ExposeData()
    {
        double sized = stock.Sized, held = stock.Held;
        Scribe_Values.Look(ref sized, "PhobosPlant_sized");
        Scribe_Values.Look(ref held, "PhobosPlant_sizedOf");
        Scribe_Values.Look(ref on, "PhobosPlant_sizedOn");
        stock = new SizedStock(sized, held);
    }
}
