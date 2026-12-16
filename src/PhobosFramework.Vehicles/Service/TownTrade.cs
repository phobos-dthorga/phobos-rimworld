using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Trade;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A vehicle at another faction's town, given or traded with by its run (Framework 0.400.0; docs/development/autonomous-vehicles.md, step 11,
/// the owner's cards of 1 Dec 2026). One place for what an aircraft's round (since 0.315.0) and a truck's supply run both do there: the gift,
/// the trade by radio asked for, its bought goods stowed while they fit and the rest left in a depot on the town's tile, and what is said as
/// it leaves. Every rule is here; the runs only call.
/// </summary>
public static class TownTrade
{
    /// <summary>Whether a town of another faction, or since Framework 0.738.0 any trading place of one, may be a stop: not hostile now.</summary>
    public static bool Friendly(MapParent? town) => TradePlaces.Friendly(town);

    /// <summary>
    /// Gives everything aboard that is not a person (and not the sling set, which the next stop's lift needs) to the town as the game's own
    /// gift, for goodwill, as an airdrop's gift does. Says what happened; a town turned hostile gets nothing.
    /// </summary>
    public static void Give(VehiclePawn vehicle, Settlement town)
    {
        if (!Friendly(town) || !town.Spawned)
        {
            Messages.Message("PhobosRound_GiftRefused".Translate(vehicle.LabelShort.Named("VEHICLE")), MessageTypeDefOf.NegativeEvent, false);
            return;
        }
        List<Thing> items = vehicle.inventory.innerContainer.Where(thing => thing is not Pawn && thing.def != VehicleSystemsThingDefOf.PhobosVehicleSystems_SlingSet).ToList();
        if (items.Count == 0)
        {
            Messages.Message("PhobosRound_GiftNothing".Translate(vehicle.LabelShort.Named("VEHICLE"), town.LabelCap.Named("PLACE")), MessageTypeDefOf.NeutralEvent, false);
            return;
        }
        var pod = new ActiveTransporterInfo();
        foreach (Thing item in items)
        {
            vehicle.inventory.innerContainer.Remove(item);
            pod.innerContainer.TryAdd(item, canMergeWithExistingStacks: false);
        }
        FactionGiftUtility.GiveGift(new List<ActiveTransporterInfo> { pod }, town);
        if (vehicle.CompVehicleLauncher != null) Seen.Note("aircraft.round-gift", vehicle, town.LabelCap);
        else Seen.Note("vehicles.town-gift", vehicle, town.LabelCap);
        Messages.Message("PhobosRound_GiftGiven".Translate(vehicle.LabelShort.Named("VEHICLE"), town.LabelCap.Named("PLACE")), town, MessageTypeDefOf.PositiveEvent, false);
    }

    /// <summary>
    /// Asks the radio for someone to trade for the vehicle until <paramref name="untilTick"/>: the ask, or null with why not in
    /// <paramref name="why"/>. Bought goods go aboard while the convoy has the mass for them, the rest into a depot on the town's tile.
    /// </summary>
    /// <remarks>Framework 0.404.0: <paramref name="byHand"/>, the player's own call (<see cref="TownCalls"/>); and the line is let go a while after
    /// the last thing done over it, so a colonist is not kept at a desk for a day.</remarks>
    /// <remarks>Framework 0.738.0: at any trading place (<see cref="TradePlaces"/>), a travelling guild as well as a town.</remarks>
    public static RemoteTradeAsk? Ask(VehiclePawn vehicle, VehicleCaravan convoy, MapParent town, int untilTick, out string? why, bool byHand = false)
    {
        var ask = new RemoteTradeAsk(town, convoy, vehicle, untilTick, thing => Stow(vehicle, convoy, thing), thing => LeaveAt(town.Tile, thing))
        {
            ByHand = byHand,
            IdleTicks = RoundRule.WaitTicks(TownHelpRule.LineIdleHours),
        };
        why = Friendly(town) ? ConvoyRadio.AskTrade(ask) : "PhobosTownTrade_Hostile".Translate(town.LabelCap.Named("PLACE")).Resolve();
        if (why != null) return null;
        if (Seen.Wants("vehicles.radio-trade", vehicle, "asked")) Seen.Note("vehicles.radio-trade", vehicle, town.LabelCap, "asked");
        return ask;
    }

    /// <summary>
    /// Withdraws the ask as the vehicle leaves and says how it went: what changed hands and what was left in the depot, or why nobody traded
    /// (the radio's last reason, else that nobody opened the trade).
    /// </summary>
    public static void Finish(VehiclePawn vehicle, RemoteTradeAsk? ask, string? whyNotAsked)
    {
        if (ask != null) ask.Withdrawn = true;
        LookTargets at = ask?.Goods is { Spawned: true } goods ? goods : vehicle;
        if (ask is { Traded: true })
        {
            Messages.Message(ask.LeftOver > 0
                    ? "PhobosTownTrade_TradedLeft".Translate(vehicle.LabelShort.Named("VEHICLE"), ask.Place.LabelCap.Named("PLACE"), ask.LeftOver.Named("COUNT"))
                    : "PhobosTownTrade_Traded".Translate(vehicle.LabelShort.Named("VEHICLE"), ask.Place.LabelCap.Named("PLACE")),
                at, MessageTypeDefOf.TaskCompletion, false);
            if (Seen.Wants("vehicles.radio-trade", vehicle, "traded")) Seen.Note("vehicles.radio-trade", vehicle, ask.Place.LabelCap, "traded");
            return;
        }
        string why = whyNotAsked ?? ask?.Why ?? "PhobosTownTrade_WhyNotOpened".Translate().Resolve();
        string place = ask?.Place.LabelCap ?? "";
        Messages.Message("PhobosTownTrade_NotTraded".Translate(vehicle.LabelShort.Named("VEHICLE"), place.Named("PLACE"), why.Named("REASON")),
            at, MessageTypeDefOf.NeutralEvent, false);
    }

    /// <summary>Takes back what a depot on the town's tile holds (an earlier trade's overflow) as far as it fits; how many were taken.</summary>
    public static int TakeBackOverflow(VehiclePawn vehicle, VehicleCaravan convoy)
    {
        if (Depots.At(convoy.Tile) is not { } depot) return 0;
        int taken = 0;
        foreach (Thing thing in depot.Items.ToList())
        {
            thing.holdingOwner?.Remove(thing);
            int before = thing.stackCount;
            Thing? rest = Stow(vehicle, convoy, thing);
            taken += before - (rest?.stackCount ?? 0);
            if (rest != null) depot.Keep(rest);
        }
        depot.RemoveIfEmpty();
        return taken;
    }

    /// <summary>
    /// Puts as much of <paramref name="thing"/> aboard as the convoy has mass for; what does not fit is returned (split off), or null when all
    /// went aboard. Into <paramref name="vehicle"/> first; with others in the convoy (Framework 0.404.0), each by its own room.
    /// </summary>
    static Thing? Stow(VehiclePawn vehicle, VehicleCaravan convoy, Thing thing)
    {
        bool alone = convoy.VehiclesListForReading.Count <= 1;
        Thing? left = thing;
        foreach (VehiclePawn into in convoy.VehiclesListForReading.OrderByDescending(v => v == vehicle).ToList())
        {
            float room = convoy.MassCapacity - convoy.MassUsage;
            int before = left.stackCount;
            left = PutIn(into, alone ? room : Mathf.Min(room, RoomIn(into)), left);
            if (left == null || left.stackCount != before) convoy.RecacheVehicles();
            if (left == null) return null;
        }
        return left;
    }

    /// <summary>The mass a vehicle's own cargo still has room for.</summary>
    public static float RoomIn(VehiclePawn vehicle) => vehicle.GetStatValue(VehicleStatDefOf.CargoCapacity) - MassUtility.InventoryMass(vehicle);

    /// <summary>Puts as much of a thing held by nobody into a vehicle as <paramref name="room"/> takes; returns the rest, or null when all went in.</summary>
    internal static Thing? PutIn(VehiclePawn vehicle, float room, Thing thing)
    {
        int fits = TownHelpRule.Fits(thing.GetStatValue(StatDefOf.Mass), thing.stackCount, room);
        if (fits <= 0) return thing;
        Thing? rest = fits < thing.stackCount ? thing.SplitOff(thing.stackCount - fits) : null;
        if (vehicle.inventory.innerContainer.TryAdd(thing, canMergeWithExistingStacks: true)) return rest;
        if (rest != null) thing.TryAbsorbStack(rest, respectStackLimit: false);
        return thing;
    }

    /// <summary>Leaves a thing in the depot on this tile, made if none.</summary>
    static void LeaveAt(PlanetTile tile, Thing thing) => (Depots.At(tile) ?? PhobosSlingWreck.MakeDepot(tile)).Keep(thing);
}
