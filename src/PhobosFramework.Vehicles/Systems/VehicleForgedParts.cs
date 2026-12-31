using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Items;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

// Forged parts where they are fitted (Framework 0.1045.0; docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM318; the owner's card of 31 Dec 2026, "All
// of it now"): a vehicle remembers which of its parts were replaced with forged ones, or built with them, and a generator hall how many of its crankshafts
// were. Each wears more slowly for it, by the core's one rule (ForgedRule).

/// <summary>Which of one vehicle's parts are forged. Held by its fittings, which save it.</summary>
public sealed class VehicleForgedParts
{
    readonly CompPhobosVehicleSystems comp; // not saved: whose they are
    /// <summary>The mark of each forged part, by its key.</summary>
    Dictionary<string, ForgeMark> marks = new();

    public VehicleForgedParts(CompPhobosVehicleSystems comp) => this.comp = comp;

    public ForgeMark Of(string partKey) => marks.Count == 0 ? ForgeMark.None : marks.GetValueOrDefault(partKey, ForgeMark.None);

    /// <summary>What a part's wear is multiplied by.</summary>
    public float Wear(string partKey) => ForgedRule.Wear(Of(partKey));

    public void ExposeData()
    {
        Scribe_Collections.Look(ref marks, "PhobosVehicleSystems_Forged", LookMode.Value, LookMode.Value);
        marks ??= new Dictionary<string, ForgeMark>();
    }

    /// <summary>A part was replaced with these goods: it is forged where every such part among them was, and as good as the plainest of them.</summary>
    internal void Replaced(VehicleComponent part, List<(ThingDef def, int count)> payment)
    {
        marks.Remove(part.props.key);
        List<ThingDef> may = payment.Where(static line => line.def.HasComp(typeof(CompPhobosForged))).Select(static line => line.def).ToList();
        if (may.Count == 0) return;
        List<CompPhobosVehicleSystems.TakenKit> kits = comp.TakeTakenKits(may);
        if (kits.Count == 0) return;
        ForgeMark mark = kits.Min(static kit => kit.Mark);
        if (mark == ForgeMark.None) return;
        marks[part.props.key] = mark;
        if (Seen.Wants("vehicles.forged-part", comp.Vehicle, "replaced"))
            Seen.Note("vehicles.forged-part", comp.Vehicle, part.props.label, "replaced", new[] { new KeyValuePair<string, double>("wear", Wear(part.props.key)) });
    }

    /// <summary>
    /// It has just been built with these: of each kind of part, the share that was forged is the share of the vehicle's own parts of that kind that are, the
    /// fine ones first. A kit serves several wheels, so it goes by share and not by number.
    /// </summary>
    internal void Built(ForgedGoods goods)
    {
        if (comp.Vehicle.statHandler == null) return;
        var fitted = new List<string>();
        foreach (IGrouping<ThingDef, VehicleComponent> kind in comp.Vehicle.statHandler.components.Select(part => (part, def: Kit(part)))
            .Where(static each => each.def != null).GroupBy(static each => each.def!, static each => each.part))
        {
            if (goods.Of(kind.Key) is not { all: > 0 } used) continue;
            List<VehicleComponent> parts = kind.ToList();
            int fine = parts.Count * used.fine / used.all, forged = parts.Count * (used.fine + used.forged) / used.all;
            for (int i = 0; i < forged; i++)
            {
                marks[parts[i].props.key] = i < fine ? ForgeMark.Fine : ForgeMark.Forged;
                fitted.Add(parts[i].props.label);
            }
        }
        if (fitted.Count > 0 && Seen.Wants("vehicles.forged-part", comp.Vehicle, "built"))
            Seen.Note("vehicles.forged-part", comp.Vehicle, fitted.ToCommaList(), "built", new[] { new KeyValuePair<string, double>("parts", fitted.Count) });
    }

    /// <summary>The part that may be forged of what replaces this one, or null: what it was built with too.</summary>
    ThingDef? Kit(VehicleComponent part) =>
        comp.Repairs.SuppliesOf(part).FirstOrDefault(static def => def.HasComp(typeof(CompPhobosForged)));

    /// <summary>The line of a part on the Health tab, or null for one that is not forged.</summary>
    public string? Line(string partKey) => Of(partKey) switch
    {
        ForgeMark.Forged => "PhobosForged_PartLine".Translate().Resolve(),
        ForgeMark.Fine => "PhobosForged_PartLineFine".Translate().Resolve(),
        _ => null,
    };
}

/// <summary>What was built into something, of the parts that may be forged: how many of each, and how many of those were.</summary>
public sealed class ForgedGoods
{
    readonly Dictionary<ThingDef, (int all, int forged, int fine)> used = new();

    public (int all, int forged, int fine) Of(ThingDef def) => used.GetValueOrDefault(def);

    /// <summary>What a frame holds, or null where none of it is forged.</summary>
    public static ForgedGoods? In(IEnumerable<Thing> held)
    {
        ForgedGoods? goods = null;
        bool any = false;
        foreach (Thing thing in held)
        {
            if ((thing as ThingWithComps)?.GetComp<CompPhobosForged>() is not { } comp) continue;
            goods ??= new ForgedGoods();
            (int all, int forged, int fine) = goods.Of(thing.def);
            goods.used[thing.def] = (all + thing.stackCount, forged + (comp.mark == ForgeMark.Forged ? thing.stackCount : 0), fine + (comp.mark == ForgeMark.Fine ? thing.stackCount : 0));
            any |= comp.mark != ForgeMark.None;
        }
        return any ? goods : null;
    }
}

/// <summary>
/// Notes what was forged of the goods in a frame while the game turns it into the finished thing, for what is then set down to read. The game uses the goods up
/// before the thing exists, and tells nobody. Vehicle Framework finishes its vehicles' frames in a prefix of its own on the same method, so this one runs before it.
/// <para>Cost: one pass over a frame's few stacks as it is finished.</para>
/// </summary>
[HarmonyPatch(typeof(Frame), nameof(Frame.CompleteConstruction))]
static class ForgedGoodsAtWork
{
    /// <summary>What is being built in now, or null.</summary>
    public static ForgedGoods? Now { get; private set; }

    [HarmonyPriority(Priority.First)]
    static void Prefix(Frame __instance) => Now = ForgedGoods.In(__instance.resourceContainer);

    static void Finalizer() => Now = null;
}

/// <summary>On a building that remembers how many of one part it was built with were forged (a generator hall's crankshafts).</summary>
public class CompProperties_PhobosForgedShare : CompProperties
{
    public ThingDef? part;

    public CompProperties_PhobosForgedShare() => compClass = typeof(CompPhobosForgedShare);
}

/// <summary>A building's forged parts, noted as it is built (<see cref="Input_ForgedWear"/> reads them).</summary>
public class CompPhobosForgedShare : ThingComp
{
    int all, forged, fine;

    /// <summary>What their wear is multiplied by, 1 where none is forged.</summary>
    public float Wear => ForgedRule.Wear(forged, fine, all);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (respawningAfterLoad || all > 0 || ((CompProperties_PhobosForgedShare)props).part is not { } part || ForgedGoodsAtWork.Now?.Of(part) is not { all: > 0 } used) return;
        (all, forged, fine) = used;
        if (Seen.Wants("vehicles.forged-hall", parent)) Seen.Note("vehicles.forged-hall", parent, part.label, null, new[] { new KeyValuePair<string, double>("wear", Wear) });
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref all, "PhobosForged_all");
        Scribe_Values.Look(ref forged, "PhobosForged_forged");
        Scribe_Values.Look(ref fine, "PhobosForged_fine");
    }

    public override string CompInspectStringExtra() => forged + fine == 0 ? ""
        : "PhobosForged_Share".Translate((forged + fine).Named("COUNT"), all.Named("ALL"), ((CompProperties_PhobosForgedShare)props).part!.label.Named("PART")).Resolve();
}

/// <summary>What a building's forged parts multiply its wear by: 1 where none is.</summary>
public class Input_ForgedWear : MachineInput
{
    protected override float Raw(MachineContext context) => context is BuildingContext building ? building.Comp.parent.GetComp<CompPhobosForgedShare>()?.Wear ?? 1f : 1f;
}
