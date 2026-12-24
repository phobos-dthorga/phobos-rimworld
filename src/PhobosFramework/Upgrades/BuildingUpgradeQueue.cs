using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Upgrades;

/// <summary>The queue of a building or an item (Framework 0.884.0; docs/development/upgrade-queues.md): its jobs are building upgrades, started as the
/// comp's one order. A job set aside keeps the materials and the work put into it.</summary>
public sealed class BuildingUpgradeQueue : UpgradeQueue
{
    readonly CompPhobosBuildingUpgrades comp;

    public BuildingUpgradeQueue(CompPhobosBuildingUpgrades comp) => this.comp = comp;

    static PhobosBuildingUpgradeDef? DefOf(string key) => DefDatabase<PhobosBuildingUpgradeDef>.GetNamedSilentFail(key);

    public override ThingWithComps Thing => comp.parent;
    protected override string HostName => comp.parent.def.category == ThingCategory.Item ? "item" : "building";
    protected override bool Workable => comp.parent.Spawned && BuildingWorks.OwnerOf(comp.parent) == Faction.OfPlayer;
    protected override (string key, bool remove)? UnderWay => comp.Ordered is { } def ? (def.defName, comp.Removing) : null;

    /// <summary>What holds an upgrade besides goods and people, or null: also how a card tells "fit" from "queue".</summary>
    public UpgradeVerdict? Barred(PhobosBuildingUpgradeDef def, bool remove)
    {
        if (remove)
        {
            if (!comp.Has(def)) return UpgradeVerdict.Done;
            return comp.Fitted.FirstOrDefault(other => other.prerequisite == def) is { } dependant
                ? new UpgradeVerdict(UpgradeWait.Needed, "PhobosUpgradeQueue_WaitNeeded".Translate(dependant.label.Named("OTHER")).Resolve()) : null;
        }
        if (comp.Has(def)) return UpgradeVerdict.Done;
        if (comp.Fitted.FirstOrDefault(def.Rival) is { } rival)
            return new UpgradeVerdict(UpgradeWait.InPlaceOf, "PhobosUpgradeQueue_WaitInPlaceOf".Translate(rival.label.Named("OTHER")).Resolve());
        if (def.prerequisite is { } first && !comp.Has(first))
            return new UpgradeVerdict(UpgradeWait.NeedsFirst, (Has(first.defName, remove: false) ? "PhobosUpgradeQueue_WaitFirstQueued" : "PhobosUpgradeQueue_WaitFirst")
                .Translate(first.label.Named("FIRST")).Resolve());
        return def.Researched ? null
            : new UpgradeVerdict(UpgradeWait.Research, "PhobosUpgradeQueue_WaitResearch".Translate(def.researchPrerequisite!.label.Named("RESEARCH")).Resolve());
    }

    protected override UpgradeVerdict Judge(UpgradeJob job)
    {
        // An upgrade whose Def has gone with its mod has nothing left to do.
        if (DefOf(job.key) is not { } def) return UpgradeVerdict.Done;
        return Barred(def, job.remove) ?? (Thing.MapHeld is { } map ? UpgradeMeans.Judge(map, NeedsOf(job, underWay: false), def.constructionSkill) : UpgradeVerdict.Ready);
    }

    protected override UpgradeVerdict JudgeUnderWay() =>
        Thing.MapHeld is { } map ? UpgradeMeans.Judge(map, comp.Missing(), comp.Ordered!.constructionSkill) : UpgradeVerdict.Ready;

    protected override List<(ThingDef what, int count)> NeedsOf(UpgradeJob job, bool underWay) =>
        underWay ? comp.Missing()
        : job.remove || DefOf(job.key) is not { } def ? new List<(ThingDef, int)>()
        : BuildingUpgradeRule.Missing(def.Cost, what => job.brought.TryGetValue(what, out int count) ? count : 0);

    protected override void Start(UpgradeJob job)
    {
        comp.SetOrder(DefOf(job.key)!, job.remove, job.brought, job.workDone);
        job.brought = new Dictionary<ThingDef, int>();
        job.workDone = 0f;
    }

    protected override void PutAside(UpgradeJob job)
    {
        job.workDone = comp.WorkDone;
        job.brought = comp.ClearOrder();
    }

    protected override void CancelUnderWay()
    {
        Dictionary<ThingDef, int> brought = comp.ClearOrder();
        if (comp.parent.Spawned) BuildingWorks.PutDown(brought, comp.parent.Position, comp.parent.Map);
    }

    protected override string LabelOf(UpgradeJob job)
    {
        string label = DefOf(job.key)?.label ?? job.key;
        return job.remove ? "PhobosUpgradeQueue_TakeOffLabel".Translate(label.Named("UPGRADE")).Resolve() : label.CapitalizeFirst();
    }

    protected override string UnderWaySays() => BuildingUpgrades.OrderLine(comp);

    public override void Open() => KitWindow.Open(new Dialog_PhobosBuildingUpgrades(comp));
}
