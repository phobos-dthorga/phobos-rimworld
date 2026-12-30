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
/// The radio call the player asks for at a friendly town (Framework 0.404.0; docs/development/town-help-by-radio.md, TH2; the owner's card of
/// 3 Dec 2026: "Any vehicle convoy at a friendly town"): a colonist at a station or in a caravan is called to the line, by the same ask a supply
/// run's trade stop makes, and trades for the convoy. A call a run already asked for is the one used, never a second.
/// <para>Cost: the town lookup while a convoy is selected; while a call is held, a few fields every 250 ticks.</para>
/// </summary>
public static class TownCalls
{
    /// <summary>
    /// The friendly town this convoy stands at, or since Framework 0.738.0 any friendly trading place (a travelling guild: the owner's report
    /// of 17 Dec 2026), or null while it moves or stands elsewhere.
    /// </summary>
    public static MapParent? TownAt(VehicleCaravan convoy) =>
        convoy is { Spawned: true } && !VehicleMotion.Moving(convoy) && TradePlaces.At(convoy.Tile) is { } town && TownTrade.Friendly(town) ? town : null;

    /// <summary>The open call to this town for any vehicle of the convoy, a run's or the player's own, or null.</summary>
    public static RemoteTradeAsk? OpenAt(VehicleCaravan convoy, MapParent town)
    {
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
            if (RemoteTradeAsk.OpenFor(vehicle) is { } ask && ask.Place == town) return ask;
        return null;
    }

    static WorldObjectComp_PhobosVehicleCaravan? Holder(VehicleCaravan convoy) => convoy.GetComponent<WorldObjectComp_PhobosVehicleCaravan>();

    /// <summary>Calls the town for this convoy; says so, or why nobody is on the way yet.</summary>
    public static void Call(VehicleCaravan convoy)
    {
        if (TownAt(convoy) is not { } town || Holder(convoy) is not { } holder || OpenAt(convoy, town) != null) return;
        Ask(convoy, holder, town, Find.TickManager.TicksGame + RoundRule.WaitTicks(TownHelpRule.CallHours));
        if (holder.Call is { Why: { } why }) Messages.Message("PhobosTownCall_NobodyYet".Translate(why.Named("REASON")), convoy, MessageTypeDefOf.CautionInput, false);
    }

    static void Ask(VehicleCaravan convoy, WorldObjectComp_PhobosVehicleCaravan holder, MapParent town, int until)
    {
        Forget(holder);
        // The vehicle with the most room is the one named, and takes what is bought first.
        VehiclePawn vehicle = convoy.VehiclesListForReading.OrderByDescending(TownTrade.RoomIn).First();
        holder.Call = TownTrade.Ask(vehicle, convoy, town, until, out string? refused, byHand: true);
        if (holder.Call != null)
        {
            holder.CallUntil = until;
            if (Seen.Wants("vehicles.town-call", vehicle, "asked")) Seen.Note("vehicles.town-call", vehicle, town.LabelCap, "asked");
            if (TradePlaces.IsTraderPlace(town) && Seen.Wants("vehicles.trader-place", vehicle, "call")) Seen.Note("vehicles.trader-place", vehicle, town.LabelCap, "call");
        }
        else if (refused != null) Messages.Message(refused.CapitalizeFirst(), convoy, MessageTypeDefOf.RejectInput, false);
    }

    /// <summary>Ends the player's own call.</summary>
    public static void End(VehicleCaravan convoy)
    {
        if (Holder(convoy) is not { Call: not null } holder) return;
        TellLeft(convoy, holder);
        Forget(holder);
        Messages.Message("PhobosTownCall_Ended".Translate(convoy.LabelCap.Named("CARAVAN")), convoy, MessageTypeDefOf.SilentInput, false);
    }

    static void Forget(WorldObjectComp_PhobosVehicleCaravan holder)
    {
        if (holder.Call != null) holder.Call.Withdrawn = true;
        holder.Call = null;
        holder.CallUntil = -1;
        holder.CallLeftTold = 0;
    }

    /// <summary>Says that bought things did not fit and where they wait, as soon as they are left: the convoy may drive on at any time.</summary>
    static void TellLeft(VehicleCaravan convoy, WorldObjectComp_PhobosVehicleCaravan holder)
    {
        if (holder.Call is not { } call || call.LeftOver <= holder.CallLeftTold) return;
        Messages.Message("PhobosTownCall_LeftOver".Translate((call.LeftOver - holder.CallLeftTold).Named("COUNT"), convoy.LabelCap.Named("CARAVAN"),
            call.Place.LabelCap.Named("PLACE")), new LookTargets((WorldObject?)Depots.At(call.Place.Tile) ?? convoy), MessageTypeDefOf.CautionInput, false);
        holder.CallLeftTold = call.LeftOver;
    }

    /// <summary>Every 250 ticks while a call is held: over once the convoy leaves, its time is up or it was let go; asked again after a load.</summary>
    internal static void Look(VehicleCaravan convoy, WorldObjectComp_PhobosVehicleCaravan holder)
    {
        TellLeft(convoy, holder);
        if (holder.Call != null)
        {
            if (!holder.Call.Open || TownAt(convoy) != holder.Call.Place) Forget(holder);
        }
        else if (Find.TickManager.TicksGame < holder.CallUntil && TownAt(convoy) is { } town && OpenAt(convoy, town) == null) Ask(convoy, holder, town, holder.CallUntil);
        else Forget(holder);
    }

    /// <summary>The convoy's radio buttons at a friendly town. Presentation only: the call and the radio's duty list decide.</summary>
    internal static IEnumerable<Gizmo> Gizmos(VehicleCaravan convoy)
    {
        if (!ConvoyRadio.Available || TownAt(convoy) is not { } town) yield break;
        if (OpenAt(convoy, town) is not { } ask)
        {
            var call = new Command_Action
            {
                defaultLabel = "PhobosTownCall_Call".Translate(town.LabelCap.Named("PLACE")),
                defaultDesc = "PhobosTownCall_CallDesc".Translate(town.LabelCap.Named("PLACE"), RoundRule.WaitTicks(TownHelpRule.CallHours).ToStringTicksToPeriod().Named("WAIT"),
                    RoundRule.WaitTicks(TownHelpRule.LineIdleHours).ToStringTicksToPeriod().Named("IDLE")),
                icon = TownCallIcons.Trade,
                action = () => Call(convoy),
            };
            if (ConvoyRadio.TradeRefusal() is { } off) call.Disable(off.CapitalizeFirst());
            yield return call.In(BarFamilyDefOf.PhobosBar_Business, "town.call");
            yield break;
        }
        var trade = new Command_Action
        {
            defaultLabel = "PhobosTownCall_Trade".Translate(),
            defaultDesc = "PhobosTownCall_TradeDesc".Translate(town.LabelCap.Named("PLACE")),
            icon = TownCallIcons.Trade,
            action = () =>
            {
                ConvoyRadio.OpenTrade(ask);
                if (Seen.Wants("vehicles.town-call", ask.Shown, "opened")) Seen.Note("vehicles.town-call", ask.Shown, town.LabelCap, "opened");
            },
        };
        if (ConvoyRadio.TradeWindowRefusal(ask) is { } why) trade.Disable(why.CapitalizeFirst());
        yield return trade.In(BarFamilyDefOf.PhobosBar_Business, "town.trade");
        if (!ask.ByHand) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosTownCall_End".Translate(),
            defaultDesc = "PhobosTownCall_EndDesc".Translate(town.LabelCap.Named("PLACE")),
            icon = TownCallIcons.End,
            action = () => End(convoy),
        };
    }
}

/// <summary>The game's own pictures for trading, loading and ending something, so each means here what it means elsewhere.</summary>
[StaticConstructorOnStartup]
public static class TownCallIcons
{
    public static readonly Texture2D Trade = SystemIcons.For("UI/Commands/Trade");
    public static readonly Texture2D Help = SystemIcons.For("UI/Commands/LoadTransporter");
    public static readonly Texture2D End = SystemIcons.For("UI/Designators/Cancel");
}
