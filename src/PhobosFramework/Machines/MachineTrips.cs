using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Phobos.Framework.Machines;

/// <summary>What a machine that may trip answers and is told (Framework 0.994.0): a comp beside <see cref="CompPhobosTrip"/> on the same building.</summary>
public interface ITrippable
{
    /// <summary>Whether it runs on or gives electricity now, so that a trip stops something.</summary>
    bool AtWork { get; }

    /// <summary>The building's one log.</summary>
    MachineLog<MachineLine> Log { get; }

    /// <summary>It has just tripped, or come back.</summary>
    void TripChanged(bool tripped);
}

/// <summary>
/// Machines aboard a ship tripping on a hard hit (Framework 0.994.0; docs/development/secured-aboard.md, SA11 to SA15; the owner's cards of 29 Dec 2026). A
/// running chemical works or generator hall of ours, standing on a ship's floor, stops as at a power cut on one blow of a tenth of its full hit points, or on a
/// ramming of 5 g where it stands (<see cref="MachineTripRule"/>). A burn trips nothing: a ship's machinery is built for her own thrust. A builder resets it, or it
/// comes back by itself after a day.
/// <para>What never trips (SA14): a radioisotope generator, batteries, transformers, radios, radars, a vehicle's engine, and every other mod's machine. None of
/// them is given the comp.</para>
/// <para>Cost: nothing until a blow or a jolt; then one comparison a blow, or one walk over the map's few machines a jolt. A tripped one is looked at every 250
/// ticks.</para>
/// </summary>
public static class MachineTrips
{
    /// <summary>Whether anything trips at all: the player's setting, and never with "Figures only".</summary>
    public static bool On => FrameworkMod.Settings.hitsTripMachines && !MachineFiguresOnly.On;

    /// <summary>
    /// Gives the comp to every works and generator hall of ours, at start-up before any is made, so no Def has to list it. Only with Odyssey, which has the
    /// ships.
    /// </summary>
    public static int Join()
    {
        if (!ModsConfig.OdysseyActive) return 0;
        int joined = 0;
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.GetCompProperties<CompProperties_PhobosMachine>() is not { outputWatts: > 0f } && Plants.PlantNetworks.Part?.IsWorks(def) != true) continue;
            def.comps.Add(new CompProperties { compClass = typeof(CompPhobosTrip) });
            joined++;
        }
        if (joined > 0) ShipJolts.Listen("Works and generators aboard", Jolted);
        return joined;
    }

    static void Jolted(ShipJolt jolt)
    {
        if (jolt.Cause != JoltCause.Ramming || !On) return;
        var tripped = new List<Thing>();
        foreach (CompPhobosTrip trip in MapRegistry<CompPhobosTrip>.On(jolt.Map))
        {
            double g = jolt.GAt(trip.parent.Position);
            if (!MachineTripRule.ByRamming(g) || !trip.Trip()) continue;
            if (Seen.Wants("machines.tripped", trip.parent, "ramming"))
                Seen.Note("machines.tripped", trip.parent, trip.parent.def.defName, "ramming", new[] { new KeyValuePair<string, double>("g", g) });
            if (trip.parent.Faction == Faction.OfPlayer) tripped.Add(trip.parent);
        }
        if (tripped.Count == 0) return;
        Messages.Message("PhobosFramework_MachineTrippedRamming".Translate(tripped.Select(t => t.LabelShort).ToCommaList().Named("MACHINES")),
            new LookTargets(tripped), MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>The colony's tripped machines on this map that a builder could reset.</summary>
    public static IEnumerable<Thing> ToReset(Map map)
    {
        IReadOnlyList<CompPhobosTrip> all = MapRegistry<CompPhobosTrip>.On(map);
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Tripped && all[i].parent.Faction == Faction.OfPlayer) yield return all[i].parent;
        }
    }
}

/// <summary>
/// Whether this works or generator hall has tripped, and until when (Framework 0.994.0, SA11, SA12 and SA17). Its sibling comps ask <see cref="Tripped"/> and
/// stop; this one hears the blow, keeps the lamp lit, says so in the alert and the log, and brings the machine back after a day.
/// </summary>
public sealed class CompPhobosTrip : ThingComp, ISteadyLook, IBuildingMachine
{
    /// <summary>The tick it comes back by itself, or -1 while it has not tripped.</summary>
    int until = -1;
    /// <summary>The comps beside it that stop (a works and its machine comp; a generator hall): found as the building is set down, so not saved.</summary>
    List<ITrippable> machines = new();
    /// <summary>The tick it tripped since the load, for the lamp's first flashes; only looks, so not saved.</summary>
    int flashedFrom = -99999;

    /// <summary>Whether it is off because it tripped. With the setting off nothing is.</summary>
    public bool Tripped => until >= 0 && MachineTrips.On;

    /// <summary>What the player reads of it while it is off, or null.</summary>
    public string? Line => Tripped
        ? "PhobosFramework_MachineTrippedLine".Translate(System.Math.Max(0, until - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME")).Resolve() : null;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        machines = parent.AllComps.OfType<ITrippable>().ToList();
        MapRegistry<CompPhobosTrip>.Add(parent.Map, this);
        if (until >= 0) Watch();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<CompPhobosTrip>.Remove(map, this);
        MapRegistry<ISteadyLook>.Remove(map, this);
        MapRegistry<IBuildingMachine>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    /// <summary>Looked at, and named by the alert, from its first trip on until it leaves the map: a look must not take itself off the list it is walked in.</summary>
    void Watch()
    {
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
        MapRegistry<IBuildingMachine>.Add(parent.Map, this);
    }

    public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        base.PostPostApplyDamage(dinfo, totalDamageDealt);
        if (!MachineTripRule.ByBlow(totalDamageDealt, parent.MaxHitPoints) || !MachineTrips.On || !Trip()) return;
        if (Seen.Wants("machines.tripped", parent, "blow"))
        {
            Seen.Note("machines.tripped", parent, parent.def.defName, "blow",
                new[] { new KeyValuePair<string, double>("share", totalDamageDealt / (double)parent.MaxHitPoints) });
        }
        if (parent.Faction == Faction.OfPlayer)
            Messages.Message("PhobosFramework_MachineTrippedBlow".Translate(parent.LabelShort.Named("MACHINE")), parent, MessageTypeDefOf.NegativeEvent);
    }

    bool AtWork => machines.Any(machine => machine.AtWork);

    /// <summary>Trips it, if it stands aboard a ship and is at work. Whether it did.</summary>
    public bool Trip()
    {
        if (until >= 0 || parent.Destroyed || !parent.Spawned || !AtWork || !ShipJolts.Aboard(parent.Map, parent.Position)) return false;
        TripNow();
        return true;
    }

    /// <summary>For testing too: it stops wherever it stands and whatever it does.</summary>
    internal void TripNow()
    {
        int now = Find.TickManager.TicksGame;
        until = now + (int)(MachineTripRule.OffHours * GenDate.TicksPerHour);
        flashedFrom = now;
        Watch();
        Log(MachineLine.TrippedStage);
        SoundDefOf.Power_OffSmall.PlayOneShot(new TargetInfo(parent.Position, parent.Map));
        foreach (ITrippable machine in machines) machine.TripChanged(true);
        Lamp();
    }

    /// <summary>It runs again: reset by a builder, or by itself.</summary>
    public void Back(Pawn? by)
    {
        if (until < 0) return;
        double hours = MachineTripRule.OffHours - (until - Find.TickManager.TicksGame) / (double)GenDate.TicksPerHour;
        until = -1;
        if (!parent.Spawned) return;
        Log(by != null ? MachineLine.ResetStage : MachineLine.CameBackStage);
        Effects.BuildingFx.DropLamp(parent, LampKey);
        SoundDefOf.Power_OnSmall.PlayOneShot(new TargetInfo(parent.Position, parent.Map));
        foreach (ITrippable machine in machines) machine.TripChanged(false);
        string how = by != null ? "builder" : "by itself";
        if (Seen.Wants("machines.trip-over", parent, how)) Seen.Note("machines.trip-over", parent, parent.def.defName, how, new[] { new KeyValuePair<string, double>("hours", hours) });
        if (by == null && parent.Faction == Faction.OfPlayer)
            Messages.Message("PhobosFramework_MachineTripOver".Translate(parent.LabelShort.Named("MACHINE")), parent, MessageTypeDefOf.PositiveEvent, historical: false);
    }

    public void SteadyLook()
    {
        if (until < 0) return;
        // The day is up, or the player has switched trips off since.
        if (Find.TickManager.TicksGame >= until || !MachineTrips.On)
        {
            Back(null);
            return;
        }
        Lamp();
        // Shown true in play: a look later it neither draws nor gives anything of its own.
        bool stopped = !AtWork;
        if (Find.TickManager.TicksGame - flashedFrom >= 2 * GenTicks.TickRareInterval && Seen.WantsResult("machines.trip-stops", stopped, parent))
            Seen.Result("machines.trip-stops", stopped, parent, parent.def.defName);
    }

    static readonly object LampKey = new();

    /// <summary>The amber lamp a works in trouble shows (FX2): flashing as it trips, then steady, kept lit at each look.</summary>
    void Lamp()
    {
        Effects.PhobosBuildingFxRulesDef fx = Effects.PhobosBuildingFxRulesDef.Rules;
        Effects.BuildingFx.Lamp(parent, LampKey, Effects.FxLamp.Flashing(fx.tripLamp, fx.tripSize, fx.tripPeriodTicks, fx.tripLitShare, flashedFrom + fx.tripFlashTicks));
    }

    void Log(int stage)
    {
        // They share the building's one log, so the first of them has it.
        int now = Find.TickManager.TicksGame;
        if (machines.Count > 0) machines[0].Log.Record(new MachineLine(now, "", "", stage), now);
    }

    // ---- As a building machine: the one alert, the one log ----

    public ThingWithComps Building => parent;

    public void Troubles(List<string> into)
    {
        if (Tripped) into.Add("PhobosFramework_MachineTrippedTrouble".Translate().Resolve());
    }

    public bool Says(MachineLine line, out string? words)
    {
        words = line.stage switch
        {
            MachineLine.TrippedStage => "PhobosFramework_MachineLogTripped".Translate().Resolve(),
            MachineLine.ResetStage => "PhobosFramework_MachineLogReset".Translate().Resolve(),
            MachineLine.CameBackStage => "PhobosFramework_MachineLogCameBack".Translate().Resolve(),
            _ => null,
        };
        return words != null;
    }

    /// <summary>A building on the machine model says it in its own line (<see cref="CompPhobosMachine.WaitsFor"/>); one without says it here.</summary>
    public override string CompInspectStringExtra() => parent.GetComp<CompPhobosMachine>() == null ? Line ?? "" : "";

    public override void PostExposeData()
    {
        base.PostExposeData();
        // Written only while it is tripped, so taking the mod out leaves nothing behind on the rest.
        Scribe_Values.Look(ref until, "PhobosMachine_TrippedUntil", -1);
    }
}

/// <summary>
/// Resetting a machine that a hard hit tripped (Framework 0.994.0, SA12; the owner's card sa-trip-back): a builder goes to it, looks it over and switches it on
/// again. The first job in construction, ahead of broken-down buildings.
/// <para><b>One pair of hands</b> (the many-hands rule): one switchboard, one person at it.</para>
/// <para>Cost: a walk over the map's few works and generators when construction work is looked for.</para>
/// </summary>
public class WorkGiver_PhobosResetMachine : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => pawn.Map == null || !MachineTrips.ToReset(pawn.Map).Any();

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => MachineTrips.ToReset(pawn.Map);

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
        t.TryGetComp<CompPhobosTrip>() is { Tripped: true } && t.Faction == pawn.Faction && !t.IsForbidden(pawn) && !t.IsBurning() && pawn.CanReserve(t, 1, -1, null, forced);

    public override Job JobOnThing(Pawn pawn, Thing t, bool forced = false) => JobMaker.MakeJob(MachineTripDefOf.PhobosFramework_ResetMachine, t);
}

/// <summary>At the machine (target A) for a quarter of an hour, then it runs again.</summary>
public class JobDriver_PhobosResetMachine : JobDriver
{
    CompPhobosTrip? Trip => job.targetA.Thing?.TryGetComp<CompPhobosTrip>();

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => Trip is not { Tripped: true });
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil reset = Toils_General.Wait((int)(MachineTripRule.ResetHours * GenDate.TicksPerHour), TargetIndex.A);
        reset.WithProgressBarToilDelay(TargetIndex.A);
        reset.FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
        yield return reset;
        yield return Toils_General.Do(() => Trip?.Back(pawn));
    }
}

[DefOf]
public static class MachineTripDefOf
{
    public static JobDef PhobosFramework_ResetMachine = null!;

    static MachineTripDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(MachineTripDefOf));
}

/// <summary>For testing: a trip without a hit, anywhere.</summary>
static class MachineTripDebugActions
{
    [DebugAction(DebugCategory.Name, "Machine: trip it", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void Trip()
    {
        foreach (Thing thing in Find.CurrentMap.thingGrid.ThingsListAtFast(UI.MouseCell()).ToList())
        {
            if (thing.TryGetComp<CompPhobosTrip>() is { Tripped: false } trip) trip.TripNow();
        }
    }
}
