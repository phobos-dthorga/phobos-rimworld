using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>A plant's figures in the player's words and units, and the colours they are shown in (Framework 0.424.0).</summary>
public static class PlantWords
{
    /// <summary>A reading's value with its unit; heat in the player's own degrees.</summary>
    public static string Value(ReadingSpec reading, double value)
    {
        string format = "F" + reading.decimals;
        if (reading.kind == PlantReadingKind.Celsius) return ((float)value).ToStringTemperature(format);
        if (reading.kind == PlantReadingKind.Step) return Step(reading, value);
        return Key(reading.kind).Translate(((float)value).ToString(format).Named("VALUE")).Resolve();
    }

    /// <summary>A batch's step in words, the core's own for stepped work: "leaching, 40% done", or that nothing runs.</summary>
    static string Step(ReadingSpec reading, double value)
    {
        int step = StepRule.StepOf(value, reading.stages.Count);
        return step == 0 ? "PhobosFramework_StepsIdle".Translate().Resolve()
            : "PhobosFramework_StepsAtShare".Translate(reading.stages[step - 1].label.Named("STEP"), ((float)StepRule.Share(value)).ToStringPercent().Named("SHARE")).Resolve();
    }

    static string Key(PlantReadingKind kind) => kind switch
    {
        PlantReadingKind.Bar or PlantReadingKind.HoldsBar => "PhobosPlant_Bar",
        PlantReadingKind.Kilograms => "PhobosPlant_Kilograms",
        PlantReadingKind.FlowPerDay or PlantReadingKind.MadePerDay => "PhobosPlant_KilogramsPerDay",
        PlantReadingKind.Kilowatts => "PhobosPlant_Kilowatts",
        PlantReadingKind.KilowattHoursPerKilogram => "PhobosPlant_KilowattHoursPerKilogram",
        _ => "PhobosPlant_Percent",
    };

    public static Color Colour(ReadingStage? stage) => stage?.level switch
    {
        null => Color.white,
        ReadingLevel.Watch => PhobosWidgets.Caution,
        ReadingLevel.Trouble => PhobosWidgets.Bad,
        _ => PhobosWidgets.Good,
    };

    /// <summary>What it does or what stops it, in a few words (Framework 0.1025.0).</summary>
    public static string Cause(PlantCause cause) => (cause switch
    {
        PlantCause.Working => "PhobosPlant_CauseWorking".Translate(),
        PlantCause.SwitchedOff => "PhobosPlant_CauseSwitchedOff".Translate(),
        PlantCause.NoPower => "PhobosPlant_CauseNoPower".Translate(),
        PlantCause.Broken => "PhobosPlant_CauseBroken".Translate(),
        PlantCause.Hands => "PhobosPlant_CauseHands".Translate(),
        PlantCause.Full => "PhobosPlant_CauseFull".Translate(),
        PlantCause.NoFeed => "PhobosPlant_CauseNoFeed".Translate(),
        PlantCause.Warming => "PhobosPlant_CauseWarming".Translate(),
        PlantCause.NoTakers => "PhobosPlant_CauseNoTakers".Translate(),
        PlantCause.Turnaround => "PhobosPlant_CauseTurnaround".Translate(),
        PlantCause.SparesBatteries => "PhobosPlant_CauseSparesBatteries".Translate(),
        PlantCause.NoHeat => "PhobosPlant_CauseNoHeat".Translate(),
        PlantCause.NotCalled => "PhobosPlant_CauseNotCalled".Translate(),
        _ => "PhobosPlant_CauseStore".Translate(),
    }).Resolve();

    public static Color CauseColour(PlantCause cause) => cause switch
    {
        PlantCause.Working => PhobosWidgets.Good,
        PlantCause.Broken => PhobosWidgets.Bad,
        PlantCause.None or PlantCause.SwitchedOff => PhobosWidgets.Off,
        _ => PhobosWidgets.Caution,
    };

    /// <summary>What the whole plant is doing, in a few words, and its colour.</summary>
    public static (string words, Color colour) State(CompPhobosPlant comp, PlantRun run) =>
        run.Stopped ? (PlantTurnaround.StageLabel(comp.Turnaround.Stage).CapitalizeFirst(), PhobosWidgets.Caution)
        : run.EasedOff && comp.HasPower ? ("PhobosPlant_StateEasedOff".Translate(), PhobosWidgets.Caution)
        : run.ShutOff && !run.EasedOff && run.Resting ? ("PhobosPlant_StateOff".Translate(), PhobosWidgets.Off)
        : run.WantsLighting() ? ("PhobosPlant_StateFireOut".Translate(), PhobosWidgets.Caution)
        : comp.Tripped ? ("PhobosPlant_StateTripped".Translate(), PhobosWidgets.Caution)
        : !comp.HasPower ? ("PhobosPlant_StateNoPower".Translate(), PhobosWidgets.Caution)
        : run.Batch?.Waiting is { } need ? (need.waits, PhobosWidgets.Caution)
        : run.Resting ? ("PhobosPlant_StateAtRest".Translate(), PhobosWidgets.Off)
        : comp.EasedTo is { } eased ? ("PhobosPlant_StateEased".Translate(eased.Named("SETTING")), PhobosWidgets.Caution)
        : ("PhobosPlant_StateAtWork".Translate(), PhobosWidgets.Good);
}
