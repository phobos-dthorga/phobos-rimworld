using Phobos.Framework.Kit;
using Phobos.Framework.Persistence;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>Gives a land vehicle its hitch, so a colonist can couple a trailer behind it (and its recovery winch, once fitted). D'thorga
/// Framework adds it in code to every land vehicle with a loadout, except a trailer and a loadout with <c>noHitch</c>; write it
/// yourself only on a trailer that should tow in turn (D'thorga Farming's implements do). It has no fields; towing needs the vehicle
/// to have our drivetrain, unless the player allows towing without it.</summary>
public sealed class CompProperties_PhobosHitch : CompProperties
{
    public CompProperties_PhobosHitch() => compClass = typeof(CompPhobosHitch);
}

/// <summary>Where a vehicle's hitch sits, for a vehicle whose picture needs it somewhere other than just behind its rear edge.</summary>
public sealed class PhobosHitchPointExtension : DefModExtension
{
    /// <summary>From the middle of the vehicle's footprint back to the hitch, in cells.</summary>
    public float behindCentre = -1f;
}

/// <summary>
/// A vehicle's hitch (Framework 0.101.0, slice 2 of docs/development/vehicle-hitch-design.md). The trailer stays a vehicle on the map, so it
/// blocks and is blocked and can be shot (owner, 11 Nov 2026). While the vehicle towing it moves, the trailer's axle is dragged after the
/// hitch by the game-free <see cref="HitchRule"/>; when the axle's pose puts the trailer's footprint on new cells, the trailer is moved there
/// as Vehicle Framework moves a vehicle (its Position and Rotation, which Vehicle Framework's own patches follow with its regions), and the
/// part of a turn the four facings cannot show is drawn through its public Transform; the part of its place under a cell is added to Vehicle
/// Framework's glide by one postfix (<see cref="TowedDrawnInPlace"/>, Framework 0.265.1). Added at start-up to land vehicles with a
/// loadout. Ticks only while hitched (Vehicle Framework's tick on request), and works only while the vehicle moves or the trailer settles.
/// </summary>
public sealed partial class CompPhobosHitch : VehicleComp
{
    /// <summary>Ticks the trailer keeps following after the vehicle stops, while the picture of the vehicle settles in its cell.</summary>
    const int SettleTicks = 90;
    /// <summary>How often the towed weight is counted again while hitched (cargo and fuel change slowly).</summary>
    const int WeightTicks = 250;
    /// <summary>The least time between two "cannot follow" messages.</summary>
    const int BlockedMessageTicks = 600;

    VehiclePawn? trailer;
    VehiclePawn? pending;
    float axleX, axleZ, heading;
    int settle;
    int weightTick = -1;
    double towedKg;
    float plainCap = 1f;
    int lastBlockedMessage = -BlockedMessageTicks;
    bool needsLook;
    /// <summary>Why the vehicle it tows may not move, set up for work (an older save could hold one); read with the weight. Derived, never saved.</summary>
    string? heldBySetUp;
    /// <summary>From the middle of the trailer's cells to where its tow puts it, in map units (Framework 0.265.1): added to Vehicle Framework's
    /// glide by <see cref="TowedDrawnInPlace"/>. Derived, never saved: set again at the first look after a load.</summary>
    Vector3 towedDrawOffset;

    /// <summary>Where the trailer's picture stands off the middle of its cells while hitched.</summary>
    internal Vector3 TowedDrawOffset => towedDrawOffset;

    static PhobosVehicleRulesDef Rules => PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();

    public override bool TickByRequest => true;

    /// <summary>The trailer this vehicle tows, or null.</summary>
    public VehiclePawn? Trailer => trailer;

    /// <summary>A vehicle anywhere behind this one on wrecked running gear, as the last rare look found it (Framework 0.322.0, EM42;
    /// <see cref="TrailerFaults.Look"/>). Derived, never saved.</summary>
    public VehiclePawn? DraggingWreck { get; set; }

    /// <summary>Whether a rare look has run since the load, so a wreck already behind is not announced again after loading.</summary>
    public bool LookedForWreck { get; set; }

    /// <summary>The share of its speed the vehicle keeps while it drags a wreck, with the setting on; 1 otherwise.</summary>
    public float CrawlCap => trailer != null && DraggingWreck != null && VehicleSystemsMod.Settings.trailerFaults ? Phobos.Framework.Rules.TrailerFaultRule.CrawlShare : 1f;
    /// <summary>The trailer chosen for hitching, waiting for a colonist.</summary>
    public VehiclePawn? Pending => pending;

    CompPhobosVehicleSystems? Systems => Vehicle.GetComp<CompPhobosVehicleSystems>();

    static CompProperties_PhobosTrailer? TrailerProps(VehiclePawn vehicle) => vehicle.GetComp<CompPhobosTrailer>()?.Props;

    /// <summary>How a towed vehicle follows: a trailer by its own Def's lengths, any other vehicle (the recovery tow, Framework 0.103.0) by its
    /// length behind the tow bar; null for neither.</summary>
    static TowGeometry? Geometry(VehiclePawn towed)
    {
        if (TrailerProps(towed) is { } props) return new TowGeometry(props.hitchToAxle, props.axleToCentre, props.jackKnifeDegrees);
        if (!IsRecoveryCandidate(towed)) return null;
        return RecoveryGeometry(towed);
    }

    // ---- Who can tow, and what ----

    /// <summary>Whether this vehicle's drivetrain model works out the tow (a ground drivetrain of ours, on the full model).</summary>
    public bool FullModel => Systems?.Powertrain is { IsAircraft: false, Ground: true, Full: true };

    bool HasDrivetrain => Systems?.Powertrain is { IsAircraft: false, Ground: true };

    /// <summary>Why this vehicle cannot hitch anything now, or null.</summary>
    public string? Refusal()
    {
        // Framework 0.193.0: a vehicle in a chain needs no drivetrain of its own; the one in front drives.
        CompPhobosHitch? by = Tower;
        if (by == null && !HasDrivetrain && !VehicleSystemsMod.Settings.hitchOthersPlainRule) return "PhobosHitch_NotFitted".Translate(Vehicle.LabelShort.Named("TRACTOR")).Resolve();
        if (trailer != null) return "PhobosHitch_AlreadyTowing".Translate(Vehicle.LabelShort.Named("TRACTOR"), trailer.LabelShort.Named("TRAILER")).Resolve();
        if (winchTarget != null) return "PhobosRecovery_WinchBusy".Translate(Vehicle.LabelShort.Named("TRACTOR"), winchTarget.LabelShort.Named("TOWED")).Resolve();
        // A trailer on a hitch may tow in turn (chains of tows); a vehicle on the recovery tow may not.
        if (by != null && TrailerProps(Vehicle) == null) return "PhobosRecovery_BeingTowed".Translate(Vehicle.LabelShort.Named("TRACTOR"), by.Vehicle.LabelShort.Named("TOW")).Resolve();
        return null;
    }

    /// <summary>Why this trailer cannot be hitched to this vehicle now, or null.</summary>
    public string? RefusalFor(VehiclePawn candidate) => RefusalFor(candidate, checkReach: true);

    /// <summary>
    /// As <see cref="RefusalFor(VehiclePawn)"/>; with <paramref name="checkReach"/> false, everything but how far apart they stand and
    /// whether this vehicle is moving: whether it could tow the candidate once it has driven up to it (Framework 0.201.0, bay trips).
    /// </summary>
    public string? RefusalFor(VehiclePawn candidate, bool checkReach)
    {
        if (candidate == Vehicle) return "PhobosHitch_NotItself".Translate().Resolve();
        if (ChainRefusal(candidate) is { } chain) return chain;
        if (TrailerProps(candidate) == null && RecoveryTowRefusal(candidate) is { } notATrailer) return notATrailer;
        if (candidate.Faction != Faction.OfPlayer) return "PhobosHitch_NotOurs".Translate(candidate.LabelShort.Named("TRAILER")).Resolve();
        if (Hitches.Towing(candidate) is { } other && other != this)
        {
            return "PhobosHitch_TowedByOther".Translate(candidate.LabelShort.Named("TRAILER"), other.Vehicle.LabelShort.Named("TRACTOR")).Resolve();
        }
        if (!candidate.Spawned || candidate.Map != Vehicle.Map) return "PhobosHitch_NotHere".Translate(candidate.LabelShort.Named("TRAILER")).Resolve();
        if (candidate.GetComp<CompPhobosTrailer>()?.DrawbarBroken == true) return "PhobosHitch_DrawbarBroken".Translate(candidate.LabelShort.Named("TRAILER")).Resolve();
        // Framework 0.182.0 (owner, 20 Nov 2026): couplings are enforced, an adapter fixes a mismatch, and what names none joins anything.
        if (Couplings.Refusal(Vehicle, candidate) is { } coupling) return coupling;
        if (SetUpRefusal(candidate) is { } setUp) return setUp;
        if (!checkReach) return null;
        if (ReachTo(candidate) > Rules.hitchReachCells)
        {
            return "PhobosHitch_TooFar".Translate(candidate.LabelShort.Named("TRAILER"), Rules.hitchReachCells.Named("CELLS")).Resolve();
        }
        // The vehicle that drives the line, not this one: towed, its own wheels never "move" (the fault-read of 21 Nov 2026, H15: a cart
        // could be coupled behind a plough while the tractor drove).
        VehiclePawn head = HeadOf(Vehicle);
        if (!VehicleMotion.AtRest(head)) return "PhobosHitch_Moving".Translate(head.LabelShort.Named("TRACTOR")).Resolve();
        return null;
    }

    /// <summary>How far a candidate stands from being coupled, in cells: from the hitch to its drawbar's eye, or from middle to middle where
    /// that is nearer (Framework 0.904.0, LL22: two long vehicles in line stand 8 cells apart, middle to middle, with the drawbar beside the
    /// hitch).</summary>
    double ReachTo(VehiclePawn candidate)
    {
        double middles = candidate.Position.DistanceTo(Vehicle.Position);
        if (Geometry(candidate) is not { } props) return middles;
        (double hx, double hz) = HitchPoint();
        Vector3 centre = ((Thing)candidate).DrawPos;
        return HitchRule.CouplingReach(hx, hz, centre.x, centre.z, VehicleHeading(candidate), props.HitchToAxle - props.AxleToCentre, middles);
    }

    /// <summary>
    /// Why a vehicle cannot be taken on the hitch while it is set up for work, or while a colonist is on the way to set it up, or null (Framework 0.111.0;
    /// docs/development/vehicle-trailers.md, B0.2). Before this the hitch never asked, and could drag a set-up vehicle away, hoses out.
    /// </summary>
    public static string? SetUpRefusal(VehiclePawn candidate)
    {
        foreach (CompPhobosSetUp setUp in candidate.GetComps<CompPhobosSetUp>())
        {
            // Seen in play (Framework 0.293.0, row 107): hitching refused, by why.
            if (setUp.HandOrder == HandSetUpOrder.SetUp)
            {
                Seen.Note("vehicles.hitch.refused-set-up", candidate, "being set up", "on-the-way");
                return "PhobosHitch_SetUpOnTheWay".Translate(candidate.LabelShort.Named("TRAILER")).Resolve();
            }
            if (setUp.HoldRefusal != null || setUp.Deployed)
            {
                Seen.Note("vehicles.hitch.refused-set-up", candidate, "set up", "pack-up-first");
                return "PhobosHitch_PackUpFirst".Translate(candidate.LabelShort.Named("TRAILER")).Resolve();
            }
        }
        // A vehicle with its camp out (Framework 0.212.0) is not towed away from it.
        if (candidate.GetComp<CompPhobosCamp>() is { HoldRefusal: { } camp }) return camp;
        // Chained to a ship's deck, or about to be (Framework 0.993.0; secured-aboard.md, SA5): neither towed nor winched from it.
        if (candidate.GetComp<CompPhobosDeckChains>() is { Order: DeckChainOrder.Chain }) return "PhobosDeckChains_OnTheWay".Translate(candidate.LabelShort.Named("VEHICLE")).Resolve();
        return CompPhobosDeckChains.RefusalOn(candidate);
    }

    // ---- What the player orders ----

    public void Choose(VehiclePawn candidate)
    {
        if ((Refusal() ?? RefusalFor(candidate)) is { } refusal)
        {
            Say(refusal, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        // Framework 0.185.0 (EM29): an over-heavy tow is allowed, and said plainly first.
        if (RecoveryTowWarning(candidate) is { } warning) Say(warning, new LookTargets(Vehicle, candidate), MessageTypeDefOf.CautionInput, historical: false);
        // Framework 0.322.0 (EM42, the owner's "warn, then allow"): a trailer on wrecked running gear is towed, said plainly first.
        if (TrailerFaults.CouplingWarning(candidate) is { } wrecked) Say(wrecked, new LookTargets(Vehicle, candidate), MessageTypeDefOf.CautionInput, historical: false);
        pending = candidate;
        Hitches.NoteWaiting(this, true);
        Say("PhobosHitch_Chosen".Translate(Vehicle.LabelShort.Named("TRACTOR"), candidate.LabelShort.Named("TRAILER")).Resolve()
            + " " + TowText.Verdict(Outlook(candidate), HeadOf(Vehicle), candidate, VehicleSystemsMod.Settings.displayMode),
            new LookTargets(Vehicle, candidate), MessageTypeDefOf.TaskCompletion, historical: false);
    }

    public void CancelPending()
    {
        if (pending == null) return;
        Say("PhobosHitch_Cancelled".Translate(pending.LabelShort.Named("TRAILER")).Resolve(), Vehicle, MessageTypeDefOf.SilentInput, historical: false);
        PhobosResumableVehicleWork.ForgetOrder(pending, VehicleSystemsJobDefOf.PhobosVehicleSystems_HitchUp);
        pending = null;
        Hitches.NoteWaiting(this, false);
    }

    /// <summary>A colonist has coupled the chosen trailer (the hitch-up job): it is put behind the vehicle, if there is room.</summary>
    public void CoupledBy(Pawn crew)
    {
        VehiclePawn? candidate = pending;
        pending = null;
        Hitches.NoteWaiting(this, false);
        if (candidate == null) return;
        if ((Refusal() ?? RefusalFor(candidate)) is { } refusal)
        {
            VehicleSystemsMod.HitchLog.Debug(Vehicle.LabelShort + " (" + Vehicle.ThingID + ") could not hitch " + candidate.LabelShort + " (" + candidate.ThingID + "): " + refusal);
            Say(refusal, candidate, MessageTypeDefOf.RejectInput);
            return;
        }
        double middles = candidate.Position.DistanceTo(Vehicle.Position), reach = ReachTo(candidate);
        if (!Couple(candidate))
        {
            VehicleSystemsMod.HitchLog.Debug(Vehicle.LabelShort + " (" + Vehicle.ThingID + ") could not hitch " + candidate.LabelShort + " (" + candidate.ThingID + "): no room behind it");
            Say("PhobosHitch_NoRoom".Translate(Vehicle.LabelShort.Named("TRACTOR"), candidate.LabelShort.Named("TRAILER")).Resolve(), candidate, MessageTypeDefOf.RejectInput);
            return;
        }
        Say("PhobosHitch_Hitched".Translate(crew.LabelShort.Named("CREW"), candidate.LabelShort.Named("TRAILER"), Vehicle.LabelShort.Named("TRACTOR")).Resolve(),
            new LookTargets(Vehicle, candidate), MessageTypeDefOf.TaskCompletion);
        VehicleStory.Hitched(Vehicle, candidate);
        // Seen in play (Framework 0.904.0): coupled from further than the old reach, middle to middle.
        if (middles > Rules.hitchReachCells && Seen.Wants("vehicles.hitch.long-reach", candidate))
        {
            Seen.Note("vehicles.hitch.long-reach", candidate, Vehicle.LabelShort, values: new List<KeyValuePair<string, double>> { new("middles", middles), new("reach", reach) });
        }
        if (RecoveryTowWarning(candidate) != null) Seen.Note("vehicles.tow-over-ratio", Vehicle, candidate.LabelShort);
        if (Seen.Wants("vehicles.trailer-fault", candidate, "coupled") && TrailerFaults.Wrecked(candidate) != null) Seen.Note("vehicles.trailer-fault", candidate, Vehicle.LabelShort, "coupled");
        // Seen in play (Framework 0.298.0, row 68): a vehicle that is no trailer, hitched and towed like one.
        if (candidate.GetComp<CompPhobosVehicleSystems>() is not { IsTrailer: true }) Seen.Note("vehicles.hitch.vehicle-tow", Vehicle, candidate.LabelShort);
        if (Tower != null && Seen.Wants("vehicles.hitch.chain", Vehicle))
        {
            Seen.Note("vehicles.hitch.chain", Vehicle, candidate.LabelShort, values: new List<KeyValuePair<string, double>> { new("behind", CountBehind(HeadOf(Vehicle))) });
        }
    }

    /// <summary>Puts the trailer straight behind the vehicle and holds it there. False, with nothing changed, when its place is blocked.
    /// Also the self-test's way in.</summary>
    public bool Couple(VehiclePawn candidate)
    {
        if (Geometry(candidate) is not { } props || !Vehicle.Spawned) return false;
        (double hx, double hz) = HitchPoint();
        TrailerPose pose = HitchRule.AxleFor(hx, hz, Heading(), props.HitchToAxle);
        trailer = candidate;
        if (!TryPlace(pose, props))
        {
            trailer = null;
            return false;
        }
        Remember(pose);
        Hitches.Note(this, candidate);
        // Hitched, a trailer takes up the pipes it laid while it stood (Framework 0.111.0); a vehicle on the recovery tow too (0.120.5, H5).
        Hitches.LookAtPipes(candidate);
        weightTick = -1;
        RefreshWeight();
        Systems?.Powertrain?.MarkMassDirty();
        ChainChanged();
        // What the candidate tows comes into line behind it at once (a chain coupled as a whole).
        candidate.GetComp<CompPhobosHitch>()?.FollowTower(false);
        Vehicle.RequestTickStart(this);
        if (VehicleSystemsMod.HitchLog.DebugEnabled)
        {
            VehicleSystemsMod.HitchLog.Debug(Vehicle.LabelShort + " (" + Vehicle.ThingID + ") hitched " + candidate.LabelShort + " (" + candidate.ThingID + "), towing "
                + towedKg.ToString("0") + " kg, hitch to axle " + props.HitchToAxle.ToString("0.##") + " cells");
        }
        return true;
    }

    /// <summary>Lets the trailer go where it stands. Says so unless <paramref name="quiet"/>.</summary>
    public void Unhitch(bool quiet = false)
    {
        VehiclePawn? was = trailer;
        if (was == null || HoldsTowed) return;
        VehicleSystemsMod.HitchLog.Debug(Vehicle.LabelShort + " (" + Vehicle.ThingID + ") let go of " + was.LabelShort + " (" + was.ThingID + ")" + (quiet ? ", quietly" : ""));
        trailer = null;
        towedKg = 0;
        plainCap = 1f;
        towedDrawOffset = Vector3.zero;
        Hitches.Forget(was);
        // Let go, a trailer is parked: it lays its pipes where it stands (Framework 0.111.0); a recovered vehicle too (0.120.5, H5).
        if (was.Spawned) Hitches.LookAtPipes(was);
        // An implement let go is lifted: one unhitched while lowered by hand was lowered still when next hitched (the fault-read, H4).
        Implements.Lift(was);
        // The facings show it square again: the extra turn is a picture of the tow only, and is not saved by Vehicle Framework.
        was.Transform.rotation = 0f;
        Systems?.Powertrain?.MarkMassDirty();
        ChainChanged();
        Vehicle.RequestTickStop(this);
        if (!quiet) Say("PhobosHitch_Unhitched".Translate(was.LabelShort.Named("TRAILER"), Vehicle.LabelShort.Named("TRACTOR")).Resolve(), was, MessageTypeDefOf.SilentInput, historical: false);
    }

    // ---- The tow ----

    /// <summary>The weight behind the hitch, in kilograms, for the drivetrain model: the trailer empty and all it carries.</summary>
    public double TowedKilograms => trailer == null ? 0 : towedKg;

    /// <summary>The weight of the vehicle on this hitch when it is an articulated vehicle's driven rear half, which counts as grip (Framework
    /// 0.194.0); nought otherwise. Its own weight only: what it tows is still towed.</summary>
    public double DrivenKilograms => trailer?.GetComp<CompPhobosTrailer>()?.Props.drivenAxle == true ? CompPhobosSling.LoadKilograms(trailer) : 0;

    /// <summary>The share of its speed a vehicle keeps on the plain rule (no drivetrain model working out the tow); 1 otherwise.</summary>
    public float PlainSpeedCap => trailer == null || FullModel ? 1f : plainCap;

    void RefreshWeight()
    {
        if (trailer == null) return;
        int now = Find.TickManager.TicksGame;
        if (weightTick >= 0 && now - weightTick < WeightTicks) return;
        weightTick = now;
        // Framework 0.193.0: the whole chain behind, not only the vehicle on this hitch.
        towedKg = ChainKilograms(trailer);
        heldBySetUp = SetUpRefusal(trailer);
        plainCap = (float)HitchRule.PlainCap(CompPhobosSling.LoadKilograms(Vehicle), towedKg, DrivetrainModel.CrawlFloor);
    }

    public override void CompTick()
    {
        base.CompTick();
        if (HoldsTowed)
        {
            // Back on a map after a journey (slice 3): set it down behind. Off the map nothing needs doing.
            if (!Vehicle.Spawned)
            {
                Vehicle.RequestTickStop(this);
                return;
            }
            SetDownHeld();
            // Framework 0.898.1 (LL18): no room for it yet, and somebody may be sitting in it.
            if (HoldsTowed) riders.Tick(Vehicle);
            else riders.Rest();
            return;
        }
        if (winchTarget != null) WinchTick();
        if (trailer == null) return;
        if (!trailer.Spawned || !Vehicle.Spawned || trailer.Map != Vehicle.Map)
        {
            Unhitch(quiet: !trailer.Spawned && trailer.Destroyed);
            return;
        }
        // A towed vehicle of its own (the recovery tow) stays on the tow bar: anyone aboard who sets off is stopped.
        if (trailer.vehiclePather is { Moving: true } own) own.StopDead();
        // In a chain, the hitch in front moves this one and has it follow (FollowTower); its weight is still kept fresh here.
        if (Tower != null)
        {
            RefreshWeight();
            return;
        }
        bool moving = Vehicle.vehiclePather is { Moving: true };
        // Framework 0.277.0: the wider way round checks each new path for the line behind (TowRoute.cs).
        if (moving) LookAtRoute();
        else if (routeFor.IsValid) ForgetRoute();
        if (moving) settle = SettleTicks;
        else if (settle > 0) settle--;
        else if (!needsLook) return;
        needsLook = false;
        RefreshWeight();
        Follow(moving);
    }

    /// <summary>One step of the tow: the axle dragged after the hitch, held within the jack-knife angle, the trailer moved if its cells change.</summary>
    void Follow(bool moving)
    {
        if (Geometry(trailer!) is not { } props) return;
        if (moving && heldBySetUp != null)
        {
            // It is set up where it stands: the vehicle stops, with the same words a hitch would give (B0.2).
            StopTrain();
            int when = Find.TickManager.TicksGame;
            if (when - lastBlockedMessage >= BlockedMessageTicks && Vehicle.Faction == Faction.OfPlayer)
            {
                lastBlockedMessage = when;
                Say(heldBySetUp, new LookTargets(Vehicle, trailer), MessageTypeDefOf.RejectInput, historical: false);
            }
            return;
        }
        (double hx, double hz) = HitchPoint();
        double vehicleHeading = Heading();
        TrailerPose pose = HitchRule.Follow(hx, hz, new TrailerPose(axleX, axleZ, heading), props.HitchToAxle);
        pose = HitchRule.Limit(hx, hz, pose, vehicleHeading, props.JackKnife, props.HitchToAxle);
        if (TryPlace(pose, props))
        {
            Remember(pose);
            // Framework 0.193.0: what the trailer tows follows in turn.
            trailer!.GetComp<CompPhobosHitch>()?.FollowTower(moving);
            return;
        }
        // Blocked: the vehicle that drives stops where it is, and the player is told why (no path of ours plans for the trailer in this slice).
        if (moving) StopTrain();
        int now = Find.TickManager.TicksGame;
        if (now - lastBlockedMessage >= BlockedMessageTicks && Vehicle.Faction == Faction.OfPlayer)
        {
            lastBlockedMessage = now;
            Say("PhobosHitch_CannotFollow".Translate(trailer!.LabelShort.Named("TRAILER"), Vehicle.LabelShort.Named("TRACTOR")).Resolve(),
                new LookTargets(Vehicle, trailer), MessageTypeDefOf.RejectInput, historical: false);
        }
    }

    /// <summary>The whole line was moved this way as one (a slide across a ship's deck, Framework 0.993.0): what it tows stands as far behind it as before.</summary>
    internal void MovedAsOne(IntVec3 step)
    {
        axleX += step.x;
        axleZ += step.z;
    }

    void Remember(TrailerPose pose)
    {
        axleX = (float)pose.AxleX;
        axleZ = (float)pose.AxleZ;
        heading = (float)pose.Heading;
    }

    /// <summary>Moves the trailer to the cells and facing its pose asks for, if they are clear, and turns its picture by the rest. Near a
    /// diagonal either neighbouring facing will do (Framework 0.276.2, <see cref="HitchRule.Facings"/>), the one it stands on first.</summary>
    bool TryPlace(TrailerPose pose, TowGeometry props)
    {
        VehiclePawn towed = trailer!;
        Map map = Vehicle.Map;
        // A towed vehicle of its own (the recovery tow) is held: whoever is aboard cannot drive it off while it hangs on the tow bar.
        if (towed.vehiclePather is { Moving: true } own) own.StopDead();
        (double cx, double cz) = HitchRule.CentreOf(pose, props.AxleToCentre);
        (int first, int second) = HitchRule.Facings(pose.Heading, towed.Rotation.AsInt);
        return TryPlaceFacing(towed, map, pose, cx, cz, first) || (second >= 0 && TryPlaceFacing(towed, map, pose, cx, cz, second));
    }

    bool TryPlaceFacing(VehiclePawn towed, Map map, TrailerPose pose, double cx, double cz, int facing)
    {
        IntVec2 size = towed.def.Size;
        (int x, int z) = HitchRule.CellFor(cx, cz, size.x, size.z, facing);
        var cell = new IntVec3(x, 0, z);
        var rot = new Rot4(facing);
        if (cell != towed.Position || rot != towed.Rotation)
        {
            // Vehicle Framework's own footprint (Framework 0.120.5, fault-read H1): it reads a vehicle facing south as north and west as east,
            // so the game's rect was a cell out for an even-length trailer, and one set down on the edge was destroyed as it spawned.
            CellRect next = towed.VehicleRect(cell, rot);
            if (!Clear(next, map, towed)) return false;
            // The game moves the footprint at each setter (H9): the step between must stand on the map too, so the turn or the move comes
            // first, whichever keeps it there; neither, and the trailer stays put.
            bool turnFirst = !towed.VehicleRect(cell, towed.Rotation).InBounds(map);
            if (turnFirst && !towed.VehicleRect(towed.Position, rot).InBounds(map)) return false;
            // H2: the notice this gives also has Vehicle Framework forget the cell it was heading for, which it would turn to face at every
            // load. The picture glides on, as the tow is drawn. H8: a diagonal left from its own driving drew it 45 degrees off the tow.
            VehicleShift.Place(towed, cell, rot, turnFirst, glide: true);
            towed.Angle = 0f;
            SayMoved(towed);
        }
        towed.Transform.rotation = (float)HitchRule.TurnFrom(pose.Heading, facing);
        // The rest of the place, under a cell (Framework 0.265.1): the trailer is drawn where the tow puts it, its drawbar's eye on the hitch,
        // rather than at the middle of its cells up to half a cell off along the tow and across it.
        (double tx, double tz) = HitchRule.TrueCentre(x, z, size.x, size.z, facing);
        towedDrawOffset = new Vector3((float)(cx - tx), 0f, (float)(cz - tz));
        return true;
    }

    /// <summary>Whether the trailer could stand where this pose puts it: its cells on the map and clear (fault-read H3), on either facing
    /// near a diagonal, as <see cref="TryPlace"/> would stand it.</summary>
    bool PoseFits(TrailerPose pose, TowGeometry props, VehiclePawn towed, Map map)
    {
        (double cx, double cz) = HitchRule.CentreOf(pose, props.AxleToCentre);
        (int first, int second) = HitchRule.Facings(pose.Heading, towed.Rotation.AsInt);
        return Fits(first) || (second >= 0 && Fits(second));

        bool Fits(int facing)
        {
            (int x, int z) = HitchRule.CellFor(cx, cz, towed.def.Size.x, towed.def.Size.z, facing);
            return Clear(towed.VehicleRect(new IntVec3(x, 0, z), new Rot4(facing)), map, towed);
        }
    }

    /// <summary>Whether the trailer can stand on these cells: on the map, on ground a person can walk, and clear of every other vehicle
    /// (the one towing it excepted, which it may touch at the hitch).</summary>
    bool Clear(CellRect rect, Map map, VehiclePawn towed)
    {
        if (!rect.InBounds(map)) return false;
        foreach (IntVec3 c in rect)
        {
            if (!c.Walkable(map)) return false;
            List<Thing> things = c.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is VehiclePawn other && other != towed && other != Vehicle) return false;
            }
        }
        return true;
    }

    /// <summary>Where the hitch is now, in map units: behind the middle of the vehicle along its heading (its true pose while it is itself towed).</summary>
    (double X, double Z) HitchPoint()
    {
        (double cx, double cz) = TrueCentre();
        return HitchRule.BehindPoint(cx, cz, Heading(), HitchBehind(Vehicle.def));
    }

    /// <summary>The way a vehicle points, in degrees (0 north, 90 east), from the eight ways Vehicle Framework draws it.</summary>
    public static double VehicleHeading(VehiclePawn vehicle) => HeadingOf(vehicle.FullRotation);

    /// <summary>The heading of one of Vehicle Framework's eight ways, in degrees (0 north, 90 east).</summary>
    public static double HeadingOf(Rot8 r)
    {
        if (r == Rot8.NorthEast) return 45;
        if (r == Rot8.East) return 90;
        if (r == Rot8.SouthEast) return 135;
        if (r == Rot8.South) return 180;
        if (r == Rot8.SouthWest) return 225;
        if (r == Rot8.West) return 270;
        if (r == Rot8.NorthWest) return 315;
        return 0;
    }

    // ---- Spawning, saving and losing the vehicle ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (pending != null) Hitches.NoteWaiting(this, true);
        if (winchTarget != null) Vehicle.RequestTickStart(this);
        if (trailer == null) return;
        Hitches.Note(this, trailer);
        needsLook = true;
        Vehicle.RequestTickStart(this);
    }

    public override void OnDeSpawn()
    {
        base.OnDeSpawn();
        Hitches.NoteWaiting(this, false);
        if (winchTarget != null) StopWinch(null);
        // A couple asked for on this map cannot be done from another (fault-read H10): a colonist sent later found it "not here".
        pending = null;
        // A vehicle that leaves the map (a caravan, a garage, any journey) takes what it tows with it (slice 3, Framework 0.104.0). A destroyed
        // vehicle has already let go in OnDestroy, which Vehicle Framework runs before the despawn.
        if (trailer is { Spawned: true }) TakeAlong();
        else if (trailer != null && !HoldsTowed) Unhitch(quiet: true);
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
        if (winchTarget != null) StopWinch(null);
        // Destroyed: what it towed stays where it stood, for anyone to hitch up (a raider's load, once its vehicle falls). Destroyed off the
        // map with it held, it is lost with it, as a sling's load is.
        if (HoldsTowed)
        {
            VehiclePawn lost = trailer!;
            held!.Remove(lost);
            trailer = null;
            Hitches.Forget(lost);
            // Framework 0.959.0: on a map with the trailer still on the tow bar (it found no room when she arrived, and is tried again
            // every few seconds), it is set down as near her as it fits, or waits at a depot beside this place. Before, it was destroyed
            // here too, with its cargo, and whoever rode in it was lost to the world. Vehicle Framework runs this while she still stands.
            if (Vehicle.Spawned) SetDownAsLost(lost);
            else if (!lost.Destroyed) lost.Destroy();
        }
        else if (trailer != null) Unhitch(quiet: true);
        Hitches.NoteWaiting(this, false);
    }

    /// <summary>Stands a trailer that was still held on the map its vehicle is being destroyed on, let go as <see cref="Unhitch"/> lets go.</summary>
    void SetDownAsLost(VehiclePawn lost)
    {
        PhobosSlingWreck? depot = null;
        if (!VehicleHolds.PutOutOrKeep(lost, Vehicle.Position, Vehicle.Map, Vehicle.VehicleRect(), ref depot, underRoof: true))
        {
            if (Vehicle.Faction == Faction.OfPlayer || lost.Faction == Faction.OfPlayer)
                Messages.Message("PhobosHitch_MsgToDepot".Translate(lost.LabelShort.Named("TRAILER"), Vehicle.LabelShort.Named("TRACTOR")).Resolve(), depot,
                    MessageTypeDefOf.NegativeEvent);
            return;
        }
        Hitches.LookAtPipes(lost);
        Implements.Lift(lost);
        lost.Transform.rotation = 0f;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref trailer, "PhobosHitch_Trailer");
        Scribe_References.Look(ref pending, "PhobosHitch_Pending");
        Scribe_Values.Look(ref axleX, "PhobosHitch_AxleX");
        Scribe_Values.Look(ref axleZ, "PhobosHitch_AxleZ");
        Scribe_Values.Look(ref heading, "PhobosHitch_Heading");
        Scribe_References.Look(ref winchTarget, "PhobosHitch_WinchTarget");
        Scribe_Values.Look(ref winchWait, "PhobosHitch_WinchWait");
        ExposeHeld();
        // The weight behind is derived, never saved (fault-read H6): worked out again on load, since off the map nothing ticks to do it.
        if (Scribe.mode == LoadSaveMode.PostLoadInit && trailer != null)
        {
            weightTick = -1;
            RefreshWeight();
        }
    }

    // ---- What the player sees ----

    static void Say(string text, MessageTypeDef type, bool historical = true) => VehicleNotices.Send(text, type, historical);

    static void Say(string text, LookTargets where, MessageTypeDef type, bool historical = true) => VehicleNotices.Send(text, where, type, historical);

    internal Command_Action UnhitchGizmo() => new Command_Action
    {
        // In a chain, the vehicle in the middle has two: its own place on the hitch in front (its trailer button) and this one, named.
        defaultLabel = Tower != null && trailer != null
            ? "PhobosHitch_LetGoBehindGizmo".Translate(trailer.LabelShort.Named("TRAILER"))
            : "PhobosHitch_UnhitchGizmo".Translate(),
        defaultDesc = "PhobosHitch_UnhitchGizmoDesc".Translate(trailer?.LabelShort.Named("TRAILER") ?? "".Named("TRAILER")),
        icon = SystemIcons.For("Phobos/VehicleSystems/Hitch/Unhitch"),
        action = () => Unhitch(),
    };

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Vehicle.Faction != Faction.OfPlayer || !Vehicle.Spawned) yield break;
        // On the recovery tow, the towed vehicle offers its tractor's Unhitch (a trailer does so through its own comp).
        if (Hitches.Towing(Vehicle) is { } towedBy && TrailerProps(Vehicle) == null)
        {
            yield return towedBy.UnhitchGizmo();
            yield break;
        }
        if (trailer != null)
        {
            // Framework 0.195.0: an articulated vehicle's halves are never let go by hand.
            if (!Couplings.Permanent(trailer)) yield return UnhitchGizmo();
            // Framework 0.193.0: more behind the last vehicle of the chain, from the vehicle in front (a cart behind the plough).
            if (Tower == null && LastFree() is { } last)
            {
                Command_Action behind = last.HitchCommand();
                behind.defaultLabel = "PhobosHitch_HitchBehindGizmo".Translate(last.Vehicle.LabelShort.Named("LAST"));
                yield return behind;
            }
            yield break;
        }
        if (winchTarget != null)
        {
            yield return StopWinchGizmo();
            yield break;
        }
        if (pending != null)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosHitch_CancelGizmo".Translate(),
                defaultDesc = "PhobosHitch_CancelGizmoDesc".Translate(pending.LabelShort.Named("TRAILER")),
                icon = SystemIcons.For("Phobos/VehicleSystems/Hitch/Unhitch"),
                action = CancelPending,
            };
            yield break;
        }
        Command_Action hitch = HitchCommand();
        if (Refusal() is { } refusal) hitch.Disable(refusal);
        yield return hitch;
        if (CanWinch) yield return WinchGizmo().In(BarFamilyDefOf.PhobosBar_Gear, "gear.winch");
    }

    /// <summary>The Hitch button: choose what to tow, with "can this pull that?" beside the mouse.</summary>
    Command_Action HitchCommand()
    {
        return new Command_Action
        {
            defaultLabel = CanRecover ? "PhobosRecovery_HitchGizmo".Translate() : "PhobosHitch_HitchGizmo".Translate(),
            defaultDesc = CanRecover
                ? "PhobosRecovery_HitchGizmoDesc".Translate(Rules.hitchReachCells.Named("CELLS"))
                : "PhobosHitch_HitchGizmoDesc".Translate(Rules.hitchReachCells.Named("CELLS")),
            icon = SystemIcons.For("Phobos/VehicleSystems/Hitch/Hitch"),
            action = () => Find.Targeter.BeginTargeting(new TargetingParameters
            {
                canTargetPawns = true,
                canTargetBuildings = false,
                validator = target => target.Thing is VehiclePawn candidate && candidate != Vehicle
                                      && (TrailerProps(candidate) != null || (CanRecover && IsRecoveryCandidate(candidate))),
            }, target =>
            {
                if (target.Thing is VehiclePawn candidate) Choose(candidate);
            }, null, null, onGuiAction: target =>
            {
                // "Can this pull that?" beside the mouse, before the order (slice 3): presentation only, the forecast is the hitch's.
                if (target.Thing is VehiclePawn candidate && candidate != Vehicle && TowText.Hover(this, candidate) is { } label) Widgets.MouseAttachedLabel(label);
            }),
        };
    }

    public override string? CompInspectStringExtra()
    {
        if (KitGuard.Resting(GuardKey)) return KitGuard.FallbackText;
        try
        {
            if (trailer != null)
            {
                // Parked, nothing else looks at the weight behind: a bin filled while its tractor stood showed the old figure (B13, H15).
                RefreshWeight();
                return TowText.Towing(this, VehicleSystemsMod.Settings.displayMode);
            }
            if (pending != null) return "PhobosHitch_InspectWaiting".Translate(pending.LabelShort.Named("TRAILER")).Resolve();
            if (winchTarget != null) return WinchInspectLine();
            if (Hitches.Towing(Vehicle) is { } by && TrailerProps(Vehicle) == null)
            {
                return "PhobosHitch_InspectTowedBy".Translate(by.Vehicle.LabelShort.Named("TRACTOR")).Resolve();
            }
            // Framework 0.182.0: the couplings it takes, when it names any.
            return Couplings.HitchLine(Vehicle);
        }
        catch (System.Exception e) { KitGuard.Report(GuardKey, e); return null; }
    }

    const string GuardKey = "A vehicle's hitch line";

    /// <summary>A drawbar from the hitch to the front of the trailer, drawn with the vehicle, only while towing: to its picture's drawbar eye,
    /// or to its footprint's front where nearer (a vehicle on the recovery tow, whose bar this line is). Drawn in place, the trailer leaves
    /// it almost nothing to cover but the glide's lag (Framework 0.265.1).</summary>
    public override void PostDraw()
    {
        base.PostDraw();
        if (winchTarget is { Spawned: true }) DrawWinchLine();
        if (trailer is not { Spawned: true } || Geometry(trailer) is not { } props) return;
        (double hx, double hz) = HitchPoint();
        Vector3 trailerCentre = ((Thing)trailer).DrawPos;
        double radians = (heading) * Mathf.Deg2Rad;
        float half = Mathf.Min((float)(props.HitchToAxle - props.AxleToCentre), trailer.def.Size.z / 2f);
        float y = AltitudeLayer.Pawn.AltitudeFor();
        var front = new Vector3(trailerCentre.x + (float)System.Math.Sin(radians) * half, y, trailerCentre.z + (float)System.Math.Cos(radians) * half);
        GenDraw.DrawLineBetween(new Vector3((float)hx, y, (float)hz), front, SimpleColor.White, 0.12f);
    }
}

/// <summary>
/// Which vehicle tows which trailer, and which hitches wait for a colonist: kept by the hitches themselves as they couple and let go, so a
/// trailer's question "who tows me?" and a hauler's search for work read a short list. Emptied when another game is loaded.
/// </summary>
public static class Hitches
{
    static readonly Dictionary<VehiclePawn, CompPhobosHitch> towing = new();
    static readonly HashSet<CompPhobosHitch> waiting = new();
    static readonly PerGame game = new(() => { towing.Clear(); waiting.Clear(); });

    static void Check() => game.Check();

    public static void Note(CompPhobosHitch hitch, VehiclePawn trailer)
    {
        Check();
        towing[trailer] = hitch;
    }

    public static void Forget(VehiclePawn trailer)
    {
        Check();
        towing.Remove(trailer);
    }

    /// <summary>Where a towed vehicle's picture stands off the middle of its cells; nought for any vehicle not on a hitch. Read every frame
    /// for every vehicle drawn (TowedDrawnInPlace), so nothing is looked up while nothing is towed.</summary>
    public static Vector3 DrawOffset(VehiclePawn vehicle)
    {
        if (towing.Count == 0) return Vector3.zero;
        Check();
        return towing.TryGetValue(vehicle, out CompPhobosHitch? hitch) ? hitch!.TowedDrawOffset : Vector3.zero;
    }

    /// <summary>
    /// Every vehicle a caravan has in tow, each line nearest first. A towed vehicle rides in its hitch, so it is no member of the caravan: the
    /// game's lists of a caravan's pawns and packs never hold it or its cargo (Framework 0.216.0: its field kitchen's cooks, its water).
    /// </summary>
    public static IEnumerable<VehiclePawn> InTow(Caravan caravan)
    {
        foreach (Pawn pawn in caravan.PawnsListForReading)
        {
            if (pawn is not VehiclePawn vehicle) continue;
            foreach (VehiclePawn towed in CompPhobosHitch.Behind(vehicle)) yield return towed;
        }
    }

    /// <summary>
    /// Every vehicle of the caravan, then every one it tows (a towed vehicle rides in its hitch and is no member): Framework 0.399.0, for the
    /// loops that each wrote this out. No faction filter: a caller that wants only the player's says so.
    /// </summary>
    public static IEnumerable<VehiclePawn> AllVehicles(Caravan caravan)
    {
        foreach (Pawn pawn in caravan.PawnsListForReading)
        {
            if (pawn is VehiclePawn vehicle) yield return vehicle;
        }
        foreach (VehiclePawn towed in InTow(caravan)) yield return towed;
    }

    /// <summary>The cargo of each vehicle the caravan tows, with the vehicle (Framework 0.399.0): a towed trailer rides in its hitch, so the
    /// caravan's own packs never hold what it carries.</summary>
    public static IEnumerable<(VehiclePawn Towed, ThingOwner Cargo)> TowedCargo(Caravan caravan)
    {
        foreach (VehiclePawn towed in InTow(caravan))
        {
            if (towed.inventory?.innerContainer is { } cargo) yield return (towed, cargo);
        }
    }

    /// <summary>The hitch towing this trailer now, or null.</summary>
    public static CompPhobosHitch? Towing(VehiclePawn trailer)
    {
        Check();
        return towing.TryGetValue(trailer, out CompPhobosHitch? hitch) && hitch.Trailer == trailer ? hitch : null;
    }

    /// <summary>
    /// Lays or takes up the pipes and conduits of a vehicle the hitch or winch has just taken or let go (Framework 0.120.5, fault-read H5): a
    /// trailer's, and a vehicle's own systems', as each says whether it is parked.
    /// </summary>
    public static void LookAtPipes(VehiclePawn vehicle)
    {
        if (vehicle == null || !vehicle.Spawned) return;
        foreach (ThingComp comp in vehicle.AllComps)
        {
            if (comp is VehiclePipes.IHost host) VehiclePipes.Update(host);
        }
    }

    /// <summary>Takes up what a vehicle laid where it stood, as the winch drags it a cell: a vehicle moved by us never raises Vehicle
    /// Framework's move events, which take them up (fault-read H5). It lays them again where the winch leaves it.</summary>
    public static void TakeUpPipes(VehiclePawn vehicle)
    {
        if (vehicle == null) return;
        foreach (ThingComp comp in vehicle.AllComps)
        {
            if (comp is VehiclePipes.IHost host) VehiclePipes.Leave(host);
        }
    }

    public static void NoteWaiting(CompPhobosHitch hitch, bool isWaiting)
    {
        Check();
        if (isWaiting) waiting.Add(hitch);
        else waiting.Remove(hitch);
    }

    static bool StillWaiting(CompPhobosHitch hitch) => hitch.Pending is { Spawned: true } && hitch.Vehicle is { Spawned: true };

    public static CompPhobosHitch? WaitingOn(VehiclePawn trailer)
    {
        Check();
        foreach (CompPhobosHitch hitch in waiting)
        {
            if (hitch.Pending == trailer && StillWaiting(hitch)) return hitch;
        }
        return null;
    }

    /// <summary>The trailers on this map that wait for someone to couple them.</summary>
    public static IEnumerable<Thing> TrailersWaiting(Map map)
    {
        Check();
        foreach (CompPhobosHitch hitch in waiting)
        {
            if (StillWaiting(hitch) && hitch.Pending!.Map == map) yield return hitch.Pending;
        }
    }
}
