using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Rooms;

// Framework 0.782.0 (docs/development/strategic-submarine-hull.md, "Her rooms", SB17 to SB20, SH11 to SH27): a room laid out from a hull plan, the
// hatches between a host's rooms, and the rule that only the plan's own floors go on its free floor. Nothing here names a vehicle or a submarine: the
// host is anything with an IPhobosHullHost comp (D'thorga Framework's vehicle tie-in gives a vehicle one, CompPhobosHullRooms).

/// <summary>A thing whose rooms are laid out from hull plans: what a hatch asks of it.</summary>
public interface IPhobosHullHost
{
    /// <summary>The thing the rooms belong to.</summary>
    Thing HullHost { get; }

    /// <summary>What a hatch's key leads to, in plain words: "her plant room", "the dock".</summary>
    string PlaceLabel(string key);

    /// <summary>Why nobody may go through this hatch now, or null.</summary>
    string? ThroughRefusal(Building_PhobosHullHatch hatch);

    /// <summary>Puts a person through the hatch to where it leads. False, with a message, where it could not.</summary>
    bool Through(Pawn pawn, Building_PhobosHullHatch hatch);
}

/// <summary>The room being laid out now, for its generation step: set around the game's pocket map generation, as the cabins do, and cleared after.</summary>
public static class HullGeneration
{
    public static PhobosHullPlanDef? Plan;
    /// <summary>The room opens from its ledger under the plan it closed under: the map is left bare and everything is set down from the ledger.</summary>
    public static bool Bare;
    /// <summary>Told of each hatch once it stands, so it learns its host.</summary>
    public static Action<Building_PhobosHullHatch>? HatchFitted;
}

/// <summary>Lays out a room from its hull plan when its map is made (never when it opens bare from a ledger).</summary>
public class GenStep_PhobosHullLayout : GenStep
{
    public override int SeedPart => 782_000_013;

    public override void Generate(Map map, GenStepParams parms)
    {
        if (HullGeneration.Plan is not { } plan || HullGeneration.Bare) return;
        HullLayout.Lay(map, plan, HullGeneration.HatchFitted);
    }
}

public static class HullLayout
{
    /// <summary>The map's cell for a plan cell: columns run as x, and rows, written bow first, run down from the top of the map.</summary>
    public static IntVec3 Cell(PhobosHullPlanDef def, int column, int row) => new(column, 0, def.Plan.Length - 1 - row);

    /// <summary>The plan cell for a map cell, as (column, row).</summary>
    public static (int Column, int Row) PlanCell(PhobosHullPlanDef def, IntVec3 cell) => (cell.x, def.Plan.Length - 1 - cell.z);

    /// <summary>The map's size for a plan: the plan's own, its wall among its rows.</summary>
    public static IntVec3 MapSize(PhobosHullPlanDef def) => new(def.Plan.Width, 1, def.Plan.Length);

    /// <summary>Lays the plan on a map of its size: its floor under every cell under a roof, each fixed piece and each hatch where its mark stands.</summary>
    public static void Lay(Map map, PhobosHullPlanDef def, Action<Building_PhobosHullHatch>? hatchFitted)
    {
        HullPlan plan = def.Plan;
        TerrainDef floor = def.floor ?? TerrainDefOf.Concrete;
        foreach (IntVec3 cell in map.AllCells)
        {
            map.terrainGrid.SetTerrain(cell, floor);
            map.roofGrid.SetRoof(cell, RoofDefOf.RoofConstructed);
        }
        for (int column = 0; column < plan.Width; column++)
        {
            for (int row = 0; row < plan.Length; row++)
            {
                char mark = plan.Marks[column, row];
                if (mark == HullPlan.Floor) continue;
                IntVec3 cell = Cell(def, column, row);
                if (!cell.InBounds(map)) continue;
                if (def.HatchFor(mark) is { } hatch)
                {
                    Thing placed = Place(hatch.thing ?? HullDefOf.PhobosHullHatch, cell, map, Rot4.North);
                    if (placed is Building_PhobosHullHatch spawned)
                    {
                        spawned.leadsTo = hatch.key;
                        hatchFitted?.Invoke(spawned);
                    }
                    continue;
                }
                if (def.PieceFor(mark) is { thing: { } thing } piece) Place(thing, cell, map, new Rot4(piece.turns));
            }
        }
    }

    static Thing Place(ThingDef def, IntVec3 cell, Map map, Rot4 rot)
    {
        Thing thing = ThingMaker.MakeThing(def);
        thing.SetFaction(Faction.OfPlayer);
        return GenSpawn.Spawn(thing, cell, map, rot);
    }

    /// <summary>Whether a thing is one of the plan's own (a fixed piece or a hatch): never set down again when the plan has changed (RL6).</summary>
    public static bool IsFixture(PhobosHullPlanDef def, Thing thing) =>
        thing is Building_PhobosHullHatch || def.pieces.Exists(piece => piece.thing == thing.def);
}

/// <summary>
/// Which open maps are laid out from which plan (not saved: the host tells it again as each room opens, and after a load). Read by the placement rule
/// below, so it costs one look-up a placement and nothing on any other map.
/// </summary>
public static class HullMaps
{
    static readonly Dictionary<Map, PhobosHullPlanDef> plans = new();
    static Game? plansOf;

    public static void Note(Map map, PhobosHullPlanDef plan)
    {
        // Another game's rooms are let go (Framework 0.958.3), as the gases' own list of them is.
        if (plansOf != Current.Game)
        {
            plans.Clear();
            plansOf = Current.Game;
        }
        plans[map] = plan;
        Gases.SealedRooms.Note(map);
    }

    public static void Forget(Map map)
    {
        plans.Remove(map);
        Gases.SealedRooms.Forget(map);
    }

    public static PhobosHullPlanDef? PlanOf(Map? map) => map != null && plans.TryGetValue(map, out PhobosHullPlanDef? plan) ? plan : null;

    /// <summary>
    /// Whether a map is a sealed room (Framework 0.832.0, SP22): one laid out from a hull plan. Nothing leaks in or out of it, so its gases stay
    /// until something takes them out, and the hydrogen of batteries on charge gathers (<see cref="Gases.MapComponent_PhobosSealedHazards"/>).
    /// The core's gases read the same from <see cref="Gases.SealedRooms"/>, which <see cref="Note"/> and <see cref="Forget"/> tell (Framework 0.954.0).
    /// </summary>
    public static bool Sealed(Map? map) => map != null && plans.ContainsKey(map);

    /// <summary>Every sealed room open now, for the alert.</summary>
    public static IEnumerable<Map> SealedMaps => plans.Keys;

    /// <summary>Why this may not be placed on a room laid out from a plan, or null: a floor not hers (SH11), or a thing the game would not carry (SB14).</summary>
    public static string? PlaceRefusal(BuildableDef entDef, Map map)
    {
        if (PlanOf(map) is not { } plan) return null;
        if (entDef is TerrainDef terrain && !plan.Allows(terrain))
            return "PhobosHull_FloorNotHers".Translate(terrain.label.Named("FLOOR"), plan.label.Named("ROOM")).Resolve();
        if (entDef is ThingDef thing && !thing.bringAlongOnGravship)
            return "PhobosHull_NotCarried".Translate(thing.label.Named("THING")).Resolve();
        return null;
    }
}

/// <summary>
/// Lets a building stand only in a sealed room (Framework 0.832.0): her air plant, by the owner's answer to card sp-on-land, "Only with her deck".
/// Dev spawning passes by placement workers, so the dev actions still try her sums on any map.
/// </summary>
public class PlaceWorker_PhobosSealedRoomOnly : PlaceWorker
{
    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null) =>
        HullMaps.Sealed(map) ? AcceptanceReport.WasAccepted : new AcceptanceReport("PhobosHull_SealedRoomOnly".Translate().Resolve());
}

/// <summary>
/// Keeps any floor but the plan's own off a room laid out from a hull plan (SH11, the owner's card sh-free-floor: "only floors of ours made for her"),
/// and anything the game will not carry on a gravship off it too (SB14), with the reason. The game's placement has no extension point for a map's own
/// rule; on every other map this costs one dictionary look-up.
/// </summary>
[HarmonyPatch(typeof(GenConstruct), nameof(GenConstruct.CanPlaceBlueprintAt_NewTemp))]
public static class Patch_CanPlaceBlueprintAt_HullPlan
{
    public static void Postfix(BuildableDef entDef, Map map, bool godMode, ref AcceptanceReport __result)
    {
        if (!__result.Accepted || godMode || entDef == null) return;
        if (HullMaps.PlaceRefusal(entDef, map) is { } why) __result = new AcceptanceReport(why);
    }
}

/// <summary>A hatch in a room laid out from a hull plan: the way to another of its host's rooms, or out of her. Saves its key and its host.</summary>
public class Building_PhobosHullHatch : Building
{
    /// <summary>Where it leads: <see cref="HullPlanRule.Outside"/>, or another room's key.</summary>
    public string leadsTo = "";
    /// <summary>The thing whose room this is.</summary>
    public Thing? host;

    public IPhobosHullHost? Host => (host as ThingWithComps)?.AllComps.OfType<IPhobosHullHost>().FirstOrDefault();

    public string PlaceLabel => Host?.PlaceLabel(leadsTo) ?? leadsTo;

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        string line = Host?.ThroughRefusal(this) is { } why ? why : "PhobosHull_HatchLeads".Translate(PlaceLabel.Named("PLACE")).Resolve();
        return text.NullOrEmpty() ? line : text + "\n" + line;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref leadsTo, "PhobosHullHatch_LeadsTo", "");
        Scribe_References.Look(ref host, "PhobosHullHatch_Host");
    }
}

/// <summary>Goes through a hull's hatch (target A): walks onto it, waits as at a door, and comes out where it leads.</summary>
public class JobDriver_PhobosThroughHullHatch : JobDriver
{
    /// <summary>As the cabins' doors: quicker than the game's own portals (90 ticks).</summary>
    public const int PassTicks = 60;

    Building_PhobosHullHatch Hatch => (Building_PhobosHullHatch)job.GetTarget(TargetIndex.A).Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => Hatch.Host == null);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);
        Toil wait = Toils_General.Wait(PassTicks, TargetIndex.A);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        yield return wait;
        yield return new Toil
        {
            initAction = () =>
            {
                // Held here: going through despawns the pawn, which ends this job.
                Building_PhobosHullHatch hatch = Hatch;
                if (hatch.Host is not { } host) return;
                if (host.ThroughRefusal(hatch) is { } why)
                {
                    Messages.Message(why, hatch, MessageTypeDefOf.RejectInput, historical: false);
                    return;
                }
                host.Through(pawn, hatch);
            },
            defaultCompleteMode = ToilCompleteMode.Instant,
        };
    }
}

/// <summary>The right-click order on a hull's hatch: go through to where it leads, or why not.</summary>
public class FloatMenuOptionProvider_PhobosHullHatch : FloatMenuOptionProvider_PhobosColonistOrder
{
    protected override FloatMenuOption GetSingleOptionFor(Thing clickedThing, FloatMenuContext context)
    {
        if (clickedThing is not Building_PhobosHullHatch hatch || hatch.Host is not { } host) return null!;
        NamedArgument place = hatch.PlaceLabel.Named("PLACE");
        if (host.ThroughRefusal(hatch) is { } why) return new FloatMenuOption("PhobosHull_CannotGoThrough".Translate(place, why.Named("REASON")), null);
        List<Pawn> going = ColonistOrders.CanReach(context, hatch, PathEndMode.OnCell);
        if (going.Count == 0) return new FloatMenuOption("PhobosHull_CannotGoThrough".Translate(place, "NoPath".Translate().CapitalizeFirst().Named("REASON")), null);
        return ColonistOrders.Send("PhobosHull_GoThrough".Translate(place), going, HullDefOf.PhobosHull_ThroughHatch, hatch);
    }
}

[DefOf]
public static class HullDefOf
{
    public static ThingDef PhobosHullHatch = null!;
    public static JobDef PhobosHull_ThroughHatch = null!;
    public static MapGeneratorDef PhobosHullRoomMap = null!;

    static HullDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(HullDefOf));
}
