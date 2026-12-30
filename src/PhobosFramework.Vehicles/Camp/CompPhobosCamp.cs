using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The camp order (Framework 0.212.0; docs/development/vehicle-accessories.md, Y3, Y8, Y9 and B1): a parked land vehicle's camp, set out beside it
/// by a colonist and packed away again. The awning (a fitting on its side rail) roofs two rows along one side; the roof tent (a fitting on its roof
/// mount) is pitched at the rear of that side as a two-person bed under its own canvas; swags and bedrolls carried in its cargo are laid out in
/// the cells left. The layout is shown on the button before anything is done, and a piece moved by hand is put back where it was moved next time.
///
/// Packing never deletes anything: a bed in use waits for its sleeper, and a piece the player has moved away from the camp is left as theirs.
/// The vehicle will not drive off with its camp out. If it is lost, the camp stays as ordinary things. If it leaves the map with its camp out
/// (in a caravan), what can be packed goes with it and what cannot is left standing. A vehicle of another faction at its own base may be found
/// with its camp out, pitched once when the map is made (owner, 13 Nov 2026: other factions' camps with the camp batch).
/// </summary>
public sealed class CompPhobosCamp : VehicleComp, IThingHolder, IVehicleLookSwitch
{
    /// <summary>
    /// The camp gear's pictures on our vehicles (Framework 0.236.0; the owner's follow-up of 22 Nov 2026): the rolled bag of an awning, side
    /// fly, walled awning or rear tent on the side rail, on the side the camp is pitched (or will be: the side chosen), and a rear tent on the
    /// roof or tent mount, rolled across it. Looks keyed by these states (CompPhobosNodeLooks' "when").
    /// </summary>
    public const string LookSideRollLeft = "campSideRollLeft", LookSideRollRight = "campSideRollRight", LookRearTentRoof = "campRearTentRoof";
    static readonly string[] SideRailGear = { "PhobosFitting_Awning", "PhobosFitting_SideFly", "PhobosFitting_AwningRoom", "PhobosFitting_RearTent" };

    public bool ShowsLook(string when)
    {
        switch (when)
        {
            case LookSideRollLeft:
            case LookSideRollRight:
                if (!FittedIn("SideRail", SideRailGear)) return false;
                int side = IsPitched ? pitchedSide : preferredSide;
                return (when == LookSideRollLeft) == (side == CampLayoutRule.Left);
            case LookRearTentRoof:
                return FittedIn("RoofMount", "PhobosFitting_RearTent");
            default:
                return false;
        }
    }

    /// <summary>Whether a part of this role holds one of these fittings, by defName.</summary>
    bool FittedIn(string role, params string[] defNames)
    {
        if (Systems is not { Usable: true } systems || !systems.Props.roleKeys.TryGetValue(role, out List<string>? keys)) return false;
        foreach (string key in keys)
        {
            if (systems.Fittings.FittedOn(key) is { } def && defNames.Contains(def.defName)) return true;
        }
        return false;
    }

    /// <summary>The vehicle's pictures follow the camp's side at once.</summary>
    void LooksChanged() => Vehicle.GetComp<CompPhobosNodeLooks>()?.Refresh();

    internal const string RoofTentAbility = "RoofTent";
    internal const string AwningAbility = "Awning";
    const string TentSlot = "Tent";
    const string Icons = "Phobos/VehicleSystems/Camp/";

    /// <summary>The roof tent while it is packed. Saved; a save holds it once.</summary>
    ThingOwner<Thing>? held;
    /// <summary>The tent and gear standing beside it now, and the place in the layout each came from, in step.</summary>
    List<Thing> placed = new();
    /// <summary>
    /// A roof tent or camper bed left standing because someone slept in it when the vehicle left (fault-read 25 Nov 2026, C6): picked up
    /// again at the next pitch where it stands, and never made anew while it still stands elsewhere.
    /// </summary>
    List<Thing> leftBehind = new();
    List<string> placedSlots = new();
    /// <summary>The awning's poles standing now.</summary>
    List<Thing> poles = new();
    /// <summary>The side the player wants the camp (1 left, −1 right), and the side it stands now.</summary>
    int preferredSide = CampLayoutRule.Left;
    int pitchedSide = CampLayoutRule.Left;
    /// <summary>The work waiting for a colonist. Saved.</summary>
    CampOrder order;
    /// <summary>Where each piece stood when last packed, in the camp's frame: a piece moved by hand goes back there (the record's Y3).</summary>
    List<string> spotSlots = new();
    List<IntVec3> spotCells = new();
    List<int> spotDirections = new();
    /// <summary>A camp to pitch at the next tick: another faction's vehicle at its own base. Never pitched during spawning (the sling's fault).</summary>
    bool campAtBase;

    static PhobosVehicleRulesDef Rules => PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();

    ThingOwner<Thing> Held => held ??= new ThingOwner<Thing>(this, oneStackOnly: false);

    CompPhobosVehicleSystems? Systems => Vehicle.GetComp<CompPhobosVehicleSystems>();

    public override bool TickByRequest => true;

    public bool TentFitted => Systems is { Usable: true } systems && systems.Fittings.Grants(RoofTentAbility);
    public bool AwningFitted => Systems is { Usable: true } systems && systems.Fittings.Grants(AwningAbility);

    // ---- More tents (Framework 0.217.0; docs/development/vehicle-accessories.md, "Built: tents for every vehicle") ----

    internal const string SideFlyAbility = "SideFly", AwningRoomAbility = "AwningRoom", RearTentAbility = "RearTent", CamperAbility = "FoldOutCamper";
    /// <summary>The roomy fold-out camper (Framework 0.235.0; the owner, 22 Nov 2026: "a roomy and non-roomy of these both too"): comfier beds.</summary>
    internal const string CamperRoomyAbility = "FoldOutCamperRoomy";

    /// <summary>Either camper's bed.</summary>
    static bool IsCamperBed(ThingDef def) => def == VehicleCampDefOf.PhobosCamp_CamperBed || def == VehicleCampDefOf.PhobosCamp_CamperBedRoomy;
    const string CamperBedSlot = "CamperBed";

    bool Granted(string ability) => Systems is { Usable: true } systems && systems.Fittings.Grants(ability);

    /// <summary>What a camp is made from: the tents and shelters fitted to the vehicle.</summary>
    internal readonly struct CampFit
    {
        public readonly bool tent, awning, fly, awningRoom, rearTent, camper;

        public CampFit(bool tent, bool awning, bool fly, bool awningRoom, bool rearTent, bool camper)
        {
            this.tent = tent;
            this.awning = awning;
            this.fly = fly;
            this.awningRoom = awningRoom;
            this.rearTent = rearTent;
            this.camper = camper;
        }

        public bool Any => tent || awning || fly || awningRoom || rearTent || camper;
        public int Rooms => (awningRoom ? 1 : 0) + (rearTent ? 1 : 0) + (camper ? 1 : 0);
    }

    internal CampFit Fit => new(TentFitted, AwningFitted, Granted(SideFlyAbility), Granted(AwningRoomAbility), Granted(RearTentAbility), Granted(CamperAbility));

    /// <summary>The walls and flaps of the closed tents standing now. Saved.</summary>
    List<Thing> tentWalls = new();

    // ---- The deck tent (Framework 0.217.0): a walk-in room on the deck, its sleepers chosen here ----

    public bool DeckTentFitted => Granted(DeckTents.Ability);

    /// <summary>The colonists who sleep in the deck tent at bedtime, chosen by the player. Saved.</summary>
    List<Pawn> tentSleepers = new();

    public bool IsTentSleeper(Pawn pawn) => tentSleepers.Contains(pawn);

    /// <summary>How many the deck tent sleeps: its layout's beds.</summary>
    int TentBeds => VehicleCabins.Of(Vehicle) is { Props.deckTent: true, HasLayout: true } cabin
        ? Phobos.Framework.Vehicles.Rules.CabinLayoutRule.Count(cabin.Layout.Plan, Phobos.Framework.Vehicles.Rules.CabinCell.BedFoot)
        : 0;

    void ToggleTentSleeper(Pawn pawn)
    {
        NamedArgument who = pawn.LabelShort.Named("PAWN"), name = Vehicle.LabelShort.Named("VEHICLE");
        if (tentSleepers.Remove(pawn))
        {
            TentSleepers.Note(this, pawn, false);
            Messages.Message("PhobosDeckTent_Unassigned".Translate(who, name).Resolve(), Vehicle, MessageTypeDefOf.SilentInput, historical: false);
            return;
        }
        tentSleepers.RemoveAll(p => p == null || p.Dead || p.Destroyed);
        if (tentSleepers.Count >= TentBeds)
        {
            Messages.Message("PhobosDeckTent_Full".Translate(name, TentBeds.Named("COUNT")).Resolve(), Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        // One tent each (fault-read 25 Nov 2026, C9): chosen here, they leave the other vehicle's list.
        if (TentSleepers.TentOf(pawn) is { } other && other != this) other.ForgetTentSleeper(pawn);
        tentSleepers.Add(pawn);
        TentSleepers.Note(this, pawn, true);
        Messages.Message("PhobosDeckTent_Assigned".Translate(who, name).Resolve(), Vehicle, MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>Takes a colonist off this tent's sleepers, when they are chosen for another vehicle's.</summary>
    internal void ForgetTentSleeper(Pawn pawn)
    {
        if (tentSleepers.Remove(pawn)) TentSleepers.Note(this, pawn, false);
    }

    Command_Action TentSleepersGizmo()
    {
        // Read, never changed, while the button is drawn (fault-read 25 Nov 2026, C9): the dead are left out here and pruned when one is added.
        List<Pawn> sleepers = tentSleepers.Where(p => p != null && !p.Dead && !p.Destroyed).ToList();
        return new Command_Action
        {
            defaultLabel = sleepers.Count == 0
                ? "PhobosDeckTent_GizmoNobody".Translate().Resolve()
                : "PhobosDeckTent_GizmoSleepers".Translate(string.Join(", ", sleepers.Select(p => p.LabelShort)).Named("NAMES")).Resolve(),
            defaultDesc = "PhobosDeckTent_GizmoDesc".Translate(Vehicle.LabelShort.Named("VEHICLE"), TentBeds.Named("COUNT")).Resolve(),
            icon = SystemIcons.For("Phobos/VehicleSystems/Fittings/DeckTent"),
            action = () =>
            {
                var options = new List<FloatMenuOption>();
                foreach (Pawn pawn in Vehicle.Map.mapPawns.FreeColonistsSpawned.Concat(sleepers).Distinct().OrderBy(p => p.LabelShort))
                {
                    Pawn chosen = pawn;
                    string label = (tentSleepers.Contains(pawn) ? "PhobosDeckTent_OptionSleeps" : "PhobosDeckTent_OptionFree").Translate(pawn.LabelShort.Named("PAWN")).Resolve();
                    options.Add(new FloatMenuOption(label, () => ToggleTentSleeper(chosen)));
                }
                if (options.Count == 0) options.Add(new FloatMenuOption("PhobosBunk_Nobody".Translate().Resolve(), null));
                Find.WindowStack.Add(new FloatMenu(options));
            },
        };
    }

    // ---- The cab bunk (Framework 0.214.0; the record's B2): a bed the vehicle holds, given out by the caravan's bed pass (Berths) ----

    internal const string CabBunkAbility = "CabBunk";

    public bool BunkFitted => Systems is { Usable: true } systems && systems.Fittings.Grants(CabBunkAbility);

    /// <summary>
    /// The cab bunk's bed while one is fitted: held with the packed roof tent, made the first time it is asked for. A bunk whose fitting has come
    /// off is discarded here (its materials came back when it was taken off). Never spawned.
    /// </summary>
    public Building_Bed? Bunk
    {
        get
        {
            Thing? bunk = Held.FirstOrDefault(t => t.def == VehicleCampDefOf.PhobosCamp_CabBunk);
            if (!BunkFitted)
            {
                if (bunk != null)
                {
                    Held.Remove(bunk);
                    bunk.Destroy();
                }
                return null;
            }
            if (bunk == null)
            {
                bunk = ThingMaker.MakeThing(VehicleCampDefOf.PhobosCamp_CabBunk);
                Held.TryAdd(bunk);
            }
            return bunk as Building_Bed;
        }
    }

    /// <summary>A caravan's switch for driving through the night, on its first vehicle only, while the setting is on.</summary>
    public override IEnumerable<Gizmo> CompCaravanGizmos()
    {
        foreach (Gizmo gizmo in base.CompCaravanGizmos()) yield return gizmo;
        if (!NightDriving.Enabled || Vehicle.Faction != Faction.OfPlayer || Vehicle.GetVehicleCaravan() is not { } caravan
            || caravan.VehiclesListForReading.FirstOrDefault() != Vehicle || NightDriving.Current is not { } driving) yield break;
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosNightDrive_Gizmo".Translate().Resolve(),
            defaultDesc = "PhobosNightDrive_GizmoDesc".Translate().Resolve(),
            icon = SystemIcons.For("Phobos/VehicleSystems/NightDrive"),
            isActive = () => driving.SwitchedOn(caravan),
            toggleAction = () => driving.Toggle(caravan),
        }.In(BarFamilyDefOf.PhobosBar_Switches, "convoy.night");
        // A caravan with a field kitchen chooses how it cooks while it drives through the night (Framework 0.216.0; the owner, 22 Nov 2026):
        // the kettle simmers on the move unless meal halts are chosen here.
        if (!VehicleSystemsMod.Settings.caravanCooking || PhobosCaravanCooking.Current is not { } cooking || cooking.KitchenOf(caravan) is not { } cook) yield break;
        var halts = new Command_Toggle
        {
            defaultLabel = "PhobosCaravanCooking_HaltGizmo".Translate().Resolve(),
            defaultDesc = "PhobosCaravanCooking_HaltGizmoDesc".Translate(cook.mealHaltTicks.ToStringTicksToPeriod().Named("TIME"), cook.onTheMoveShare.ToStringPercent().Named("SHARE")).Resolve(),
            icon = SystemIcons.For("Phobos/VehicleSystems/MealHalt"),
            isActive = () => cooking.WantsHalts(caravan),
            toggleAction = () => cooking.ToggleHalts(caravan),
        };
        if (!driving.SwitchedOn(caravan)) halts.Disable("PhobosCaravanCooking_HaltGizmoStops".Translate().Resolve());
        yield return halts.In(BarFamilyDefOf.PhobosBar_Switches, "convoy.halts");
    }

    // ---- Sleeping in the bunk while parked (Framework 0.215.0; the record's B4) ----

    /// <summary>The colonist who sleeps in the bunk at bedtime, chosen by the player. Saved.</summary>
    Pawn? bunkSleeper;
    /// <summary>The bunk's sleeper is aboard asleep now, and since when. Saved.</summary>
    bool asleep;
    int asleepSince;
    /// <summary>The player was told the vehicle was started with someone asleep aboard. Derived, never saved.</summary>
    bool startWarned;

    public Pawn? BunkSleeper => bunkSleeper;

    /// <summary>Whether the bunk's sleeper is aboard asleep now: the night heater burns for them (When_BunkSleeper).</summary>
    public bool SleeperAsleep => asleep;

    /// <summary>
    /// Whether anyone is in the cab bunk now (Framework 0.265.0, the bunk's sleep accelerator draws only then): asleep in it on a map, or a
    /// rider whose caravan bed it is. Never makes the bunk: a vehicle with none fitted answers no.
    /// </summary>
    public bool BunkInUse
    {
        get
        {
            if (asleep) return true;
            if (!BunkFitted || Vehicle.GetVehicleCaravan() == null) return false;
            Thing? bunk = Held.FirstOrDefault(t => t.def == VehicleCampDefOf.PhobosCamp_CabBunk);
            return bunk != null && Vehicle.AllPawnsAboard.Any(p => p.CurrentCaravanBed() == bunk);
        }
    }

    /// <summary>The night heater's name in every loadout that has one.</summary>
    const string NightHeaterLoad = "nightHeater";

    void AssignSleeper(Pawn? pawn)
    {
        Pawn? before = bunkSleeper;
        // One bunk each (fault-read 25 Nov 2026, C9): chosen here, they leave the other vehicle's bunk.
        if (pawn != null && BunkSleepers.BunkOf(pawn) is { } other && other != this) other.AssignSleeper(null);
        if (asleep && before != null && before != pawn) Wake("PhobosBunk_WokenReassigned");
        bunkSleeper = pawn;
        BunkSleepers.Note(this, before, pawn);
        Messages.Message(pawn == null
            ? "PhobosBunk_Unassigned".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve()
            : "PhobosBunk_Assigned".Translate(pawn.LabelShort.Named("PAWN"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            Vehicle, MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>Why this colonist cannot go to sleep in the bunk now, or null. Read at bedtime and while they walk there.</summary>
    public string? BedtimeRefusal(Pawn pawn)
    {
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        if (bunkSleeper != pawn || !BunkFitted) return "PhobosBunk_NotTheirs".Translate(name).Resolve();
        if (!Vehicle.Spawned || Vehicle.Map != pawn.MapHeld) return "PhobosCamp_NotHere".Translate(name).Resolve();
        if (!VehicleMotion.AtRest(Vehicle) || Vehicle.Drafted) return "PhobosBunk_Running".Translate(name).Resolve();
        if (Phobos.Framework.Environment.AttachedFires.OnFire(Vehicle)) return "PhobosBunk_Burning".Translate(name).Resolve();
        if (GenHostility.AnyHostileActiveThreatToPlayer(Vehicle.Map, countDormantPawnsAsHostile: false)) return "PhobosBunk_Danger".Translate().Resolve();
        if (PassengerSeat() == null) return "PhobosBunk_NoSeat".Translate(name).Resolve();
        if (!pawn.CanReach(Vehicle, Verse.AI.PathEndMode.Touch, Danger.Some)) return "PhobosCabin_NoPath".Translate().Resolve();
        return null;
    }

    /// <summary>
    /// A passenger seat with room, for the sleeper to lie down in (the bunk sits behind the seats). Where the bunk takes a seat's place, the
    /// sleeper may take that place (Framework 0.292.0): before, a cab with only the bunk's place left refused its own sleeper.
    /// </summary>
    VehicleRoleHandler? PassengerSeat()
    {
        using (CabinSharedSeats.BunkSleeperBoarding())
        {
            // The role's handling after upgrades, and seats others have reserved left alone (fault-read of 25 Nov 2026, F6).
            return Vehicle.handlers?.FirstOrDefault(h => h.role != null && h.role.HandlingTypes == HandlingType.None && h.AreSlotsAvailableAndReservable);
        }
    }

    /// <summary>The sleeper has reached the vehicle: aboard, and asleep in the bunk.</summary>
    internal void ClimbIn(Pawn pawn)
    {
        if (BedtimeRefusal(pawn) is { } refusal)
        {
            Messages.Message(refusal, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (PassengerSeat() is not { } seat) return;
        using (CabinSharedSeats.BunkSleeperBoarding())
        {
            if (!Vehicle.TryAddPawn(pawn, seat)) return;
        }
        asleep = true;
        asleepSince = Find.TickManager.TicksGame;
        startWarned = false;
        StartTicking();
        if (Seen.Wants("vehicles.bunk-sleep", Vehicle)) Seen.Note("vehicles.bunk-sleep", Vehicle, pawn.LabelShort);
    }

    /// <summary>Every tick the sleeper rests at the bunk's figure while the vehicle stands still; every few seconds, whether to wake them.</summary>
    void TickSleeper()
    {
        Pawn? sleeper = bunkSleeper;
        if (sleeper == null || sleeper.Dead || !Vehicle.AllPawnsAboard.Contains(sleeper))
        {
            asleep = false;
            return;
        }
        bool still = Vehicle.vehiclePather is not { Moving: true };
        // Vehicle Framework puts everyone out of a vehicle idle for five hours: a sleeper is reason to stay (fault-read of 25 Nov 2026, F3).
        if (Vehicle.IsHashIntervalTick(WakeCheckTicks)) CrewOnStation.Engaged(Vehicle);
        if (still && Bunk is { } bunk) sleeper.needs?.rest?.TickResting(bunk.GetStatValue(StatDefOf.BedRestEffectiveness));
        if (!Vehicle.IsHashIntervalTick(WakeCheckTicks)) return;
        if (Vehicle.Drafted && !startWarned)
        {
            startWarned = true;
            Messages.Message("PhobosBunk_StartedWithSleeper".Translate(sleeper.LabelShort.Named("PAWN"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle, MessageTypeDefOf.CautionInput);
        }
        if (!Vehicle.Spawned) return;
        if (Seen.Wants("vehicles.bunk-heater", Vehicle) && Systems?.LoadActive(NightHeaterLoad) == true) Seen.Note("vehicles.bunk-heater", Vehicle, sleeper.LabelShort);
        if (GenHostility.AnyHostileActiveThreatToPlayer(Vehicle.Map, countDormantPawnsAsHostile: false)) Wake("PhobosBunk_WokenDanger");
        else if (Phobos.Framework.Environment.AttachedFires.OnFire(Vehicle)) Wake("PhobosBunk_WokenFire");
        else if (sleeper.needs?.rest is not { } rest || rest.CurLevel >= RestedLevel) Wake(null);
        else if (rest.CurLevel >= Need_Rest.DefaultFallAsleepMaxLevel && sleeper.timetable?.CurrentAssignment is { allowRest: false }) Wake(null);
        else if (HealthAIUtility.ShouldSeekMedicalRest(sleeper)) Wake("PhobosBunk_WokenUnwell");
    }

    const int WakeCheckTicks = 250;
    /// <summary>Rested enough to get up by themselves (authored, near the game's own natural waking).</summary>
    const float RestedLevel = 0.98f;
    /// <summary>The least time asleep for the waking memory, in ticks: an hour.</summary>
    const int MemoryAfterTicks = 2500;

    /// <summary>Climbs the sleeper out beside the vehicle; with a reason, the player is told why they were woken.</summary>
    void Wake(string? reasonKey)
    {
        Pawn? sleeper = bunkSleeper;
        asleep = false;
        if (sleeper == null || !Vehicle.AllPawnsAboard.Contains(sleeper)) return;
        bool slept = Find.TickManager.TicksGame - asleepSince >= MemoryAfterTicks;
        if (Vehicle.Spawned) Vehicle.DisembarkPawn(sleeper);
        if (slept && sleeper.needs?.mood?.thoughts?.memories is { } memories && !sleeper.IsWildMan()) memories.TryGainMemory(VehicleCampDefOf.PhobosSleptInCab);
        string? said = reasonKey switch
        {
            "PhobosBunk_WokenDanger" => "PhobosBunk_WokenDanger".Translate(sleeper.LabelShort.Named("PAWN"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            "PhobosBunk_WokenFire" => "PhobosBunk_WokenFire".Translate(sleeper.LabelShort.Named("PAWN"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            "PhobosBunk_WokenUnwell" => "PhobosBunk_WokenUnwell".Translate(sleeper.LabelShort.Named("PAWN"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            "PhobosBunk_WokenReassigned" => "PhobosBunk_WokenReassigned".Translate(sleeper.LabelShort.Named("PAWN"), Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            _ => null,
        };
        if (said != null) Messages.Message(said, sleeper, MessageTypeDefOf.NegativeEvent, historical: false);
        string variant = reasonKey ?? "rested";
        if (Seen.Wants("vehicles.bunk-wake", Vehicle, variant)) Seen.Note("vehicles.bunk-wake", Vehicle, sleeper.LabelShort, variant);
    }

    Command_Action BunkSleeperGizmo()
    {
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        return new Command_Action
        {
            defaultLabel = bunkSleeper == null ? "PhobosBunk_GizmoNobody".Translate().Resolve() : "PhobosBunk_GizmoSleeper".Translate(bunkSleeper.LabelShort.Named("PAWN")).Resolve(),
            defaultDesc = "PhobosBunk_GizmoDesc".Translate(name).Resolve(),
            icon = SystemIcons.For("Phobos/VehicleSystems/Fittings/CabBunk"),
            action = () =>
            {
                var options = new List<FloatMenuOption> { new("PhobosBunk_Nobody".Translate().Resolve(), () => AssignSleeper(null)) };
                foreach (Pawn pawn in Vehicle.Map.mapPawns.FreeColonistsSpawned.OrderBy(p => p.LabelShort))
                {
                    Pawn chosen = pawn;
                    options.Add(new FloatMenuOption(pawn.LabelShort, () => AssignSleeper(chosen)));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            },
        };
    }

    /// <summary>The pieces of its camp standing now: its gear, beds and tents' walls (Framework 0.219.0, for the lines a piece draws on).</summary>
    public IEnumerable<Thing> StandingPieces => placed.Concat(tentWalls).Concat(poles).Where(t => t != null && t.Spawned);

    /// <summary>Every cell of its camp now: each piece's, and the whole of each closed tent, floor and walls.</summary>
    public IEnumerable<IntVec3> CampCells()
    {
        foreach (Thing thing in StandingPieces)
        {
            foreach (IntVec3 cell in thing.OccupiedRect()) yield return cell;
            if (thing is Building_PhobosCanvasWall { roof: { } roof }) foreach (IntVec3 cell in roof) yield return cell;
        }
    }

    /// <summary>Whether its camp stands beside it now.</summary>
    public bool IsPitched => placed.Count > 0 || poles.Count > 0 || tentWalls.Count > 0;

    /// <summary>The pieces this camp has set out now (Framework 0.231.0, for its camp lights).</summary>
    public List<Thing> Placed => placed;

    public CampOrder Order => order;

    // ---- IThingHolder: the roof tent while packed ----

    public ThingOwner GetDirectlyHeldThings() => Held;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, Held);

    IThingHolder IThingHolder.ParentHolder => Vehicle;

    // ---- What it carries ----

    /// <summary>The camp gear in its cargo: packed buildings marked as camp gear (a swag, a bedroll).</summary>
    List<MinifiedThing> CargoGear()
    {
        var gear = new List<MinifiedThing>();
        ThingOwner? cargo = Vehicle.inventory?.innerContainer;
        if (cargo == null) return gear;
        // A machine aboard for a fitting still to be done (Framework 0.265.0: the bunk's sleep accelerator) is the fitting's, not the camp's.
        var forFittings = new HashSet<ThingDef>();
        if (Systems is { Usable: true } systems)
        {
            foreach (RepairWork repair in systems.Repairs.Pending)
            {
                if (repair.Kind != RepairKind.Fitting || repair.Options.Count == 0) continue;
                foreach ((ThingDef def, int _) in repair.Options[0]) forFittings.Add(def);
            }
        }
        foreach (Thing thing in cargo)
        {
            if (thing is MinifiedThing { InnerThing: { } inner } minified && inner.def.HasModExtension<PhobosCampGearExtension>() && !forFittings.Contains(inner.def)) gear.Add(minified);
        }
        return gear;
    }

    /// <summary>Whether there is anything to set out: a roof tent or awning fitted, or camp gear in the cargo. Read by the buttons every frame, so
    /// looked at most once a second.</summary>
    public bool HasCampGear
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now - gearTick >= PlanTicks || now < gearTick)
            {
                gearTick = now;
                hasGear = Fit.Any || CargoGear().Count > 0;
            }
            return hasGear;
        }
    }

    bool hasGear;
    int gearTick = -PlanTicks;

    // ---- The layout ----

    /// <summary>Everything one side would hold. Pieces are found a place on the map, so the plan is the camp as it would stand.</summary>
    internal sealed class Plan
    {
        public int side;
        public CampLayoutRule.Frame frame = null!;
        public readonly List<IntVec3> awning = new();
        public readonly List<IntVec3> awningRows = new();
        public readonly List<IntVec3> poles = new();
        public (IntVec3 centre, Rot4 rot, CellRect rect)? tent;
        public readonly List<(MinifiedThing gear, string slot, IntVec3 centre, Rot4 rot, CellRect rect)> gear = new();
        public readonly List<TentRoom> rooms = new();
        public int gearLeft;
        public string? refusal;

        public IEnumerable<IntVec3> PieceCells() =>
            (tent.HasValue ? tent.Value.rect.Cells : Enumerable.Empty<IntVec3>()).Concat(gear.SelectMany(g => g.rect.Cells)).Concat(poles)
                .Concat(rooms.SelectMany(r => r.rect.EdgeCells)).Concat(rooms.SelectMany(r => r.beds.SelectMany(b => b.rect.Cells)));
    }

    /// <summary>A closed tent of the plan, on the map: its rectangle with its walls, its flap, the cells inside left for gear, and its built-in beds.</summary>
    internal sealed class TentRoom
    {
        public string kind = "";
        public CellRect rect;
        public IntVec3 door;
        public IntVec3 doorInside = IntVec3.Invalid;
        public readonly HashSet<IntVec3> inside = new();
        public readonly List<(IntVec3 centre, Rot4 rot, CellRect rect)> beds = new();
    }

    CampLayoutRule.Frame FrameFor(int side)
    {
        CellRect rect = Vehicle.OccupiedRect();
        return new CampLayoutRule.Frame(rect.minX, rect.minZ, rect.maxX, rect.maxZ, Vehicle.Rotation.AsInt, side);
    }

    IntVec3 ToMap(CampLayoutRule.Frame frame, int x, int z)
    {
        (int mx, int mz) = frame.ToMap(x, z);
        return new IntVec3(mx, 0, mz);
    }

    CellRect ToMap(CampLayoutRule.Frame frame, int x0, int z0, int x1, int z1) => CellRect.FromLimits(ToMap(frame, x0, z0), ToMap(frame, x1, z1));

    /// <summary>The cell the game places a building from, for the footprint it should cover; invalid if no cell gives it.</summary>
    static IntVec3 CentreFor(CellRect rect, Rot4 rot, IntVec2 size) =>
        rect.Cells.FirstOrDefault(c => GenAdj.OccupiedRect(c, rot, size).Equals(rect), IntVec3.Invalid);

    /// <summary>Why a piece cannot stand on this cell, or null. People and grass are no bar: a bed goes down where someone stands. Nor is
    /// what lies under the floor, a pipe or a power conduit (Framework 0.270.1, <see cref="Phobos.Framework.Buildings.BuildOver"/>): only a
    /// building that stands on the cell blocks. The camp's pieces share this one check, so it does not know which piece comes; a piece
    /// that itself carried power on would replace a conduit under it, as the game's own building does, and none of the camp's does.</summary>
    string? CellRefusal(IntVec3 cell, Map map, HashSet<IntVec3> used)
    {
        if (!cell.InBounds(map)) return "PhobosSetOut_BlockedEdge".Translate().Resolve();
        if (used.Contains(cell)) return "PhobosSetOut_BlockedGround".Translate().Resolve();
        if (!cell.Standable(map) && cell.GetEdifice(map) == null) return "PhobosSetOut_BlockedGround".Translate().Resolve();
        foreach (Thing thing in cell.GetThingList(map))
        {
            if (thing is Building && !Phobos.Framework.Buildings.BuildOver.Blocks(thing, null)) continue;
            if (thing is Building or Blueprint or Frame) return "PhobosSetOut_BlockedBuilding".Translate(thing.LabelShort.Named("THING")).Resolve();
            if (thing.def.category == ThingCategory.Item) return "PhobosSetOut_BlockedItem".Translate(thing.LabelShort.Named("THING")).Resolve();
            if (thing is Plant { def.plant.IsTree: true }) return "PhobosSetOut_BlockedTree".Translate().Resolve();
            if (thing is VehiclePawn other && other != Vehicle) return "PhobosSetOut_BlockedBuilding".Translate(other.LabelShort.Named("THING")).Resolve();
        }
        return null;
    }

    /// <summary>Why the awning cannot go over this cell, or null: only rock, walls and other vehicles stop a roof of canvas.</summary>
    string? OverheadRefusal(IntVec3 cell, Map map)
    {
        if (!cell.InBounds(map)) return "PhobosSetOut_BlockedEdge".Translate().Resolve();
        if (cell.Impassable(map)) return "PhobosSetOut_BlockedGround".Translate().Resolve();
        foreach (Thing thing in cell.GetThingList(map))
        {
            if (thing is VehiclePawn other && other != Vehicle) return "PhobosSetOut_BlockedBuilding".Translate(other.LabelShort.Named("THING")).Resolve();
        }
        return null;
    }

    bool RectFree(CellRect rect, Map map, HashSet<IntVec3> used, out string? refusal)
    {
        foreach (IntVec3 cell in rect.Cells)
        {
            refusal = CellRefusal(cell, map, used);
            if (refusal != null) return false;
        }
        refusal = null;
        return true;
    }

    /// <summary>How wide the vehicle stands, across its facing, in cells.</summary>
    int WidthAcross()
    {
        CellRect rect = Vehicle.OccupiedRect();
        return Vehicle.Rotation.IsHorizontal ? rect.Height : rect.Width;
    }

    /// <summary>
    /// Places one closed tent of the plan: every cell of it must be free. Its walls and beds are marked used, the cells inside left for gear.
    /// Returns why not, or null.
    /// </summary>
    string? PlaceRoom(Plan plan, Map map, HashSet<IntVec3> used, string kind, CampLayoutRule.Room shape, (int x0, int z0, int x1, int z1)[]? beds)
    {
        var room = new TentRoom { kind = kind, rect = ToMap(plan.frame, shape.x0, shape.z0, shape.x1, shape.z1), door = ToMap(plan.frame, shape.doorX, shape.doorZ) };
        if (!RectFree(room.rect, map, used, out string? refusal)) return refusal;
        room.inside.UnionWith(room.rect.ContractedBy(1).Cells);
        foreach (IntVec3 beside in GenAdj.CardinalDirections)
        {
            if (room.inside.Contains(room.door + beside)) room.doorInside = room.door + beside;
        }
        used.UnionWith(room.rect.EdgeCells);
        if (beds != null)
        {
            Rot4 rot = new(plan.frame.ToMapRotation(CampLayoutRule.In));
            foreach ((int x0, int z0, int x1, int z1) in beds)
            {
                CellRect rect = ToMap(plan.frame, x0, z0, x1, z1);
                IntVec3 centre = CentreFor(rect, rot, VehicleCampDefOf.PhobosCamp_CamperBed.Size);
                if (!centre.IsValid) continue;
                room.beds.Add((centre, rot, rect));
                used.UnionWith(rect.Cells);
                room.inside.ExceptWith(rect.Cells);
            }
        }
        plan.rooms.Add(room);
        return null;
    }

    string RoomRefusal(string kind, string reason) =>
        "PhobosCamp_RoomNoRoom".Translate(Vehicle.LabelShort.Named("VEHICLE"), TentLabel(kind).Named("TENT"), reason.Named("REASON")).Resolve();

    static string TentLabel(string kind) => kind switch
    {
        AwningRoomAbility => "PhobosCamp_TentAwningRoom".Translate().Resolve(),
        RearTentAbility => "PhobosCamp_TentRear".Translate().Resolve(),
        _ => "PhobosCamp_TentCamper".Translate().Resolve(),
    };

    Plan PlanFor(int side, Map map, CampFit fit, List<MinifiedThing> gear)
    {
        bool tent = fit.tent, awning = fit.awning;
        var plan = new Plan { side = side, frame = FrameFor(side) };
        int length = plan.frame.length;
        var used = new HashSet<IntVec3>();
        bool tentHere = tent && CampLayoutRule.TentFits(length);
        if (tentHere)
        {
            CellRect rect = ToMap(plan.frame, 0, 0, CampLayoutRule.TentOut - 1, CampLayoutRule.TentAlong - 1);
            Rot4 rot = new(plan.frame.ToMapRotation(CampLayoutRule.In));
            IntVec3 centre = CentreFor(rect, rot, VehicleCampDefOf.PhobosCamp_RoofTent.Size);
            string? refusal = null;
            if (!centre.IsValid) refusal = "PhobosSetOut_BlockedGround".Translate().Resolve();
            else RectFree(rect, map, used, out refusal);
            if (refusal != null)
            {
                plan.refusal = "PhobosCamp_TentNoRoom".Translate(Vehicle.LabelShort.Named("VEHICLE"), refusal.Named("REASON")).Resolve();
                return plan;
            }
            plan.tent = (centre, rot, rect);
            used.UnionWith(rect.Cells);
        }
        // Closed tents (Framework 0.217.0): the fold-out camper or the walled awning beside the vehicle, the rear tent behind it.
        int sideRoomEnd = -1;
        if (fit.camper)
        {
            CampLayoutRule.Room shape = CampLayoutRule.Camper();
            if (PlaceRoom(plan, map, used, CamperAbility, shape, CampLayoutRule.CamperBeds()) is { } refused)
            {
                plan.refusal = RoomRefusal(CamperAbility, refused);
                return plan;
            }
            sideRoomEnd = shape.z1;
        }
        else if (fit.awningRoom)
        {
            CampLayoutRule.Room shape = CampLayoutRule.AwningRoom(length, tentHere);
            if (PlaceRoom(plan, map, used, AwningRoomAbility, shape, null) is { } refused)
            {
                plan.refusal = RoomRefusal(AwningRoomAbility, refused);
                return plan;
            }
            sideRoomEnd = shape.z1;
        }
        if (fit.rearTent && PlaceRoom(plan, map, used, RearTentAbility, CampLayoutRule.RearTent(WidthAcross()), null) is { } rearRefused)
        {
            plan.refusal = RoomRefusal(RearTentAbility, rearRefused);
            return plan;
        }
        // The awning runs the whole side, or what a closed tent beside the vehicle leaves of it; the side fly is a short awning at the rear.
        int coverFirst = System.Math.Max(0, sideRoomEnd + 1), coverLast = length - 1;
        bool cover = awning;
        if (!awning && fit.fly && sideRoomEnd < 0 && CampLayoutRule.FlyRows(length, tentHere) is { } flyRows)
        {
            (coverFirst, coverLast) = flyRows;
            cover = true;
        }
        if (cover && coverFirst <= coverLast)
        {
            for (int z = coverFirst; z <= coverLast; z++)
            {
                // The canvas is not drawn over the tent, whose own roof is there.
                if (!tentHere || z >= CampLayoutRule.TentAlong) plan.awningRows.Add(ToMap(plan.frame, 0, z));
                for (int x = 0; x < CampLayoutRule.AwningDepth; x++)
                {
                    IntVec3 cell = ToMap(plan.frame, x, z);
                    if (OverheadRefusal(cell, map) is { } refusal)
                    {
                        plan.refusal = "PhobosCamp_AwningNoRoom".Translate(Vehicle.LabelShort.Named("VEHICLE"), refusal.Named("REASON")).Resolve();
                        return plan;
                    }
                    plan.awning.Add(cell);
                }
            }
            foreach (int z in CampLayoutRule.PoleRowsBetween(System.Math.Max(coverFirst, tentHere ? CampLayoutRule.TentAlong : 0), coverLast))
            {
                IntVec3 cell = ToMap(plan.frame, CampLayoutRule.AwningDepth - 1, z);
                if (CellRefusal(cell, map, used) is { } refusal)
                {
                    plan.refusal = "PhobosCamp_AwningNoRoom".Translate(Vehicle.LabelShort.Named("VEHICLE"), refusal.Named("REASON")).Resolve();
                    return plan;
                }
                plan.poles.Add(cell);
                used.Add(cell);
            }
        }
        var counts = new Dictionary<ThingDef, int>();
        // Tables first and seats last (Framework 0.219.0), so a stool finds its table placed; the rest keep their order between.
        foreach (MinifiedThing minified in gear.OrderBy(g => GearOrder(g.InnerThing.def)).ToList())
        {
            ThingDef def = minified.InnerThing.def;
            counts.TryGetValue(def, out int index);
            counts[def] = index + 1;
            string slot = def.defName + "#" + index;
            if (PlaceGear(plan, map, used, def, slot) is { } spot) plan.gear.Add((minified, slot, spot.centre, spot.rot, spot.rect));
            else plan.gearLeft++;
        }
        return plan;
    }

    /// <summary>Where a piece comes in the camp's order: a table, then other gear (beds among it), then seats, then the beds' machines.</summary>
    static int GearOrder(ThingDef def) => def.surfaceType == SurfaceType.Eat ? 0
        : def.GetModExtension<PhobosCampGearExtension>() is { } gear ? (gear.besideBedHead ? 3 : gear.besideTable ? 2 : 1) : 1;

    /// <summary>
    /// A place against the head of a bed of the plan for a bed's machine (Framework 0.265.0, CM1): the roof tent, a camper's beds or a bed
    /// set out, one machine to a bed, on a free cell beside a sleeping place and facing it, as the game's facility rule asks.
    /// </summary>
    (IntVec3 centre, Rot4 rot, CellRect rect)? BesideBedHead(Plan plan, Map map, HashSet<IntVec3> used, ThingDef def)
    {
        if (def.Size.x != 1 || def.Size.z != 1) return null;
        var beds = new List<(ThingDef bed, IntVec3 centre, Rot4 rot, CellRect rect)>();
        if (plan.tent is { } tent) beds.Add((VehicleCampDefOf.PhobosCamp_RoofTent, tent.centre, tent.rot, tent.rect));
        ThingDef camperBed = Granted(CamperRoomyAbility) ? VehicleCampDefOf.PhobosCamp_CamperBedRoomy : VehicleCampDefOf.PhobosCamp_CamperBed;
        foreach (TentRoom room in plan.rooms)
        {
            foreach ((IntVec3 centre, Rot4 rot, CellRect rect) in room.beds) beds.Add((camperBed, centre, rot, rect));
        }
        foreach ((MinifiedThing gear, _, IntVec3 centre, Rot4 rot, CellRect rect) in plan.gear)
        {
            if (gear.InnerThing.def.IsBed) beds.Add((gear.InnerThing.def, centre, rot, rect));
        }
        foreach ((ThingDef bed, IntVec3 centre, Rot4 rot, CellRect rect) in beds)
        {
            // One machine to a bed: a bed already served by one in the plan is passed over.
            if (plan.gear.Any(g => g.gear.InnerThing.def.GetModExtension<PhobosCampGearExtension>() is { besideBedHead: true }
                && GenAdj.CardinalDirections.Any(step => rect.Contains(g.centre + step)))) continue;
            int slots = BedUtility.GetSleepingSlotsCount(bed.size);
            for (int i = 0; i < slots; i++)
            {
                IntVec3 slot = BedUtility.GetSleepingSlotPos(i, centre, rot, bed.size);
                foreach (IntVec3 step in GenAdj.CardinalDirections)
                {
                    IntVec3 cell = slot + step;
                    if (rect.Contains(cell) || !cell.InBounds(map) || plan.rooms.Any(room => room.doorInside == cell)) continue;
                    if (!RectFree(CellRect.SingleCell(cell), map, used, out _)) continue;
                    used.Add(cell);
                    return (cell, Rot4.FromIntVec3(slot - cell), CellRect.SingleCell(cell));
                }
            }
        }
        return null;
    }

    /// <summary>The most seats a camp sets beside one table (the owner's choice, 22 Nov 2026: up to four).</summary>
    const int SeatsPerTable = 4;

    /// <summary>
    /// Whether a piece standing here leaves the cell its user works from free (Framework 0.219.0: the kitchen box's cook), and marks it taken.
    /// A piece with no such cell always may.
    /// </summary>
    bool WorkSpotFree(Plan plan, Map map, HashSet<IntVec3> used, ThingDef def, IntVec3 centre, Rot4 rot)
    {
        if (!def.hasInteractionCell) return true;
        IntVec3 spot = ThingUtility.InteractionCellWhenAt(def, centre, rot, map);
        if (!spot.InBounds(map) || used.Contains(spot) || CellRefusal(spot, map, used) != null) return false;
        if (plan.rooms.Any(room => room.rect.EdgeCells.Contains(spot))) return false;
        used.Add(spot);
        return true;
    }

    /// <summary>A place for a seat beside a table of the plan, facing it: no more than <see cref="SeatsPerTable"/> to a table.</summary>
    (IntVec3 centre, Rot4 rot, CellRect rect)? BesideTable(Plan plan, Map map, HashSet<IntVec3> used, ThingDef def)
    {
        if (def.Size.x != 1 || def.Size.z != 1) return null;
        foreach ((MinifiedThing table, _, _, _, CellRect tableRect) in plan.gear.Where(g => g.gear.InnerThing.def.surfaceType == SurfaceType.Eat).ToList())
        {
            int seated = plan.gear.Count(g => g.gear.InnerThing.def.GetModExtension<PhobosCampGearExtension>() is { besideTable: true }
                && g.rect.Cells.Any(cell => GenAdj.CardinalDirections.Any(step => tableRect.Contains(cell + step))));
            if (seated >= SeatsPerTable) continue;
            foreach (IntVec3 cell in tableRect.AdjacentCellsCardinal)
            {
                if (plan.rooms.Any(room => room.doorInside == cell)) continue;
                CellRect rect = CellRect.SingleCell(cell);
                if (!RectFree(rect, map, used, out _)) continue;
                IntVec3 towards = GenAdj.CardinalDirections.First(step => tableRect.Contains(cell + step));
                used.Add(cell);
                return (cell, Rot4.FromIntVec3(towards), rect);
            }
        }
        return null;
    }

    /// <summary>A place for one piece of gear: where it stood last time if that is free, else the first free slot, head towards the vehicle.</summary>
    (IntVec3 centre, Rot4 rot, CellRect rect)? PlaceGear(Plan plan, Map map, HashSet<IntVec3> used, ThingDef def, string slot)
    {
        int remembered = spotSlots.IndexOf(slot);
        if (remembered >= 0)
        {
            IntVec3 centre = ToMap(plan.frame, spotCells[remembered].x, spotCells[remembered].z);
            Rot4 rot = new(plan.frame.ToMapRotation(spotDirections[remembered]));
            CellRect rect = GenAdj.OccupiedRect(centre, rot, def.Size);
            if (RectFree(rect, map, used, out _) && WorkSpotFree(plan, map, used, def, centre, rot))
            {
                used.UnionWith(rect.Cells);
                return (centre, rot, rect);
            }
        }
        // A seat goes beside a table (Framework 0.219.0).
        if (def.GetModExtension<PhobosCampGearExtension>() is { besideTable: true } && BesideTable(plan, map, used, def) is { } seat) return seat;
        // A bed's machine goes against a bed's head, or stays in the cargo (Framework 0.265.0): anywhere else it would serve nobody.
        if (def.GetModExtension<PhobosCampGearExtension>() is { besideBedHead: true }) return BesideBedHead(plan, map, used, def);
        Rot4 inward = new(plan.frame.ToMapRotation(CampLayoutRule.In));
        // Inside a closed tent first (Framework 0.217.0): out of the weather, and where a heater's warmth is. The cell inside the flap is kept clear.
        foreach (TentRoom room in plan.rooms)
        {
            foreach (IntVec3 cell in room.inside)
            {
                CellRect rect = GenAdj.OccupiedRect(cell, inward, def.Size);
                if (rect.Contains(room.doorInside) || !rect.Cells.All(room.inside.Contains) || !RectFree(rect, map, used, out _)) continue;
                if (!WorkSpotFree(plan, map, used, def, cell, inward)) continue;
                used.UnionWith(rect.Cells);
                return (cell, inward, rect);
            }
        }
        foreach ((int x, int z) in CampLayoutRule.Slots(plan.frame.length, def.Size.x, def.Size.z, Rules.campReachCells))
        {
            CellRect rect = ToMap(plan.frame, x, z, x + def.Size.z - 1, z + def.Size.x - 1);
            IntVec3 centre = CentreFor(rect, inward, def.Size);
            if (!centre.IsValid || !RectFree(rect, map, used, out _) || !WorkSpotFree(plan, map, used, def, centre, inward)) continue;
            used.UnionWith(rect.Cells);
            return (centre, inward, rect);
        }
        return null;
    }

    /// <summary>The camp as it would stand now: the side the player wants, else the other. Its refusal says why neither will do.</summary>
    Plan MakePlan()
    {
        Map map = Vehicle.Map;
        CampFit fit = Fit;
        List<MinifiedThing> gear = CargoGear();
        Plan first = PlanFor(preferredSide, map, fit, gear);
        if (first.refusal == null) return first;
        Plan second = PlanFor(-preferredSide, map, fit, gear);
        return second.refusal == null ? second : first;
    }

    // The button and its preview read the plan every frame they show, so it is worked out at most once a second (buttons read caches). Setting
    // up works it out again for itself before anything is placed.
    const int PlanTicks = 60;
    Plan? cachedPlan;
    int planTick = -PlanTicks;

    internal Plan? CurrentPlan
    {
        get
        {
            if (!Vehicle.Spawned || IsPitched) return null;
            int now = Find.TickManager.TicksGame;
            if (cachedPlan != null && now - planTick < PlanTicks && now >= planTick) return cachedPlan;
            planTick = now;
            return cachedPlan = MakePlan();
        }
    }

    void Forget() => cachedPlan = null;

    // ---- Refusals ----

    /// <summary>Why the camp cannot be set up now, or null.</summary>
    public string? SetUpRefusal()
    {
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        if (!Vehicle.Spawned) return "PhobosCamp_NotHere".Translate(name).Resolve();
        if (IsPitched) return "PhobosCamp_AlreadyUp".Translate(name).Resolve();
        if (!VehicleMotion.AtRest(Vehicle)) return "PhobosCamp_Moving".Translate(name).Resolve();
        if (Hitches.Towing(Vehicle) is { } towedBy) return "PhobosTrailer_SetUpWhileTowed".Translate(name, towedBy.Vehicle.LabelShort.Named("TRACTOR")).Resolve();
        if (!HasCampGear) return "PhobosCamp_NothingToSetOut".Translate(name).Resolve();
        return CurrentPlan?.refusal;
    }

    /// <summary>Why the camp cannot be packed now, or null: a piece in use waits for whoever is using it.</summary>
    public string? PackUpRefusal()
    {
        if (!IsPitched) return "PhobosCamp_NotUp".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        foreach (Thing piece in placed)
        {
            if (!piece.Spawned) continue;
            if (piece is Building_Bed { CurOccupants: var sleepers } && sleepers.Any() || piece.Map.reservationManager.IsReservedByAnyoneOf(piece, Faction.OfPlayer))
            {
                return "PhobosCamp_PieceInUse".Translate(piece.LabelShort.Named("PIECE"), Vehicle.LabelShort.Named("VEHICLE")).Resolve();
            }
        }
        return null;
    }

    /// <summary>What it tells a driver who tries to take it away with its camp out, or null.</summary>
    public string? HoldRefusal => IsPitched ? "PhobosCamp_HoldsVehicle".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve()
        : DeckTentOccupied ? "PhobosDeckTent_HoldsVehicle".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve() : null;

    /// <summary>Someone is in the tent on its deck: it does not drive off with them (Framework 0.217.0).</summary>
    bool DeckTentOccupied => VehicleCabins.Of(Vehicle) is { Props.deckTent: true, Cabin: { } inside } && inside.mapPawns.AllPawnsSpawnedCount > 0;

    public override AcceptanceReport CanMove(FloatMenuContext context) => HoldRefusal is { } held ? held : base.CanMove(context);

    // ---- Orders: a colonist does the work ----

    /// <summary>The work the waiting order takes, at construction speed: each piece's own (authored).</summary>
    public float Work
    {
        get
        {
            PhobosVehicleRulesDef rules = Rules;
            float work = 0f;
            if (order == CampOrder.SetUp)
            {
                CampFit fit = Fit;
                if (fit.tent) work += rules.campTentWork;
                if (fit.awning || fit.fly) work += rules.campAwningWork;
                work += fit.Rooms * rules.campRoomWork;
                work += CargoGear().Sum(g => GearWork(g.InnerThing.def));
            }
            else
            {
                if (placed.Any(p => p.def == VehicleCampDefOf.PhobosCamp_RoofTent)) work += rules.campTentWork;
                if (poles.Count > 0) work += rules.campAwningWork;
                // Each closed room, as setting up counts them (Framework 0.292.0; it counted one however many stood). The walls do not say
                // which room they belong to, so the fittings that made them do.
                if (tentWalls.Count > 0) work += Mathf.Max(1, Fit.Rooms) * rules.campRoomWork;
                work += placed.Where(p => p.def != VehicleCampDefOf.PhobosCamp_RoofTent && !IsCamperBed(p.def)).Sum(p => GearWork(p.def));
            }
            return Mathf.Max(work, 1f);
        }
    }

    static float GearWork(ThingDef def) => def.GetModExtension<PhobosCampGearExtension>()?.work ?? new PhobosCampGearExtension().work;

    /// <summary>Asks a colonist to set the camp up (<paramref name="on"/>) or pack it. Says what it did, or why not.</summary>
    public void OrderCamp(bool on)
    {
        string? refusal = on ? SetUpRefusal() : PackUpRefusal();
        if (refusal != null)
        {
            Messages.Message(refusal, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        order = on ? CampOrder.SetUp : CampOrder.PackUp;
        CampOrders.Note(this, true);
        Messages.Message((on ? "PhobosCamp_SetUpOrdered" : "PhobosCamp_PackUpOrdered").Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            Vehicle, MessageTypeDefOf.SilentInput, historical: false);
    }

    public void CancelOrder()
    {
        if (order == CampOrder.None) return;
        PhobosResumableVehicleWork.ForgetOrder(Vehicle, VehicleCampDefOf.PhobosVehicleSystems_CampWork, order.ToString());
        order = CampOrder.None;
        CampOrders.Note(this, false);
        Messages.Message("PhobosCamp_OrderCancelled".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle, MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>Why a colonist cannot do the waiting order now, or null: read before the job starts and again when the work is done.</summary>
    public string? OrderRefusal() => order switch
    {
        CampOrder.SetUp => SetUpRefusal(),
        CampOrder.PackUp => PackUpRefusal(),
        _ => "PhobosCamp_NoOrder".Translate().Resolve(),
    };

    /// <summary>A colonist has finished the work: the camp goes up or comes down now, if it still may.</summary>
    public void WorkDone()
    {
        CampOrder done = order;
        order = CampOrder.None;
        CampOrders.Note(this, false);
        if (done == CampOrder.None) return;
        Forget();
        if ((done == CampOrder.SetUp ? SetUpRefusal() : PackUpRefusal()) is { } refusal)
        {
            Messages.Message(refusal, Vehicle, MessageTypeDefOf.RejectInput);
            return;
        }
        if (done == CampOrder.SetUp) Pitch(MakePlan(), fromCargo: true);
        else Strike(leaving: false);
    }

    // ---- Pitching and striking ----

    /// <summary>
    /// The roof tent or camper bed to pitch: the one held aboard; else one left behind standing here, unoccupied, picked up again; else a new
    /// one, unless one left behind still stands somewhere (fault-read 25 Nov 2026, C6: it was made anew from nothing). Null: none to pitch.
    /// </summary>
    Thing? PieceFor(ThingDef def, Map map)
    {
        if (Held.FirstOrDefault(t => t.def == def) is { } held)
        {
            Held.Remove(held);
            return held;
        }
        leftBehind.RemoveAll(t => t == null || t.Destroyed);
        foreach (Thing standing in leftBehind)
        {
            if (standing.def != def || !standing.Spawned || standing.Map != map) continue;
            if (standing is Building_Bed { CurOccupants: var sleeping } && sleeping.Any()) continue;
            leftBehind.Remove(standing);
            standing.DeSpawn();
            return standing;
        }
        if (leftBehind.Any(t => t.def == def)) return null;
        return ThingMaker.MakeThing(def);
    }

    void Pitch(Plan plan, bool fromCargo)
    {
        if (plan.refusal != null || IsPitched) return;
        Map map = Vehicle.Map;
        Faction? faction = Vehicle.Faction;
        pitchedSide = plan.side;
        LooksChanged();
        // The tent first: its own canvas roof over its bed.
        if (plan.tent is { } tent && PieceFor(VehicleCampDefOf.PhobosCamp_RoofTent, map) is { } thing)
        {
            if (thing.Faction != faction) thing.SetFaction(faction);
            Thing spawned = GenSpawn.Spawn(thing, tent.centre, map, tent.rot, WipeMode.VanishOrMoveAside);
            if (spawned is Building_PhobosRoofTent roofTent) CanvasRoofs.Lay(map, tent.rect.Cells, roofTent.roof);
            placed.Add(spawned);
            placedSlots.Add(TentSlot);
        }
        // The awning: its canvas roof, and poles that hold the list of it and draw it.
        if (plan.poles.Count > 0)
        {
            var roof = new List<IntVec3>();
            CanvasRoofs.Lay(map, plan.awning, roof);
            foreach (IntVec3 cell in plan.poles)
            {
                var pole = (Building_PhobosAwningPole)ThingMaker.MakeThing(VehicleCampDefOf.PhobosCamp_AwningPole);
                pole.SetFaction(faction);
                pole.roof = new List<IntVec3>(roof);
                pole.outRotation = plan.frame.outRotation;
                if (poles.Count == 0) pole.canvasRows = new List<IntVec3>(plan.awningRows);
                poles.Add(GenSpawn.Spawn(pole, cell, map, WipeMode.VanishOrMoveAside));
            }
        }
        // The closed tents: canvas walls and a flap round each, a canvas roof over it, and the camper's own beds inside.
        foreach (TentRoom room in plan.rooms)
        {
            var roof = new List<IntVec3>();
            CanvasRoofs.Lay(map, room.rect.Cells, roof);
            foreach (IntVec3 cell in room.rect.EdgeCells)
            {
                Thing wall = ThingMaker.MakeThing(cell == room.door ? VehicleCampDefOf.Phobos_CanvasDoor : VehicleCampDefOf.Phobos_CanvasWall);
                wall.SetFaction(faction);
                if (wall is Building_PhobosCanvasWall canvas) canvas.roof = roof;
                else if (wall is Building_PhobosCanvasDoor flap) flap.roof = roof;
                tentWalls.Add(GenSpawn.Spawn(wall, cell, map, WipeMode.VanishOrMoveAside));
            }
            // The roomy camper's beds are its own (Framework 0.235.0); a held bed of the other camper's, after the fitting was changed, goes.
            ThingDef bedDef = Granted(CamperRoomyAbility) ? VehicleCampDefOf.PhobosCamp_CamperBedRoomy : VehicleCampDefOf.PhobosCamp_CamperBed;
            foreach (Thing other in Held.Where(t => IsCamperBed(t.def) && t.def != bedDef).ToList())
            {
                Held.Remove(other);
                other.Destroy();
            }
            foreach ((IntVec3 centre, Rot4 rot, _) in room.beds)
            {
                if (PieceFor(bedDef, map) is not { } bed) continue;
                if (bed.Faction != faction) bed.SetFaction(faction);
                placed.Add(GenSpawn.Spawn(bed, centre, map, rot, WipeMode.VanishOrMoveAside));
                placedSlots.Add(CamperBedSlot);
            }
            if (Seen.Wants("vehicles.camp-tent", Vehicle, room.kind)) Seen.Note("vehicles.camp-tent", Vehicle, room.inside.Count + " cells inside, " + room.beds.Count + " beds", room.kind);
        }
        if (plan.poles.Count > 0 && !AwningFitted && Seen.Wants("vehicles.camp-fly", Vehicle)) Seen.Note("vehicles.camp-fly", Vehicle, plan.awning.Count + " roofed");
        // The gear: out of the cargo, or new for a camp pitched at another faction's base.
        foreach ((MinifiedThing minified, string slot, IntVec3 centre, Rot4 rot, _) in plan.gear)
        {
            Thing? inner = TakeFromCargo(minified);
            if (inner == null) continue;
            if (inner.Faction != faction && inner.def.CanHaveFaction) inner.SetFaction(faction);
            placed.Add(GenSpawn.Spawn(inner, centre, map, rot, WipeMode.VanishOrMoveAside));
            placedSlots.Add(slot);
        }
        Forget();
        // The lines its pieces draw on are laid beneath the camp now (Framework 0.219.0), not at the vehicle's next look.
        Hitches.LookAtPipes(Vehicle);
        if (!fromCargo) return;
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        string message = "PhobosCamp_SetUp".Translate(name).Resolve();
        if (plan.gearLeft > 0) message += " " + "PhobosCamp_GearLeftPacked".Translate(plan.gearLeft.Named("COUNT")).Resolve();
        Messages.Message(message, Vehicle, MessageTypeDefOf.SilentInput, historical: false);
        VehicleStory.Of(Vehicle, VehicleStoryDefOf.PhobosLog_Camped);
        if (Seen.Wants("vehicles.camp-set-up", Vehicle))
        {
            Seen.Note("vehicles.camp-set-up", Vehicle, (plan.tent.HasValue ? "tent, " : "") + plan.poles.Count + " poles, " + plan.awning.Count + " roofed, " + plan.gear.Count + " gear, "
                + plan.gearLeft + " left packed");
        }
        // A camper trailer's own camp (Framework 0.216.0): noted apart, so its row is not passed by a truck's camp.
        if (LoadoutSelector.IsCampDeck(Vehicle.VehicleDef) && Seen.Wants("trailers.camper-camp", Vehicle))
        {
            Seen.Note("trailers.camper-camp", Vehicle, (plan.tent.HasValue ? "tent, " : "") + plan.poles.Count + " poles, " + plan.gear.Count + " gear");
        }
        // A tank trailer's, the kitchen's or the shower trailer's camp, from its side rail (Framework 0.217.0).
        else if (LoadoutSelector.IsCampSide(Vehicle.VehicleDef) && Seen.Wants("trailers.side-rail-camp", Vehicle))
        {
            Seen.Note("trailers.side-rail-camp", Vehicle, plan.poles.Count + " poles, " + plan.gear.Count + " gear");
        }
    }

    /// <summary>Takes a packed piece out of the cargo and out of its crate, ready to stand.</summary>
    Thing? TakeFromCargo(MinifiedThing minified)
    {
        if (minified.holdingOwner != null)
        {
            MinifiedThing one = minified.stackCount > 1 ? (MinifiedThing)minified.SplitOff(1) : minified;
            one.holdingOwner?.Remove(one);
            minified = one;
        }
        Thing? inner = minified.InnerThing;
        if (inner == null) return null;
        minified.InnerThing = null;
        if (!minified.Destroyed) minified.Destroy();
        return inner;
    }

    /// <summary>Packs the camp: the tent back to its mount, gear rolled into the cargo where each stood remembered, the awning struck. A piece the
    /// player has taken away is left as theirs. <paramref name="leaving"/>: the vehicle is leaving the map, so the work is not waited for.</summary>
    void Strike(bool leaving)
    {
        if (!IsPitched) return;
        CampLayoutRule.Frame frame = FrameFor(pitchedSide);
        Map? map = Vehicle.MapHeld ?? placed.Concat(poles).FirstOrDefault(t => t.Spawned)?.Map;
        int packed = 0, left = 0;
        for (int index = 0; index < placed.Count; index++)
        {
            Thing piece = placed[index];
            string slot = index < placedSlots.Count ? placedSlots[index] : "";
            if (piece.Destroyed) continue;
            if (!piece.Spawned || piece.Map != map)
            {
                left++;
                continue;
            }
            if (piece.def == VehicleCampDefOf.PhobosCamp_RoofTent || IsCamperBed(piece.def))
            {
                // A camper's bed in use stays where it is, if the vehicle must go without it.
                if (leaving && piece is Building_Bed { CurOccupants: var sleeping } && sleeping.Any())
                {
                    leftBehind.Add(piece);
                    left++;
                    continue;
                }
                piece.DeSpawn();
                // Its kit came back when the tent was taken off its mount: a tent struck with none fitted goes nowhere.
                if (piece.def == VehicleCampDefOf.PhobosCamp_RoofTent ? TentFitted : Granted(CamperAbility)) Held.TryAdd(piece);
                else piece.Destroy();
                packed++;
                continue;
            }
            // A bed someone sleeps in stays, if the vehicle must go without it.
            if (leaving && piece is Building_Bed bed && bed.CurOccupants.Any())
            {
                left++;
                continue;
            }
            Remember(frame, slot, piece);
            MinifiedThing minified = piece.MakeMinified();
            if (minified == null || !(Vehicle.inventory?.innerContainer.TryAdd(minified) ?? false))
            {
                if (minified != null && map != null) GenPlace.TryPlaceThing(minified, piece.PositionHeld, map, ThingPlaceMode.Near);
                left++;
                continue;
            }
            packed++;
        }
        placed.Clear();
        placedSlots.Clear();
        foreach (Thing pole in poles)
        {
            if (!pole.Destroyed) pole.Destroy();
        }
        poles.Clear();
        // The closed tents' walls and flaps: the first to go takes the canvas roof off.
        foreach (Thing wall in tentWalls)
        {
            if (!wall.Destroyed) wall.Destroy();
        }
        tentWalls.Clear();
        Forget();
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        string message = (leaving ? "PhobosCamp_PackedLeaving" : "PhobosCamp_PackedUp").Translate(name).Resolve();
        if (left > 0) message += " " + "PhobosCamp_PiecesLeft".Translate(left.Named("COUNT")).Resolve();
        if (Vehicle.Faction == Faction.OfPlayer) Messages.Message(message, new LookTargets(Vehicle), MessageTypeDefOf.SilentInput, historical: false);
        string variant = leaving ? "leaving" : "by hand";
        if (Seen.Wants("vehicles.camp-packed", Vehicle, variant)) Seen.Note("vehicles.camp-packed", Vehicle, packed + " packed, " + left + " left", variant);
    }

    void Remember(CampLayoutRule.Frame frame, string slot, Thing piece)
    {
        if (slot.NullOrEmpty() || slot == TentSlot || slot == CamperBedSlot) return;
        (int x, int z) = frame.FromMap(piece.Position.x, piece.Position.z);
        int direction = frame.FromMapRotation(piece.Rotation.AsInt);
        int index = spotSlots.IndexOf(slot);
        if (index < 0)
        {
            spotSlots.Add(slot);
            spotCells.Add(new IntVec3(x, 0, z));
            spotDirections.Add(direction);
        }
        else
        {
            spotCells[index] = new IntVec3(x, 0, z);
            spotDirections[index] = direction;
        }
    }

    /// <summary>Forgets every remembered spot: the next camp is laid out afresh.</summary>
    void ForgetSpots()
    {
        spotSlots.Clear();
        spotCells.Clear();
        spotDirections.Clear();
        Forget();
    }

    // ---- Another faction's camp at its own base ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (order != CampOrder.None) CampOrders.Note(this, true);
        BunkSleepers.Note(this, null, bunkSleeper);
        foreach (Pawn sleeper in tentSleepers) TentSleepers.Note(this, sleeper, true);
        if (asleep) StartTicking();
        if (!respawningAfterLoad && Vehicle.Faction is { } faction && faction != Faction.OfPlayer && Vehicle.Map?.Parent is Settlement { Faction: var owner } && owner == faction)
        {
            campAtBase = true;
            StartTicking();
        }
    }

    public override void CompTick()
    {
        base.CompTick();
        if (campAtBase)
        {
            campAtBase = false;
            PitchAtBase();
        }
        if (asleep) TickSleeper();
        if (!campAtBase && !asleep) StopTicking();
    }

    /// <summary>
    /// By chance, a base's vehicle stands with its camp out: its awning and roof tent if it carries them, and a few swags of its faction's (the
    /// record's "other factions' vehicles"), placed once as plain things. Nothing runs afterwards; a player who takes the vehicle packs them.
    /// </summary>
    void PitchAtBase()
    {
        CampFit fit = Fit;
        if (!Vehicle.Spawned || IsPitched || !fit.Any || !Rand.Chance(Rules.campAtBaseChance)) return;
        Map map = Vehicle.Map;
        var gear = new List<MinifiedThing>();
        int swags = Rules.campAtBaseSwags.RandomInRange;
        for (int index = 0; index < swags; index++)
        {
            Thing swag = ThingMaker.MakeThing(VehicleCampDefOf.PhobosCamp_Swag, GenStuff.DefaultStuffFor(VehicleCampDefOf.PhobosCamp_Swag));
            gear.Add(swag.MakeMinified());
        }
        preferredSide = Rand.Bool ? CampLayoutRule.Left : CampLayoutRule.Right;
        Plan plan = PlanFor(preferredSide, map, fit, gear);
        if (plan.refusal != null) plan = PlanFor(-preferredSide, map, fit, gear);
        if (plan.refusal != null)
        {
            foreach (MinifiedThing unused in gear) unused.Destroy();
            return;
        }
        Pitch(plan, fromCargo: false);
        foreach (MinifiedThing unused in gear.Where(g => !g.Destroyed)) unused.Destroy();
        if (Seen.Wants("vehicles.camp-at-base", Vehicle)) Seen.Note("vehicles.camp-at-base", Vehicle, Vehicle.Faction?.Name + ": " + placed.Count + " pieces, " + poles.Count + " poles");
    }

    // ---- Leaving, lost ----

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        CampOrders.Note(this, false);
        order = CampOrder.None;
        campAtBase = false;
        // A sleeper aboard when it leaves rides on as a passenger: on the road the caravan's own beds (the bunk among them) take over.
        asleep = false;
        // Framework 0.958.3: the mode she is really destroyed in. Taken apart, the mode heard here is "vanish", and the camp was struck into a
        // vehicle about to be gone.
        mode = VehicleAccess.ModeOf(Vehicle, mode);
        if (IsPitched)
        {
            if (mode is DestroyMode.KillFinalize or DestroyMode.Deconstruct or DestroyMode.FailConstruction or DestroyMode.Cancel)
            {
                // Lost: the camp stays as ordinary things; the packed tent went with the roof it was mounted on.
                placed.Clear();
                placedSlots.Clear();
                poles.Clear();
                tentWalls.Clear();
            }
            else
            {
                // Leaving the map (a caravan, a flight): what can be packed goes with it.
                Strike(leaving: true);
            }
        }
        base.PostDeSpawn(map, mode);
    }

    // ---- Buttons ----

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Vehicle.Faction != Faction.OfPlayer || !Vehicle.Spawned) yield break;
        if (BunkFitted) yield return BunkSleeperGizmo().In(BarFamilyDefOf.PhobosBar_Camp, "camp.bunk");
        if (DeckTentFitted && VehicleCabins.Enabled && Vehicle.Spawned && Vehicle.Faction == Faction.OfPlayer) yield return TentSleepersGizmo().In(BarFamilyDefOf.PhobosBar_Camp, "camp.tent");
        if (order != CampOrder.None)
        {
            yield return new Command_Action
            {
                defaultLabel = (order == CampOrder.SetUp ? "PhobosCamp_GizmoCancelSetUp" : "PhobosCamp_GizmoCancelPackUp").Translate().Resolve(),
                defaultDesc = "PhobosCamp_GizmoCancelDesc".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
                icon = SystemIcons.For("UI/Designators/Cancel"),
                action = CancelOrder,
            };
            yield break;
        }
        if (IsPitched)
        {
            var pack = new Command_Action
            {
                defaultLabel = "PhobosCamp_GizmoPackUp".Translate().Resolve(),
                defaultDesc = "PhobosCamp_GizmoPackUpDesc".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
                icon = SystemIcons.For(Icons + "PackUpCamp"),
                action = () => OrderCamp(false),
            };
            if (PackUpRefusal() is { } refused) pack.Disable(refused);
            yield return pack;
            yield break;
        }
        if (!HasCampGear) yield break;
        var setUp = new Command_PhobosCampPreview(this)
        {
            defaultLabel = "PhobosCamp_GizmoSetUp".Translate().Resolve(),
            defaultDesc = "PhobosCamp_GizmoSetUpDesc".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            icon = SystemIcons.For(Icons + "SetUpCamp"),
            action = () => OrderCamp(true),
        };
        if (SetUpRefusal() is { } refusal) setUp.Disable(refusal);
        yield return setUp;
        bool left = preferredSide == CampLayoutRule.Left;
        yield return new Command_Action
        {
            defaultLabel = (left ? "PhobosCamp_GizmoSideLeft" : "PhobosCamp_GizmoSideRight").Translate().Resolve(),
            defaultDesc = "PhobosCamp_GizmoSideDesc".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            icon = SystemIcons.For(left ? "UI/Widgets/RotLeft" : "UI/Widgets/RotRight"),
            action = () =>
            {
                preferredSide = -preferredSide;
                Forget();
                LooksChanged();
            },
        }.In(BarFamilyDefOf.PhobosBar_Camp, "camp.side");
        if (spotSlots.Count > 0)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosCamp_GizmoForget".Translate().Resolve(),
                defaultDesc = "PhobosCamp_GizmoForgetDesc".Translate().Resolve(),
                icon = SystemIcons.For("UI/Buttons/Dev/Reload"),
                action = () =>
                {
                    ForgetSpots();
                    Messages.Message("PhobosCamp_SpotsForgotten".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), Vehicle, MessageTypeDefOf.SilentInput, historical: false);
                },
            }.In(BarFamilyDefOf.PhobosBar_Camp, "camp.forget");
        }
    }

    /// <summary>Draws the camp's layout on the map: what the set-up button would do.</summary>
    internal void DrawPreview()
    {
        Plan? plan = CurrentPlan;
        if (plan == null || plan.refusal != null) return;
        if (plan.awning.Count > 0) GenDraw.DrawFieldEdges(plan.awning, new Color(0.85f, 0.78f, 0.55f));
        List<IntVec3> pieces = plan.PieceCells().ToList();
        if (pieces.Count > 0) GenDraw.DrawFieldEdges(pieces, Color.white);
    }

    public override string? CompInspectStringExtra()
    {
        if (KitGuard.Resting(GuardKey)) return KitGuard.FallbackText;
        try
        {
            return order switch
            {
                CampOrder.SetUp => "PhobosCamp_InspectSetUpWaiting".Translate().Resolve(),
                CampOrder.PackUp => "PhobosCamp_InspectPackUpWaiting".Translate().Resolve(),
                _ => IsPitched ? "PhobosCamp_InspectPitched".Translate().Resolve() : null,
            };
        }
        catch (System.Exception e) { KitGuard.Report(GuardKey, e); return null; }
    }

    const string GuardKey = "A vehicle's camp line";

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref held, "PhobosCamp_Held", this);
        Scribe_Collections.Look(ref placed, "PhobosCamp_Placed", LookMode.Reference);
        Scribe_Collections.Look(ref placedSlots, "PhobosCamp_PlacedSlots", LookMode.Value);
        Scribe_Collections.Look(ref leftBehind, "PhobosCamp_LeftBehind", LookMode.Reference);
        Scribe_Collections.Look(ref poles, "PhobosCamp_Poles", LookMode.Reference);
        Scribe_Collections.Look(ref tentWalls, "PhobosCamp_TentWalls", LookMode.Reference);
        Scribe_Values.Look(ref preferredSide, "PhobosCamp_Side", CampLayoutRule.Left);
        Scribe_Values.Look(ref pitchedSide, "PhobosCamp_PitchedSide", CampLayoutRule.Left);
        Scribe_Values.Look(ref order, "PhobosCamp_Order", CampOrder.None);
        Scribe_Collections.Look(ref spotSlots, "PhobosCamp_SpotSlots", LookMode.Value);
        Scribe_Collections.Look(ref spotCells, "PhobosCamp_SpotCells", LookMode.Value);
        Scribe_Collections.Look(ref spotDirections, "PhobosCamp_SpotDirections", LookMode.Value);
        Scribe_References.Look(ref bunkSleeper, "PhobosCamp_BunkSleeper");
        Scribe_Collections.Look(ref tentSleepers, "PhobosCamp_TentSleepers", LookMode.Reference);
        Scribe_Values.Look(ref asleep, "PhobosCamp_Asleep");
        Scribe_Values.Look(ref asleepSince, "PhobosCamp_AsleepSince");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            placed ??= new List<Thing>();
            placedSlots ??= new List<string>();
            leftBehind ??= new List<Thing>();
            leftBehind.RemoveAll(t => t == null);
            poles ??= new List<Thing>();
            spotSlots ??= new List<string>();
            spotCells ??= new List<IntVec3>();
            spotDirections ??= new List<int>();
            // A reference lost with its thing leaves a hole: keep the slots in step with the pieces.
            for (int index = placed.Count - 1; index >= 0; index--)
            {
                if (placed[index] != null) continue;
                placed.RemoveAt(index);
                if (index < placedSlots.Count) placedSlots.RemoveAt(index);
            }
            poles.RemoveAll(t => t == null);
            tentSleepers ??= new List<Pawn>();
            tentSleepers.RemoveAll(p => p == null);
            tentWalls ??= new List<Thing>();
            tentWalls.RemoveAll(t => t == null);
            if (spotCells.Count != spotSlots.Count || spotDirections.Count != spotSlots.Count) ForgetSpots();
        }
    }
}

/// <summary>What a colonist has been asked to do at a vehicle's camp. Saved by name: append only.</summary>
public enum CampOrder
{
    None,
    SetUp,
    PackUp,
}

/// <summary>The set-up button, which shows the camp's layout on the map while the pointer is over it (the record's Y3: "previewed first").</summary>
public class Command_PhobosCampPreview : Command_Action
{
    readonly CompPhobosCamp camp;

    public Command_PhobosCampPreview(CompPhobosCamp camp) => this.camp = camp;

    public override void GizmoUpdateOnMouseover()
    {
        base.GizmoUpdateOnMouseover();
        camp.DrawPreview();
    }
}
