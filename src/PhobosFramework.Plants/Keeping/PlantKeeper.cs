using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Framework.Plants;

/// <summary>A building's part that harms whoever works at it, and says how a person stands with it: for the choice of who is kept at it.</summary>
public interface IPlantHarmsWorkers
{
    /// <summary>What it has done to them so far, in a few words, or null for nothing to see.</summary>
    string? StateOf(Pawn pawn);
    /// <summary>They are ill enough of it that others see it.</summary>
    bool ShowsOn(Pawn pawn);
}

/// <summary>
/// Who alone sees to a machine's hand work, by the player's order (Framework 0.1056.0; HM172 and HM203): a colonist, a slave or a prisoner. A colonist or a slave goes to it with their other
/// basic work, and nobody else does it. A prisoner is taken out of their cell to it while it wants doing, by <see cref="LordJob_PhobosKeptAtWork"/>, and lights its fire and brings what it
/// lacks too: a furnace kept alight through a siege.
/// <para>Cost: nothing with nobody chosen; one look every 250 ticks at one person otherwise.</para>
/// </summary>
public sealed class PlantKeeper
{
    /// <summary>The machine it belongs to; not saved, as the machine makes it again.</summary>
    readonly CompPhobosPlant comp;
    Pawn? keeper;
    /// <summary>After a walk for nothing (a wall in the way, goods gone), no other for an hour.</summary>
    [Unsaved]
    int nextTick;

    public PlantKeeper(CompPhobosPlant comp) => this.comp = comp;

    public Pawn? Keeper => keeper;

    /// <summary>Whether this person may do its hand work by themselves.</summary>
    public bool Allows(Pawn pawn) => keeper == null || keeper == pawn;

    public void Choose(Pawn? pawn)
    {
        if (keeper == pawn) return;
        if (keeper != null && LordOf(keeper) is { } lord) End(lord);
        keeper = pawn;
        nextTick = 0;
    }

    // ---- Who may be chosen ----

    /// <summary>Whether somebody can be kept at a machine at all: the colony's own, a slave or a prisoner, with hands, and not one who will do no such work.</summary>
    public static bool Fit(Pawn pawn) => pawn is { Spawned: true, Dead: false } && pawn.RaceProps.Humanlike && !pawn.DevelopmentalStage.Juvenile()
        && (pawn.IsPrisonerOfColony || pawn.IsSlaveOfColony || pawn.IsColonist) && !pawn.WorkTagIsDisabled(WorkTags.ManualDumb) && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);

    List<FloatMenuOption> Options()
    {
        var options = new List<FloatMenuOption> { new("PhobosKept_Anybody".Translate(), () => Choose(null)) };
        IPlantHarmsWorkers? harms = comp.parent.AllComps.OfType<IPlantHarmsWorkers>().FirstOrDefault();
        foreach (Pawn pawn in comp.parent.Map.mapPawns.AllPawnsSpawned.Where(Fit).OrderBy(static each => each.IsPrisonerOfColony ? 0 : each.IsSlaveOfColony ? 1 : 2).ThenBy(static each => each.LabelShort))
        {
            string kind = (pawn.IsPrisonerOfColony ? "PhobosKept_Prisoner" : pawn.IsSlaveOfColony ? "PhobosKept_Slave" : "PhobosKept_Colonist").Translate().Resolve();
            if (harms?.StateOf(pawn) is { } state) kind += ", " + state;
            options.Add(new FloatMenuOption("PhobosKept_Option".Translate(pawn.LabelShortCap.Named("NAME"), kind.Named("KIND")).Resolve(), () => Choose(pawn)));
        }
        return options;
    }

    /// <summary>Its row in the machine's window: who is kept at it, and the choice of another.</summary>
    public void Draw(Rect row)
    {
        string words = keeper == null ? "PhobosKept_RowAnybody".Translate().Resolve() : "PhobosKept_Row".Translate(keeper.LabelShortCap.Named("NAME")).Resolve();
        TooltipHandler.TipRegion(row, "PhobosKept_Tip".Translate());
        if (Widgets.ButtonText(row, words.Truncate(row.width - 12f))) Find.WindowStack.Add(new FloatMenu(Options()));
    }

    public string? InspectLine() => keeper == null ? null : "PhobosKept_Inspect".Translate(keeper.LabelShortCap.Named("NAME")).Resolve();

    // ---- A prisoner's errand ----

    static Lord? LordOf(Pawn pawn) => pawn.GetLord() is { LordJob: LordJob_PhobosKeptAtWork } lord ? lord : null;

    internal static bool InCell(Pawn pawn) => pawn.GetRoom() is { IsPrisonCell: true };

    /// <summary>Whether they are fit to be out at work now.</summary>
    internal static bool CanStand(Pawn pawn) => !pawn.Downed && !pawn.InMentalState && !HealthAIUtility.ShouldSeekMedicalRest(pawn)
        && KeptAtWorkRule.MayWork(GenLocalDate.HourOfDay(pawn), pawn.needs?.food?.CurLevelPercentage ?? 1f, pawn.needs?.rest?.CurLevelPercentage ?? 1f);

    /// <summary>
    /// What a prisoner kept at it does there now, or null. What it has made is left for the colony's haulers: a prisoner has no stockpile to carry it to.
    /// </summary>
    internal static Job? WorkFor(Pawn pawn, CompPhobosPlant plant)
    {
        if (plant.Run is not { } run || plant.parent.IsForbidden(Faction.OfPlayer) || plant.parent.IsBurning() || !pawn.CanReach(plant.parent, PathEndMode.Touch, Danger.Some)) return null;
        if (run.WantsLighting() && pawn.CanReserve(plant.parent)) return JobMaker.MakeJob(PlantJobDefOf.PhobosFramework_LightPlant, plant.parent);
        return plant.Tending.JobFor(pawn, forced: false) ?? PlantHands.BringJob(pawn, plant, forced: false);
    }

    /// <summary>A place in their own cell, or in any cell with a bed for them.</summary>
    internal static IntVec3? CellFor(Pawn pawn)
    {
        Building_Bed? bed = pawn.ownership?.OwnedBed ?? RestUtility.FindBedFor(pawn, pawn, checkSocialProperness: false, ignoreOtherReservations: false, GuestStatus.Prisoner);
        if (bed?.GetRoom() is not { IsPrisonCell: true } cell) return null;
        return cell.Cells.InRandomOrder().Where(at => at.Standable(pawn.Map) && pawn.CanReach(at, PathEndMode.OnCell, Danger.Some)).Select(static at => (IntVec3?)at).FirstOrDefault();
    }

    /// <summary>Whether the machine has anything for hands to do now.</summary>
    bool Due(PlantRun run) => run.WantsLighting() || comp.Tending.Due(run) || PlantHands.AnyToBring(comp);

    /// <summary>Every 250 ticks.</summary>
    public void Look(int ticks)
    {
        if (keeper == null) return;
        if (keeper.Dead || keeper.Destroyed || !keeper.IsPrisonerOfColony && !keeper.IsSlaveOfColony && !keeper.IsColonist)
        {
            Choose(null);
            return;
        }
        if (!keeper.Spawned || keeper.Map != comp.parent.Map || comp.Run is not { } run) return;
        if (!keeper.IsPrisonerOfColony)
        {
            Show(keeper);
            return;
        }
        if (LordOf(keeper) is { LordJob: LordJob_PhobosKeptAtWork kept } lord)
        {
            Follow(lord, kept, ticks);
            return;
        }
        int now = Find.TickManager.TicksGame;
        if (now < nextTick || keeper.GetLord() != null || !keeper.guest.PrisonerIsSecure || !InCell(keeper) || !keeper.Awake() || !CanStand(keeper) || !Due(run)) return;
        nextTick = now + GenDate.TicksPerHour;
        if (!comp.parent.Map.reachability.CanReach(keeper.Position, comp.parent, PathEndMode.Touch, TraverseParms.For(TraverseMode.PassDoors, Danger.Some))) return;
        LordMaker.MakeNewLord(Faction.OfPlayer, new LordJob_PhobosKeptAtWork(comp.parent), comp.parent.Map, new[] { keeper });
        ReachabilityUtility.ClearCacheFor(keeper);
        keeper.jobs.EndCurrentJob(JobCondition.InterruptForced);
    }

    void Follow(Lord lord, LordJob_PhobosKeptAtWork kept, int ticks)
    {
        Pawn pawn = keeper!;
        if (InCell(pawn))
        {
            kept.unwatched = 0;
            // On the way out they are in the cell too: only one who has nothing more to do there is back.
            if (kept.Plant is { } plant && CanStand(pawn) && (pawn.CurJob?.lord == lord || Due(plant.Run!) && !kept.worked)) return;
            if (kept.worked)
            {
                nextTick = 0;
                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(KeptDefOf.PhobosFramework_MadeToWork);
                if (Seen.Wants("chemistry.kept-at-work", comp.parent, "back")) Seen.Note("chemistry.kept-at-work", comp.parent, pawn.LabelShort, "back");
            }
            End(lord);
            return;
        }
        Show(pawn);
        int before = kept.unwatched;
        kept.unwatched = KeptAtWorkRule.Unwatched(before, Watched(pawn), ticks);
        if (KeptAtWorkRule.Warns(before, kept.unwatched))
            Messages.Message("PhobosKept_Unwatched".Translate(pawn.LabelShortCap.Named("NAME"), comp.parent.LabelShort.Named("MACHINE")), pawn, MessageTypeDefOf.CautionInput, historical: false);
        if (!KeptAtWorkRule.Runs(kept.unwatched)) return;
        // From here the game's own prisoner does what the game's own prisoners do.
        nextTick = Find.TickManager.TicksGame + GenDate.TicksPerDay;
        if (Seen.Wants("chemistry.kept-at-work", comp.parent, "ran")) Seen.Note("chemistry.kept-at-work", comp.parent, pawn.LabelShort, "ran");
        End(lord);
    }

    /// <summary>Somebody of the colony who could stop them is near.</summary>
    static bool Watched(Pawn pawn)
    {
        List<Pawn> people = pawn.Map.mapPawns.FreeColonistsSpawned;
        for (int i = 0; i < people.Count; i++)
        {
            if (!people[i].IsSlave && !people[i].Downed && people[i].Awake() && people[i].Position.InHorDistOf(pawn.Position, KeptAtWorkRule.WatchCells)) return true;
        }
        return false;
    }

    /// <summary>One made ill by the machine and kept at it all the same is seen by whoever is near, and remembers it.</summary>
    void Show(Pawn pawn)
    {
        if (pawn.IsFreeNonSlaveColonist || !pawn.Position.InHorDistOf(comp.parent.OccupiedRect().ClosestCellTo(pawn.Position), 3f)
            || !comp.parent.AllComps.OfType<IPlantHarmsWorkers>().Any(harm => harm.ShowsOn(pawn))) return;
        if (pawn.IsPrisonerOfColony) GameComponent_PhobosKeptAtWork.Harmed(pawn);
        foreach (Pawn other in pawn.Map.mapPawns.FreeColonistsSpawned)
        {
            if (other == pawn || other.IsSlave || !other.Awake() || !other.Position.InHorDistOf(pawn.Position, 12f) || !GenSight.LineOfSight(other.Position, pawn.Position, pawn.Map, true)) continue;
            other.needs?.mood?.thoughts?.memories?.TryGainMemory(KeptDefOf.PhobosFramework_SawPoisonedPrisoner);
            if (Seen.Wants("chemistry.kept-at-work", comp.parent, "seen ill")) Seen.Note("chemistry.kept-at-work", comp.parent, other.LabelShort, "seen ill");
        }
    }

    static void End(Lord lord)
    {
        List<Pawn> people = lord.ownedPawns.ToList();
        lord.lordManager.RemoveLord(lord);
        foreach (Pawn pawn in people)
        {
            ReachabilityUtility.ClearCacheFor(pawn);
            if (pawn is { Spawned: true, Dead: false, Downed: false }) pawn.jobs?.EndCurrentJob(JobCondition.InterruptForced);
        }
    }

    /// <summary>The machine is gone from the map: nobody is kept at it now.</summary>
    public void Gone()
    {
        if (keeper is { Spawned: true } && LordOf(keeper) is { } lord) End(lord);
    }

    public void ExposeData() => Scribe_References.Look(ref keeper, "PhobosPlant_keeper");
}
