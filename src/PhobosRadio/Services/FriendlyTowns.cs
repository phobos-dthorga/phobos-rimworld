using System;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The one "friendly town in reach of a home with a station" question, and the town a letter came from (Signals and Society 0.526.2, the
/// owner's card rv-merge-friendly-town of 20 Dec 2026). Notices, referrals and work by post each asked it by themselves and had drifted:
/// two measured distance across world layers until 0.524.1, the third did not. Held by the code guard "radio-friendly-town".
/// <para>Cost: one pass over the world's towns, with <see cref="TownPost.Nearest"/> for each friendly one; asked only on a day a letter
/// may come (<see cref="LetterPace.Due"/>).</para>
/// </summary>
public static class FriendlyTowns
{
    /// <summary>A faction that is not the player's, not hostile to the player, and talks by radio.</summary>
    public static bool Friendly(Faction? faction) => faction is { IsPlayer: false } other && !other.HostileTo(Faction.OfPlayer) && FactionDoctors.Talks(other);

    /// <summary>
    /// A friendly town chosen at random among those within <paramref name="reachTiles"/> of the colony's home nearest it with a station,
    /// with that home; null with none. <paramref name="onSurface"/> keeps only towns on the planet's ground (those a quest can send the colony
    /// to); <paramref name="also"/> adds the caller's own test of a town and its home. A home on another world layer is never in reach
    /// (<see cref="WorldPlaces.TilesApart"/>).
    /// </summary>
    public static (Settlement town, Map home)? InReach(float reachTiles, bool onSurface, Func<Settlement, Map, bool>? also = null)
    {
        Settlement? town = Find.WorldObjects.Settlements.Where(town => Friendly(town.Faction) && (!onSurface || WorldPlaces.OnSurface(town.Tile))
                && TownPost.Nearest(town) is { } home && WorldPlaces.TilesApart(home.Tile, town.Tile) <= reachTiles && (also == null || also(town, home)))
            .RandomElementWithFallback();
        return town != null && TownPost.Nearest(town) is { } near ? (town, near) : null;
    }

    /// <summary>The town a letter of <paramref name="kind"/> came from, named in its fact <paramref name="factTown"/>, while it stands and is not hostile; else null.</summary>
    public static Settlement? OfLetter(PhobosMessage letter, PhobosMailKindDef kind, string factTown)
    {
        if (letter.kind != kind) return null;
        int id = MailFactsRule.Numbers(letter.data, factTown).FirstOrDefault();
        return Find.WorldObjects.Settlements.Find(town => town.ID == id) is { Destroyed: false, Faction: { IsPlayer: false } faction } found && !faction.HostileTo(Faction.OfPlayer) ? found : null;
    }
}

/// <summary>
/// How a kind of town letter paces itself (Signals and Society 0.526.2, card rv-merge-friendly-town): no sooner than <c>everyDays</c> after the
/// last one kept in the mail, then a chance each day. The last one is read from the mail once a game and kept here for that game, so a load
/// never needs a saved field. One per kind of letter.
/// </summary>
public sealed class LetterPace
{
    readonly Func<PhobosMailKindDef> kind;
    readonly float everyDays, dailyChance;
    long lastAt;
    Game? lastGame;
    // Its day came and the home's box had no room (Radio 0.582.0, RW28): it asks again each day, with no new chance. Not saved: after a load the chance is simply drawn again.
    bool waits;

    /// <param name="kind">The letter's kind, asked when first needed (a DefOf is filled after the static fields are made).</param>
    public LetterPace(Func<PhobosMailKindDef> kind, float everyDays, float dailyChance) => (this.kind, this.everyDays, this.dailyChance) = (kind, everyDays, dailyChance);

    /// <summary>Whether today may bring one: the days since the last are up, and then the day's chance fell, or fell before and found no room.</summary>
    public bool Due()
    {
        if (lastGame != Current.Game) (lastGame, lastAt, waits) = (Current.Game, LastKept(), false);
        return Find.TickManager.TicksAbs - lastAt >= (long)(everyDays * GenDate.TicksPerDay) && (waits || Rand.Chance(dailyChance));
    }

    /// <summary>Whether the home it would go to has room for a letter nobody asked for (<see cref="MailBudget"/>); where not, it waits for a day that has.</summary>
    public bool Room(Map home)
    {
        waits = !MailBudget.Room(home.Parent);
        return !waits;
    }

    /// <summary>One was written now.</summary>
    public void Sent() => (lastAt, waits) = (Find.TickManager.TicksAbs, false);

    /// <summary>When the last letter of this kind kept in the mail came; 0 with none.</summary>
    long LastKept()
    {
        PhobosMailKindDef of = kind();
        foreach (PhobosMessage message in PhobosMail.Messages.Reverse())
            if (message.kind == of) return message.arrivedAt;
        return 0;
    }
}
