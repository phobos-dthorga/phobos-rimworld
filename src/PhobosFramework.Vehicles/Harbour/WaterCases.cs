using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Environment;
using Phobos.Framework.Items;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Sea;
using Phobos.Framework.WorldMap;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>How far a side has got with a boat it caught in its water. Saved as a number: never renumber one.</summary>
public enum WaterStage
{
    /// <summary>Challenged: her hours run.</summary>
    Challenged = 0,
    /// <summary>Held at a port of theirs until her day.</summary>
    Held = 1,
}

/// <summary>One boat of the colony's that a side caught under in its own water, and what became of it so far (Framework 0.974.0).</summary>
public sealed class WaterCase : IExposable
{
    public VehiclePawn? boat;
    public Faction? owner;
    /// <summary>The town off which she was caught, as it was called then.</summary>
    public string place = "";
    /// <summary>Where they hold her.</summary>
    public Settlement? port;
    public WaterStage stage;
    /// <summary>When she was challenged, and when her hours or her days are up.</summary>
    public int since, until;
    /// <summary>Whether they called her by radio; else they sent a ping through her hull.</summary>
    public bool byRadio;
    /// <summary>Whether they asked anything of her. An enemy does not, and its case only keeps the same find from being told again while her hours run.</summary>
    public bool asked;
    /// <summary>Whether she has said she is sorry, and whether she waits to be taken in.</summary>
    public bool apologised, waits;

    public VehicleCaravan? Caravan => boat is { Destroyed: false } ? boat.GetVehicleCaravan() : null;

    public void ExposeData()
    {
        // A town that is gone is not written: a reference to it could not be found on the next load.
        if (Scribe.mode == LoadSaveMode.Saving && port is { Destroyed: true }) port = null;
        Scribe_References.Look(ref boat, "PhobosWaterBoat");
        Scribe_References.Look(ref owner, "PhobosWaterOwner");
        Scribe_Values.Look(ref place, "PhobosWaterPlace", "");
        Scribe_References.Look(ref port, "PhobosWaterPort");
        Scribe_Values.Look(ref stage, "PhobosWaterStage");
        Scribe_Values.Look(ref since, "PhobosWaterSince");
        Scribe_Values.Look(ref until, "PhobosWaterUntil");
        Scribe_Values.Look(ref byRadio, "PhobosWaterByRadio");
        Scribe_Values.Look(ref asked, "PhobosWaterAsked");
        Scribe_Values.Look(ref apologised, "PhobosWaterApologised");
        Scribe_Values.Look(ref waits, "PhobosWaterWaits");
    }
}

/// <summary>The boats caught in others' water, and the hourly look at each. Saved with the game.</summary>
public sealed class GameComponent_PhobosWaterCases : GameComponent
{
    /// <summary>A little after the hour's look over the sea (<see cref="SeaFinding.Look"/>), so a boat heard in that look is judged by it an hour later at the soonest.</summary>
    const int AfterTheLook = 40;

    List<WaterCase> cases = new();

    public GameComponent_PhobosWaterCases(Game game) { }

    public static GameComponent_PhobosWaterCases? Current => RememberedPart.Of<GameComponent_PhobosWaterCases>(Verse.Current.Game);

    public List<WaterCase> Cases => cases;

    public override void GameComponentTick()
    {
        if (cases.Count > 0 && Find.TickManager.TicksGame % GenDate.TicksPerHour == AfterTheLook) WaterCases.Hour(this);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref cases, "PhobosWaterCases", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        cases ??= new List<WaterCase>();
        cases.RemoveAll(static one => one?.boat == null || one.owner == null);
    }
}

/// <summary>
/// A boat caught under in another side's water, step by step (Framework 0.974.0; WM23 and WM24 in docs/development/strategic-submarine-world.md): a listener of theirs hears
/// her there, they challenge her, she leaves or comes up within her hours, or they take her in to a port, look her over, and give her back. The rules are
/// <see cref="ForeignWaterRule"/>'s, whose water it is <see cref="ForeignWaters"/>'s; what follows for a side's trust, its ledger and the news hangs on
/// <see cref="ForeignWaters.Settled"/>.
/// <para>Held, she stays the convoy she is, moved to their town's tile, so her people, her cargo and the save need nothing new (an agent's choice, for the owner to
/// revise). No order moves her until her day.</para>
/// <para>Only the colony's own boats are challenged: no other side's boat sails yet, and only the colony reads letters. Its coast watches the same way, and its crews are
/// told of what they hear (<see cref="SeaFindingHosts"/>).</para>
/// <para>Cost: nothing while no boat has been caught; then a few reads an hour for each.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class WaterCases
{
    static WaterCases()
    {
        SeaFinding.AddHearer(Heard);
        // A boat held at a port makes no call there (Framework 0.980.0).
        PortCalls.HeldThere = static caravan => HeldUnder(caravan) != null;
    }

    static ForeignWaterFigures F => ForeignWaters.F;

    static int Now => Find.TickManager.TicksGame;

    // ---- Asked by others ----

    /// <summary>The case this convoy is held under, or null.</summary>
    public static WaterCase? HeldUnder(Caravan? caravan)
    {
        if (caravan == null || GameComponent_PhobosWaterCases.Current is not { Cases: { Count: > 0 } cases }) return null;
        foreach (WaterCase one in cases)
            if (one.stage == WaterStage.Held && one.Caravan == caravan) return one;
        return null;
    }

    /// <summary>Why a boat can do nothing on her own now, or null: she is held at a port of theirs.</summary>
    public static string? HeldWhy(VehiclePawn boat) =>
        GameComponent_PhobosWaterCases.Current is { Cases.Count: > 0 } && HeldUnder(boat.GetVehicleCaravan()) is { } one ? HeldWhy(one) : null;

    public static string HeldWhy(WaterCase one) =>
        "PhobosWater_Held".Translate(one.boat!.LabelShort.Named("VEHICLE"), PortName(one).Named("PORT"), one.owner!.Name.Named("FACTION"), Days(one.until - Now)).Resolve();

    /// <summary>The line a convoy shows of it, or null.</summary>
    public static string? InspectLine(Caravan caravan)
    {
        if (GameComponent_PhobosWaterCases.Current is not { Cases: { Count: > 0 } cases }) return null;
        foreach (WaterCase one in cases)
        {
            if (one.Caravan != caravan || one.stage == WaterStage.Challenged && AsksNothing(one)) continue;
            return one.stage == WaterStage.Held ? HeldWhy(one)
                : "PhobosWater_HoursLeft".Translate(one.boat!.LabelShort.Named("VEHICLE"), one.owner!.Name.Named("FACTION"), Time(one.until - Now)).Resolve();
        }
        return null;
    }

    static string PortName(WaterCase one) => one.port?.Label ?? one.place;

    internal static NamedArgument Time(int ticks) => Mathf.Max(ticks, GenDate.TicksPerHour).ToStringTicksToPeriod().Named("TIME");

    static NamedArgument Days(int ticks) => Mathf.Max(ticks, GenDate.TicksPerHour).ToStringTicksToPeriodVague(vagueMin: false).Named("TIME");

    // ---- Caught ----

    /// <summary>A listener at sea or on a coast heard a vessel: if she is a boat of the colony's, under in that side's own water and without its leave, they challenge her.</summary>
    static void Heard(SeaHearing hearing, bool news)
    {
        if (hearing.Listener.Faction is not { IsPlayer: false } owner || hearing.Vessel.Thing is not VehiclePawn { Faction.IsPlayer: true } boat) return;
        if (!ForeignWaterRule.Breach(hearing.Vessel.DepthMetres, ForeignWaters.ClosedTo(boat.Faction, hearing.Vessel.Tile) == owner, passageGranted: false)) return;
        Challenge(boat, owner, hearing.Vessel.Tile);
    }

    /// <summary>They challenge her, unless they already have: one case for a convoy and a side. False when nothing was begun.</summary>
    public static bool Challenge(VehiclePawn boat, Faction owner, PlanetTile tile)
    {
        if (GameComponent_PhobosWaterCases.Current is not { } store || boat.GetVehicleCaravan() is not { } caravan) return false;
        if (store.Cases.Any(one => one.owner == owner && one.Caravan == caravan)) return false;
        var fresh = new WaterCase
        {
            boat = boat, owner = owner, place = Territory.TownAt(tile)?.Label ?? owner.Name, since = Now, until = Now + Mathf.RoundToInt(F.leaveHours * GenDate.TicksPerHour),
            byRadio = CanRadio(boat), asked = !owner.HostileTo(boat.Faction),
        };
        store.Cases.Add(fresh);
        KnownArms.Locate(owner, boat, KnowledgeDefOf.PhobosFramework_WayCaughtInWater, told: true, until: Now + Mathf.RoundToInt(F.knownHours * GenDate.TicksPerHour));
        if (Seen.Wants("vehicles.water-challenge", boat, Hostile(fresh) ? "enemy" : fresh.byRadio ? "radio" : "ping"))
            Seen.Note("vehicles.water-challenge", boat, owner.Name + ", off " + fresh.place, Hostile(fresh) ? "enemy" : fresh.byRadio ? "radio" : "ping");
        if (Hostile(fresh))
            Find.LetterStack.ReceiveLetter("PhobosWater_EnemyLabel".Translate(boat.LabelShort.Named("VEHICLE"), fresh.place.Named("PLACE")),
                (Launches(boat) ? "PhobosWater_EnemyText" : "PhobosWater_EnemyTextNoTubes").Translate(boat.LabelShort.Named("VEHICLE"), owner.Name.Named("FACTION"),
                    fresh.place.Named("PLACE"), Hours(F.knownHours)),
                LetterDefOf.ThreatSmall, caravan, owner);
        else
        {
            var letter = (ChoiceLetter_PhobosWaterChallenge)LetterMaker.MakeLetter(WaterDefOf.PhobosVehicleSystems_WaterChallenge);
            letter.Set(fresh);
            Find.LetterStack.ReceiveLetter(letter);
        }
        return true;
    }

    internal static NamedArgument Hours(float hours) => Mathf.RoundToInt(hours).Named("HOURS");

    static bool Hostile(WaterCase one) => one.owner!.HostileTo(one.boat!.Faction);

    /// <summary>Whether nothing is asked of her, so nothing follows: they are enemies, or were when they found her, or have become so since.</summary>
    internal static bool AsksNothing(WaterCase one) => !one.asked || Hostile(one);

    /// <summary>Whether she has tubes for them to learn of, and a place worth their while: any boat that dives is challenged, and only one that launches missiles is kept track of.</summary>
    static bool Launches(VehiclePawn boat) => KnownArms.Launchers(boat) > 0;

    // ---- What her people can do (WM24) ----

    /// <summary>Whether she can speak by radio where she is: on the surface, or with her masts up.</summary>
    static bool CanRadio(VehiclePawn boat) => Submersibles.CompOf(boat) is not { Down: true, MastsUp: false };

    /// <summary>Why an apology cannot be sent, or null: by her own radio, or by the colony's comms console.</summary>
    public static string? ApologyRefusal(WaterCase one) => one.apologised ? "PhobosWater_AlreadyApologised".Translate(one.owner!.Name.Named("FACTION")).Resolve()
        : CanRadio(one.boat!) || CommsConsoleUtility.PlayerHasPoweredCommsConsole() ? null : "PhobosWater_NoRadio".Translate(one.boat!.LabelShort.Named("VEHICLE")).Resolve();

    public static void Apologise(WaterCase one)
    {
        if (ApologyRefusal(one) != null) return;
        one.apologised = true;
        Tell("PhobosWater_ToldApology", one, MessageTypeDefOf.NeutralEvent);
    }

    /// <summary>Why a call of distress would not be believed, or null: her own plant has to show it (WM21), and they look at her as she lies.</summary>
    public static string? DistressRefusal(WaterCase one)
    {
        VehiclePawn boat = one.boat!;
        CompPhobosSubmersible? dive = Submersibles.CompOf(boat);
        if (dive is { Down: true }) return "PhobosWater_DistressUnder".Translate(boat.LabelShort.Named("VEHICLE")).Resolve();
        return InDistress(one, dive) ? null : "PhobosWater_NoDistress".Translate(boat.LabelShort.Named("VEHICLE")).Resolve();
    }

    static bool InDistress(WaterCase one, CompPhobosSubmersible? dive)
    {
        VehiclePawn boat = one.boat!;
        bool flat = dive != null && !DiveRule.EnoughToDive(dive.Reserve, dive.Capacity, dive.Props.minimumReserveShare);
        bool floods = HullHits.Floods && HullHits.Of(boat)?.Floods.Any(static room => room.holeCm2 > 0 || room.waterM3 > 0.01) == true;
        return ForeignWaterRule.InDistress(dive is { Down: true }, flat, floods, AttachedFires.OnFire(boat), !CanMove(one));
    }

    static bool CanMove(WaterCase one) => one.Caravan is { } caravan && !caravan.VehicleCantMove && !caravan.OutOfFuel;

    /// <summary>Their coastguard saw it was so: she may lie there, and nothing is held against the colony.</summary>
    public static void Distress(WaterCase one)
    {
        if (DistressRefusal(one) != null) return;
        Tell("PhobosWater_ToldDistress", one, MessageTypeDefOf.PositiveEvent);
        Close(one);
    }

    /// <summary>Whether they are a side that would take her in: the setting is on, they are no enemies, and they have a port to take her to.</summary>
    public static bool WouldHold(WaterCase one) => ForeignWaters.HoldsBoats && !Hostile(one) && NearestPort(one) != null;

    /// <summary>Why she cannot come up and wait for them, or null.</summary>
    public static string? WaitRefusal(WaterCase one) => Submersibles.CompOf(one.boat!) is { Down: true } dive ? dive.SurfaceOrderRefusal() : null;

    /// <summary>She comes up and waits for them; they come within the hour.</summary>
    public static void WaitForThem(WaterCase one)
    {
        if (WaitRefusal(one) != null || one.Caravan is not { } caravan) return;
        foreach (VehiclePawn vehicle in caravan.VehiclesListForReading) Submersibles.CompOf(vehicle)?.Surface();
        caravan.vehiclePather.StopDead();
        one.waits = true;
        Tell("PhobosWater_ToldWaits", one, MessageTypeDefOf.NeutralEvent);
    }

    // ---- By the hour ----

    internal static void Hour(GameComponent_PhobosWaterCases store)
    {
        foreach (WaterCase one in store.Cases.ToList())
        {
            if (one.boat is not { Destroyed: false } || one.owner is not { defeated: false })
            {
                // Lost, or there is nobody left to answer to.
                if (one.stage == WaterStage.Held && one.Caravan != null) Free(one, "PhobosWater_FreedGone");
                else store.Cases.Remove(one);
            }
            else if (one.stage == WaterStage.Held) HourHeld(one);
            else HourChallenged(one);
        }
    }

    static void HourChallenged(WaterCase one)
    {
        if (AsksNothing(one))
        {
            // Heard again once her hours are up, she is a new find.
            if (Now >= one.until) Close(one);
            return;
        }
        // A treaty of passage or an alliance made since: nobody minds any more.
        if (ForeignWaters.Grants(one.owner!, one.boat!.Faction))
        {
            Tell("PhobosWater_ToldGranted", one, MessageTypeDefOf.PositiveEvent);
            Close(one);
            return;
        }
        CompPhobosSubmersible? dive = Submersibles.CompOf(one.boat);
        VehicleCaravan? caravan = one.Caravan;
        bool inWater = caravan != null && ForeignWaters.ClosedTo(one.boat.Faction, caravan.Tile) == one.owner;
        bool canLeave = ForeignWaterRule.CanLeave(CanMove(one), dive != null && dive.DiveRefusal() == null);
        WaterStep step = ForeignWaterRule.After(inWater, dive is { Down: true }, canLeave, one.waits, Now >= one.until, WouldHold(one));
        switch (step)
        {
            case WaterStep.SeenOut:
                Settle(one, WaterEnd.SeenOut);
                Tell(inWater ? "PhobosWater_ToldFlagShown" : "PhobosWater_ToldSeenOut", one, MessageTypeDefOf.NeutralEvent);
                Close(one);
                break;
            case WaterStep.StillThere:
                Settle(one, WaterEnd.StillThere);
                Tell("PhobosWater_ToldStillThere", one, MessageTypeDefOf.NegativeEvent);
                Close(one);
                break;
            case WaterStep.Held:
                Hold(one);
                break;
        }
    }

    static void Settle(WaterCase one, WaterEnd end, float days = 0)
    {
        PlanetTile where = one.Caravan?.Tile ?? one.boat!.Tile;
        ForeignWaters.Settle(new WaterWord(one.owner!, one.boat!, end, one.place, end == WaterEnd.Returned ? 0f : ForeignWaterRule.TrustShare(one.apologised, F), PortName(one), days), where);
    }

    static void Close(WaterCase one) => GameComponent_PhobosWaterCases.Current?.Cases.Remove(one);

    // ---- Held, and given back (WM23) ----

    static Settlement? NearestPort(WaterCase one)
    {
        if (one.Caravan is not { } caravan) return null;
        Settlement? best = null;
        float nearest = float.PositiveInfinity;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction != one.owner || town.Destroyed || !WorldPlaces.SameLayer(town.Tile, caravan.Tile) || !Ports.Is(town) || TownHolders.Occupied(town)) continue;
            float tiles = WorldPlaces.TilesApart(town.Tile, caravan.Tile);
            if (tiles >= nearest) continue;
            nearest = tiles;
            best = town;
        }
        return best;
    }

    /// <summary>They take her in to their nearest port, with her people aboard, and go through her: they know her tubes and what is in them. False when she cannot be held.</summary>
    public static bool Hold(WaterCase one)
    {
        if (one.Caravan is not { } caravan || NearestPort(one) is not { } port) return false;
        float days = ForeignWaterRule.HeldDays(one.owner!.GoodwillWith(one.boat!.Faction), F);
        one.port = port;
        // Booked where she was caught, before she is moved.
        Settle(one, WaterEnd.Held, days);
        one.stage = WaterStage.Held;
        one.until = Now + Mathf.RoundToInt(days * GenDate.TicksPerDay);
        Move(caravan, port.Tile);
        LookOver(one);
        Find.LetterStack.ReceiveLetter("PhobosWater_HeldLabel".Translate(one.boat.LabelShort.Named("VEHICLE"), port.Label.Named("PORT")),
            (Launches(one.boat) ? "PhobosWater_HeldText" : "PhobosWater_HeldTextNoTubes").Translate(one.boat.LabelShort.Named("VEHICLE"), one.owner.Name.Named("FACTION"), port.Label.Named("PORT"), Days(one.until - Now),
                F.silverPerPayment.Named("SILVER"), Mathf.RoundToInt(F.daysPerPayment).Named("DAYS")),
            LetterDefOf.NegativeEvent, caravan, one.owner);
        return true;
    }

    /// <summary>They know her from end to end, and where she lies, until a day after she is given back.</summary>
    static void LookOver(WaterCase one)
    {
        PhobosWayOfLearningDef way = KnowledgeDefOf.PhobosFramework_WayHeldHer;
        if (KnownArms.Launchers(one.boat) == 0) return;
        int tubes = KnownArms.Counted(one.boat);
        KnownArms.Locate(one.owner, one.boat, way, told: true, tubes, one.until + Mathf.RoundToInt(F.knownHours * GenDate.TicksPerHour));
        KnownArms.Learn(one.owner, one.boat, way, told: true, tubes, KnownArms.LoadsOf(one.boat));
    }

    internal static void Move(VehicleCaravan caravan, PlanetTile to)
    {
        caravan.vehiclePather.StopDead();
        caravan.Tile = to;
        caravan.Notify_VehicleTeleported();
        caravan.vehiclePather.StopDead();
    }

    static void HourHeld(WaterCase one)
    {
        if (one.Caravan is not { } caravan)
        {
            Close(one);
            return;
        }
        if (one.port is not { Destroyed: false } port || port.Faction != one.owner) Free(one, "PhobosWater_FreedGone");
        else if (Hostile(one)) Free(one, "PhobosWater_FreedWar");
        else if (!ForeignWaters.HoldsBoats || ForeignWaters.Grants(one.owner!, one.boat!.Faction) || Now >= one.until) Return(one);
        else Feed(caravan);
    }

    /// <summary>Her people eat at their table, not from her stores.</summary>
    static void Feed(VehicleCaravan caravan)
    {
        foreach (Pawn pawn in caravan.PawnsListForReading.Concat(caravan.VehiclesListForReading.SelectMany(static vehicle => vehicle.AllPawnsAboard)).Distinct())
            if (pawn is not VehiclePawn && pawn.needs?.food is { } food && food.CurLevelPercentage < FedShare) food.CurLevelPercentage = FedShare;
    }

    /// <summary>How well her people are fed there, as a share of full [A]: above where anyone gets hungry.</summary>
    const float FedShare = 0.6f;

    /// <summary>They give her back at the port, and she may sail.</summary>
    public static void Return(WaterCase one)
    {
        if (one.Caravan is not { } caravan) return;
        one.until = Now;
        LookOver(one);
        Settle(one, WaterEnd.Returned, (Now - one.since) / (float)GenDate.TicksPerDay);
        Close(one);
        Afloat(caravan);
        Find.LetterStack.ReceiveLetter("PhobosWater_ReturnedLabel".Translate(one.boat!.LabelShort.Named("VEHICLE")),
            (Launches(one.boat) ? "PhobosWater_ReturnedText" : "PhobosWater_ReturnedTextNoTubes").Translate(one.boat.LabelShort.Named("VEHICLE"), one.owner!.Name.Named("FACTION"), PortName(one).Named("PORT"), Hours(F.knownHours)),
            LetterDefOf.PositiveEvent, caravan, one.owner);
    }

    /// <summary>Nobody holds her any more, though nobody gave her back: her port has fallen, or it has come to war.</summary>
    static void Free(WaterCase one, string key)
    {
        VehicleCaravan caravan = one.Caravan!;
        Close(one);
        Afloat(caravan);
        Find.LetterStack.ReceiveLetter("PhobosWater_FreedLabel".Translate(one.boat!.LabelShort.Named("VEHICLE")),
            key.Translate(one.boat.LabelShort.Named("VEHICLE"), one.owner!.Name.Named("FACTION"), PortName(one).Named("PORT")), LetterDefOf.NeutralEvent, caravan);
    }

    /// <summary>A port's own tile is dry land to a convoy whose boats may not follow a road or a coast: then she lies on the water beside it.</summary>
    static void Afloat(VehicleCaravan caravan)
    {
        if (!caravan.vehiclePather.IsPassable(caravan.Tile) && TileSea.WaterFor(caravan.Tile) is { Valid: true } water) Move(caravan, water);
        PortCalls.NoCallHere(caravan);
    }

    // ---- Paid for (WM24) ----

    static IEnumerable<Thing> SilverAboard(Caravan caravan) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(static thing => thing.def == ThingDefOf.Silver);

    static Map? Payer => Find.Maps.Where(static map => map.IsPlayerHome).FirstOrDefault(static map => TradeUtility.ColonyHasEnoughSilver(map, F.silverPerPayment));

    /// <summary>Why nothing can be paid now, or null: her own silver, or a home's that lies by a trade beacon.</summary>
    public static string? PayRefusal(WaterCase one) => one.Caravan is { } caravan && (Stacks.Count(SilverAboard(caravan)) >= F.silverPerPayment || Payer != null) ? null
        : "PhobosWater_NoSilver".Translate(F.silverPerPayment.Named("SILVER")).Resolve();

    /// <summary>One payment: some days fewer. The last of them brings her back at once.</summary>
    public static void Pay(WaterCase one)
    {
        if (one.stage != WaterStage.Held || PayRefusal(one) != null || one.Caravan is not { } caravan) return;
        if (Stacks.Count(SilverAboard(caravan)) >= F.silverPerPayment) Stacks.Spend(SilverAboard(caravan), F.silverPerPayment);
        else TradeUtility.LaunchSilver(Payer!, F.silverPerPayment);
        one.until -= Mathf.RoundToInt(F.daysPerPayment * GenDate.TicksPerDay);
        if (Seen.Wants("vehicles.water-paid", one.boat, "paid")) Seen.Note("vehicles.water-paid", one.boat, one.owner!.Name, "paid");
        if (one.until <= Now) Return(one);
        else Messages.Message("PhobosWater_ToldPaid".Translate(one.boat!.LabelShort.Named("VEHICLE"), one.owner!.Name.Named("FACTION"), Days(one.until - Now)).Resolve(), caravan,
            MessageTypeDefOf.PositiveEvent, historical: false);
    }

    static void Tell(string key, WaterCase one, MessageTypeDef type) =>
        VehicleNotices.Send(key.Translate(one.boat!.LabelShort.Named("VEHICLE"), one.owner!.Name.Named("FACTION"), one.place.Named("PLACE"), Hours(F.leaveHours)).Resolve(),
            one.Caravan is { } caravan ? new LookTargets(caravan) : new LookTargets(one.boat), type);
}

[DefOf]
public static class WaterDefOf
{
    public static LetterDef PhobosVehicleSystems_WaterChallenge = null!;

    static WaterDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(WaterDefOf));
}
