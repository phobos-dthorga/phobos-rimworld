using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// A machine's readings as the kit's dials, and its picture as the kit's stage takes it (Framework 0.910.0): what the Machine tab and the parts
/// window share. Each dial's colour and marks come from the reading's own stages, so they are never written a second time.
/// </summary>
public static class MachineDials
{
    /// <summary>How far past its stopping point a temperature's dial runs, so a machine at that point is not at the dial's end [A].</summary>
    const double PastStop = 1.2;

    /// <summary>What a stage means, in the kit's colours.</summary>
    public static Color ColourOf(StageSpec? stage) => stage == null ? KitColours.Good : stage.Severe ? KitColours.Bad : stage.notable ? KitColours.Caution : KitColours.Good;

    /// <summary>Each shown reading of a system that is a share of something.</summary>
    public static void OfShares(MachineContext context, List<KitDial> into)
    {
        MachineSystemState state = context.Machine;
        List<QuantitySpec> quantities = state.Spec.quantities;
        for (int q = 0; q < quantities.Count; q++)
        {
            if (!quantities[q].hidden && quantities[q].unit == QuantityUnit.Fraction) into.Add(Of(context, q));
        }
    }

    /// <summary>One reading as a dial over its own span.</summary>
    public static KitDial Of(MachineContext context, int quantity)
    {
        MachineSystemState state = context.Machine;
        QuantitySpec spec = state.Spec.quantities[quantity];
        double value = state.values[quantity];
        string words = state.Spec.Worker.Words(context, quantity, value) ?? MachineWords.Reading(spec, value);
        return new KitDial(spec.label.CapitalizeFirst(), words, ShareOf(spec, value))
        {
            Colour = spec.stages.Count == 0 ? KitColours.Quiet : ColourOf(state.CurrentStage(quantity)),
            Marks = MarksOf(spec),
            Tip = spec.description,
        };
    }

    static float ShareOf(QuantitySpec spec, double value) => Mathf.Clamp01((float)((value - spec.min) / Mathf.Max(1e-6f, spec.max - spec.min)));

    /// <summary>Where a reading's stages worth a look begin, or end for one that begins at the reading's foot.</summary>
    static List<KitDialMark>? MarksOf(QuantitySpec spec)
    {
        List<KitDialMark>? marks = null;
        foreach (StageSpec stage in spec.stages)
        {
            if (!stage.notable && !stage.Severe) continue;
            float at = !float.IsNaN(stage.from) && ShareOf(spec, stage.from) > 0.01f ? stage.from : stage.to;
            if (float.IsNaN(at) || ShareOf(spec, at) is <= 0.01f or >= 0.99f) continue;
            (marks ??= new()).Add(new KitDialMark(ShareOf(spec, at), ColourOf(stage)));
        }
        return marks;
    }

    /// <summary>How hot a machine's parts run, against where it slows and stops for heat (MH3, MH4); dark with no temperature to give.</summary>
    public static KitDial Heat(string label, string? tip, double? partC, MachineHeatFigures figures, bool slows)
    {
        double span = figures.StopsAtC * PastStop;
        return new KitDial(label, partC is { } c ? ((float)c).ToStringTemperature("F0") : "PhobosFramework_DialNoFigure".Translate().Resolve(),
            partC is { } at ? Mathf.Clamp01((float)(at / span)) : float.NaN)
        {
            Colour = !slows || partC < figures.SlowsFromC ? KitColours.Good : partC < figures.StopsAtC ? KitColours.Caution : KitColours.Bad,
            Marks = slows
                ? new[] { new KitDialMark((float)(figures.SlowsFromC / span), KitColours.Caution), new KitDialMark((float)(figures.StopsAtC / span), KitColours.Bad) }
                : null,
            Tip = tip,
        };
    }

    /// <summary>A machine's share of full speed; dark with none to give.</summary>
    public static KitDial Speed(string label, string? tip, double? share) =>
        new(label, share is { } s ? ((float)s).ToStringPercent() : "PhobosFramework_DialNoFigure".Translate().Resolve(), share is { } at ? (float)at : float.NaN)
        {
            Colour = share <= 0 ? KitColours.Bad : share < 0.9999 ? KitColours.Caution : KitColours.Good,
            Tip = tip,
        };

    /// <summary>A machine's picture with this many parts in it, or as it stands for none given: how full it is where it is drawn so, else its own.</summary>
    public static (Texture Picture, Color Tint) PictureOf(CompPhobosMachine machine, int? parts = null)
    {
        if (machine.FillPicture(machine.FillStep(parts ?? machine.Parts.Count)) is { } fill) return (fill.material.mainTexture, Color.white);
        ThingDef def = machine.parent.def;
        return (KitIcons.Or(def.uiIcon), def.uiIconColor);
    }
}
