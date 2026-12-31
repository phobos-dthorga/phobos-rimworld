using Phobos.Framework.Debug;
using Phobos.Framework.Dispatches;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Skills;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;
using Phobos.Framework.WorldMap;

namespace Phobos.VehicleSystems;

/// <summary>
/// On every vehicle caravan (added to Vehicle Framework's VehicleCaravan world object by an XML patch): says in the caravan's inspect
/// text why a vehicle of it will not move, and offers the caravan jump-start when one needs it (docs/development/vehicle-world-map-design.md).
/// Presentation only: the rules are the comp's and JumpStarts'.
/// </summary>
public class WorldObjectComp_PhobosVehicleCaravan : WorldObjectComp
{
    VehicleCaravan? Caravan => parent as VehicleCaravan;

    /// <summary>The towed, slung or carried vehicles somebody rides in (Framework 0.898.1, <see cref="HeldRiders"/>), found again whenever
    /// Vehicle Framework lists the convoy's people. Never saved.</summary>
    internal List<VehiclePawn>? Ridden;

    /// <summary>One of those riders and how full they were at the last look, for the test list. Never saved.</summary>
    internal Pawn? FoodOf;
    internal float FoodWas;

    /// <summary>Whether the convoy runs its engines while it stands (Framework 0.397.0); <see cref="CaravanIdling"/> decides and sets it. Saved.</summary>
    public bool RunEngines;

    /// <summary>With nobody aboard, it switched them on itself (Framework 0.404.0, <see cref="CaravanIdling.KeepReady"/>). Saved.</summary>
    public bool RunBySelf;

    /// <summary>How long it has run them at this halt because its route waits on something but its battery. Saved.</summary>
    public int BlockedTicks;

    /// <summary>Until when the player's own call to the town it stands at is held (Framework 0.404.0, <see cref="TownCalls"/>); -1 with none. Saved.</summary>
    public int CallUntil = -1;

    /// <summary>That call; asked again at the next look after a load. Never saved.</summary>
    internal Phobos.Framework.Trade.RemoteTradeAsk? Call;

    /// <summary>How many bought things that did not fit the player has been told of. Never saved.</summary>
    internal int CallLeftTold;

    /// <summary>With nobody aboard, it was sent on its way by the player's order, given by radio (Framework 0.407.0, <see cref="RoadOrders"/>). Saved.</summary>
    public bool SentByRadio;

    /// <summary>Ordered somewhere, it stands still now, its route kept: nobody has told it yet, nobody is at its controls, or it cannot go. Saved.</summary>
    public bool Standing;

    /// <summary>It stands still for want of an operator, and the player was told. Saved.</summary>
    public bool HeldForLink;

    /// <summary>It carries out its standing order for a lost link (turning back, or carrying on) until it arrives. Saved.</summary>
    public bool GoesAlone;

    /// <summary>Since when it has had no operator, or -1. Saved.</summary>
    public int LostSince = -1;

    /// <summary>Where it was when it was sent: where it turns back to, if it is set to. Saved.</summary>
    public RimWorld.Planet.PlanetTile SentFrom = RimWorld.Planet.PlanetTile.Invalid;

    /// <summary>The order waiting for someone on a radio, and why it waits; asked again at the next look after a load. Never saved.</summary>
    internal RoadOrder? Order;
    internal string? OrderWhy;

    /// <summary>An order was just given: looked at from the next tick. Never saved.</summary>
    internal bool LookSoon;

    /// <summary>Lying at anchor off a coast (SB11, <see cref="Anchorage"/>): where she let go, and the town whose bay it is. Saved.</summary>
    public bool Anchored;
    public RimWorld.Planet.PlanetTile AnchorTile = RimWorld.Planet.PlanetTile.Invalid;
    public Settlement? AnchorBay;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref SentByRadio, "PhobosCaravan_SentByRadio");
        Scribe_Values.Look(ref Standing, "PhobosCaravan_Standing");
        Scribe_Values.Look(ref HeldForLink, "PhobosCaravan_HeldForLink");
        Scribe_Values.Look(ref LostSince, "PhobosCaravan_LostSince", -1);
        Scribe_Values.Look(ref GoesAlone, "PhobosCaravan_GoesAlone");
        Scribe_Values.Look(ref SentFrom, "PhobosCaravan_SentFrom", RimWorld.Planet.PlanetTile.Invalid);
        Scribe_Values.Look(ref RunEngines, "PhobosCaravan_RunEngines");
        Scribe_Values.Look(ref RunBySelf, "PhobosCaravan_RunBySelf");
        Scribe_Values.Look(ref BlockedTicks, "PhobosCaravan_BlockedTicks");
        Scribe_Values.Look(ref CallUntil, "PhobosCaravan_CallUntil", -1);
        Scribe_Values.Look(ref Anchored, "PhobosCaravan_Anchored");
        Scribe_Values.Look(ref AnchorTile, "PhobosCaravan_AnchorTile", RimWorld.Planet.PlanetTile.Invalid);
        Scribe_References.Look(ref AnchorBay, "PhobosCaravan_AnchorBay");
    }

    static IEnumerable<CompPhobosVehicleSystems> Comps(VehicleCaravan caravan) =>
        caravan.VehiclesListForReading.Select(v => v.GetComp<CompPhobosVehicleSystems>()).Where(c => c != null && c.Usable)!;

    public override string? CompInspectStringExtra()
    {
        // Guarded: the game asks for this every frame while the thing is selected (KitGuard).
        if (KitGuard.Resting(GuardKey)) return KitGuard.FallbackText;
        try { return InspectLine(); }
        catch (System.Exception e) { KitGuard.Report(GuardKey, e); return null; }
    }

    const string GuardKey = "A vehicle caravan's line";

    string? InspectLine()
    {
        VehicleCaravan? caravan = Caravan;
        if (caravan == null) return null;
        var lines = new List<string>();
        // How long the fuel aboard lasts on the move (Framework 0.85.0); its reach is drawn on the globe while the caravan is selected.
        if (caravan.Faction == Faction.OfPlayer && VehicleRange.BudgetTicks(caravan, out _, out bool cargo) is float budget)
        {
            // Framework 0.137.0: with the fuel in the cargo of every vehicle refuelling from it.
            lines.Add((cargo ? "PhobosVehicleSystems_CaravanRangeWithCargo" : "PhobosVehicleSystems_CaravanRange")
                .Translate(((int)budget).ToStringTicksToPeriod().Named("TIME")).Resolve());
        }
        // Framework 0.188.0 (EM16): when the snow comes or goes where the convoy is, and where it is going.
        if (caravan.Faction == Faction.OfPlayer)
        {
            if (Phobos.Framework.WorldMap.WorldSeasons.ForecastLine(caravan.Tile) is { } here)
            {
                lines.Add(here);
                Seen.Note("vehicles.snow-forecast");
            }
            RimWorld.Planet.PlanetTile goal = caravan.vehiclePather?.Destination ?? RimWorld.Planet.PlanetTile.Invalid;
            if (goal.Valid && goal != caravan.Tile && Phobos.Framework.WorldMap.WorldSeasons.ForecastLine(goal) is { } there) lines.Add(there);
            // Framework 0.317.0 (EM30, EM34): the running survey and the water bore, each on its own line.
            lines.AddRange(RoadWork.InspectLines(caravan));
            // Framework 0.456.0: the people another faction sent, at work on it.
            if (DispatchVisits.On(caravan)?.RoadLine is { } helping) lines.Add(helping);
        }
        // Framework 0.407.0: waiting for its order by radio, or driving by one.
        if (RoadOrders.InspectLine(this) is { } order) lines.Add(order);
        // SB11: lying at anchor off a coast, and the way ashore.
        if (Anchorage.Line(this) is { } anchored) lines.Add(anchored);
        // Framework 0.397.0: running its engines at a halt.
        if (RunEngines) lines.Add((RunBySelf ? "PhobosVehicleSystems_CaravanRunEnginesSelfLine" : "PhobosVehicleSystems_CaravanRunEnginesLine").Translate().Resolve());
        foreach (CompPhobosVehicleSystems comp in Comps(caravan))
        {
            if (comp.MoveRefusal != null)
            {
                lines.Add("PhobosVehicleSystems_CaravanRefusal".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), comp.MoveRefusal.Named("REASON")).Resolve());
            }
        }
        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    /// <summary>A repair done at a halt, with supplies from the vehicle's cargo. All at once: an authored simplification, as the caravan
    /// jump-start is. Presentation only: the repair is the comp's.</summary>
    static Gizmo? RepairGizmo(VehicleCaravan caravan, CompPhobosVehicleSystems comp)
    {
        if (comp.Repairs.Pending.Count == 0) return null;
        RepairWork? ready = comp.Repairs.Ready;
        RepairWork shown = ready ?? comp.Repairs.Pending[0];
        var command = new Command_Action
        {
            defaultLabel = "PhobosVehicleSystems_CaravanRepair".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            defaultDesc = shown.Label.CapitalizeFirst(),
            icon = SystemIcons.For("Phobos/VehicleSystems/CaravanRepair"),
        };
        // The best mechanic aboard: some work needs a minimum skill.
        Pawn? mechanic = CaravanHands.Best(caravan, SkillDefOf.Construction, p => !p.WorkTagIsDisabled(WorkTags.Constructing));
        if (VehicleMotion.Moving(caravan)) command.Disable("PhobosVehicleSystems_CaravanRepairMoving".Translate().Resolve());
        else if (mechanic == null) command.Disable("PhobosVehicleSystems_CaravanRepairNoMechanic".Translate().Resolve());
        else if (comp.Repairs.ReadyFor(mechanic) == null) command.Disable(ready == null ? comp.Repairs.NeedsLine(shown)
            : "PhobosVehicleSystems_FitNeedsSkill".Translate(ready.MinSkill.Named("SKILL")).CapitalizeFirst().Resolve());
        // Framework 0.330.0: a mechanic below the repair's skill may be talked through it from elsewhere (the Radio Framework's advice).
        SkillLift? lift = mechanic != null && ready != null && !FittingRule.SkilledEnough(SkillLifts.OwnLevel(mechanic, SkillDefOf.Construction), ready.MinSkill)
            ? SkillLifts.Best(mechanic, SkillDefOf.Construction, SkillActs.VehicleRepair) : null;
        if (lift != null && !command.Disabled) command.defaultDesc += "\n\n" + lift.Reason;
        command.action = () =>
        {
            if (mechanic != null && comp.Repairs.CompleteReady(mechanic) && lift != null)
                SkillLifts.Used(mechanic, SkillDefOf.Construction, SkillActs.VehicleRepair, lift);
        };
        return command;
    }

    // The reach's edge on the globe is drawn by WorldComponent_PhobosCaravanReach: Vehicle Framework's caravan never runs its comps'
    // selection overlays, so a PostDrawExtraSelectionOverlays here was never called.

    public override IEnumerable<Gizmo> GetGizmos()
    {
        VehicleCaravan? caravan = Caravan;
        if (caravan == null || caravan.Faction != Faction.OfPlayer) yield break;
        foreach (CompPhobosVehicleSystems comp in Comps(caravan).ToList())
        {
            Gizmo? gizmo = JumpStarts.CaravanGizmo(caravan, comp);
            if (gizmo != null) yield return gizmo;
            Gizmo? repair = RepairGizmo(caravan, comp);
            if (repair != null) yield return repair.In(BarFamilyDefOf.PhobosBar_Workshop, "convoy.repair");
            // Framework 0.137.0: refuel from the cargo on the way (owner, 18 Nov 2026).
            Gizmo? refuel = CargoRefuel.Toggle(comp.Vehicle, comp);
            if (refuel != null) yield return refuel.In(BarFamilyDefOf.PhobosBar_Switches, "convoy.refuel");
        }
        // Framework 0.397.0: run the engines at a halt, for the air brakes and the hydraulics.
        Gizmo? runEngines = CaravanIdling.Toggle(caravan);
        if (runEngines != null) yield return runEngines.In(BarFamilyDefOf.PhobosBar_Switches, "convoy.engines");
        // Framework 0.404.0: the radio at a friendly town (docs/development/town-help-by-radio.md).
        foreach (Gizmo call in TownCalls.Gizmos(caravan)) yield return call;
        if (TownHelp.Gizmo(caravan) is { } help) yield return help.In(BarFamilyDefOf.PhobosBar_Business, "town.help");
        // Framework 0.199.0: lay a depot here, swap with one, refuel from one (docs/development/vehicle-depots.md).
        foreach (Gizmo depot in DepotGizmos.For(caravan)) yield return depot;
        // Framework 0.587.0: leave the boats safely on a shore (working boats, WB17).
        foreach (Gizmo ashore in AshoreGizmos.For(caravan)) yield return ashore;
        // SB11: lie at anchor off a coast, and weigh anchor.
        foreach (Gizmo anchor in AnchorGizmos.For(caravan, this)) yield return anchor;
    }

    /// <summary>Framework 0.137.0: the player's caravans top their tanks up from their cargo, at the rare interval, staggered by caravan.</summary>
    public override void CompTick()
    {
        // Framework 0.898.1 (LL18): whoever rides in a towed, slung or carried vehicle lives on, as in any other seat of the convoy.
        if (Ridden is { Count: > 0 } ridden) HeldRiders.TickSeats(ridden);
        bool rare = (Find.TickManager.TicksGame + parent.ID) % GenTicks.TickRareInterval == 0;
        if ((!rare && !LookSoon) || Caravan is not { } caravan) return;
        // Framework 0.407.0: the player's order to a convoy with nobody aboard, at once and at each look.
        LookSoon = false;
        if (caravan.Faction == Faction.OfPlayer) RoadOrders.Look(caravan, this);
        if (!rare) return;
        HeldRiders.LookAt(caravan, this);
        using (PhobosTiming.Measure("caravan refuel from cargo")) CargoRefuel.Tick(caravan);
        // Framework 0.397.0: a convoy that ran its engines at a halt lets the switch go once it moves.
        if (RunEngines) CaravanIdling.Look(caravan);
        // Framework 0.404.0: with nobody aboard, it keeps its battery up by itself.
        if (caravan.Faction == Faction.OfPlayer) CaravanIdling.KeepReady(caravan, this);
        if (CallUntil >= 0) TownCalls.Look(caravan, this);
        // SB11: under way again, she has weighed anchor.
        if (Anchored) Anchorage.Look(caravan, this);
    }
}

/// <summary>
/// Keeps an aircraft's systems going while it flies on the world map (Framework 0.119.1; the owner's report of 17 Nov 2026: "in aircraft,
/// things like the cab heater are not working"). Vehicle Framework's flight holds the aircraft without ticking it (its
/// ShouldTickContents is false, and the game ticks a world object's contents only when asked), so nothing of ours ran from take-off to
/// landing: the cab stayed at its take-off temperature, the generator charged nothing, a lost generator's battery clock never ran, and
/// the whole flight was caught up afterwards as hours parked. This comp, added to Vehicle Framework's AerialVehicle by patch, gives the
/// player's aircraft the same look a parked vehicle gets, at the same interval. Other factions' aircraft in flight stay as they were:
/// nothing of theirs evolves off a map. No Harmony; saves nothing.
/// </summary>
public class WorldObjectComp_PhobosFlightSystems : WorldObjectComp
{
    /// <summary>The player's aircraft and its systems, found once (the flight holds one vehicle for its life). Derived, never saved.</summary>
    CompPhobosVehicleSystems? Systems()
    {
        if (parent is not AerialVehicleInFlight { Vehicle: { } vehicle } || vehicle.Faction != Faction.OfPlayer) return null;
        if (cachedFor != vehicle)
        {
            cachedFor = vehicle;
            cached = vehicle.GetComp<CompPhobosVehicleSystems>();
        }
        return cached is { Usable: true } ? cached : null;
    }

    VehiclePawn? cachedFor;
    CompPhobosVehicleSystems? cached;

    /// <summary>The sites this flight has met, and the tile it was over at the last look (Framework 0.460.0, EnemySkies).</summary>
    List<SkyContact>? skyContacts;
    PlanetTile skyFrom = PlanetTile.Invalid;

    /// <summary>The side whose town the flight took off from, which knows it (Framework 0.704.0), or null: set at the first look after take-off.</summary>
    Faction? skyClearedBy;

    /// <summary>The fuel that counts as none at the rate it burns now (<see cref="WorldGlide.Tick"/>). Derived, never saved.</summary>
    float dryBelow = float.NaN;

    /// <summary>The fewest engines it was seen running with in this flight, below 0 before the first look (Framework 0.982.0; not saved).</summary>
    int fewestEngines = -1;

    /// <summary>What it does in this flight to keep its fuel from freezing (Framework 0.988.0, <see cref="ColdFuel"/>), or null: it never came near.</summary>
    ColdFlight? cold;

    internal ColdFlight? Cold
    {
        get => cold;
        set => cold = value;
    }

    /// <summary>The journey it was on when its last engine stopped (Framework 0.989.0, <see cref="HeldJourneys"/>), or null.</summary>
    HeldJourney? journey;

    internal HeldJourney? Journey
    {
        get => journey;
        set => journey = value;
    }

    /// <summary>The sites and the other aircraft whose radars the warning receiver hears now (slice 23 of the 6 Dec 2026 round, FDP3): each is told once, until it is out of hearing again.</summary>
    List<int>? heardSites, heardAboard;

    /// <summary>The way it had left to fly at the last look, for the turns it made since (Framework 0.1059.0). Not saved: one look after a load goes straight.</summary>
    readonly List<PlanetTile> wayLeft = new();

    /// <summary>Whoever aboard can read the ground looks at what passed beneath, by the turns it made and not across them.</summary>
    void LookDown(AerialVehicleInFlight flight, VehiclePawn vehicle, PlanetTile here)
    {
        bool first = !skyFrom.Valid;
        PlanetTile from = first ? here : skyFrom;
        if (!first)
            foreach (PlanetTile turn in SurveyFlights.Turned(wayLeft, flight.flightPath))
            {
                if (turn.Valid && WorldPlaces.SameLayer(from, turn)) GroundSurveys.FlownOver(from, turn, flight, vehicle.AllPawnsAboard, first: false);
                from = turn;
            }
        GroundSurveys.FlownOver(from, here, flight, vehicle.AllPawnsAboard, first);
        wayLeft.Clear();
        if (flight.flightPath is { } path)
            foreach (FlightNode node in path.Path) wayLeft.Add(node.Tile);
    }

    void LookAtSkies()
    {
        if (parent is not AerialVehicleInFlight { Flying: true, Vehicle: { } vehicle } flight || vehicle.Faction != Faction.OfPlayer)
        {
            skyFrom = PlanetTile.Invalid;
            return;
        }
        PlanetTile here = FlightPlace.TileUnder(flight);
        // Framework 0.911.0: whoever aboard can read the ground looks at what passes beneath, where a mod keeps surveys.
        if (GroundSurveys.Kept) LookDown(flight, vehicle, here);
        if (!skyFrom.Valid)
        {
            skyFrom = here;
            skyClearedBy = Find.WorldObjects.SettlementAt(here)?.Faction is { IsPlayer: false } town ? town : null;
        }
        if (EnemySkies.On)
            using (PhobosTiming.Measure("aircraft enemy skies")) EnemySkies.Look(flight, vehicle, skyFrom, skyContacts ??= new List<SkyContact>(), skyClearedBy);
        using (PhobosTiming.Measure("aircraft warning receiver")) WarningReceiver.Look(flight, vehicle, heardSites ??= new List<int>(), heardAboard ??= new List<int>());
        skyFrom = here;
    }

    /// <summary>How plainly it shows to a radar now, where that is worth a line (Framework 0.931.0; <see cref="AircraftSignature"/>), and its sensors
    /// (0.939.0; <see cref="AircraftSensors"/>).</summary>
    public override string? CompInspectStringExtra()
    {
        if (Systems() is not { } systems) return null;
        string? shows = AircraftSensors.WithSignature(systems.Vehicle);
        // Framework 0.979.0 (AM2): gliding, where it makes for and how high it still is, first. Framework 0.988.0 (AM5): else how it keeps its fuel from freezing.
        // Framework 0.989.0 (AM7): and what its stopped engines wait for.
        if (parent is not AerialVehicleInFlight flight) return shows;
        string? first = WorldGlide.Inspect(flight) ?? ColdFuel.Inspect(flight, systems), relight = systems.Relights.Inspect(flight);
        return new[] { first, relight, shows }.Where(static line => !line.NullOrEmpty()).ToLineList() is { Length: > 0 } lines ? lines : null;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref skyContacts, "PhobosFlight_SkyContacts", LookMode.Deep);
        Scribe_Collections.Look(ref heardSites, "PhobosFlight_HeardSites", LookMode.Value);
        Scribe_Collections.Look(ref heardAboard, "PhobosFlight_HeardAboard", LookMode.Value);
        Scribe_Values.Look(ref skyFrom, "PhobosFlight_SkyFrom", PlanetTile.Invalid);
        Scribe_References.Look(ref skyClearedBy, "PhobosFlight_SkyClearedBy");
        Scribe_Deep.Look(ref cold, "PhobosFlight_Cold");
        Scribe_Deep.Look(ref journey, "PhobosFlight_Journey");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) skyContacts?.RemoveAll(static c => c == null);
    }

    public override void CompTick()
    {
        // Slice 23 of the 6 Dec 2026 round (FDP3): the warning receiver listens whenever there is anything to hear, the enemy skies' shots only with their setting.
        if ((EnemySkies.On || WarningReceiver.On) && (Find.TickManager.TicksGame + parent.ID) % EnemySkies.LookTicks == 0) LookAtSkies();
        // Framework 0.139.0: an aircraft down on its journey to refuel is watched every tick, so it lifts off on time (one field read
        // and a reference check for every other flight).
        if (Systems() is { LandedRefuelUntil: > 0 } holding && parent is AerialVehicleInFlight held)
            CargoRefuel.HoldTick(held, holding.Vehicle, holding);
        // Framework 0.979.0 (AM1): one about to run dry begins to glide on its last drops.
        if (parent is AerialVehicleInFlight { Vehicle: not null, Flying: true } aloft && Systems() is { } engines) WorldGlide.Tick(aloft, engines, ref dryBelow);
        if ((Find.TickManager.TicksGame + parent.ID) % GenTicks.TickRareInterval != 0) return;
        if (parent is not AerialVehicleInFlight flight || Systems() is not { } comp) return;
        // Framework 0.181.0 (EM25): a flight is a journey for the logbook, as a convoy's is.
        VehicleTrips.Look(comp);
        // A stop for fuel: down on the ground, the systems run as for a vehicle standing still.
        if (!flight.Flying && comp.LandedRefuelUntil <= 0) return;
        using (PhobosTiming.Measure("vehicle rare tick / in flight")) comp.UpdateNow();
        // Framework 0.979.0 (AM1; Framework 0.360.0 and the vehicle standard, batch 3, before it): with every engine out it glides, and nothing else re-routes it.
        bool gliding = flight.Flying && WorldGlide.Look(flight, comp);
        // Framework 0.982.0 (AM3): with fewer engines than it had, it calls Pan-Pan.
        if (flight.Flying && !gliding) AircraftDistress.Look(flight, comp, ref fewestEngines);
        if (!gliding) dryBelow = comp.Vehicle.CompFueledTravel is { } fuel ? WorldGlide.LastDropsOf(comp.Vehicle, fuel) : float.NaN;
        // UA4 (Framework 0.545.0): a round flown with nobody aboard keeps its leg while its orders reach it.
        if (flight.Flying && !gliding) comp.Vehicle.GetComp<CompPhobosRound>()?.LinkLook(flight);
        if (flight.Flying) Seen.Note("aircraft.systems-run-in-flight", comp.Vehicle);
        if (flight.Flying && Seen.On) comp.Vehicle.GetComp<CompPhobosDispensers>()?.NoteSizeInFlight();
        // Avionics A4: judged once it is down on a map (RoughLandings).
        if (flight.Flying) comp.ArrivingFromWorld = true;
        if (gliding) return;
        // Framework 0.989.0 (AM8): with more engines running since, it may take up its journey.
        if (flight.Flying && journey != null) HeldJourneys.Look(flight, comp);
        using (PhobosTiming.Measure("aircraft refuel from cargo")) CargoRefuel.FlightLook(flight, comp.Vehicle, comp);
        // Framework 0.142.0: an engine lost on the way is noticed, and the leg judged again where the aircraft is.
        if (flight.Flying)
        {
            using (PhobosTiming.Measure("aircraft cruising height")) CruiseHeight.FlightLook(flight, comp.Vehicle);
            // Framework 0.988.0 (AM5): near freezing, it flies lower or faster. Ending a hold may end the flight.
            using (PhobosTiming.Measure("aircraft cold fuel")) if (ColdFuel.Look(flight, comp, ref cold)) return;
            // Framework 0.357.0 (EW7): an aircraft holding station keeps its ring and turns for home on fuel.
            HoldStation.Look(flight, comp.Vehicle);
        }
    }

    /// <summary>Framework 0.139.0: the refuel-from-cargo switch on an aircraft in flight. Presentation only.</summary>
    public override IEnumerable<Gizmo> GetGizmos()
    {
        if (Systems() is not { } comp) yield break;
        Gizmo? refuel = CargoRefuel.AircraftToggle(comp.Vehicle, comp);
        if (refuel != null) yield return refuel.In(BarFamilyDefOf.PhobosBar_Switches, "flight.refuel");
        // Framework 0.357.0 (EW7): hold station over a tile, and end the hold.
        if (parent is AerialVehicleInFlight flight)
        {
            // Framework 0.979.0 (AM1): gliding, where it sets down may be chosen; what needs an engine is greyed.
            if (WorldGlide.Of(flight) != null) yield return WorldGlideControls.Point(flight);
            foreach (Gizmo gizmo in WorldGlideControls.Greyed(flight, HoldStation.Gizmos(flight, comp.Vehicle))) yield return gizmo;
            // Framework 0.892.0 (AO1): come home, and fly a mission.
            foreach (Gizmo gizmo in WorldGlideControls.Greyed(flight, AircraftOrderGizmos.OnWorld(flight, comp.Vehicle))) yield return gizmo;
        }
    }
}
