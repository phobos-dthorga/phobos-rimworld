using System;
using System.Collections.Generic;
using Phobos.Framework.Debug;
using System.Linq;
using Phobos.Framework.Machines;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Computing;

/// <summary>
/// Machine minds fitted in computers, as the rest of the game sees them (Framework 0.656.0; docs/development/computers-kit.md, "The rogue persona core"):
/// whether a computer has one, its restraint (the reading <see cref="ComputerSystemWorker.MindRestraint"/> on the one systems model), a keeper's watch, and
/// losing the part. The kit gives a mind no unrest of its own: a mod that brings a risk with its minds says so through <see cref="Unrest"/>, and only then
/// does restraint fall and a keeper get wanted.
/// <para>Cost: nothing on a machine with no mind; a short walk of a map's machines for the keepers' work giver.</para>
/// </summary>
public static class ComputerMinds
{
    /// <summary>Whether minds grow restless at all: false in the kit alone; a mod with a rogue mind sets it from its own setting.</summary>
    public static Func<bool> Unrest = static () => false;

    /// <summary>Whether a mind part works in this machine.</summary>
    public static bool HasMind(CompPhobosMachine machine) => ComputerSystemWorker.SumsOf(machine).HasMind;

    /// <summary>The machine's restraint reading and where it is, or null for a machine without one.</summary>
    static (MachineSystemState state, int index)? Reading(CompPhobosMachine machine)
    {
        foreach (MachineSystemState state in machine.States)
        {
            if (state.Spec.Worker is not ComputerSystemWorker) continue;
            int index = state.Spec.QuantityIndex(ComputerSystemWorker.MindRestraint);
            if (index >= 0) return (state, index);
        }
        return null;
    }

    /// <summary>Its mind's restraint, from nought to whole; null with no mind working in it.</summary>
    public static double? Restraint(CompPhobosMachine machine) =>
        HasMind(machine) && Reading(machine) is var (state, index) ? state.values[index] : null;

    /// <summary>Whether its mind wants a keeper now: minds have unrest, and its restraint has fallen below <see cref="MindRule.WatchBelow"/>.</summary>
    public static bool WantsWatch(CompPhobosMachine machine) => Unrest() && Restraint(machine) is { } held && MindRule.WantsWatch(held);

    /// <summary>A keeper of this skill level sat out a watch: its restraint rises by <see cref="MindRule.Watched"/>.</summary>
    public static void Watched(CompPhobosMachine machine, int skillLevel)
    {
        if (Reading(machine) is not var (state, index)) return;
        machine.Serviced(state, index, (float)MindRule.Watched(state.values[index], skillLevel));
    }

    /// <summary>Sets its restraint outright (for dev actions and tests in play).</summary>
    public static void SetRestraint(CompPhobosMachine machine, double value)
    {
        if (Reading(machine) is var (state, index)) machine.Serviced(state, index, (float)value);
    }

    static List<ThingDef>? mindChassis;

    /// <summary>The kinds of machine whose chassis takes a mind, found once after the Defs load.</summary>
    static List<ThingDef> MindChassis => mindChassis ??= DefDatabase<ThingDef>.AllDefsListForReading
        .Where(static def => def.GetModExtension<PhobosComputerChassisExtension>() is { minds: > 0 }).ToList();

    /// <summary>The machines on a map with a mind working in them, of a faction: only the kinds whose chassis takes one are looked at.</summary>
    public static IEnumerable<CompPhobosMachine> On(Map map, Faction faction)
    {
        foreach (ThingDef def in MindChassis)
        {
            List<Thing> things = map.listerThings.ThingsOfDef(def);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i].Faction == faction && things[i].TryGetComp<CompPhobosMachine>() is { } machine && HasMind(machine)) yield return machine;
            }
        }
    }

    /// <summary>Its mind part is lost where it stands, nothing put down (a mind that left it). Whether there was one.</summary>
    public static bool LoseMind(CompPhobosMachine machine) =>
        machine.LosePart(nameof(PartRole.Mind), static item => item.GetModExtension<PhobosComputerPartExtension>() is { role: PartRole.Mind });
}

/// <summary>A researcher keeps watch on a machine mind whose restraint has fallen (Framework 0.656.0; the owner's "a colonist keeps watch", like a warden).</summary>
public class WorkGiver_PhobosWatchMind : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !ComputerMinds.Unrest() || pawn.Map == null;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        foreach (CompPhobosMachine machine in ComputerMinds.On(pawn.Map, pawn.Faction))
        {
            if (ComputerMinds.WantsWatch(machine)) yield return machine.parent;
        }
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
        t.TryGetComp<CompPhobosMachine>() is { } machine && ComputerMinds.WantsWatch(machine) && !t.IsForbidden(pawn) && !t.IsBurning()
        && pawn.CanReserve(t, 1, -1, null, forced);

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false) => JobMaker.MakeJob(ComputingDefOf.PhobosComputing_WatchMind, t);
}

/// <summary>Sits with a machine mind for <see cref="MindRule.WatchHours"/>, then raises its restraint by the keeper's Intellectual skill.</summary>
public class JobDriver_PhobosWatchMind : JobDriver
{
    /// <summary>What a keeper learns in Intellectual for each tick of a watch, as a researcher at the bench does.</summary>
    const float LearnPerTick = 0.1f;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOnBurningImmobile(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil watch = Toils_General.Wait((int)(MindRule.WatchHours * GenDate.TicksPerHour), TargetIndex.A);
        watch.WithProgressBarToilDelay(TargetIndex.A);
        watch.tickIntervalAction = delta => pawn.skills?.Learn(SkillDefOf.Intellectual, LearnPerTick * delta);
        watch.activeSkill = () => SkillDefOf.Intellectual;
        yield return watch;
        yield return Toils_General.Do(() =>
        {
            if (TargetThingA.TryGetComp<CompPhobosMachine>() is not { } machine) return;
            int level = pawn.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0;
            ComputerMinds.Watched(machine, level);
            if (Seen.Wants("computing.mind-watched", TargetThingA))
                Seen.Note("computing.mind-watched", TargetThingA, pawn.LabelShort + ", Intellectual " + level,
                    values: new[] { new KeyValuePair<string, double>("level", level) });
        });
    }
}

[DefOf]
public static class ComputingDefOf
{
    public static JobDef PhobosComputing_WatchMind = null!;

    static ComputingDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ComputingDefOf));
}
