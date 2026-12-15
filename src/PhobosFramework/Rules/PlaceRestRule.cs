namespace Phobos.Framework.Rules;

/// <summary>How deeply a place is put away (PS1 in docs/development/places-that-sleep.md). Saved by name.</summary>
public enum PlaceDepth
{
    /// <summary>Ticking as the game ticks it.</summary>
    Awake,
    /// <summary>Its map still loaded, its things off the game's tick lists and its map ticks skipped (PS2).</summary>
    Resting,
    /// <summary>Its map removed, everything in a ledger (PS10; not built yet).</summary>
    Asleep,
}

/// <summary>How a place came to rest (PS3). Saved by name.</summary>
public enum RestHow
{
    /// <summary>The player gave the order.</summary>
    ByOrder,
    /// <summary>A day passed with none of the player's people there, and nobody looking.</summary>
    ByItself,
}

/// <summary>What woke a place (PS4). Saved nowhere; its name picks the message's text.</summary>
public enum WakeCause
{
    /// <summary>The player gave the order.</summary>
    Order,
    /// <summary>The player looked at its map.</summary>
    Viewed,
    /// <summary>An incident was aimed at it, and it woke before the incident ran.</summary>
    Incident,
    /// <summary>Someone's code put a thing of its map on a tick list: arrivals by caravan, pods, shuttle, vehicle or gravship among them.</summary>
    ThingArrived,
    /// <summary>The game is closing it, or our code stood down (a load that could not rest it again).</summary>
    StoodDown,
}

/// <summary>Why a place may not rest now, the first found (PS3). Saved nowhere; its name picks the reason's text.</summary>
public enum RestWait
{
    None,
    /// <summary>It is already resting.</summary>
    AlreadyResting,
    /// <summary>Another mod rests or owns this map (PS13).</summary>
    OtherModsMap,
    /// <summary>Its map is the one the player is looking at.</summary>
    InView,
    /// <summary>A fire burns there (RL5).</summary>
    Fire,
    /// <summary>Someone hostile who can still fight is there (RL5).</summary>
    Fight,
    /// <summary>Someone there is in a mental break (RL5).</summary>
    MentalBreak,
    /// <summary>An operation is under way there (RL5).</summary>
    Operation,
    /// <summary>Someone there is giving birth (RL5).</summary>
    Birth,
    /// <summary>One of the player's people there is drafted.</summary>
    Drafted,
    /// <summary>A caravan is forming there.</summary>
    CaravanForming,
    /// <summary>The player's people there are on a shared job of the game's (a ritual, a party, a gathering).</summary>
    SharedJob,
    /// <summary>A caravan, transport pods or a shuttle are on their way to it.</summary>
    OnTheirWay,
    /// <summary>Only when it would rest by itself: some of the player's people are there.</summary>
    PeopleThere,
    /// <summary>Only when it would rest by itself: the player's people were there, or the player looked, less than a day ago.</summary>
    RecentlyVisited,
}

/// <summary>What is known of a place when asking whether it may rest: counts and flags, filled by the game's side.</summary>
public readonly record struct PlaceFacts(
    bool Resting, bool OtherModsMap, bool InView, int Fires, int Hostiles, int InMentalBreak, int Operations, int Births, int Drafted,
    bool CaravanForming, int SharedJobs, int OnTheirWay, int PlayersPeople);

/// <summary>
/// Places that rest, game-free (PS1 to PS5 in docs/development/places-that-sleep.md): whether a place may rest now and the first reason it
/// may not, when one rests by itself, and how deeply it may be put away. Rooms that close share their reasons to wait (RL5): those come from
/// <see cref="RoomLedgerRule.Wait"/>, never a second copy.
/// </summary>
public static class PlaceRestRule
{
    /// <summary>
    /// How long a place must go with none of the player's people there, and unlooked at, before it rests by itself: a day, as Custom Base
    /// Framework rests its levels [O: card ps-when, "by itself after a day with none of your people there"]. In game ticks.
    /// </summary>
    public const int UnvisitedTicks = 60_000;

    /// <summary>How often the places are looked over for one to rest by itself, and the player's people counted on each: an in-game hour.</summary>
    public const int LookEveryTicks = 2_500;

    /// <summary>
    /// Why the place may not rest now, or <see cref="RestWait.None"/>. <paramref name="byOrder"/>: the player asked; then the player's own
    /// people may be there, and no time need have passed. <paramref name="ticksUnvisited"/>: since the player's people were last there or
    /// the player last looked, for a rest by itself.
    /// </summary>
    public static RestWait Wait(PlaceFacts place, bool byOrder, int ticksUnvisited)
    {
        if (place.Resting) return RestWait.AlreadyResting;
        if (place.OtherModsMap) return RestWait.OtherModsMap;
        if (place.InView) return RestWait.InView;
        RestWait shared = RoomLedgerRule.Wait(new CloseFacts(place.Fires, place.Hostiles, place.InMentalBreak, place.Operations, place.Births, Unliftable: 0)) switch
        {
            CloseWait.Fire => RestWait.Fire,
            CloseWait.Fight => RestWait.Fight,
            CloseWait.MentalBreak => RestWait.MentalBreak,
            CloseWait.Operation => RestWait.Operation,
            CloseWait.Birth => RestWait.Birth,
            _ => RestWait.None,
        };
        if (shared != RestWait.None) return shared;
        if (place.Drafted > 0) return RestWait.Drafted;
        if (place.CaravanForming) return RestWait.CaravanForming;
        if (place.SharedJobs > 0) return RestWait.SharedJob;
        if (place.OnTheirWay > 0) return RestWait.OnTheirWay;
        if (byOrder) return RestWait.None;
        if (place.PlayersPeople > 0) return RestWait.PeopleThere;
        if (ticksUnvisited < UnvisitedTicks) return RestWait.RecentlyVisited;
        return RestWait.None;
    }

    /// <summary>The ticks since a place was last visited; a visit in the future (another save's clock) counts as now.</summary>
    public static int TicksUnvisited(int lastVisited, int now) => now > lastVisited ? now - lastVisited : 0;

    /// <summary>
    /// The deepest a place may be put away (PS5): a home or any place the game would keep may only rest, since the storyteller aims only at
    /// loaded maps and a home that slept would dodge its raids [O: card ps-homes, "Homes rest, never sleep"]. Only a place the game would
    /// remove anyway (a camp whose last person left) may sleep, which changes nothing the storyteller had.
    /// </summary>
    public static PlaceDepth Deepest(bool isHome, bool gameWouldRemove) =>
        !isHome && gameWouldRemove ? PlaceDepth.Asleep : PlaceDepth.Resting;

    /// <summary>Whether a saved place is to be rested again after a load (PS15): a resting one whose map is still there.</summary>
    public static bool RestAgainAfterLoad(PlaceDepth depth, bool mapThere) => depth == PlaceDepth.Resting && mapThere;
}
