using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Launch;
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
/// kept or broken, a missile strike), and fades by halves: every two years, a broken treaty or a nuclear strike every four. Trust is the sum, held between -100 and 100; a stranger is at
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
        StrikeBlame.Answered += Struck;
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
        TrustDeed.Struck => F.struck,
        TrustDeed.StruckNuclear => F.struckNuclear,
        TrustDeed.HeardStrike => F.struck * F.heardShare,
        TrustDeed.HeardNuclear => F.struckNuclear * F.heardShare,
        TrustDeed.FirstNuclear => F.firstNuclear,
        TrustDeed.CaughtInWater => F.caughtInWater,
        TrustDeed.HeldInWater => F.heldInWater,
        TrustDeed.HeardHeld => F.heldInWater * F.heardShare,
        // A contract paid to its end weighs as a treaty kept to its end (SO21).
        TrustDeed.ContractKept => F.treatyKept,
        TrustDeed.Desecrated => F.desecrated,
        TrustDeed.HeardDesecrated => F.desecrated * F.heardShare,
        _ => 0f,
    };

    /// <summary>Whether a faction may hold trust at all: people of another faction, not beaten.</summary>
    static bool Counts(Faction? faction) => faction is { IsPlayer: false, defeated: false } && faction.def.humanlikeFaction;

    /// <summary>Books a deed in the ledger now, at its weight (DS7) or a share of it. Nothing for the colony itself or a faction with no people.</summary>
    public static void Book(Faction? faction, TrustSide side, TrustDeed deed, string about = "", float share = 1f)
    {
        if (!Counts(faction) || Store is not { } store) return;
        store.Book(faction!, side, deed, WeightOf(deed) * share, Find.TickManager.TicksGame, about);
    }

    /// <summary>An entry's weight now, faded by its age.</summary>
    public static float FadedOf(PhobosTrustEntry entry) => TreatyRule.Faded(entry.weight, (Find.TickManager.TicksGame - entry.tick) / (double)GenDate.TicksPerYear,
        entry.FadesSlowly ? F.breakHalfLifeYears : F.halfLifeYears);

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
        foreach (Faction other in Others(partner)) Book(other, TrustSide.Theirs, TrustDeed.HeardBreak, partner.Name);
    }

    /// <summary>Every faction that hears of what the colony did to this one.</summary>
    internal static IEnumerable<Faction> Others(Faction partner) => Find.FactionManager.AllFactionsVisible.Where(other => other != partner && Counts(other) && !other.Hidden);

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

    /// <summary>
    /// A missile of the colony's struck a place (Radio 0.587.0; WM35 in docs/development/strategic-submarine-world.md). Those who lay it to the colony book it and tell
    /// everyone, who book a share of it. Where they lay it to nobody, only those who saw it leave know whose it was, and each books its share for itself. The first
    /// nuclear strike of the game weighs again, once, with everyone who hears of it. Missiles on one faction within a day are one strike, however many (the agent's choice).
    /// </summary>
    static void Struck(StrikeAnswer answer)
    {
        if (answer.Missile.Faction is not { IsPlayer: true } || answer.Struck is not { } struck || struck.IsPlayer || Store is not { } store) return;
        bool laid = answer.Laid != LaidTo.Nobody;
        List<Faction> heard = Others(struck).Where(other => laid || answer.Missile.SeenBy(other)).ToList();
        if (laid) BookOnceADay(struck, answer.Nuclear ? TrustDeed.StruckNuclear : TrustDeed.Struck);
        foreach (Faction other in heard) BookOnceADay(other, answer.Nuclear ? TrustDeed.HeardNuclear : TrustDeed.HeardStrike, struck.Name);
        bool first = answer.Nuclear && (laid || heard.Count > 0) && store.TakeFirstNuclear();
        if (first)
            foreach (Faction each in laid ? heard.Append(struck) : heard) Book(each, TrustSide.Theirs, TrustDeed.FirstNuclear, answer.Place);
        string how = first ? "first nuclear" : answer.Nuclear ? "nuclear" : "plain";
        if ((laid || heard.Count > 0) && Seen.Wants("radio.trust-strike", null, how))
            Seen.Note("radio.trust-strike", null, struck.Name + (laid ? "" : ", who do not know") + ", " + answer.Place, how,
                new[] { new KeyValuePair<string, double>("heard", heard.Count), new KeyValuePair<string, double>("trust", Of(struck, TrustSide.Theirs)) });
    }

    /// <summary>Books a deed in a faction's trust in the colony, unless the same, about the same where <paramref name="about"/> says so, was booked with it within the day.</summary>
    static void BookOnceADay(Faction faction, TrustDeed deed, string? about = null)
    {
        int now = Find.TickManager.TicksGame;
        if (Store is { } store && store.TrustLedger.Any(entry => entry.faction == faction && entry.deed == deed && (about == null || entry.about == about) && now - entry.tick < GenDate.TicksPerDay)) return;
        Book(faction, TrustSide.Theirs, deed, about ?? "");
    }

    /// <summary>Help the colony gave a faction (D'thorga's thanks): once a day at most per faction.</summary>
    static void Helped(Faction faction, int goodwill) => BookOnceADay(faction, TrustDeed.Help);
}
