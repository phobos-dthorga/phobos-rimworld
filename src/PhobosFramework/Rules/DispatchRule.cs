using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The sums of a dispatch, game-free (Framework 0.448.0; docs/development/faction-dispatches.md): how much of a thing a value buys, and how long the senders
/// wait for a place that cannot be reached. Figures of one kind of dispatch are in its Def.
/// </summary>
public static class DispatchRule
{
    /// <summary>How long they wait for a target that cannot be reached now (a ship in flight, a deck with no open spot), in ticks, before they give up
    /// and the goodwill returns: two days (authored).</summary>
    public const int PatienceTicks = 120000;

    /// <summary>How many of a thing worth <paramref name="each"/> silver make up <paramref name="silver"/>: the nearest whole number, and one at least.</summary>
    public static int CountFor(double silver, double each) => Math.Max(1, (int)Math.Round(silver / Math.Max(0.1, each), MidpointRounding.ToEven));

    /// <summary>At this goodwill or under, the game makes a neutral faction hostile.</summary>
    public const int HostileAt = -75;

    /// <summary>Ticks to make ready before they set out: a game hour (authored).</summary>
    public const int SetOutTicks = 2500;

    /// <summary>Ticks a tile where a kind of dispatch names none of its own (authored): about 720 km/h at the game's own hour, a fast transport.</summary>
    public const int UsualTicksPerTile = 100;

    /// <summary>
    /// The goodwill for goods worth <paramref name="silver"/>: a point for every <paramref name="silverPerPoint"/>, never under <paramref name="least"/> nor over
    /// <paramref name="most"/>, and then the share this faction asks (an ally less), one point at the least.
    /// </summary>
    public static int Goodwill(double silver, double silverPerPoint, int least, int most, double share) =>
        Math.Max(1, (int)Math.Round(Math.Clamp(silver / Math.Max(0.01, silverPerPoint), least, Math.Max(least, most)) * share, MidpointRounding.AwayFromZero));

    /// <summary>What comes back of a price: this share of it in whole points, rounded the player's way.</summary>
    public static int Back(int goodwill, double share) => (int)Math.Ceiling(Math.Max(0, goodwill) * Math.Clamp(share, 0.0, 1.0) - 1e-6);

    /// <summary>What comes back when somebody who was sent finds nothing left to do: half, for their trouble (authored).</summary>
    public const float NotNeededShare = 0.5f;

    /// <summary>The least Construction of somebody sent to work (authored): what a friendly town's mechanic has, and enough for any work of ours in the field.</summary>
    public const int VisitorSkill = 10;

    /// <summary>One part of a price as a share of it.</summary>
    public static float Share(int part, int whole) => whole <= 0 ? 0f : Math.Clamp((float)part / whole, 0f, 1f);

    /// <summary>Whether paying this much would make an enemy of a faction that thinks this of the player.</summary>
    public static bool WouldMakeAnEnemy(int theirGoodwill, int price) => theirGoodwill - price <= HostileAt;

    /// <summary>How long they take over so many world tiles, in ticks: an hour to set out and <paramref name="perTile"/> a tile, never outside the two limits. An
    /// unknown distance (infinity: another layer of the world, or no town of theirs) takes the longest.</summary>
    public static int JourneyTicks(double tiles, int perTile, int least, int most) =>
        (int)Math.Clamp(SetOutTicks + Math.Max(0.0, tiles) * perTile, least, Math.Max(least, most));

    /// <summary>
    /// A list as somebody on a bad line takes it down (Framework 0.453.0): how many of each, one of them lost or halved, the two rolls from 0 to 1 saying which and how. The only thing on a
    /// list is never lost, so a single item is always heard right.
    /// </summary>
    public static int[] Misheard(int[] counts, double which, double how)
    {
        var heard = (int[])counts.Clone();
        if (counts.Length == 0) return heard;
        int one = Math.Min(counts.Length - 1, (int)(Math.Clamp(which, 0.0, 1.0) * counts.Length));
        bool halved = counts.Length == 1 || how < 0.5 && counts[one] > 1;
        heard[one] = halved ? Math.Max(1, counts[one] / 2) : 0;
        return heard;
    }

    /// <summary>Whether they have waited long enough: <paramref name="since"/> is when the place was first not to be reached, or negative when it never was.</summary>
    public static bool GivesUp(int since, int now) => since >= 0 && (long)now - since >= PatienceTicks;
}
