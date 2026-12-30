using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Upgrades;

/// <summary>One job in a queue: an upgrade to fit or to take off, by its key, with what a job set aside had been brought.</summary>
public sealed class UpgradeJob : IExposable
{
    /// <summary>Its host's own key: a building upgrade's defName, or a Vehicle Framework node's key.</summary>
    public string key = "";
    /// <summary>To be taken off rather than fitted.</summary>
    public bool remove;
    /// <summary>The work done before it was set aside.</summary>
    public float workDone;
    /// <summary>The materials brought before it was set aside.</summary>
    public Dictionary<ThingDef, int> brought = new();

    public void ExposeData()
    {
        Scribe_Values.Look(ref key, "key", "");
        Scribe_Values.Look(ref remove, "remove");
        Scribe_Values.Look(ref workDone, "workDone");
        if (Scribe.mode != LoadSaveMode.Saving || brought.Count > 0) Scribe_Collections.Look(ref brought, "brought", LookMode.Def, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        key ??= "";
        brought ??= new Dictionary<ThingDef, int>();
        brought.RemoveAll(pair => pair.Key == null);
    }
}

/// <summary>What a job waits for, with its words; no words where it waits for nothing.</summary>
public readonly record struct UpgradeVerdict(UpgradeWait Wait, string? Says)
{
    public static readonly UpgradeVerdict Ready = new(UpgradeWait.None, null), Done = new(UpgradeWait.Done, null);
}

/// <summary>One line of a queue as a screen shows it.</summary>
/// <param name="Id">The job, for the calls that move it or take it out.</param>
/// <param name="Label">What is to be done.</param>
/// <param name="Says">How far along it is, or what it waits for.</param>
/// <param name="UnderWay">Whether it is being done now.</param>
/// <param name="Waits">Whether it is held up.</param>
/// <param name="Needs">The materials still to be brought for it.</param>
public sealed record UpgradeLine(string Id, string Label, string Says, bool UnderWay, bool Waits, List<(ThingDef what, int count)> Needs)
{
    /// <summary>Whether it may go earlier, or later, where the list has parts of its own that do not mix (0.887.0).</summary>
    public bool Up { get; init; } = true;
    public bool Down { get; init; } = true;
}

/// <summary>
/// A thing with upgrades ordered, as the queue's screens see it (Framework 0.884.0; docs/development/upgrade-queues.md, UQ14). Each is kept on
/// its map's <see cref="Environment.MapRegistry{T}"/> while it stands there.
/// </summary>
public interface IUpgradeWork
{
    ThingWithComps Thing { get; }
    /// <summary>Whether it has any job. Asked of everything on the map, so it is to cost nothing.</summary>
    bool Any { get; }
    bool Held { get; }
    /// <summary>How many of its jobs are not under way: what a hold keeps back (Framework 0.1017.0).</summary>
    int Waiting { get; }
    /// <summary>Why nothing new starts on it now, besides a hold; null where nothing stops it.</summary>
    string? WaitsToStart { get; }
    /// <summary>Its jobs in order. Works out what each waits for, so a screen keeps the answer for a moment.</summary>
    List<UpgradeLine> Lines();
    void Move(string id, int step);
    void TakeOut(string id);
    void SetHeld(bool held);
    /// <summary>Opens its own upgrades window.</summary>
    void Open();
}

/// <summary>
/// The upgrades a thing is to be given, in order, one at a time (Framework 0.884.0; docs/development/upgrade-queues.md). It holds every job, the one
/// under way too, and starts the next by <see cref="UpgradeQueueRule"/>. What a job is, what it waits for and how it is started belong to the host
/// that derives from it: a building or an item (<see cref="BuildingUpgradeQueue"/>), or a vehicle's upgrade tree.
/// <para>Every start judges the job afresh, so the list may be put in any order and never makes an upgrade that should not be: one with nothing left
/// to do is dropped, one that cannot go ahead waits.</para>
/// </summary>
public abstract class UpgradeQueue : IUpgradeWork
{
    List<UpgradeJob> jobs = new();
    bool held;
    /// <summary>The job seen under way at the last look: gone since, and with something still to do, the player called it off.</summary>
    string? last;
    /// <summary>Since when the job under way has been stuck, or -1.</summary>
    int stuckSince = -1;
    /// <summary>Jobs finished since the list was last empty. Not saved: only a message goes by it.</summary>
    int finished;

    // ---- What a host says ----

    public abstract ThingWithComps Thing { get; }
    /// <summary>What is under way now, by its own state.</summary>
    protected abstract (string key, bool remove)? UnderWay { get; }
    /// <summary>What a job waits for, whatever else is under way.</summary>
    protected abstract UpgradeVerdict Judge(UpgradeJob job);
    /// <summary>What the job under way waits for.</summary>
    protected abstract UpgradeVerdict JudgeUnderWay();
    /// <summary>Whether the player's people can work on it here at all.</summary>
    protected abstract bool Workable { get; }
    /// <summary>Whether a job short of materials may be taken up to stand ready for them. Not on a vehicle, which could not be driven meanwhile.</summary>
    protected virtual bool Stands => true;
    /// <summary>Whether a job called off by the host's own button holds the rest (0.886.0): where a start turns people out, so a cancel is not answered by the next job.</summary>
    protected virtual bool HoldsWhenCalledOff => false;
    protected abstract void Start(UpgradeJob job);
    /// <summary>Stops the job under way for another to go first, keeping in it what can be kept.</summary>
    protected abstract void PutAside(UpgradeJob job);
    /// <summary>Calls the job under way off for good.</summary>
    protected abstract void CancelUnderWay();
    /// <summary>Why the job under way cannot be called off where its thing is now, in words for the player, or null (Framework 0.958.3).</summary>
    protected virtual string? CancelRefusal => null;
    protected abstract string LabelOf(UpgradeJob job);
    /// <summary>How far along the job under way is, in words.</summary>
    protected abstract string UnderWaySays();
    /// <summary>What a job still needs brought.</summary>
    protected abstract List<(ThingDef what, int count)> NeedsOf(UpgradeJob job, bool underWay);
    public virtual string? WaitsToStart => null;
    public abstract void Open();

    // ---- What may be read ----

    public bool Any => jobs.Count > 0;
    public int Count => jobs.Count;
    public bool Held => held;
    public int Waiting => UnderWay is { } now && Find(now.key) != null ? jobs.Count - 1 : jobs.Count;
    public IReadOnlyList<UpgradeJob> Jobs => jobs;

    public UpgradeJob? Find(string key)
    {
        for (int i = 0; i < jobs.Count; i++) if (jobs[i].key == key) return jobs[i];
        return null;
    }

    /// <summary>Its place in the list, from 1; 0 when it is not in it.</summary>
    public int PlaceOf(string key) => jobs.FindIndex(job => job.key == key) + 1;

    /// <summary>Whether this upgrade is in the list to be fitted (or, with <paramref name="remove"/>, taken off).</summary>
    public bool Has(string key, bool remove) => Find(key) is { } job && job.remove == remove;

    /// <summary>What a job waits for, in words, or null.</summary>
    public string? WaitSays(string key) => Find(key) is { } job ? Judge(job).Says : null;

    /// <summary>The jobs not under way, for a line of text: how many, whether held, and what the first waits for as of the last look.</summary>
    public string? RestLine()
    {
        int rest = jobs.Count - (UnderWay != null ? 1 : 0);
        if (rest <= 0) return null;
        NamedArgument count = rest.Named("COUNT");
        if (held) return "PhobosUpgradeQueue_InspectHeld".Translate(count).Resolve();
        return firstSays == null || UnderWay != null ? "PhobosUpgradeQueue_InspectMore".Translate(count).Resolve()
            : "PhobosUpgradeQueue_InspectWaits".Translate(count, firstSays.Named("REASON")).Resolve();
    }

    /// <summary>What the first job waited for at the last look, for the inspect text, which is asked for each frame. Not saved: worked out at the next look.</summary>
    string? firstSays;

    public List<UpgradeLine> Lines()
    {
        var lines = new List<UpgradeLine>(jobs.Count);
        string? under = UnderWay?.key;
        foreach (UpgradeJob job in jobs)
        {
            bool now = job.key == under;
            UpgradeVerdict verdict = now ? JudgeUnderWay() : Judge(job);
            string says = now ? UnderWaySays() : verdict.Says ?? "PhobosUpgradeQueue_Ready".Translate().Resolve();
            lines.Add(new UpgradeLine(job.key, LabelOf(job), says, now, verdict.Wait != UpgradeWait.None, NeedsOf(job, now)));
        }
        return lines;
    }

    // ---- What the player does ----

    /// <summary>Adds a job at the end and starts it if nothing is before it. The host has asked whether it may join.</summary>
    public void Add(string key, bool remove)
    {
        if (Find(key) != null) return;
        jobs.Add(new UpgradeJob { key = key, remove = remove });
        Look();
    }

    public void Move(string id, int step) => UpgradeQueueRule.Move(jobs, PlaceOf(id) - 1, step);

    public void TakeOut(string id)
    {
        if (Find(id) is not { } job) return;
        if (UnderWay?.key == id)
        {
            if (CancelRefusal is { } refused)
            {
                Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
            CancelUnderWay();
        }
        Drop(job);
        last = UnderWay?.key;
        Look();
    }

    public void SetHeld(bool value)
    {
        held = value;
        if (Seen.Wants("framework.upgrade-queue.held", Thing)) Seen.Note("framework.upgrade-queue.held", Thing, value ? "held" : "released");
        if (!held) Look();
    }

    void Drop(UpgradeJob job)
    {
        jobs.Remove(job);
        PutDownBrought(job, Thing.PositionHeld, Thing.MapHeld);
    }

    static void PutDownBrought(UpgradeJob job, IntVec3 at, Map? map)
    {
        if (job.brought.Count == 0) return;
        if (map != null) BuildingWorks.PutDown(job.brought, at, map);
        job.brought = new Dictionary<ThingDef, int>();
        job.workDone = 0f;
    }

    // ---- Its turn ----

    /// <summary>
    /// Sees what has been done and starts what is next. Called about every 250 ticks, and at once when something is ordered or finished; an empty
    /// list costs one test.
    /// </summary>
    public void Look()
    {
        (string key, bool remove)? under = UnderWay;
        if (jobs.Count == 0 && under == null)
        {
            finished = 0;
            last = null;
            return;
        }
        if (!Workable) return;
        Settle(under);
        last = under?.key;
        if (jobs.Count == 0)
        {
            if (finished > 1)
            {
                Messages.Message("PhobosUpgradeQueue_AllDone".Translate(Thing.LabelShort.Named("THING"), finished.Named("COUNT")).Resolve(), Thing,
                    MessageTypeDefOf.PositiveEvent, historical: false);
                if (Seen.Wants("framework.upgrade-queue.done", Thing)) Seen.Note("framework.upgrade-queue.done", Thing, finished + " jobs");
            }
            finished = 0;
            return;
        }
        if (under != null)
        {
            if (!GivesWay()) return;
            UpgradeJob aside = Find(under.Value.key)!;
            PutAside(aside);
            last = null;
            if (Seen.Wants("framework.upgrade-queue.passed", Thing)) Seen.Note("framework.upgrade-queue.passed", Thing, LabelOf(aside));
        }
        StartNext();
    }

    /// <summary>Brings the list into step with the thing: what is under way is in it, what was called off or is done is not.</summary>
    void Settle((string key, bool remove)? under)
    {
        // Ordered from outside the list: an older save's order, or Vehicle Framework's own button.
        if (under is { } now && Find(now.key) == null) jobs.Insert(0, new UpgradeJob { key = now.key, remove = now.remove });
        else if (under is { } same && Find(same.key) is { } known) known.remove = same.remove;
        // Under way at the last look, and nothing is now: done (dropped below), or called off.
        if (under == null && last != null && Find(last) is { } gone && Judge(gone).Wait != UpgradeWait.Done)
        {
            Drop(gone);
            if (HoldsWhenCalledOff && !held && jobs.Count > 0)
            {
                held = true;
                Messages.Message("PhobosUpgradeQueue_CalledOffHeld".Translate(Thing.LabelShortCap.Named("THING"), LabelOf(gone).Named("UPGRADE")).Resolve(), Thing,
                    MessageTypeDefOf.SilentInput, historical: false);
            }
        }
        for (int i = jobs.Count - 1; i >= 0; i--)
        {
            if (jobs[i].key == under?.key || Judge(jobs[i]).Wait != UpgradeWait.Done) continue;
            Drop(jobs[i]);
            finished++;
        }
    }

    /// <summary>Whether the job under way has been stuck long enough for another to go first.</summary>
    bool GivesWay()
    {
        UpgradeWait wait = JudgeUnderWay().Wait;
        int now = Phobos.Framework.GameNow.Ticks();
        if (wait == UpgradeWait.None) stuckSince = -1;
        else if (stuckSince < 0) stuckSince = now;
        if (held || wait == UpgradeWait.None || now - stuckSince < UpgradeQueueRule.PatienceTicks) return false;
        string under = UnderWay!.Value.key;
        return UpgradeQueueRule.GivesWay(wait, now - stuckSince, jobs.Exists(job => job.key != under && Judge(job).Wait == UpgradeWait.None));
    }

    void StartNext()
    {
        List<UpgradeVerdict> verdicts = jobs.ConvertAll(Judge);
        firstSays = verdicts[0].Says;
        if (held) return;
        if (WaitsToStart is { } waits)
        {
            firstSays = waits;
            return;
        }
        int next = UpgradeQueueRule.Next(verdicts.ConvertAll(verdict => verdict.Wait));
        if (next < 0 || (!Stands && verdicts[next].Wait != UpgradeWait.None)) return;
        UpgradeJob job = jobs[next];
        stuckSince = -1;
        Start(job);
        last = UnderWay?.key;
        if (finished > 0 && Seen.Wants("framework.upgrade-queue.next", Thing, HostName)) Seen.Note("framework.upgrade-queue.next", Thing, LabelOf(job), HostName);
        if (next > 0 && Seen.Wants("framework.upgrade-queue.passed", Thing)) Seen.Note("framework.upgrade-queue.passed", Thing, LabelOf(jobs[0]));
    }

    /// <summary>The kind of host, for the seen-in-play notes.</summary>
    protected abstract string HostName { get; }

    /// <summary>The thing leaves the map: what was brought is put down where it stood. The list goes with it.</summary>
    public void Left(Map map, IntVec3 at)
    {
        foreach (UpgradeJob job in jobs) PutDownBrought(job, at, map);
        last = UnderWay?.key;
        stuckSince = -1;
    }

    /// <summary>Saved beside the host's own state, under names that start with this one. An empty list writes nothing.</summary>
    public void ExposeData(string name)
    {
        if (Scribe.mode != LoadSaveMode.Saving || jobs.Count > 0) Scribe_Collections.Look(ref jobs, name, LookMode.Deep);
        Scribe_Values.Look(ref held, name + "Held");
        Scribe_Values.Look(ref last, name + "Last");
        Scribe_Values.Look(ref stuckSince, name + "StuckSince", -1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        jobs ??= new List<UpgradeJob>();
        jobs.RemoveAll(job => job == null || job.key.NullOrEmpty());
    }
}

/// <summary>What there is on a map for an upgrade: goods lying loose, and somebody with the skill.</summary>
public static class UpgradeMeans
{
    /// <summary>How many of a material lie on the map where the player's people may take them.</summary>
    public static int Loose(Map map, ThingDef what)
    {
        int count = 0;
        List<Thing> things = map.listerThings.ThingsOfDef(what);
        for (int i = 0; i < things.Count; i++)
        {
            Thing thing = things[i];
            if (!thing.IsForbidden(Faction.OfPlayer) && !thing.Position.Fogged(map)) count += thing.stackCount;
        }
        return count;
    }

    /// <summary>Whether somebody of the player's on the map has this much Construction skill.</summary>
    public static bool BuilderOf(Map map, int skill)
    {
        if (skill <= 0) return true;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            if (pawn.skills?.GetSkill(SkillDefOf.Construction) is { TotallyDisabled: false } has && has.Level >= skill) return true;
        return false;
    }

    /// <summary>What a job waits for once nothing else holds it: materials first, then a builder.</summary>
    public static UpgradeVerdict Judge(Map map, IEnumerable<(ThingDef what, int count)> needs, int skill)
    {
        List<(ThingDef what, int count)> missing = UpgradeQueueRule.Short(needs, what => Loose(map, what));
        if (missing.Count > 0) return new UpgradeVerdict(UpgradeWait.Materials, "PhobosUpgradeQueue_WaitMaterials".Translate(Listed(missing).Named("MATERIALS")).Resolve());
        return BuilderOf(map, skill) ? UpgradeVerdict.Ready
            : new UpgradeVerdict(UpgradeWait.Builder, "PhobosUpgradeQueue_WaitBuilder".Translate(skill.Named("LEVEL")).Resolve());
    }

    /// <summary>Goods in words: "steel x40 and component x2".</summary>
    public static string Listed(IEnumerable<(ThingDef what, int count)> goods) => goods.Select(line => line.what.label + " x" + line.count).ToCommaList(useAnd: true);
}
