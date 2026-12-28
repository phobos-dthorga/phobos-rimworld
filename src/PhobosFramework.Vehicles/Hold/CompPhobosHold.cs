using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A vehicle's hold for other vehicles (Framework 0.288.0): how big, how heavy, how many, and how near its ramp one must be.</summary>
public sealed class CompProperties_PhobosHold : CompProperties
{
    /// <summary>The largest footprint it takes, cells, either way round.</summary>
    public IntVec2 maxSize = new(2, 3);
    /// <summary>The most it carries in all, kilograms.</summary>
    public float maxKg = 2500f;
    /// <summary>How many vehicles at once.</summary>
    public int slots = 1;
    /// <summary>How far behind its ramp a vehicle may be taken aboard from, cells (authored).</summary>
    public float rampReachCells = 6f;
    /// <summary>The kinds of vehicle it takes (Framework 0.905.0, LL20): Land for a low loader. Empty takes any but aircraft, which no hold takes.</summary>
    public List<VehicleType> kinds = new();

    public CompProperties_PhobosHold() => compClass = typeof(CompPhobosHold);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (maxSize.x < 1 || maxSize.z < 1 || maxKg <= 0f || slots < 1) yield return "CompProperties_PhobosHold: maxSize, maxKg and slots must be positive";
    }
}

/// <summary>
/// A hold for vehicles (D'thorga Framework 0.288.0; docs/development/airdrop.md, "The hold"; MV5, the read of 18 Nov 2026): vehicles are
/// driven aboard over the ramp and held off the map in a holder of its own, saved, found by the game through our holders postfix, and weighed
/// as carried load. Their crew rides in the carrier's seats. Only the player's vehicles, nothing nested, no aircraft, within its size and
/// weight. They leave by the ramp, or by parachute (Airdrop). Destroyed, it puts them out beside it.
/// </summary>
public sealed class CompPhobosHold : VehicleComp, IThingHolder, IVehicleCarriedLoad, IPhobosVehicleHolder, IKeepsTicking
{
    ThingOwner<VehiclePawn> held;

    /// <summary>The deck this hold is on, when it is a trailer's (Framework 0.905.0): it has the say on the ramps, the chains and the crew.</summary>
    CompPhobosDeck? Deck => Vehicle.GetComp<CompPhobosDeck>();

    public CompPhobosHold() => held = new ThingOwner<VehiclePawn>(this);

    public CompProperties_PhobosHold Props => (CompProperties_PhobosHold)props;

    /// <summary>The vehicles in the hold now.</summary>
    public IReadOnlyList<VehiclePawn> Held => held.InnerListForReading;

    public IEnumerable<VehiclePawn> HeldVehicles => held.InnerListForReading;

    /// <summary>Ticked only while somebody is inside a vehicle it holds, on a map (Framework 0.898.1, LL18). Its crew rides in the carrier's
    /// seats, but whoever was laid in its cargo goes into the hold with it.</summary>
    public override bool TickByRequest => true;

    public bool WantsTicks => Vehicle.Spawned && held.Count > 0 && HeldRiders.Any(Vehicle);

    readonly HeldRiders.Watch riders = new();

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (WantsTicks) Vehicle.RequestTickStart(this);
    }

    public override void CompTick()
    {
        base.CompTick();
        if (WantsTicks)
        {
            riders.Tick(Vehicle);
            return;
        }
        riders.Rest();
        Vehicle.RequestTickStop(this);
    }

    public ThingOwner GetDirectlyHeldThings() => held;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, held);

    public float CarriedKilograms
    {
        get
        {
            float kg = 0f;
            foreach (VehiclePawn vehicle in held.InnerListForReading) kg += Airdrop.VehicleKg(vehicle);
            return kg;
        }
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref held, "PhobosHold_Held", this);
        riders.Expose("PhobosHold_RidersIdle");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) held ??= new ThingOwner<VehiclePawn>(this);
    }

    /// <summary>The ground behind its ramp (<see cref="VehicleHolds.RampCell"/>).</summary>
    IntVec3 RampCell() => VehicleHolds.RampCell(Vehicle);

    // ---- Refusals ----

    /// <summary>Why this vehicle may not be taken aboard now, or null.</summary>
    public string? LoadRefusal(VehiclePawn other)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE"), load = other.LabelShort.Named("LOAD");
        if (!v.Spawned || FlightRegistry.InAir(v)) return "PhobosHold_RefuseNotOnGround".Translate(who).Resolve();
        if (other == v || !other.Spawned || other.Map != v.Map || other.Faction != Faction.OfPlayer) return "PhobosHold_RefuseNotOurs".Translate(load).Resolve();
        if (other.CompVehicleLauncher != null) return "PhobosHold_RefuseAircraft".Translate(load).Resolve();
        if (other.GetComp<CompPhobosSling>() is { Carried: not null } || other.GetComp<CompPhobosHold>() is { Held.Count: > 0 }
            || other.GetComp<CompPhobosHitch>() is { Trailer: not null } || Hitches.Towing(other) != null)
            return "PhobosHold_RefuseNested".Translate(load).Resolve();
        if (Props.kinds.Count > 0 && !Props.kinds.Contains(other.VehicleDef.type)) return "PhobosHold_RefuseKind".Translate(load, who).Resolve();
        IntVec2 size = other.VehicleDef.Size;
        if (!HoldRule.Fits(size.x, size.z, Props.maxSize.x, Props.maxSize.z))
            return (Deck != null ? "PhobosDeck_RefuseTooBig" : "PhobosHold_RefuseTooBig").Translate(load, who, Props.maxSize.x.Named("WIDTH"), Props.maxSize.z.Named("LENGTH")).Resolve();
        if (held.Count >= Props.slots) return FullRefusal(who);
        if (BombRefusal(who) is { } bomb) return bomb;
        float kg = Airdrop.VehicleKg(other);
        if (!HoldRule.Takes(kg, CarriedKilograms, Props.maxKg))
        {
            // Framework 0.797.1 (LL16): weighed by our own figure, so the figure noted is the real one the limit refused.
            if (Seen.Wants("vehicle.hold-weight", other, "refused"))
                Seen.Note("vehicle.hold-weight", other, other.def.defName, "refused", new[] { new KeyValuePair<string, double>("kilograms", kg) });
            return (Deck != null ? "PhobosDeck_RefuseTooHeavy" : "PhobosHold_RefuseTooHeavy").Translate(load, kg.ToString("0").Named("KILOGRAMS"), (Props.maxKg - CarriedKilograms).ToString("0").Named("ROOM")).Resolve();
        }
        if (!other.OccupiedRect().ExpandedBy(Mathf.CeilToInt(Props.rampReachCells)).Contains(RampCell()))
            return "PhobosHold_RefuseNotAtRamp".Translate(load, who).Resolve();
        // On a deck its people stay in it or get down beside it (LL9): a trailer has no seats to give them.
        if (Deck is { } deck) return deck.LoadRefusal(other);
        int crew = other.AllPawnsAboard.Count;
        int seats = v.handlers.Where(h => h.role.HandlingTypes == 0).Sum(h => h.role.Slots - h.thingOwner.Count);
        if (crew > seats) return "PhobosHold_RefuseNoSeats".Translate(load, crew.Named("COUNT"), who).Resolve();
        return null;
    }

    string FullRefusal(NamedArgument who) => (Deck != null ? "PhobosDeck_RefuseFull" : "PhobosHold_RefuseFull").Translate(who).Resolve();

    /// <summary>A very large bomb lies where a vehicle would stand (Framework 0.963.0).</summary>
    string? BombRefusal(NamedArgument who) =>
        Vehicle.GetComp<CompPhobosStores>()?.InTheHold is { } bomb ? "PhobosHold_RefuseBomb".Translate(who, bomb.def.label.Named("STORE")).Resolve() : null;

    /// <summary>Why the hold cannot be emptied now, or null (<see cref="VehicleHolds.UnloadRefusal"/>).</summary>
    public string? UnloadRefusal() => VehicleHolds.UnloadRefusal(Vehicle);

    /// <summary>Why the Hold tab's "Load a vehicle" cannot start now, or null: a full hold, or one not on the ground.</summary>
    public string? ChooseRefusal()
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        if (held.Count >= Props.slots) return FullRefusal(who);
        if (BombRefusal(who) is { } bomb) return bomb;
        if (!v.Spawned || FlightRegistry.InAir(v)) return "PhobosHold_RefuseNotOnGround".Translate(who).Resolve();
        return Deck?.RampRefusal();
    }

    // ---- Orders ----

    /// <summary>Takes a vehicle aboard over the ramp: its crew into the carrier's seats, the vehicle into the hold.</summary>
    public void Load(VehiclePawn other)
    {
        VehiclePawn v = Vehicle;
        if (LoadRefusal(other) is { } refused)
        {
            Messages.Message(refused, v, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (Deck is { } deck)
        {
            deck.AskCrewAndLoad(other);
            return;
        }
        foreach (Pawn pawn in other.AllPawnsAboard.ToList())
        {
            other.RemovePawn(pawn);
            VehicleRoleHandler? seat = v.handlers.FirstOrDefault(h => h.role.HandlingTypes == 0 && h.AreSlotsAvailable);
            if (seat == null || !v.TryAddPawn(pawn, seat)) GenPlace.TryPlaceThing(pawn, other.Position, other.Map, ThingPlaceMode.Near);
        }
        TakeIn(other);
        Messages.Message("PhobosHold_MsgLoaded".Translate(other.LabelShort.Named("LOAD"), v.LabelShort.Named("VEHICLE")).Resolve(), v,
            MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>Takes a vehicle off the map and into the hold, with whoever is still in it. The caller has found nothing against it.</summary>
    internal void TakeIn(VehiclePawn other)
    {
        VehiclePawn v = Vehicle;
        if (Seen.Wants("vehicle.hold-weight", other, "loaded"))
            Seen.Note("vehicle.hold-weight", other, other.def.defName, "loaded",
                new[] { new KeyValuePair<string, double>("kilograms", Airdrop.VehicleKg(other)) });
        Map map = other.Map;
        other.DeSpawn(DestroyMode.Vanish);
        map.GetDetachedMapComponent<VehiclePositionManager>()?.ReleaseClaimed(other);
        held.TryAdd(other, canMergeWithExistingStacks: false);
        CarriedLoads.Changed(v);
        if (WantsTicks) v.RequestTickStart(this);
        // A deck has notes of its own.
        if (Deck == null) Seen.Note("vehicle.hold", v, variant: "loaded");
    }

    /// <summary>Puts every vehicle out behind the ramp, facing away; any that finds no room stays aboard, and it says so.</summary>
    public void Unload() => VehicleHolds.PutOutAll(Vehicle);

    /// <summary>Starts choosing a vehicle behind the ramp to take aboard (the Hold tab's "Load a vehicle").</summary>
    public void ChooseLoad()
    {
        if (ChooseRefusal() is { } refused)
        {
            Messages.Message(refused, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Find.Targeter.BeginTargeting(new TargetingParameters
            {
                canTargetPawns = true, canTargetBuildings = false, canTargetLocations = false,
                validator = t => t.Thing is VehiclePawn other && LoadRefusal(other) == null,
            }, target => { if (target.Thing is VehiclePawn other) Load(other); });
    }

    /// <summary>
    /// Destroyed away from any map with vehicles aboard, they wait at a depot on the world map beneath her, with whoever is inside them
    /// (Framework 0.960.0; the owner's answer to card hold-lost-off-map, 29 Dec 2026: "A wreck site on the world map"). Before, they were
    /// left held by a hold that no longer existed, on no map and in no place. Done here and not in PostDestroy: Vehicle Framework calls
    /// this while her flight or convoy still holds her, the last moment her place on the world can be read. On a map, PostDestroy
    /// below puts them out beside her.
    /// </summary>
    public override void OnDestroy()
    {
        base.OnDestroy();
        if (held.Count == 0 || Vehicle.Spawned) return;
        if (VehicleHolds.DepotOffMap(Vehicle) is not { } depot) return;
        foreach (VehiclePawn vehicle in held.InnerListForReading.ToList())
        {
            depot.Keep(vehicle);
            if (vehicle.Faction == Faction.OfPlayer)
                Messages.Message("PhobosHold_MsgLostToDepot".Translate(Vehicle.LabelShort.Named("VEHICLE"), vehicle.LabelShort.Named("LOAD")).Resolve(), depot,
                    MessageTypeDefOf.NegativeEvent);
        }
    }

    public override void PostDestroy(DestroyMode mode, Map? previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (held.Count == 0 || previousMap == null) return;
        // Destroyed with vehicles aboard: they are put out beside it, wherever there is room. Framework 0.293.0 (the follow-ups of 25 Nov
        // 2026): one with no room anywhere waits at a depot on the world map beside this place, as a lost convoy does, never in limbo.
        PhobosSlingWreck? depot = null;
        foreach (VehiclePawn vehicle in held.InnerListForReading.ToList())
        {
            held.Remove(vehicle);
            if (VehicleHolds.PutOutOrKeep(vehicle, parent.Position, previousMap, CellRect.Empty, ref depot)) continue;
            Seen.Note("vehicle.hold", vehicle, variant: "to-depot");
            if (vehicle.Faction == Faction.OfPlayer)
                Messages.Message("PhobosHold_MsgToDepot".Translate(vehicle.LabelShort.Named("LOAD")).Resolve(), depot, MessageTypeDefOf.NegativeEvent);
        }
    }

    // Its Load and Unload orders live on the Hold tab (Framework 0.584.0; the owner's card of 10 Dec 2026, "Move both": the bar was crowded).

    /// <summary>Its loading area behind the ramp, drawn while it is selected on the ground (Framework 0.293.0; the C-17's own zone, read 25
    /// Nov 2026): a vehicle reaching into it can be taken aboard.</summary>
    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        VehiclePawn v = Vehicle;
        if (!v.Spawned || v.Faction != Faction.OfPlayer || FlightRegistry.InAir(v) || held.Count >= Props.slots) return;
        CellRect body = v.OccupiedRect();
        Map map = v.Map;
        var cells = new List<IntVec3>();
        foreach (IntVec3 c in GenRadial.RadialCellsAround(RampCell(), Props.rampReachCells, useCenter: true))
        {
            if (c.InBounds(map) && !body.Contains(c)) cells.Add(c);
        }
        GenDraw.DrawFieldEdges(cells, Color.cyan);
    }

    public override string CompInspectStringExtra()
    {
        bool deck = Deck != null;
        if (held.Count == 0) return (deck ? "PhobosDeck_InspectEmpty" : "PhobosHold_InspectEmpty").Translate(Props.maxKg.ToString("0").Named("KILOGRAMS")).Resolve();
        return (deck ? "PhobosDeck_Inspect" : "PhobosHold_Inspect").Translate(held.InnerListForReading.Select(h => h.LabelShort).ToCommaList().Named("VEHICLES"),
            CarriedKilograms.ToString("0").Named("KILOGRAMS"), Props.maxKg.ToString("0").Named("LIMIT")).Resolve();
    }
}
