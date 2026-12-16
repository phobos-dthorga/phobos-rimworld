using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The trust ledger (Radio 0.480.0; docs/development/client-states-wars-diplomacy.md, slice 7 step 1, DS6 and DS7; the owner's cards S3 and S4 of 15 Dec
/// 2026). Both ways: a faction's trust in the colony, from what the colony kept and broke, and the colony's trust in them, from what they did. Each entry
/// is booked once, where the deed happens (a promise ended, a client's call answered or let run out, help given, a war declared, a wrong noted, a treaty
/// kept or broken), and fades by halves: every two years, a broken treaty every four. Trust is the sum, held between -100 and 100; a stranger is at
/// nought. <b>No dice and no drift of its own.</b> The saved entries are on the war list (<see cref="GameComponent_PhobosWars.TrustLedger"/>).
/// <para>Cost: nothing per tick. A booking is one entry added; trust is a walk of the ledger (dozens of entries), read when a proposal is weighed, a quadrum
/// turns or the Diplomacy page draws; faded entries are let go once a day (the hour's treaty look, in its first hour).</para>
/// </summary>
[StaticConstructorOnStartup]
public static class Trust
{
    internal static TreatyFigures F => RadioRulesDef.Current.treaties;
    static GameComponent_PhobosWars? Store => GameComponent_PhobosWars.Current;

    static Trust()
    {
        MailPromises.Ended += PromiseEnded;
        GameComponent_PhobosWars.WrongNoted += WrongNoted;
        FactionThanks.Given += Helped;
    }

    /// <summary>What a deed weighs before it fades, by the figures.</summary>
    public static float WeightOf(TrustDeed deed) => deed switch
    {
        TrustDeed.TreatyKept => F.treatyKept,
        TrustDeed.TreatyBroken => F.treatyBroken,
        TrustDeed.PromiseKept => F.promiseKept,
        TrustDeed.PromiseBroken => F.promiseBroken,
        TrustDeed.CallAnswered => F.callAnswered,
        TrustDeed.CallIgnored => F.callIgnored,
        TrustDeed.Help => F.help,
        TrustDeed.WarDeclared => F.warDeclared,
        TrustDeed.Raid => F.raid,
        TrustDeed.Attack => F.attack,
        TrustDeed.HeardBreak => F.treatyBroken * F.heardShare,
        _ => 0f,
    };

    /// <summary>Whether a faction may hold trust at all: people of another faction, not beaten.</summary>
    static bool Counts(Faction? faction) => faction is { IsPlayer: false, defeated: false } && faction.def.humanlikeFaction;

    /// <summary>Books a deed in the ledger now, at its weight (DS7). Nothing for the colony itself or a faction with no people.</summary>
    public static void Book(Faction? faction, TrustSide side, TrustDeed deed, string about = "")
    {
        if (!Counts(faction) || Store is not { } store) return;
        store.Book(faction!, side, deed, WeightOf(deed), Find.TickManager.TicksGame, about);
    }

    /// <summary>An entry's weight now, faded by its age.</summary>
    public static float FadedOf(PhobosTrustEntry entry) => TreatyRule.Faded(entry.weight, (Find.TickManager.TicksGame - entry.tick) / (double)GenDate.TicksPerYear,
        entry.IsBreak ? F.breakHalfLifeYears : F.halfLifeYears);

    /// <summary>A side's entries with a faction, the newest first.</summary>
    public static IEnumerable<PhobosTrustEntry> EntriesOf(Faction faction, TrustSide side) => Store is { } store
        ? store.TrustLedger.Where(entry => entry.faction == faction && entry.side == side).Reverse() : Enumerable.Empty<PhobosTrustEntry>();

    /// <summary>A faction's trust in the colony (<see cref="TrustSide.Theirs"/>), or the colony's in them (<see cref="TrustSide.Ours"/>): -100 to 100.</summary>
    public static float Of(Faction faction, TrustSide side) => TreatyRule.Trust(EntriesOf(faction, side).Select(FadedOf));

    /// <summary>Once a day, from the hour's treaty look: entries faded away, or whose faction is gone, are let go.</summary>
    internal static int Forget() => Store?.Forget(entry => TreatyRule.Forgotten(FadedOf(entry), F)) ?? 0;

    /// <summary>
    /// A treaty the colony broke (DS7): its partner books the break, and every other faction the colony has met hears of it and books a share of it.
    /// </summary>
    public static void Broke(Faction partner, string about)
    {
        Book(partner, TrustSide.Theirs, TrustDeed.TreatyBroken, about);
        foreach (Faction other in Find.FactionManager.AllFactionsVisible)
            if (other != partner && Counts(other) && !other.Hidden) Book(other, TrustSide.Theirs, TrustDeed.HeardBreak, partner.Name);
    }

    // ---- Where deeds happen ----

    /// <summary>
    /// Every promise by mail ends in the Framework (DS7): one made by the colony to a town is booked in that town's faction's trust in the colony; one made
    /// by a town to the colony is booked in the colony's trust in them. A promise let go (with breaking off) is no deed.
    /// </summary>
    static void PromiseEnded(MailPromise promise, MailPromiseState state)
    {
        if (state is not (MailPromiseState.Kept or MailPromiseState.Broken)) return;
        Faction? promiser = promise.from?.Faction, promisee = promise.to?.Faction;
        bool kept = state == MailPromiseState.Kept;
        TrustDeed deed = kept ? TrustDeed.PromiseKept : TrustDeed.PromiseBroken;
        if (promiser is { IsPlayer: true } && promisee is { IsPlayer: false }) Book(promisee, TrustSide.Theirs, deed, promise.toName);
        else if (promiser is { IsPlayer: false } && promisee is { IsPlayer: true }) Book(promiser, TrustSide.Ours, deed, promise.fromName);
    }

    /// <summary>A wrong done to the colony (WA7) weighs on the colony's trust in its doer, longer than the wrongs' own year.</summary>
    static void WrongNoted(Faction faction, PhobosWrongKind kind) =>
        Book(faction, TrustSide.Ours, kind == PhobosWrongKind.Raid ? TrustDeed.Raid : TrustDeed.Attack, "");

    /// <summary>Help the colony gave a faction (D'thorga's thanks): once a day at most per faction.</summary>
    static void Helped(Faction faction, int goodwill)
    {
        if (Store is not { } store) return;
        int now = Find.TickManager.TicksGame;
        if (store.TrustLedger.Any(entry => entry.faction == faction && entry.deed == TrustDeed.Help && now - entry.tick < GenDate.TicksPerDay)) return;
        Book(faction, TrustSide.Theirs, TrustDeed.Help, "");
    }
}
