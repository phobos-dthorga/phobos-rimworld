using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Machines;
using Phobos.Framework.Upgrades;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

// Keeping a hull once she is built (Framework 0.935.0; YD17 to YD23 of docs/development/strategic-submarine-yard.md, slice sub-yd-s5). Her systems wear by
// the machine model (a loadout with hull set, in the owning mod's XML); what is here is the rest: each dive tires her hull, the days at sea are
// counted for her homecoming and her refit, and a long overhaul in the dock, a staged build of its own, makes an old boat new.
// Worn out she never sinks and is never stranded: what fails takes speed, depth, hearing or quiet, and she can always hide at her first rung below
// the surface and come home (YD23).

public partial class CompPhobosHullYard
{
    /// <summary>Hours at sea, since she last lay at a berth or in a dock of the colony's.</summary>
    float seaHours;
    bool overhauling;
    readonly StagedWork overhaul;

    /// <summary>What the builders work on now: her last stages, or her overhaul's.</summary>
    StagedWork Current => overhauling ? overhaul : work;
    bool AtWork => building || overhauling;

    public bool Overhauling => overhauling;
    public StagedWork OverhaulWork => overhaul;
    public float SeaHours => seaHours;

    CompPhobosVehicleSystems? Systems => parent.GetComp<CompPhobosVehicleSystems>();

    // ---- Her hull tires by her dives (YD18) ----

    /// <summary>She has changed depth: going deeper adds to her fatigue, by how deep, until her hulls are inspected in the dock.</summary>
    internal void Dived(double fromMetres, double toMetres, double testDepthMetres)
    {
        if (!Props.divesTire || Props.fatigueQuantity == null || testDepthMetres <= 0 || Systems is not { } comp) return;
        double cost = HullUpkeepRule.CycleCost(fromMetres / testDepthMetres, toMetres / testDepthMetres, Props.fatigueCycles);
        if (cost <= 0 || !comp.TryGetQuantity(Props.fatigueQuantity, out float before)) return;
        comp.AddToQuantity(Props.fatigueQuantity, (float)cost);
        comp.TryGetQuantity(Props.fatigueQuantity, out float after);
        if (Seen.Wants("vehicles.hull-fatigue", parent))
        {
            Seen.Note("vehicles.hull-fatigue", parent, $"{fromMetres:0} m to {toMetres:0} m", null, new[]
            {
                new KeyValuePair<string, double>("metres", toMetres), new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", after),
            });
        }
    }

    // ---- A patrol, and coming home from it (YD19, YD22) ----

    /// <summary>The time since the last look: at sea it is counted, and at the colony's own berth or dock a patrol long enough to matter ends.</summary>
    void LookAtPatrol(float hours)
    {
        if (Vehicle.Faction != Faction.OfPlayer) return;
        if (HullYards.AtSea(Vehicle))
        {
            seaHours += hours;
            return;
        }
        if (seaHours <= 0f || !Vehicle.Spawned || !Vehicle.Map.IsPlayerHome || (Moorings.PostOf(Vehicle) == null && !HullRooms.InDock(Vehicle))) return;
        float away = seaHours;
        seaHours = 0f;
        if (away >= Props.patrolHours) ComeHome(away);
    }

    void ComeHome(float away)
    {
        // A refit asked for before she sailed, with work left for the dock, is asked for afresh: what was done then has worn again since.
        if (Systems is { ServiceRequested: true } asked) asked.SetServiceRequested(true);
        List<RefitItem> list = HullRefits.Wanted(Vehicle);
        string days = (away / GenDate.HoursPerDay).ToString("0.#");
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        Messages.Message((list.Count == 0
            ? "PhobosHullYard_HomeSound".Translate(name, days.Named("DAYS"))
            : "PhobosHullYard_HomeRefit".Translate(name, days.Named("DAYS"), HullRefits.WorkWords(list).Named("WORK"))).Resolve(), Vehicle, MessageTypeDefOf.PositiveEvent);
        int glad = 0;
        if (Props.homeThought is { } thought)
        {
            foreach (Pawn pawn in HullCrews.Aboard(Vehicle))
            {
                if (pawn.needs?.mood == null) continue;
                pawn.needs.mood.thoughts.memories.TryGainMemory(ThoughtMaker.MakeThought(thought, away >= Props.longPatrolHours && thought.stages.Count > 1 ? 1 : 0));
                glad++;
            }
        }
        if (Seen.Wants("vehicles.hull-home", parent))
            Seen.Note("vehicles.hull-home", parent, list.Count + " systems to refit", null, new[]
            {
                new KeyValuePair<string, double>("days", away / GenDate.HoursPerDay), new KeyValuePair<string, double>("systems", list.Count), new KeyValuePair<string, double>("people", glad),
            });
    }

    /// <summary>The dev button's month at sea: her systems, her hull and her age as much worn as a hard patrol leaves them, and the days counted for her
    /// homecoming at the next look.</summary>
    void DevPatrol()
    {
        if (Systems is not { } comp) return;
        const float days = 30f;
        foreach (RefitItem item in HullRefits.All(Vehicle)) comp.AddToQuantity(item.Service.dueQuantity, days / Props.keptWearsOutDays);
        if (Props.ageQuantity != null && Props.ageSeaDays > 0f) comp.AddToQuantity(Props.ageQuantity, days / Props.ageSeaDays);
        seaHours += days * GenDate.HoursPerDay;
        comp.UpdateNow(evenIfNoTimePassed: true);
    }

    // ---- Her overhaul (YD21) ----

    /// <summary>Why her overhaul cannot start now, or null.</summary>
    public string? OverhaulRefusal()
    {
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        if (overhauling) return "PhobosHullYard_OverhaulUnderWay".Translate(name).Resolve();
        if (building) return "PhobosHullYard_RefuseMove".Translate(name).Resolve();
        if (!HullYards.InDryDock(Vehicle)) return "PhobosHullYard_OverhaulNeedsDock".Translate(name).Resolve();
        return null;
    }

    /// <summary>Everything her overhaul's stages take, as a line of goods for the player to weigh before it starts.</summary>
    public string OverhaulGoods()
    {
        var goods = new Dictionary<ThingDef, int>();
        foreach (PhobosMapStage stage in Props.overhaul)
            foreach (ThingDefCountClass cost in stage.cost)
                goods[cost.thingDef] = goods.TryGetValue(cost.thingDef, out int had) ? had + cost.count : cost.count;
        return goods.Select(static pair => pair.Value + " " + pair.Key.label).ToCommaList(useAnd: true);
    }

    /// <summary>Starts her overhaul: from now until its last stage stands she is no boat in commission, and the dock keeps its water out.</summary>
    public bool StartOverhaul()
    {
        if (Props.overhaul.Count == 0 || OverhaulRefusal() != null) return false;
        overhaul.Restart();
        overhauling = true;
        Messages.Message("PhobosHullYard_OverhaulStarted".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle, MessageTypeDefOf.NeutralEvent);
        Seen.Note("vehicles.hull-overhaul", parent, null, "started");
        return true;
    }

    /// <summary>Calls it off: what was brought and is not built in is set down beside her; the work done, and what it used, is lost.</summary>
    public void StopOverhaul()
    {
        if (!overhauling) return;
        overhauling = false;
        Dictionary<ThingDef, int> back = overhaul.TakeBrought();
        if (parent.Spawned && back.Count > 0) BuildingWorks.PutDown(back, parent.Position, parent.Map);
        overhaul.Restart();
        Messages.Message("PhobosHullYard_OverhaulStopped".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle, MessageTypeDefOf.NeutralEvent);
        Seen.Note("vehicles.hull-overhaul", parent, null, "called off");
    }

    /// <summary>Its last stage stands: every system of hers is as new, her hulls are inspected and her age starts again.</summary>
    void EndOverhaul()
    {
        overhauling = false;
        int renewed = HullUpkeep.Renew(Vehicle);
        // Nothing is left for a refit that was asked for before.
        Systems?.SetServiceRequested(false);
        overhaul.Restart();
        // Every machine of hers has been out and is seated anew, so she no longer sounds as her makers knew her (SO19).
        CompPhobosHullRooms? rooms = HullRooms.Of(Vehicle);
        Faction? knew = rooms?.KnowsHerSound;
        if (rooms?.builtBy != null) rooms.soundChanged = true;
        if (Vehicle.Faction == Faction.OfPlayer)
        {
            TaggedString text = "PhobosHullYard_OverhauledText".Translate(Vehicle.LabelShort.Named("VEHICLE"));
            if (knew != null) text += "\n\n" + "PhobosHullYard_OverhauledSound".Translate(knew.Named("FACTION"));
            Find.LetterStack.ReceiveLetter("PhobosHullYard_OverhauledLabel".Translate(Vehicle.LabelShort.Named("VEHICLE")), text, LetterDefOf.PositiveEvent, Vehicle);
        }
        if (knew != null && Seen.Wants("vehicles.known-sound", parent, "overhauled"))
            Seen.Note("vehicles.known-sound", parent, knew.Name, "overhauled", new[] { new System.Collections.Generic.KeyValuePair<string, double>("known", rooms!.KnowsHerSound != null ? 1 : 0) });
        if (Seen.Wants("vehicles.hull-overhaul", parent)) Seen.Note("vehicles.hull-overhaul", parent, renewed + " readings renewed", "done");
    }

    void ExposeUpkeep()
    {
        Scribe_Values.Look(ref seaHours, "PhobosHullYard_SeaHours");
        Scribe_Values.Look(ref overhauling, "PhobosHullYard_Overhauling");
        if (Scribe.mode != LoadSaveMode.Saving || overhauling) overhaul.Expose("PhobosHullYard_Overhaul");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        // A Def that lost its overhaul's stages leaves nothing to work on.
        if (overhauling && overhaul.AllBuilt) overhauling = false;
    }
}

/// <summary>One line of a hull's refit list: a worn system, what its service is, how worn it is and the person-days that takes.</summary>
public readonly record struct RefitItem(SystemState State, ServiceSpec Service, float Wear, float PersonDays);

/// <summary>
/// A hull's refit list (YD19), read from her systems' wear and never saved: which are worn enough to be worth opening up, what is done at her berth and
/// what waits for a drained dock, and the person-days each takes. The work itself is the vehicles' own service, by several mechanics at once.
/// </summary>
public static class HullRefits
{
    /// <summary>A person-day of a mechanic of construction speed 1, in the service's own work: half the day's ticks, as her building's stages count it.</summary>
    public const float WorkPerPersonDay = GenDate.TicksPerDay * Phobos.Framework.Rules.StagedBuildRule.WorkingShareOfDay;

    /// <summary>Every system of hers that is refitted, worn or not, in her loadout's order.</summary>
    public static List<RefitItem> All(VehiclePawn vehicle)
    {
        var items = new List<RefitItem>();
        if (vehicle.GetCachedComp<CompPhobosVehicleSystems>() is not { Usable: true } comp) return items;
        foreach (SystemState state in comp.States)
        {
            if (state.Def.service is not { workByWear: true } service || !comp.IsEnabled(state)) continue;
            int index = state.Def.QuantityIndex(service.dueQuantity);
            if (index >= 0) items.Add(new RefitItem(state, service, (float)state.values[index], comp.Servicing.WorkOf(state) / WorkPerPersonDay));
        }
        return items;
    }

    /// <summary>Those worn enough for a refit to see to, by the same rule the refit itself goes by.</summary>
    public static List<RefitItem> Wanted(VehiclePawn vehicle) => All(vehicle).Where(item => vehicle.GetCachedComp<CompPhobosVehicleSystems>() is { } comp && !comp.Servicing.HardlyWorn(item.State)).ToList();

    static float Days(IEnumerable<RefitItem> items, bool inDock) => items.Where(item => item.Service.inDock == inDock).Sum(static item => item.PersonDays);

    /// <summary>What a refit takes, in words: so many person-days at her berth, and so many in the dock.</summary>
    public static string WorkWords(List<RefitItem> items)
    {
        float berth = Days(items, false), dock = Days(items, true);
        NamedArgument b = berth.ToString("0.#").Named("BERTH"), d = dock.ToString("0.#").Named("DOCK");
        return (dock <= 0f ? "PhobosHullYard_WorkBerth".Translate(b) : berth <= 0f ? "PhobosHullYard_WorkDock".Translate(d) : "PhobosHullYard_WorkBoth".Translate(b, d)).Resolve();
    }

    /// <summary>The refit list for her window: a line for each worn system, then what it all takes; or that nothing needs it.</summary>
    public static IEnumerable<string> Lines(VehiclePawn vehicle)
    {
        if (All(vehicle).Count == 0) yield break;
        List<RefitItem> wanted = Wanted(vehicle);
        if (wanted.Count == 0)
        {
            yield return "PhobosHullYard_NothingWorn".Translate().Resolve();
            yield break;
        }
        yield return "PhobosHullYard_RefitList".Translate(WorkWords(wanted).Named("WORK")).Resolve();
        foreach (RefitItem item in wanted.OrderByDescending(static item => item.Wear))
        {
            yield return "  - " + (item.Service.inDock ? "PhobosHullYard_RefitLineDock" : "PhobosHullYard_RefitLine").Translate(item.State.Def.label.Named("SYSTEM"),
                item.Wear.ToStringPercent().Named("WORN"), item.PersonDays.ToString("0.#").Named("DAYS")).Resolve();
        }
    }

    /// <summary>Why asking for a refit would do nothing now, or null.</summary>
    public static string? Refusal(CompPhobosVehicleSystems comp) => HullYards.Of(comp.Vehicle)?.MoveRefusal ?? (comp.ServiceRequested || comp.Servicing.AnythingToService ? null : "PhobosHullYard_NothingWorn".Translate().Resolve());

    /// <summary>The refit order on her command bar: on until everything worn is seen to.</summary>
    public static Command_Toggle Gizmo(CompPhobosVehicleSystems comp)
    {
        List<RefitItem> wanted = Wanted(comp.Vehicle);
        var refit = new Command_Toggle
        {
            defaultLabel = "PhobosHullYard_Refit".Translate(),
            defaultDesc = "PhobosHullYard_RefitDesc".Translate() + (wanted.Count > 0 ? "\n\n" + string.Join("\n", Lines(comp.Vehicle)) : ""),
            icon = SystemIcons.Service,
            isActive = () => comp.ServiceRequested,
            toggleAction = () => comp.SetServiceRequested(!comp.ServiceRequested),
        };
        if (Refusal(comp) is { } why) refit.Disable(why);
        return refit;
    }
}

/// <summary>A hull's wear as a whole: made as new by her overhaul, and as a boat other people keep would have it.</summary>
public static class HullUpkeep
{
    /// <summary>The days a boat other people keep is out on each patrol [A].</summary>
    public const double KeptPatrolDays = 30;

    /// <summary>Every reading of hers that rises with wear, back to its least. How many there were.</summary>
    public static int Renew(VehiclePawn vehicle)
    {
        if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { Usable: true } comp) return 0;
        int renewed = 0;
        foreach (SystemState state in comp.States)
        {
            foreach (QuantitySpec quantity in state.Def.quantities)
            {
                if (quantity.wears != QuantityWear.Rises || quantity.Derived) continue;
                comp.SetQuantity(quantity.name, quantity.min);
                renewed++;
            }
        }
        comp.UpdateNow(evenIfNoTimePassed: true);
        return renewed;
    }

    /// <summary>
    /// Gives a boat somebody else keeps the wear her age would have left her (YD17, for the vehicles' rule that every mechanic knows other
    /// factions' vehicles): her systems between two refits, and her age by her days at sea. The same age gives the same boat.
    /// </summary>
    public static void AsKept(VehiclePawn vehicle, double ageDays)
    {
        if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { Usable: true } comp || HullYards.Of(vehicle)?.Props is not { } props) return;
        foreach (SystemState state in comp.States)
        {
            if (state.Def.service is not { workByWear: true } service) continue;
            comp.SetQuantity(service.dueQuantity, (float)HullUpkeepRule.KeptWear(ageDays, KeptPatrolDays, props.keptWearsOutDays));
        }
        if (props.ageQuantity != null && props.ageSeaDays > 0f)
            comp.SetQuantity(props.ageQuantity, Mathf.Clamp01((float)(HullUpkeepRule.SeaDays(ageDays) / props.ageSeaDays)));
        if (Seen.Wants("vehicles.hull-kept", vehicle)) Seen.Note("vehicles.hull-kept", vehicle, null, null, new[] { new KeyValuePair<string, double>("ageDays", ageDays) });
    }
}
