using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// An aircraft marks a target for the artillery (Radio 0.601.0; docs/development/potemkinvillager-updates-2026-12-29.md, "PV5 as a behaviour"): any aircraft of the
/// player's in the air over a map, with a night sight, a full weapon sight or a targeting camera, somebody aboard who neither flies her nor fires a gun, and a
/// radio that reaches the guns. She keeps the target marked, laying the mark anew before it goes out, until the player tells her to stop.
/// <para>The guns are whatever artillery mod registered itself (<see cref="ArtilleryMarks"/>; Combat Extended's tie-in does). With none, nothing here is offered.
/// What she needs is <see cref="AirSpotRule"/>'s to say.</para>
/// <para>What the link is (RT4 of docs/development/radio-ties-with-other-mods.md): on the guns' own map a station of ours, or anybody there with a hand-held radio; for
/// guns on another map, the way there between tiles, through any repeater, or her HF set.</para>
/// <para>Not saved, as where her camera is kept is not: the player's order of the moment. Cost: nothing while no aircraft marks and none is selected. Then one look a
/// second for each that marks, and its guns and link worked out once every <see cref="KeepTicks"/> ticks.</para>
/// </summary>
public static class AirSpotting
{
    const int LookTicks = 60, KeepTicks = 250;
    const float TicksASecond = GenTicks.TicksPerRealSecond;

    /// <summary>One aircraft's order: what to keep marked, and how that goes.</summary>
    sealed class Order
    {
        public LocalTargetInfo target;
        /// <summary>When the sight was last brought onto it: put forward while she cannot see it, so she lays it anew.</summary>
        public int laidAt;
        public Thing? mark;
        public int markedAt;
        public string marker = "";
        public SpotWhy why;

        public bool Stands => mark is { Destroyed: false };
    }

    /// <summary>The guns that can fire here, and how her radio reaches them.</summary>
    readonly record struct Route(bool Guns, SpotLink Link);

    static readonly Dictionary<VehiclePawn, Order> orders = new();
    static readonly List<VehiclePawn> looking = new();
    static readonly PerGame game = new(static () => orders.Clear());
    static readonly TickCache<VehiclePawn, Route> routes = new(KeepTicks, 64);
    static int lastTick = -1;

    // ---- What she has ----

    /// <summary>
    /// Whether this aircraft is offered the order at all. Hidden for the shared rule's strong reasons (phobos-modkit rules/designs.md, "What is possible stays in view"):
    /// no artillery mod in the game, somebody else's aircraft, or gear she does not carry; the upgrades window shows what a night sight would give.
    /// </summary>
    static bool Offered(VehiclePawn vehicle) =>
        ArtilleryMarks.Current != null && vehicle is { Spawned: true, Faction.IsPlayer: true } && AirCombat.Systems(vehicle)?.Props.loadout?.kind == "Aircraft"
        && (AirCombat.CarriesFigure(vehicle, AirCombat.NightSightQuantity) || AirCombat.CarriesFigure(vehicle, AirCombat.SightFullQuantity)
            || AircraftSensors.First(vehicle, SensorKind.Camera) != null);

    static SpotReady StateOf(VehiclePawn vehicle)
    {
        var state = new SpotReady
        {
            airborne = OnMapFlight.Airborne(vehicle),
            weaponSight = AirCombat.Works(vehicle, AirCombat.SightFullQuantity),
            nightSight = AirCombat.Works(vehicle, AirCombat.NightSightQuantity),
            camera = AircraftSensors.Working(vehicle, SensorKind.Camera) != null,
        };
        state.free = Marker(vehicle, out state.aboard) != null;
        // The radio is asked last, and only of an aircraft that could mark if it reached.
        if (AirSpotRule.Ready(state) == SpotWhy.NoGuns) (state.guns, state.link) = routes.Get(vehicle, WorkOut);
        return state;
    }

    /// <summary>Who marks: of everybody aboard who neither flies her nor has a gun on a target, the best shot.</summary>
    static Pawn? Marker(VehiclePawn vehicle, out bool aboard)
    {
        aboard = false;
        Pawn? best = null;
        float bestAim = float.MinValue;
        foreach (VehicleRoleHandler seat in vehicle.handlers)
        {
            if (seat.role == null || seat.thingOwner == null) continue;
            int able = 0;
            foreach (Pawn pawn in seat.thingOwner)
                if (Able(pawn)) able++;
            if (able == 0) continue;
            aboard = true;
            bool flies = (seat.role.HandlingTypes & HandlingType.Movement) != 0;
            if (AirSpotRule.Free(able, flies, seat.role.SlotsToOperate, Firing(vehicle, seat.role)) <= 0) continue;
            foreach (Pawn pawn in seat.thingOwner)
            {
                if (!Able(pawn) || ArtilleryMarks.Current!.Aim(pawn) is var aim && aim <= bestAim) continue;
                (best, bestAim) = (pawn, aim);
            }
        }
        return best;
    }

    static bool Able(Pawn pawn) => pawn is { Dead: false, Downed: false, IsColonist: true } && !pawn.DevelopmentalStage.Baby() && pawn.Awake()
        && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Sight) && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);

    /// <summary>Whether a gun this seat works has a target now.</summary>
    static bool Firing(VehiclePawn vehicle, VehicleRole role)
    {
        if ((role.HandlingTypes & HandlingType.Turret) == 0 || role.TurretIds is not { } ids || vehicle.CompVehicleTurrets?.Turrets is not { } turrets) return false;
        foreach (VehicleTurret turret in turrets)
            if (turret.targetInfo.IsValid && (ids.Contains(turret.key) || !turret.groupKey.NullOrEmpty() && ids.Contains(turret.groupKey))) return true;
        return false;
    }

    // ---- The link to the guns ----

    static Route WorkOut(VehiclePawn vehicle)
    {
        IArtilleryMarks artillery = ArtilleryMarks.Current!;
        Map map = vehicle.Map;
        bool guns = false;
        SpotLink best = SpotLink.NoRadio;
        string how = "";
        if (artillery.Reaches(map, map.Tile))
        {
            guns = true;
            best = Here(vehicle, out how);
        }
        foreach (Map other in Find.Maps)
        {
            if (AirSpotRule.Carries(best)) break;
            if (other == map || !map.Tile.Valid || !WorldPlaces.PlayersPlace(other) || !artillery.Reaches(other, map.Tile)) continue;
            guns = true;
            SpotLink link = Far(vehicle, other, out string way);
            if (link > best) (best, how) = (link, way);
        }
        if (AirSpotRule.Carries(best) && Seen.Wants("radio.air-spot-link", vehicle, how)) Seen.Note("radio.air-spot-link", vehicle, best.ToString(), how);
        return new Route(guns, best);
    }

    /// <summary>To guns on this map: a station of ours, as the aircraft's own radio reading has it; else anybody here with a hand-held who hears her.</summary>
    static SpotLink Here(VehiclePawn vehicle, out string how)
    {
        how = "station";
        SpotLink station = VehicleComms.LinkOf(vehicle) switch
        {
            CommsLink.InTouch => SpotLink.InTouch,
            CommsLink.Faint => SpotLink.Faint,
            CommsLink.Jammed => SpotLink.Jammed,
            CommsLink.OutOfTouch => SpotLink.OutOfTouch,
            _ => SpotLink.NoRadio,
        };
        if (AirSpotRule.Carries(station) || !VehicleVoice.Any(vehicle)) return station;
        how = "hand-held";
        RadioNet net = RadioNet.For(vehicle.Map);
        RadioRulesDef rules = RadioRulesDef.Current;
        double best = double.NegativeInfinity;
        foreach (Pawn pawn in vehicle.Map.mapPawns.FreeColonistsSpawned)
        {
            if (PawnHandhelds.First(pawn) is not { } handheld) continue;
            RadioEndpoint theirs = RadioEndpoint.BuiltIn(handheld.parent, pawn.Position, handheld);
            foreach (CompRadio radio in VehicleVoice.Of(vehicle))
                if (LinkBudgetService.Evaluate(vehicle.Map, RadioEndpoint.BuiltIn(vehicle, vehicle.Position, radio), theirs, net.Noise, rules,
                    RadioMod.Settings.metresPerCell) is { } link) best = Math.Max(best, link.MarginDb);
        }
        // Nobody with a radio hears her either: what kept the station from hearing is still the reason.
        return best >= rules.workableDb ? SpotLink.InTouch : best >= rules.marginalDb ? SpotLink.Faint : station == SpotLink.NoRadio ? SpotLink.OutOfTouch : station;
    }

    /// <summary>To guns on another map: by voice through any repeater to a station there, else by HF where that is the home it reaches.</summary>
    static SpotLink Far(VehiclePawn vehicle, Map guns, out string how)
    {
        how = "world";
        Map map = vehicle.Map;
        double metres = RelayNode.SiteOf(map.Tile) + (FlightRegistry.Get(vehicle)?.HeightMetresNow ?? 0f);
        List<RelayNode> starts = VehicleVoice.Of(vehicle)
            .Select(radio => new RelayNode(VehicleVoice.EndOf(vehicle, radio), map.Tile, vehicle.LabelShort, vehicle, SiteMetres: metres, Airborne: true)).ToList();
        double? margin = starts.Count > 0 ? ConvoyReachSource.ChainHome(starts, guns, (vehicle, guns))?.MarginDb : null;
        if (margin == null && VehicleHf.HomeThrough(vehicle) is { } byHf && byHf.Home == guns) (margin, how) = (byHf.MarginDb, "hf");
        return margin is { } spare ? spare >= RadioRulesDef.Current.workableDb ? SpotLink.InTouch : SpotLink.Faint
            : starts.Count > 0 || VehicleHf.Carries(vehicle) ? SpotLink.OutOfTouch : SpotLink.NoRadio;
    }

    // ---- The place ----

    /// <summary>What sees this target from the aircraft now, or why nothing does.</summary>
    static (SpotSight Sight, SpotWhy Why) Look(VehiclePawn vehicle, LocalTargetInfo target, in SpotReady state)
    {
        IntVec3 cell = target.Cell;
        Map map = vehicle.Map;
        if (!cell.InBounds(map)) return (SpotSight.None, SpotWhy.TooFar);
        CompPhobosFlight? flight = FlightRegistry.Get(vehicle);
        double dx = (flight?.Pose.X ?? vehicle.DrawPos.x) - cell.x - 0.5, dz = (flight?.Pose.Z ?? vehicle.DrawPos.z) - cell.z - 0.5;
        StrikeUnseen hidden = StrikeSight.HiddenBy(map, cell);
        var place = new SpotPlace
        {
            cells = Math.Sqrt(dx * dx + dz * dz), roof = cell.Roofed(map), smoke = hidden == StrikeUnseen.Smoke, weather = hidden == StrikeUnseen.Weather,
            glow = map.glowGrid.GroundGlowAt(cell),
        };
        if (AircraftSensors.Working(vehicle, SensorKind.Camera) is { } camera)
            (place.cameraReach, place.cameraElsewhere) = (camera.reachCells, flight != null && !flight.CameraCovers(cell, camera.seesCells));
        return AirSpotRule.Sees(state, place);
    }

    /// <summary>Why, as a whole sentence for a greyed button, a message or the inspect line.</summary>
    static string Words(VehiclePawn vehicle, SpotWhy why)
    {
        double reach = AircraftSensors.Working(vehicle, SensorKind.Camera) is { } camera ? Math.Max(camera.reachCells, AirSpotRule.SightCells) : AirSpotRule.SightCells;
        return ("PhobosAirSpot_Why" + why).Translate(vehicle.LabelShort.Named("VEHICLE"), ((int)reach).Named("CELLS")).Resolve();
    }

    static void NoteRefused(VehiclePawn vehicle, SpotWhy why)
    {
        if (Seen.Wants("radio.air-spot-refused", vehicle, why.ToString())) Seen.Note("radio.air-spot-refused", vehicle, null, why.ToString());
    }

    // ---- The order ----

    /// <summary>The player's order: keep this marked, or a message why not.</summary>
    static void Give(VehiclePawn vehicle, LocalTargetInfo target)
    {
        SpotReady state = StateOf(vehicle);
        SpotWhy why = AirSpotRule.Ready(state);
        if (why == SpotWhy.None) why = Look(vehicle, target, state).Why;
        if (why != SpotWhy.None)
        {
            NoteRefused(vehicle, why);
            Messages.Message(Words(vehicle, why), vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Stop(vehicle);
        orders[vehicle] = new Order { target = target, laidAt = Phobos.Framework.GameNow.Ticks() };
        Messages.Message("PhobosAirSpot_MsgLays".Translate(vehicle.LabelShort.Named("VEHICLE"), Label(target).Named("TARGET")).Resolve(), vehicle, MessageTypeDefOf.SilentInput,
            historical: false);
    }

    /// <summary>The player's order to stop: the mark goes out at once.</summary>
    static void Stop(VehiclePawn vehicle)
    {
        if (!orders.Remove(vehicle, out Order? order)) return;
        if (order.Stands) order.mark!.Destroy();
    }

    static string Label(LocalTargetInfo target) => target.Thing?.LabelShort ?? "PhobosAirSpot_ASpot".Translate().Resolve();

    /// <summary>Hung on each map's radio net tick, so it runs once a tick whatever the number of maps.</summary>
    public static void Tick(RadioNet _)
    {
        if (orders.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        if (now == lastTick || now % LookTicks != 0) return;
        lastTick = now;
        game.Check();
        looking.Clear();
        looking.AddRange(orders.Keys);
        foreach (VehiclePawn vehicle in looking) Keep(vehicle, orders[vehicle], now);
        looking.Clear();
    }

    static void Keep(VehiclePawn vehicle, Order order, int now)
    {
        // Down, away or lost: the order ends with the flight. What stands goes out by itself.
        if (!vehicle.Spawned || !OnMapFlight.Airborne(vehicle))
        {
            orders.Remove(vehicle);
            return;
        }
        if (order.target.HasThing && (order.target.Thing is not { Spawned: true } on || on.Map != vehicle.Map || on is Pawn { Dead: true }))
        {
            Stop(vehicle);
            Messages.Message("PhobosAirSpot_MsgGone".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), vehicle, MessageTypeDefOf.SilentInput, historical: false);
            return;
        }
        SpotReady state = StateOf(vehicle);
        SpotWhy why = AirSpotRule.Ready(state);
        SpotSight sight = SpotSight.None;
        if (why == SpotWhy.None) (sight, why) = Look(vehicle, order.target, state);
        SpotWhy before = order.why;
        order.why = why;
        if (why != SpotWhy.None)
        {
            order.laidAt = now;
            if (before != SpotWhy.None) return;
            NoteRefused(vehicle, why);
            Messages.Message("PhobosAirSpot_MsgLost".Translate(vehicle.LabelShort.Named("VEHICLE"), Label(order.target).Named("TARGET"), Words(vehicle, why).Named("WHY")).Resolve(),
                vehicle, MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        bool stands = order.Stands;
        if (!AirSpotRule.Due((now - order.laidAt) / TicksASecond, stands, (now - order.markedAt) / TicksASecond) || Marker(vehicle, out _) is not { } marker) return;
        Thing? old = order.mark;
        Thing? laid = ArtilleryMarks.Current!.Mark(vehicle.Map, order.target, marker, (float)AirSpotRule.Sharpness(sight), AirSpotRule.SeesHeat(sight));
        if (laid == null) return;
        // One on a spot is not taken away by the new one, as one on a person is.
        if (old is { Destroyed: false }) old.Destroy();
        float oldSeconds = (now - order.markedAt) / TicksASecond;
        (order.mark, order.markedAt, order.marker) = (laid, now, marker.LabelShort);
        if (Seen.Wants("radio.air-spot-mark", vehicle, sight.ToString()))
            Seen.Note("radio.air-spot-mark", vehicle, order.target.Thing?.def.defName, sight.ToString(),
                new[] { new KeyValuePair<string, double>("cells", order.target.Cell.DistanceTo(vehicle.Position)), new KeyValuePair<string, double>("sharpness", AirSpotRule.Sharpness(sight)) });
        if (stands && Seen.Wants("radio.air-spot-kept", vehicle))
            Seen.Note("radio.air-spot-kept", vehicle, marker.LabelShort, values: new[] { new KeyValuePair<string, double>("seconds", oldSeconds) });
    }

    // ---- What the player sees ----

    /// <summary>The order's button, and while she marks, the one that ends it.</summary>
    public static IEnumerable<Gizmo> Buttons(VehiclePawn vehicle)
    {
        if (!Offered(vehicle)) yield break;
        game.Check();
        var mark = new Command_Target
        {
            defaultLabel = "PhobosAirSpot_Mark".Translate(),
            defaultDesc = "PhobosAirSpot_MarkDesc".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            icon = ArtilleryMarks.Current!.Icon,
            targetingParams = new TargetingParameters { canTargetLocations = true, canTargetPawns = true, canTargetBuildings = true, mapObjectTargetsMustBeAutoAttackable = false },
            action = target => Give(vehicle, target),
        };
        if (AirSpotRule.Ready(StateOf(vehicle)) is var why && why != SpotWhy.None)
        {
            mark.Disable(Words(vehicle, why));
            NoteRefused(vehicle, why);
        }
        yield return mark.In(BarFamilyDefOf.PhobosBar_Radio, "air.mark");
        if (!orders.ContainsKey(vehicle)) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosAirSpot_Stop".Translate(),
            defaultDesc = "PhobosAirSpot_StopDesc".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(),
            icon = TexCommand.ClearPrioritizedWork,
            action = () => Stop(vehicle),
        };
    }

    /// <summary>Her line while she marks: what, and who has the sight; or why the mark has gone out. Null otherwise.</summary>
    public static string? Inspect(VehiclePawn vehicle)
    {
        if (orders.Count == 0 || !orders.TryGetValue(vehicle, out Order? order)) return null;
        NamedArgument target = Label(order.target).Named("TARGET");
        return order.why != SpotWhy.None ? "PhobosAirSpot_InspectLost".Translate(target, Words(vehicle, order.why).Named("WHY")).Resolve()
            : order.Stands ? "PhobosAirSpot_InspectMarks".Translate(target, order.marker.Named("MARKER")).Resolve()
            : "PhobosAirSpot_InspectLays".Translate(target).Resolve();
    }

    /// <summary>While she is selected: a line to what she marks, red where she cannot.</summary>
    public static void DrawFor(VehiclePawn vehicle)
    {
        if (orders.Count == 0 || !orders.TryGetValue(vehicle, out Order? order)) return;
        Vector3 at = order.target.HasThing ? order.target.Thing.DrawPos : order.target.Cell.ToVector3Shifted();
        GenDraw.DrawLineBetween(vehicle.DrawPos, at, order.why == SpotWhy.None ? SimpleColor.Yellow : SimpleColor.Red);
    }
}
