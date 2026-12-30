using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Machines;
using Phobos.Framework.Persistence;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using Vehicles;
using Verse;
using Verse.AI.Group;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>What a colonist is asked to do to a vehicle on a ship's deck.</summary>
public enum DeckChainOrder
{
    None,
    Chain,
    Unchain,
}

/// <summary>Lets colonists chain a vehicle down to a gravship's deck, so no jolt moves it (Framework 0.993.0). The Framework adds it in code to every vehicle
/// when Odyssey is there, so no Def needs it; written on a vehicle yourself it does the same, and is not added twice. It has no fields.</summary>
public class CompProperties_PhobosDeckChains : VehicleCompProperties
{
    public CompProperties_PhobosDeckChains() => compClass = typeof(CompPhobosDeckChains);
}

/// <summary>
/// Any vehicle, chained down to a gravship's deck by hand (Framework 0.993.0; docs/development/secured-aboard.md, SA4, SA5, SA8, SA9). Chained, no jolt moves it and
/// nothing of ours sends it anywhere; loose, <see cref="DeckSlides"/> slides it. The work is the low loader's (<see cref="DeckRule"/>). It is a comp of its own and not
/// a set-up: a chained vehicle still works, fires, loads and is repaired as it stands. Given to every vehicle at start-up with Odyssey, and only then. It never ticks.
/// </summary>
public class CompPhobosDeckChains : VehicleComp
{
    bool chained;
    DeckChainOrder order;

    public override bool TickByRequest => true;

    public bool Chained => chained;
    public DeckChainOrder Order => order;

    static bool Slides => VehicleSystemsMod.Settings.looseVehiclesSlide;

    /// <summary>Whether it stands on a ship's floor by its middle, as the game asks when it says what a gravship carries.</summary>
    public bool AboardShip => Vehicle.Spawned && ShipJolts.Aboard(Vehicle.Map, Vehicle.Position);

    /// <summary>Whether a jolt would slide it now: aboard, on its wheels, nothing holding it. The alert and the launch window name these.</summary>
    public bool Loose => Slides && !chained && AboardShip && !OnMapFlight.Airborne(Vehicle);

    /// <summary>The work of the order that waits, by the low loader's figures.</summary>
    public float Work => (float)DeckRule.Work(order == DeckChainOrder.Unchain, loaded: true, 0, DeckRule.ChainWork, DeckRule.UnchainWork, hydraulic: true, 1);

    /// <summary>Why it goes nowhere, or null: the same words for every order that would move it.</summary>
    public string? HoldRefusal => chained ? "PhobosDeckChains_Holds".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve() : null;

    /// <summary>The refusal of a vehicle's chains, noted for the test list; null when it has none on.</summary>
    public static string? RefusalOn(VehiclePawn vehicle)
    {
        if (vehicle.GetComp<CompPhobosDeckChains>() is not { HoldRefusal: { } held }) return null;
        Seen.Note("vehicles.deck.chains-refused", vehicle);
        return held;
    }

    /// <summary>Why it cannot be chained down now, or null. Taking the chains off is always possible.</summary>
    public string? ChainRefusal()
    {
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        if (OnMapFlight.Airborne(Vehicle)) return "PhobosDeckChains_InTheAir".Translate(name).Resolve();
        if (VehicleMotion.Moving(Vehicle)) return "PhobosDeckChains_Moving".Translate(name).Resolve();
        if (Hitches.Towing(Vehicle) is { } by) return "PhobosDeckChains_Hitched".Translate(name, by.Vehicle.LabelShort.Named("OTHER")).Resolve();
        if (Vehicle.GetComp<CompPhobosHitch>()?.Trailer is { } towed) return "PhobosDeckChains_Hitched".Translate(name, towed.LabelShort.Named("OTHER")).Resolve();
        if (Vehicle.GetLord() != null) return "PhobosDeckChains_UnderOrders".Translate(name).Resolve();
        if (!AboardShip) return "PhobosDeckChains_NotAboard".Translate(name).Resolve();
        if (!ShipJolts.Aboard(Vehicle.Map, Vehicle.OccupiedRect())) return "PhobosDeckChains_HangsOver".Translate(name).Resolve();
        return null;
    }

    /// <summary>Why the waiting order cannot be worked now, or null.</summary>
    public string? WorkRefusal() => order == DeckChainOrder.Chain ? ChainRefusal() : null;

    public void Give(DeckChainOrder wanted)
    {
        if (wanted == order || wanted == DeckChainOrder.None) return;
        if (wanted == DeckChainOrder.Chain ? chained : !chained) return;
        if (wanted == DeckChainOrder.Chain && ChainRefusal() is { } refusal)
        {
            Messages.Message(refusal, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        CallOff();
        order = wanted;
        DeckChainOrders.Note(this, true);
    }

    /// <summary>Calls off a waiting order, with the work done on it.</summary>
    public void CallOff()
    {
        if (order == DeckChainOrder.None) return;
        PhobosResumableVehicleWork.ForgetOrder(Vehicle, VehicleSystemsJobDefOf.PhobosVehicleSystems_ChainDown, order.ToString());
        order = DeckChainOrder.None;
        DeckChainOrders.Note(this, false);
    }

    /// <summary>A colonist has finished the work: the chains go on, or come off, if they still may.</summary>
    public void WorkDone()
    {
        DeckChainOrder done = order;
        order = DeckChainOrder.None;
        DeckChainOrders.Note(this, false);
        if (done == DeckChainOrder.None) return;
        if (done == DeckChainOrder.Chain && ChainRefusal() is { } refusal)
        {
            Messages.Message(refusal, Vehicle, MessageTypeDefOf.RejectInput);
            return;
        }
        chained = done == DeckChainOrder.Chain;
        if (VehicleWorkSounds.Find(Vehicle, "Chains") != null) VehicleWorkSounds.Play(Vehicle, "Chains");
        else VehicleSystemsThingDefOf.PhobosVehicleSystems_HookLatch.PlayOneShot(new TargetInfo(Vehicle.Position, Vehicle.Map));
        if (Vehicle.GetComp<CompPhobosVehicleSystems>() is { } systems)
            VehicleStory.Log(systems, chained ? DeckChainDefOf.PhobosLog_ChainedDown : DeckChainDefOf.PhobosLog_Unchained);
        Seen.Note("vehicles.deck.chains", Vehicle, variant: chained ? "chained" : "unchained");
    }

    public override AcceptanceReport CanMove(FloatMenuContext context) => HoldRefusal is { } held ? held : base.CanMove(context);

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Vehicle.Faction != Faction.OfPlayer || !Vehicle.Spawned) yield break;
        if (order != DeckChainOrder.None)
        {
            yield return new Command_Action
            {
                defaultLabel = (order == DeckChainOrder.Chain ? "PhobosDeckChains_CancelChain" : "PhobosDeckChains_CancelUnchain").Translate(),
                defaultDesc = "PhobosDeckChains_CancelDesc".Translate(),
                icon = SystemIcons.For("UI/Designators/Cancel"),
                action = CallOff,
            };
            yield break;
        }
        if (chained)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosDeckChains_Unchain".Translate(),
                defaultDesc = "PhobosDeckChains_UnchainDesc".Translate(),
                icon = SystemIcons.For("Phobos/VehicleSystems/UnchainFromDeck"),
                action = () => Give(DeckChainOrder.Unchain),
            }.In(BarFamilyDefOf.PhobosBar_Cargo, "cargo.chain");
            yield break;
        }
        if (!Slides || !AboardShip) yield break;
        var chain = new Command_Action
        {
            defaultLabel = "PhobosDeckChains_Chain".Translate(),
            defaultDesc = "PhobosDeckChains_ChainDesc".Translate(),
            icon = SystemIcons.For("Phobos/VehicleSystems/ChainToDeck"),
            action = () => Give(DeckChainOrder.Chain),
        };
        if (ChainRefusal() is { } refusal) chain.Disable(refusal);
        yield return chain.In(BarFamilyDefOf.PhobosBar_Cargo, "cargo.chain");
    }

    public override string CompInspectStringExtra()
    {
        string text = base.CompInspectStringExtra() ?? "";
        string? line = chained ? "PhobosDeckChains_InspectChained".Translate().Resolve()
            : Loose && Vehicle.Faction == Faction.OfPlayer ? "PhobosDeckChains_InspectLoose".Translate().Resolve() : null;
        if (order != DeckChainOrder.None)
        {
            string waits = (order == DeckChainOrder.Chain ? "PhobosDeckChains_InspectChainWaiting" : "PhobosDeckChains_InspectUnchainWaiting").Translate().Resolve();
            line = line == null ? waits : line + "\n" + waits;
        }
        return line == null ? text : text.NullOrEmpty() ? line : text + "\n" + line;
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        // It came to a map some other way than with its ship (a caravan, a lift): the chains stayed on the deck. A landing ship lays her floor first.
        if (!respawningAfterLoad && chained && !AboardShip) chained = false;
        if (order != DeckChainOrder.None) DeckChainOrders.Note(this, true);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        CallOff();
        base.PostDeSpawn(map, mode);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref chained, "PhobosDeckChains_Chained");
        Scribe_Values.Look(ref order, "PhobosDeckChains_Order", DeckChainOrder.None);
    }
}

/// <summary>The vehicles waiting for a colonist with chains (<see cref="CompPhobosDeckChains"/>), kept by the vehicles themselves, so the work giver reads a short
/// list. Emptied when another game is loaded.</summary>
public static class DeckChainOrders
{
    static readonly HashSet<CompPhobosDeckChains> waiting = new();
    static readonly PerGame game = new(() => waiting.Clear());

    public static void Note(CompPhobosDeckChains chains, bool isWaiting)
    {
        game.Check();
        if (isWaiting) waiting.Add(chains);
        else waiting.Remove(chains);
    }

    public static CompPhobosDeckChains? On(VehiclePawn? vehicle) =>
        vehicle?.GetComp<CompPhobosDeckChains>() is { Order: not DeckChainOrder.None } chains ? chains : null;

    /// <summary>The vehicles on this map with chains to be put on or taken off.</summary>
    public static IEnumerable<Thing> Vehicles(Map map)
    {
        game.Check();
        foreach (CompPhobosDeckChains chains in waiting)
        {
            if (chains.Order != DeckChainOrder.None && chains.Vehicle is { Spawned: true } vehicle && vehicle.Map == map) yield return vehicle;
        }
    }
}

/// <summary>A colonist chains a vehicle down to a ship's deck, or takes its chains off (Construction work, by as many as the vehicle has room for).</summary>
public class WorkGiver_PhobosChainDown : VehicleWorkGiver
{
    public override JobDef JobDef => VehicleSystemsJobDefOf.PhobosVehicleSystems_ChainDown;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => DeckChainOrders.Vehicles(pawn.Map);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !DeckChainOrders.Vehicles(pawn.Map).Any();

    public override bool CanBeWorkedOn(VehiclePawn vehicle) => DeckChainOrders.On(vehicle) is { } chains && chains.WorkRefusal() == null;
}

public class JobDriver_PhobosChainDown : PhobosVehicleOrderWork
{
    protected override JobDef JobDef => VehicleSystemsJobDefOf.PhobosVehicleSystems_ChainDown;

    protected override float TotalWork => DeckChainOrders.On(Vehicle)?.Work ?? 1f;

    /// <summary>Chaining and unchaining keep their own work.</summary>
    protected override string ResumeOrder => DeckChainOrders.On(Vehicle)?.Order.ToString() ?? "";

    protected override bool HasOrder => DeckChainOrders.On(Vehicle) != null;

    protected override bool CannotWork => DeckChainOrders.On(Vehicle)?.WorkRefusal() != null;

    protected override StatDef Stat => StatDefOf.ConstructionSpeed;

    protected override SkillDef Skill => SkillDefOf.Construction;

    /// <summary>The job's report says which: the JobDef's own words are for chaining down.</summary>
    public override string GetReport() => DeckChainOrders.On(Vehicle)?.Order == DeckChainOrder.Unchain
        ? "PhobosDeckChains_ReportUnchaining".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve()
        : base.GetReport();

    protected override void OrderDone(Pawn actor) => DeckChainOrders.On(Vehicle)?.WorkDone();
}

[DefOf]
public static class DeckChainDefOf
{
    public static PhobosLogEntryDef PhobosLog_ChainedDown = null!;
    public static PhobosLogEntryDef PhobosLog_Unchained = null!;
    public static PhobosLogEntryDef PhobosLog_SlidDeck = null!;
    public static PhobosLogEntryDef PhobosLog_SlidDeckInto = null!;

    static DeckChainDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(DeckChainDefOf));
}
