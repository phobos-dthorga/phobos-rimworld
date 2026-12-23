using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Environment;
using Phobos.Framework.Insides;
using Phobos.Framework.Kit;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
using Phobos.Framework.Sea;
using Phobos.Framework.Work;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

// A hull lost, with her crew (Framework 0.880.0; the strategic submarine's Part K: SB63, LS1 to LS9 of docs/development/strategic-submarine-loss.md),
// behind the setting "Hulls can flood and be lost below their depth", which is on by default. The figures are HullLossRule's and her Def's
// (CompProperties_PhobosHullHits.loss). Nothing is rolled. It works for any faction's boat, and names no submarine: any submersible with rooms that
// takes hits inside is lost this way.

/// <summary>A hull's own figures for being lost, on <see cref="CompProperties_PhobosHullHits"/>. Every one is authored [A].</summary>
public class HullLossProperties
{
    /// <summary>Her collapse depth as a share of her limit now, which is her test depth times her pressure hull's health (LS2; at least 1).</summary>
    public float collapseFactor = (float)HullLossRule.Default.CollapseFactor;
    /// <summary>How much overweight her blown tanks can still bring up, as a share of her lift.</summary>
    public float blowMargin = (float)HullLossRule.Default.BlowMargin;
    /// <summary>How long she stays afloat once stricken on the surface, whole and dry, in hours (LS5).</summary>
    public float hoursAfloat = (float)HullLossRule.Default.HoursAfloat;
    /// <summary>How long she takes to go down once too heavy to come up, in hours: the time left to shut doors in.</summary>
    public float hoursGoingDown = (float)HullLossRule.Default.HoursGoingDown;

    public HullLossFigures Figures => new(collapseFactor, blowMargin, hoursAfloat, hoursGoingDown);

    public IEnumerable<string> ConfigErrors()
    {
        if (collapseFactor < 1f) yield return "loss.collapseFactor must be at least 1";
        if (blowMargin < 0f) yield return "loss.blowMargin must not be below 0";
        if (hoursAfloat <= 0f) yield return "loss.hoursAfloat must be above 0";
        if (hoursGoingDown < 0f) yield return "loss.hoursGoingDown must not be below 0";
    }
}

/// <summary>
/// Everything a hull's loss does: when she founders or goes down, who gets off, and what is left on the bottom. Asked at each look of
/// <see cref="HullHits"/> (every 250 ticks, on a map or in a caravan).
/// </summary>
public static class HullLoss
{
    /// <summary>The least water that makes a hull on the surface founder, as a share of her lift [A]: cargo alone never sinks her, it only refuses a dive.</summary>
    const double FounderingWaterShare = 0.1;

    static UnityEngine.Texture2D? abandonIcon;
    static UnityEngine.Texture2D AbandonIcon => abandonIcon ??= KitIcons.Get("Phobos/Framework/UI/Sea/TakeOffCrew");

    /// <summary>Boats to be lost once this tick's work is done: a boat is never taken off her map from inside her own tick. Not saved: a boat still due at
    /// a load is found again at her next look.</summary>
    static readonly List<(CompPhobosHullHits Hits, HullLossCause Cause)> due = new();

    static double CollapseDepth(CompPhobosHullHits hits, CompPhobosSubmersible sub) => HullLossRule.CollapseDepth(sub.HullLimit, hits.Props.loss.collapseFactor);

    static double Integrity(VehiclePawn vehicle)
    {
        double health = 0, most = 0;
        foreach (VehicleComponent part in vehicle.statHandler.components)
        {
            health += part.Health;
            most += part.MaxHealth;
        }
        return most <= 0 ? 1 : health / most;
    }

    // ---- Each look (LS1, LS2, LS5) ----

    /// <summary>
    /// Whether she is lost or on her way down, at one look: true when there is nothing left for blown tanks to do. Under water she is lost at once below
    /// her collapse depth, or with nobody left alive under an order to stay down; too heavy to come up, she goes down in her own time. On the surface
    /// she founders by the hour while destroyed or weighed down by water, and is saved by mending, pumping or shallow water.
    /// </summary>
    internal static bool Look(CompPhobosHullHits hits, CompPhobosHullRooms rooms, CompPhobosSubmersible sub)
    {
        VehiclePawn vehicle = hits.Vehicle;
        if (!HullHits.Floods)
        {
            hits.ForgetFoundering();
            if (hits.toldDisabled && Integrity(vehicle) >= HullLossRule.MendedShare) hits.toldDisabled = false;
            return false;
        }
        // A hit long since mended is not what loses her later.
        if (hits.lastHitBy != null && hits.floods.Count == 0 && sub.HullHealth >= 1) hits.lastHitBy = null;
        double depth = HullHits.Depth(sub);
        bool under = depth > 0;
        if (under && depth > CollapseDepth(hits, sub)) return Due(hits, HullLossCause.TooDeep);
        if (under && sub.StayDown && sub.Lost && !Living(rooms).Any()) return Due(hits, HullLossCause.AirOut);

        if (hits.founderStruck && Integrity(vehicle) >= HullLossRule.MendedShare) hits.founderStruck = false;
        double spare = HullHits.SpareLiftKg(hits, rooms), lift = rooms.Figures.LiftKg;
        bool heavy = under ? HullLossRule.TooHeavyToBlow(spare, lift, hits.Props.loss.blowMargin)
            : spare < 0 && HullHits.WaterKg(hits) >= lift * FounderingWaterShare;
        bool aground = !under && !sub.OverDeepWater;
        if (aground || (!heavy && !hits.founderStruck))
        {
            if (hits.Foundering) Saved(hits, aground);
            return false;
        }
        int now = Find.TickManager.TicksGame;
        if (!hits.Foundering || hits.founderUnder != under) Begin(hits, rooms, sub, under, hits.founderStruck ? hits.founderCause : HullLossCause.Flooded);
        if (now >= hits.founderTick) return Due(hits, hits.founderCause);
        return under;
    }

    static bool Due(CompPhobosHullHits hits, HullLossCause cause)
    {
        if (!due.Any(d => d.Hits == hits)) due.Add((hits, cause));
        return true;
    }

    /// <summary>Loses the boats that are due. Called between ticks; one check while none is.</summary>
    internal static void LoseDue()
    {
        if (due.Count == 0) return;
        List<(CompPhobosHullHits Hits, HullLossCause Cause)> now = due.ToList();
        due.Clear();
        foreach ((CompPhobosHullHits hits, HullLossCause cause) in now)
        {
            try { Lose(hits, cause); }
            catch (Exception error) { VehicleSystemsMod.Logger.Error($"{hits.Vehicle?.LabelShort} could not be lost cleanly", error); }
        }
    }

    /// <summary>Fills every compartment not shut off to seven tenths (dev mode), which no boat's tanks can lift.</summary>
    internal static void FloodForTesting(CompPhobosHullHits hits)
    {
        const double MostlyFull = 0.7;
        if (HullRooms.Of(hits.Vehicle) is not { } rooms) return;
        foreach ((string room, HullCompartment compartment, CompartmentState state) in States(hits, rooms))
            if (!state.Shut) hits.Take(room, compartment.Key).waterM3 = state.VolumeM3 * MostlyFull;
    }

    /// <summary>Loses her as if deeper than her hull can bear (dev mode).</summary>
    internal static void CrushForTesting(CompPhobosHullHits hits) => Due(hits, HullLossCause.TooDeep);

    static double HoursLeft(CompPhobosHullHits hits, CompPhobosHullRooms rooms, CompPhobosSubmersible sub, bool under)
    {
        if (under) return hits.Props.loss.hoursGoingDown;
        List<CompartmentState> states = States(hits, rooms).Select(static s => s.State).ToList();
        return HullLossRule.HoursAfloat(hits.Props.loss.Figures, sub.HullHealth, states.Count, HullLossRule.Flooded(states, brokeUp: false).Count(static f => f));
    }

    static void Begin(CompPhobosHullHits hits, CompPhobosHullRooms rooms, CompPhobosSubmersible sub, bool under, HullLossCause cause)
    {
        VehiclePawn vehicle = hits.Vehicle;
        double hours = HoursLeft(hits, rooms, sub, under);
        hits.founderTick = Find.TickManager.TicksGame + (int)(hours * GenDate.TicksPerHour);
        hits.founderUnder = under;
        hits.founderCause = cause;
        if (vehicle.Faction == Faction.OfPlayer)
        {
            NamedArgument name = vehicle.LabelShort.Named("VEHICLE"), left = hours.ToString("0.#").Named("HOURS");
            NamedArgument tonnes = (HullHits.WaterKg(hits) / 1000).ToString("0").Named("TONNES");
            Find.LetterStack.ReceiveLetter((under ? "PhobosHullLoss_GoingDownLabel" : "PhobosHullLoss_SinkingLabel").Translate(name),
                (under ? "PhobosHullLoss_GoingDownText" : "PhobosHullLoss_SinkingText").Translate(name, left, tonnes), LetterDefOf.ThreatBig, Where(vehicle));
        }
        // Another side's crew leaves by itself, as Vehicle Framework had them do when their boat was destroyed.
        else if (!under && AbandonRefusal(hits) == null) Abandon(hits);
        string variant = under ? "going-down" : "afloat";
        if (Seen.Wants("vehicles.hull-foundering", vehicle, variant))
            Seen.Note("vehicles.hull-foundering", vehicle, $"{cause}, {hours:0.0} h", variant, new[]
            {
                new KeyValuePair<string, double>("hours", hours), new KeyValuePair<string, double>("waterKg", HullHits.WaterKg(hits)),
                new KeyValuePair<string, double>("spareKg", HullHits.SpareLiftKg(hits, rooms)),
            });
    }

    static void Saved(CompPhobosHullHits hits, bool aground)
    {
        VehiclePawn vehicle = hits.Vehicle;
        hits.ForgetFoundering();
        if (vehicle.Faction == Faction.OfPlayer)
            Messages.Message((aground ? "PhobosHullLoss_Aground" : "PhobosHullLoss_Saved").Translate(vehicle.LabelShort.Named("VEHICLE")), Where(vehicle), MessageTypeDefOf.PositiveEvent, historical: false);
        string variant = aground ? "aground" : "saved";
        if (Seen.Wants("vehicles.hull-saved", vehicle, variant)) Seen.Note("vehicles.hull-saved", vehicle, $"{Integrity(vehicle):0.00}", variant);
    }

    static LookTargets Where(VehiclePawn vehicle) => vehicle.GetVehicleCaravan() is { } caravan ? new LookTargets(caravan) : new LookTargets(vehicle);

    // ---- Destroyed at sea (LS5) ----

    /// <summary>
    /// Whether a destruction Vehicle Framework is about to carry out is ours to carry out instead: a hull that can be lost, over deep water, with the
    /// setting on, or the player's own boat with it off, which is left disabled (LS9). On land, in a dock or over shallows Vehicle Framework's own end
    /// stands, and everyone aboard gets off.
    /// </summary>
    public static bool Takes(VehiclePawn vehicle, DestroyMode mode) =>
        mode == DestroyMode.KillFinalize && (HullHits.Floods || vehicle.Faction == Faction.OfPlayer) && vehicle.Spawned && HullHits.Watched(vehicle)
        && Submersibles.CompOf(vehicle) is { } sub && HullRooms.Of(vehicle) != null && (HullHits.Depth(sub) > 0 || sub.OverDeepWater);

    /// <summary>
    /// She is destroyed at sea, but does not vanish: on the surface she stays afloat for hours, and each further hit can only shorten them; under
    /// water she is lost at the next look.
    /// </summary>
    internal static void Stricken(VehiclePawn vehicle, DamageInfo? dinfo)
    {
        if (HullHits.Of(vehicle) is not { } hits || HullRooms.Of(vehicle) is not { } rooms || Submersibles.CompOf(vehicle) is not { } sub) return;
        // Off, a boat of the player's that would be lost is left where she is, disabled, with her crew safe, until she is mended (LS9).
        if (!HullHits.Floods)
        {
            if (hits.toldDisabled) return;
            hits.toldDisabled = true;
            Find.LetterStack.ReceiveLetter("PhobosHullLoss_DisabledLabel".Translate(vehicle.LabelShort.Named("VEHICLE")),
                "PhobosHullLoss_DisabledText".Translate(vehicle.LabelShort.Named("VEHICLE")), LetterDefOf.NegativeEvent, vehicle);
            return;
        }
        HullLossCause cause = AttachedFires.OnFire(vehicle) || dinfo?.Def is { } def && (def == DamageDefOf.Flame || def == DamageDefOf.Burn) ? HullLossCause.Fire : HullLossCause.Destroyed;
        bool under = HullHits.Depth(sub) > 0;
        hits.founderStruck = true;
        if (!hits.Foundering || hits.founderUnder != under) Begin(hits, rooms, sub, under, cause);
        int now = Find.TickManager.TicksGame;
        hits.founderTick = under ? now : Math.Min(hits.founderTick, now + (int)(HoursLeft(hits, rooms, sub, under) * GenDate.TicksPerHour));
    }

    // ---- Leaving her (LS5) ----

    /// <summary>Everyone living aboard her, in her rooms, her seats and her hold.</summary>
    static IEnumerable<Pawn> Living(CompPhobosHullRooms rooms)
    {
        foreach ((string _, Pawn pawn, int _, int _) in HullRooms.People(rooms)) yield return pawn;
        foreach (Pawn pawn in Riders(rooms.Vehicle))
            if (!pawn.Dead) yield return pawn;
    }

    /// <summary>Whoever is in her seats or her hold, alive or not.</summary>
    static List<Pawn> Riders(VehiclePawn vehicle) =>
        vehicle.AllPawnsAboard.Concat(vehicle.inventory.innerContainer.OfType<Pawn>()).Where(static p => p is not VehiclePawn).Distinct().ToList();

    static string? AbandonRefusal(CompPhobosHullHits hits)
    {
        VehiclePawn vehicle = hits.Vehicle;
        NamedArgument name = vehicle.LabelShort.Named("VEHICLE");
        if (!vehicle.Spawned || hits.founderUnder) return "PhobosHullLoss_RefuseUnder".Translate(name).Resolve();
        if (HullRooms.Of(vehicle) is not { } rooms || !Living(rooms).Any()) return "PhobosHullLoss_RefuseNobody".Translate(name).Resolve();
        return Shore(vehicle).IsValid ? null : "PhobosHullLoss_RefuseNoShore".Translate(name).Resolve();
    }

    /// <summary>The nearest dry ground on her map, or an invalid cell.</summary>
    static IntVec3 Shore(VehiclePawn vehicle)
    {
        Map map = vehicle.Map;
        IntVec3 best = IntVec3.Invalid;
        int nearest = int.MaxValue;
        foreach (IntVec3 cell in map.AllCells)
        {
            int away = cell.DistanceToSquared(vehicle.Position);
            if (away >= nearest || !cell.Standable(map) || cell.GetTerrain(map).IsWater || cell.Fogged(map)) continue;
            nearest = away;
            best = cell;
        }
        return best;
    }

    /// <summary>The order to abandon her: everyone living aboard, from her seats, her hold and every room, open or closed, is put ashore at the nearest dry
    /// ground [A: her boats' trip ashore is not drawn or timed until there is a water clock, WB42].</summary>
    public static void Abandon(CompPhobosHullHits hits)
    {
        VehiclePawn vehicle = hits.Vehicle;
        if (AbandonRefusal(hits) is { } refused)
        {
            Messages.Message(refused, vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        CompPhobosHullRooms rooms = HullRooms.Of(vehicle)!;
        Map map = vehicle.Map;
        IntVec3 shore = Shore(vehicle);
        int off = 0;
        foreach (Pawn pawn in Living(rooms).ToList())
        {
            if (!pawn.Spawned)
            {
                PhobosRoomLedger? ledger = rooms.Props.rooms.Select(spec => HullRooms.LedgerIfAny(rooms, spec.key)).FirstOrDefault(l => l != null && l.Held.Contains(pawn));
                if (ledger != null) RoomLedgers.TakeOut(ledger, pawn);
                else vehicle.RemovePawn(pawn);
            }
            if (InsidePassage.Move(pawn, map, shore, vehicle)) off++;
        }
        if (vehicle.Faction == Faction.OfPlayer)
            Messages.Message("PhobosHullLoss_ToldAbandoned".Translate(vehicle.LabelShort.Named("VEHICLE"), off.Named("COUNT")), new LookTargets(shore, map), MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("vehicles.hull-abandoned", vehicle))
            Seen.Note("vehicles.hull-abandoned", vehicle, $"{off} off", null, new[]
            {
                new KeyValuePair<string, double>("off", off), new KeyValuePair<string, double>("left", Living(rooms).Count()),
            });
    }

    // ---- The loss (LS3, LS4, LS6, LS7) ----

    /// <summary>Every compartment of hers, with its state now.</summary>
    static List<(string Room, HullCompartment Compartment, CompartmentState State)> States(CompPhobosHullHits hits, CompPhobosHullRooms rooms)
    {
        var states = new List<(string, HullCompartment, CompartmentState)>();
        foreach (HullRoomSpec spec in rooms.Props.rooms)
        {
            if (spec.plan is not { } plan) continue;
            foreach (HullCompartment compartment in plan.Plan.Compartments)
            {
                HullFlood? flood = hits.Find(spec.key, compartment.Key);
                states.Add((spec.key, compartment, new CompartmentState(spec.key, flood?.holeCm2 ?? 0, flood?.waterM3 ?? 0, HullHitRule.Volume(compartment.Floor.Count), flood?.shut ?? false)));
            }
        }
        return states;
    }

    /// <summary>The key of the compartment a plan cell lies in, or nearest it for someone in a doorway; null for a room with none.</summary>
    internal static string? CompartmentOf(CompPhobosHullRooms rooms, string room, int column, int row)
    {
        if (rooms.Spec(room)?.plan is not { } plan) return null;
        string? nearest = null;
        int best = int.MaxValue;
        foreach (HullCompartment compartment in plan.Plan.Compartments)
        {
            int apart = HullHitRule.Apart(compartment.Span, column, row);
            if (apart >= best) continue;
            nearest = compartment.Key;
            best = apart;
        }
        return nearest;
    }

    /// <summary>Where whoever sat at her controls is taken to be: the compartment her helm stands in, else her first room's first.</summary>
    static (HullRoomSpec Room, HullCompartment Compartment)? HelmPlace(CompPhobosHullRooms rooms)
    {
        foreach (HullRoomSpec spec in rooms.Props.rooms)
        {
            if (spec.plan is not { } plan) continue;
            for (int row = 0; row < plan.Plan.Length; row++)
                for (int column = 0; column < plan.Plan.Width; column++)
                    if (plan.PieceFor(plan.Plan.At(column, row))?.thing?.GetCompProperties<CompProperties_PhobosPost>() is { kind: PostKind.Helm }
                        && plan.Plan.CompartmentAt(column, row) is { } at) return (spec, at);
        }
        return HullRooms.Boarding(rooms) is { plan: { } first } boarded && first.Plan.Compartments.Count > 0 ? (boarded, first.Plan.Compartments[0]) : null;
    }

    /// <summary>
    /// She is lost. In order: which compartments are open to the sea, from her holes, doors and water, and whether she reaches the floor whole; every open
    /// room closed by force, and what could not be held named; whoever sat at her controls placed in her control room; the boat taken off her map or out
    /// of her caravan into a wreck on her tile; those in flooded compartments drowned, and mourned by the living aboard; one letter.
    /// </summary>
    static void Lose(CompPhobosHullHits hits, HullLossCause cause)
    {
        VehiclePawn vehicle = hits.Vehicle;
        if (vehicle == null || vehicle.Destroyed || HullRooms.Of(vehicle) is not { } rooms || Submersibles.CompOf(vehicle) is not { } sub
            || GameComponent_PhobosRooms.Current is not { } ledgers) return;
        VehicleCaravan? caravan = vehicle.Spawned ? null : vehicle.GetVehicleCaravan();
        if (!vehicle.Spawned && caravan == null) return;
        PlanetTile tile = vehicle.Spawned ? vehicle.Map.Tile : caravan!.Tile;
        if (!tile.Valid) return;

        double depth = HullHits.Depth(sub), floor = sub.FloorHere, collapse = CollapseDepth(hits, sub);
        bool whole = cause != HullLossCause.TooDeep && HullLossRule.LiesWhole(floor, depth, collapse);
        List<(string Room, HullCompartment Compartment, CompartmentState State)> states = States(hits, rooms);
        bool[] flooded = HullLossRule.Flooded(states.Select(static s => s.State).ToList(), brokeUp: !whole);
        var wreck = (PhobosHullWreck)WorldObjectMaker.MakeWorldObject(HullWreckDefOf.PhobosHullWreck);
        wreck.Tile = tile;
        wreck.shipName = vehicle.LabelShort;
        wreck.cause = cause;
        wreck.whole = whole;
        wreck.liesAtMetres = (float)HullLossRule.LiesAt(floor, depth);
        wreck.lostAtMetres = (float)depth;
        wreck.lostAtRung = sub.RungLabel(sub.Rung);
        wreck.lostTick = Find.TickManager.TicksGame;
        wreck.underIce = sub.TrappedUnderIce;
        wreck.by = cause is HullLossCause.AirOut ? null : hits.lastHitBy;
        for (int i = 0; i < states.Count; i++) wreck.compartments.Add(new PhobosWreckCompartment { room = states[i].Room, key = states[i].Compartment.Key, flooded = flooded[i] });

        // Everyone aboard, counted before anything moves, to be found again after.
        List<Pawn> aboard = Living(rooms).Distinct().ToList();

        // Her rooms (LS6).
        foreach ((string key, Map map) in rooms.OpenRooms().ToList())
        {
            try { wreck.lostWithHer.AddRange(HullRooms.ForceClose(rooms, key, map)); }
            catch (Exception error)
            {
                VehicleSystemsMod.Logger.Error($"{key} of {vehicle.LabelShort} did not close cleanly as she was lost", error);
            }
        }
        // Whoever sat at her controls or lay in her hold, and with no other boat in her caravan, anyone travelling with her.
        List<Pawn> riders = Riders(vehicle);
        if (caravan != null && caravan.VehiclesListForReading.All(v => v == vehicle)) riders.AddRange(caravan.PawnsListForReading.Where(p => p is not VehiclePawn && !riders.Contains(p)));
        aboard = aboard.Union(riders.Where(static p => !p.Dead)).ToList();
        if (HelmPlace(rooms) is { } helm)
        {
            PhobosRoomLedger ledger = ledgers.Room(rooms, helm.Room.key);
            int at = 0;
            foreach (Pawn pawn in riders)
            {
                if (pawn.Dead) continue;
                if (!vehicle.RemovePawn(pawn)) caravan?.RemovePawn(pawn);
                if (Find.WorldPawns.Contains(pawn)) Find.WorldPawns.RemovePawn(pawn);
                RoomLedgers.CloseEmpty(ledger);
                (int column, int row) = helm.Compartment.Floor.Count > 0 ? helm.Compartment.Floor[at++ % helm.Compartment.Floor.Count] : (helm.Compartment.Span.ColumnFrom, helm.Compartment.Span.RowFrom);
                if (RoomLedgers.PutIn(ledger, pawn, HullLayout.Cell(helm.Room.plan!, column, row))) continue;
                pawn.Kill(null);
                wreck.lostWithHer.Add(pawn.LabelShort);
            }
        }

        // The boat herself, off her map or out of her caravan.
        AttachedFires.PutOut(vehicle);
        hits.ForgetFoundering();
        OwnVehicles.Lost(vehicle, destroyed: true);
        if (vehicle.Spawned) vehicle.DeSpawn();
        if (caravan != null)
        {
            caravan.RemovePawn(vehicle);
            if (caravan.PawnsListForReading.Count == 0 && !caravan.Destroyed) caravan.Destroy();
        }
        if (Find.WorldPawns.Contains(vehicle)) Find.WorldPawns.RemovePawn(vehicle);
        if (!wreck.Take(vehicle)) VehicleSystemsMod.Logger.Error($"the wreck could not hold {vehicle.LabelShort}");
        if (!whole) wreck.loudUntilTick = wreck.lostTick + CompPhobosSubmersible.LoudTicks;
        Find.WorldObjects.Add(wreck);

        List<Pawn> drowned = Drown(hits, rooms, wreck);
        List<(PhobosWreckCompartment Place, Pawn Pawn)> alive = wreck.Alive().ToList();
        if (vehicle.Faction == Faction.OfPlayer) Tell(wreck, vehicle, drowned, alive);
        Find.GameEnder.CheckOrUpdateGameOver();

        string variant = cause.ToString();
        if (Seen.Wants("vehicles.hull-lost", vehicle, variant))
            Seen.Note("vehicles.hull-lost", vehicle, $"{cause}, {(whole ? "whole" : "in pieces")} at {wreck.liesAtMetres:0} m", variant, new[]
            {
                new KeyValuePair<string, double>("floor", wreck.liesAtMetres), new KeyValuePair<string, double>("collapse", double.IsInfinity(collapse) ? 99999 : collapse),
                new KeyValuePair<string, double>("whole", whole ? 1 : 0), new KeyValuePair<string, double>("floodedCompartments", flooded.Count(static f => f)),
                new KeyValuePair<string, double>("drowned", drowned.Count), new KeyValuePair<string, double>("alive", alive.Count),
                new KeyValuePair<string, double>("aliveInFlooded", alive.Count(static a => a.Place.flooded)),
                // Anyone aboard who is neither dead nor alive in a compartment of the wreck: always none, or somebody was silently gone.
                new KeyValuePair<string, double>("unaccounted", aboard.Count(p => !p.Dead && alive.All(a => a.Pawn != p))),
                new KeyValuePair<string, double>("lostThings", wreck.lostWithHer.Count),
            });
    }

    /// <summary>Those in compartments open to the sea drown (LS7); the living aboard who knew them mourn.</summary>
    static List<Pawn> Drown(CompPhobosHullHits hits, CompPhobosHullRooms rooms, PhobosHullWreck wreck)
    {
        List<Pawn> drowned = wreck.Alive().Where(static a => a.Place.flooded).Select(static a => a.Pawn).ToList();
        foreach (Pawn pawn in drowned)
            if (!pawn.Dead) pawn.Kill(null);
        if (drowned.Count == 0) return drowned;
        foreach (HullRoomSpec spec in rooms.Props.rooms)
            if (HullRooms.LedgerIfAny(rooms, spec.key) is { closed: true } ledger) RoomLedgers.Tidy(ledger);
        HullHits.Mourn(hits, rooms, drowned);
        return drowned;
    }

    // ---- What is said ----

    /// <summary>What lost her, in words.</summary>
    internal static string CauseWords(HullLossCause cause, string name, Faction? by, bool underIce)
    {
        string words = (cause switch
        {
            HullLossCause.Flooded => "PhobosHullLoss_CauseFlooded",
            HullLossCause.TooDeep => "PhobosHullLoss_CauseTooDeep",
            HullLossCause.Fire => "PhobosHullLoss_CauseFire",
            HullLossCause.AirOut => "PhobosHullLoss_CauseAirOut",
            _ => "PhobosHullLoss_CauseDestroyed",
        }).Translate(name.Named("VEHICLE")).Resolve();
        if (by != null) words += " " + "PhobosHullLoss_CauseBy".Translate(by.Name.Named("FACTION")).Resolve();
        if (underIce) words += " " + "PhobosHullLoss_CauseIce".Translate().Resolve();
        return words;
    }

    static void Tell(PhobosHullWreck wreck, VehiclePawn vehicle, List<Pawn> drowned, List<(PhobosWreckCompartment Place, Pawn Pawn)> alive)
    {
        NamedArgument name = wreck.shipName.Named("VEHICLE");
        var parts = new List<string>
        {
            wreck.CauseLine(),
            (wreck.whole ? "PhobosHullLoss_LiesWhole" : "PhobosHullLoss_LiesBroken").Translate(wreck.liesAtMetres.ToString("0").Named("DEPTH")).Resolve(),
        };
        if (drowned.Count > 0) parts.Add("PhobosHullLoss_TextDrowned".Translate(string.Join(", ", drowned.Select(static p => p.LabelShort)).Named("PEOPLE")).Resolve());
        if (alive.Count > 0)
            parts.Add("PhobosHullLoss_TextAlive".Translate(string.Join("\n", alive.GroupBy(static a => a.Place)
                .Select(place => "- " + wreck.PlaceLabel(place.Key).CapitalizeFirst() + ": " + string.Join(", ", place.Select(static a => a.Pawn.LabelShort)))).Named("PLACES")).Resolve());
        if (drowned.Count == 0 && alive.Count == 0) parts.Add("PhobosHullLoss_TextNobody".Translate().Resolve());
        if (wreck.lostWithHer.Count > 0) parts.Add("PhobosHullLoss_TextLostWithHer".Translate(string.Join(", ", wreck.lostWithHer.Distinct()).Named("THINGS")).Resolve());
        Find.LetterStack.ReceiveLetter("PhobosHullLoss_LostLabel".Translate(name), string.Join("\n\n", parts), LetterDefOf.Death, wreck);
    }

    /// <summary>A line while she founders: how long she has.</summary>
    public static string? Inspect(CompPhobosHullHits hits)
    {
        if (!hits.Foundering) return null;
        double hours = Math.Max(0, hits.founderTick - Find.TickManager.TicksGame) / (double)GenDate.TicksPerHour;
        return (hits.founderUnder ? "PhobosHullLoss_InspectGoingDown" : "PhobosHullLoss_InspectSinking").Translate(hours.ToString("0.0").Named("HOURS")).Resolve();
    }

    /// <summary>Abandoning her, shown only while she founders: a state she is not in otherwise, as fighting a fire is shown only while one burns.</summary>
    public static IEnumerable<Gizmo> Gizmos(CompPhobosHullHits hits)
    {
        if (!hits.Foundering || !hits.Vehicle.Spawned || hits.Vehicle.Faction != Faction.OfPlayer) yield break;
        var command = new Command_Action
        {
            defaultLabel = "PhobosHullLoss_AbandonLabel".Translate(),
            defaultDesc = "PhobosHullLoss_AbandonDesc".Translate(hits.Vehicle.LabelShort.Named("VEHICLE")),
            icon = AbandonIcon,
            action = () => Abandon(hits),
        };
        if (AbandonRefusalKept(hits) is { } refused) command.Disable(refused);
        yield return command;
    }

    // The refusal walks her whole map for dry ground, and a button asks every frame: kept for a second. Not saved.
    static CompPhobosHullHits? refusalOf;
    static int refusalTick;
    static string? refusalKept;

    static string? AbandonRefusalKept(CompPhobosHullHits hits)
    {
        int now = Find.TickManager.TicksGame;
        if (refusalOf == hits && now >= refusalTick && now - refusalTick < GenTicks.TicksPerRealSecond) return refusalKept;
        (refusalOf, refusalTick, refusalKept) = (hits, now, AbandonRefusal(hits));
        return refusalKept;
    }
}

/// <summary>Loses the boats that are due, once a tick's own work is done. Saves nothing: a count each tick.</summary>
public sealed class GameComponent_PhobosHullLoss : GameComponent
{
    public GameComponent_PhobosHullLoss(Game game) { }

    public override void GameComponentTick() => HullLoss.LoseDue();
}

/// <summary>
/// A hull that can be lost is not simply removed when Vehicle Framework finds her destroyed at sea (LS5): she founders, or is lost where she is, by
/// <see cref="HullLoss"/>. A prefix that skips Vehicle Framework's own ending, for these hulls only, over deep water: its ending
/// puts everyone aboard into the sea at once and removes the boat, and no event of its own comes before it. First, so nothing else marks her
/// destroyed; VehicleHullOnKill and OwnVehicleOnKill ask <see cref="HullLoss.Takes"/> too.
/// </summary>
[HarmonyPatch(typeof(VehiclePawn), nameof(VehiclePawn.Kill), new[] { typeof(DamageInfo?), typeof(DestroyMode), typeof(bool) })]
public static class HullLossOnKill
{
    [HarmonyPriority(Priority.First)]
    public static bool Prefix(VehiclePawn __instance, DamageInfo? dinfo, DestroyMode destroyMode)
    {
        if (!HullHits.Any || !HullLoss.Takes(__instance, destroyMode)) return true;
        HullLoss.Stricken(__instance, dinfo);
        return false;
    }
}
