namespace Phobos.Radio.Physics;

/// <summary>
/// Whether an answer kept about a thing on a map may still be handed out (Radio 0.590.2), game-free. An answer kept for some ticks outlives the thing's stay
/// on its map: a gravship takes a radio terminal along in the middle of them, a colonist packs it up, or the whole map goes. The passive radar's kept picture did
/// so on 28 Dec 2026, and read the map of a terminal that stood on none.
/// <para>So the map an answer was worked out for is kept beside it, and the two are compared as it is handed out. That needs no word from the thing as it goes: the
/// game gives a comp none when a whole map is removed.</para>
/// </summary>
public static class KeptStandRule
{
    /// <summary>The number for "on no map": the game counts its maps from 0.</summary>
    public const int Nowhere = -1;

    /// <summary>Whether it stands now where it stood when the answer was worked out. One that has gone, or landed elsewhere, is worked out afresh.</summary>
    public static bool Holds(int workedOutOn, int standsOn) => standsOn != Nowhere && standsOn == workedOutOn;
}
