namespace Phobos.Framework.Rules;

/// <summary>
/// When a vehicle lays its network pieces (pipes, conduits) beneath it, game-free (Framework 0.108.0; owner, 13 Nov 2026: "only appear when the vehicle is
/// powered off ... performant that way", and "should appear though regardless, so players are not confused";
/// docs/development/network-underlays.md). A vehicle of the player's, standing on a map and not moving, lays them across its whole footprint, whether or
/// not a run touches it, and takes them up the moment it moves. Framework 0.618.1 (the owner's answer of 12 Dec 2026, performance round two R5, "Keep them
/// down until it moves"): starting the engine no longer takes them up, since a vehicle started where it stands still stands on its hookups, and every piece
/// taken up or laid makes the game rebuild that net. While its engine runs the grid still gives it nothing; the engine does that work.
/// </summary>
public static class UnderlayRule
{
    /// <summary>Whether the vehicle's pieces should lie beneath it now.</summary>
    public static bool Lays(bool spawned, bool players, bool moving) => spawned && players && !moving;

    /// <summary>
    /// Whether a service draws water, so its vehicle lays plumbing: a fixed figure of litres, or a parameter that holds them (Framework 0.296.1:
    /// the steam locomotives' water stop sets its litres per loadout, and laid none while only the fixed figure was read).
    /// </summary>
    public static bool ServiceTakesWater(float litres, string? litresParameter, string? scaledLitresParameter) =>
        litres > 0f || !string.IsNullOrEmpty(litresParameter) || !string.IsNullOrEmpty(scaledLitresParameter);

    /// <summary>
    /// Whether a piece found on a thing's own footprint is taken back as the thing's own, once, after a load: only a piece of the old hidden kind earlier
    /// versions laid, on a cell the thing holds nothing on, by an underlay saved before Framework 0.108.0 (one that never adopted). A loading fault in
    /// Framework 0.107.0 lost track of such pieces; they stood orphaned under the things that laid them.
    /// </summary>
    public static bool Adopts(bool adoptedBefore, bool oldHiddenKind, bool cellAlreadyHeld) => !adoptedBefore && oldHiddenKind && !cellAlreadyHeld;
}
