using Phobos.Framework.Interface;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// How far a colonist's call to a faction has come, for a desk and a vehicle's radio alike (Radio 0.200.2; the owner's report of 4 Dec 2026 that a colonist
/// keying a call by Morse beside a helicopter looked stuck): the walk, what is waited for before they answer (<see cref="RadioCallSetup"/>), and the line.
/// The job's tick looks; the game's bar and the job's line show what it found last, so drawing never searches for a link.
/// </summary>
public sealed class CallProgress
{
    readonly JobWait wait = new();
    /// <summary>When the call began, for what it waits for; -1 before.</summary>
    int begun = -1;
    /// <summary>They have answered, and the colonist is on the line.</summary>
    bool answered;
    CallWait now;

    /// <summary>The call begins, with its line found.</summary>
    public void Begin(Pawn caller, FactionDoctorLink link)
    {
        begun = Find.TickManager.TicksGame;
        RadioCallSetup.Begin(caller, link);
        now = RadioCallSetup.Now(link, begun);
        if (now.Left > 0 && Seen.Wants("radio.call-progress", caller, now.Step.ToString()))
            Seen.Note("radio.call-progress", caller, RadioCallSetup.Line(now), now.Step.ToString());
    }

    /// <summary>The job's tick while they wait: true once the other side answers.</summary>
    public bool Answered(FactionDoctorLink link)
    {
        now = RadioCallSetup.Now(link, begun);
        wait.At(now.Waited, now.Left);
        return answered = now.Left <= 0;
    }

    /// <summary>The wait's bar over the caller.</summary>
    public Toil Show(Toil toil) => toil.WithWaitBar(wait);

    /// <summary>The job's line: where they are with it. Null just after a load, before the job's first tick has looked.</summary>
    public string? Report(Faction? faction, Thing? radio)
    {
        if (now.Step != CallStep.None) return RadioCallSetup.Line(now);
        NamedArgument whom = (faction?.Name ?? "?").Named("FACTION");
        if (answered) return "PhobosRadioCall_DoingTalking".Translate(whom).Resolve();
        return begun < 0 ? "PhobosRadioCall_DoingWalking".Translate(whom, (radio?.LabelShort ?? "?").Named("RADIO")).Resolve() : null;
    }

    /// <summary>Saved with the job, under the keys both jobs have used since Radio 0.137.0 and 0.139.0.</summary>
    public void ExposeData()
    {
        Scribe_Values.Look(ref begun, "PhobosRadio_CallBegun", -1);
        Scribe_Values.Look(ref answered, "PhobosRadio_CallAnswered");
        wait.ExposeData("PhobosRadio_CallShare");
    }
}
