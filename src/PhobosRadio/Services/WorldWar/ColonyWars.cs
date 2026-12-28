using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A cause the colony has for war with a faction (WA7): a wrong done to it within the last year, or a war on one of its own.</summary>
public enum ColonyCause
{
    /// <summary>It raided one of the colony's homes.</summary>
    Raid,
    /// <summary>It fell on the colony's people away from home: a caravan, a camp.</summary>
    Caravan,
    /// <summary>It took a town of one of the colony's client states, or holds one.</summary>
    ClientTown,
    /// <summary>It is at war with one of the colony's client states.</summary>
    ClientWar,
    /// <summary>It is at war with one of the colony's allies.</summary>
    AllyWar,
}

/// <summary>
/// A word to a faction about a war with the colony on its way by courier (WA7, WA9): a declaration, or the colony asking for peace. Weighed again when it
/// arrives, as an order to a client is (CS12). Saved on the war engine.
/// </summary>
public sealed class ColonyWarWord : IExposable
{
    public Faction? foe;
    /// <summary>True for asking for peace, false for a declaration of war.</summary>
    public bool peace;
    public int sent = -1, arrives = -1;
    public bool byRadio;

    public void ExposeData()
    {
        Scribe_References.Look(ref foe, "foe");
        Scribe_Values.Look(ref peace, "peace");
        Scribe_Values.Look(ref sent, "sent", -1);
        Scribe_Values.Look(ref arrives, "arrives", -1);
        Scribe_Values.Look(ref byRadio, "byRadio");
    }
}

/// <summary>
/// The colony's own wars (Radio 0.468.0; docs/development/client-states-wars-diplomacy.md, slice 6, WA7 to WA9, WA4's last line, WA10). The colony may
/// declare war on a faction that has given it a cause within the last year (a raid, an attack on its people away from home, a client's town taken or held,
/// a war on a client or an ally), said at the radio desk to the faction's town the colony's stations reach, or carried by a courier. A faction whose
/// tension with the colony passes the line, with hope against it, warns by radio and declares at the next quadrum's turn, behind the setting "Factions may
/// declare war on the colony". The war score moves only by deeds. Peace is asked at the desk and accepted from facts: the foe's weariness past its line, or a
/// score of 30 either way; the foe offers it at 30. Its terms come from the score. Nothing here rolls, and nothing adds, sizes or brings forward a raid: a
/// foe made hostile is the storyteller's to send (src/AGENTS.md).
/// <para>Where the word is sent from is <see cref="RadioDeskCall.Choose"/>'s desk, so a desk on the data network (mail and data from anywhere, X20) carries it
/// once that desk is one of its choices.</para>
/// <para>Cost: nothing per tick. Once an hour, a look along the couriers on their way (none, mostly); once a quadrum, the colony's wars on the list; when
/// the player acts or a deed is done, one war.</para>
/// </summary>
public static class ColonyWars
{
    static WarFigures F => WarTensions.F;
    static WorldWarFigures W => WorldWarKeeper.F;

    static GameComponent_PhobosWars? Store => WorldWarKeeper.StandsDown ? null : GameComponent_PhobosWars.Current;

    /// <summary>The war of ours the colony fights with a faction, or null.</summary>
    public static PhobosWar? WarWith(Faction foe) => Store?.Wars.FirstOrDefault(war => war.Fought && war.WithColony && war.Foe == foe);

    /// <summary>Every war of ours the colony fights now.</summary>
    public static List<PhobosWar> Fought() => Store?.Wars.Where(static war => war is { Fought: true, WithColony: true, Foe: { defeated: false } }).ToList() ?? new List<PhobosWar>();

    /// <summary>Whether a faction may ever be at war with the colony by our list: people with goodwill who could make peace, never a client of the colony's.</summary>
    public static bool MayBeFoe(Faction faction) => faction is { IsPlayer: false, defeated: false, Hidden: false, HasGoodwill: true, def.permanentEnemy: false }
        && faction.def.humanlikeFaction && ClientStates.Of(faction) == null;

    /// <summary>The factions shown on the colony's wars page: every one that may be a foe and has a cause, is at war with the colony, or has warned it.</summary>
    public static List<Faction> Shown()
    {
        var engine = GameComponent_PhobosWarEngine.Current;
        return Find.FactionManager.AllFactionsListForReading.Where(faction => MayBeFoe(faction)
                && (WarWith(faction) != null || Causes(faction).Count > 0 || engine != null && engine.warned.ContainsKey(faction.loadID)))
            .OrderByDescending(faction => WarWith(faction) != null).ThenBy(static faction => faction.Name).ToList();
    }

    // ---- Causes (WA7) ----

    /// <summary>The causes the colony has for war with a faction now, from the ledger of wrongs (a year) and the world as it is.</summary>
    public static List<ColonyCause> Causes(Faction foe)
    {
        var causes = new List<ColonyCause>();
        if (Store is not { } store || !MayBeFoe(foe)) return causes;
        int now = Find.TickManager.TicksGame;
        foreach (PhobosWrong wrong in store.Wrongs)
        {
            if (wrong.faction != foe || !WarTensionRule.CauseHolds(now - wrong.tick, GenDate.TicksPerDay, F)) continue;
            ColonyCause cause = wrong.kind == PhobosWrongKind.Raid ? ColonyCause.Raid : ColonyCause.Caravan;
            if (!causes.Contains(cause)) causes.Add(cause);
        }
        bool clientTown = store.Losses.Any(loss => loss.taker == foe && loss.loser != null && ClientStates.Of(loss.loser) != null
                              && WarTensionRule.CauseHolds(now - loss.tick, GenDate.TicksPerDay, F))
            || Find.WorldObjects.Settlements.Any(town => town.Faction != null && ClientStates.Of(town.Faction) != null && TownHolders.OccupierOf(town) == foe);
        if (clientTown) causes.Add(ColonyCause.ClientTown);
        if (ClientStates.All.Any(client => client.faction != null && FactionWars.AtWar(foe, client.faction))) causes.Add(ColonyCause.ClientWar);
        if (Faction.OfPlayerSilentFail is { } player && Find.FactionManager.AllFactionsListForReading.Any(ally => ally != foe && !ally.IsPlayer
                && ally.RelationKindWith(player) == FactionRelationKind.Ally && FactionWars.AtWar(foe, ally)))
            causes.Add(ColonyCause.AllyWar);
        return causes;
    }

    /// <summary>A cause as players read it.</summary>
    public static string CauseText(ColonyCause cause) => (cause switch
    {
        ColonyCause.Raid => "PhobosRadioColonyWar_CauseRaid".Translate(),
        ColonyCause.Caravan => "PhobosRadioColonyWar_CauseCaravan".Translate(),
        ColonyCause.ClientTown => "PhobosRadioColonyWar_CauseClientTown".Translate(),
        ColonyCause.ClientWar => "PhobosRadioColonyWar_CauseClientWar".Translate(),
        _ => "PhobosRadioColonyWar_CauseAllyWar".Translate(),
    }).Resolve();

    /// <summary>The word the war list keeps for a cause: never shown as it is.</summary>
    static string CauseWord(ColonyCause cause) => cause switch
    {
        ColonyCause.Raid => "raid",
        ColonyCause.Caravan => "caravan",
        ColonyCause.ClientTown => "client-town",
        ColonyCause.ClientWar => "client-war",
        _ => "ally-war",
    };

    static ColonyCause? CauseOfWord(string word) => word switch
    {
        "raid" => ColonyCause.Raid,
        "caravan" => ColonyCause.Caravan,
        "client-town" => ColonyCause.ClientTown,
        "client-war" => ColonyCause.ClientWar,
        "ally-war" => ColonyCause.AllyWar,
        _ => null,
    };

    /// <summary>What a war with the colony is over, as players read it: the colony's cause, or the foe's quarrel from tension.</summary>
    public static string OverText(PhobosWar war) => CauseOfWord(war.cause) is { } cause ? CauseText(cause)
        : WarTensionRule.CauseOf(war.cause) is { } quarrel ? WarTensions.CauseWords(quarrel) : "";

    // ---- Declaring (WA7) ----

    /// <summary>Why the colony may not declare war on a faction now, or null.</summary>
    public static string? DeclareRefusal(Faction foe)
    {
        if (WorldWarKeeper.StandsDown) return "PhobosRadioWar_TensionsStandDown".Translate().Resolve();
        if (Store is not { } store || Faction.OfPlayerSilentFail is not { } player) return "PhobosRadioColonyWar_NoGame".Translate().Resolve();
        NamedArgument name = foe.Name.Named("FACTION");
        if (ClientStates.Of(foe) != null) return "PhobosRadioColonyWar_IsClient".Translate(name).Resolve();
        if (!MayBeFoe(foe)) return "PhobosRadioColonyWar_NeverPeace".Translate(name).Resolve();
        // Radio 0.475.3 (the owner's card bh-declare-hostile, "Yes, a war of ours replaces plain hostility"): being hostile is not a war. Only a
        // war of ours, or one a list of wars names (ours once kept, or another mod's), refuses; with no list, AtWar is only hostility.
        if (WarWith(foe) != null || FactionWars.Listed && FactionWars.AtWar(player, foe)) return "PhobosRadioColonyWar_AtWar".Translate(name).Resolve();
        if (store.InTruce(player, foe, Find.TickManager.TicksGame)) return "PhobosRadioColonyWar_Truce".Translate(name).Resolve();
        // DS8 (Radio 0.480.0): a treaty binding no war must be ended first, on the Diplomacy page, as the break it is.
        if (Treaties.NoWar(player, foe)) return "PhobosRadioDiplomacy_DeclareBound".Translate(name).Resolve();
        if (WorldWarKeeper.Fought is { } world && world.SideOf(player) != 0 && world.SideOf(player) == world.SideOf(foe)) return "PhobosRadioColonyWar_Allied".Translate(name).Resolve();
        if (Causes(foe).Count == 0) return "PhobosRadioColonyWar_NoCause".Translate(name, F.causeDays.Named("DAYS")).Resolve();
        if (WordOnTheWay(foe)) return "PhobosRadioColonyWar_WordOnTheWay".Translate(name).Resolve();
        return null;
    }

    /// <summary>The colony declares war on a faction: said at the radio desk where its stations reach the faction, else carried by a courier. Why not, or null.</summary>
    public static string? Declare(Faction foe) => DeclareRefusal(foe) is { } no ? no : Send(new ColonyWarWord { foe = foe, peace = false });

    /// <summary>
    /// A war with the colony begins: on our list, with the one that declared as its starter, and the foe's goodwill with the colony falls to a war's through
    /// the game's own goodwill change, so the game's own letter says it is hostile. Told by a notice, on the radio and in the gazette.
    /// </summary>
    static PhobosWar? Begin(Faction foe, bool byColony, string cause)
    {
        if (Store is not { } store || Faction.OfPlayerSilentFail is not { } player) return null;
        int now = Find.TickManager.TicksGame;
        PhobosWar war = byColony ? store.Begin(player, foe, now, cause) : store.Begin(foe, player, now, cause);
        war.starter = byColony ? player : foe;
        bool hostile = WarRelations.DeclareWithColony(war, F.warGoodwill);
        TellBegun(war, byColony);
        // DS7 (Radio 0.480.0): a war declared weighs on the other side's trust; a treaty with the foe is broken by whoever declared.
        Trust.Book(foe, byColony ? TrustSide.Theirs : TrustSide.Ours, TrustDeed.WarDeclared, "");
        Treaties.WarBegun(foe, byColony);
        // WA11 (Radio 0.480.0): a client's own war with the foe folds into the colony's, then every client is weighed for this war.
        ClientWars.Fold(store, war);
        ClientWars.Weigh(war);
        string how = byColony ? "colony" : "foe";
        if (Seen.Wants("radio.colony-war-declared", null, how))
            Seen.Note("radio.colony-war-declared", null, (byColony ? "on " : "by ") + foe.Name + ", " + cause + (hostile ? "" : " (goodwill unmoved)"), how,
                new[] { new KeyValuePair<string, double>("goodwill", foe.GoodwillWith(player)) });
        return war;
    }

    static void TellBegun(PhobosWar war, bool byColony)
    {
        Faction foe = war.Foe!;
        string over = OverText(war);
        NamedArgument name = foe.Name.Named("FACTION"), cause = over.Named("CAUSE");
        string label = (byColony ? "PhobosRadioColonyWar_DeclaredLabel".Translate(name) : "PhobosRadioColonyWar_OnUsLabel".Translate(name)).Resolve();
        string text = (byColony ? "PhobosRadioColonyWar_DeclaredText".Translate(name, cause, F.peaceScore.Named("PEACE"))
            : "PhobosRadioColonyWar_OnUsText".Translate(name, cause, F.peaceScore.Named("PEACE"))).Resolve();
        Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WarNews, label, words: text);
        RadioLog.Add(RadioLogKind.World, label);
        Gazette.War(WarStage.Declared, (byColony ? Faction.OfPlayer : foe).Name, (byColony ? foe : Faction.OfPlayer).Name);
    }

    // ---- Another faction declares on the colony (WA7, card 3) ----

    /// <summary>
    /// At the quadrum's turn, after tension is measured: a faction whose tension with the colony is past the line, stronger along their border with hope, and
    /// whose goodwill may move, warns by radio; one that warned at the last turn and still stands so declares now. With the setting off, none warns and none
    /// declares, and old warnings are let go. How many declared.
    /// </summary>
    internal static int Threats(GameComponent_PhobosWarEngine engine, IReadOnlyList<WarTension> pairs)
    {
        if (!RadioMod.Settings.factionsMayDeclareOnColony || Faction.OfPlayerSilentFail is not { } player)
        {
            engine.warned.Clear();
            return 0;
        }
        var still = new Dictionary<int, int>();
        int declared = 0, now = Find.TickManager.TicksGame;
        foreach (WarTension pair in pairs)
        {
            if (!pair.Colony) continue;
            WarStanding standing = WarTensions.StandingOf(pair);
            // WM9 (Radio 0.584.0): one that warned, and is held back now by a boat it knows of and cannot find, does not declare. Its warning is let go.
            if (standing == WarStanding.Deterred && engine.warned.ContainsKey(pair.Other.loadID)) HoldsBack(pair.Other);
            if (standing != WarStanding.Threat) continue;
            Faction foe = pair.Other;
            if (!foe.CanChangeGoodwillFor(player, -1)) continue;
            if (engine.warned.TryGetValue(foe.loadID, out int warned))
            {
                Begin(foe, byColony: false, WarTensionRule.CauseWord(pair.parts.Cause));
                declared++;
                continue;
            }
            still[foe.loadID] = now;
            Warn(foe, pair);
        }
        engine.warned = still;
        return declared;
    }

    /// <summary>A faction that warned of war holds back (WM9): told as the warning was, by a notice and the radio log.</summary>
    static void HoldsBack(Faction foe)
    {
        if (Deterrents.Of(foe, Faction.OfPlayer).What is not { } what) return;
        string label = "PhobosRadioColonyWar_HoldsBackLabel".Translate(foe.Name.Named("FACTION")).Resolve();
        Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WarNews, label,
            words: "PhobosRadioColonyWar_HoldsBackText".Translate(foe.Name.Named("FACTION"), what.LabelShort.Named("BOAT")).Resolve());
        RadioLog.Add(RadioLogKind.World, label);
        if (Seen.Wants("radio.colony-war-held-back")) Seen.Note("radio.colony-war-held-back", null, foe.Name + ": " + what.LabelShort);
    }

    /// <summary>A faction warns the colony on the radio before it declares (card 3: "told by radio first"): a notice, and the radio log.</summary>
    static void Warn(Faction foe, WarTension pair)
    {
        string over = WarTensions.CauseWords(pair.parts.Cause);
        string label = "PhobosRadioColonyWar_WarnLabel".Translate(foe.Name.Named("FACTION")).Resolve();
        string text = "PhobosRadioColonyWar_WarnText".Translate(foe.Name.Named("FACTION"), over.Named("CAUSE"), pair.Tension.ToString("0.00").Named("TENSION"),
            WarTensions.Line.ToString("0.##").Named("LINE")).Resolve();
        Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WarNews, label, words: text);
        RadioLog.Add(RadioLogKind.World, label);
        if (Seen.Wants("radio.colony-war-warned", null))
            Seen.Note("radio.colony-war-warned", null, foe.Name + ", " + pair.parts.Cause, null,
                new[] { new KeyValuePair<string, double>("tension", pair.Tension), new KeyValuePair<string, double>("line", WarTensions.Line) });
    }

    // ---- The score (WA8) ----

    /// <summary>A deed in a war with the colony moves its score, quietly: it is shown on the war's line on the colony's wars page.</summary>
    internal static void Deed(PhobosWar war, ScoreDeed deed, string what)
    {
        if (!war.WithColony || !war.Fought) return;
        int points = WarTensionRule.Points(deed, F);
        war.score += points;
        if (!WarTensionRule.FoeOffers(war.score, F)) war.offered = -1;
        if (Seen.Wants("radio.colony-war-score", null, deed.ToString()))
            Seen.Note("radio.colony-war-score", null, (war.Foe?.Name ?? "?") + ": " + what, deed.ToString(),
                new[] { new KeyValuePair<string, double>("points", points), new KeyValuePair<string, double>("score", war.score) });
    }

    /// <summary>
    /// A town changed hands on a front of a war with the colony (WA8): taken by the colony's side (a client, or a town it holds), lost from a town the colony
    /// held, or lost from a client's town.
    /// </summary>
    internal static void Fell(PhobosWar war, Settlement town, Faction before, Faction taker)
    {
        if (!war.WithColony || war.Foe is not { } foe) return;
        if (taker != foe) Deed(war, ScoreDeed.TownBySide, town.LabelCap + " taken");
        else if (before.IsPlayer) Deed(war, ScoreDeed.HeldLost, town.LabelCap + " lost");
        else if (town.Faction != null && war.joined.Contains(town.Faction)) Deed(war, ScoreDeed.ClientLost, town.LabelCap + " lost");
    }

    /// <summary>A raid beaten off one of the colony's homes counts in its war with the raiders' faction (WA8), if there is one.</summary>
    internal static void Repelled(Faction raiders, Map map)
    {
        if (WarWith(raiders) is { } war) Deed(war, ScoreDeed.Repelled, "a raid beaten off " + map.Parent?.LabelCap);
    }

    // ---- A town the colony beat (WA4's last line) ----

    /// <summary>The colony's war with a town's holder, where it fights one: a town it beats on its map is held in it, as a front would.</summary>
    internal static PhobosWar? WarFor(Settlement town) => TownHolders.Of(town) is { IsPlayer: false } holder ? WarWith(holder) : null;

    /// <summary>The colony holds a town it beat in one of its own wars, at once (WA4): in that war's own occupations, which its peace settles; +25.</summary>
    internal static bool Hold(Settlement town)
    {
        if (Store is not { } store || WarFor(town) is not { } war) return false;
        store.Occupy(town, Faction.OfPlayer, war: war);
        war.lastMoved = Find.TickManager.TicksGame;
        Deed(war, ScoreDeed.TownByColony, town.LabelCap + " held");
        Messages.Message("PhobosRadioWar_Held".Translate(town.LabelCap.Named("TOWN"), Faction.OfPlayer.Name.Named("SIDE")), town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.colony-war-town-held")) Seen.Note("radio.colony-war-town-held", null, town.LabelCap);
        return true;
    }

    // ---- Peace (WA9) ----

    /// <summary>Whether the foe is worn past its line to ask for peace itself (WA6's weariness, the World War's line).</summary>
    public static bool FoeWorn(PhobosWar war) => war.Foe is { } foe && WarPeace.WearinessOf(war, foe) is { } weariness && WorldWarRule.AsksForPeace(weariness, W);

    /// <summary>Why the colony may not ask a faction for peace now, or null.</summary>
    public static string? PeaceRefusal(Faction foe)
    {
        if (WorldWarKeeper.StandsDown) return "PhobosRadioWar_TensionsStandDown".Translate().Resolve();
        if (WarWith(foe) == null) return "PhobosRadioColonyWar_NotAtWar".Translate(foe.Name.Named("FACTION")).Resolve();
        if (WordOnTheWay(foe)) return "PhobosRadioColonyWar_WordOnTheWay".Translate(foe.Name.Named("FACTION")).Resolve();
        return null;
    }

    /// <summary>The colony asks a faction for peace: said at the radio desk where its stations reach the foe, else carried by a courier. Why not, or null.</summary>
    public static string? AskPeace(Faction foe) => PeaceRefusal(foe) is { } no ? no : Send(new ColonyWarWord { foe = foe, peace = true });

    /// <summary>The foe hears the colony ask for peace: it accepts from facts (its weariness, the score), or says why it fights on.</summary>
    static void Answer(PhobosWar war, bool byHand = false)
    {
        Faction foe = war.Foe!;
        bool worn = FoeWorn(war);
        if (!WarTensionRule.FoeAccepts(war.score, worn, F))
        {
            string text = "PhobosRadioColonyWar_Refused".Translate(foe.Name.Named("FACTION"), war.score.ToString("+0;-0;0").Named("SCORE"), F.peaceScore.Named("PEACE")).Resolve();
            Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WarNews, "PhobosRadioColonyWar_RefusedLabel".Translate(foe.Name.Named("FACTION")).Resolve(), words: text);
            if (Seen.Wants("radio.colony-war-peace-refused", null))
                Seen.Note("radio.colony-war-peace-refused", null, foe.Name, null, new[] { new KeyValuePair<string, double>("score", war.score) });
            return;
        }
        MakePeace(war, WarTensionRule.Terms(war.score, F), worn ? "worn" : "score", byHand);
    }

    /// <summary>A World War's peace is made with the colony and a foe of its in opposite blocs (Radio 0.475.3, card bh-colony-war-truce): their own war ends
    /// in a close peace, as if neither were far ahead.</summary>
    internal static void EndInWorldPeace(PhobosWorldWar world)
    {
        if (Faction.OfPlayerSilentFail is not { } player) return;
        int colonySide = world.SideOf(player);
        if (colonySide == 0) return;
        foreach (PhobosWar war in Fought())
            if (war.Foe is { } foe && world.SideOf(foe) is var foeSide && foeSide != 0 && foeSide != colonySide)
                MakePeace(war, ColonyTerms.Close, "world war peace");
    }

    /// <summary>
    /// A peace with the colony on the terms given (WA9): won, the foe pays reparations from what its towns really have and the colony's held towns wait on its
    /// word (to a client, an ally, or back: WW7's window); close, every town goes back; lost, the foe keeps the clients' towns it holds for good, the colony's
    /// held towns go back, and the colony pays from its own silver as far as it has it. Goodwill from before the war comes back, then a truce.
    /// </summary>
    static void MakePeace(PhobosWar war, ColonyTerms terms, string why, bool byHand = false)
    {
        if (Store is not { } store || war.Foe is not { } foe) return;
        int now = Find.TickManager.TicksGame;
        var towns = Find.WorldObjects.Settlements.ToDictionary(static town => town.ID);
        int paid = 0, asked = 0, kept = 0, waiting = 0;
        var beaten = new List<Faction>();
        if (terms == ColonyTerms.Lost)
            // Only the foe keeps what it holds; a foe's town held by one of the colony's clients goes back with the rest at End (clients kept them before).
            foreach (KeyValuePair<int, Faction> held in war.occupiers.Where(held => held.Value == foe).ToList())
            {
                if (!towns.TryGetValue(held.Key, out Settlement? town)) continue;
                war.occupiers.Remove(held.Key);
                if (WorldWarKeeper.Hand(town, held.Value) is { } gone) beaten.Add(gone);
                kept++;
            }
        if (terms == ColonyTerms.Won)
        {
            paid = PayReparations(foe);
            waiting = war.occupiers.Count(static held => held.Value.IsPlayer);
        }
        if (terms == ColonyTerms.Lost)
        {
            asked = WarTensionRule.ColonyPays(war.score, F);
            paid = PayFromColony(asked);
        }
        bool restored = WarRelations.RestoreWithColony(war);
        store.End(war, now, F.truceDays * GenDate.TicksPerDay, keepColonys: terms == ColonyTerms.Won);
        TellPeace(war, terms, paid, asked, kept, waiting, restored, beaten);
        string word = WarTensionRule.TermsWord(terms);
        if (Seen.Wants("radio.colony-war-peace", null, byHand ? "by hand" : word))
            Seen.Note("radio.colony-war-peace", null, foe.Name + ": " + word + ", " + why, byHand ? "by hand" : word, new[]
            {
                new KeyValuePair<string, double>("score", war.score), new KeyValuePair<string, double>("silver", paid),
                new KeyValuePair<string, double>("waiting", waiting), new KeyValuePair<string, double>("truceDays", F.truceDays),
            });
    }

    /// <summary>
    /// Won: the foe pays a share of what its towns have put by (LR29) and of the silver in the shops of its towns nearest the colony, taken from them, and
    /// sent to the colony's home by drop pod. What was paid.
    /// </summary>
    static int PayReparations(Faction foe)
    {
        Map? home = ClientStates.HomeMap(PlanetTile.Invalid);
        if (home == null) return 0;
        List<Settlement> theirs = Find.WorldObjects.Settlements.Where(town => town.Faction == foe && !town.Destroyed).ToList();
        var savings = new List<(Settlement Town, TownRadio Held, double Saved)>();
        double has = 0;
        foreach (Settlement town in theirs)
            if (TownRadios.HeldOf(town) is { savedOn: >= 0 } held && TownSavings.Now(town, held) is var saved and > 0.0)
            {
                savings.Add((town, held, saved));
                has += saved;
            }
        List<Settlement> shops = theirs.Where(static town => town.trader != null).OrderBy(town => WorldPlaces.TilesApart(town.Tile, home.Tile)).Take(F.reparationTowns).ToList();
        var shopSilver = shops.Select(static town => (Town: town, Silver: SilverHeld(town).Sum(static t => t.stackCount))).ToList();
        has += shopSilver.Sum(static each => each.Silver);
        int owed = WarTensionRule.Reparations(has, F);
        if (owed <= 0) return 0;
        double share = owed / has;
        int taken = 0;
        foreach ((Settlement town, TownRadio held, double saved) in savings)
        {
            double take = System.Math.Min(saved, saved * share);
            TownSavings.Put(town, held, -take, ours: false);
            taken += (int)take;
        }
        foreach ((Settlement town, int silver) in shopSilver)
            taken += Stacks.Spend(SilverHeld(town), Mathf.FloorToInt((float)(silver * share)));
        taken = System.Math.Min(taken, owed);
        if (taken <= 0) return 0;
        DropPodUtility.DropThingsNear(DropCellFinder.TradeDropSpot(home), home, Stacks.Silver(taken), canRoofPunch: false, forbid: false, faction: foe);
        return taken;
    }

    /// <summary>
    /// The silver a shop town's trader holds now, without making its stock (fault-read of 16 Dec 2026, E15): reading the game's stock list makes a
    /// new stock where none is, or where the last was thrown away, so winning a war would stock the foe's shops out of turn. None where none is made.
    /// </summary>
    static List<Thing> SilverHeld(Settlement town) => town.trader?.GetDirectlyHeldThings() is { } stock
        ? stock.Where(static t => t.def == ThingDefOf.Silver).ToList() : new List<Thing>();

    /// <summary>Lost: the colony pays what it is asked from the silver at its homes (not forbidden, in storage or the home area), as far as it has it. What was paid.</summary>
    static int PayFromColony(int asked)
    {
        int paid = 0;
        foreach (Map map in Find.Maps.Where(static map => map.IsPlayerHome))
        {
            if (paid >= asked) break;
            List<Thing> silver = map.listerThings.ThingsOfDef(ThingDefOf.Silver)
                .Where(thing => !thing.IsForbidden(Faction.OfPlayer) && (thing.IsInAnyStorage() || map.areaManager.Home[thing.Position])).ToList();
            paid += Stacks.Spend(silver, asked - paid);
        }
        return paid;
    }

    static void TellPeace(PhobosWar war, ColonyTerms terms, int paid, int asked, int kept, int waiting, bool restored, List<Faction> beaten)
    {
        Faction foe = war.Foe!;
        NamedArgument name = foe.Name.Named("FACTION");
        string label = (terms switch
        {
            ColonyTerms.Won => "PhobosRadioColonyWar_WonLabel".Translate(name),
            ColonyTerms.Lost => "PhobosRadioColonyWar_LostLabel".Translate(name),
            _ => "PhobosRadioColonyWar_CloseLabel".Translate(name),
        }).Resolve();
        var all = new StringBuilder((terms switch
        {
            ColonyTerms.Won => "PhobosRadioColonyWar_WonText".Translate(name, war.score.ToString("+0;-0;0").Named("SCORE"), paid.Named("SILVER")),
            ColonyTerms.Lost => "PhobosRadioColonyWar_LostText".Translate(name, war.score.ToString("+0;-0;0").Named("SCORE"), paid.Named("SILVER"), asked.Named("ASKED"), kept.Named("KEPT")),
            _ => "PhobosRadioColonyWar_CloseText".Translate(name, war.score.ToString("+0;-0;0").Named("SCORE")),
        }).Resolve());
        all.AppendLine().AppendLine();
        if (restored) all.Append("PhobosRadioColonyWar_GoodwillBack".Translate().Resolve()).Append(' ');
        all.Append("PhobosRadioColonyWar_TruceDays".Translate(name, F.truceDays.Named("DAYS")).Resolve());
        foreach (Faction gone in beaten) all.AppendLine().AppendLine().Append("LetterFactionBaseDefeated_FactionDestroyed".Translate(gone.Name));
        if (waiting > 0)
        {
            all.AppendLine().AppendLine().Append("PhobosRadioWar_TownsWaiting".Translate(waiting.Named("COUNT")));
            var letter = (ChoiceLetter_PhobosWarTowns)LetterMaker.MakeLetter(WorldWarDefOf.PhobosRadio_WorldWarTowns);
            letter.Set(label, all.ToString());
            Find.LetterStack.ReceiveLetter(letter);
        }
        else Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WarNews, label, words: all.ToString());
        RadioLog.Add(RadioLogKind.World, label);
        if (terms == ColonyTerms.Won) Gazette.War(WarStage.Settled, Faction.OfPlayer.Name, foe.Name);
        else if (terms == ColonyTerms.Lost) Gazette.War(WarStage.Settled, foe.Name, Faction.OfPlayer.Name);
        else Gazette.War(WarStage.Ceasefire, Faction.OfPlayer.Name, foe.Name);
    }

    // ---- The quadrum's turn (WA9) ----

    /// <summary>
    /// Once a quadrum, after the wars between other factions are weighed: a foe left with no town is beaten, and the colony has won; a foe the colony is ahead
    /// of by the peace score offers peace, told once until the score falls back. The offer is taken by asking at the desk, which it then accepts.
    /// </summary>
    internal static void Turn()
    {
        if (Store is not { } store) return;
        store.ForgetWrongs(Find.TickManager.TicksGame, F.causeDays * GenDate.TicksPerDay);
        // Every war the colony fights, a defeated foe's too: Fought() leaves those out, and razing a foe's last town defeats it, so its war never ended.
        foreach (PhobosWar war in store.Wars.Where(static war => war is { Fought: true, WithColony: true, Foe: not null }).ToList())
        {
            Faction foe = war.Foe!;
            if (foe.defeated || !Find.WorldObjects.Settlements.Any(town => TownHolders.Of(town) == foe))
            {
                MakePeace(war, ColonyTerms.Won, "beaten");
                continue;
            }
            if (!WarTensionRule.FoeOffers(war.score, F) || war.offered >= 0) continue;
            war.offered = Find.TickManager.TicksGame;
            string text = "PhobosRadioColonyWar_OfferText".Translate(foe.Name.Named("FACTION"), war.score.ToString("+0;-0;0").Named("SCORE")).Resolve();
            Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WarNews, "PhobosRadioColonyWar_OfferLabel".Translate(foe.Name.Named("FACTION")).Resolve(), words: text);
            RadioLog.Add(RadioLogKind.World, "PhobosRadioColonyWar_OfferLabel".Translate(foe.Name.Named("FACTION")).Resolve());
            if (Seen.Wants("radio.colony-war-offered", null))
                Seen.Note("radio.colony-war-offered", null, foe.Name, null, new[] { new KeyValuePair<string, double>("score", war.score) });
        }
    }

    // ---- Sending a word (WA7, WA9; CS12) ----

    /// <summary>Whether a word is on its way to a faction: by courier, or with a colonist walking to a desk to say it (E9).</summary>
    static bool WordOnTheWay(Faction foe) => GameComponent_PhobosWarEngine.Current?.colonyWords.Any(word => word.foe == foe) == true
        || RadioDeskCall.OnTheWay<ColonyWarErrand>(errand => errand.word?.foe == foe);

    /// <summary>
    /// Sends a word: by radio from the best desk where a home's stations reach the faction (the one called there says it when seated, as every desk feature
    /// does), else by a courier at a rider's pace to the faction's town nearest the colony. Why it could not be sent, or null.
    /// </summary>
    static string? Send(ColonyWarWord word)
    {
        if (word.foe is not { } foe || GameComponent_PhobosWarEngine.Current is not { } engine) return "PhobosRadioColonyWar_NoGame".Translate().Resolve();
        string? why = null;
        foreach (Map map in Find.Maps.Where(static map => map.IsPlayerHome))
        {
            if (RadioDiplomacy.RequestReach(map, foe, null) == null) continue;
            (Pawn? caller, Thing? desk, string? none) = RadioDeskCall.Choose(map, RadioCallNeeds.FactionCall);
            if (caller == null || desk == null)
            {
                why ??= none;
                continue;
            }
            word.byRadio = true;
            return RadioDeskCall.Send(caller, desk, new ColonyWarErrand { word = word });
        }
        Map? home = ClientStates.HomeMap(PlanetTile.Invalid);
        Settlement? town = home == null ? null : Find.WorldObjects.Settlements.Where(each => each.Faction == foe).OrderBy(each => WorldPlaces.TilesApart(each.Tile, home.Tile)).FirstOrDefault();
        if (home == null || town == null) return why ?? "PhobosRadioColonyWar_NoTown".Translate(foe.Name.Named("FACTION")).Resolve();
        int now = Find.TickManager.TicksGame;
        (word.sent, word.arrives) = (now, now + ClientOrders.RiderTicks(town, home));
        engine.colonyWords.Add(word);
        Messages.Message("PhobosRadioColonyWar_CourierGoes".Translate(foe.Name.Named("FACTION"), What(word).Named("WHAT"), town.LabelCap.Named("TOWN"),
            ((word.arrives - now) / (float)GenDate.TicksPerDay).ToString("0.#").Named("DAYS")), MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.colony-war-word", null, "courier"))
            Seen.Note("radio.colony-war-word", null, foe.Name + ": " + What(word), "courier", new[] { new KeyValuePair<string, double>("hours", (word.arrives - now) / (double)GenDate.TicksPerHour) });
        return null;
    }

    /// <summary>What a word says, in words.</summary>
    internal static string What(ColonyWarWord word) => (word.peace ? "PhobosRadioColonyWar_WhatPeace".Translate() : "PhobosRadioColonyWar_WhatWar".Translate()).Resolve();

    /// <summary>A word reaches the faction: weighed again, then a war declared or peace asked. Told why not where it no longer may be.</summary>
    internal static void Deliver(ColonyWarWord word, Pawn? speaker)
    {
        if (word.foe is not { } foe) return;
        string? no = word.peace ? PeaceRefusalOnArrival(foe) : DeclareRefusalOnArrival(foe);
        if (no != null)
        {
            Messages.Message("PhobosRadioColonyWar_CouldNot".Translate(foe.Name.Named("FACTION"), What(word).Named("WHAT"), no.Named("REASON")), MessageTypeDefOf.NeutralEvent);
            return;
        }
        string how = word.byRadio ? "radio" : "courier";
        if (Seen.Wants("radio.colony-war-word", speaker, how + "-given")) Seen.Note("radio.colony-war-word", speaker, foe.Name + ": " + What(word), how + "-given");
        if (word.peace) Answer(WarWith(foe)!);
        else if (Causes(foe) is { Count: > 0 } causes) Begin(foe, byColony: true, CauseWord(causes[0]));
    }

    /// <summary>On arrival the word is weighed again, leaving out the word itself, which is no longer on its way.</summary>
    static string? DeclareRefusalOnArrival(Faction foe) => WithoutWords(foe, () => DeclareRefusal(foe));

    static string? PeaceRefusalOnArrival(Faction foe) => WithoutWords(foe, () => PeaceRefusal(foe));

    static string? WithoutWords(Faction foe, System.Func<string?> weigh)
    {
        if (GameComponent_PhobosWarEngine.Current is not { } engine) return weigh();
        List<ColonyWarWord> away = engine.colonyWords.Where(word => word.foe == foe).ToList();
        engine.colonyWords.RemoveAll(word => word.foe == foe);
        string? no = weigh();
        engine.colonyWords.AddRange(away);
        return no;
    }

    /// <summary>Once an hour: the couriers that arrive give their word.</summary>
    internal static void Hourly(GameComponent_PhobosWarEngine engine)
    {
        if (engine.colonyWords.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        foreach (ColonyWarWord word in engine.colonyWords.Where(word => word.arrives <= now).ToList())
        {
            engine.colonyWords.Remove(word);
            Deliver(word, null);
        }
    }

    // ---- For testing ----

    /// <summary>A raid by a faction noted now, so the colony has a cause for war with it (the dev action's).</summary>
    public static void WrongNow(Faction foe) => Store?.NoteWrong(foe, PhobosWrongKind.Raid, Find.TickManager.TicksGame);

    /// <summary>A faction declares war on the colony now, with no warning (the dev action's). False where it may not.</summary>
    public static bool FoeDeclaresNow(Faction foe)
    {
        if (Store == null || !MayBeFoe(foe) || WarWith(foe) != null) return false;
        return Begin(foe, byColony: false, "goodwill") != null;
    }

    /// <summary>Moves a war's score by so much (the dev action's), as a deed would, so peace and its terms can be tried.</summary>
    public static void MoveScore(PhobosWar war, int by)
    {
        war.score += by;
        if (!WarTensionRule.FoeOffers(war.score, F)) war.offered = -1;
    }

    /// <summary>The foe hears the colony ask for peace now, with no desk or courier (the dev action's).</summary>
    public static bool AnswerNow(Faction foe)
    {
        if (WarWith(foe) is not { } war) return false;
        Answer(war, byHand: true);
        return true;
    }

    /// <summary>The quadrum's turn for the colony's wars now (the dev action's).</summary>
    public static void TurnNow() => Turn();
}

/// <summary>A word to a faction about a war, said over the radio once the colonist calling sits at the desk (WA7, WA9).</summary>
public class ColonyWarErrand : DeskErrand
{
    public ColonyWarWord? word;

    public override string? Run(Pawn pawn, Thing desk)
    {
        if (word == null) return Interrupted(pawn);
        if (Seen.Wants("radio.desk-call", pawn, "colony-war")) Seen.Note("radio.desk-call", pawn, (word.foe?.Name ?? "?") + " from " + desk.LabelShort, "colony-war");
        ColonyWars.Deliver(word, pawn);
        return null;
    }

    public override string Going(Pawn pawn) => "PhobosRadioColonyWar_GoingToDesk".Translate(pawn.LabelShort.Named("PAWN"),
        (word?.foe?.Name ?? "?").Named("FACTION"), (word == null ? "" : ColonyWars.What(word)).Named("WHAT")).Resolve();

    public override string Interrupted(Pawn pawn) => "PhobosRadioColonyWar_DeskInterrupted".Translate(pawn.LabelShort.Named("PAWN"),
        (word?.foe?.Name ?? "?").Named("FACTION")).Resolve();

    public override void ExposeData() => Scribe_Deep.Look(ref word, "PhobosRadio_ColonyWarWord");
}

/// <summary>Hears of raids beaten off the colony's homes from the Framework, once, at start-up (WA8).</summary>
[StaticConstructorOnStartup]
public static class ColonyWarsRepelled
{
    static ColonyWarsRepelled() => ColonyHarms.Repelled += ColonyWars.Repelled;
}
