using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>The loadout role the litter kit is fitted to: the cabin (the Cherokee's upholstery).</summary>
public static class LitterRoles
{
    public const string Cabin = "Cabin";
}

/// <summary>Gives a vehicle its litters: once the litter kit is fitted to its cabin, it carries downed people lying down, and a crew
/// member who can doctor tends them on the way. D'thorga Framework adds it in code to a vehicle whose loadout binds the <c>Cabin</c>
/// part role; it has no fields, and a modder never writes it in XML.</summary>
public sealed class CompProperties_PhobosLitter : CompProperties
{
    public CompProperties_PhobosLitter() => compClass = typeof(CompPhobosLitter);
}

/// <summary>
/// A vehicle's litters (Framework 0.101.0, batch 3's signatures; docs/development/vehicle-upgrades-round-two.md). With the litter kit fitted
/// to its cabin, the vehicle carries downed people lying on litters, held here, not in a seat: the Cherokee has no passenger seats, and a
/// seat of Vehicle Framework's would take anyone who boards. While anyone lies here the vehicle ticks them, and a crew member aboard who can
/// do doctoring tends them as a caravan's doctor would (the game's own tend, every 1,250 ticks a doctor). In flight nothing ages, as for
/// Vehicle Framework's passengers. Anything else that takes the vehicle off the map sets them down where it stood first.
/// </summary>
public sealed class CompPhobosLitter : VehicleComp, IThingHolder, IKeepsTicking
{
    /// <summary>Whether it still needs its tick (fault-read W11): someone lies on a litter.</summary>
    public bool WantsTicks => held.Count > 0;

    /// <summary>The ability the litter kit grants.</summary>
    public const string LitterAbility = "Litter";
    /// <summary>The game's own interval between one caravan doctor's tends (CaravanTendUtility.TendIntervalTicks).</summary>
    public const int TendIntervalTicks = 1250;
    const int TendCheckTicks = GenTicks.TickRareInterval;

    ThingOwner<Pawn> held;
    bool holdThroughDespawn;
    /// <summary>"Take casualties aboard" is on (Framework 0.126.0): the player's order, saved. Set only by <see cref="LitterService"/>.</summary>
    internal bool collecting;
    /// <summary>Patients brought home by a medevac (Framework 0.345.0) are set down at the first tick after it lands. Saved.</summary>
    bool setDownAtHome;

    public bool Collecting => collecting;
    /// <summary>When each doctor aboard last tended, by load ID. Not saved: at worst a doctor tends a little sooner after a load.</summary>
    readonly Dictionary<int, int> lastTend = new();

    public CompPhobosLitter() => held = new ThingOwner<Pawn>(this);

    static PhobosVehicleRulesDef Rules => PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();

    public override bool TickByRequest => true;

    CompPhobosVehicleSystems? Systems => Vehicle.GetComp<CompPhobosVehicleSystems>();

    /// <summary>
    /// Whether it has litters at all: the litter kit fitted, or an upgrade node that brings its own (Framework 0.329.0: the C-27J's stretcher
    /// fit, through <see cref="AircraftUpgradeDefOf.Phobos_Litters"/>).
    /// </summary>
    public bool KitFitted => NodeSlots > 0 || Systems?.Fittings.Grants(LitterAbility) == true;
    /// <summary>Its litters: the larger of the kit's (the rules Def's litterSlots) and a node's.</summary>
    public int Slots => Mathf.Max(NodeSlots, Systems?.Fittings.Grants(LitterAbility) == true ? Rules.litterSlots : 0);
    /// <summary>The litters an upgrade node brings (Vehicle Framework keeps the stat; 0 with none fitted).</summary>
    int NodeSlots => Mathf.RoundToInt(Vehicle.GetStatValue(AircraftUpgradeDefOf.Phobos_Litters));
    public IReadOnlyList<Pawn> Patients => held.InnerListForReading;
    public int Free => Mathf.Max(0, Slots - held.Count);

    // ---- Who may be carried aboard ----

    /// <summary>Why this person cannot be put on one of this vehicle's litters now, or null.</summary>
    public string? RefusalFor(Pawn patient)
    {
        NamedArgument vehicle = Vehicle.LabelShort.Named("VEHICLE");
        if (!KitFitted) return "PhobosLitter_NoKit".Translate(vehicle).Resolve();
        if (Free <= 0) return "PhobosLitter_Full".Translate(vehicle).Resolve();
        if (!patient.Downed) return "PhobosLitter_NotDowned".Translate(patient.LabelShort.Named("PATIENT")).Resolve();
        // Framework 0.335.0 (EM21(d)): an enemy is taken only where the game would let your people capture them, and is captured aboard.
        if (patient.HostileTo(Faction.OfPlayer) && !Capturable(patient)) return "PhobosLitter_Hostile".Translate(patient.LabelShort.Named("PATIENT")).Resolve();
        if (!Vehicle.Spawned || patient.MapHeld != Vehicle.Map) return "PhobosLitter_NotHere".Translate(vehicle).Resolve();
        if (!VehicleMotion.AtRest(Vehicle)) return "PhobosLitter_Moving".Translate(vehicle).Resolve();
        // A helicopter that flies on the map by itself (the Hind) is spawned while in the air: nobody is carried up to it.
        if (OnMapFlight.Airborne(Vehicle)) return "PhobosLitter_Airborne".Translate(vehicle).Resolve();
        return null;
    }

    /// <summary>Takes a patient from a carrier's hands onto a litter. Says what it did, or why not.</summary>
    public bool Load(Pawn carrier, Pawn patient)
    {
        if (RefusalFor(patient) is { } refusal)
        {
            Messages.Message(refusal, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        if (carrier.carryTracker.CarriedThing != patient || !carrier.carryTracker.innerContainer.TryTransferToContainer(patient, held, canMergeWithExistingStacks: false))
        {
            return false;
        }
        Vehicle.RequestTickStart(this);
        CaptureIfEnemy(patient, carrier);
        Messages.Message("PhobosLitter_Loaded".Translate(carrier.LabelShort.Named("CARRIER"), patient.LabelShort.Named("PATIENT"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            Vehicle, MessageTypeDefOf.TaskCompletion, historical: false);
        LitterService.NotifyLoaded(this);
        // Seen in play (Framework 0.295.0, row 61): a patient strapped into the litter by a carrier.
        Seen.Note("vehicles.litter-loaded", Vehicle, patient.def.defName);
        return true;
    }

    /// <summary>Whether a downed person can be laid on a litter straight from the hoist's stretcher (Framework 0.155.0): kit fitted, a litter
    /// free, not hostile. The hover and the map were the hoist's to judge.</summary>
    public bool TakesFromHoist(Pawn patient) => KitFitted && Free > 0 && patient.Downed && (!patient.HostileTo(Faction.OfPlayer) || Capturable(patient));

    /// <summary>
    /// Whether a downed enemy may be put on a litter as a prisoner (Framework 0.335.0; docs/development/vehicle-emergent-play.md, EM21(d); the
    /// owner's card of 27 Nov 2026): wherever the game itself lets a colonist capture them (<c>CanBeCaptured</c>), and downed.
    /// </summary>
    public static bool Capturable(Pawn pawn) => pawn.Downed && pawn.HostileTo(Faction.OfPlayer) && pawn.CanBeCaptured();

    /// <summary>
    /// An enemy put aboard becomes the player's prisoner then and there, as the game makes a downed enemy joining a caravan one, and as its own
    /// capture does at the bed: <c>CapturedBy</c>, with its faction's goodwill loss, the record and the tale. The litter never reaches a bed.
    /// </summary>
    static void CaptureIfEnemy(Pawn patient, Pawn? carrier)
    {
        if (!patient.HostileTo(Faction.OfPlayer) || patient.IsPrisonerOfColony || patient.guest == null) return;
        patient.guest.CapturedBy(Faction.OfPlayer, carrier);
        Seen.Note("vehicles.litter-captured", patient, patient.Faction?.Name ?? "");
    }

    /// <summary>Lays a downed person on a litter from the hoist, which holds them in <paramref name="from"/>. False when no litter takes them.</summary>
    public bool LoadFromHoist(Pawn patient, ThingOwner from)
    {
        if (!TakesFromHoist(patient) || !from.TryTransferToContainer(patient, held, canMergeWithExistingStacks: false)) return false;
        Vehicle.RequestTickStart(this);
        CaptureIfEnemy(patient, null);
        LitterService.NotifyLoaded(this);
        return true;
    }

    /// <summary>
    /// Takes a downed person from a convoy onto a litter (Framework 0.345.0, the medevac): out of the convoy, as the airdrop puts people in one.
    /// An enemy is captured aboard, as from a map. False when no litter takes them.
    /// </summary>
    public bool LoadFromCaravan(Caravan convoy, Pawn patient)
    {
        if (!KitFitted || Free <= 0 || !patient.Downed || patient.Dead) return false;
        if (patient.HostileTo(Faction.OfPlayer) && !Capturable(patient)) return false;
        if (!convoy.ContainsPawn(patient)) return false;
        convoy.RemovePawn(patient);
        if (!held.TryAdd(patient, canMergeWithExistingStacks: false))
        {
            convoy.AddPawn(patient, addCarriedPawnToWorldPawnsIfAny: true);
            return false;
        }
        CaptureIfEnemy(patient, null);
        return true;
    }

    /// <summary>The patients aboard are to be set down when the aircraft is home (Framework 0.345.0, the medevac).</summary>
    public void SetDownAtHome() => setDownAtHome = true;

    /// <summary>Sets everyone on the litters down beside the vehicle, on its map. Says so unless <paramref name="quiet"/>.</summary>
    public void UnloadAll(bool quiet = false) => SetDown(Vehicle.Map, Vehicle.Position, quiet ? null : "PhobosLitter_Unloaded");

    void SetDown(Map? map, IntVec3 near, string? messageKey)
    {
        if (held.Count == 0 || map == null) return;
        int count = 0;
        foreach (Pawn patient in held.InnerListForReading.ToList())
        {
            held.Remove(patient);
            if (!GenPlace.TryPlaceThing(patient, near, map, ThingPlaceMode.Near)) GenSpawn.Spawn(patient, near, map);
            count++;
        }
        lastTend.Clear();
        Vehicle.RequestTickStop(this);
        if (messageKey != null)
        {
            Messages.Message(messageKey.Translate(Vehicle.LabelShort.Named("VEHICLE"), count.Named("COUNT")).Resolve(), new TargetInfo(near, map),
                MessageTypeDefOf.NeutralEvent, historical: false);
        }
    }

    // ---- Care aboard ----

    public override void CompTick()
    {
        base.CompTick();
        if (held.Count == 0)
        {
            setDownAtHome = false;
            Vehicle.RequestTickStop(this);
            return;
        }
        // Framework 0.345.0: home from a medevac, the patients are laid beside the aircraft for the doctors to take to bed, and are left alone
        // by "take casualties aboard" for a while, so nobody carries them straight back.
        if (setDownAtHome && Vehicle.Spawned && !Flying)
        {
            setDownAtHome = false;
            foreach (Pawn patient in held.InnerListForReading) Medevac.BroughtHome(patient);
            int count = held.Count;
            SetDown(Vehicle.Map, Vehicle.Position, null);
            string home = "PhobosMedevac_Home".Translate(Vehicle.LabelShort.Named("VEHICLE"), count.Named("COUNT")).Resolve();
            Messages.Message(home, Vehicle, MessageTypeDefOf.PositiveEvent, historical: false);
            ConvoyRadio.Log(home);
            if (Seen.Wants("vehicles.medevac-home", Vehicle)) Seen.Note("vehicles.medevac-home", Vehicle, count + " patients");
            return;
        }
        held.DoTick();
        if (!Vehicle.IsHashIntervalTick(TendCheckTicks)) return;
        // Slice 27 of the 6 Dec 2026 round (FDP7): the cabin oxygen's masks reach the litters too, for whatever mod gives oxygen as a treatment.
        if (held.Count > 0 && Phobos.Framework.Health.CarriedCare.Any && CruiseHeight.CabinOxygen(Vehicle))
            Phobos.Framework.Health.CarriedCare.Give(Vehicle, held.InnerListForReading, Phobos.Framework.Health.CarriedCareKind.Oxygen, TendCheckTicks);
        TendAboard();
        // A doctor stays with the patients while there is care to give.
        if (Vehicle.AllPawnsAboard.Any(CanTend)) CrewOnStation.Engaged(Vehicle);
    }

    /// <summary>Each doctor aboard tends one patient a tend interval, the one in most need first, with the best medicine the cargo holds that
    /// the patient's medical care allows (TendUtility.DoTend, as the game tends caravan patients). Not while the vehicle is on the move.</summary>
    void TendAboard()
    {
        if (Vehicle.vehiclePather is { Moving: true }) return;
        int now = Find.TickManager.TicksGame;
        foreach (Pawn doctor in Vehicle.AllPawnsAboard)
        {
            if (!CanTend(doctor)) continue;
            if (lastTend.TryGetValue(doctor.thingIDNumber, out int last) && now - last < TendIntervalTicks) continue;
            Pawn? patient = held.InnerListForReading.Where(p => !p.Dead && p.health.HasHediffsNeedingTend())
                .OrderByDescending(p => p.health.hediffSet.BleedRateTotal).FirstOrDefault();
            if (patient == null) return;
            Medicine? medicine = BestMedicine(patient);
            TendUtility.DoTend(doctor, patient, medicine);
            if (medicine != null && medicine.Destroyed) Vehicle.inventory?.innerContainer.Remove(medicine);
            lastTend[doctor.thingIDNumber] = now;
        }
    }

    // Framework 0.399.0 (the owner's card of 1 Dec 2026): the core's one rule for who can doctor now, which needs working hands too.
    static bool CanTend(Pawn doctor) => Phobos.Framework.Health.Doctors.CanDoctorNow(doctor);

    Medicine? BestMedicine(Pawn patient)
    {
        Medicine? best = null;
        float potency = -1f;
        if (Vehicle.inventory?.innerContainer is not { } cargo) return null;
        foreach (Thing thing in cargo)
        {
            if (thing is not Medicine medicine) continue;
            if (patient.playerSettings != null && !patient.playerSettings.medCare.AllowsMedicine(medicine.def)) continue;
            float found = medicine.def.GetStatValueAbstract(StatDefOf.MedicalPotency);
            if (found <= potency) continue;
            potency = found;
            best = medicine;
        }
        return best;
    }

    // ---- Leaving and coming back ----

    /// <summary>The vehicle is about to leave the map on a water drop run: the patients ride along. A launch needs no call: Vehicle Framework
    /// marks the aircraft in flight before it leaves the map (CompVehicleLauncher.Launch), and its launch event fires only after.</summary>
    public void HoldThroughDespawn() => holdThroughDespawn = true;

    bool Flying => holdThroughDespawn || Vehicle.CompVehicleLauncher is { inFlight: true };

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        holdThroughDespawn = false;
        if (held.Count > 0) Vehicle.RequestTickStart(this);
        LitterService.Spawned(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        LitterService.Despawned(this);
        // A caravan, or anything but a flight, takes the vehicle off the map: the patients are set down where it stood first.
        if (!Flying) SetDown(map, Vehicle.Position, held.Count > 0 ? "PhobosLitter_SetDownLeaving" : null);
        base.PostDeSpawn(map, mode);
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        // Destroyed off the map, in flight: nobody comes back from that, and the game is told of each death.
        foreach (Pawn patient in held.InnerListForReading.ToList())
        {
            held.Remove(patient);
            if (!patient.Dead) patient.Kill(null);
        }
    }

    // ---- Holding ----

    public ThingOwner GetDirectlyHeldThings() => held;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, held);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref held, "PhobosLitter_Held", this);
        Scribe_Values.Look(ref collecting, "PhobosLitter_Collecting");
        Scribe_Values.Look(ref setDownAtHome, "PhobosLitter_SetDownAtHome");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) held ??= new ThingOwner<Pawn>(this);
    }

    // ---- What the player sees ----

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Vehicle.Faction != Faction.OfPlayer || !Vehicle.Spawned) yield break;
        if (KitFitted || collecting)
        {
            var collect = new Command_Toggle
            {
                defaultLabel = "PhobosLitter_CollectGizmo".Translate(),
                defaultDesc = "PhobosLitter_CollectGizmoDesc".Translate(),
                icon = SystemIcons.For("Phobos/VehicleSystems/Litter/Collect"),
                isActive = () => collecting,
                toggleAction = () => LitterService.SetCollecting(this, !collecting),
            };
            if (!collecting && LitterService.SwitchOnRefusal(this) is { } refusal) collect.Disable(refusal);
            yield return collect.In(BarFamilyDefOf.PhobosBar_Cargo, "litter.collect");
        }
        var unload = new Command_Action
        {
            defaultLabel = "PhobosLitter_UnloadGizmo".Translate(),
            defaultDesc = "PhobosLitter_UnloadGizmoDesc".Translate(held.Count.Named("COUNT")),
            icon = SystemIcons.For("Phobos/VehicleSystems/Litter/Unload"),
            action = () => UnloadAll(),
        };
        // Framework 0.497.2: empty, it stays, greyed out, saying so (phobos-modkit rules/designs.md, "What is possible stays in view").
        if (held.Count == 0) unload.Disable("PhobosLitter_NobodyAboard".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve());
        else if (!VehicleMotion.AtRest(Vehicle)) unload.Disable("PhobosLitter_Moving".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve());
        else if (OnMapFlight.Airborne(Vehicle)) unload.Disable("PhobosLitter_Airborne".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve());
        yield return unload.In(BarFamilyDefOf.PhobosBar_Cargo, "litter.unload");
    }

    public override string? CompInspectStringExtra()
    {
        // Guarded: the game asks for this every frame while the thing is selected (KitGuard).
        if (KitGuard.Resting(GuardKey)) return KitGuard.FallbackText;
        try
        {
            if (Slots <= 0 && held.Count == 0) return null;
            string line = "PhobosLitter_Inspect".Translate(held.Count.Named("COUNT"), Slots.Named("SLOTS")).Resolve();
            if (held.Count > 0) line += "\n" + "PhobosLitter_InspectPatients".Translate(string.Join(", ", held.InnerListForReading.Select(p => p.LabelShort)).Named("NAMES")).Resolve();
            return line;
        }
        catch (System.Exception e) { KitGuard.Report(GuardKey, e); return null; }
    }

    const string GuardKey = "A vehicle's litter line";
}

/// <summary>Carrying a downed person to a litter aboard a vehicle (Framework 0.101.0): pick them up, take them to the vehicle, strap them in.
/// Ordered from the right-click menu, or given as work while the vehicle takes casualties aboard (Framework 0.126.0, LitterService). It holds
/// the patient on the game's own layer, so it waits for anyone treating them there.</summary>
public class JobDriver_PhobosCarryToLitter : JobDriver
{
    const int StrapInTicks = 250;

    Pawn Patient => (Pawn)job.GetTarget(TargetIndex.A).Thing;
    VehiclePawn Vehicle => (VehiclePawn)job.GetTarget(TargetIndex.B).Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(Patient, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDestroyedOrNull(TargetIndex.A);
        this.FailOnDestroyedOrNull(TargetIndex.B);
        this.FailOn(() => Vehicle.GetComp<CompPhobosLitter>() is not { } litter || litter.RefusalFor(Patient) != null);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell).FailOnDespawnedNullOrForbidden(TargetIndex.A).FailOnSomeonePhysicallyInteracting(TargetIndex.A);
        yield return Toils_Haul.StartCarryThing(TargetIndex.A);
        // Framework 0.328.1: someone else may take the patient out of the carrier's arms (Search and Rescue did, for people it had
        // marked): the carry ends there, rather than walking to the vehicle with nobody to strap in.
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch).FailOn(() => pawn.carryTracker.CarriedThing != Patient);
        yield return Toils_General.Wait(StrapInTicks).FailOnCannotTouch(TargetIndex.B, PathEndMode.Touch)
            .FailOn(() => pawn.carryTracker.CarriedThing != Patient).WithProgressBarToilDelay(TargetIndex.B);
        yield return new Toil
        {
            initAction = () => Vehicle.GetComp<CompPhobosLitter>()?.Load(pawn, Patient),
            defaultCompleteMode = ToilCompleteMode.Instant,
        };
    }
}

/// <summary>
/// Right-click a downed person with a colonist selected (Framework 0.101.0): "Carry to a litter aboard..." for each of the player's vehicles
/// on the map with a litter kit, nearest first; one that cannot take them says why. Presentation only: the job loads through the litter.
/// </summary>
public class FloatMenuOptionProvider_PhobosLitter : FloatMenuOptionProvider_PhobosVehicleWork
{
    const int MostVehicles = 4;

    public override IEnumerable<FloatMenuOption> GetOptionsFor(Pawn clickedPawn, FloatMenuContext context)
    {
        if (clickedPawn is VehiclePawn || !clickedPawn.Downed || !clickedPawn.Spawned) yield break;
        bool capture = clickedPawn.HostileTo(Faction.OfPlayer);
        if (capture && !CompPhobosLitter.Capturable(clickedPawn)) yield break;
        Pawn carrier = context.FirstSelectedPawn;
        if (carrier == clickedPawn) yield break;
        Map map = clickedPawn.Map;
        var litters = MapVehicles.Players(map)
            .Select(v => v.GetComp<CompPhobosLitter>()).Where(c => c is { KitFitted: true })
            .OrderBy(c => c!.Vehicle.Position.DistanceToSquared(clickedPawn.Position)).Take(MostVehicles).ToList();
        foreach (CompPhobosLitter? litter in litters)
        {
            VehiclePawn vehicle = litter!.Vehicle;
            string label = (capture ? "PhobosLitter_CaptureTo" : "PhobosLitter_CarryTo").Translate(clickedPawn.LabelShort.Named("PATIENT"), vehicle.LabelShort.Named("VEHICLE")).Resolve();
            string? refusal = litter.RefusalFor(clickedPawn);
            if (refusal == null && !carrier.CanReserveAndReach(clickedPawn, PathEndMode.OnCell, Danger.Deadly)) refusal = "PhobosLitter_NoPath".Translate(clickedPawn.LabelShort.Named("PATIENT")).Resolve();
            if (refusal == null && !carrier.CanReach(vehicle, PathEndMode.Touch, Danger.Deadly)) refusal = "PhobosLitter_NoPath".Translate(vehicle.LabelShort.Named("PATIENT")).Resolve();
            if (refusal != null)
            {
                yield return new FloatMenuOption("PhobosLitter_CarryToCannot".Translate(label.Named("ORDER"), refusal.Named("REASON")), null);
                continue;
            }
            yield return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label, () =>
            {
                Job job = JobMaker.MakeJob(LitterJobDefOf.PhobosVehicleSystems_CarryToLitter, clickedPawn, vehicle);
                job.count = 1;
                carrier.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            }), carrier, clickedPawn);
        }
    }
}

[DefOf]
public static class LitterJobDefOf
{
    public static JobDef PhobosVehicleSystems_CarryToLitter = null!;

    static LitterJobDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(LitterJobDefOf));
}
