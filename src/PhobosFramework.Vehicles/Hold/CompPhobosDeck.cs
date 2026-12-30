using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What a trailer's deck is (Framework 0.905.0; docs/development/vehicle-low-loader.md, LL20), beside a <see cref="CompProperties_PhobosHold"/> that says
/// what it takes: the hold's size, weight, count, kinds and reach behind the ramps. All lengths are in cells, along the trailer from the
/// middle of its picture, forward of it above 0. With these two comps and <see cref="CompProperties_PhobosTrailer"/> another modder's
/// float is XML alone.
/// </summary>
public class CompProperties_PhobosDeck : VehicleCompProperties
{
    /// <summary>The work to let the ramps down, or to put them up, at a colonist's construction speed (authored).</summary>
    public float rampWork = 700f;
    /// <summary>The work to chain a load down at its four corners, and to take the chains off (authored).</summary>
    public float chainWork = DeckRule.ChainWork;
    public float unchainWork = DeckRule.UnchainWork;
    /// <summary>How long a vehicle takes up the ramps to its place, or down again, in ticks (authored: seven seconds).</summary>
    public int climbTicks = 420;
    /// <summary>Where a load's middle rests, and where the ramps meet the ground.</summary>
    public float loadAt = 0.4f;
    public float rampEnd = -4f;
    /// <summary>The upgrade whose hydraulics move the ramps while a truck with its engine running is hitched; empty for none.</summary>
    public string hydraulicNode = "";
    /// <summary>The upgrade whose legs hold the tail up, so a load goes on or off with no truck hitched; empty for none.</summary>
    public string legsNode = "";
    /// <summary>The upgrade that makes chaining quicker, and what it leaves of the work.</summary>
    public string binderNode = "";
    public float binderWorkFactor = 0.5f;

    public CompProperties_PhobosDeck() => compClass = typeof(CompPhobosDeck);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (rampWork < 0f || chainWork < 0f || unchainWork < 0f) yield return "CompProperties_PhobosDeck: rampWork, chainWork and unchainWork must not be below 0";
        if (climbTicks < 1) yield return "CompProperties_PhobosDeck: climbTicks must be at least 1";
        if (rampEnd >= loadAt) yield return "CompProperties_PhobosDeck: rampEnd must be behind loadAt";
        if (binderWorkFactor is <= 0f or > 1f) yield return "CompProperties_PhobosDeck: binderWorkFactor must be above 0 and at most 1";
        if (!parentDef.comps.Any(c => c is CompProperties_PhobosHold)) yield return "CompProperties_PhobosDeck needs a CompProperties_PhobosHold beside it";
        if (!parentDef.comps.Any(c => c is CompProperties_PhobosTrailer)) yield return "CompProperties_PhobosDeck needs a CompProperties_PhobosTrailer beside it";
    }
}

/// <summary>
/// A low loader's deck (Framework 0.905.0; docs/development/vehicle-low-loader.md, slice ll-s1): its ramps are let down, a vehicle drives up them and is
/// held on the deck, is chained down as the ramps go up, and comes off the same way. It is a set-up done by hand (LL21), and the one that
/// is done hitched: ramps down is "set up", so everything that holds a set-up trailer still holds this one, and nothing leaves with its
/// ramps down or its load unchained. The hold beside it keeps, weighs and saves the load; <see cref="DeckRule"/> has the rules.
/// </summary>
public sealed class CompPhobosDeck : CompPhobosSetUp, IKeepsTicking, IVehicleLookSwitch
{
    const string GuardKey = "A load on a trailer's deck";
    const string LineGuardKey = "A deck's line";
    /// <summary>The share of the way up spent driving from where it stood to the foot of the ramps.</summary>
    const float ApproachShare = 0.3f;
    /// <summary>The load is drawn above the trailer's own pictures, and its chains above it (their look's own height, in XML).</summary>
    const float LoadLift = 0.1f;

    public CompProperties_PhobosDeck Props => (CompProperties_PhobosDeck)props;

    CompPhobosHold? Hold => Vehicle.GetComp<CompPhobosHold>();

    // ---- A vehicle on the ramps now. Saved. ----

    VehiclePawn? climber;
    bool goingUp;
    int ticksLeft;
    /// <summary>Whether its people stay in it once it is aboard (LL9); otherwise they get down.</summary>
    bool crewStays;
    /// <summary>The rest of the deck is to be emptied after this one.</summary>
    bool emptying;
    /// <summary>Where it stood when it set off, in the trailer's own frame, and how far it was turned from it.</summary>
    float fromX, fromZ, fromTurn;

    /// <summary>What each load's tracks had worn when it came aboard, for the test list only (LL26).</summary>
    Dictionary<int, float> wornBefore = new();

    public bool Climbing => climber != null;

    protected override string DeployedSaveKey => "PhobosDeck_RampsDown";

    protected override string SetUpRefusal => "PhobosDeck_HeldRampsDown".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();

    protected override GraphicDataOverlay? SetUpLook => null;

    protected override bool NeedsEngineNow => false;

    protected override bool WorksHitched => true;

    // ---- What holds it up, and what it is fitted with ----

    VehiclePawn? Truck => Hitches.Towing(Vehicle)?.Vehicle;

    bool Fitted(string node) => node.Length > 0 && VehicleUpgrades.Unlocked(Vehicle, node);

    /// <summary>Hydraulic ramps move by the truck's own pump: hitched, with its engine running. Without that they are heavy ramps, moved by hand.</summary>
    bool HydraulicsReady => Fitted(Props.hydraulicNode) && Truck is { Drafted: true };

    bool OnTheMove => VehicleMotion.Moving(Vehicle) || VehicleMotion.Moving(CompPhobosHitch.HeadOf(Vehicle));

    bool Loaded => Hold is { Held.Count: > 0 };

    /// <summary>What stops anything going up or down the ramps now, or null.</summary>
    public string? RampRefusal()
    {
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        return DeckRule.Block(OnTheMove, Truck != null || Fitted(Props.legsNode), deployed, Climbing) switch
        {
            DeckBlock.Moving => "PhobosDeck_RefuseMoving".Translate(name).Resolve(),
            DeckBlock.WouldTip => "PhobosDeck_RefuseWouldTip".Translate(name).Resolve(),
            DeckBlock.RampsUp => "PhobosDeck_RefuseRampsUp".Translate(name).Resolve(),
            DeckBlock.Climbing => "PhobosDeck_RefuseClimbing".Translate(climber!.LabelShort.Named("LOAD"), name).Resolve(),
            _ => null,
        };
    }

    /// <summary>Why this vehicle may not drive up the ramps now, or null. The hold has asked its own questions: whose, how big, how heavy.</summary>
    public string? LoadRefusal(VehiclePawn other) => RampRefusal() ?? VehicleAutoDrive.CannotDrive(other, needsDriver: true, errand: false);

    // ---- The ramps and the chains: hand work, by as many as come ----

    public override float HandWork => WorkFor(HandOrder != HandSetUpOrder.PackUp);

    float WorkFor(bool opening) => (float)DeckRule.Work(opening, Loaded, Props.rampWork, Props.chainWork, Props.unchainWork, HydraulicsReady,
        Fitted(Props.binderNode) ? Props.binderWorkFactor : 1f);

    /// <summary>Why the ramps cannot be moved now, or null.</summary>
    string? OrderRefusal()
    {
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        if (!Vehicle.Spawned) return "PhobosVehicleSystems_TankNotOnMap".Translate().Resolve();
        if (OnTheMove) return "PhobosDeck_RefuseMoving".Translate(name).Resolve();
        return Climbing ? "PhobosDeck_RefuseClimbing".Translate(climber!.LabelShort.Named("LOAD"), name).Resolve() : null;
    }

    protected override string? HandSetUpRefusal() => OrderRefusal();

    protected override string OrderedMessage(bool on) => (on ? "PhobosDeck_OrderedDown" : Loaded ? "PhobosDeck_OrderedUpLoaded" : "PhobosDeck_OrderedUp")
        .Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();

    protected override string? HandOrderLine => HandOrder switch
    {
        HandSetUpOrder.SetUp => "PhobosDeck_InspectWaitingDown".Translate().Resolve(),
        HandSetUpOrder.PackUp => (Loaded ? "PhobosDeck_InspectWaitingUpLoaded" : "PhobosDeck_InspectWaitingUp").Translate().Resolve(),
        _ => null,
    };

    void Order(bool down)
    {
        if (OrderRefusal() is { } refused)
        {
            Messages.Message(refused, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        // Hydraulic ramps with nothing to chain are a control on the trailer: no hands needed.
        if (WorkFor(down) <= 0f)
        {
            RunSetUpPump();
            MoveRamps(down);
            if (Seen.Wants("vehicles.deck.ramps", Vehicle, "hydraulic")) Seen.Note("vehicles.deck.ramps", Vehicle, Truck?.LabelShort, "hydraulic");
            Messages.Message((down ? "PhobosDeck_MsgHydraulicDown" : "PhobosDeck_MsgHydraulicUp").Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle,
                MessageTypeDefOf.SilentInput, historical: false);
            return;
        }
        OrderByHand(down);
    }

    protected override void FinishByHand(bool on, Pawn worker)
    {
        if (OrderRefusal() != null) return;
        if (HydraulicsReady) RunSetUpPump();
        MoveRamps(on);
        Seen.Note("vehicles.deck.ramps", Vehicle, variant: on ? "down" : Loaded ? "chained-and-up" : "up");
    }

    void MoveRamps(bool down)
    {
        deployed = down;
        if (Loaded) VehicleWorkSounds.Play(Vehicle, "Chains");
        VehicleWorkSounds.Play(Vehicle, "Ramps");
        StateChanged();
    }

    void StateChanged()
    {
        Vehicle.GetComp<CompPhobosNodeLooks>()?.Refresh();
        if (WantsTicks) Vehicle.RequestTickStart(this);
    }

    /// <summary>Its pictures follow its state: the ramps up or down, and the chains on a load that is ready to go.</summary>
    public bool ShowsLook(string when) => when switch
    {
        "rampsDown" => deployed,
        "rampsUp" => !deployed,
        "chained" => !deployed && Loaded && !Fitted(Props.binderNode),
        "chainedBinders" => !deployed && Loaded && Fitted(Props.binderNode),
        _ => false,
    };

    // ---- Driving aboard ----

    /// <summary>Asks whether its people stay in it or get down once it is aboard (LL9), then sends it up. The hold has found nothing against it.</summary>
    internal void AskCrewAndLoad(VehiclePawn other)
    {
        int aboard = other.AllPawnsAboard.Count;
        if (aboard == 0)
        {
            StartUp(other, stays: false);
            return;
        }
        VehiclePawn? truck = Truck;
        (int riding, int walking) = DeckRule.GetDown(aboard, truck == null ? 0 : FreeSeats(truck));
        NamedArgument load = other.LabelShort.Named("LOAD"), pulling = (truck ?? Vehicle).LabelShort.Named("TRUCK");
        string down = walking == 0 ? "PhobosDeck_CrewRide".Translate(pulling).Resolve()
            : riding == 0 ? "PhobosDeck_CrewWalk".Translate(walking.Named("WALKING")).Resolve()
            : "PhobosDeck_CrewSome".Translate(riding.Named("RIDING"), pulling, walking.Named("WALKING")).Resolve();
        Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
        {
            new(down, () => StartUp(other, stays: false)),
            new("PhobosDeck_CrewStay".Translate(load).Resolve(), () => StartUp(other, stays: true)),
        }));
    }

    static int FreeSeats(VehiclePawn truck) => truck.handlers.Where(h => h.role.HandlingTypes == 0).Sum(h => System.Math.Max(0, h.role.Slots - h.thingOwner.Count));

    void StartUp(VehiclePawn other, bool stays)
    {
        if (Hold is not { } hold) return;
        if (hold.LoadRefusal(other) is { } refused)
        {
            Messages.Message(refused, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Vector3 from = ((Thing)other).DrawPos - ((Thing)Vehicle).DrawPos;
        (fromX, fromZ) = HingeRule.Rotate(from.x, from.z, -Heading);
        fromTurn = Mathf.DeltaAngle(Heading, other.FullRotation.AsAngle);
        // Its engine stops with it: it is frozen on the deck, as in any hold (LL26).
        if (other.Drafted) other.ignition.Drafted = false;
        if (Seen.On) wornBefore[other.thingIDNumber] = TracksWorn(other);
        hold.TakeIn(other);
        crewStays = stays;
        Begin(other, up: true);
        Messages.Message("PhobosDeck_MsgGoingUp".Translate(other.LabelShort.Named("LOAD"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle,
            MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>Sends a held vehicle down the ramps, once there is room for it at their foot. The hold's own refusals have been asked.</summary>
    internal bool StartDown(VehiclePawn load, bool say)
    {
        if (!VehicleHolds.RoomBehind(Vehicle, load, Vehicle.Rotation, out _))
        {
            if (say) SayNoRoom(load);
            return false;
        }
        Begin(load, up: false);
        return true;
    }

    /// <summary>Sends everything on the deck down, one after another.</summary>
    internal void EmptyDeck()
    {
        if (Hold is not { Held: { Count: > 0 } held }) return;
        emptying = StartDown(held[held.Count - 1], say: true);
    }

    void SayNoRoom(VehiclePawn load) => Messages.Message("PhobosDeck_MsgNoRoom".Translate(load.LabelShort.Named("LOAD"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
        Vehicle, MessageTypeDefOf.RejectInput, historical: false);

    void Begin(VehiclePawn load, bool up)
    {
        climber = load;
        goingUp = up;
        ticksLeft = Props.climbTicks;
        StateChanged();
    }

    /// <summary>Ticked while its ramps are down, which holds it still: for the climb, and for a caravan that is packing up.</summary>
    public override bool TickByRequest => true;

    public bool WantsTicks => Vehicle.Spawned && Climbing;

    public override void CompTick()
    {
        base.CompTick();
        if (!WantsTicks)
        {
            Vehicle.RequestTickStop(this);
            return;
        }
        if (--ticksLeft > 0) return;
        VehiclePawn done = climber!;
        climber = null;
        if (goingUp) Arrived(done);
        else CameDown(done);
        StateChanged();
    }

    void Arrived(VehiclePawn load)
    {
        if (!crewStays) LetDown(load);
        if (Seen.Wants("vehicles.deck.loaded", load))
            Seen.Note("vehicles.deck.loaded", load, Vehicle.def.defName, crewStays ? "crew-aboard" : "crew-down",
                new KeyValuePair<string, double>[] { new("kilograms", CompPhobosSling.LoadKilograms(load)), new("towed", Hitches.Towing(Vehicle)?.TowedKilograms ?? 0) });
        Messages.Message("PhobosDeck_MsgAboard".Translate(load.LabelShort.Named("LOAD"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle,
            MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>Its people get down: into the truck's free seats, and beside the trailer when those are full.</summary>
    void LetDown(VehiclePawn load)
    {
        VehiclePawn? truck = Truck;
        foreach (Pawn pawn in load.AllPawnsAboard.ToList())
        {
            if (!load.RemovePawn(pawn)) continue;
            VehicleRoleHandler? seat = truck?.handlers.FirstOrDefault(h => h.role.HandlingTypes == 0 && h.AreSlotsAvailable);
            if (seat == null || !truck!.TryAddPawn(pawn, seat)) Vehicle.SpawnPawnNearVehicle(pawn);
        }
    }

    void CameDown(VehiclePawn load)
    {
        bool out_ = VehicleHolds.SetDown(Vehicle, load, Vehicle.Rotation, say: false);
        if (!out_)
        {
            emptying = false;
            SayNoRoom(load);
            return;
        }
        NoteTracks(load);
        Messages.Message("PhobosDeck_MsgUnloaded".Translate(load.LabelShort.Named("LOAD"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(), load,
            MessageTypeDefOf.SilentInput, historical: false);
        if (emptying && Loaded) EmptyDeck();
        else emptying = false;
    }

    // ---- Seen in play: the tracks were spared (LL26) ----

    static float TracksWorn(VehiclePawn vehicle) =>
        vehicle.GetComp<CompPhobosVehicleSystems>() is { } systems && systems.TryGetQuantity("trackWear", out float worn) ? worn : float.NaN;

    void NoteTracks(VehiclePawn load)
    {
        if (!wornBefore.TryGetValue(load.thingIDNumber, out float before)) return;
        wornBefore.Remove(load.thingIDNumber);
        float now = TracksWorn(load);
        if (float.IsNaN(before) || float.IsNaN(now)) return;
        bool spared = now <= before;
        if (Seen.WantsResult("vehicles.deck.tracks-spared", spared, load))
            Seen.Result("vehicles.deck.tracks-spared", spared, load, Vehicle.def.defName, null, new KeyValuePair<string, double>[] { new("before", before), new("after", now) });
    }

    // ---- A caravan packs up (LL21) ----

    /// <summary>On the rare tick, while a caravan forms around the truck: the ramps go up and the chains go on as part of packing, so nobody is
    /// left waiting for a job they forgot to order.</summary>
    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!deployed && HandOrder == HandSetUpOrder.None || !Vehicle.Spawned || Climbing) return;
        if (Truck == null || !CaravanFormingUtility.IsFormingCaravan(CompPhobosHitch.HeadOf(Vehicle))) return;
        CallOffHandOrder();
        if (!deployed) return;
        MoveRamps(down: false);
        Seen.Note("vehicles.deck.ramps", Vehicle, variant: "caravan-packed");
        Messages.Message((Loaded ? "PhobosDeck_MsgPackedLoaded" : "PhobosDeck_MsgPacked").Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle,
            MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>Taken off the map however it goes, it goes ready for the road: ramps up, and whatever was on them back in its place.</summary>
    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        climber = null;
        ticksLeft = 0;
        emptying = false;
        deployed = false;
        base.PostDeSpawn(map, mode);
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (WantsTicks) Vehicle.RequestTickStart(this);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref climber, "PhobosDeck_Climber");
        Scribe_Values.Look(ref goingUp, "PhobosDeck_GoingUp");
        Scribe_Values.Look(ref ticksLeft, "PhobosDeck_TicksLeft");
        Scribe_Values.Look(ref crewStays, "PhobosDeck_CrewStays");
        Scribe_Values.Look(ref emptying, "PhobosDeck_Emptying");
        Scribe_Values.Look(ref fromX, "PhobosDeck_FromX");
        Scribe_Values.Look(ref fromZ, "PhobosDeck_FromZ");
        Scribe_Values.Look(ref fromTurn, "PhobosDeck_FromTurn");
        Scribe_Collections.Look(ref wornBefore, "PhobosDeck_WornBefore", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) wornBefore ??= new Dictionary<int, float>();
    }

    // ---- What is drawn ----

    /// <summary>The way the trailer points, in degrees: its facing, and the extra turn the tow gives its picture.</summary>
    float Heading => Vehicle.FullRotation.AsAngle + Vehicle.Transform.rotation;

    /// <summary>Its load, drawn whole on the deck each frame the trailer is drawn, at the trailer's own heading.</summary>
    public override void PostDraw()
    {
        base.PostDraw();
        if (Hold is not { Held: { Count: > 0 } held } || KitGuard.Resting(GuardKey)) return;
        try
        {
            Vector3 middle = ((Thing)Vehicle).DrawPos;
            float heading = Heading;
            for (int i = 0; i < held.Count; i++)
            {
                VehiclePawn load = held[i];
                float x = 0f, z = Props.loadAt, turn = Vehicle.Transform.rotation;
                if (load == climber) OnTheRamps(load, ref x, ref z, ref turn);
                (float ox, float oz) = HingeRule.Rotate(x, z, heading);
                CarriedLooks.Draw(load, new Vector3(middle.x + ox, middle.y + LoadLift, middle.z + oz), Vehicle.FullRotation, turn);
            }
        }
        catch (System.Exception e) { KitGuard.Report(GuardKey, e); }
    }

    /// <summary>Where a vehicle on its way up or down is drawn: from where it stood to the foot of the ramps, then up them. It backs down them,
    /// so it faces the trailer's way throughout.</summary>
    void OnTheRamps(VehiclePawn load, ref float x, ref float z, ref float turn)
    {
        double foot = DeckRule.Foot(Props.rampEnd, load.VehicleDef.Size.z);
        double share = DeckRule.Share(ticksLeft, Props.climbTicks, goingUp);
        if (!goingUp)
        {
            z = (float)DeckRule.Along(share, foot, Props.loadAt);
            return;
        }
        if (share < ApproachShare)
        {
            float near = HingeRule.Eased((float)share / ApproachShare);
            x = Mathf.Lerp(fromX, 0f, near);
            z = Mathf.Lerp(fromZ, (float)foot, near);
            turn += fromTurn * (1f - near);
            return;
        }
        z = (float)DeckRule.Along((share - ApproachShare) / (1f - ApproachShare), foot, Props.loadAt);
    }

    // ---- What the player sees ----

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Vehicle.Faction != Faction.OfPlayer) yield break;
        if (HandOrder != HandSetUpOrder.None)
        {
            Command_Action cancel = CancelHandOrderGizmo();
            cancel.defaultLabel = "PhobosDeck_GizmoCancel".Translate().Resolve();
            yield return cancel;
            yield break;
        }
        bool down = deployed;
        var command = new Command_Action
        {
            defaultLabel = (down ? "PhobosDeck_GizmoUp" : "PhobosDeck_GizmoDown").Translate().Resolve(),
            defaultDesc = (down ? "PhobosDeck_GizmoUpDesc" : "PhobosDeck_GizmoDownDesc").Translate().Resolve(),
            icon = SystemIcons.For(down ? "Phobos/VehicleSystems/Tank/PackUp" : "Phobos/VehicleSystems/Tank/SetUp"),
            action = () => Order(!down),
        };
        if (OrderRefusal() is { } refused) command.Disable(refused);
        yield return command.In(BarFamilyDefOf.PhobosBar_Cargo, "cargo.ramps");
    }

    public override string? CompInspectStringExtra()
    {
        if (KitGuard.Resting(LineGuardKey)) return KitGuard.FallbackText;
        try
        {
            if (Climbing)
                return (goingUp ? "PhobosDeck_InspectGoingUp" : "PhobosDeck_InspectComingDown").Translate(climber!.LabelShort.Named("LOAD")).Resolve();
            if (HandOrderLine is { } waiting) return waiting;
            return deployed ? "PhobosDeck_InspectRampsDown".Translate().Resolve() : Loaded ? "PhobosDeck_InspectChained".Translate().Resolve() : null;
        }
        catch (System.Exception e) { KitGuard.Report(LineGuardKey, e); return null; }
    }
}
