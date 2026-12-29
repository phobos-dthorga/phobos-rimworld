using RimWorld.Planet;

namespace Phobos.Radio.Services;

/// <summary>
/// What the air and the colony's paper make of a boat another side's yard builds or hands over for the colony (Radio 0.607.0; SO20 in
/// docs/development/strategic-submarine-order.md): the town that did it tells of it, if it sends. It is news and no more: nobody learns anything by it that they could act on.
/// The words are the caller's, whose boat it is.
/// <para>Cost: nothing between sales.</para>
/// </summary>
public static class BoatNews
{
    /// <summary>
    /// Writes a sale's news: a line in the radio's log, and a story for the paper ranked by her price. False, with nothing written, when the town is gone or has nothing on
    /// the air to tell it by.
    /// </summary>
    public static bool Tell(Settlement? town, string boat, string log, string paper, double silver)
    {
        if (town == null || !TownRadios.Sends(town)) return false;
        RadioLog.Add(RadioLogKind.World, log);
        Gazette.Sold(boat, paper, silver);
        return true;
    }
}
