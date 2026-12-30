using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Debug;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>The machines of a works that are stopped or started together.</summary>
public sealed class WorksStep : IExposable
{
    public List<Thing> units = new();

    public IEnumerable<CompPhobosPlant> Plants => units.Where(unit => unit is { Destroyed: false, Spawned: true }).Select(unit => unit.TryGetComp<CompPhobosPlant>()).OfType<CompPhobosPlant>();

    public void ExposeData()
    {
        Scribe_Collections.Look(ref units, "units", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) (units ??= new List<Thing>()).RemoveAll(unit => unit == null);
    }
}

/// <summary>
/// A whole works being stopped or started from a computer (Framework 0.1036.0; running-a-works.md, HM342 and HM343): one step an hour, by itself [O]. The computer
/// must reach the works at each step; while it does not, the order waits and says so.
/// </summary>
public sealed class WorksOrder : IExposable
{
    public Thing? desk;
    public bool starts;
    public List<WorksStep> steps = new();
    public int done;
    /// <summary>When the next step is due, game ticks.</summary>
    public int nextAt;
    /// <summary>Why the step that is due cannot be taken; found again at the next look, so not saved.</summary>
    [Unsaved]
    public string? waits;
    /// <summary>Every machine so far did as it was told, for the test list only: after a load it counts the steps taken since.</summary>
    [Unsaved]
    bool held = true;

    public bool Touches(List<CompPhobosPlant> works) => steps.Exists(step => step.units.Exists(unit => works.Exists(plant => plant.parent == unit)));

    /// <summary>Takes a step that is due. True once there is nothing more to do.</summary>
    public bool Look(Map map)
    {
        while (done < steps.Count && !steps[done].Plants.Any()) done++;
        if (done >= steps.Count) return Finished();
        if (desk is not { Destroyed: false, Spawned: true } || desk.Map != map)
        {
            Say("PhobosDesk_OrderNoDesk".Translate(Which.Named("ORDER")).Resolve(), steps[done].Plants.First().parent, MessageTypeDefOf.CautionInput);
            return true;
        }
        int now = Find.TickManager.TicksGame;
        if (now < nextAt) return false;
        string? before = waits;
        waits = WhyWaits();
        if (waits != null)
        {
            if (before == null)
            {
                Say("PhobosDesk_OrderWaits".Translate(Which.Named("ORDER"), waits.Named("WHY")).Resolve(), desk, MessageTypeDefOf.CautionInput);
                if (Seen.Wants("framework.works-order", desk, "waits")) Seen.Note("framework.works-order", desk, waits, "waits");
            }
            return false;
        }
        foreach (CompPhobosPlant plant in steps[done].Plants.ToList())
        {
            plant.RunFromDesk(starts);
            // Read back from the machine itself: it stands, or works, as it was told.
            held &= (starts ? plant.DeskStart : plant.DeskStop) == null;
        }
        done++;
        nextAt = now + (int)(WorksOrderRule.StepHours * GenDate.TicksPerHour);
        return done >= steps.Count && Finished();
    }

    string Which => (starts ? "PhobosDesk_OrderToStart" : "PhobosDesk_OrderToStop").Translate().Resolve();

    string? WhyWaits()
    {
        if (!FrameworkMod.Settings.desksRunWorks) return "PhobosDesk_SettingOff".Translate().Resolve();
        (IReadOnlyList<List<CompPhobosPlant>> works, string? why) = WorksDesks.Reach(desk!);
        if (why != null) return why;
        CompPhobosPlant? lost = steps[done].Plants.FirstOrDefault(plant => !works.Any(one => one.Contains(plant)));
        return lost == null ? null : "PhobosDesk_OutOfReach".Translate(lost.parent.LabelShort.Named("UNIT")).Resolve();
    }

    bool Finished()
    {
        Thing? on = steps.SelectMany(step => step.Plants).FirstOrDefault()?.parent ?? desk;
        Say((starts ? "PhobosDesk_AllStarted" : "PhobosDesk_AllStopped").Translate().Resolve(), on, MessageTypeDefOf.TaskCompletion);
        string variant = starts ? "started" : "stopped";
        if (Seen.WantsResult("framework.works-order", held, on, variant))
            Seen.Result("framework.works-order", held, on, steps.Count + " steps", variant, new[] { new KeyValuePair<string, double>("steps", steps.Count), new KeyValuePair<string, double>("units", steps.Sum(step => step.units.Count)) });
        return true;
    }

    static void Say(string words, Thing? on, MessageTypeDef how) => Messages.Message(words, on, how, historical: false);

    public void ExposeData()
    {
        Scribe_References.Look(ref desk, "desk");
        Scribe_Values.Look(ref starts, "starts");
        Scribe_Values.Look(ref done, "done");
        Scribe_Values.Look(ref nextAt, "nextAt");
        Scribe_Collections.Look(ref steps, "steps", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) (steps ??= new List<WorksStep>()).RemoveAll(step => step == null);
    }
}

/// <summary>
/// The control desks of a map (Framework 0.1036.0): the orders under way, saved, and what each computer reaches, kept a moment as every researcher looking for work
/// asks. With no order under way it costs one comparison a tick.
/// </summary>
public sealed class MapComponent_PhobosWorksDesks : MapComponent
{
    const int LookEvery = 60, KeptTicks = 250;

    List<WorksOrder> orders = new();
    static readonly TickCache<Thing, (IReadOnlyList<List<CompPhobosPlant>> works, string? why)> reach = new(KeptTicks);

    public MapComponent_PhobosWorksDesks(Map map) : base(map) { }

    public static MapComponent_PhobosWorksDesks? For(Map map) => map.GetComponent<MapComponent_PhobosWorksDesks>();

    public (IReadOnlyList<List<CompPhobosPlant>> works, string? why) Reach(Thing desk)
    {
        if (reach.TryGet(desk, out (IReadOnlyList<List<CompPhobosPlant>> works, string? why) known)
            && !known.works.Any(static one => one.Exists(static plant => !plant.parent.Spawned))) return known;
        known = WorksDesks.ReachNow(desk);
        reach.Set(desk, known);
        return known;
    }

    /// <summary>The order under way at a works, or null.</summary>
    public WorksOrder? OrderAt(List<CompPhobosPlant> works) => orders.Find(order => order.Touches(works));

    /// <summary>Orders a whole works stopped or started, in place of any order it has; the first step is taken at once.</summary>
    public void Give(Thing desk, List<CompPhobosPlant> works, bool starts)
    {
        orders.RemoveAll(order => order.Touches(works));
        List<WorksStep> steps = WorksDesks.Steps(works, starts).ConvertAll(step => new WorksStep { units = step.ConvertAll(plant => (Thing)plant.parent) });
        if (steps.Count == 0) return;
        orders.Add(new WorksOrder { desk = desk, starts = starts, steps = steps, nextAt = Find.TickManager.TicksGame });
        Look();
    }

    public void CallOff(WorksOrder order)
    {
        orders.Remove(order);
        Messages.Message("PhobosDesk_CalledOff".Translate().Resolve(), order.desk, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("framework.works-order", order.desk, "called off")) Seen.Note("framework.works-order", order.desk, order.done + " of " + order.steps.Count, "called off");
    }

    public override void MapComponentTick()
    {
        if (orders.Count > 0 && Find.TickManager.TicksGame % LookEvery == 0) Look();
    }

    void Look() => orders.RemoveAll(order => order.Look(map));

    /// <summary>For the dev mode: the next step of every order is due now.</summary>
    internal int DebugHurry()
    {
        foreach (WorksOrder order in orders) order.nextAt = Find.TickManager.TicksGame;
        return orders.Count;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref orders, "PhobosWorksDesks_orders", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) (orders ??= new List<WorksOrder>()).RemoveAll(order => order == null || order.steps.Count == 0);
    }
}
