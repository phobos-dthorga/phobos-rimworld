using System;
using System.Collections.Generic;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// What a plant keeps of the control desk (Framework 0.1036.0; docs/development/machines-and-chemistry/running-a-works.md, HM340 to HM343): when somebody last
/// looked at its gauges, which of them they saw on their way to trouble, and the setting it stood at when a desk stopped it, so a desk can set it going again as it was.
/// </summary>
public partial class CompPhobosPlant
{
    /// <summary>Somebody looks at a works this often [O], ticks: six hours.</summary>
    public const int WatchTicks = 6 * GenDate.TicksPerHour;
    const double LooksPerHour = GenDate.TicksPerHour / (double)LookTicks;
    const string DeskStoppedLine = "PhobosDesk.stopped", DeskStartedLine = "PhobosDesk.started";

    int watchedTick = -1;
    double watchedAhead;
    string watchedBy = "";
    /// <summary>The readings named at the last look that are still on their way, by key.</summary>
    List<string> drifting = new();
    /// <summary>The option its switch stood at when a desk stopped it; none once it is started, or the player sets it by hand.</summary>
    string deskLeft = "";
    /// <summary>The named drifts as they stand at this look: worked out again from the saved keys.</summary>
    [Unsaved]
    readonly List<(int reading, Drift drift)> drifts = new();

    // ---- The watch ----

    public int WatchedTick => watchedTick;
    public double WatchedAhead => watchedAhead;
    public string WatchedBy => watchedBy;
    public IReadOnlyList<(int reading, Drift drift)> Drifts => drifts;

    /// <summary>There is something to watch: it is no mere tank, and it is hot or at work.</summary>
    public bool WorthWatching => Readings.Count > 0 && Run is { Resting: false, ShutOff: false, Stopped: false, Spec.devices.Count: > 0 };

    public bool WatchDue => WorthWatching && (watchedTick < 0 || Find.TickManager.TicksGame - watchedTick >= WatchTicks);

    Drift? DriftOf(int reading) =>
        WorthWatching && Readings[reading].kind != PlantReadingKind.Step && History(reading) is { } samples ? DriftRule.Of(samples, LooksPerHour, Readings[reading].stages) : null;

    /// <summary>Somebody at a desk looks at every gauge. Returns the readings they name that were not named already.</summary>
    public List<int> Watch(string by, double ahead)
    {
        (watchedTick, watchedBy, watchedAhead) = (Find.TickManager.TicksGame, by, ahead);
        var news = new List<int>();
        var named = new List<string>();
        for (int i = 0; i < Readings.Count; i++)
        {
            if (DriftOf(i) is not { } drift || drift.Hours > ahead) continue;
            named.Add(Readings[i].key);
            if (!drifting.Contains(Readings[i].key)) news.Add(i);
        }
        drifting = named;
        LookAtDrifts();
        return news;
    }

    /// <summary>Once a look, for the readings named only: how long each has now, and those that turned back or got there are named no more.</summary>
    void LookAtDrifts()
    {
        drifts.Clear();
        for (int i = drifting.Count - 1; i >= 0; i--)
        {
            int reading = Props.plant!.plant.Reading(drifting[i]);
            if (reading >= 0 && DriftOf(reading) is { } drift) drifts.Add((reading, drift));
            else drifting.RemoveAt(i);
        }
    }

    /// <summary>"Shaft heat will be too hot in about 3 hours."</summary>
    public string DriftWords(int reading, Drift drift) => "PhobosDesk_Drift".Translate(Readings[reading].label.CapitalizeFirst().Named("READING"),
        Readings[reading].stages[drift.Stage].label.Named("STAGE"), WorksDesks.TimeWords(drift.Hours).Named("TIME")).Resolve();

    // ---- Run from a desk ----

    /// <summary>The setting it is stopped and started by, or null for a plant with none (a tank).</summary>
    ControlSpec? DeskSwitch(out int control)
    {
        control = Run is { } plant ? WorksOrderRule.Switch(plant.Spec) : -1;
        return control < 0 ? null : Run!.Spec.controls[control];
    }

    public bool HasSwitch => DeskSwitch(out _) != null;

    /// <summary>What its switch is set to, in the setting's own word, or null for a plant with none.</summary>
    public string? SettingWords => DeskSwitch(out int control) is { } spec ? spec.options[Run!.Chosen[control]].label : null;

    /// <summary>What stopping it from a desk sets it to, or null where it stands already.</summary>
    public ControlOption? DeskStop => DeskSwitch(out int control) is { } spec && !WorksOrderRule.Stands(spec.options[Run!.Chosen[control]]) ? spec.options[WorksOrderRule.Stopped(spec)] : null;

    /// <summary>What starting it from a desk sets it to: as it stood when a desk stopped it, else as it starts, else its most. Null where it works already.</summary>
    public ControlOption? DeskStart
    {
        get
        {
            if (DeskSwitch(out int control) is not { } spec || !WorksOrderRule.Stands(spec.options[Run!.Chosen[control]])) return null;
            bool Goes(ControlOption option) => !WorksOrderRule.Stands(option) && Allows(option);
            return spec.options.Find(option => option.key == deskLeft && Goes(option)) ?? (Goes(spec.options[spec.Start]) ? spec.options[spec.Start] : spec.options.FindLast(Goes));
        }
    }

    /// <summary>A desk stopped it, and nobody has set it since.</summary>
    public bool StoppedFromDesk => deskLeft != "" && DeskStart != null;
    /// <summary>It is switched off, not only kept warm.</summary>
    public bool SwitchedRightOff => DeskSwitch(out int control) is { } spec && spec.options[Run!.Chosen[control]].off;

    /// <summary>Stops or starts it from a desk; false where there was nothing to change.</summary>
    public bool RunFromDesk(bool starts)
    {
        if ((starts ? DeskStart : DeskStop) is not { } to || DeskSwitch(out int control) is not { } spec) return false;
        string from = spec.options[Run!.Chosen[control]].key;
        Choose(control, spec.options.IndexOf(to));
        deskLeft = starts ? "" : from;
        Record(starts ? DeskStartedLine : DeskStoppedLine, MachineLine.ServicedStage);
        string variant = starts ? "started" : to.rests ? "kept warm" : "stopped";
        if (Seen.Wants("framework.desk-switched", parent, variant)) Seen.Note("framework.desk-switched", parent, parent.def.defName + " " + from + " to " + to.key, variant);
        return true;
    }

    /// <summary>The player has set a control: what a desk remembers of its switch no longer holds.</summary>
    void ChosenByHand(int control)
    {
        if (deskLeft != "" && DeskSwitch(out int own) != null && own == control) deskLeft = "";
    }

    static string? DeskWords(string quantity) => quantity == DeskStoppedLine ? "PhobosDesk_LogStopped".Translate().Resolve() : quantity == DeskStartedLine ? "PhobosDesk_LogStarted".Translate().Resolve() : null;

    /// <summary>For the dev mode: the next look at the works is due now.</summary>
    internal void DebugWatchDue() => watchedTick = -1;

    void ExposeDesk()
    {
        Scribe_Values.Look(ref watchedTick, "PhobosPlant_watched", -1);
        Scribe_Values.Look(ref watchedAhead, "PhobosPlant_watchedAhead");
        Scribe_Values.Look(ref watchedBy, "PhobosPlant_watchedBy", "");
        Scribe_Values.Look(ref deskLeft, "PhobosPlant_deskLeft", "");
        Scribe_Collections.Look(ref drifting, "PhobosPlant_drifting", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        drifting ??= new List<string>();
        watchedBy ??= "";
        deskLeft ??= "";
    }
}
