using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A plant that turns itself down before the batteries on its power line run flat (Framework 0.1029.0; docs/development/machines-and-chemistry/cell-hall.md, HM152;
/// the shared rule "stored charge is never flattened by surprise"). It goes down its own setting a step at a time, says so, and comes back by itself. The player's
/// choice stands and is never changed: only what the plant works at is. It reads the machines' one sum of a net's batteries (<see cref="MachineShedding"/>), and
/// steps where a machine on the model goes out whole.
/// </summary>
public partial class CompPhobosPlant
{
    /// <summary>A message about it comes at most this often.</summary>
    const int EaseMessageTicks = 6 * GenDate.TicksPerHour;
    const string EasedLine = "PhobosEased.", EaseUpLine = "PhobosEaseUp.", EaseBackLine = "PhobosEaseBack";

    int easedSteps;
    bool keepOn;
    [Unsaved]
    int easeSaid = -1;
    [Unsaved]
    int easeSaidSteps;
    [Unsaved]
    CompFlickable? flick;

    static readonly object EasedLampKey = new();

    /// <summary>Whether it is a plant that turns itself down: it has a setting for it, and a power connection of its own.</summary>
    public bool Eases => power != null && Props.plant is { } def && def.plant.EaseControl >= 0;

    /// <summary>The player's switch is on, or it has none.</summary>
    bool SwitchedOn => (flick ??= parent.GetComp<CompFlickable>()) is not { SwitchIsOn: false };

    /// <summary>The player's order to keep it as it is set, however low the batteries fall. Saved.</summary>
    public bool KeepOn
    {
        get => keepOn;
        set
        {
            keepOn = value;
            if (Run is { } plant) LookAtBatteries(plant, StoppedByStage() || plant.Stopped);
        }
    }

    /// <summary>What it has turned itself down to, in the setting's own word, or null while it works as the player set it.</summary>
    public string? EasedTo => Run is { Eased: true } plant && plant.Spec.EaseControl is var control ? plant.Spec.controls[control].options[plant.Option(control)].label : null;

    /// <param name="stopped">It is shut for its turnaround or stopped by a fault: it draws nothing for another reason, so nothing is said.</param>
    void LookAtBatteries(PlantRun plant, bool stopped)
    {
        if (power == null || plant.Spec.EaseControl is not (>= 0 and var control)) return;
        // As it stood at the last look, or was saved: standing there still after a load is no news.
        plant.EaseTo(easedSteps);
        int before = plant.Option(control), stepsBefore = easedSteps;
        // Whether it was the batteries that said so, not the player's order or a power line that has none.
        bool read = false;
        if (keepOn || power.PowerNet == null || !SwitchedOn) easedSteps = 0;
        // Its own engine turns it, at the first step down.
        else if (!power.PowerOn && StandbyDrives) easedSteps = 1;
        // Without power there is nothing to read: a line that went flat is looked at again when it comes back.
        else if (power.PowerOn)
        {
            (double share, bool charging)? batteries = MachineShedding.Batteries(power.PowerNet);
            read = batteries != null;
            easedSteps = batteries is { } now ? PlantEaseRule.Steps(now.share, now.charging, plant.Spec.controls[control].easesTo.Count, easedSteps) : 0;
        }
        plant.EaseTo(easedSteps);
        if (plant.EasedOff && !stopped) Effects.BuildingFx.ShedLamp(parent, EasedLampKey);
        else Effects.BuildingFx.DropLamp(parent, EasedLampKey);
        if (stopped || !read || plant.Option(control) == before) return;
        if (easedSteps < stepsBefore) SayBack(plant, control);
        else SayEased(plant, control);
    }

    /// <summary>The batteries have charged past where it went down: to the player's setting, or the first step of the way there.</summary>
    void SayBack(PlantRun plant, int control)
    {
        if (plant.Eased)
        {
            Record(EaseUpLine + plant.Spec.controls[control].options[plant.Option(control)].key, MachineLine.ServicedStage);
            return;
        }
        Record(EaseBackLine, MachineLine.ServicedStage);
        if (Seen.Wants("framework.plant-eased", parent, "back")) Seen.Note("framework.plant-eased", parent, parent.def.defName, "back");
    }

    void SayEased(PlantRun plant, int control)
    {
        ControlOption option = plant.Spec.controls[control].options[plant.Option(control)];
        Record(EasedLine + option.key, MachineLine.ServicedStage);
        string variant = option.off ? "off" : "down";
        if (Seen.Wants("framework.plant-eased", parent, variant)) Seen.Note("framework.plant-eased", parent, parent.def.defName, variant);
        int now = Find.TickManager.TicksGame;
        // Going off is told even soon after going down: it is worse.
        if (parent.Faction != Faction.OfPlayer || (easeSaid >= 0 && now - easeSaid < EaseMessageTicks && easedSteps <= easeSaidSteps)) return;
        (easeSaid, easeSaidSteps) = (now, easedSteps);
        Messages.Message((option.off ? "PhobosPlant_EasedOffMessage".Translate(parent.LabelShort.Named("MACHINE"))
            : "PhobosPlant_EasedMessage".Translate(parent.LabelShort.Named("MACHINE"), option.label.Named("SETTING"))).Resolve(), parent, MessageTypeDefOf.CautionInput);
    }

    /// <summary>Its line in the inspect text, and at the alert where it has gone off; or null.</summary>
    string? EasedLineNow() => Run is not { Eased: true, Stopped: false } plant ? null
        : plant.EasedOff ? "PhobosPlant_EasedOffLine".Translate().Resolve() : "PhobosPlant_EasedLine".Translate(EasedTo!.Named("SETTING")).Resolve();

    /// <summary>A line of the log about it in words, or null for any other.</summary>
    static string? EasedWords(PlantSpec spec, string quantity)
    {
        if (quantity == EaseBackLine) return "PhobosPlant_LogEaseBack".Translate().Resolve();
        bool up = quantity.StartsWith(EaseUpLine);
        if ((!up && !quantity.StartsWith(EasedLine)) || spec.EaseControl is not (>= 0 and var control)) return null;
        ControlOption? option = spec.controls[control].options.Find(each => each.key == quantity[(up ? EaseUpLine : EasedLine).Length..]);
        if (up && option != null) return "PhobosPlant_LogEaseUp".Translate(option.label.Named("SETTING")).Resolve();
        return option == null ? null : option.off ? "PhobosPlant_LogEasedOff".Translate().Resolve() : "PhobosPlant_LogEased".Translate(option.label.Named("SETTING")).Resolve();
    }

    void ExposeEasing()
    {
        Scribe_Values.Look(ref easedSteps, "PhobosPlant_easedSteps");
        Scribe_Values.Look(ref keepOn, "PhobosPlant_keepOn");
    }
}
