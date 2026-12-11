using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;
using Phobos.Framework.WorldMap;

namespace Phobos.VehicleSystems;

/// <summary>A contract chosen for a quest: what is asked, how much, and its worth.</summary>
public sealed class ContractOffer
{
    public PhobosContractDef Def = null!;
    public ThingDef? Thing;
    public float Amount;
    public float Value;
    /// <summary>SeaCargo: the coastal town the goods are fetched from.</summary>
    public Settlement? Source;
}

/// <summary>
/// Settlements' contracts for the player's vehicles (Framework 0.308.0; docs/development/vehicle-contracts.md; EM45 with EM9; the owner's
/// cards of 26 Nov 2026: all seven kinds, the game's own rewards, a caravan that stays for the work, and a frequency the player sets).
/// Every rule is here: which vehicles fit, what is offered, handing over a delivery and the work on site. The settlement's comp and the
/// quest's nodes only ask.
/// </summary>
public static class Contracts
{
    /// <summary>Ticks between two steps of work on site (a tenth of an hour).</summary>
    public const int WorkInterval = 250;
    /// <summary>Skill experience a working hand gains for each tick of work (agent's figure, about half a mining job's).</summary>
    public const float LearnPerTick = 0.04f;
    /// <summary>The quest that offers contracts.</summary>
    public const string QuestDefName = "PhobosVehicleContract";

    // ---- Which vehicles fit ----

    /// <summary>Whether this vehicle can do this contract: it carries the comp named, and for a fluid, a tank that can hold it.</summary>
    public static bool Fits(PhobosContractDef def, VehiclePawn vehicle)
    {
        // WB19: cargo by sea goes in any boat, whoever made her.
        if (def.kind == ContractKind.SeaCargo) return Moorings.IsBoat(vehicle);
        if (def.vehicleComp != null)
        {
            if (!vehicle.AllComps.Any(c => def.vehicleComp.IsInstanceOfType(c))) return false;
        }
        else if (vehicle.GetComp<CompPhobosVehicleSystems>() == null)
        {
            return false;
        }
        if (def.kind == ContractKind.DeliverFluid)
            return def.fluid != null && vehicle.GetComp<CompPhobosTank>() is { } tank && tank.ContentsChoices().Contains(def.fluid);
        return true;
    }

    /// <summary>The player's vehicles on their maps and in their caravans, towed trailers too: what the storyteller asks of before offering.</summary>
    public static IEnumerable<VehiclePawn> PlayerVehicles()
    {
        foreach (Map map in Find.Maps)
        {
            foreach (VehiclePawn vehicle in MapVehicles.Players(map)) yield return vehicle;
        }
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan.Faction != Faction.OfPlayer) continue;
            foreach (VehiclePawn vehicle in TankLarder.Vehicles(caravan)) yield return vehicle;
        }
    }

    /// <summary>The most this contract may ask: the largest fitting tank for a fluid, no cap for the rest.</summary>
    static float Most(PhobosContractDef def, List<VehiclePawn> fitting)
    {
        if (def.kind != ContractKind.DeliverFluid) return float.MaxValue;
        return fitting.Max(v => v.GetComp<CompPhobosTank>()?.Capacity ?? 0f);
    }

    // ---- What is offered ----

    /// <summary>
    /// A contract the player could do, chosen by its kind's weight, or null when none fits: no vehicle of the player's can do any kind, or a
    /// fluid's largest tank is too small for one step.
    /// </summary>
    public static ContractOffer? Pick(bool onSite, Faction? asker, Settlement? place = null)
    {
        List<VehiclePawn> fleet = PlayerVehicles().ToList();
        var choices = new List<(ContractOffer offer, float weight)>();
        foreach (PhobosContractDef def in DefDatabase<PhobosContractDef>.AllDefsListForReading)
        {
            if (def.selectionWeight <= 0f || def.OnSite != onSite) continue;
            if (def.minTechLevel != TechLevel.Undefined && (asker == null || asker.def.techLevel < def.minTechLevel)) continue;
            if (def.kind == ContractKind.TowVehicle && (asker == null || StrandedDesignFor(asker) == null)) continue;
            List<VehiclePawn> fitting = def.needsVehicle ? fleet.Where(v => Fits(def, v)).ToList() : fleet;
            if (def.needsVehicle && fitting.Count == 0) continue;
            Settlement? source = null;
            if (def.kind == ContractKind.SeaCargo && (place == null || (source = CargoSource(def, place, fitting)) == null)) continue;
            float amount = ContractRule.Amount(def.amountRange.RandomInRange, def.needsVehicle ? Most(def, fitting) : float.MaxValue, def.step);
            if (amount <= 0f) continue;
            ThingDef? thing = def.things.Count > 0 ? def.things.RandomElement() : null;
            choices.Add((new ContractOffer { Def = def, Thing = thing, Amount = amount, Value = ContractRule.Value(amount, PerUnit(def, thing)), Source = source }, def.selectionWeight));
        }
        return choices.Count == 0 ? null : choices.RandomElementByWeight(c => c.weight).offer;
    }

    // ---- At a place on the world map: the stranded vehicle and the casualty (Framework 0.311.0) ----

    /// <summary>
    /// A land vehicle of ours (with the systems) a settlement of this faction could own: no more advanced than the faction (a design with no
    /// tech level counts as industrial), never a trailer. Null when there is none.
    /// </summary>
    public static VehicleDef? StrandedDesignFor(Faction faction) => DefDatabase<VehicleDef>.AllDefsListForReading
        .Where(d => d.type == VehicleType.Land && !LoadoutSelector.IsTrailer(d) && d.GetCompProperties<CompProperties_PhobosVehicleSystems>() != null
            && (d.techLevel == TechLevel.Undefined ? TechLevel.Industrial : d.techLevel) <= faction.def.techLevel)
        .RandomElementWithFallback();

    /// <summary>
    /// What waits at the place: the faction's broken-down vehicle, a part that moves it wrecked and some fuel left, or one of its people,
    /// made new so it is never a leader or anyone the player knows. Returns it with the words for the quest (the vehicle and its wrecked part,
    /// or the person), or null when nothing could be made.
    /// </summary>
    public static Pawn? MakeTarget(PhobosContractDef def, Faction faction, out string words)
    {
        words = "";
        if (def.kind == ContractKind.Casualty)
        {
            PawnKindDef kind = faction.def.basicMemberKind ?? faction.RandomPawnKind();
            Pawn person = PawnGenerator.GeneratePawn(kind, faction);
            words = "PhobosContract_CasualtyWords".Translate(person.LabelShort.Named("PERSON")).Resolve();
            return person;
        }
        if (StrandedDesignFor(faction) is not { } design) return null;
        VehiclePawn vehicle = VehicleSpawner.GenerateVehicle(design, faction);
        if (vehicle == null) return null;
        if (vehicle.CompFueledTravel is { } fuel) fuel.Refuel(fuel.FuelCapacity * StrandedFuelShare);
        string part = Strand(vehicle);
        words = "PhobosContract_StrandedWords".Translate(vehicle.LabelShort.Named("VEHICLE"), part.Named("PART")).Resolve();
        return vehicle;
    }

    /// <summary>The fuel a stranded vehicle is left with, so once mended it can drive home (agent's figure).</summary>
    public const float StrandedFuelShare = 0.4f;

    /// <summary>
    /// Wrecks the parts that move it, most important first, until it cannot move: one is usually enough. Returns the first part's name, the
    /// named part from the fault table EM9 asks for.
    /// </summary>
    static string Strand(VehiclePawn vehicle)
    {
        string? first = null;
        foreach (VehicleComponent part in vehicle.statHandler.components
                     .Where(c => c.props.categories?.Contains(VehicleStatDefOf.MoveSpeed) == true)
                     .OrderByDescending(c => c.props.priorityStatEfficiency).ThenByDescending(c => c.MaxHealth).ToList())
        {
            part.SetHealth(0f);
            first ??= part.props.label ?? part.props.key;
            if (Mobility.Stopped(vehicle)) break;
        }
        return first ?? vehicle.LabelShort;
    }

    /// <summary>
    /// The player takes it into their care for the contract: the target joins the player's faction while the settlement's own is kept on the
    /// contract, so it can be rescued, carried, winched, mended and taken in a caravan as the player's own (the game lets only the player's
    /// people and prisoners into a caravan). It goes back at the hand-over, or when the quest ends any other way.
    /// </summary>
    public static void TakeIntoCare(Pawn target)
    {
        if (target.Faction != Faction.OfPlayer) target.SetFaction(Faction.OfPlayer);
    }

    /// <summary>
    /// Sends the target back to its own: out of any vehicle, caravan, tow or map, back to its faction, into the world. Nothing happens to one
    /// already gone back, dead or destroyed.
    /// </summary>
    public static void SendHome(Pawn? target, Faction? home)
    {
        if (target == null || target.Dead || target.Destroyed || target.Faction != Faction.OfPlayer) return;
        if (target is VehiclePawn vehicle)
        {
            foreach (Pawn rider in vehicle.AllPawnsAboard.ToList()) vehicle.DisembarkPawn(rider);
            foreach (Caravan caravan in Find.WorldObjects.Caravans)
            {
                if (caravan.PawnsListForReading.Contains(vehicle))
                {
                    caravan.RemovePawn(vehicle);
                    break;
                }
                if (caravan is VehicleCaravan convoy
                    && convoy.VehiclesListForReading.FirstOrDefault(v => CompPhobosHitch.TowedAlong(v) == vehicle)?.GetComp<CompPhobosHitch>() is { } hitch)
                {
                    hitch.LetGoHeld();
                    break;
                }
            }
        }
        else
        {
            if (target.GetVehicle() is { } carrier) carrier.DisembarkPawn(target);
            target.GetCaravan()?.RemovePawn(target);
        }
        if (target.Spawned) target.DeSpawn();
        if (home != null && !home.defeated) target.SetFaction(home);
        if (!target.IsWorldPawn()) Find.WorldPawns.PassToWorld(target, PawnDiscardDecideMode.Decide);
    }

    /// <summary>Whether the caravan has the target with it: among its people or vehicles, aboard one of its vehicles, or in its tow.</summary>
    static bool HasWithIt(Caravan caravan, Pawn target) =>
        caravan.PawnsListForReading.Contains(target) || Hitches.InTow(caravan).Contains(target)
        || (target.GetVehicle() is { } carrier && TankLarder.Vehicles(caravan).Contains(carrier));

    /// <summary>Why the caravan cannot hand the target over now, in-world, or null.</summary>
    public static string? HandOverRefusal(WorldObjectComp_PhobosContract contract, Caravan caravan)
    {
        Pawn? target = contract.target;
        if (target == null || target.Dead || target.Destroyed) return "PhobosContract_TargetLost".Translate().Resolve();
        if (!HasWithIt(caravan, target))
            return (target is VehiclePawn ? "PhobosContract_NoVehicleWithIt" : "PhobosContract_NoCasualtyWithIt").Translate(target.LabelShort.Named("TARGET")).Resolve();
        if (target is VehiclePawn vehicle && caravan is VehicleCaravan convoy && convoy.VehiclesListForReading.Count == 1 && convoy.VehiclesListForReading[0] == vehicle)
            return "PhobosContract_LastVehicle".Translate(vehicle.LabelShort.Named("TARGET")).Resolve();
        return null;
    }

    /// <summary>Hands the target over at the settlement and closes the contract.</summary>
    public static void HandOver(WorldObjectComp_PhobosContract contract, Caravan caravan)
    {
        if (contract.def == null || !contract.Active || HandOverRefusal(contract, caravan) != null) return;
        Pawn target = contract.target!;
        SendHome(target, contract.home);
        Messages.Message("PhobosContract_HandedOver".Translate(target.LabelShort.Named("TARGET"), contract.parent.LabelCap.Named("SETTLEMENT")),
            caravan, MessageTypeDefOf.PositiveEvent, historical: false);
        Done(contract, caravan, null);
    }

    /// <summary>
    /// Every game hour, for a stranded vehicle in the player's care: once it can move again, it is driven home by its own people and the
    /// contract is met where it stands (the owner's card of 26 Nov 2026: tow it home or mend it on the spot).
    /// </summary>
    public static void CheckMended(WorldObjectComp_PhobosContract contract)
    {
        if (contract.target is not VehiclePawn vehicle || !vehicle.Spawned || vehicle.Faction != Faction.OfPlayer || vehicle.Destroyed) return;
        if (Mobility.Stopped(vehicle)) return;
        Map map = vehicle.Map;
        IntVec3 at = vehicle.Position;
        string label = vehicle.LabelShort;
        SendHome(vehicle, contract.home);
        Messages.Message("PhobosContract_Mended".Translate(label.Named("TARGET"), contract.parent.LabelCap.Named("SETTLEMENT")), new TargetInfo(at, map),
            MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.Wants("vehicles.contract-mended")) Seen.Note("vehicles.contract-mended", null, label + " for " + contract.parent.Label);
        Done(contract, null, null);
    }

    /// <summary>Silver a unit is worth: the Def's figure, else the thing's market value, else the fluid's item's market value a unit.</summary>
    static float PerUnit(PhobosContractDef def, ThingDef? thing)
    {
        if (def.valuePerUnit > 0f) return def.valuePerUnit;
        if (thing != null) return thing.BaseMarketValue;
        if (def.fluid?.ports.OfType<Port_Items>().FirstOrDefault(p => p.thing != null) is { } port && port.unitsPerItem > 0f)
            return port.thing!.BaseMarketValue / port.unitsPerItem;
        return 0f;
    }

    /// <summary>What is asked, in words: the Def's request with its amount and thing.</summary>
    public static string Request(PhobosContractDef def, ThingDef? thing, float amount)
    {
        string what = thing != null ? (amount == 1f ? thing.label : Find.ActiveLanguageWorker.Pluralize(thing.label, (int)amount))
            : def.fluid?.label ?? def.thingCategory?.label ?? "";
        return def.request.Formatted(amount.ToString("N0").Named("AMOUNT"), what.Named("THING")).Resolve();
    }

    // ---- Deliveries ----

    /// <summary>How much of the fluid the caravan's tanks hold, towed trailers too.</summary>
    static float FluidHeld(Caravan caravan, PhobosTankContentsDef fluid) =>
        TankLarder.Vehicles(caravan).Sum(v => v.GetComp<CompPhobosTank>()?.Compartments.Where(c => c.contents == fluid).Sum(c => c.amount) ?? 0f);

    /// <summary>Everything the caravan carries, its towed trailers' cargo too: a flatbed of stone counts.</summary>
    public static IEnumerable<Thing> Carried(Caravan caravan)
    {
        foreach (Thing thing in CaravanInventoryUtility.AllInventoryItems(caravan)) yield return thing;
        foreach ((VehiclePawn _, ThingOwner cargo) in Hitches.TowedCargo(caravan))
        {
            foreach (Thing thing in cargo) yield return thing;
        }
    }

    static bool Counts(WorldObjectComp_PhobosContract contract, Thing thing)
    {
        if (thing.GetRotStage() != RotStage.Fresh) return false;
        if (contract.thing != null) return thing.def == contract.thing;
        return contract.def?.thingCategory is { } category && thing.def.IsWithinCategory(category);
    }

    /// <summary>Whether goods or a fluid are handed over, so they may come in parts.</summary>
    public static bool IsDelivery(PhobosContractDef def) => def.kind is ContractKind.DeliverFluid or ContractKind.DeliverThings or ContractKind.SeaCargo;

    /// <summary>What of a delivery is still to come (Framework 0.415.0: a delivery may be handed over in parts).</summary>
    public static float Left(WorldObjectComp_PhobosContract contract) => ContractRule.Left(contract.amount, contract.done);

    /// <summary>How much of what is asked the caravan has with it.</summary>
    static float Held(WorldObjectComp_PhobosContract contract, Caravan caravan) =>
        contract.def is { kind: ContractKind.DeliverFluid, fluid: { } fluid } ? FluidHeld(caravan, fluid)
            : Stacks.Count(Carried(caravan).Where(t => Counts(contract, t)));

    /// <summary>What the caravan would hand over now: all that is left, or what it has.</summary>
    public static float HandOverNow(WorldObjectComp_PhobosContract contract, Caravan caravan) => ContractRule.HandOver(Left(contract), Held(contract, caravan));

    /// <summary>Why this caravan has nothing to hand over now, in-world, or null.</summary>
    public static string? FulfilRefusal(WorldObjectComp_PhobosContract contract, Caravan caravan)
    {
        if (contract.def is not { } def || HandOverNow(contract, caravan) > 0f) return null;
        if (def is { kind: ContractKind.DeliverFluid, fluid: { } fluid })
            return "PhobosContract_ShortFluid".Translate(0.ToString("N0").Named("HAVE"), Left(contract).ToString("N0").Named("WANT"),
                fluid.unitLabel.Named("UNIT"), fluid.label.Named("FLUID")).Resolve();
        return "PhobosContract_ShortThings".Translate(0.Named("HAVE"), Request(def, contract.thing, Left(contract)).Named("REQUEST")).Resolve();
    }

    /// <summary>Asks the player to confirm the hand-over, as the game's trade request does; of a part, with what becomes of it.</summary>
    public static void AskToFulfil(WorldObjectComp_PhobosContract contract, Caravan caravan)
    {
        if (contract.def is not { } def) return;
        if (FulfilRefusal(contract, caravan) is { } refused)
        {
            Messages.Message(refused, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        float now = HandOverNow(contract, caravan), after = ContractRule.Left(Left(contract), now);
        string request = Request(def, contract.thing, now);
        TaggedString text = after <= 0f
            ? "PhobosContract_FulfilConfirm".Translate(request.Named("REQUEST"), contract.parent.LabelCap.Named("SETTLEMENT"))
            : "PhobosContract_PartConfirm".Translate(request.Named("REQUEST"), contract.parent.LabelCap.Named("SETTLEMENT"),
                Request(def, contract.thing, after).Named("LEFT"), TimeLeft(contract).Named("TIME"));
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text, () => Fulfil(contract, caravan)));
    }

    /// <summary>How long the contract still runs, in words.</summary>
    public static string TimeLeft(WorldObjectComp_PhobosContract contract) => (contract.expiration - Find.TickManager.TicksGame).ToStringTicksToPeriod();

    /// <summary>Takes what is still to come, or as much of it as the caravan has, from its tanks or cargo; once all has come, the contract closes.</summary>
    public static void Fulfil(WorldObjectComp_PhobosContract contract, Caravan caravan)
    {
        PhobosContractDef? def = contract.def;
        if (def == null || !contract.Active || FulfilRefusal(contract, caravan) != null) return;
        float now = HandOverNow(contract, caravan);
        VehiclePawn? doneBy = null;
        if (def is { kind: ContractKind.DeliverFluid, fluid: { } fluid })
        {
            float left = now;
            foreach (VehiclePawn vehicle in TankLarder.Vehicles(caravan).ToList())
            {
                if (left <= 0f) break;
                if (vehicle.GetComp<CompPhobosTank>() is not { } tank) continue;
                float taken = tank.TakeOut(fluid, left, out _);
                if (taken > 0f) doneBy ??= vehicle;
                left -= taken;
            }
        }
        else
        {
            Stacks.Spend(Carried(caravan).Where(t => Counts(contract, t)), (int)now,
                stack => doneBy ??= stack.ParentHolder is Pawn_InventoryTracker { pawn: VehiclePawn carrier } ? carrier : null);
        }
        contract.done += now;
        // Cargo by sea brought in goes into the harbourmaster's ledger (Framework 0.592.0; WB59).
        if (def.kind == ContractKind.SeaCargo) HarbourLedger.Cargo(delivered: true, caravan, Request(def, contract.thing, now));
        if (Left(contract) <= 0f)
        {
            Done(contract, caravan, doneBy ?? FittingIn(def, caravan));
            return;
        }
        Messages.Message("PhobosContract_PartGiven".Translate(caravan.LabelCap.Named("CARAVAN"), Request(def, contract.thing, now).Named("REQUEST"),
            contract.parent.LabelCap.Named("SETTLEMENT"), Request(def, contract.thing, Left(contract)).Named("LEFT"), TimeLeft(contract).Named("TIME")), caravan,
            MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("vehicles.contract-part", doneBy, "given"))
            Seen.Note("vehicles.contract-part", doneBy, def.defName + ", " + contract.done + " of " + contract.amount, "given");
    }

    /// <summary>
    /// The quest is over with the contract still open. What was handed over of a delivery stays with the settlement, which thinks a little better of
    /// the player for it, in proportion; a faction turned hostile does not. From the quest's part.
    /// </summary>
    public static void EndedOpen(WorldObjectComp_PhobosContract contract)
    {
        if (contract.def is { } def && IsDelivery(def) && contract.done > 0f && !contract.parent.Destroyed
            && contract.parent.Faction is { defeated: false } faction && !faction.HostileTo(Faction.OfPlayer))
        {
            int goodwill = ContractRule.PartThanks(contract.done, contract.amount, DiplomacyTuning.Goodwill_QuestTradeRequestCompleted);
            string given = Request(def, contract.thing, contract.done);
            Messages.Message("PhobosContract_PartThanks".Translate(contract.parent.LabelCap.Named("SETTLEMENT"), given.Named("REQUEST")), contract.parent,
                MessageTypeDefOf.NeutralEvent, historical: false);
            FactionThanks.Give(faction, goodwill, HistoryEventDefOf.QuestGoodwillReward);
            if (Seen.Wants("vehicles.contract-part", null, "thanks"))
                Seen.Note("vehicles.contract-part", null, given + " for " + contract.parent.Label, "thanks", new[] { new KeyValuePair<string, double>("goodwill", goodwill) });
        }
        if (contract.def?.kind == ContractKind.SeaCargo) CargoNotBrought(contract);
        contract.Disable();
    }

    // ---- Cargo by sea (working boats, WB19; Framework 0.588.0) ----

    /// <summary>Goodwill the asking town takes off when goods it bought were collected and never brought, for the whole load [A]; in proportion for
    /// a part. About what failing the game's own trade request costs, as the town paid for goods it never saw.</summary>
    public const int CargoLostGoodwill = 15;

    /// <summary>Whether a town lies on a coast or a lake shore: a port (<see cref="Ports.Is"/>).</summary>
    public static bool OnCoast(Settlement town) => Ports.Is(town);

    /// <summary>
    /// The town the asking town buys the goods from: another town on a coast, of a faction not hostile to the player, within the Def's tiles, and
    /// reachable by sea from the asking town's water by one of the player's boats (Vehicle Framework's own world reachability). Null if none.
    /// </summary>
    public static Settlement? CargoSource(PhobosContractDef def, Settlement place, List<VehiclePawn> boats)
    {
        PlanetTile home = TileSea.WaterFor(place.Tile);
        if (!home.Valid || boats.Count == 0 || WorldVehiclePathGrid.Instance?.reachability is not { } reach) return null;
        List<VehicleDef> designs = boats.Select(b => b.VehicleDef).Distinct().ToList();
        var choices = new List<Settlement>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town == place || town.Faction == null || town.Faction == Faction.OfPlayer || town.Faction.HostileTo(Faction.OfPlayer)) continue;
            float tiles = Find.WorldGrid.ApproxDistanceInTiles(place.Tile, town.Tile);
            if (tiles < def.sourceTiles.min || tiles > def.sourceTiles.max) continue;
            PlanetTile water = TileSea.WaterFor(town.Tile);
            if (!water.Valid || !designs.Any(d => reach.CanReach(d, home, water))) continue;
            choices.Add(town);
        }
        return choices.RandomElementWithFallback();
    }

    /// <summary>Every open cargo contract whose goods wait at this town.</summary>
    public static IEnumerable<WorldObjectComp_PhobosContract> CargoWaitingAt(Settlement source)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.GetComponent<WorldObjectComp_PhobosContract>() is { Active: true, def.kind: ContractKind.SeaCargo } contract && contract.source == source)
                yield return contract;
        }
    }

    /// <summary>What of the goods is still to be collected.</summary>
    public static float ToCollect(WorldObjectComp_PhobosContract contract) => ContractRule.Left(contract.amount, contract.collected);

    /// <summary>Why this caravan cannot take the goods aboard here now, in-world, or null: it needs a boat, and room for the load.</summary>
    public static string? CollectRefusal(WorldObjectComp_PhobosContract contract, Caravan caravan)
    {
        if (contract.thing is not { } thing || ToCollect(contract) <= 0f) return "PhobosCargo_AllCollected".Translate().Resolve();
        if (caravan is not VehicleCaravan convoy || !convoy.VehiclesListForReading.Any(Moorings.IsBoat)) return "PhobosCargo_NoBoat".Translate().Resolve();
        float mass = ToCollect(contract) * thing.BaseMass;
        if (caravan.MassUsage + mass > caravan.MassCapacity)
            return "PhobosCargo_NoRoom".Translate(mass.ToStringMass().Named("MASS"), (caravan.MassCapacity - caravan.MassUsage).ToStringMass().Named("ROOM")).Resolve();
        return null;
    }

    /// <summary>Hands the goods to the caravan, made new as the selling town's stock, and says where they go.</summary>
    public static void Collect(WorldObjectComp_PhobosContract contract, Caravan caravan)
    {
        if (contract.thing is not { } def || !contract.Active || CollectRefusal(contract, caravan) != null) return;
        int count = (int)ToCollect(contract);
        int left = count;
        while (left > 0)
        {
            Thing stack = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
            stack.stackCount = System.Math.Min(left, def.stackLimit);
            left -= stack.stackCount;
            CaravanInventoryUtility.GiveThing(caravan, stack);
        }
        contract.collected += count;
        string what = Request(contract.def!, def, count);
        Messages.Message("PhobosCargo_Collected".Translate(caravan.LabelCap.Named("CARAVAN"), what.Named("REQUEST"), contract.parent.LabelCap.Named("SETTLEMENT")),
            caravan, MessageTypeDefOf.TaskCompletion, historical: false);
        HarbourLedger.Cargo(delivered: false, caravan, what);
        if (Seen.Wants("vehicles.cargo-collected", null, contract.def!.defName))
            Seen.Note("vehicles.cargo-collected", null, what + " for " + contract.parent.Label, contract.def.defName, new[] { new KeyValuePair<string, double>("count", count) });
    }

    /// <summary>The contract ended with goods collected and never brought: the asking town paid for them, and thinks the worse of the player.</summary>
    static void CargoNotBrought(WorldObjectComp_PhobosContract contract)
    {
        float lost = ContractRule.Left(contract.collected, contract.done);
        if (lost <= 0f || contract.amount <= 0f || contract.parent.Faction is not { defeated: false } faction || faction.HostileTo(Faction.OfPlayer)) return;
        int goodwill = (int)System.Math.Ceiling(CargoLostGoodwill * lost / contract.amount);
        Faction.OfPlayer.TryAffectGoodwillWith(faction, -goodwill, canSendMessage: true, canSendHostilityLetter: true, HistoryEventDefOf.QuestGoodwillReward);
        Messages.Message("PhobosCargo_NotBrought".Translate(contract.parent.LabelCap.Named("SETTLEMENT"), Request(contract.def!, contract.thing, lost).Named("REQUEST")),
            contract.parent, MessageTypeDefOf.NegativeEvent, historical: false);
    }

    // ---- Work on site ----

    /// <summary>
    /// Whether the caravan stands at the settlement: the game's own visit, and for a convoy not driving on, since the game reads only its own
    /// pather and Vehicle Framework drives a convoy with another (the depots read it the same way).
    /// </summary>
    public static bool AtSettlement(Caravan caravan, WorldObject settlement) =>
        CaravanVisitUtility.SettlementVisitedNow(caravan) == settlement && caravan is not VehicleCaravan { vehiclePather.MovingNow: true };

    /// <summary>The caravan's vehicle that can do the work, the one with the most fuel first.</summary>
    static VehiclePawn? FittingIn(PhobosContractDef def, Caravan caravan) =>
        TankLarder.Vehicles(caravan).Where(v => Fits(def, v)).OrderByDescending(v => v.CompFueledTravel?.Fuel ?? 0f).FirstOrDefault();

    /// <summary>The caravan's best hand for the work: a person fit to work, with the most of the contract's skill.</summary>
    static Pawn? BestHand(PhobosContractDef def, Caravan caravan) => CaravanHands.Best(caravan, def.skill);

    /// <summary>Why this caravan cannot do the work now, in-world, or null; with the vehicle and the hand that would.</summary>
    public static string? WorkRefusal(WorldObjectComp_PhobosContract contract, Caravan caravan, out VehiclePawn? vehicle, out Pawn? hand)
    {
        hand = null;
        vehicle = null;
        PhobosContractDef? def = contract.def;
        if (def == null) return null;
        vehicle = FittingIn(def, caravan);
        if (vehicle == null) return "PhobosContract_NoVehicle".Translate().Resolve();
        hand = BestHand(def, caravan);
        if (hand == null)
            return def.skill != null ? "PhobosContract_NoHand".Translate(def.skill.label.Named("SKILL")).Resolve() : "PhobosContract_NoHandAny".Translate().Resolve();
        if (def.fuelPerHour > 0f && vehicle.CompFueledTravel is { EmptyTank: true })
            return "PhobosContract_NoFuel".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
        return null;
    }

    /// <summary>Sets this caravan to the work; it goes on at each step while the caravan stays.</summary>
    public static void StartWork(WorldObjectComp_PhobosContract contract, Caravan caravan)
    {
        if (contract.def == null) return;
        if (WorkRefusal(contract, caravan, out _, out _) is { } refused)
        {
            Messages.Message(refused, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        contract.workCaravan = caravan;
        contract.heldUp = null;
        Messages.Message("PhobosContract_Started".Translate(caravan.LabelCap.Named("CARAVAN"), contract.def.working.Named("WORKING"),
            contract.parent.LabelCap.Named("SETTLEMENT")), caravan, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("vehicles.contract-work", null, contract.def.defName)) Seen.Note("vehicles.contract-work", null, contract.def.defName + " at " + contract.parent.Label, contract.def.defName);
    }

    /// <summary>The player's own stop: the work done so far is kept, for this caravan or another to finish.</summary>
    public static void StopWork(WorldObjectComp_PhobosContract contract)
    {
        Caravan? caravan = contract.workCaravan;
        contract.workCaravan = null;
        contract.heldUp = null;
        Messages.Message("PhobosContract_StoppedByOrder".Translate(contract.parent.LabelCap.Named("SETTLEMENT")), caravan, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>
    /// One step of work on site: the caravan must still be at the settlement; it rests at night unless the work goes on through it; the
    /// vehicle burns its own fuel and the best hand works at the pace of their skill, learning as they go. What holds the work up is said
    /// once, when it changes; the work picks up again by itself when it clears.
    /// </summary>
    public static void WorkStep(WorldObjectComp_PhobosContract contract)
    {
        PhobosContractDef? def = contract.def;
        Caravan? caravan = contract.workCaravan;
        if (def == null || caravan == null) return;
        if (caravan.Destroyed || !AtSettlement(caravan, contract.parent))
        {
            contract.workCaravan = null;
            contract.heldUp = null;
            if (!caravan.Destroyed)
                Messages.Message("PhobosContract_Left".Translate(caravan.LabelCap.Named("CARAVAN"), contract.parent.LabelCap.Named("SETTLEMENT")),
                    caravan, MessageTypeDefOf.CautionInput, historical: false);
            return;
        }
        if (!def.worksAtNight && caravan.NightResting) return;
        string? refused = WorkRefusal(contract, caravan, out VehiclePawn? vehicle, out Pawn? hand);
        if (refused != null || vehicle == null || hand == null)
        {
            if (refused != null && refused != contract.heldUp)
                Messages.Message("PhobosContract_HeldUp".Translate(contract.parent.LabelCap.Named("SETTLEMENT"), refused.Named("REASON")),
                    caravan, MessageTypeDefOf.CautionInput, historical: false);
            contract.heldUp = refused;
            return;
        }
        contract.heldUp = null;
        float hours = WorkInterval / (float)GenDate.TicksPerHour;
        float pace = def.skill != null ? ContractRule.Pace(hand.skills.GetSkill(def.skill).Level) : 1f;
        contract.done += hours * pace;
        if (def.fuelPerHour > 0f) vehicle.CompFueledTravel?.ConsumeFuel(def.fuelPerHour * hours);
        if (def.skill != null) hand.skills.Learn(def.skill, LearnPerTick * WorkInterval);
        if (contract.done >= contract.amount) Done(contract, caravan, vehicle);
    }

    // ---- Done ----

    /// <summary>
    /// The contract is met: the settlement's faction is pleased, as for the game's trade request, the quest hears it and pays its reward to
    /// the caravan, and the vehicle's logbook keeps it.
    /// </summary>
    static void Done(WorldObjectComp_PhobosContract contract, Caravan? caravan, VehiclePawn? vehicle)
    {
        PhobosContractDef def = contract.def!;
        string request = Request(def, contract.thing, contract.amount);
        if (contract.parent.Faction is { } faction)
            FactionThanks.Give(faction, DiplomacyTuning.Goodwill_QuestTradeRequestCompleted, HistoryEventDefOf.QuestGoodwillReward);
        if (vehicle != null) VehicleStory.Of(vehicle, ContractDefOf.PhobosLog_Contract, subject: contract.parent.Label, detail: request);
        else VehicleStory.Convoy(caravan, ContractDefOf.PhobosLog_Contract, subject: contract.parent.Label, detail: request);
        if (Seen.Wants("vehicles.contract-done", vehicle, def.kind.ToString()))
            Seen.Note("vehicles.contract-done", vehicle, def.defName + " for " + contract.parent.Label, def.kind.ToString());
        // A caravan named in the signal is where a quest that pays into the caravan puts its rewards; the site quest pays by drop pod.
        if (caravan != null)
            QuestUtility.SendQuestTargetSignals(contract.parent.questTags, SignalDone, contract.parent.Named("SUBJECT"), caravan.Named("CARAVAN"));
        else QuestUtility.SendQuestTargetSignals(contract.parent.questTags, SignalDone, contract.parent.Named("SUBJECT"));
        contract.Disable();
    }

    /// <summary>The signal a met contract sends its quest, as the game's trade request sends "TradeRequestFulfilled".</summary>
    public const string SignalDone = "PhobosContractDone";

    // ---- How often ----

    /// <summary>The quest that offers the contracts waiting at a place on the world map (Framework 0.311.0).</summary>
    public const string SiteQuestDefName = "PhobosVehicleSiteContract";

    /// <summary>Each contract quest's own weight, read once from its Def, which the setting scales.</summary>
    static readonly Dictionary<string, float> baseWeights = new();

    /// <summary>Sets the contract quests' weights from the setting: zero takes them out of the storyteller's choices and traders' alike.</summary>
    public static void ApplyFrequency()
    {
        foreach (string name in new[] { QuestDefName, SiteQuestDefName })
        {
            if (DefDatabase<QuestScriptDef>.GetNamedSilentFail(name) is not { } quest) continue;
            if (!baseWeights.TryGetValue(name, out float weight)) baseWeights[name] = weight = quest.rootSelectionWeight;
            quest.rootSelectionWeight = weight * VehicleSystemsMod.Settings.contractFrequency;
        }
    }
}

[DefOf]
public static class ContractDefOf
{
    public static Phobos.Framework.Persistence.PhobosLogEntryDef PhobosLog_Contract = null!;

    static ContractDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ContractDefOf));
}
