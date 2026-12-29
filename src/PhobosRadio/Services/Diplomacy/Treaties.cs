using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>How a proposal goes (DS10, DS14): said at a radio desk that reaches them, by an envoy in a caravan at their town, or in a courier's letter.</summary>
public enum TreatyWay
{
    Desk,
    Envoy,
    Courier,
}

/// <summary>A proposal on its way, or being said at a desk (DS10). Saved.</summary>
public sealed class TreatyWord : IExposable
{
    public Faction? faction;
    public PhobosTreatyKindDef? kind;
    public int years;
    /// <summary>The number proposed, for a kind that limits launchers (Radio 0.593.0; WM15 in docs/development/strategic-submarine-world.md); -1 for any other.</summary>
    public int limit = -1;
    public int sent = -1, arrives = -1;

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        Scribe_Defs.Look(ref kind, "kind");
        Scribe_Values.Look(ref years, "years");
        Scribe_Values.Look(ref limit, "limit", -1);
        Scribe_Values.Look(ref sent, "sent", -1);
        Scribe_Values.Look(ref arrives, "arrives", -1);
    }
}

/// <summary>
/// The colony's treaties (Radio 0.480.0; docs/development/client-states-wars-diplomacy.md, slice 7 step 1, DS8 to DS13; the owner's cards S2, S6, S7 and S10
/// of 15 Dec 2026). A proposal is weighed with no dice: past the kind's goodwill line and its trust line (with the term's extra, and the voice's: the
/// speaker's Social skill at a desk or as an envoy, a courier's letter five more), they sign; below, the answer says which line is short and by how much.
/// A treaty runs its term (1, 2 or 5 years, an alliance also until ended) and is kept at its end, with a notice a quadrum before; ending one early, or a
/// war declared on the partner, is a break. What each kind does is read through its binds (<see cref="TreatyBinds"/>): no war closes the pair to wars of
/// ours both ways; trade gives five per cent better prices both ways at their traders. Defence and alliance are seen by the partner's enemies, through
/// tension's pact part; their calls for help come in a later step. <b>No treaty changes the game's own reading of who is hostile</b>: goodwill moves only
/// through the game's own change, as non-aggression with a hostile faction brings it up to nought.
/// <para>Cost: nothing per tick. Once a game hour, a look along the couriers on their way and the treaties in force (a handful); once a day, faded trust let
/// go; the trade window's price asks one short list per row.</para>
/// </summary>
public static class Treaties
{
    static TreatyFigures F => Trust.F;
    static GameComponent_PhobosWars? Store => GameComponent_PhobosWars.Current;
    static GameComponent_PhobosDiplomacy? Words => GameComponent_PhobosDiplomacy.Current;

    /// <summary>The kinds of treaty, in their order on the page.</summary>
    public static IEnumerable<PhobosTreatyKindDef> Kinds => DefDatabase<PhobosTreatyKindDef>.AllDefs.OrderBy(static kind => kind.order);

    /// <summary>Whether a faction is one the colony could treat with at all: people of another faction, with goodwill, never everyone's enemy for good.</summary>
    public static bool MayTreatWith(Faction faction) =>
        faction is { IsPlayer: false, defeated: false, Hidden: false } && faction.def.humanlikeFaction && faction.HasGoodwill && !faction.def.permanentEnemy;

    /// <summary>The factions the page lists: every faction met the colony could treat with, and its clients (shown, never proposed to).</summary>
    public static IEnumerable<Faction> Factions => Find.FactionManager.AllFactionsVisibleInViewOrder.Where(static faction => MayTreatWith(faction));

    /// <summary>The treaty in force of a kind with a faction, or null.</summary>
    public static PhobosTreaty? InForce(Faction faction, PhobosTreatyKindDef kind) => Store?.InForceWith(faction).FirstOrDefault(pact => pact.kind == kind);

    /// <summary>Whether a treaty in force binds the colony and a faction to this.</summary>
    public static bool Binds(Faction faction, string bind) => Store?.Binds(faction, bind) == true;

    static int Now => Find.TickManager.TicksGame;

    /// <summary>Whether a treaty in force may be renewed now: within a quadrum of the end of its term.</summary>
    public static bool Renewable(PhobosTreaty pact) => pact.ends >= 0 && pact.ends - Now <= F.noticeDays * GenDate.TicksPerDay;

    // ---- Proposing (DS10) ----

    /// <summary>Why a kind of treaty for this term may not be proposed to a faction now, or null.</summary>
    public static string? Refusal(Faction faction, PhobosTreatyKindDef kind, int years)
    {
        if (Store == null || Faction.OfPlayerSilentFail is not { } player) return "PhobosRadioColonyWar_NoGame".Translate().Resolve();
        NamedArgument name = faction.Name.Named("FACTION");
        if (!kind.proposable) return kind.waitsFor;
        if (!MayTreatWith(faction)) return "PhobosRadioDiplomacy_NeverTreats".Translate(name).Resolve();
        if (ClientStates.Of(faction) != null) return "PhobosRadioDiplomacy_IsClient".Translate(name).Resolve();
        if (ColonyWars.WarWith(faction) != null) return "PhobosRadioDiplomacy_AtWar".Translate(name).Resolve();
        if (WorldWarKeeper.Fought is { } world && world.Opposed(player, faction)) return "PhobosRadioDiplomacy_Opposed".Translate(name).Resolve();
        if (!kind.terms.Contains(years)) return "PhobosRadioDiplomacy_NoTerm".Translate().Resolve();
        // A no-war treaty with a faction hostile to the colony ends the hostility as it is signed. Where the game holds that faction's goodwill (a
        // quest does), it cannot end, and the treaty would lapse within the hour as broken: so it is not offered (fault-read of 16 Dec 2026, E6).
        if (kind.Binds(TreatyBinds.NoWar) && faction.HostileTo(player) && faction.GoodwillWith(player) is < 0 and var goodwill
            && !faction.CanChangeGoodwillFor(player, -goodwill)) return "PhobosRadioDiplomacy_GoodwillHeld".Translate(name).Resolve();
        if (InForce(faction, kind) is { } pact && !Renewable(pact))
            return "PhobosRadioDiplomacy_InForce".Translate(name, kind.label.Named("KIND"), EndsText(pact).Named("ENDS")).Resolve();
        // A word on its way by courier, or with a colonist walking to a desk to say it (fault-read of 16 Dec 2026, E9).
        if (Words is { } words && words.words.Any(word => word.faction == faction) || RadioDeskCall.OnTheWay<TreatyErrand>(errand => errand.word?.faction == faction))
            return "PhobosRadioDiplomacy_WordOnTheWay".Translate(name).Resolve();
        return null;
    }

    /// <summary>The answer a proposal would have now, from goodwill, their trust in the colony and the lines. <paramref name="limit"/>: the number, for a kind that limits
    /// launchers.</summary>
    public static TreatyAnswer Weigh(Faction faction, PhobosTreatyKindDef kind, int years, TreatyVoice voice, int socialLevel, int limit = -1) =>
        TreatyRule.Answer(faction.GoodwillWith(Faction.OfPlayer), Trust.Of(faction, TrustSide.Theirs), kind.goodwillLine,
            TreatyRule.TrustNeeded(kind.trustLine + LauncherTreaties.TrustExtra(kind, limit), years, voice, socialLevel, F));

    static int SocialOf(Pawn? pawn) => pawn?.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0;

    /// <summary>The desk that reaches a faction and the colonist who would speak there (the best at Social), or why not (DS14).</summary>
    public static (Pawn? Speaker, Thing? Desk, string? Refused) ByDesk(Faction faction)
    {
        string? why = null;
        foreach (Map map in Find.Maps.Where(static map => map.IsPlayerHome))
        {
            if (RadioDiplomacy.RequestReach(map, faction, null) == null) continue;
            (Pawn? caller, Thing? desk, string? none) = RadioDeskCall.Choose(map, RadioCallNeeds.FactionCall, SkillDefOf.Social);
            if (caller != null && desk != null) return (caller, desk, null);
            why ??= none;
        }
        return (null, null, why ?? "PhobosRadioDiplomacy_NoDeskReach".Translate(faction.Name.Named("FACTION")).Resolve());
    }

    /// <summary>An envoy (DS14): the colonist best at Social in one of the colony's caravans at a town of the faction's, or why none.</summary>
    public static (Pawn? Envoy, string? Refused) ByEnvoy(Faction faction)
    {
        Pawn? best = null;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (!caravan.IsPlayerControlled || Find.WorldObjects.SettlementAt(caravan.Tile) is not { } town || town.Faction != faction) continue;
            foreach (Pawn pawn in caravan.PawnsListForReading)
                if (pawn.IsColonist && pawn.skills?.GetSkill(SkillDefOf.Social) is { TotallyDisabled: false } && (best == null || SocialOf(pawn) > SocialOf(best))) best = pawn;
        }
        return best != null ? (best, null) : (null, "PhobosRadioDiplomacy_NoEnvoy".Translate(faction.Name.Named("FACTION")).Resolve());
    }

    /// <summary>The town of theirs a courier would carry a letter to, and the home it leaves from, or null.</summary>
    static (Settlement? Town, Map? Home) CourierWay(Faction faction)
    {
        Map? home = ClientStates.HomeMap(PlanetTile.Invalid);
        Settlement? town = home == null ? null
            : Find.WorldObjects.Settlements.Where(each => each.Faction == faction && !each.Destroyed).OrderBy(each => WorldPlaces.TilesApart(each.Tile, home.Tile)).FirstOrDefault();
        return (town, home);
    }

    /// <summary>Why a proposal cannot go this way now, or null.</summary>
    public static string? WayRefusal(Faction faction, TreatyWay way) => way switch
    {
        TreatyWay.Desk => ByDesk(faction).Refused,
        TreatyWay.Envoy => ByEnvoy(faction).Refused,
        _ => CourierWay(faction).Town == null ? "PhobosRadioColonyWar_NoTown".Translate(faction.Name.Named("FACTION")).Resolve() : null,
    };

    /// <summary>The answer the way would bring now, with the speaker it would have (a courier's letter has none).</summary>
    public static TreatyAnswer Preview(Faction faction, PhobosTreatyKindDef kind, int years, TreatyWay way, int limit = -1) => way switch
    {
        TreatyWay.Desk => Weigh(faction, kind, years, TreatyVoice.Talk, SocialOf(ByDesk(faction).Speaker), limit),
        TreatyWay.Envoy => Weigh(faction, kind, years, TreatyVoice.Talk, SocialOf(ByEnvoy(faction).Envoy), limit),
        _ => Weigh(faction, kind, years, TreatyVoice.Letter, 0, limit),
    };

    /// <summary>Proposes a treaty (DS10): said at the desk once the speaker sits there, at once by an envoy, or carried by a courier. Why not, or null.</summary>
    public static string? Propose(Faction faction, PhobosTreatyKindDef kind, int years, TreatyWay way, int limit = -1)
    {
        if ((Refusal(faction, kind, years) ?? LauncherTreaties.NumberRefusal(kind, limit)) is { } no) return no;
        if (WayRefusal(faction, way) is { } blocked) return blocked;
        if (Words is not { } words) return "PhobosRadioColonyWar_NoGame".Translate().Resolve();
        var word = new TreatyWord { faction = faction, kind = kind, years = years, limit = limit, sent = Now };
        switch (way)
        {
            case TreatyWay.Desk:
                (Pawn? speaker, Thing? desk, _) = ByDesk(faction);
                return RadioDeskCall.Send(speaker!, desk!, new TreatyErrand { word = word });
            case TreatyWay.Envoy:
                Deliver(word, ByEnvoy(faction).Envoy);
                return null;
            default:
                (Settlement? town, Map? home) = CourierWay(faction);
                word.arrives = Now + ClientOrders.RiderTicks(town!, home!);
                words.words.Add(word);
                Messages.Message("PhobosRadioDiplomacy_CourierGoes".Translate(faction.Name.Named("FACTION"), kind.label.Named("KIND"), town!.LabelCap.Named("TOWN"),
                    ((word.arrives - Now) / (float)GenDate.TicksPerDay).ToString("0.#").Named("DAYS")), MessageTypeDefOf.TaskCompletion, historical: false);
                return null;
        }
    }

    /// <summary>A proposal is heard (DS10): weighed again with the voice it came in, then signed, or refused with what is short.</summary>
    internal static void Deliver(TreatyWord word, Pawn? speaker)
    {
        if (word.faction is not { } faction || word.kind is not { } kind) return;
        Words?.words.Remove(word);
        NamedArgument name = faction.Name.Named("FACTION"), what = kind.label.Named("KIND");
        if (Refusal(faction, kind, word.years) is { } no)
        {
            Messages.Message("PhobosRadioDiplomacy_CouldNot".Translate(name, what, no.Named("REASON")), MessageTypeDefOf.NeutralEvent);
            return;
        }
        TreatyVoice voice = speaker != null ? TreatyVoice.Talk : TreatyVoice.Letter;
        TreatyAnswer answer = Weigh(faction, kind, word.years, voice, SocialOf(speaker), word.limit);
        string how = voice == TreatyVoice.Talk ? "talk" : "letter";
        if (!answer.Signs)
        {
            string shortBy = answer.GoodwillShort > 0 && answer.TrustShort > 0f
                ? "PhobosRadioDiplomacy_ShortBoth".Translate(answer.GoodwillShort.Named("GOODWILL"), answer.TrustShort.ToString("0.#").Named("TRUST")).Resolve()
                : answer.GoodwillShort > 0 ? "PhobosRadioDiplomacy_ShortGoodwill".Translate(answer.GoodwillShort.Named("GOODWILL"), kind.goodwillLine.Named("LINE")).Resolve()
                : "PhobosRadioDiplomacy_ShortTrust".Translate(answer.TrustShort.ToString("0.#").Named("TRUST"), answer.TrustNeeded.ToString("0.#").Named("NEEDED")).Resolve();
            string label = "PhobosRadioDiplomacy_RefusedLabel".Translate(name, what).Resolve();
            Phobos.Framework.Notices.PhobosNotices.Send(DiplomacyDefOf.PhobosRadio_DiplomacyNews, label, words: label + ". " + shortBy);
            if (Seen.Wants("radio.treaty-refused", speaker, how))
                Seen.Note("radio.treaty-refused", speaker, faction.Name + ": " + kind.defName, how, new[]
                {
                    new KeyValuePair<string, double>("goodwillShort", answer.GoodwillShort), new KeyValuePair<string, double>("trustShort", answer.TrustShort),
                    new KeyValuePair<string, double>("needed", answer.TrustNeeded),
                });
            return;
        }
        Sign(faction, kind, word, speaker, how, answer);
    }

    /// <summary>They sign (DS10, DS11, DS12): a treaty renewed books the old one kept; non-aggression with a hostile faction brings its goodwill up to nought.</summary>
    static void Sign(Faction faction, PhobosTreatyKindDef kind, TreatyWord word, Pawn? speaker, string how, TreatyAnswer answer)
    {
        if (Store is not { } store) return;
        int years = word.years;
        if (InForce(faction, kind) is { } old)
        {
            store.EndPact(old, TreatyEnd.Renewed, Now);
            Trust.Book(faction, TrustSide.Theirs, TrustDeed.TreatyKept, kind.defName);
        }
        Faction player = Faction.OfPlayer;
        int goodwill = faction.GoodwillWith(player);
        bool lifted = kind.Binds(TreatyBinds.NoWar) && goodwill < 0 && faction.HostileTo(player)
            && faction.TryAffectGoodwillWith(player, -goodwill, canSendMessage: false, canSendHostilityLetter: true);
        PhobosTreaty pact = store.Sign(kind, faction, years, Now, GenDate.TicksPerYear);
        string counted = LauncherTreaties.Signed(pact, word.limit);
        string label = "PhobosRadioDiplomacy_SignedLabel".Translate(faction.Name.Named("FACTION"), kind.label.Named("KIND")).Resolve();
        string text = "PhobosRadioDiplomacy_SignedText".Translate(faction.Name.Named("FACTION"), kind.label.Named("KIND"), EndsText(pact).Named("ENDS"),
            kind.description.Named("DOES")).Resolve() + (lifted ? " " + "PhobosRadioDiplomacy_HostilityEnds".Translate(faction.Name.Named("FACTION")).Resolve() : "") + counted;
        Phobos.Framework.Notices.PhobosNotices.Send(DiplomacyDefOf.PhobosRadio_DiplomacyNews, label, words: text);
        RadioLog.Add(RadioLogKind.World, label);
        Gazette.War(WarStage.Treaty, player.Name, faction.Name);
        speaker?.skills?.Learn(SkillDefOf.Social, 500f);
        if (Seen.Wants("radio.treaty-signed", speaker, how))
            Seen.Note("radio.treaty-signed", speaker, faction.Name + ": " + kind.defName + (lifted ? " (hostility ended)" : ""), how, new[]
            {
                new KeyValuePair<string, double>("years", years), new KeyValuePair<string, double>("needed", answer.TrustNeeded),
                new KeyValuePair<string, double>("trust", Trust.Of(faction, TrustSide.Theirs)), new KeyValuePair<string, double>("goodwill", goodwill),
            });
    }

    /// <summary>When a treaty's term ends, in words: a date, or "until ended".</summary>
    public static string EndsText(PhobosTreaty pact) => pact.ends < 0
        ? "PhobosRadioDiplomacy_UntilEnded".Translate().Resolve()
        : GenDate.DateFullStringAt(GenDate.TickGameToAbs(pact.ends), Find.WorldGrid.LongLatOf(Find.AnyPlayerHomeMap?.Tile ?? PlanetTile.Invalid));

    // ---- Ending (DS12) ----

    /// <summary>The colony ends a treaty early (DS12): a break, booked with its partner and heard by every other faction.</summary>
    public static void EndEarly(PhobosTreaty pact)
    {
        if (Store is not { } store || !pact.InForce || pact.with is not { } with || pact.kind is not { } kind) return;
        store.EndPact(pact, TreatyEnd.BrokenByColony, Now);
        Trust.Broke(with, kind.defName);
        Tell("PhobosRadioDiplomacy_BrokenLabel".Translate(with.Name.Named("FACTION"), kind.label.Named("KIND")).Resolve(), WarStage.TreatyBroken, with);
        if (Seen.Wants("radio.treaty-ended", null, "broken")) Seen.Note("radio.treaty-ended", null, with.Name + ": " + kind.defName, "broken");
    }

    /// <summary>
    /// The partner says the colony broke a treaty (Radio 0.593.0; WM18 in docs/development/strategic-submarine-world.md): it ends as a break of the colony's, with its reason.
    /// </summary>
    internal static void Breach(PhobosTreaty pact, string label, string text, string how)
    {
        if (Store is not { } store || !pact.InForce || pact.with is not { } with || pact.kind is not { } kind) return;
        store.EndPact(pact, TreatyEnd.BrokenByColony, Now);
        Trust.Broke(with, kind.defName);
        Tell(label, WarStage.TreatyBroken, with, text);
        if (Seen.Wants("radio.treaty-breach", null, how))
            Seen.Note("radio.treaty-breach", null, with.Name + ": " + kind.defName, how, new[] { new KeyValuePair<string, double>("trust", Trust.Of(with, TrustSide.Theirs)) });
    }

    /// <summary>A war with the colony began (DS7, DS12): a treaty in force with the foe ends as a break by whoever declared.</summary>
    internal static void WarBegun(Faction foe, bool byColony)
    {
        if (Store is not { } store) return;
        foreach (PhobosTreaty pact in store.InForceWith(foe).ToList())
        {
            if (byColony)
            {
                EndEarly(pact);
                continue;
            }
            store.EndPact(pact, TreatyEnd.BrokenByThem, Now);
            Trust.Book(foe, TrustSide.Ours, TrustDeed.TreatyBroken, pact.kind?.defName ?? "");
            Tell("PhobosRadioDiplomacy_TheyBrokeLabel".Translate(foe.Name.Named("FACTION"), (pact.kind?.label ?? "?").Named("KIND")).Resolve(), WarStage.TreatyBroken, foe);
            if (Seen.Wants("radio.treaty-ended", null, "broken by them")) Seen.Note("radio.treaty-ended", null, foe.Name, "broken by them");
        }
    }

    static void Tell(string label, string stage, Faction with, string? text = null)
    {
        Phobos.Framework.Notices.PhobosNotices.Send(DiplomacyDefOf.PhobosRadio_DiplomacyNews, label, words: text ?? label);
        RadioLog.Add(RadioLogKind.World, label);
        Gazette.War(stage, Faction.OfPlayer.Name, with.Name);
    }

    /// <summary>
    /// Once a game hour (DS12): the couriers that arrive give their word; a treaty whose partner is gone lapses; one binding no war whose partner the game
    /// has made hostile lapses, with no break; one near its end is told once; one at its end is kept.
    /// </summary>
    internal static void Hourly(GameComponent_PhobosDiplomacy diplomacy)
    {
        int now = Now;
        foreach (TreatyWord word in diplomacy.words.Where(word => word.arrives >= 0 && word.arrives <= now).ToList()) Deliver(word, null);
        if (Store is not { } store) return;
        if (now % GenDate.TicksPerDay < GenDate.TicksPerHour) Trust.Forget();
        foreach (PhobosTreaty pact in store.Pacts.Where(static pact => pact.InForce && pact.WithColony).ToList())
        {
            if (pact.with is not { } with || pact.kind is not { } kind) continue;
            NamedArgument name = with.Name.Named("FACTION"), what = kind.label.Named("KIND");
            if (with.defeated || kind.Binds(TreatyBinds.NoWar) && with.HostileTo(Faction.OfPlayer))
            {
                store.EndPact(pact, TreatyEnd.Lapsed, now);
                Tell("PhobosRadioDiplomacy_LapsedLabel".Translate(name, what).Resolve(), WarStage.TreatyBroken, with,
                    "PhobosRadioDiplomacy_LapsedText".Translate(name, what).Resolve());
                if (Seen.Wants("radio.treaty-ended", null, "lapsed")) Seen.Note("radio.treaty-ended", null, with.Name + ": " + kind.defName, "lapsed");
                continue;
            }
            // The days to come down to the number may have run (WM15): the partner may call it broken here.
            LauncherLimits.Hourly(pact);
            if (pact.ends < 0 || !pact.InForce) continue;
            if (now >= pact.ends)
            {
                store.EndPact(pact, TreatyEnd.Kept, now);
                Trust.Book(with, TrustSide.Theirs, TrustDeed.TreatyKept, kind.defName);
                Tell("PhobosRadioDiplomacy_KeptLabel".Translate(name, what).Resolve(), WarStage.Treaty, with, "PhobosRadioDiplomacy_KeptText".Translate(name, what).Resolve());
                if (Seen.Wants("radio.treaty-ended", null, "kept")) Seen.Note("radio.treaty-ended", null, with.Name + ": " + kind.defName, "kept");
            }
            else if (!pact.noticed && Renewable(pact))
            {
                pact.noticed = true;
                string label = "PhobosRadioDiplomacy_EndingLabel".Translate(name, what).Resolve();
                Phobos.Framework.Notices.PhobosNotices.Send(DiplomacyDefOf.PhobosRadio_DiplomacyNews, label,
                    words: "PhobosRadioDiplomacy_EndingText".Translate(name, what, EndsText(pact).Named("ENDS")).Resolve());
                if (Seen.Wants("radio.treaty-ending")) Seen.Note("radio.treaty-ending", null, with.Name + ": " + kind.defName);
            }
        }
    }

    // ---- What a bind does (DS9) ----

    /// <summary>Whether a treaty with the colony closes the pair of two factions to wars of ours (DS8): neither begins one, and neither may declare.</summary>
    public static bool NoWar(Faction x, Faction y) => Store?.Binds(x, y, TreatyBinds.NoWar) == true;

    /// <summary>
    /// Whether the colony has a defence treaty or an alliance with an enemy of this faction (DS13): one it is at war with, or hostile to. Read by tension's pact
    /// part for the colony's pairs.
    /// </summary>
    public static bool PactWithEnemyOf(Faction faction)
    {
        if (Store is not { } store) return false;
        foreach (PhobosTreaty pact in store.Pacts)
            if (pact.InForce && pact.WithColony && pact.with is { } partner && partner != faction && pact.kind?.Binds(TreatyBinds.Defence) == true
                && (FactionWars.AtWar(partner, faction) || partner.HostileTo(faction))) return true;
        return false;
    }

    /// <summary>
    /// A trade treaty's prices (DS9, card S2): five per cent better both ways at the partner's traders, the colony buying for less and selling for more, never
    /// selling above what the trader asks for the same thing.
    /// </summary>
    internal static float PriceFor(Tradeable row, TradeAction action, float price)
    {
        if (Store is not { Pacts.Count: > 0 } store || TradeSession.trader is not { } trader || !TradeBinds(store, trader)) return price;
        if (action == TradeAction.PlayerBuys) return price * (1f - TradeShare);
        if (action != TradeAction.PlayerSells) return price;
        float better = price * (1f + TradeShare);
        float asks = row.GetPriceFor(TradeAction.PlayerBuys);
        return asks > 0f ? System.Math.Min(better, asks) : better;
    }

    /// <summary>A trade treaty's share off and on prices [A].</summary>
    public const float TradeShare = 0.05f;

    // Whether the trader's faction has a trade treaty with the colony, kept for the trader until a treaty is signed or ends (fault-read of
    // 16 Dec 2026, E3): the price postfix asks it for every row, several times a frame. A cache, never saved.
    static (ITrader? Trader, GameComponent_PhobosWars? Store, int Version, bool Binds) tradeBinds;

    static bool TradeBinds(GameComponent_PhobosWars store, ITrader trader)
    {
        if (tradeBinds.Trader == trader && tradeBinds.Store == store && tradeBinds.Version == store.PactsVersion) return tradeBinds.Binds;
        bool binds = trader.Faction is { } faction && store.Binds(faction, TreatyBinds.Trade);
        tradeBinds = (trader, store, store.PactsVersion, binds);
        return binds;
    }
}

/// <summary>A trade treaty's prices in the trade window (DS9), after every other factor but the very last.</summary>
[HarmonyPatch(typeof(Tradeable), nameof(Tradeable.GetPriceFor))]
internal static class Patch_Tradeable_GetPriceFor_Treaty
{
    [HarmonyPriority(Priority.Low)]
    static void Postfix(Tradeable __instance, TradeAction action, ref float __result) => __result = Treaties.PriceFor(__instance, action, __result);
}

/// <summary>A proposal said over the radio once the colonist calling sits at the desk (DS10).</summary>
public class TreatyErrand : DeskErrand
{
    public TreatyWord? word;

    public override string? Run(Pawn pawn, Thing desk)
    {
        if (word == null) return Interrupted(pawn);
        if (Seen.Wants("radio.desk-call", pawn, "treaty")) Seen.Note("radio.desk-call", pawn, (word.faction?.Name ?? "?") + " from " + desk.LabelShort, "treaty");
        Treaties.Deliver(word, pawn);
        return null;
    }

    public override string Going(Pawn pawn) => "PhobosRadioDiplomacy_GoingToDesk".Translate(pawn.LabelShort.Named("PAWN"), (word?.faction?.Name ?? "?").Named("FACTION"),
        (word?.kind?.label ?? "?").Named("KIND")).Resolve();

    public override string Interrupted(Pawn pawn) => "PhobosRadioDiplomacy_DeskInterrupted".Translate(pawn.LabelShort.Named("PAWN"),
        (word?.faction?.Name ?? "?").Named("FACTION")).Resolve();

    public override void ExposeData() => Scribe_Deep.Look(ref word, "PhobosRadio_TreatyWord");
}

/// <summary>Proposals carried by courier, on their way (DS10), and the hour's look at the treaties. Saved: only the words on their way.</summary>
public sealed class GameComponent_PhobosDiplomacy : GameComponent
{
    internal List<TreatyWord> words = new();

    public GameComponent_PhobosDiplomacy(Game game) { }

    /// <summary>Found once and remembered (fault-read of 16 Dec 2026, E1), as the trade window asks it for every row.</summary>
    public static GameComponent_PhobosDiplomacy? Current => Phobos.Framework.Persistence.RememberedPart.Of<GameComponent_PhobosDiplomacy>(Verse.Current.Game);

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour == 53) Treaties.Hourly(this);
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref words, "PhobosDiplomacy_Words", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        words ??= new List<TreatyWord>();
        words.RemoveAll(static word => word?.faction == null || word.kind == null);
    }
}

[DefOf]
public static class DiplomacyDefOf
{
    /// <summary>A treaty signed, refused, ending, kept or broken (DS13).</summary>
    public static Phobos.Framework.Notices.PhobosNoticeKindDef PhobosRadio_DiplomacyNews = null!;

    static DiplomacyDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(DiplomacyDefOf));
}
