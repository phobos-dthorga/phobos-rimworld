using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Phobos.Framework.Rules;
using PipeSystem;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Factory;

/// <summary>
/// Colonists bring a factory machine what its hoppers lack (0.21.0; the owner's request of 18 Dec 2026: machines "excellent at mass
/// production" stall for want of materials "that in a lot of instances, can simply be brought to them by an idle pawn or several";
/// docs/development/systems/factory.md, "Bring missing materials"). Off on every machine until the player switches it on (<see cref="CompHandLoad"/>).
/// <para>Pipe System already has colonists load the machines that take no hoppers (its WorkGiver_BringToProcessor serves the machines it
/// lists as awaiting ingredients). A machine that takes from hoppers is never listed, so this is a hauling job of our own beside it. It
/// puts what it brings in through Pipe System's own <c>AdvancedProcessorsManager.AddIngredient</c>, the same call a hopper's contents go
/// through, so the machine cannot tell hand-loaded steel from hopper steel. Read from Vanilla Expanded Framework's public source
/// (Vanilla-Expanded/VanillaExpandedFramework, PipeSystem/Utility/Process.cs and Jobs/WorkGiver_BringToProcessor.cs, at afb6a8f4).</para>
/// <para>A colonist brings an ingredient only while the bill the machine is on needs it, less what its hoppers hold and what others are
/// already carrying (<see cref="TopUpRule.ToBring"/>), so several colonists can carry to one machine and none brings what a hopper
/// already has. Never from storage on any factory machine's input cell, where it is waiting for that machine. A bill set to repeat
/// forever is Pipe System's own "run while the hoppers hold some of everything": until they do, it is not the bill the machine is on,
/// so it is never started by hand, and colonists never carry off the whole stockpile for it.</para>
/// Nothing here is saved: the lists are worked out again as machines spawn.
/// </summary>
public static class HandLoading
{
    /// <summary>How far, in cells, from the first stack the further stacks of one load may lie (authored: a short walk, as the game's own
    /// gathering of a bill's ingredients keeps to a small area).</summary>
    public const float GatherRadius = 12f;

    /// <summary>The machines on one map: those that take the switch, and those it is on for.</summary>
    sealed class MapMachines
    {
        public readonly List<CompHandLoad> All = new();
        public readonly List<Thing> On = new();
        /// <summary>Every input cell of every such machine on the map; a cache, worked out again when one is added or taken away.</summary>
        public HashSet<IntVec3>? InputCells;
    }

    static readonly ConditionalWeakTable<Map, MapMachines> maps = new();
    /// <summary>Whether a Def's machine fills from hoppers; a cache of what its Def says, never saved.</summary>
    static readonly Dictionary<ThingDef, bool> takesFromHoppers = new();

    /// <summary>
    /// Gives every Pipe System machine type the switch at load, so it covers VFE Factory's machines, ours and any other mod's without a
    /// patch per building. Whether it shows is read at play (<see cref="TakesFromHoppers"/>), since some bills are added later at load.
    /// </summary>
    public static void AddSwitches()
    {
        int added = 0;
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.comps == null || !def.comps.Any(p => p is CompProperties_AdvancedResourceProcessor)) continue;
            if (def.comps.Any(p => p is CompProperties_HandLoad)) continue;
            def.comps.Add(new CompProperties_HandLoad());
            added++;
        }
        FactoryMod.Logger.Info($"Added the \"Bring missing materials\" switch to {added} machine types; it shows on those that take from hoppers.");
    }

    /// <summary>Whether a machine of this Def takes its materials from hoppers, so that the switch has a use on it.</summary>
    public static bool TakesFromHoppers(ThingDef def)
    {
        if (takesFromHoppers.TryGetValue(def, out bool found)) return found;
        found = def.GetCompProperties<CompProperties_AdvancedResourceProcessor>()?.processes?
            .Any(p => p != null && p.autoGrabFromHoppers && !p.autoInputSlots.NullOrEmpty()) == true;
        takesFromHoppers[def] = found;
        return found;
    }

    static MapMachines For(Map map) => maps.GetValue(map, _ => new MapMachines());

    public static void Register(CompHandLoad comp, Map map)
    {
        MapMachines machines = For(map);
        if (!machines.All.Contains(comp)) machines.All.Add(comp);
        if (comp.On && !machines.On.Contains(comp.parent)) machines.On.Add(comp.parent);
        machines.InputCells = null;
    }

    public static void Unregister(CompHandLoad comp, Map map)
    {
        if (!maps.TryGetValue(map, out MapMachines? machines)) return;
        machines.All.Remove(comp);
        machines.On.Remove(comp.parent);
        machines.InputCells = null;
    }

    /// <summary>The player's switch. Says what it did; no look target, so switching many machines at once shows one message.</summary>
    public static void SetOn(CompHandLoad comp, bool value)
    {
        comp.On = value;
        if (comp.parent.Spawned)
        {
            MapMachines machines = For(comp.parent.Map);
            machines.On.Remove(comp.parent);
            if (value) machines.On.Add(comp.parent);
        }
        Messages.Message((value ? "PhobosFactory_HandLoadOn" : "PhobosFactory_HandLoadOff").Translate(), MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>The machines on a map whose switch is on.</summary>
    public static List<Thing> MachinesOn(Map map) => maps.TryGetValue(map, out MapMachines? machines) ? machines.On : EmptyList;

    static readonly List<Thing> EmptyList = new();

    /// <summary>Whether a cell is an input cell of any factory machine on the map: what lies there waits for that machine.</summary>
    public static bool IsInputCell(IntVec3 cell, Map map)
    {
        if (!maps.TryGetValue(map, out MapMachines? machines)) return false;
        machines.InputCells ??= InputCellsOf(machines.All);
        return machines.InputCells.Contains(cell);
    }

    static HashSet<IntVec3> InputCellsOf(List<CompHandLoad> comps)
    {
        var cells = new HashSet<IntVec3>();
        foreach (CompHandLoad comp in comps)
        {
            Thing machine = comp.parent;
            var processes = machine.def.GetCompProperties<CompProperties_AdvancedResourceProcessor>()?.processes;
            if (processes == null) continue;
            foreach (ProcessDef process in processes)
            {
                if (process?.autoInputSlots == null) continue;
                foreach (IntVec3 slot in process.autoInputSlots) cells.Add(machine.Position + slot.RotatedBy(machine.Rotation));
            }
        }
        return cells;
    }

    /// <summary>The bill a machine is on now, or null: none, or none that should run now.</summary>
    static Process? CurrentProcess(Thing machine)
    {
        var processor = machine.TryGetComp<CompAdvancedResourceProcessor>();
        Process? process = processor?.Process;
        return process != null && process.ShouldDoNow() ? process : null;
    }

    /// <summary>
    /// Whether a thing may go in for an ingredient: Pipe System's own test when it reads a hopper (Process.CheckInputSlots), so a colonist
    /// never brings what the machine would refuse.
    /// </summary>
    public static bool Matches(ProcessDef.Ingredient ingredient, Process process, Thing thing)
    {
        if (ingredient.onlySmeltable && !thing.Smeltable) return false;
        if (ingredient.onlyFreshCorpses && thing.TryGetComp<CompRottable>()?.Stage != RotStage.Fresh) return false;
        if (ingredient.thingCategory != null)
        {
            if (!thing.def.IsWithinCategory(ingredient.thingCategory) || ingredient.disallowedThingDefs.Contains(thing.def)) return false;
            return !process.Def.disallowMixing || process.GetLastStoredIngredient() is not { } stored || thing.def == stored;
        }
        return thing.def == ingredient.thing;
    }

    /// <summary>Whether an owner is filled from things a colonist could carry: not from a pipe, and naming a thing or a category.</summary>
    static bool Carried(ThingAndResourceOwner owner) => owner.PipeNetDef == null && (owner.ThingDef != null || owner.ThingCategoryDef != null);

    /// <summary>How much of an ingredient lies in the machine's hoppers now, read as Pipe System reads them.</summary>
    public static int InHoppers(Thing machine, Process process, ProcessDef.Ingredient ingredient)
    {
        int count = 0;
        Map map = machine.Map;
        foreach (IntVec3 slot in process.Def.autoInputSlots)
        {
            IntVec3 cell = machine.Position + slot.RotatedBy(machine.Rotation);
            if (!cell.InBounds(map)) continue;
            if (process.Def.onlyGrabAndOutputToFactoryHoppers && !process.InputFactoryHopperDetected(cell)) continue;
            foreach (Thing thing in map.thingGrid.ThingsListAtFast(cell))
            {
                if (Matches(ingredient, process, thing)) count += thing.stackCount;
                if (thing is IFactoryExposedThingHolder holder && holder.GetInnerContainer() is { } inner)
                {
                    foreach (Thing held in inner) if (Matches(ingredient, process, held)) count += held.stackCount;
                }
            }
        }
        return count;
    }

    /// <summary>The colonists other than <paramref name="except"/> carrying to a machine now, and how much of what each owner wants.</summary>
    static int OthersAt(Thing machine, Pawn except, Process? process, ProcessDef.Ingredient? ingredient, out int coming)
    {
        int haulers = 0;
        coming = 0;
        List<Pawn> pawns = machine.Map.mapPawns.SpawnedPawnsInFaction(except.Faction);
        for (int i = 0; i < pawns.Count; i++)
        {
            Pawn pawn = pawns[i];
            if (pawn == except) continue;
            Job? job = pawn.CurJob;
            if (job == null || job.def != HandLoadDefOf.PhobosFactory_HandLoad || job.targetB.Thing != machine) continue;
            haulers++;
            Thing? material = pawn.carryTracker?.CarriedThing ?? job.targetA.Thing;
            if (ingredient != null && process != null && material != null && Matches(ingredient, process, material))
            {
                coming += Math.Max(0, job.count) + (pawn.carryTracker?.CarriedThing?.stackCount ?? 0);
            }
        }
        return haulers;
    }

    /// <summary>
    /// The job that brings a machine one load of what it lacks, or null (with the reason set for the right-click menu). Each ingredient
    /// of the bill in turn: what it still wants, less what its hoppers hold and what others carry; then the nearest stack colonists may
    /// take, and more of the same within <see cref="GatherRadius"/> while the hauler has room.
    /// </summary>
    public static Job? JobFor(Pawn pawn, Thing machine, bool forced)
    {
        if (machine.TryGetComp<CompHandLoad>() is not { On: true }) return null;
        if (machine.Faction != pawn.Faction || machine.IsForbidden(pawn) || machine.IsBurning()) return null;
        if (machine.Map.designationManager.DesignationOn(machine, DesignationDefOf.Deconstruct) != null) return null;
        if (machine.TryGetComp<CompFlickable>() is { SwitchIsOn: false })
        {
            JobFailReason.Is("PhobosFactory_HandLoadSwitchedOff".Translate());
            return null;
        }
        if (CurrentProcess(machine) is not { } process) return null;
        // Many hands (src/AGENTS.md): as many haulers at once as the Framework's rule gives a machine of its size.
        int most = ManyHandsRule.Workers(machine.def.size.x * machine.def.size.z);
        if (OthersAt(machine, pawn, process, null, out _) >= most)
        {
            JobFailReason.Is("PhobosFactory_HandLoadEnoughHands".Translate(most.Named("COUNT")));
            return null;
        }
        if (!pawn.CanReach(machine, PathEndMode.Touch, Danger.Deadly)) return null;

        List<ThingAndResourceOwner> owners = process.IngredientsOwners;
        List<ProcessDef.Ingredient> ingredients = process.Def.ingredients;
        string? lacking = null;
        for (int i = 0; i < owners.Count && i < ingredients.Count; i++)
        {
            ThingAndResourceOwner owner = owners[i];
            if (!owner.Require || !Carried(owner)) continue;
            ProcessDef.Ingredient ingredient = ingredients[i];
            OthersAt(machine, pawn, process, ingredient, out int coming);
            int toBring = TopUpRule.ToBring(owner.Required, InHoppers(machine, process, ingredient) + coming);
            if (!TopUpRule.Worth(toBring, leastLoad: 1, forced)) continue;
            Thing? first = Nearest(pawn, machine.Map, process, ingredient, forced);
            if (first == null)
            {
                lacking ??= (ingredient.thing?.label ?? ingredient.thingCategory?.label ?? "?");
                continue;
            }
            int load = Math.Min(toBring, pawn.carryTracker.MaxStackSpaceEver(first.def));
            if (load <= 0) continue;
            Job job = JobMaker.MakeJob(HandLoadDefOf.PhobosFactory_HandLoad, first, machine);
            job.count = load;
            List<Thing> more = MoreOfTheSame(pawn, first, process, ingredient, load - first.stackCount, forced);
            if (more.Count > 0) job.targetQueueA = more.Select(t => new LocalTargetInfo(t)).ToList();
            if (FactoryMod.Logger.DebugEnabled)
            {
                FactoryMod.Logger.Debug($"{pawn.LabelShort} brings {load} {first.def.defName} to {machine.LabelShort} ({machine.ThingID}); "
                    + $"it wants {owner.Required}, {coming} on the way, from {1 + more.Count} stacks");
            }
            return job;
        }
        if (lacking != null) JobFailReason.Is("PhobosFactory_HandLoadNoneToFetch".Translate(lacking.Named("MATERIAL")));
        return null;
    }

    /// <summary>Whether a colonist may take this stack for a machine.</summary>
    static bool MayTake(Pawn pawn, Thing thing, Process process, ProcessDef.Ingredient ingredient, bool forced) =>
        thing.Spawned && thing.def.category == ThingCategory.Item && Matches(ingredient, process, thing) && !thing.IsForbidden(pawn)
        && !thing.IsBurning() && !IsInputCell(thing.Position, thing.Map) && pawn.CanReserve(thing, 1, -1, null, forced);

    static Thing? Nearest(Pawn pawn, Map map, Process process, ProcessDef.Ingredient ingredient, bool forced)
    {
        bool Valid(Thing t) => MayTake(pawn, t, process, ingredient, forced);
        TraverseParms traverse = TraverseParms.For(pawn);
        if (ingredient.thing != null)
        {
            return GenClosest.ClosestThingReachable(pawn.Position, map, ThingRequest.ForDef(ingredient.thing), PathEndMode.ClosestTouch,
                traverse, 9999f, Valid);
        }
        var candidates = new List<Thing>();
        foreach (ThingDef def in ingredient.thingCategory!.DescendantThingDefs)
        {
            if (ingredient.disallowedThingDefs.Contains(def) || (ingredient.onlySmeltable && !def.smeltable)) continue;
            candidates.AddRange(map.listerThings.ThingsOfDef(def));
        }
        return GenClosest.ClosestThing_Global_Reachable(pawn.Position, map, candidates, PathEndMode.ClosestTouch, traverse, 9999f, Valid);
    }

    /// <summary>Further stacks of the first stack's kind near it, nearest first, until <paramref name="wanted"/> more is found.</summary>
    static List<Thing> MoreOfTheSame(Pawn pawn, Thing first, Process process, ProcessDef.Ingredient ingredient, int wanted, bool forced)
    {
        var found = new List<Thing>();
        if (wanted <= 0) return found;
        float most = GatherRadius * GatherRadius;
        IEnumerable<Thing> near = first.Map.listerThings.ThingsOfDef(first.def)
            .Where(t => t != first && (t.Position - first.Position).LengthHorizontalSquared <= most)
            .OrderBy(t => (t.Position - first.Position).LengthHorizontalSquared);
        foreach (Thing thing in near)
        {
            if (wanted <= 0) break;
            if (!MayTake(pawn, thing, process, ingredient, forced) || !pawn.CanReach(thing, PathEndMode.ClosestTouch, Danger.Deadly)) continue;
            found.Add(thing);
            wanted -= thing.stackCount;
        }
        return found;
    }

    /// <summary>
    /// The job's last step: puts what the colonist carries into the machine, no more than the bill still wants (a hopper or another
    /// colonist may have filled it meanwhile), and drops the rest beside it. Returns how much went in.
    /// </summary>
    public static int Deliver(Pawn pawn, Thing machine, int stacks)
    {
        Thing? carried = pawn.carryTracker.CarriedThing;
        if (carried == null) return 0;
        int moved = 0;
        var processor = machine.TryGetComp<CompAdvancedResourceProcessor>();
        if (processor != null && CurrentProcess(machine) is { } process && WantingOwner(process, carried))
        {
            int before = carried.stackCount;
            // Pipe System's own call for what a hopper holds: it takes what the owner wants and leaves the rest in the colonist's hands.
            CachedAdvancedProcessorsManager.GetFor(machine.Map).AddIngredient(processor, carried);
            moved = carried.Destroyed ? before : before - carried.stackCount;
        }
        if (pawn.carryTracker.CarriedThing != null) pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
        if (moved > 0 && Seen.Wants("factory.hand-load", machine))
        {
            Seen.Note("factory.hand-load", machine, moved + " " + carried.def.label + " from " + stacks + " stacks",
                values: new[] { new KeyValuePair<string, double>("count", moved), new KeyValuePair<string, double>("stacks", stacks) });
        }
        // Evidence for row 2708: a load put in while another hauler was carrying to the same machine (many hands).
        if (moved > 0 && Seen.Wants("factory.hand-load-together", machine))
        {
            int others = OthersAt(machine, pawn, null, null, out _);
            if (others > 0 && Seen.Wants("factory.hand-load-together", machine))
            {
                Seen.Note("factory.hand-load-together", machine, others + " other haulers on the way",
                    values: new[] { new KeyValuePair<string, double>("others", others) });
            }
        }
        return moved;
    }

    /// <summary>Whether the bill has an owner that still wants this thing.</summary>
    static bool WantingOwner(Process process, Thing thing)
    {
        List<ThingAndResourceOwner> owners = process.IngredientsOwners;
        List<ProcessDef.Ingredient> ingredients = process.Def.ingredients;
        for (int i = 0; i < owners.Count && i < ingredients.Count; i++)
        {
            if (owners[i].Require && Carried(owners[i]) && Matches(ingredients[i], process, thing)) return true;
        }
        return false;
    }

    /// <summary>The machine's inspect line while the switch is on: what colonists are bringing, or that its hoppers have what it needs.</summary>
    public static string InspectLine(CompHandLoad comp)
    {
        Thing machine = comp.parent;
        if (!machine.Spawned || CurrentProcess(machine) is not { } process || !process.MissingIngredients)
        {
            return "PhobosFactory_HandLoadInspect".Translate();
        }
        int haulers = 0;
        List<Pawn> pawns = machine.Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer);
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i].CurJob is { } job && job.def == HandLoadDefOf.PhobosFactory_HandLoad && job.targetB.Thing == machine) haulers++;
        }
        return haulers > 0
            ? "PhobosFactory_HandLoadInspectBringing".Translate(haulers.Named("COUNT"))
            : "PhobosFactory_HandLoadInspectWaiting".Translate();
    }
}
