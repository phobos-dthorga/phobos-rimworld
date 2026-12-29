using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Space;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// One thing a launch waits on (LC7 in docs/development/launch-control.md): what it is, and why it holds the launch, or null while it passes. Its
/// <paramref name="Label"/> (Framework 0.847.0) is the short word launch control's lamp shows ("Loaded", "Power"); with none, the board shows its id.
/// </summary>
public readonly record struct LaunchCheck(string Id, string? Why, string? Label = null)
{
    public bool Passed => Why == null;

    /// <summary>What a lamp shows for it.</summary>
    public string Shown => Label ?? Id;
}

/// <summary>Whether a launch point is open, or sealed shut so that it launches nothing (Framework 0.981.0; WM19 in docs/development/strategic-submarine-world.md). Saved as a
/// number: never renumber one.</summary>
public enum BayState
{
    Open = 0,
    /// <summary>To be sealed: it takes no load, and still counts.</summary>
    Sealing = 1,
    Sealed = 2,
    /// <summary>To be opened again: it takes no load yet, and does not count until it is done.</summary>
    Opening = 3,
}

/// <summary>
/// Anything that launches (Framework 0.846.0; LC7 and LC7a in docs/development/launch-control.md): a silo, a launch bay, one tube of a boat. It says where
/// it is, what it holds and takes, why it cannot launch now, and launches for a mission. A building's comp adds itself with
/// <see cref="LaunchPoints.Add"/> as it spawns and leaves with <see cref="LaunchPoints.Remove"/>; a hull gives its own through
/// <see cref="IPhobosLaunchHull"/>. Promised since Framework 0.847.0 (docs/modding/stability.md), once launch control's screen used it.
/// </summary>
public interface IPhobosLaunchPoint
{
    /// <summary>The building or hull it belongs to; with <see cref="Slot"/>, what a mission kept to one pad saves.</summary>
    Thing Owner { get; }
    /// <summary>Which of its owner's points it is, from 0.</summary>
    int Slot { get; }
    /// <summary>The tile it would launch from now; invalid while it is nowhere. A hull's changes.</summary>
    PlanetTile Tile { get; }
    /// <summary>Its number among the points of its home or hull.</summary>
    int PadNumber { get; }
    /// <summary>What it is called inside a sentence: "silo 3".</summary>
    string PadName { get; }
    /// <summary>The item it holds, or null.</summary>
    ThingDef? Held { get; }
    /// <summary>The Def names of the parts fitted to what it holds; null: it keeps a kind and no parts (a tube, LC7b), so the kind alone is matched.</summary>
    IReadOnlyCollection<string>? HeldParts { get; }
    /// <summary>The one item it is to be loaded with, or null for any.</summary>
    ThingDef? ChosenLoad { get; }
    /// <summary>Whether a mission may choose its load: empty, taking any load, and filled by haulers.</summary>
    bool FreeToAsk { get; }
    /// <summary>Whether this item could be launched from it. A sealed one takes nothing.</summary>
    bool CanTake(ThingDef item);
    /// <summary>Whether it was made for this item, sealed or not (Framework 0.981.0).</summary>
    bool MadeFor(ThingDef item) => CanTake(item);
    /// <summary>Whether it is open or sealed (Framework 0.981.0). Open unless it says so.</summary>
    BayState Bay => BayState.Open;
    /// <summary>What a launch now waits on, in the order it is asked. Worked out as it is read, so stop at the first that fails where one is enough.</summary>
    IEnumerable<LaunchCheck> Checks();
    /// <summary>Chooses its load for a mission; only asked while <see cref="FreeToAsk"/>.</summary>
    void AskFor(ThingDef item);
    /// <summary>Launches what it holds as this mission wants; false, and nothing spent, when it cannot.</summary>
    bool LaunchFor(PhobosMission mission);
    /// <summary>Whether what it holds can be taken out again (Framework 0.871.0). Not unless it says so.</summary>
    bool CanTakeOut => false;
    /// <summary>Takes out what it holds, unlaunched, and says where it went; null when nothing came out. Ask through <see cref="LaunchPoints.TakeOut"/>.</summary>
    string? TakeOut() => null;
}

/// <summary>A comp on something that moves and carries launch points of its own (LC7c): a boat's tubes.</summary>
public interface IPhobosLaunchHull
{
    /// <summary>Where it would launch from now; invalid while it is nowhere.</summary>
    PlanetTile LaunchTile { get; }
    IEnumerable<IPhobosLaunchPoint> LaunchPoints { get; }
    /// <summary>Whether a camera above could not make it out now whatever stands over it (Framework 0.970.0): a boat that is under. Not unless it says so.</summary>
    bool HiddenFromAbove => false;
    /// <summary>The last tick it lay at a home of its owner's, where its loads may have been changed (Framework 0.974.0); -1 for never, or where it keeps no count.</summary>
    int LastAtHome => -1;
}

/// <summary>A launch point that keeps its own number, given once by <see cref="LaunchPoints"/> and saved by it. Public since Framework 0.958.0, when
/// the strike silo's bay moved to the world part: a launcher in another code file takes a number the same way.</summary>
public interface INumberedPad
{
    /// <summary>The number held; 0 until one is given.</summary>
    int GivenNumber { get; set; }
}

/// <summary>
/// Every launch point there is (Framework 0.846.0; LC7c in docs/development/launch-control.md): each map keeps a list, added to as a point spawns, so
/// nothing looks through a map for one; a hull's come from the hull. It also gives each its number.
/// <para>Cost: a list add as a point spawns.</para>
/// </summary>
/// <summary>
/// A launcher's propellant that the player can order unloaded (Framework 0.958.0; docs/development/framework-homes.md, slice fh-s7): the plants part's
/// plant-held propellant is one. Launch control asks for it through <see cref="LaunchPoints.FuelOf"/>, so its screen names no class of the plants part.
/// </summary>
public interface IPhobosLaunchFuel
{
    /// <summary>Why its propellant cannot be ordered unloaded, or null. An order given can always be taken back.</summary>
    string? UnloadRefusal { get; }
    /// <summary>Whether the player has ordered its propellant unloaded.</summary>
    bool Unloading { get; }
    /// <summary>What the order does, for the button's tip.</summary>
    string UnloadTip { get; }
    /// <summary>Orders its propellant unloaded, or takes the order back.</summary>
    void SwitchUnloading();
}

public static class LaunchPoints
{
    /// <summary>A launcher's propellant as launch control's button orders it unloaded, or null where it burns none that is kept in a store (Framework 0.958.0).</summary>
    public static IPhobosLaunchFuel? FuelOf(Thing launcher)
    {
        if (launcher is not ThingWithComps with) return null;
        foreach (ThingComp comp in with.AllComps)
        {
            if (comp is IPhobosLaunchFuel fuel) return fuel;
        }
        return null;
    }

    static readonly Dictionary<Map, List<IPhobosLaunchPoint>> points = new();
    static readonly List<IPhobosLaunchPoint> none = new();

    /// <summary>Makes the button that opens launch control, given by the mod whose screen it is (Framework 0.852.0); null without it. A hull shows it among her own.</summary>
    public static System.Func<Gizmo>? ControlButton;

    /// <summary>Adds a building's point as it spawns (from PostSpawnSetup), and numbers it unless a save is loading, when the others are not all there yet.</summary>
    public static void Add(IPhobosLaunchPoint point, Map map, bool respawningAfterLoad)
    {
        // Maps of an earlier game, or since removed, are let go here: a point spawning is rare.
        foreach (Map gone in points.Keys.Where(static one => !Find.Maps.Contains(one)).ToList())
            if (gone != map) points.Remove(gone);
        if (!points.TryGetValue(map, out List<IPhobosLaunchPoint>? list)) points[map] = list = new List<IPhobosLaunchPoint>();
        if (!list.Contains(point)) list.Add(point);
        if (respawningAfterLoad || point is not INumberedPad pad) return;
        // One that moved here with its number (a gravship's) gives it up if another here holds it.
        if (pad.GivenNumber > 0 && list.Any(one => one != point && one is INumberedPad other && other.GivenNumber == pad.GivenNumber)) pad.GivenNumber = 0;
        if (pad.GivenNumber <= 0) GiveNumbers(map);
    }

    /// <summary>Takes a point out as it leaves its map (from PostDeSpawn).</summary>
    public static void Remove(IPhobosLaunchPoint point, Map map)
    {
        if (points.TryGetValue(map, out List<IPhobosLaunchPoint>? list)) list.Remove(point);
    }

    /// <summary>The launch points standing on a map, in no order.</summary>
    public static IReadOnlyList<IPhobosLaunchPoint> On(Map? map) => map != null && points.TryGetValue(map, out List<IPhobosLaunchPoint>? list) ? list : none;

    /// <summary>A hull's launch points; none for a thing that has none.</summary>
    public static IEnumerable<IPhobosLaunchPoint> Of(Thing? hull) => HullOf(hull)?.LaunchPoints ?? none;

    /// <summary>The part of a thing that carries launch points, or null.</summary>
    public static IPhobosLaunchHull? HullOf(Thing? hull)
    {
        if (hull is ThingWithComps { Destroyed: false } withComps)
            foreach (ThingComp comp in withComps.AllComps)
                if (comp is IPhobosLaunchHull found) return found;
        return null;
    }

    /// <summary>The player's hulls with launch points, on maps and on the world map. It walks the player's pawns: for a menu opened, never for a look.</summary>
    public static List<Thing> Hulls()
    {
        var hulls = new List<Thing>();
        void Take(IEnumerable<Pawn> pawns)
        {
            foreach (Pawn pawn in pawns)
                if (pawn.Faction == Faction.OfPlayer && HullOf(pawn) != null && !hulls.Contains(pawn)) hulls.Add(pawn);
        }
        foreach (Map map in Find.Maps) Take(map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer));
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            if (caravan.IsPlayerControlled) Take(caravan.PawnsListForReading);
        return hulls;
    }

    /// <summary>Whether a point holds this item with these parts. Parts of null are unknown, and any will do (LC4); a point that keeps no parts is matched
    /// by its kind alone (LC7b).</summary>
    public static PackageFit Fit(IPhobosLaunchPoint point, ThingDef? item, IReadOnlyCollection<string>? parts) =>
        PackageRule.Fit(point.Held?.defName, point.HeldParts, item?.defName, point.HeldParts == null ? null : parts);

    /// <summary>The first reason a point cannot launch now, or null: it can.</summary>
    public static string? Why(IPhobosLaunchPoint point)
    {
        foreach (LaunchCheck check in point.Checks())
            if (!check.Passed) return check.Why;
        return null;
    }

    /// <summary>Why what a point holds cannot be taken out now, or null: it can (Framework 0.871.0).</summary>
    public static string? TakeOutRefusal(IPhobosLaunchPoint point) => point.Held == null ? "PhobosSpace_NothingToTakeOut".Translate().Resolve()
        : point.CanTakeOut ? null : "PhobosSpace_CannotTakeOut".Translate().Resolve();

    /// <summary>The player's order to take out what a point holds, from its own button or launch control: done, and said.</summary>
    public static bool TakeOut(IPhobosLaunchPoint point)
    {
        string? why = TakeOutRefusal(point), held = point.Held?.label;
        string? says = why == null ? point.TakeOut() : null;
        Messages.Message(says ?? why ?? "PhobosSpace_CannotTakeOut".Translate().Resolve(), point.Owner, says != null ? MessageTypeDefOf.TaskCompletion : MessageTypeDefOf.RejectInput, historical: false);
        if (says != null && Seen.Wants("framework.launch-take-out", point.Owner, point.Owner.def.defName))
            Seen.Note("framework.launch-take-out", point.Owner, held, point.Owner.def.defName);
        return says != null;
    }

    /// <summary>Numbers every point of a map that has none yet, in the order they were built (LC1).</summary>
    public static void GiveNumbers(Map map)
    {
        List<IPhobosLaunchPoint> pads = On(map).Where(static one => one is INumberedPad).OrderBy(static one => one.Owner.thingIDNumber).ToList();
        int[] numbers = LaunchPadRule.Number(pads.Select(static one => ((INumberedPad)one).GivenNumber).ToList());
        for (int i = 0; i < pads.Count; i++) ((INumberedPad)pads[i]).GivenNumber = numbers[i];
    }
}
