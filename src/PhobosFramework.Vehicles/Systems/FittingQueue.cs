using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The order a vehicle's fittings, tunes and grades are done in, and those to come later (Framework 0.887.0; docs/development/upgrade-queues.md, UQ13). Orders on
/// different parts still go ahead together, and mechanics already pass over one they cannot do (<see cref="VehicleRepairs"/>), so this is no one-at-a-time queue:
/// it puts the orders in the player's order, keeps a later list for a second job on a part that is busy or one that waits for research, and holds them.
/// Owned and saved by <see cref="VehicleFittings"/>; an empty later list costs one test a look.
/// </summary>
public sealed class FittingQueue : IUpgradeWork, ISteadyLook
{
    /// <summary>Its vehicle's systems and fittings. Not saved: the fittings make this with them.</summary>
    readonly CompPhobosVehicleSystems comp;
    /// <summary>Not saved, as above.</summary>
    readonly VehicleFittings fittings;
    List<FitOrder> later = new();
    bool held;

    public FittingQueue(CompPhobosVehicleSystems comp, VehicleFittings fittings)
    {
        this.comp = comp;
        this.fittings = fittings;
    }

    public ThingWithComps Thing => comp.Vehicle;
    public bool Any => fittings.Orders.Count > 0 || later.Count > 0;
    public int Count => fittings.Orders.Count + later.Count;
    /// <summary>Whether mechanics start no fitting, tune or grade: a job already begun is finished.</summary>
    public bool Held => held;
    /// <summary>As its window lists them: a matched set is one.</summary>
    public int Waiting => Groups().Count + later.Count;
    public string? WaitsToStart => comp.RepairsPaused ? "PhobosVehicleSystems_RepairPausedLine".Translate().Resolve() : null;

    // ---- What a job is ----

    static string KeyOf(FitOrder order) =>
        order.partKey + "|" + (order.remove ? "off" : order.tune?.defName ?? order.fitting?.defName ?? order.grade?.defName ?? "");

    /// <summary>The matched set an order belongs to, which goes on and comes off together, or null.</summary>
    PhobosVehicleFittingDef? SetOf(FitOrder order) =>
        order.fitting is { matchedSet: true } ? order.fitting : order.remove && fittings.FittedOn(order.partKey) is { matchedSet: true } on ? on : null;

    /// <summary>The orders under way as the player thinks of them: a matched set is one.</summary>
    List<List<FitOrder>> Groups() => fittings.Orders.GroupBy(order => SetOf(order) is { } set ? (object)(set, order.remove) : order).Select(group => group.ToList()).ToList();

    /// <summary>Whether two orders ask for the same thing, on whichever part.</summary>
    static bool Same(FitOrder a, FitOrder b) => a.remove == b.remove && a.fitting == b.fitting && a.tune == b.tune && a.grade == b.grade;

    /// <summary>Whether the later list holds this fitting, tune, grade or removal for any of these parts: what a choice shows. Asked every frame, so an empty list ends it.</summary>
    public bool LaterOn(List<VehicleComponent> parts, Def? what)
    {
        for (int i = 0; i < later.Count; i++)
        {
            FitOrder order = later[i];
            if (what == null ? !order.remove : order.remove || (order.fitting != what && order.grade != what)) continue;
            for (int k = 0; k < parts.Count; k++) if (parts[k].props.key == order.partKey) return true;
        }
        return false;
    }

    public bool LaterTune(PhobosVehicleTuneDef tune)
    {
        for (int i = 0; i < later.Count; i++) if (later[i].tune == tune) return true;
        return false;
    }

    /// <summary>Whether research is all that keeps this from being ordered, so a press puts it on the later list.</summary>
    public static bool WaitsForResearch(FitOrder order) => Research(order) != null;

    /// <summary>Whether this is on the later list already.</summary>
    public bool Later(FitOrder order) => later.Exists(other => KeyOf(other) == KeyOf(order));

    VehicleComponent? PartOf(FitOrder order) => order.partKey.NullOrEmpty() ? null : comp.Vehicle.statHandler?.GetComponent(order.partKey);

    /// <summary>The work already ordered that this one would have to follow, or null.</summary>
    FitOrder? Before(FitOrder order)
    {
        if (order.tune != null) return fittings.OrderFor(order.tune.axis);
        if (PartOf(order) is not { } part) return null;
        if (SetOf(order) is not { } set) return fittings.OrderOn(order.partKey);
        foreach (VehicleComponent setPart in fittings.SetPartsFor(part, set))
            if (fittings.OrderOn(setPart.props.key) is { } busy) return busy;
        return null;
    }

    static ResearchProjectDef? Research(FitOrder order) =>
        order.tune != null ? order.tune.researchPrerequisites?.FirstOrDefault(project => project is { IsFinished: false })
        : (order.fitting?.researchPrerequisite ?? order.grade?.researchPrerequisite) is { IsFinished: false } project ? project : null;

    /// <summary>What a later job waits for; done when there is nothing left of it to do.</summary>
    UpgradeVerdict Judge(FitOrder order)
    {
        if (Before(order) is { } before) return new UpgradeVerdict(UpgradeWait.Other, "PhobosUpgradeQueue_WaitAfter".Translate(fittings.LabelOf(before).Named("WORK")).Resolve());
        if (order.tune != null && fittings.Current(order.tune.axis) == order.tune) return UpgradeVerdict.Done;
        VehicleComponent? part = PartOf(order);
        if (order.tune == null && part == null) return UpgradeVerdict.Done;
        if (order.remove) return fittings.FittedOn(order.partKey) == null ? UpgradeVerdict.Done : UpgradeVerdict.Ready;
        if (order.fitting != null && fittings.FittedOn(order.partKey) == order.fitting) return UpgradeVerdict.Done;
        if (order.grade != null && fittings.GradeOf(order.partKey) == order.grade && part!.Health > 0f) return UpgradeVerdict.Done;
        if (Research(order) is { } research)
            return new UpgradeVerdict(UpgradeWait.Research, "PhobosUpgradeQueue_WaitResearch".Translate(research.label.Named("RESEARCH")).Resolve());
        string? refused = order.fitting != null ? fittings.Refusal(order.fitting, part!) : order.grade != null ? fittings.Refusal(order.grade, part!) : null;
        return refused == null ? UpgradeVerdict.Ready : new UpgradeVerdict(UpgradeWait.Other, refused.CapitalizeFirst() + ".");
    }

    // ---- What the player does ----

    /// <summary>
    /// Orders a fitting, tune, grade or removal: now, or later when <paramref name="after"/> asks for it to follow the work already ordered on its part, or when its
    /// research is not done.
    /// </summary>
    public void Ask(FitOrder order, bool after)
    {
        bool told = false;
        Ask(order, after, ref told);
    }

    /// <summary>As above, for one of several asked for with one press: only the first put off says so (<paramref name="told"/>).</summary>
    public void Ask(FitOrder order, bool after, ref bool told)
    {
        if (Research(order) == null && !(after && Before(order) is { } before && !Same(before, order)))
        {
            Place(order);
            return;
        }
        // One of a matched set stands for them all: they are ordered together when its turn comes.
        if (Later(order) || (order.fitting is { matchedSet: true } set && PartOf(order) is { } part && fittings.SetPartsFor(part, set)
                .Exists(setPart => later.Exists(other => other.fitting == set && other.partKey == setPart.props.key)))) return;
        later.Add(order);
        if (told) return;
        told = true;
        UpgradeQueues.TellAdded(this, "PhobosUpgradeQueue_LaterAdded".Translate(fittings.LabelOf(order).CapitalizeFirst().Named("WORK"), (Judge(order).Says ?? "").Named("REASON")).Resolve());
    }

    void Place(FitOrder order)
    {
        if (order.tune != null)
        {
            fittings.OrderTune(order.tune);
            return;
        }
        if (PartOf(order) is not { } part) return;
        if (order.remove) fittings.OrderRemoval(part);
        else if (order.fitting != null) fittings.OrderFitting(part, order.fitting);
        else if (order.grade != null) fittings.OrderGrade(part, order.grade);
    }

    const string NowId = "now:", LaterId = "later:";

    public List<UpgradeLine> Lines()
    {
        var lines = new List<UpgradeLine>();
        // What lies in the cargo pays for the first jobs only.
        var aboard = new Dictionary<ThingDef, int>();
        List<List<FitOrder>> groups = Groups();
        for (int i = 0; i < groups.Count; i++)
        {
            List<FitOrder> group = groups[i];
            FitOrder first = group[0];
            var wanted = new List<(ThingDef what, int count)>();
            string? waits = null;
            bool found = false;
            foreach (RepairWork repair in comp.Repairs.Pending)
            {
                if (repair.Order == null || !group.Contains(repair.Order)) continue;
                found = true;
                if (!comp.Repairs.CouldStart(repair)) waits ??= comp.Repairs.NeedsLine(repair);
                wanted.AddRange(repair.Options[0].Select(line => (line.def, line.count)));
            }
            List<(ThingDef what, int count)> needs = Short(wanted, aboard);
            string label = group.Count == 1 ? fittings.LabelOf(first).CapitalizeFirst()
                : "PhobosUpgradeQueue_SetLabel".Translate(fittings.LabelOf(first).CapitalizeFirst().Named("WORK"), (group.Count - 1).Named("COUNT")).Resolve();
            lines.Add(new UpgradeLine(NowId + KeyOf(first), label, waits ?? (found ? "PhobosUpgradeQueue_ForMechanic" : "PhobosUpgradeQueue_WithReplacement").Translate().Resolve(), UnderWay: false, waits != null, needs)
            {
                Up = i > 0, Down = i < groups.Count - 1,
            });
        }
        for (int i = 0; i < later.Count; i++)
        {
            FitOrder order = later[i];
            UpgradeVerdict verdict = Judge(order);
            lines.Add(new UpgradeLine(LaterId + KeyOf(order), "PhobosUpgradeQueue_LaterLabel".Translate(LaterLabel(order).Named("WORK")).Resolve(),
                verdict.Says ?? "PhobosUpgradeQueue_Ready".Translate().Resolve(), UnderWay: false, verdict.Wait != UpgradeWait.None,
                Short(fittings.MaterialsOf(order).Select(line => (line.thingDef, line.count)), aboard))
            {
                Up = i > 0, Down = i < later.Count - 1,
            });
        }
        return lines;
    }

    /// <summary>A later job's name: a removal may be of a fitting not yet on, so it names only the part.</summary>
    string LaterLabel(FitOrder order) => order.remove && fittings.FittedOn(order.partKey) == null && PartOf(order) is { } part
        ? "PhobosUpgradeQueue_StripLabel".Translate(part.props.label.Named("PART")).Resolve() : fittings.LabelOf(order);

    /// <summary>What is short of these goods, taking from the cargo what the lines before have left.</summary>
    List<(ThingDef what, int count)> Short(IEnumerable<(ThingDef what, int count)> goods, Dictionary<ThingDef, int> aboard)
    {
        var missing = new List<(ThingDef, int)>();
        foreach (IGrouping<ThingDef, (ThingDef what, int count)> kind in goods.GroupBy(line => line.what))
        {
            if (!aboard.TryGetValue(kind.Key, out int left)) left = comp.CountInCargo(kind.Key);
            int wanted = kind.Sum(line => line.count), taken = Math.Min(left, wanted);
            aboard[kind.Key] = left - taken;
            if (wanted > taken) missing.Add((kind.Key, wanted - taken));
        }
        return missing;
    }

    public void Move(string id, int step)
    {
        if (id.StartsWith(LaterId))
        {
            UpgradeQueueRule.Move(later, later.FindIndex(order => LaterId + KeyOf(order) == id), step);
            return;
        }
        List<List<FitOrder>> groups = Groups();
        if (UpgradeQueueRule.Move(groups, groups.FindIndex(group => NowId + KeyOf(group[0]) == id), step)) fittings.PutInOrder(groups.SelectMany(group => group).ToList());
    }

    public void TakeOut(string id)
    {
        if (id.StartsWith(LaterId)) later.RemoveAll(order => LaterId + KeyOf(order) == id);
        else if (fittings.Orders.FirstOrDefault(order => NowId + KeyOf(order) == id) is { } ordered) fittings.Cancel(ordered);
    }

    public void SetHeld(bool value)
    {
        held = value;
        if (Seen.Wants("vehicles.fit-queue-held", comp.Vehicle)) Seen.Note("vehicles.fit-queue-held", comp.Vehicle, value ? "held" : "released");
        if (!held) SteadyLook();
    }

    public void Open() => KitWindow.Open(new Dialog_PhobosUpgradeQueue(this));

    // ---- Its turn ----

    public void SteadyLook()
    {
        if (later.Count == 0 || held || comp.Vehicle.Faction != Faction.OfPlayer) return;
        for (int i = 0; i < later.Count; i++)
        {
            FitOrder order = later[i];
            UpgradeWait wait = Judge(order).Wait;
            if (wait is not (UpgradeWait.None or UpgradeWait.Done)) continue;
            later.RemoveAt(i--);
            if (wait == UpgradeWait.Done) continue;
            if (Seen.Wants("vehicles.fit-later-ordered", comp.Vehicle)) Seen.Note("vehicles.fit-later-ordered", comp.Vehicle, fittings.LabelOf(order));
            Place(order);
        }
    }

    internal void Clear() => later.Clear();

    internal void ExposeData()
    {
        if (Scribe.mode != LoadSaveMode.Saving || later is { Count: > 0 }) Scribe_Collections.Look(ref later, "PhobosVehicleSystems_FitLater", LookMode.Deep);
        Scribe_Values.Look(ref held, "PhobosVehicleSystems_FitHeld", false);
        later ??= new List<FitOrder>();
        if (Scribe.mode != LoadSaveMode.Saving) later.RemoveAll(order => order == null || !order.Valid);
    }
}
