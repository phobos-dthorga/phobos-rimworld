using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Upgrades;

/// <summary>
/// The service behind building upgrades (D'thorga Framework 0.210.0): ordering, cancelling and taking off, what a colonist brings and
/// works, and the words for each. The window and the jobs call this; the comp holds the state.
/// </summary>
[StaticConstructorOnStartup]
public static class BuildingUpgrades
{
    /// <summary>The upgrades button's picture, drawn in code (assets/phobos-vehicles/draw_service_yard_icons.py).</summary>
    public static readonly Texture2D Icon = KitIcons.Get("Phobos/Framework/Upgrades/BuildingUpgrades");

    // ---- What may be done ----

    /// <summary>Why this upgrade cannot join the building's queue, in the player's words, or null. One whose research or earlier upgrade is not done
    /// may: it waits its turn (0.884.0).</summary>
    public static string? Refusal(CompPhobosBuildingUpgrades comp, PhobosBuildingUpgradeDef def)
    {
        PhobosBuildingUpgradeDef? rival = comp.Fitted.FirstOrDefault(def.Rival);
        PhobosBuildingUpgradeDef? rivalQueued = DefDatabase<PhobosBuildingUpgradeDef>.AllDefsListForReading.FirstOrDefault(other => def.Rival(other) && comp.Queue.Has(other.defName, remove: false));
        UpgradeQueueRefusal refusal = UpgradeQueueRule.CanQueueFitting(comp.Has(def), comp.Queue.Find(def.defName) != null, rival != null,
            rival != null && comp.Queue.Has(rival.defName, remove: true), rivalQueued != null);
        return refusal switch
        {
            UpgradeQueueRefusal.Done => "PhobosUpgrade_RefuseFitted".Translate(def.label.Named("UPGRADE")).Resolve(),
            UpgradeQueueRefusal.Queued => "PhobosUpgrade_RefuseQueued".Translate(def.label.Named("UPGRADE")).Resolve(),
            UpgradeQueueRefusal.RivalFitted => "PhobosUpgrade_RefuseInPlaceOf".Translate(rival!.label.Named("OTHER"), def.label.Named("UPGRADE")).Resolve(),
            UpgradeQueueRefusal.RivalQueued => "PhobosUpgrade_RefuseRivalQueued".Translate(rivalQueued!.label.Named("OTHER")).Resolve(),
            _ => null,
        };
    }

    /// <summary>Why taking this fitted upgrade off cannot join the queue, or null.</summary>
    public static string? RemoveRefusal(CompPhobosBuildingUpgrades comp, PhobosBuildingUpgradeDef def)
    {
        PhobosBuildingUpgradeDef? dependant = comp.Fitted.FirstOrDefault(other => other.prerequisite == def && !comp.Queue.Has(other.defName, remove: true));
        UpgradeQueueRefusal refusal = UpgradeQueueRule.CanQueueRemoval(comp.Has(def), comp.Queue.Find(def.defName) != null, dependant != null, needingComingOff: false);
        return refusal switch
        {
            UpgradeQueueRefusal.Done => "PhobosUpgrade_RefuseNotFitted".Translate(def.label.Named("UPGRADE")).Resolve(),
            UpgradeQueueRefusal.Queued => "PhobosUpgrade_RefuseQueued".Translate(def.label.Named("UPGRADE")).Resolve(),
            UpgradeQueueRefusal.Needed => "PhobosUpgrade_RefuseNeeded".Translate(dependant!.label.Named("OTHER")).Resolve(),
            _ => null,
        };
    }

    /// <summary>Whether ordering this now would add it to the queue rather than start it: something is before it, or it cannot go ahead yet.</summary>
    public static bool WouldWait(CompPhobosBuildingUpgrades comp, PhobosBuildingUpgradeDef def, bool remove) =>
        comp.Queue.Any || comp.Queue.Held || comp.Queue.Barred(def, remove) != null;

    // ---- The player's orders ----

    /// <summary>Orders an upgrade: started at once where nothing is before it, else at the end of the queue.</summary>
    public static void Order(CompPhobosBuildingUpgrades comp, PhobosBuildingUpgradeDef def) => Join(comp, def, remove: false, Refusal(comp, def));

    public static void OrderRemoval(CompPhobosBuildingUpgrades comp, PhobosBuildingUpgradeDef def) => Join(comp, def, remove: true, RemoveRefusal(comp, def));

    static void Join(CompPhobosBuildingUpgrades comp, PhobosBuildingUpgradeDef def, bool remove, string? refused)
    {
        if (refused != null)
        {
            Messages.Message(refused, comp.parent, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        comp.Queue.Add(def.defName, remove);
        NamedArgument upgrade = def.label.Named("UPGRADE"), building = comp.parent.LabelShort.Named("BUILDING");
        if (comp.Ordered == def)
        {
            string says = remove ? "PhobosUpgrade_RemovalOrdered".Translate(upgrade, building).Resolve()
                : "PhobosUpgrade_Ordered".Translate(upgrade, building, def.CostText.Named("COST")).Resolve();
            Messages.Message(says, comp.parent, MessageTypeDefOf.SilentInput, historical: false);
            return;
        }
        UpgradeQueues.TellAdded(comp.Queue, "PhobosUpgrade_Queued".Translate(upgrade, building, comp.Queue.PlaceOf(def.defName).Named("PLACE")).Resolve());
        if (Seen.Wants("framework.upgrade-queue.queued", comp.parent, def.defName))
            Seen.Note("framework.upgrade-queue.queued", comp.parent, def.label + ", place " + comp.Queue.PlaceOf(def.defName), def.defName);
    }

    /// <summary>Takes an upgrade out of the queue; one under way is stopped, and what was brought for it is put down beside the building.</summary>
    public static void Cancel(CompPhobosBuildingUpgrades comp, PhobosBuildingUpgradeDef def)
    {
        bool underWay = comp.Ordered == def;
        comp.Queue.TakeOut(def.defName);
        Messages.Message((underWay ? "PhobosUpgrade_Cancelled" : "PhobosUpgrade_TakenOut").Translate(def.label.Named("UPGRADE")).Resolve(), comp.parent,
            MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>
    /// Loses every fitted upgrade that sets <paramref name="figure"/>, with nothing given back (Framework 0.389.0: a standby battery that
    /// froze and cracked). The caller tells the player why. Returns how many were lost.
    /// </summary>
    public static int LoseSetting(CompPhobosBuildingUpgrades comp, string figure)
    {
        var lost = comp.Fitted.Where(def => def.Sets(figure)).ToList();
        foreach (PhobosBuildingUpgradeDef def in lost) comp.SetFitted(def, false);
        return lost.Count;
    }

    // ---- The colonists' work ----

    /// <summary>A material of the order was brought.</summary>
    internal static void Brought(CompPhobosBuildingUpgrades comp, ThingDef what, int count)
    {
        comp.AddDelivered(what, count);
        // The case is the upgrade's name (Framework 0.301.0), so each building's test row stands on its own upgrades.
        string? upgrade = comp.Ordered?.defName;
        if (Seen.Wants("framework.building-upgrade.delivered", comp.parent, upgrade))
            Seen.Note("framework.building-upgrade.delivered", comp.parent, what.label + " x" + count, upgrade);
    }

    /// <summary>A colonist's work on the order this tick; returns true when it is done.</summary>
    internal static bool Work(CompPhobosBuildingUpgrades comp, float amount)
    {
        if (!comp.ReadyForWork) return false;
        comp.AddWork(amount);
        if (comp.WorkDone < comp.TotalWork) return false;
        Finish(comp);
        return true;
    }

    static void Finish(CompPhobosBuildingUpgrades comp)
    {
        FinishOrder(comp);
        // The next in the queue starts at once (0.884.0).
        comp.Queue.Look();
    }

    static void FinishOrder(CompPhobosBuildingUpgrades comp)
    {
        PhobosBuildingUpgradeDef def = comp.Ordered!;
        bool removing = comp.Removing;
        comp.ClearOrder();
        comp.SetFitted(def, !removing);
        if (removing)
        {
            var refund = new Dictionary<ThingDef, int>();
            foreach ((ThingDef what, int count) in def.Cost)
            {
                int back = BuildingUpgradeRule.Refund(count, def.refundShare);
                if (back > 0) refund[what] = back;
            }
            if (comp.parent.Spawned) BuildingWorks.PutDown(refund, comp.parent.Position, comp.parent.Map);
            Messages.Message("PhobosUpgrade_Removed".Translate(def.label.Named("UPGRADE"), comp.parent.LabelShort.Named("BUILDING")).Resolve(),
                comp.parent, MessageTypeDefOf.PositiveEvent, historical: false);
            Seen.Note("framework.building-upgrade.removed", comp.parent, def.label, def.defName);
            return;
        }
        Messages.Message("PhobosUpgrade_Fitted".Translate(def.label.Named("UPGRADE"), comp.parent.LabelShort.Named("BUILDING")).Resolve(),
            comp.parent, MessageTypeDefOf.PositiveEvent, historical: false);
        Seen.Note("framework.building-upgrade.fitted", comp.parent, def.label, variant: def.defName);
    }

    // ---- Words ----

    /// <summary>The order's line for the inspect pane and the window: what it waits for, or how far along it is.</summary>
    public static string OrderLine(CompPhobosBuildingUpgrades comp)
    {
        PhobosBuildingUpgradeDef def = comp.Ordered!;
        if (comp.Removing)
        {
            return "PhobosUpgrade_LineRemoving".Translate(def.label.Named("UPGRADE"), comp.Progress.ToStringPercent().Named("DONE")).Resolve();
        }
        List<(ThingDef what, int count)> missing = comp.Missing();
        if (missing.Count > 0)
        {
            return "PhobosUpgrade_LineWaiting".Translate(def.label.Named("UPGRADE"),
                missing.Select(line => line.what.label + " x" + line.count).ToCommaList(useAnd: true).Named("MATERIALS")).Resolve();
        }
        return "PhobosUpgrade_LineFitting".Translate(def.label.Named("UPGRADE"), comp.Progress.ToStringPercent().Named("DONE")).Resolve();
    }
}
