using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Dispatches;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Submarines.Rules;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using Vehicles;
using Vehicles.World;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Submarines;

/// <summary>Whether a boat could be brought now, why not, to which colony, how long the voyage takes in ticks, and the silver still to pay for it.</summary>
public readonly record struct BringPlan(BringRefusal Refusal, string? Why, Map? Home, int Ticks, int Owed)
{
    public bool Open => Refusal == BringRefusal.None;
    public int Days => VesselBringRule.Days(Ticks, GenDate.TicksPerDay);
}

/// <summary>
/// A bought boat sailed to the buyer's mooring by her seller's crew (D'thorga Submarines 0.45.0; docs/development/strategic-submarine-order.md, SO15, slice
/// sub-so-s3): whether they could, sending them, the voyage hour by hour, sailing her in from the map's edge, and handing her over. At sea she is still only
/// her order, as she is at her seller's town; she becomes a boat on the map when they sail her in, her seller's until they step ashore. The voyage takes the
/// days her own class would, by Vehicle Framework's own reckoning. Buttons read it and call it.
/// <para>Cost: at sea one look an hour. The harbour is read (its water once) when she arrives, and hourly while she lies off it. A look every 250 ticks while she sails in.</para>
/// </summary>
public static class VesselBring
{
    static Phobos.Logging.PhobosLog Logger => SubmarinesMod.Logger;

    /// <summary>How often a boat being sailed in is looked at, in ticks. It divides the hour, so the hourly look falls on one of these.</summary>
    public const int WatchTicks = 250;
    /// <summary>How long they may take from the map's edge to the mooring before they hand her over where she lies [A]: a town's truck has as long.</summary>
    const int SailInTicks = 6 * GenDate.TicksPerHour;

    // ---- Reading ----

    /// <summary>Whether her sellers bring boats of this kind at all.</summary>
    public static bool Offered(PhobosVesselSaleDef def) => def.bringFee >= 0;

    public static BringStage StageOf(VesselOrder order) => VesselBringRule.Stage(order.arrives, order.lyingSince, order.goingBack, order.sailingInSince >= 0);

    /// <summary>Whether her seller's crew has her: at sea either way, off the harbour, or sailing her in.</summary>
    public static bool UnderWay(VesselOrder order) => StageOf(order) != BringStage.None;

    /// <summary>The colonies she could be brought to: the one asked from first.</summary>
    static IEnumerable<Map> Homes(Map first)
    {
        if (IsHome(first)) yield return first;
        foreach (Map map in Find.Maps)
            if (map != first && IsHome(map)) yield return map;
    }

    static bool IsHome(Map map) => map.IsPlayerHome && !DispatchPlace.IsSpace(map);

    /// <summary>How long her class takes from one place to another, in ticks, as Vehicle Framework reckons it for a convoy of the player's (and so without its nights
    /// while driving through the night is on); null where no sea joins them.</summary>
    static int? VoyageTicks(VehicleDef design, PlanetTile from, PlanetTile to)
    {
        if (WorldVehiclePathGrid.Instance is not { } grid || WorldVehiclePathfinder.Instance is not { } finder || !WorldPlaces.SameLayer(from, to)
            || !grid.reachability.CanReach(design, from, to)) return null;
        var designs = new List<VehicleDef> { design };
        int perMove = VehicleCaravanTicksPerMoveUtility.GetTicksPerMove(designs);
        using WorldPath path = finder.FindPath(from, to, designs, perMove);
        if (path is not { Found: true }) return null;
        return Math.Max(GenDate.TicksPerHour, VehicleCaravanPathingHelper.EstimatedTicksToArrive(designs, in from, in to, path, 0f, perMove, Find.TickManager.TicksAbs));
    }

    /// <summary>Whether she could be brought from this town of her seller's, for a boat not bought yet or one that waits there.</summary>
    /// <param name="paid">What was paid for a voyage that enemies turned back.</param>
    /// <param name="waiting">Whether she lies at the town to be sent at all.</param>
    /// <param name="bought">Whether she is the buyer's already, so that enemies can hold her.</param>
    public static BringPlan Plan(PhobosVesselSaleDef def, Faction seller, Settlement? town, Map from, int paid = 0, bool waiting = true, bool bought = false)
    {
        Map? home = null, tried = null;
        int ticks = 0;
        bool harbour = false;
        BerthLack lack = BerthLack.TooSmall;
        foreach (Map map in Homes(from))
        {
            if (SeaCallers.FreeBerth(map, def.Vessel, out BerthLack here) == null)
            {
                // The colony nearest to taking her is the one the reason speaks of.
                if (!harbour && (tried == null || here > lack)) (tried, lack) = (map, here);
                continue;
            }
            if (!harbour) (tried, harbour) = (map, true);
            if (town == null || VoyageTicks(def.Vessel, town.Tile, map.Tile) is not { } length) continue;
            (home, ticks) = (map, length);
            break;
        }
        int owed = VesselBringRule.Owed(def.bringFee, paid);
        BringRefusal refusal = VesselBringRule.Refusal(waiting, bought && seller.HostileTo(Faction.OfPlayer), harbour, home != null, TradeUtility.ColonyHasEnoughSilver(from, owed));
        string? why = refusal switch
        {
            BringRefusal.None or BringRefusal.NotWaiting => null,
            BringRefusal.Held => "PhobosVesselSale_TakeHeld".Translate(seller.Name.Named("SELLER")).Resolve(),
            BringRefusal.NoHarbour => LackWords(def, tried, lack),
            BringRefusal.NoSeaWay => "PhobosVesselBring_WhyNoSeaWay".Translate((town?.Label ?? "").Named("TOWN"), Place(tried).Named("PLACE")).Resolve(),
            _ => "PhobosVesselSale_RefuseSilver".Translate(owed.ToString("N0").Named("SILVER")).Resolve(),
        };
        return new BringPlan(refusal, why, home, ticks, owed);
    }

    /// <summary>Whether a boat of ours that waits could be brought now.</summary>
    public static BringPlan Plan(VesselOrder order, Map from) =>
        Plan(order.def, order.seller, VesselSales.TownOf(order.town, order.seller), from, order.bringPaid, VesselSales.Waits(order), bought: true);

    static string Place(Map? home) => home?.Parent?.LabelCap ?? "";

    /// <summary>What a harbour lacks for her, in a sentence.</summary>
    static string LackWords(PhobosVesselSaleDef def, Map? home, BerthLack lack)
    {
        (int length, int beam) = MooringRule.Hull(def.Vessel.size.x, def.Vessel.size.z);
        NamedArgument place = Place(home).Named("PLACE");
        return lack switch
        {
            BerthLack.Taken => "PhobosVesselBring_WhyTaken".Translate(place).Resolve(),
            BerthLack.NoWayIn => "PhobosVesselBring_WhyNoWayIn".Translate(place).Resolve(),
            _ => "PhobosVesselBring_WhyTooSmall".Translate(length.Named("LENGTH"), beam.Named("BEAM")).Resolve(),
        };
    }

    /// <summary>Why the harbour she lies off cannot take her now, or null when it can: fighting there first, for no crew sails into that.</summary>
    static string? Lacks(PhobosVesselSaleDef def, Map home) =>
        GenHostility.AnyHostileActiveThreatToPlayer(home, countDormantPawnsAsHostile: false) ? "PhobosVesselBring_WhyDanger".Translate(Place(home).Named("PLACE")).Resolve()
        : SeaCallers.FreeBerth(home, def.Vessel, out BerthLack lack) == null ? LackWords(def, home, lack) : null;

    static NamedArgument Place(VesselOrder order) => order.homeName.Named("PLACE");

    /// <summary>A number of days as it is said: "a day", "6 days".</summary>
    public static NamedArgument Days(int days, string name = "DAYS") =>
        (days == 1 ? "PhobosVesselBring_OneDay".Translate() : "PhobosVesselBring_ManyDays".Translate(days.Named("COUNT"))).Resolve().Named(name);

    /// <summary>The days her crew lies off a harbour that cannot take her.</summary>
    public static NamedArgument WaitDays(PhobosVesselSaleDef def, string name = "DAYS") => Days((int)Math.Ceiling(def.bringWaitDays), name);

    static NamedArgument DaysLeft(int until) => Days(VesselBringRule.Days(until - Find.TickManager.TicksGame, GenDate.TicksPerDay));

    /// <summary>Where she is on her voyage, in a sentence, for the window and the town's own line. Cheap: it reads nothing but the order.</summary>
    public static string Describe(VesselOrder order)
    {
        NamedArgument vehicle = VesselSales.Name(order), seller = VesselSales.Seller(order), town = VesselSales.Town(order);
        int waitsUntil = order.lyingSince + (int)(order.def.bringWaitDays * GenDate.TicksPerDay);
        return (StageOf(order) switch
        {
            // Past her days by more than the hourly look takes to send them home: they have no town left to go back to.
            BringStage.LyingOff when Find.TickManager.TicksGame > waitsUntil + GenDate.TicksPerHour => "PhobosVesselBring_StandsLyingOn".Translate(vehicle, seller, Place(order)),
            BringStage.SailingIn => "PhobosVesselBring_StandsSailingIn".Translate(vehicle, seller, Place(order)),
            BringStage.LyingOff => "PhobosVesselBring_StandsLyingOff".Translate(vehicle, seller, Place(order), DaysLeft(waitsUntil), town),
            BringStage.GoingBack => "PhobosVesselBring_StandsGoingBack".Translate(vehicle, seller, town, DaysLeft(order.arrives)),
            _ => "PhobosVesselBring_StandsComing".Translate(vehicle, seller, Place(order), DaysLeft(order.arrives)),
        }).Resolve();
    }

    /// <summary>Why the harbour cannot take one that lies off it, for the window; null otherwise. It reads the harbour's water, so it is asked as the window opens, not each frame.</summary>
    public static string? WhyLyingOff(VesselOrder order) => StageOf(order) == BringStage.LyingOff && Home(order) is { } home ? Lacks(order.def, home) : null;

    /// <summary>What the letter of a boat that lies ready says of having her brought; nothing where her sellers never bring one.</summary>
    internal static string Hint(PhobosVesselSaleDef def) =>
        Offered(def) ? "\n\n" + "PhobosVesselBring_Hint".Translate(def.bringFee.ToString("N0").Named("SILVER")).Resolve() : "";

    // ---- Sending them ----

    /// <summary>Has her brought (SO15): the silver for the voyage now, and her seller's crew sails her from its town. False, having said why, when it cannot be.</summary>
    public static bool Bring(VesselOrder order, Map from)
    {
        if (GameComponent_PhobosVesselSales.Current is not { } sales || !sales.Orders.Contains(order) || !Offered(order.def)) return false;
        // Asked again: the mooring, a war or the silver may have changed while the window stood open.
        BringPlan plan = Plan(order, from);
        if (!plan.Open || plan.Home is not { } home)
        {
            if (plan.Why != null) Messages.Message(plan.Why, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        int before = VesselSales.SilverAt(from);
        if (plan.Owed > 0) TradeUtility.LaunchSilver(from, plan.Owed);
        order.bringPaid += plan.Owed;
        SetOut(order, home, plan.Ticks);
        if (Seen.Wants("submarines.boat-brought", null, "set-out"))
            Seen.Note("submarines.boat-brought", null, $"{order.def.defName}: {order.townName} to {order.homeName}", "set-out", new List<KeyValuePair<string, double>>
            {
                new("owed", plan.Owed), new("taken", before - VesselSales.SilverAt(from)), new("days", order.voyage / (double)GenDate.TicksPerDay),
            });
        return true;
    }

    static void SetOut(VesselOrder order, Map home, int ticks)
    {
        order.home = home;
        order.homeName = Place(home);
        order.goingBack = false;
        order.lyingSince = -1;
        // Sent within the hour of a peace: she was held until then, and no letter that she is released follows her to sea.
        order.heldSince = -1;
        order.voyage = ticks;
        order.arrives = Find.TickManager.TicksGame + ticks;
        Messages.Message("PhobosVesselBring_SetOut".Translate(VesselSales.Name(order), VesselSales.Seller(order), VesselSales.Town(order), Place(order),
            DaysLeft(order.arrives)).Resolve(), MessageTypeDefOf.PositiveEvent);
        Logger.Debug($"{order.def.defName} brought from {order.townName} to {order.homeName}: {ticks / (double)GenDate.TicksPerDay:0.0} days.");
    }

    /// <summary>Dev mode: the first boat that waits at a town is brought to this colony with nothing paid, there within the hour. Null when none waits.</summary>
    internal static VesselOrder? BringForTrial(Map home)
    {
        if (GameComponent_PhobosVesselSales.Current?.Orders.FirstOrDefault(VesselSales.Waits) is not { } order) return null;
        SetOut(order, home, 1);
        return order;
    }

    /// <summary>Dev mode: ends a voyage, either way, or the days her crew lies off the harbour, at the next hour; what was done in a few words, or null when neither runs.</summary>
    internal static string? SkipWait(VesselOrder order)
    {
        int now = Find.TickManager.TicksGame;
        switch (StageOf(order))
        {
            case BringStage.LyingOff:
                order.lyingSince = Math.Max(0, order.lyingSince - (int)(order.def.bringWaitDays * GenDate.TicksPerDay));
                return "the days her crew lies off have run out";
            case BringStage.Coming:
            case BringStage.GoingBack:
                order.arrives = Math.Min(order.arrives, now);
                return "her voyage is over";
            default:
                return null;
        }
    }

    // ---- At sea ----

    static Map? Home(VesselOrder order) => order.home is { } home && Find.Maps.Contains(home) && IsHome(home) ? home : null;

    /// <summary>Whether her seller still has a town where she could lie.</summary>
    static bool HasTown(VesselOrder order) => VesselSales.TownOf(order.town, order.seller) != null || VesselSales.OtherTown(order) != null;

    /// <summary>
    /// Once an hour for a boat her seller's crew has at sea or off the harbour. True while they have her; false once she lies at a town again, or was never
    /// away, and the look at a boat that waits goes on.
    /// </summary>
    internal static bool Look(GameComponent_PhobosVesselSales sales, VesselOrder order)
    {
        BringStage stage = StageOf(order);
        if (stage is BringStage.None or BringStage.SailingIn) return stage != BringStage.None;
        int now = Find.TickManager.TicksGame;
        Map? home = Home(order);
        if (home == null && stage != BringStage.GoingBack)
        {
            TakeBack(order, "PhobosVesselBring_LetterNoHome", LetterDefOf.NegativeEvent, "no-home");
            return true;
        }
        // The harbour is read only once she is there.
        string? lacks = home != null && (stage == BringStage.LyingOff || now >= order.arrives) ? Lacks(order.def, home) : null;
        // A seller that is no more is nobody's enemy: the crew it sent brings her all the same.
        switch (VesselBringRule.Next(stage, now, order.arrives, order.lyingSince, (int)(order.def.bringWaitDays * GenDate.TicksPerDay),
            enemies: !order.seller.defeated && VesselSales.Held(order), harbourTakesHer: lacks == null, HasTown(order)))
        {
            case BringStep.ComeIn:
                ComeIn(sales, order, home!);
                break;
            case BringStep.LieOff:
                order.lyingSince = now;
                Find.LetterStack.ReceiveLetter("PhobosVesselBring_LetterLiesOffLabel".Translate(VesselSales.Name(order)),
                    "PhobosVesselBring_LetterLiesOff".Translate(VesselSales.Name(order), VesselSales.Seller(order), VesselSales.Town(order), Place(order), lacks!.Named("WHY"),
                        WaitDays(order.def)), LetterDefOf.NegativeEvent, home!.Parent);
                if (Seen.Wants("submarines.boat-brought", null, "lies-off")) Seen.Note("submarines.boat-brought", null, order.homeName + ": " + lacks, "lies-off");
                break;
            case BringStep.TurnBack:
                // They hold her from this hour, so the letter that she is held is this one; what was paid for the voyage stands for the next.
                order.heldSince = now;
                TakeBack(order, "PhobosVesselBring_LetterTurned", LetterDefOf.NegativeEvent, "turned-back", spent: false);
                break;
            case BringStep.GiveUp:
                TakeBack(order, "PhobosVesselBring_LetterGaveUp", LetterDefOf.NegativeEvent, "gave-up");
                break;
            case BringStep.BackAtTown:
                order.arrives = -1;
                order.goingBack = false;
                order.home = null;
                // With that town gone, the look that goes on from here says where she lies instead, or that she is lost.
                if (!order.seller.defeated && VesselSales.TownOf(order.town, order.seller) != null) Messages.Message("PhobosVesselBring_Back".Translate(VesselSales.Name(order), VesselSales.Seller(order), VesselSales.Town(order)).Resolve(), MessageTypeDefOf.NeutralEvent);
                if (Seen.Wants("submarines.boat-brought", null, "back"))
                    Seen.Note("submarines.boat-brought", null, order.townName, "back", new[] { new KeyValuePair<string, double>("credit", order.bringPaid) });
                return false;
        }
        return true;
    }

    /// <summary>Her crew takes her back to her seller's town, as long as she has sailed, with a letter that says why; what was paid for the voyage is spent, or stands.</summary>
    static void TakeBack(VesselOrder order, string letter, LetterDef kind, string how, bool spent = true)
    {
        int now = Find.TickManager.TicksGame, paid = order.bringPaid;
        order.voyage = VesselBringRule.WayBack(order.voyage, order.arrives, now, GenDate.TicksPerHour);
        order.arrives = now + order.voyage;
        order.goingBack = true;
        order.lyingSince = -1;
        if (spent) order.bringPaid = 0;
        Find.LetterStack.ReceiveLetter("PhobosVesselBring_LetterBackLabel".Translate(VesselSales.Name(order)),
            letter.Translate(VesselSales.Name(order), VesselSales.Seller(order), VesselSales.Town(order), Place(order), DaysLeft(order.arrives),
                paid.ToString("N0").Named("SILVER"), VesselSales.HeldWords(order).Named("LIMIT"), WaitDays(order.def, "WAITED"),
                // Nobody is told to collect her at a town that no longer stands.
                (HasTown(order) ? "\n\n" + "PhobosVesselBring_Collect".Translate(VesselSales.Town(order)).Resolve() : "").Named("COLLECT")), kind,
            VesselSales.TownOf(order.town, order.seller));
        if (Seen.Wants("submarines.boat-brought", null, how))
            Seen.Note("submarines.boat-brought", null, order.homeName, how, new List<KeyValuePair<string, double>>
            {
                new("credit", order.bringPaid), new("daysBack", order.voyage / (double)GenDate.TicksPerDay),
            });
    }

    // ---- Sailing her in ----

    /// <summary>Which way a hull lies along a berth.</summary>
    static Rot4 Along(MooringLine line) => line.Facing.IsHorizontal ? Rot4.North : Rot4.East;

    /// <summary>The cell her middle lies on in a berth, her whole hull within it: the berth's middle, moved in where an even length or beam would reach over its end.</summary>
    static IntVec3 Middle(CellRect berth, VehicleDef design, Rot4 along)
    {
        IntVec3 cell = berth.CenterCell;
        CellRect hull = GenAdj.OccupiedRect(cell, along, design.size);
        cell.x += Math.Max(0, berth.minX - hull.minX) - Math.Max(0, hull.maxX - berth.maxX);
        cell.z += Math.Max(0, berth.minZ - hull.minZ) - Math.Max(0, hull.maxZ - berth.maxZ);
        return cell;
    }

    /// <summary>
    /// Makes her, puts her crew aboard, and sails her from the map's edge to the free mooring. Where nobody could be found to sail her, or no water at the edge
    /// takes her hull, she is at the mooring at once: the voyage was paid for, and the edge of a map is no fault of the buyer's.
    /// </summary>
    static void ComeIn(GameComponent_PhobosVesselSales sales, VesselOrder order, Map home)
    {
        if (SeaCallers.FreeBerth(home, order.def.Vessel, out _) is not { } berth) return;
        VehicleDef design = order.def.Vessel;
        Rot4 along = Along(berth.line);
        IntVec3 middle = Middle(berth.line.Berth, design, along);
        (VehiclePawn boat, _) = VesselSales.Make(order, order.seller);
        // Marked at once: should anything below fail, the next look finds this boat instead of making another.
        bool layOff = order.lyingSince >= 0, sails = false;
        order.sailingIn = boat;
        order.sailingInSince = Find.TickManager.TicksGame;
        order.lyingSince = -1;
        if (Man(order, boat, home) && SeaCallers.Entry(home, design, berth.wayIn) is { } entry)
        {
            GenSpawn.Spawn(boat, entry.cell, home, entry.facing);
            // She ends along the berth, facing the way she came.
            bool back = along.IsHorizontal ? middle.x < entry.cell.x : middle.z < entry.cell.z;
            sails = SetOff(boat, middle, back ? along.Opposite : along);
            if (!sails) LayAt(boat, home, middle, along);
        }
        else LayAt(boat, home, middle, along);
        if (sails)
            Messages.Message("PhobosVesselBring_ComingIn".Translate(VesselSales.Name(order), VesselSales.Seller(order), Place(order)).Resolve(), boat, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("submarines.boat-brought", boat, "comes-in"))
            Seen.Note("submarines.boat-brought", boat, order.homeName, "comes-in", new List<KeyValuePair<string, double>>
            {
                new("sails", sails ? 1 : 0), new("crew", boat.AllPawnsAboard.Count), new("theirs", boat.Faction == order.seller ? 1 : 0), new("layOff", layOff ? 1 : 0),
            });
        // Already at the mooring: nothing to wait for.
        if (!sails) HandOver(sales, order, boat);
    }

    /// <summary>Puts her seller's people aboard: whoever sails her, then hands in her other places. False when nobody could sail her.</summary>
    static bool Man(VesselOrder order, VehiclePawn boat, Map home)
    {
        RaiderFlight.FuelAndCrew(boat, order.seller, home);
        PawnKindDef kind = order.seller.def.basicMemberKind ?? PawnKindDefOf.Villager;
        for (int aboard = boat.AllPawnsAboard.Count; aboard < order.def.bringCrew; aboard++)
        {
            Pawn hand = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, order.seller, PawnGenerationContext.NonPlayer, home.Tile, forceGenerateNewPawn: true,
                mustBeCapableOfViolence: false));
            if (boat.TryAddPawn(hand)) continue;
            hand.Destroy();
            break;
        }
        return boat.HasEnoughOperators;
    }

    /// <summary>Lays her at a mooring at once. Taken off the map first where she is on it: moved as she lies, her hull could reach past the map's edge, and the game destroys what does.</summary>
    static void LayAt(VehiclePawn boat, Map home, IntVec3 middle, Rot4 along)
    {
        if (boat.Spawned) boat.DeSpawn();
        GenSpawn.Spawn(boat, middle, home, along);
    }

    /// <summary>
    /// Lays her at a free mooring where she stopped short of it, for a hull this long may find no way round a bend that her beam would pass: the voyage was paid
    /// for. True when she lies at one.
    /// </summary>
    static bool ToMooring(VesselOrder order, VehiclePawn boat, Map home)
    {
        if (SeaCallers.FreeBerth(home, order.def.Vessel, out _, except: boat) is not { } berth) return false;
        Rot4 along = Along(berth.line);
        LayAt(boat, home, Middle(berth.line.Berth, order.def.Vessel, along), along);
        return true;
    }

    static bool SetOff(VehiclePawn boat, IntVec3 middle, Rot4 end)
    {
        if (!boat.CanMoveFinal || !boat.CanReachVehicle(middle, PathEndMode.OnCell, Danger.Deadly, TraverseMode.ByPawn)) return false;
        if (!boat.Drafted) boat.ignition.Drafted = true;
        boat.vehiclePather.StartPath(new LocalTargetInfo(middle), PathEndMode.OnCell);
        boat.vehiclePather.SetEndRotation(end);
        return boat.vehiclePather.Moving;
    }

    /// <summary>
    /// Every 250 ticks while they sail her in: handed over at the mooring once she has stopped or they have taken as long as they will, or where she lies on the day
    /// the two become enemies. Sunk on the way in she is lost, for she is the buyer's; with the map gone from under her, they take her back.
    /// </summary>
    internal static void Watch(GameComponent_PhobosVesselSales sales, VesselOrder order)
    {
        VehiclePawn? boat = order.sailingIn;
        Map? home = boat is { Spawned: true } ? boat.Map : Home(order);
        // A save made in the moments after she was sunk holds no boat any more.
        if (home != null && (boat == null || boat.Destroyed || boat.Dead))
        {
            sales.Remove(order);
            Find.LetterStack.ReceiveLetter("PhobosVesselSale_LetterLostLabel".Translate(VesselSales.Name(order)),
                "PhobosVesselBring_LetterSunk".Translate(VesselSales.Name(order), VesselSales.Seller(order), Place(order), order.paid.ToString("N0").Named("SILVER")),
                LetterDefOf.NegativeEvent);
            if (Seen.Wants("submarines.boat-brought", null, "sunk")) Seen.Note("submarines.boat-brought", null, order.homeName, "sunk");
            return;
        }
        if (home == null || !boat!.Spawned)
        {
            order.sailingIn = null;
            order.sailingInSince = -1;
            if (boat != null) LetGo(boat, order.seller);
            if (home == null) TakeBack(order, "PhobosVesselBring_LetterNoHome", LetterDefOf.NegativeEvent, "no-home");
            // Made, but never put on the map: something failed as she came in. They try again at the next hour.
            else order.lyingSince = Find.TickManager.TicksGame;
            return;
        }
        bool theirs = boat.Faction == order.seller && !VesselSales.Held(order);
        if (theirs && !Moorings.Stopped(boat) && Find.TickManager.TicksGame - order.sailingInSince < SailInTicks) return;
        if (theirs && Moorings.PostOf(boat) == null) ToMooring(order, boat, home);
        HandOver(sales, order, boat);
    }

    /// <summary>The hull the game took off a closed map is let go with the crew that sailed her: they are at sea again, and only her order knows of her.</summary>
    static void LetGo(VehiclePawn boat, Faction seller)
    {
        foreach (Pawn hand in boat.AllPawnsAboard.Where(p => p.Faction == seller).ToList())
        {
            boat.RemovePawn(hand);
            if (!hand.Destroyed && !hand.Spawned && !Find.WorldPawns.Contains(hand)) Find.WorldPawns.PassToWorld(hand);
        }
        VesselSales.LetGo(boat);
    }

    /// <summary>Her crew steps ashore and goes home, and she is the buyer's, where she lies.</summary>
    static void HandOver(GameComponent_PhobosVesselSales sales, VesselOrder order, VehiclePawn boat)
    {
        boat.vehiclePather.StopDead();
        LieAlong(boat);
        (int ashore, int byLaunch) = PutAshore(boat, order.seller);
        if (boat.Faction != Faction.OfPlayer) boat.SetFaction(Faction.OfPlayer);
        if (boat.Drafted) boat.ignition.Drafted = false;
        sales.Remove(order);
        string noticed = VesselNotice.HandedOver(order, boat);
        bool moored = Moorings.PostOf(boat) != null;
        Find.LetterStack.ReceiveLetter("PhobosVesselBring_LetterHereLabel".Translate(VesselSales.Name(order)),
            (moored ? "PhobosVesselBring_LetterHere" : "PhobosVesselBring_LetterHereLoose").Translate(VesselSales.Name(order), VesselSales.Seller(order), Place(order),
                VesselSales.ToOperate(order.def).Named("COUNT")) + noticed, LetterDefOf.PositiveEvent, boat);
        if (Seen.Wants("submarines.boat-brought", boat, "handed-over"))
            Seen.Note("submarines.boat-brought", boat, $"{order.seller.Name} at {order.homeName}", "handed-over", new List<KeyValuePair<string, double>>
            {
                new("ours", boat.Faction == Faction.OfPlayer ? 1 : 0), new("moored", moored ? 1 : 0), new("aboard", boat.AllPawnsAboard.Count), new("ashore", ashore),
                new("byLaunch", byLaunch), new("counted", KnownArms.Counted(boat)), new("ageDays", VesselSales.AgeDays(order)),
                new("inCommission", HullYards.Standing(boat) == HullStanding.InCommission ? 1 : 0), new("waiting", sales.Orders.Count),
            });
    }

    /// <summary>Stopped on a berth but lying across it, she is laid along it, where her hull fits so.</summary>
    static void LieAlong(VehiclePawn boat)
    {
        if (Moorings.PostOf(boat)?.Line is not { } line) return;
        Rot4 along = Along(line);
        Rot8 lies = boat.FullRotation, one = along, other = along.Opposite;
        CellRect hull = GenAdj.OccupiedRect(boat.Position, along, boat.VehicleDef.size);
        if (lies != one && lies != other && line.Berth.Contains(hull.Min) && line.Berth.Contains(hull.Max)) VehicleAutoDrive.Face(boat, along);
    }

    /// <summary>Puts her seller's people off: those with dry ground beside her and a way off the map walk home, the rest are fetched by a launch of theirs.</summary>
    static (int Ashore, int ByLaunch) PutAshore(VehiclePawn boat, Faction seller)
    {
        Map map = boat.Map;
        var walking = new List<Pawn>();
        int byLaunch = 0;
        foreach (Pawn pawn in boat.AllPawnsAboard.Where(p => p.Faction == seller).ToList())
        {
            boat.DisembarkPawn(pawn);
            if (pawn.Spawned && pawn.CanReachMapEdge())
            {
                walking.Add(pawn);
                continue;
            }
            byLaunch++;
            if (pawn.Spawned) pawn.ExitMap(allowedToJoinOrCreateCaravan: false, Rot4.Random);
            else if (!pawn.Destroyed && !Find.WorldPawns.Contains(pawn)) Find.WorldPawns.PassToWorld(pawn);
        }
        if (walking.Count > 0) LordMaker.MakeNewLord(seller, new LordJob_ExitMapBest(LocomotionUrgency.Walk, canDig: false, canDefendSelf: true), map, walking);
        return (walking.Count, byLaunch);
    }
}

/// <summary>The voyage's dev action.</summary>
public static class VesselBringDebug
{
    /// <summary>Has the first bought boat that waits brought to this colony's mooring, unpaid, there within the hour.</summary>
    [DebugAction(DebugCategory.Name, "Submarine sales: bring the first waiting one here, unpaid", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void BringUnpaid() =>
        Log.Message(VesselBring.BringForTrial(Find.CurrentMap) is { } order ? $"[D'thorga Submarines] {order.seller.Name} brings her to {order.homeName}: there within the hour."
            : "[D'thorga Submarines] No bought boat waits at a town.");
}
