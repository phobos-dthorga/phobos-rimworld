using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Debug;
using Phobos.Framework.Machines;
using Phobos.Framework.Notices;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Computing;

/// <summary>
/// A kind of job for a computer (Framework 0.649.0; docs/development/computers-kit.md, CK10 and CK12): its work in units, the memory it needs, whether it is
/// wide (a graphics part multiplies it), the kind of notice its end is told by, and its worker, which says what it is about and makes what it makes. Another
/// mod adds its own with a Def and a worker. A standing kind (research help) has no work of its own: it runs while nothing is queued.
/// </summary>
public class PhobosComputerJobDef : Def
{
    public Type workerClass = typeof(ComputerJobWorker);
    public float work = 100f;
    public float memoryGb = 1f;
    public bool wide;
    /// <summary>A mind helps it (Framework 0.653.0): a machine with a mind part runs it <see cref="PhobosComputerPartExtension.mindMultiplier"/> times as fast.
    /// Read from the kind, never saved on a job.</summary>
    public bool mind;
    /// <summary>It runs while nothing is queued, for as long as its worker has work for it, instead of from a queue.</summary>
    public bool standing;
    /// <summary>The kind of notice a finished job of it is told by (the owner's card of 13 Dec 2026: one sender per kind of job).</summary>
    public PhobosNoticeKindDef? notice;

    [Unsaved] ComputerJobWorker? worker;

    public ComputerJobWorker Worker => DefWorkers.Made(ref worker, workerClass, typeof(ComputerJobWorker), this, static (w, d) => w.Def = d);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<ComputerJobWorker>(workerClass) is { } problem) yield return problem;
        if (!standing && work <= 0f) yield return "a job needs work above nought";
    }
}

/// <summary>A job a player may add by hand from a computer's queue: its words, and the job it makes.</summary>
public sealed record ComputerJobOffer(string Label, Func<ComputerJob> Make, string? Refusal = null);

/// <summary>What a kind of job does. The base does nothing when it ends; its kind's notice says it ended.</summary>
public class ComputerJobWorker
{
    public PhobosComputerJobDef Def { get; internal set; } = null!;

    /// <summary>A new job of this kind about <paramref name="data"/> (a key its worker knows it by), with the kind's figures.</summary>
    public ComputerJob Make(string label, string data = "") =>
        new() { def = Def, label = label, data = data, work = Def.work, memoryGb = Def.memoryGb, wide = Def.wide };

    /// <summary>Whether a queued job is still wanted: false drops it, as when what it works on is gone.</summary>
    public virtual bool StillWanted(ComputerJob job, CompPhobosComputerJobs at) => true;

    /// <summary>
    /// It is whole: makes what it makes, and returns the line its notice says; null for the kind's plain words. An empty line says there is nothing to tell (Framework 0.978.0;
    /// docs/development/signals-intelligence.md, SI62), and no notice is sent: for a kind whose results are worth telling only now and then, or are told gathered
    /// (<see cref="PhobosNotices.Gathered"/>).
    /// </summary>
    public virtual string? Finish(ComputerJob job, CompPhobosComputerJobs at) => null;

    /// <summary>The jobs of this kind a player may add by hand at this computer.</summary>
    public virtual IEnumerable<ComputerJobOffer> Offers(CompPhobosComputerJobs at) => Enumerable.Empty<ComputerJobOffer>();

    /// <summary>A standing kind: puts these work units to use, returning how many it used (nought when it has nothing to do).</summary>
    public virtual double Standing(CompPhobosComputerJobs at, double units) => 0;

    /// <summary>A standing kind: what it is doing, for the pane, or null while it has nothing to do.</summary>
    public virtual string? StandingLine(CompPhobosComputerJobs at) => null;
}

/// <summary>One job on a computer's queue: what it is, its figures, and how far it has come. Saved.</summary>
public sealed class ComputerJob : IExposable
{
    public PhobosComputerJobDef? def;
    public string label = "";
    /// <summary>What it works on, as its worker knows it: a file's key.</summary>
    public string data = "";
    public float work;
    public float memoryGb;
    public bool wide;
    public double done;
    /// <summary>The tick it was last settled at; nought before it starts.</summary>
    public long at;
    /// <summary>Its being short of memory has been told.</summary>
    public bool shortTold;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref def, "PhobosDef");
        Scribe_Values.Look(ref label, "PhobosLabel", "");
        Scribe_Values.Look(ref data, "PhobosData", "");
        Scribe_Values.Look(ref work, "PhobosWork");
        Scribe_Values.Look(ref memoryGb, "PhobosMemory");
        Scribe_Values.Look(ref wide, "PhobosWide");
        Scribe_Values.Look(ref done, "PhobosDone");
        Scribe_Values.Look(ref at, "PhobosAt");
        Scribe_Values.Look(ref shortTold, "PhobosShortTold");
    }
}

/// <summary>
/// Gives a computer its queue of jobs (Framework 0.649.0): one job at a time, the player's Add a job and Queue buttons, and the standing kinds such as research
/// help. Put it on a building with a computer system (<c>CompProperties_PhobosMachine</c> with the kit's computer system) and a data port; it takes no fields.
/// </summary>
public class CompProperties_PhobosComputerJobs : CompProperties
{
    public CompProperties_PhobosComputerJobs() => compClass = typeof(CompPhobosComputerJobs);
}

/// <summary>
/// A computer's queue of jobs (Framework 0.649.0; docs/development/computers-kit.md, CK10, CK11 and CK29): one job at a time, in order, the player reordering
/// and cancelling; with nothing queued, the standing kinds (research help, while its switch is on). Settled at each look (every 250 ticks) and whenever the
/// queue changes, at the speed of the machine's parts as the one systems model has them. While a job runs the computer is busy: it draws its parts' whole
/// draw, not its idle third, so its room warms and its heat stages come into play (replacing the "idle until jobs come" of 12 Dec 2026).
/// Cost: one job's sum at each look; nothing between.
/// </summary>
public class CompPhobosComputerJobs : ThingComp
{
    /// <summary>Makes a computer's main button, from its Def (Framework 0.870.0): the game's plain one, unless whoever uses the kit gives its own.</summary>
    public static Func<Def, Command_Action> MainButton = static _ => new Command_Action();

    List<ComputerJob> jobs = new();
    bool helpResearch;
    long standingAt;
    /// <summary>Stopped until this tick (Framework 0.656.0: sabotage by a rogue mind); nought while not.</summary>
    long haltedUntil;
    bool busy;
    string standingLine = "";
    CompPhobosMachine? machine;
    /// <summary>Shared work (Framework 0.659.0, CK11; the owner's card of 13 Dec 2026, "Automatic"): the computer whose running job this one shares while
    /// it has none of its own, and when that one last counted it; and the computers sharing this one's running job, as its last look found them. Not
    /// saved: each look finds them again.</summary>
    CompPhobosComputerJobs? helping;
    long helpingAt;
    readonly List<CompPhobosComputerJobs> helpers = new();

    public IReadOnlyList<ComputerJob> Jobs => jobs;

    /// <summary>Whether a job (or a standing kind) ran at the last look: the computer system's busy share.</summary>
    public bool Busy => busy;

    /// <summary>Whether it helps research while nothing is queued (the owner's card of 13 Dec 2026, "Standing job, when idle").</summary>
    public bool HelpResearch => helpResearch;

    CompPhobosMachine? Machine => machine ??= parent.GetComp<CompPhobosMachine>();

    /// <summary>The machine's parts summed, as its computer system sums them.</summary>
    public ComputerSums Sums => Machine is { } m ? ComputerSystemWorker.SumsOf(m) : default;

    /// <summary>The share of full speed it runs at now: nought unless switched on, powered, not stopped and able to run.</summary>
    public double Speed => !Halted && Machine is { } m && m.Running && !m.Stopped && Sums.Runs ? m.WorkSpeedFactor : 0;

    /// <summary>Whether it is stopped by sabotage now (Framework 0.656.0).</summary>
    public bool Halted => haltedUntil > 0 && Find.TickManager.TicksGame < haltedUntil;

    /// <summary>Stops it for so many ticks (Framework 0.656.0: sabotage by a rogue mind): what runs keeps its work done so far, and goes on after.</summary>
    public void Halt(int ticks)
    {
        Look();
        haltedUntil = Math.Max(haltedUntil, Find.TickManager.TicksGame + (long)ticks);
        Look();
    }

    /// <summary>How many other computers share its running job (Framework 0.659.0).</summary>
    public int Sharing => helpers.Count;

    /// <summary>The computer whose running job this one shares now, while it has none of its own (Framework 0.659.0); null when it shares none.</summary>
    public CompPhobosComputerJobs? Helping => HelpingAt(Find.TickManager.TicksGame);

    CompPhobosComputerJobs? HelpingAt(long now)
    {
        if (helping == null) return null;
        if (jobs.Count == 0 && helping.parent.Spawned && helping.jobs.Count > 0 && now - helpingAt <= 2L * GenTicks.TickRareInterval) return helping;
        helping = null;
        return null;
    }

    /// <summary>The speed a job runs at here now with the computers that share it (<see cref="ComputerJobRule.Shared"/>).</summary>
    public double SharedRateOf(ComputerJob job)
    {
        double others = 0;
        foreach (CompPhobosComputerJobs other in helpers) others += other.RateOf(job);
        return ComputerJobRule.Shared(RateOf(job), others);
    }

    /// <summary>
    /// Finds the computers that share its running job (Framework 0.659.0, CK11): every other of the colony's on its data network that has no job of its own,
    /// runs, could run this one, and shares no other job counted since. The first running job to look takes a free machine [A]. Cost: a walk of the
    /// network's ports at each look of a computer with a job.
    /// </summary>
    void Gather(ComputerJob job, long now)
    {
        int before = helpers.Count;
        helpers.Clear();
        if (RateOf(job) > 0 && parent.GetComp<CompPhobosDataPort>()?.Network(out _) is { } network && parent.Map?.GetComponent<MapComponent_PhobosDataNet>() is { } net)
            foreach (CompPhobosDataPort port in net.On(network))
            {
                if (port.parent == parent || port.parent.Faction != Faction.OfPlayer || port.parent.GetComp<CompPhobosComputerJobs>() is not { } other) continue;
                if (other.jobs.Count > 0 || other.HelpingAt(now) is { } elsewhere && elsewhere != this || other.RateOf(job) <= 0) continue;
                (other.helping, other.helpingAt) = (this, now);
                helpers.Add(other);
            }
        if (helpers.Count != before && Seen.Wants("computing.job-shared", parent, helpers.Count > before ? "more" : "fewer"))
            Seen.Note("computing.job-shared", parent, job.label + " on " + parent.LabelShort + " with " + helpers.Count + " more", helpers.Count > before ? "more" : "fewer",
                new[] { new KeyValuePair<string, double>("machines", helpers.Count + 1) });
    }

    /// <summary>Work units an hour this job runs at here now, on this machine alone.</summary>
    public double RateOf(ComputerJob job)
    {
        ComputerSums sums = Sums;
        return ComputerJobRule.UnitsPerHour(sums.WorkPerHour, sums.WideMultiplier, job.wide, job.memoryGb, sums.MemoryGb, Speed, job.def?.mind == true,
            sums.MindMultiplier);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref jobs, "PhobosJobs", LookMode.Deep);
        Scribe_Values.Look(ref helpResearch, "PhobosHelpResearch");
        Scribe_Values.Look(ref standingAt, "PhobosStandingAt");
        Scribe_Values.Look(ref haltedUntil, "PhobosHaltedUntil");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            jobs ??= new List<ComputerJob>();
            jobs.RemoveAll(static job => job.def == null);
        }
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        Look();
    }

    public override void CompTick()
    {
        base.CompTick();
        if (parent.IsHashIntervalTick(GenTicks.TickRareInterval)) Look();
    }

    /// <summary>Settles the queue to now: the running job, or the standing kinds with none.</summary>
    public void Look()
    {
        if (!parent.Spawned) return;
        using (PhobosTiming.Measure("computer jobs"))
        {
            long now = Find.TickManager.TicksGame;
            bool was = busy;
            busy = false;
            standingLine = "";
            bool gathered = false;
            while (jobs.Count > 0)
            {
                ComputerJob job = jobs[0];
                if (job.def == null || !job.def.Worker.StillWanted(job, this))
                {
                    jobs.RemoveAt(0);
                    continue;
                }
                if (!gathered) Gather(job, now);
                gathered = true;
                // Framework 0.659.0: with the computers that share it. One that joined since the last look counts from it [simplification: a look apart].
                double rate = SharedRateOf(job);
                var progress = new JobProgress(job.done, job.at);
                bool whole = ComputerJobRule.Settle(ref progress, job.work, now, rate);
                (job.done, job.at) = (progress.Done, progress.At);
                busy = rate > 0;
                if (busy && job.def.mind && Seen.Wants("computing.job-mind", parent) && Sums is { HasMind: true } sums)
                    Seen.Note("computing.job-mind", parent, job.label + " at x" + sums.MindMultiplier.ToString("0.#"), values: new[] { new KeyValuePair<string, double>("mind", sums.MindMultiplier) });
                if (!job.shortTold && rate > 0 && ComputerJobRule.Short(job.memoryGb, Sums.MemoryGb)) TellShort(job);
                if (!whole) break;
                jobs.RemoveAt(0);
                Finish(job);
                if (jobs.Count > 0) jobs[0].at = now;
            }
            if (jobs.Count == 0 && helpers.Count > 0) helpers.Clear();
            // Framework 0.659.0: sharing another's job, it works for it, before helping research [A].
            if (jobs.Count == 0 && HelpingAt(now) != null)
            {
                busy = true;
                standingAt = now;
            }
            else if (jobs.Count == 0) busy = Standing(now) || busy;
            else standingAt = now;
            if (busy) Machine?.Worked(GenTicks.TickRareInterval);
            if (busy != was && Seen.Wants("computing.busy", parent, busy ? "busy" : "idle")) Seen.Note("computing.busy", parent, parent.LabelShort, busy ? "busy" : "idle");
        }
    }

    bool Standing(long now)
    {
        double hours = standingAt > 0 && now > standingAt ? (now - standingAt) / ComputerJobRule.TicksPerHour : 0;
        standingAt = now;
        if (!helpResearch) return false;
        double rate = ComputerJobRule.UnitsPerHour(Sums.WorkPerHour, Sums.WideMultiplier, false, 0, Sums.MemoryGb, Speed);
        // Busy only while a standing kind put the work to use: one with nothing to do (its share done, no project) leaves the machine idle.
        foreach (PhobosComputerJobDef kind in ComputerJobKinds.Standing)
        {
            double used = rate > 0 && hours > 0 ? kind.Worker.Standing(this, hours * rate) : 0;
            if (standingLine.Length == 0 && kind.Worker.StandingLine(this) is { } line) standingLine = line;
            if (used > 0) return true;
        }
        return false;
    }

    void Finish(ComputerJob job)
    {
        string? line = job.def!.Worker.Finish(job, this);
        // An empty line: its worker has nothing to tell (Framework 0.978.0, SI62).
        if (job.def.notice != null && line != "")
            PhobosNotices.Send(job.def.notice, line ?? "PhobosComputing_JobDone".Translate(job.label.Named("JOB"), parent.LabelShort.Named("MACHINE")).Resolve(), parent);
        if (Seen.Wants("computing.job-done", parent, job.def.defName)) Seen.Note("computing.job-done", parent, job.label + " on " + parent.LabelShort, job.def.defName);
    }

    void TellShort(ComputerJob job)
    {
        job.shortTold = true;
        PhobosNotices.Send(ComputingNotices.PhobosComputing_JobShort, "PhobosComputing_JobShortLine".Translate(job.label.Named("JOB"), parent.LabelShort.Named("MACHINE"),
            job.memoryGb.ToString("0").Named("NEED"), Sums.MemoryGb.ToString("0").Named("HAVE")).Resolve(), parent);
        if (Seen.Wants("computing.job-short", parent)) Seen.Note("computing.job-short", parent, job.label + ": needs " + job.memoryGb + " GB, has " + Sums.MemoryGb);
    }

    // ---- The queue, as the player and other code change it ----

    /// <summary>Puts a job on the end of the queue (or first). The queue is settled first, so what ran so far is counted at the speed it ran at.</summary>
    public void Add(ComputerJob job, bool first = false)
    {
        // Framework 0.659.0: leaving the job it shared, that job is settled first, at the speed it had with this machine.
        if (Helping is { } was) was.Look();
        helping = null;
        Look();
        if (first && jobs.Count > 0) jobs[0].at = 0;
        if (first) jobs.Insert(0, job);
        else jobs.Add(job);
        Look();
    }

    public bool Has(string data) => jobs.Any(job => job.data == data);

    public void Cancel(ComputerJob job)
    {
        Look();
        bool head = jobs.Count > 0 && jobs[0] == job;
        jobs.Remove(job);
        if (head && jobs.Count > 0) jobs[0].at = Find.TickManager.TicksGame;
        Look();
    }

    public void RunFirst(ComputerJob job)
    {
        if (jobs.Count == 0 || jobs[0] == job || !jobs.Contains(job)) return;
        Look();
        jobs[0].at = 0;
        jobs.Remove(job);
        jobs.Insert(0, job);
        job.at = Find.TickManager.TicksGame;
        Look();
    }

    public void SetHelpResearch(bool on)
    {
        if (helpResearch == on) return;
        Look();
        helpResearch = on;
        standingAt = Find.TickManager.TicksGame;
        Look();
    }

    // ---- What the player sees ----

    public override string? CompInspectStringExtra()
    {
        // Framework 0.656.0: sabotage first, since it is why nothing runs.
        if (Halted)
            return "PhobosComputing_Halted".Translate(((int)(haltedUntil - Find.TickManager.TicksGame)).ToStringTicksToPeriod().Named("TIME")).Resolve();
        if (jobs.Count > 0)
        {
            ComputerJob job = jobs[0];
            double rate = SharedRateOf(job);
            double left = ComputerJobRule.HoursLeft(job.work, job.done, rate);
            string line = "PhobosComputing_JobRunning".Translate(job.label.Named("JOB"), ((float)ComputerJobRule.Share(job.work, job.done)).ToStringPercent().Named("DONE"),
                (double.IsInfinity(left) ? "-" : ((int)Math.Ceiling(left * ComputerJobRule.TicksPerHour)).ToStringTicksToPeriod()).Named("LEFT")).Resolve();
            if (helpers.Count > 0) line += " " + "PhobosComputing_JobShared".Translate(helpers.Count.Named("COUNT")).Resolve();
            if (rate <= 0) line += " " + "PhobosComputing_JobStopped".Translate().Resolve();
            else if (ComputerJobRule.Short(job.memoryGb, Sums.MemoryGb))
                line += " " + "PhobosComputing_JobShort".Translate(job.memoryGb.ToString("0").Named("NEED"), Sums.MemoryGb.ToString("0").Named("HAVE")).Resolve();
            if (jobs.Count > 1) line += "\n" + "PhobosComputing_JobsQueued".Translate((jobs.Count - 1).Named("COUNT")).Resolve();
            return line;
        }
        if (Helping is { jobs.Count: > 0 } target)
            return "PhobosComputing_JobHelping".Translate(target.parent.LabelShort.Named("MACHINE"), target.jobs[0].label.Named("JOB")).Resolve();
        if (standingLine.Length > 0) return standingLine;
        // Off, without power or unable to run, it draws nothing: the machine's own lines say why.
        return Speed > 0 ? "PhobosComputing_JobsNone".Translate().Resolve() : null;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        var offers = ComputerJobKinds.Queued.SelectMany(kind => kind.Worker.Offers(this)).ToList();
        Command_Action add = MainButton(parent.def);
        add.defaultLabel = "PhobosComputing_JobAdd".Translate();
        add.defaultDesc = "PhobosComputing_JobAddDesc".Translate();
        add.icon = parent.def.uiIcon;
        add.action = () => Find.WindowStack.Add(new FloatMenu(offers.Select(offer => offer.Refusal == null
            ? new FloatMenuOption(offer.Label, () => Add(offer.Make()))
            : new FloatMenuOption(offer.Label + " (" + offer.Refusal + ")", null)).ToList()));
        if (offers.Count == 0) add.Disable("PhobosComputing_JobAddNone".Translate());
        yield return add;
        if (jobs.Count > 0)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosComputing_JobQueue".Translate(jobs.Count.Named("COUNT")),
                defaultDesc = "PhobosComputing_JobQueueDesc".Translate(),
                icon = parent.def.uiIcon,
                action = () => Find.WindowStack.Add(new FloatMenu(QueueOptions().ToList())),
            };
        }
        if (ComputerJobKinds.Standing.Count > 0)
        {
            yield return new Command_Toggle
            {
                defaultLabel = "PhobosComputing_HelpResearch".Translate(),
                defaultDesc = "PhobosComputing_HelpResearchDesc".Translate(((float)ComputerJobRule.MachinesMostShare).ToStringPercent().Named("MOST")),
                icon = parent.def.uiIcon,
                isActive = () => helpResearch,
                toggleAction = () => SetHelpResearch(!helpResearch),
            };
        }
    }

    IEnumerable<FloatMenuOption> QueueOptions()
    {
        for (int i = 0; i < jobs.Count; i++)
        {
            ComputerJob job = jobs[i];
            string where = i == 0 ? "PhobosComputing_JobNow".Translate().Resolve() : (i + 1).ToString();
            if (i > 0) yield return new FloatMenuOption("PhobosComputing_JobRunFirst".Translate(where.Named("PLACE"), job.label.Named("JOB")), () => RunFirst(job));
            yield return new FloatMenuOption("PhobosComputing_JobCancel".Translate(where.Named("PLACE"), job.label.Named("JOB")), () => Cancel(job));
        }
    }
}

/// <summary>For the test list (Framework 0.649.0, row 2407): sums for a selected computer, so its queue can be tried before a mod brings kinds of job.</summary>
public static class ComputerJobTests
{
    [LudeonTK.DebugAction(Phobos.Framework.Debug.DebugCategory.Name, "Computers: queue two test sums (test)", allowedGameStates = LudeonTK.AllowedGameStates.PlayingOnMap)]
    static void QueueSums()
    {
        if (Find.Selector.SingleSelectedThing?.TryGetComp<CompPhobosComputerJobs>() is not { } at)
        {
            Messages.Message("Select one computer first.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        PhobosComputerJobDef kind = DefDatabase<PhobosComputerJobDef>.GetNamed("PhobosComputing_TestSum");
        at.Add(kind.Worker.Make("a test sum of 50 units"));
        ComputerJob big = kind.Worker.Make("a test sum needing 999 GB");
        big.memoryGb = 999f;
        at.Add(big);
    }
}

/// <summary>The kinds of job, sorted once: the queued kinds, and the standing kinds that run while nothing is queued.</summary>
public static class ComputerJobKinds
{
    static List<PhobosComputerJobDef>? queued, standing;

    public static IReadOnlyList<PhobosComputerJobDef> Queued => queued ??= DefDatabase<PhobosComputerJobDef>.AllDefsListForReading.Where(static kind => !kind.standing).ToList();

    public static IReadOnlyList<PhobosComputerJobDef> Standing => standing ??= DefDatabase<PhobosComputerJobDef>.AllDefsListForReading.Where(static kind => kind.standing).ToList();

    /// <summary>
    /// The working computer of a home best placed for a job: the fastest at it, of those <paramref name="may"/> allows, with the shortest queue among equals;
    /// null with none. Found through the home's data network's ports, since every computer has one.
    /// </summary>
    public static CompPhobosComputerJobs? Best(Map map, ComputerJob job, Func<CompPhobosComputerJobs, bool>? may = null)
    {
        if (map.GetComponent<MapComponent_PhobosDataNet>() is not { } net) return null;
        CompPhobosComputerJobs? best = null;
        double soonest = double.PositiveInfinity;
        foreach (CompPhobosDataPort port in net.Ports)
        {
            if (port.parent.Faction != Faction.OfPlayer || port.parent.GetComp<CompPhobosComputerJobs>() is not { } jobs || may != null && !may(jobs)) continue;
            double rate = jobs.RateOf(job);
            if (rate <= 0) continue;
            // The work already waiting there counts: the one that would have it done soonest. Its queued jobs are taken at this job's speed, a simplification.
            double waiting = jobs.Jobs.Sum(static each => Math.Max(0, each.work - each.done));
            double hours = (waiting + job.work) / rate;
            if (hours < soonest) (best, soonest) = (jobs, hours);
        }
        return best;
    }
}
