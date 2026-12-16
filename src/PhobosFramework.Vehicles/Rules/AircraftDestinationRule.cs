namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What an aircraft is aimed at on the world map.</summary>
public enum DestinationKind
{
    /// <summary>A tile with nothing on it.</summary>
    OpenTile,
    /// <summary>Another faction's town (or the player's own, which is never attacked).</summary>
    Town,
    /// <summary>A place with a map of its own, or one to be made: a quest site, a camp, a ruin.</summary>
    OtherPlace,
    /// <summary>
    /// A mark on a tile with no map of its own: a relay mast, a caravan, a traveller (Framework 0.681.1). Vehicle Framework lands on its tile
    /// as on an open one, so this rule does too.
    /// </summary>
    MarkOnTile,
    /// <summary>
    /// A place whose map is not made yet, that is no town and that Vehicle Framework neither lands in nor beside (Framework 0.735.0; the
    /// owner's report of 16 Dec 2026: the C-17 "has nothing it can do at Merchant's guild", Vanilla Factions Expanded - Medieval 2's
    /// travelling caravan). Vehicle Framework offers no choice there for any aircraft, whatever its ground rule, so this rule lands beside
    /// it, where a caravan gets the place's own buttons (trade, attack).
    /// </summary>
    PlaceNoWayIn,
}

/// <summary>The destination this rule adds where Vehicle Framework offered none for the aircraft's own ground rule.</summary>
public enum DestinationAdd
{
    None,
    /// <summary>Attack the town, landing at its edge, its centre, or where the player picks.</summary>
    AttackTown,
    /// <summary>Land on the open tile; the aircraft waits there as a caravan until it takes off again.</summary>
    LandHere,
    /// <summary>Land on the place's tile, beside it, as on an open tile; the caravan then gets the place's own buttons.</summary>
    LandBeside,
}

/// <summary>Why an aircraft has nothing it can do where it is aimed.</summary>
public enum DestinationRefusal
{
    None,
    /// <summary>The ground itself is closed: mountains or water.</summary>
    Ground,
    /// <summary>The place was left too lately to go back in yet.</summary>
    TooSoon,
    /// <summary>An open tile, with nothing to land on there.</summary>
    OpenGround,
    /// <summary>A place where nothing is open to this aircraft.</summary>
    NothingAtPlace,
}

/// <summary>
/// Where an aircraft may go on the world map when its author closed all ground to it (Framework 0.582.0; the owner's report of 10 Dec 2026, the
/// C-17 refusing every town and open tile with only a sound; the owner's card the same day, "Add the choices"). Some authors mark every biome
/// impassable for their aircraft (the C-17 Globemaster III, Vanilla Vehicles Expanded's Warbird and Smuggler), so a landed aircraft never
/// drives across the world as a caravan. Vehicle Framework offers an attack on a town and a landing on an open tile only where its world path
/// grid lets the vehicle onto the tile, so for these aircraft it offers neither, and its picker refuses with no word. Where the ground is
/// closed only by the aircraft's own rule, and the world's ground is open, this adds the two back. Game-free.
/// </summary>
public static class AircraftDestinationRule
{
    /// <summary>
    /// What to add at a destination. Nothing where the setting is off; where a map is open (Vehicle Framework lands there itself); where the
    /// world's ground is closed (mountains, water, orbit); where the aircraft's own ground rule lets it on (Vehicle Framework already offered
    /// both), except at a place it offers no way into, which it leaves empty for every aircraft; or at a town that cannot be attacked or was
    /// left too lately. Landing beside a place enters no map, so a place left lately still takes it.
    /// </summary>
    public static DestinationAdd Add(bool settingOn, DestinationKind kind, bool hasMap, bool aircraftGroundOpen, bool worldGroundOpen,
        bool attackable, bool tooSoon)
    {
        if (!settingOn || hasMap || !worldGroundOpen) return DestinationAdd.None;
        if (kind == DestinationKind.PlaceNoWayIn) return DestinationAdd.LandBeside;
        if (aircraftGroundOpen) return DestinationAdd.None;
        return kind switch
        {
            DestinationKind.Town => attackable && !tooSoon ? DestinationAdd.AttackTown : DestinationAdd.None,
            DestinationKind.OpenTile or DestinationKind.MarkOnTile => DestinationAdd.LandHere,
            _ => DestinationAdd.None,
        };
    }

    /// <summary>
    /// Why there is nothing to do at a destination that offers no choice at all, so the picker says it rather than refusing silently. The
    /// closed ground comes first, as it holds whatever else is true; then a place left too lately; then the open tile or the place itself.
    /// </summary>
    public static DestinationRefusal Refusal(DestinationKind kind, bool worldGroundOpen, bool tooSoon)
    {
        if (!worldGroundOpen) return DestinationRefusal.Ground;
        if (tooSoon) return DestinationRefusal.TooSoon;
        return kind is DestinationKind.OpenTile or DestinationKind.MarkOnTile ? DestinationRefusal.OpenGround : DestinationRefusal.NothingAtPlace;
    }
}
