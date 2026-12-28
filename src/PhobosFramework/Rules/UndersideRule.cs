namespace Phobos.Framework.Rules;

/// <summary>What stands over a network's pieces: a building, which stays, or a vehicle, which leaves again.</summary>
public enum UndersideHost
{
    Building,
    Vehicle,
}

/// <summary>What a new piece of a network does on a cell that already has one (rule 3).</summary>
public enum PieceMeeting
{
    /// <summary>Nothing of the same network is there: it goes down beside whatever else is.</summary>
    Lays,
    /// <summary>A piece of the same network is there and the new one may take its place: the builder takes the old one up first.</summary>
    Replaces,
    /// <summary>A piece of the same network is there and the new one may not take its place.</summary>
    Refused,
}

/// <summary>
/// The rules a building's and a vehicle's undersides follow, kept once (Framework 0.776.0; the owner's card pu-one-rule of 18 Dec 2026, "Yes, as the next pipe
/// slice"; docs/development/pipe-undersides.md). An underside is a host's footprint counted as one network: our own gas, liquid and heated pipes count it with no
/// pieces (MapComponent_PhobosPipes), and other mods' networks get our hidden pieces (PipeUnderlay). Each rule here was paid for on the vehicles first, and the
/// game's side of each asks this class rather than deciding for itself; a code guard (config/code-guards.json, "underside-") refuses a second copy.
/// <list type="number">
/// <item>Every edge cell joins whatever of the network is beside it (the plants part's PipeNetRule.Edges finds them).</item>
/// <item>Nothing of the network is laid by a player inside a host's footprint while the host owns it there (<see cref="PlayerMayLayUnder"/>).</item>
/// <item>One piece of a network a cell; a second is refused or replaces the first (<see cref="Meets"/>, <see cref="ValveCounts"/>).</item>
/// <item>Pieces we lay are hidden and refund nothing (<see cref="RefundsWhenTakenApart"/>), and never go where a piece already is (<see cref="WeLay"/>).</item>
/// <item>Everything derived is worked out after a load, at the first look, never while the map loads or draws: each network is built lazily, at its first look, and
/// where that look comes from the map's drawing, what it changes is redrawn at the next frame (<see cref="RedrawsNow"/>, <see cref="RedrawsLeftOver"/>; Framework 0.777.2).</item>
/// <item>A building that owns a network beneath it carries it through from side to side, good by good, as its own pipe (<see cref="PassesThrough"/>, Framework
/// 0.852.1); a loose piece left beneath it counts for nothing (<see cref="PieceBeneathJoins"/>).</item>
/// </list>
/// Where a building and a vehicle differ, and why: a building stays, so it clears its ground as it is built (<see cref="TakesUpPlayersPiece"/>); a vehicle
/// leaves again, so it never removes a pipe the player built, and that pipe stays part of the network beneath it.
/// </summary>
public static class UndersideRule
{
    // ---- Rule 2 ----

    /// <summary>Whether a player may lay a piece of a network on a cell of a host's footprint: never while the host owns that network there.</summary>
    public static bool PlayerMayLayUnder(bool hostOwnsNetworkThere) => !hostOwnsNetworkThere;

    // ---- Rule 3 ----

    /// <summary>What a new piece does on a cell, by whether a piece of the same network is there and whether the game lets the new one replace it.</summary>
    public static PieceMeeting Meets(bool sameNetworkHere, bool mayReplace) =>
        !sameNetworkHere ? PieceMeeting.Lays : mayReplace ? PieceMeeting.Replaces : PieceMeeting.Refused;

    /// <summary>
    /// Which of two pieces left on one cell counts, where an older save has both (Framework 0.775.0): the valve, as it was put there to part the run. True where
    /// the piece already counted keeps its place over the one that comes now.
    /// </summary>
    public static bool ValveCounts(bool countedIsValve, bool comingIsValve) => countedIsValve && !comingIsValve;

    // ---- Rule 4 ----

    /// <summary>Whether a piece gives back materials when taken apart: never one we laid, which would make them from nothing at every stop.</summary>
    public static bool RefundsWhenTakenApart(bool laidByUs) => !laidByUs;

    /// <summary>
    /// Whether we lay a hidden piece on a cell of a host's footprint: only where none of the network already is, where the player has not taken one of ours up
    /// while the host stands there, and where such a piece can stand at all (no conduit on water).
    /// </summary>
    public static bool WeLay(bool pieceAlreadyHere, bool playerTookOneUpHere, bool canStandHere) => !pieceAlreadyHere && !playerTookOneUpHere && canStandHere;

    // ---- Rule 5 ----

    /// <summary>
    /// Whether a network worked out now asks the map to redraw what it changed (a pipe's colour, the arms beside a machine) at once (Framework 0.777.2; slice 4 of
    /// docs/development/pipe-undersides.md). Never while the map is being drawn: at a load the game makes its drawing sections one by one, and a pipe printed in
    /// one of them can be the first to ask for its network, so a redraw asked then can fall in a section not yet made (the owner's load of 18 Dec 2026, "Exception
    /// printing PhobosChemistry_LiquidPipe ... at MapDrawer.MapMeshDirty"). What it would have asked waits for the next frame instead.
    /// </summary>
    public static bool RedrawsNow(bool whileDrawing) => !whileDrawing;

    /// <summary>Whether the redraws left from a network worked out while drawing are asked for now: at the next frame, once drawing is over.</summary>
    public static bool RedrawsLeftOver(int waiting, bool whileDrawing) => waiting > 0 && RedrawsNow(whileDrawing);

    // ---- Rule 6, and where the two hosts differ ----

    /// <summary>
    /// Whether a run passes through a host from one side to another (Framework 0.852.1; the owner's rule of 9 Nov 2026, "a pipe touching any side connects and a
    /// run passes through", and their report of 22 Dec 2026 of silos in a row of which only the first filled). A building does, for the goods it has stores for: each
    /// good has a layer of its own since 0.805.0, so two goods never meet under it. Not on a heated line, where each line keeps its own heat and one cold length
    /// stops the whole of it: joined through a tank, a line laid new would set a working one solid. A vehicle is a tank on a hose, not a length of pipe.
    /// </summary>
    public static bool PassesThrough(UndersideHost host, bool lineKeepsHeat) => host == UndersideHost.Building && !lineKeepsHeat;

    /// <summary>
    /// Whether a piece of a network lying beneath a host counts as part of that network. Under a building that owns the network it does not: the footprint is the
    /// building's own, and a piece left there from before would be a second pipe on the same cells, and a good the building has no store for would pass under it unseen. Under a vehicle it does: the player built it,
    /// and the vehicle will leave again. A host that does not own the network leaves its pieces to it, as a conduit passes under a bed.
    /// </summary>
    public static bool PieceBeneathJoins(UndersideHost host, bool hostOwnsNetwork) => host == UndersideHost.Vehicle || !hostOwnsNetwork;

    /// <summary>
    /// Whether a host takes up a player's piece of a network beneath it as it comes: a building does, for the networks it owns, as the game's power buildings take
    /// up the conduits under them; a vehicle never does, because it leaves again.
    /// </summary>
    public static bool TakesUpPlayersPiece(UndersideHost host, bool hostOwnsNetwork) => host == UndersideHost.Building && hostOwnsNetwork;

    /// <summary>
    /// Whether a vehicle meets our own pipes of a good at all (the owner's card pu-vehicles-our-pipes of 18 Dec 2026: "Yes, for vehicles with a tank that can hold
    /// the good"): parked as its other pipes are (<see cref="Lays"/>), with a tank set to a load that names the good the run carries. A truck with no tank, or the
    /// wrong load, ignores the pipe.
    /// </summary>
    public static bool VehicleMeetsPipe(bool parked, bool tankTakesGood) => parked && tankTakesGood;

    /// <summary>
    /// Whether, once, at the first load of a save from before Framework 0.775.0, a player's piece beneath a host is taken up (the owner's card pu-old-pipes of 18
    /// Dec 2026: "Take them up once, at the next load: Only for buildings though, not for vehicles of any kind"). The same as the rule a new host follows as it is
    /// built, applied to what an older save left, and never again after.
    /// </summary>
    public static bool TakesUpOldPiece(UndersideHost host, bool hostOwnsNetwork, bool alreadyDone) => !alreadyDone && TakesUpPlayersPiece(host, hostOwnsNetwork);

    // ---- When a vehicle's pieces lie beneath it (moved here from UnderlayRule, Framework 0.776.0) ----

    /// <summary>
    /// Whether a vehicle's pieces should lie beneath it now (Framework 0.108.0; owner, 13 Nov 2026): a vehicle of the player's, standing on a map and not moving.
    /// Framework 0.618.1 (the owner's answer of 12 Dec 2026, R5, "Keep them down until it moves"): starting the engine no longer takes them up.
    /// Framework 0.965.1: nor one in the air. An aircraft flying over the map is on it and drives nowhere, so it read as parked, and laid its
    /// conduits and pipes on whatever ground it was over.
    /// </summary>
    public static bool Lays(bool spawned, bool players, bool moving, bool airborne = false) => spawned && players && !moving && !airborne;

    /// <summary>
    /// Whether a piece we laid is taken up again at a look though its vehicle stands parked (Framework 0.965.1): when it no longer lies beneath
    /// it. However the vehicle came to stand elsewhere (flown, slid, or put there by another mod with no word of it), what it left behind is not
    /// its own underside any more. A battery metered through such a piece charged from a grid the vehicle did not stand on, or from none.
    /// </summary>
    public static bool TakesUpLeftBehind(bool laidByUs, bool sameMap, bool beneathNow) => laidByUs && !(sameMap && beneathNow);

    /// <summary>
    /// Whether a service draws water, so its vehicle lays plumbing: a fixed figure of litres, or a parameter that holds them (Framework 0.296.1: the steam
    /// locomotives' water stop sets its litres per loadout, and laid none while only the fixed figure was read).
    /// </summary>
    public static bool ServiceTakesWater(float litres, string? litresParameter, string? scaledLitresParameter) =>
        litres > 0f || !string.IsNullOrEmpty(litresParameter) || !string.IsNullOrEmpty(scaledLitresParameter);

    /// <summary>
    /// Whether a piece found on a thing's own footprint is taken back as the thing's own, once, after a load: only a piece of the old hidden kind earlier versions
    /// laid, on a cell the thing holds nothing on, by an underlay saved before Framework 0.108.0 (one that never adopted). A loading fault in Framework 0.107.0
    /// lost track of such pieces; they stood orphaned under the things that laid them.
    /// </summary>
    public static bool Adopts(bool adoptedBefore, bool oldHiddenKind, bool cellAlreadyHeld) => !adoptedBefore && oldHiddenKind && !cellAlreadyHeld;
}
