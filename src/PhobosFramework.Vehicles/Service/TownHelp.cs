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
/// Work a friendly town's people do on the player's vehicles standing there (Framework 0.404.0; docs/development/town-help-by-radio.md, TH3 and
/// TH4; the owner's cards of 3 Dec 2026): it takes its time, free, while the vehicles stay, and is done all at once at the end. Driving off ends it
/// with nothing done. Unlike the convoy's own halt work it may take in a vehicle of another convoy, and goes on when a convoy is split or joined.
/// </summary>
public abstract class RoadTownHelp : RoadHaltJob
{
    public MapParent? town;
    /// <summary>The other vehicle it takes in, or null.</summary>
    public VehiclePawn? other;
    /// <summary>Hours it takes, and hours done.</summary>
    public float needed;
    public float done;

    /// <summary>What they are doing, as the convoy's line says it, before how far along.</summary>
    public abstract string Doing();

    /// <summary>Does the work, all at once, and returns what to tell the player.</summary>
    protected abstract string Finish();

    /// <summary>The seen-in-play case of this kind of work.</summary>
    protected abstract string SeenVariant { get; }

    public override bool Follow()
    {
        if (town == null || vehicle is not { Destroyed: false } || other is { Destroyed: true }) return false;
        caravan = TownHelp.ConvoyOf(vehicle, town) ?? caravan;
        return caravan != null;
    }

    public override bool Left() =>
        !town!.Spawned || !TownTrade.Friendly(town) || TownHelp.ConvoyOf(vehicle!, town) == null || other != null && TownHelp.ConvoyOf(other, town) == null;

    public override bool Uses(VehiclePawn which) => which == vehicle || which == other;

    public override bool Concerns(Caravan which) => which == caravan || other != null && town != null && TownHelp.ConvoyOf(other, town) == which;

    public override string? Refusal(bool starting) => starting ? TownHelp.OrderRefusal(this) : null;

    public override void Work(float hours)
    {
        done += hours;
        if (done < needed - 0.0001f) return;
        string told = Finish();
        TownHelp.Recache(town!);
        if (Seen.Wants("vehicles.town-help", vehicle, SeenVariant)) Seen.Note("vehicles.town-help", vehicle, Doing(), SeenVariant);
        RoadWork.End(this, told, MessageTypeDefOf.TaskCompletion);
    }

    public override string LeftText()
    {
        if (Seen.Wants("vehicles.town-help", vehicle, "left")) Seen.Note("vehicles.town-help", vehicle, SeenVariant, "left");
        return "PhobosTownHelp_Left".Translate(town!.LabelCap.Named("PLACE"), Doing().Named("WORK")).Resolve();
    }

    public override string InspectLine() => "PhobosTownHelp_Inspect".Translate(town!.LabelCap.Named("PLACE"), Doing().Named("WORK"),
        Mathf.Clamp01(needed <= 0f ? 1f : done / needed).ToStringPercent().Named("SHARE")).Resolve();

    public override void ExposeData()
    {
        Scribe_References.Look(ref caravan, "PhobosHelpCaravan");
        Scribe_References.Look(ref vehicle, "PhobosHelpVehicle");
        Scribe_References.Look(ref other, "PhobosHelpOther");
        Scribe_References.Look(ref town, "PhobosHelpTown");
        Scribe_Values.Look(ref needed, "PhobosHelpNeeded");
        Scribe_Values.Look(ref done, "PhobosHelpDone");
    }
}

/// <summary>So many of one stack to change vehicles.</summary>
public sealed class TownCargoMove : IExposable
{
    public Thing? thing;
    public int count;
    /// <summary>From the other vehicle (or the depot) to the first, rather than the other way.</summary>
    public bool back;

    public float Kilograms => thing == null ? 0f : thing.GetStatValue(StatDefOf.Mass) * count;

    public void ExposeData()
    {
        Scribe_References.Look(ref thing, "PhobosMoveThing");
        Scribe_Values.Look(ref count, "PhobosMoveCount");
        Scribe_Values.Look(ref back, "PhobosMoveBack");
    }
}

/// <summary>Cargo moved between two vehicles, both ways in one order, or out of the player's depot at the town into one (TH3).</summary>
public sealed class RoadTownCargo : RoadTownHelp
{
    public List<TownCargoMove> moves = new();
    /// <summary>The depot it empties instead of another vehicle.</summary>
    public PhobosSlingWreck? depot;

    protected override string SeenVariant => depot != null ? "depot" : "cargo";

    public override string Doing() => depot != null
        ? "PhobosTownHelp_DoingDepot".Translate(vehicle!.LabelShort.Named("VEHICLE")).Resolve()
        : "PhobosTownHelp_DoingCargo".Translate(vehicle!.LabelShort.Named("VEHICLE"), other!.LabelShort.Named("OTHER")).Resolve();

    public override bool Follow() => base.Follow() && (other != null || depot is { Destroyed: false });

    protected override string Finish()
    {
        int moved = TownHelp.MoveCargo(this, out int stayed);
        string told = "PhobosTownHelp_CargoDone".Translate(town!.LabelCap.Named("PLACE"), moved.Named("COUNT")).Resolve();
        return stayed > 0 ? told + " " + "PhobosTownHelp_CargoStayed".Translate(stayed.Named("COUNT")).Resolve() : told;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref moves, "PhobosHelpMoves", LookMode.Deep);
        Scribe_References.Look(ref depot, "PhobosHelpDepot");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            moves ??= new List<TownCargoMove>();
            moves.RemoveAll(m => m?.thing == null);
        }
    }
}

/// <summary>
/// Asking a friendly town's people for help with the vehicles standing there. Every rule is here; the convoy's button and the cargo window only ask.
/// <para>Cost: nothing while nothing is asked; a job in hand is one look every 250 ticks; the button, a few list searches while a convoy at a town is
/// selected.</para>
/// </summary>
public static class TownHelp
{
    // ---- Who and what is there ----

    /// <summary>The player's vehicle convoys standing at this town.</summary>
    public static IEnumerable<VehicleCaravan> ConvoysAt(MapParent town)
    {
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            if (caravan is VehicleCaravan convoy && convoy.Faction == Faction.OfPlayer && convoy.Tile == town.Tile && !VehicleMotion.Moving(convoy)) yield return convoy;
    }

    /// <summary>Every vehicle of the player's there, towed ones with them.</summary>
    public static IEnumerable<VehiclePawn> VehiclesAt(MapParent town) => ConvoysAt(town).SelectMany(convoy => Hitches.AllVehicles(convoy));

    /// <summary>The convoy at this town that has the vehicle, driven or in tow, or null.</summary>
    public static VehicleCaravan? ConvoyOf(VehiclePawn vehicle, MapParent town) => ConvoysAt(town).FirstOrDefault(convoy => Hitches.AllVehicles(convoy).Contains(vehicle));

    public static void Recache(MapParent town)
    {
        foreach (VehicleCaravan convoy in ConvoysAt(town)) convoy.RecacheVehicles();
    }

    static IEnumerable<RoadTownHelp> Jobs => WorldComponent_PhobosRoadWork.Current?.Jobs.OfType<RoadTownHelp>() ?? Enumerable.Empty<RoadTownHelp>();

    /// <summary>The work in hand that takes in this convoy.</summary>
    public static List<RoadTownHelp> On(VehicleCaravan convoy) => Jobs.Where(j => j.Concerns(convoy)).ToList();

    /// <summary>What a run waits for before it leaves, or null: the townsfolk's work on it.</summary>
    public static string? WaitFor(VehicleCaravan? convoy)
    {
        if (convoy == null || Jobs.FirstOrDefault(j => j.Concerns(convoy)) is not { } job) return null;
        if (Seen.Wants("vehicles.town-help", job.vehicle, "run-waits")) Seen.Note("vehicles.town-help", job.vehicle, convoy.LabelCap, "run-waits");
        return "PhobosTownHelp_RunWaits".Translate(job.town!.LabelCap.Named("PLACE"), job.Doing().Named("WORK")).Resolve();
    }

    // ---- Asking ----

    /// <summary>
    /// Why nobody can ask this town's people now, or null: someone aboard any convoy there who can talk asks at the gate, else the colonist on the
    /// radio to the town does (the agent's choice, TH4).
    /// </summary>
    public static string? AskRefusal(MapParent town) => Asker(town, out string? why) ? null : why;

    static bool Asker(MapParent town, out string? why)
    {
        why = null;
        foreach (VehicleCaravan convoy in ConvoysAt(town))
        {
            if (BestCaravanPawnUtility.FindBestNegotiator(convoy, town.Faction) != null) return true;
            if (TownCalls.OpenAt(convoy, town) is not { } ask) continue;
            if (ConvoyRadio.LineRefusal(ask) is not { } line) return true;
            why ??= line.CapitalizeFirst();
        }
        why ??= (ConvoyRadio.Available ? "PhobosTownHelp_CallFirst" : "PhobosTownHelp_NobodyAsks").Translate(town.LabelCap.Named("PLACE")).Resolve();
        return false;
    }

    /// <summary>Why this vehicle cannot be worked on now, or null: one piece of work at a time.</summary>
    public static string? BusyRefusal(VehiclePawn vehicle) =>
        WorldComponent_PhobosRoadWork.Current?.JobOn(vehicle) is { } job
            ? "PhobosTownHelp_Busy".Translate(vehicle.LabelShort.Named("VEHICLE"), job.InspectLine().Named("WORK")).Resolve() : null;

    /// <summary>Why this work cannot be ordered now, or null.</summary>
    internal static string? OrderRefusal(RoadTownHelp job)
    {
        if (job.town == null || job.vehicle == null || job.Left()) return "PhobosTownHelp_NotThere".Translate().Resolve();
        return AskRefusal(job.town) ?? BusyRefusal(job.vehicle) ?? (job.other != null ? BusyRefusal(job.other) : null)
            ?? (job is RoadTownCargo cargo ? CargoRefusal(cargo) : null);
    }

    /// <summary>Orders a piece of work: it starts, or the player is told why not. The line is held a while longer for it.</summary>
    internal static void Order(RoadTownHelp job)
    {
        if (job.town is not { } town || job.vehicle == null) return;
        job.caravan = ConvoyOf(job.vehicle, town);
        if (OrderRefusal(job) is { } refused)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, false);
            return;
        }
        RoadWork.Start(job, "PhobosTownHelp_Started".Translate(town.LabelCap.Named("PLACE"), job.Doing().Named("WORK"), HoursText(job.needed).Named("TIME")).Resolve());
        foreach (VehicleCaravan convoy in ConvoysAt(town))
            if (TownCalls.OpenAt(convoy, town) is { } ask) ask.NoteUsed();
        if (TradePlaces.IsTraderPlace(town) && Seen.Wants("vehicles.trader-place", job.vehicle, "help")) Seen.Note("vehicles.trader-place", job.vehicle, town.LabelCap, "help");
    }

    public static string HoursText(float hours) => RoundRule.WaitTicks(hours).ToStringTicksToPeriod();

    // ---- Cargo (TH3) ----

    /// <summary>What a vehicle carries that can be moved.</summary>
    public static IEnumerable<Thing> CargoOf(VehiclePawn vehicle) => vehicle.inventory?.innerContainer?.Where(t => t is not Pawn) ?? Enumerable.Empty<Thing>();

    static string? CargoRefusal(RoadTownCargo job)
    {
        if (job.moves.Count == 0) return "PhobosTownHelp_NothingChosen".Translate().Resolve();
        return OverloadRefusal(job.vehicle!, job.moves, gainsBack: true) ?? (job.other != null ? OverloadRefusal(job.other, job.moves, gainsBack: false) : null);
    }

    static string? OverloadRefusal(VehiclePawn vehicle, List<TownCargoMove> moves, bool gainsBack)
    {
        float gains = moves.Where(m => m.back == gainsBack).Sum(m => m.Kilograms), gives = moves.Where(m => m.back != gainsBack).Sum(m => m.Kilograms);
        return TownHelpRule.Overloads(TownTrade.RoomIn(vehicle), gains, gives) ? "PhobosTownHelp_Overloads".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve() : null;
    }

    /// <summary>Why these moves cannot be ordered now, or null: the cargo window's own question.</summary>
    public static string? CargoOrderRefusal(MapParent town, VehiclePawn first, VehiclePawn? second, PhobosSlingWreck? depot, List<TownCargoMove> moves) =>
        OrderRefusal(MakeCargo(town, first, second, depot, moves));

    public static void OrderCargo(MapParent town, VehiclePawn first, VehiclePawn? second, PhobosSlingWreck? depot, List<TownCargoMove> moves) =>
        Order(MakeCargo(town, first, second, depot, moves));

    static RoadTownCargo MakeCargo(MapParent town, VehiclePawn first, VehiclePawn? second, PhobosSlingWreck? depot, List<TownCargoMove> moves) => new()
    {
        town = town,
        vehicle = first,
        other = second,
        depot = second == null ? depot : null,
        moves = moves,
        needed = TownHelpRule.CargoHours(moves.Sum(m => m.Kilograms)),
    };

    /// <summary>
    /// Moves the goods: everything is taken out first, so goods changing places both ways make room for each other, then put in as far as each
    /// vehicle's own capacity takes it. What does not fit, or is no longer there, stays; returns how many moved.
    /// </summary>
    internal static int MoveCargo(RoadTownCargo job, out int stayed)
    {
        var taken = new List<(Thing Thing, bool Back)>();
        stayed = 0;
        foreach (TownCargoMove move in job.moves)
        {
            ThingOwner? from = !move.back ? job.vehicle!.inventory.innerContainer : job.other != null ? job.other.inventory.innerContainer : move.thing?.holdingOwner;
            bool there = move.thing is { Destroyed: false } thing && from != null && from.Contains(thing) && (job.depot == null || job.depot.Items.Contains(thing));
            int count = there ? Mathf.Min(move.count, move.thing!.stackCount) : 0;
            stayed += move.count - count;
            if (count <= 0) continue;
            Thing part = count < move.thing!.stackCount ? move.thing.SplitOff(count) : move.thing;
            part.holdingOwner?.Remove(part);
            taken.Add((part, move.back));
        }
        int moved = 0;
        foreach ((Thing part, bool back) in taken)
        {
            VehiclePawn? to = back ? job.vehicle : job.other;
            int count = part.stackCount;
            Thing? rest = to == null ? part : TownTrade.PutIn(to, TownTrade.RoomIn(to), part);
            moved += count - (rest?.stackCount ?? 0);
            if (rest == null) continue;
            stayed += rest.stackCount;
            // Back where it came from, which held it a moment ago.
            if (!back) job.vehicle!.inventory.innerContainer.TryAdd(rest);
            else if (job.other != null) job.other.inventory.innerContainer.TryAdd(rest);
            else job.depot!.Keep(rest);
        }
        job.depot?.RemoveIfEmpty();
        return moved;
    }

    // ---- The button ----

    /// <summary>The convoy's button at a friendly town: what its people can be asked for, and the work in hand. Presentation only.</summary>
    internal static Gizmo? Gizmo(VehicleCaravan convoy)
    {
        if (TownCalls.TownAt(convoy) is not { } town) return null;
        var ask = new Command_Action
        {
            defaultLabel = "PhobosTownHelp_Ask".Translate(),
            defaultDesc = "PhobosTownHelp_AskDesc".Translate(town.LabelCap.Named("PLACE")),
            icon = TownCallIcons.Help,
            action = () => Find.WindowStack.Add(new FloatMenu(Menu(convoy, town))),
        };
        if (AskRefusal(town) is { } why && On(convoy).Count == 0) ask.Disable(why);
        return ask;
    }

    static List<FloatMenuOption> Menu(VehicleCaravan convoy, MapParent town)
    {
        var options = new List<FloatMenuOption>();
        foreach (RoadTownHelp job in On(convoy))
            options.Add(new FloatMenuOption("PhobosTownHelp_Stop".Translate(job.Doing().Named("WORK")),
                () => RoadWork.Stop(job, "PhobosTownHelp_Stopped".Translate(job.town!.LabelCap.Named("PLACE"), job.Doing().Named("WORK")).Resolve())));
        void Add(string label, string? refused, System.Action action) =>
            options.Add(refused != null ? new FloatMenuOption(label + ": " + refused, null) : new FloatMenuOption(label, action));
        string? noAsker = AskRefusal(town);
        Add("PhobosTownHelp_MenuCargo".Translate(), noAsker ?? CargoMenuRefusal(town), () => Find.WindowStack.Add(new Dialog_PhobosTownCargo(convoy, town)));
        foreach (TownWorks.Offer offer in TownWorks.For(convoy, town))
            Add(offer.Label, offer.Refusal ?? noAsker ?? BusyRefusal(offer.Job!.vehicle!) ?? (offer.Job.other != null ? BusyRefusal(offer.Job.other) : null), () => Order(offer.Job!));
        return options;
    }

    static string? CargoMenuRefusal(MapParent town) =>
        VehiclesAt(town).Count() + (Depots.At(town.Tile) != null ? 1 : 0) < 2 ? "PhobosTownHelp_OneVehicle".Translate().Resolve() : null;
}
