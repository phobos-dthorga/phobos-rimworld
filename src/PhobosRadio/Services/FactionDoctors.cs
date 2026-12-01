using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

// Another faction's doctor by radio (Radio 0.26.0; docs/development/radio-advice-and-relays.md, the owner's cards of 27 Nov 2026: "By real
// radio reach" and "Allies free, others goodwill"). When no colonist of the player's can help, a doctor at another faction's settlement in
// radio reach talks the carer through it: allies free, a new call at most once a day; a neutral faction for a little goodwill, never taking
// it below the rules' floor; a hostile one never. Each faction has one doctor, a person of theirs kept in the world, so the same voice
// answers each time. What the call lifts is advice by radio's own (RadioAdvice); this file finds the doctor and keeps the faction's terms.
// Since Radio 0.27.0 (the owner's answer on the Decisions page, 27 Nov 2026: "Medicine and vehicle repairs") a faction also has a mechanic,
// made and kept the same way, who talks a mechanic through a vehicle repair. A faction's calls share one set of terms, whoever answers.

/// <summary>A settlement of another faction a carer reaches by radio, and the link's margin.</summary>
/// <summary>A settlement reached by radio: its margin, and (Radio 0.62.0, for its QSL card) the band and mode of the first hop from our end and
/// how many relays carried the call; band and mode are null where nobody worked it out.
/// <para>Radio 0.93.0 (the Log tab's S-meter and power): what our receiver hears on that first hop, in dBm (NaN where nobody worked it out),
/// what our end sends into it after the amplifiers on its coax, and the radio's own power before them, in watts (0 where unknown).</para>
/// <para>Radio 0.94.0 (the owner's card of 30 Nov 2026: the card's report follows the S-meter): what the settlement's receiver hears of
/// us, in dBm, on the last hop into it (the first, where no relay carries the call), and that hop's frequency in MHz; NaN and 0 where
/// unknown.</para></summary>
public sealed record FactionDoctorLink(Faction Faction, Settlement Settlement, double MarginDb, BandDef? Band = null, ModeDef? Mode = null, int Relays = 0,
    double ReceivedDbm = double.NaN, float TransmitWatts = 0f, float RigWatts = 0f, double TheyHearDbm = double.NaN, double TheyHearMHz = 0)
{
    /// <summary>A link with what our end of a first hop heard and sent (Radio 0.93.0): <paramref name="first"/>'s A end is ours. Its far end's
    /// hearing too (0.94.0), which stands for the settlement's where the first hop reaches it.</summary>
    public FactionDoctorLink WithOurEnd(LinkEvaluation? first) => first == null ? this : this with
    {
        ReceivedDbm = first.Budget.Reverse.ReceivedDbm,
        TransmitWatts = first.A.TransmitPowerWatts,
        RigWatts = first.A.Thing?.TryGetComp<CompRadio>()?.Props.transmitPowerWatts ?? 0f,
        TheyHearDbm = first.Budget.Forward.ReceivedDbm,
        TheyHearMHz = first.Band.centreMHz,
    };

    /// <summary>A link with what the settlement hears on the last hop into it (Radio 0.94.0): <paramref name="last"/>'s B end is theirs,
    /// its A end the relay that passes our call on.</summary>
    public FactionDoctorLink WithTheirEnd(LinkEvaluation? last) => last == null ? this : this with
    {
        TheyHearDbm = last.Budget.Forward.ReceivedDbm,
        TheyHearMHz = last.Band.centreMHz,
    };
}

/// <summary>
/// The doctors of other factions, their terms and who reaches them.
/// <para>Cost: nothing each tick. A search runs only when a carer finds no colonist to help them, for a map or a convoy at most once every
/// <see cref="RadioRulesDef.factionReachKeepTicks"/> (2500); it looks only at settlements within
/// <see cref="RadioRulesDef.factionSearchTiles"/> (100) tiles of factions that would help now, allies first, and is one relay chain search a
/// station end until one reaches. A doctor is made once a faction, at the next look, never during a stat read.</para>
/// </summary>
public static class FactionDoctors
{
    private static Dictionary<Faction, Pawn> doctors = new();
    /// <summary>Each faction's mechanic (Radio 0.27.0), for vehicle repairs.</summary>
    private static Dictionary<Faction, Pawn> mechanics = new();
    private static Dictionary<Faction, int> lastOpened = new();
    private static Dictionary<Faction, int> lastUse = new();
    /// <summary>Each search's answer, kept for the rules' factionReachKeepTicks (passed at each ask, as the rules may change).</summary>
    private static readonly Phobos.Framework.Persistence.TickCache<(object origin, Faction? only, bool forHelp, bool digital), FactionDoctorLink?> reach =
        new(GenDate.TicksPerHour, 64);
    private static readonly HashSet<(Faction faction, SkillDef skill)> wanted = new();
    // Scribe's working lists for the dictionaries above: kept between its passes over a load.
    private static List<Faction>? doctorKeys, mechanicKeys, openedKeys, useKeys;
    private static List<Pawn>? doctorValues, mechanicValues;
    private static List<int>? openedValues, useValues;

    /// <summary>Whether the player allows other factions' doctors (a setting, on by default).</summary>
    public static bool On => RadioMod.Settings.factionAdvice;

    public static void Clear()
    {
        doctors = new Dictionary<Faction, Pawn>();
        mechanics = new Dictionary<Faction, Pawn>();
        lastOpened = new Dictionary<Faction, int>();
        lastUse = new Dictionary<Faction, int>();
        reach.Empty();
        wanted.Clear();
    }

    /// <summary>Saved with the game: each faction's doctor and mechanic, and when its last call was opened and last used.</summary>
    public static void ExposeData()
    {
        Scribe_Collections.Look(ref doctors, "PhobosRadioFactionDoctors", LookMode.Reference, LookMode.Reference, ref doctorKeys, ref doctorValues);
        Scribe_Collections.Look(ref mechanics, "PhobosRadioFactionMechanics", LookMode.Reference, LookMode.Reference, ref mechanicKeys, ref mechanicValues);
        Scribe_Collections.Look(ref lastOpened, "PhobosRadioFactionCallOpened", LookMode.Reference, LookMode.Value, ref openedKeys, ref openedValues);
        Scribe_Collections.Look(ref lastUse, "PhobosRadioFactionCallUsed", LookMode.Reference, LookMode.Value, ref useKeys, ref useValues);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            doctors ??= new Dictionary<Faction, Pawn>();
            mechanics ??= new Dictionary<Faction, Pawn>();
            lastOpened ??= new Dictionary<Faction, int>();
            lastUse ??= new Dictionary<Faction, int>();
            doctors.RemoveAll(pair => pair.Key == null || pair.Value == null);
            mechanics.RemoveAll(pair => pair.Key == null || pair.Value == null);
            lastOpened.RemoveAll(pair => pair.Key == null);
            lastUse.RemoveAll(pair => pair.Key == null);
        }
    }

    // ---- Terms ----

    public static FactionStanding StandingOf(Faction faction) =>
        faction.HostileTo(Faction.OfPlayer) ? FactionStanding.Hostile
        : faction.PlayerRelationKind == FactionRelationKind.Ally ? FactionStanding.Ally
        : FactionStanding.Neutral;

    /// <summary>What the faction asks for its doctor now (see <see cref="FactionDoctorRule.Terms"/>).</summary>
    public static FactionTerms TermsOf(Faction faction)
    {
        var rules = RadioRulesDef.Current;
        return FactionDoctorRule.Terms(StandingOf(faction), faction.PlayerGoodwill, rules.factionNeutralGoodwillCost, rules.factionGoodwillFloor,
            lastOpened.TryGetValue(faction, out var opened) ? opened : -1, lastUse.TryGetValue(faction, out var used) ? used : -1,
            Find.TickManager.TicksGame, rules.factionAllyEveryTicks, rules.factionCallWindowTicks);
    }

    /// <summary>The skill of the faction's doctor or mechanic: 0 for a faction with no radio (before industry). One table for both (agent
    /// default).</summary>
    public static int LevelOf(Faction faction)
    {
        var rules = RadioRulesDef.Current;
        return FactionDoctorRule.DoctorLevel((int)faction.def.techLevel, rules.factionDoctorIndustrial, rules.factionDoctorSpacer, rules.factionDoctorUltra);
    }

    /// <summary>
    /// The call has been used: an open one goes on; a new one is opened on the faction's terms (an ally's day starts, a neutral faction's
    /// goodwill falls) and the player is told. False when the faction no longer helps.
    /// </summary>
    public static bool Charge(Faction faction, Pawn helper, Pawn carer, SkillDef skill, bool inPerson = false)
    {
        int now = Find.TickManager.TicksGame;
        FactionTerms terms = TermsOf(faction);
        if (terms == FactionTerms.Refused) return false;
        lastUse[faction] = now;
        if (terms == FactionTerms.Continuing) return true;
        lastOpened[faction] = now;
        int cost = RadioRulesDef.Current.factionNeutralGoodwillCost;
        if (terms == FactionTerms.Goodwill)
            faction.TryAffectGoodwillWith(Faction.OfPlayer, -cost, canSendMessage: true, canSendHostilityLetter: false, reason: RadioAdviceDefOf.PhobosRadio_DoctorByRadio);
        string role = (skill == SkillDefOf.Medicine ? "PhobosRadioAdvice_RoleDoctor" : "PhobosRadioAdvice_RoleMechanic").Translate().Resolve();
        // Radio 0.81.0 (RN49): a visiting healer by the carer's side, on the same terms, in person.
        string text = (inPerson
            ? (terms == FactionTerms.Free ? "PhobosRadioWoM_HealerCallAlly" : "PhobosRadioWoM_HealerCallNeutral")
            : (terms == FactionTerms.Free ? "PhobosRadioAdvice_FactionCallAlly" : "PhobosRadioAdvice_FactionCallNeutral")).Translate(
            helper.LabelShort.Named("HELPER"), role.Named("ROLE"), faction.Name.Named("FACTION"), carer.LabelShort.Named("CARER"),
            cost.Named("GOODWILL")).Resolve();
        Messages.Message(text, new LookTargets(carer), MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.FactionHelp, text);
        string variant = terms == FactionTerms.Free ? "ally" : "neutral";
        if (inPerson)
        {
            if (Seen.Wants("radio.visiting-healer", carer, "advised")) Seen.Note("radio.visiting-healer", carer, faction.Name + ", " + helper.LabelShort + ", " + variant, "advised");
        }
        else if (Seen.Wants("radio.faction-doctor", carer, variant)) Seen.Note("radio.faction-doctor", carer, faction.Name + ", " + helper.LabelShort + ", " + skill.label, variant);
        return true;
    }

    /// <summary>A live call is still in use: it stays open (Radio 0.26.0, the call window).</summary>
    public static void Using(Faction faction) => lastUse[faction] = Find.TickManager.TicksGame;

    // ---- Doctors and mechanics ----

    /// <summary>Who helps with a skill for a faction: its doctor for Medicine, its mechanic for Construction (Radio 0.27.0), else nobody.</summary>
    private static Dictionary<Faction, Pawn>? HelpersFor(SkillDef skill) =>
        skill == SkillDefOf.Medicine ? doctors : skill == SkillDefOf.Construction ? mechanics : null;

    /// <summary>
    /// The faction's helper for this skill, or null when none is made yet (one is made at the next look, never during a stat read) or the
    /// skill has no helper.
    /// </summary>
    public static Pawn? HelperOf(Faction faction, SkillDef skill)
    {
        if (HelpersFor(skill) is not { } helpers) return null;
        if (helpers.TryGetValue(faction, out var helper) && !helper.Dead && !helper.Destroyed && helper.Faction == faction) return helper;
        wanted.Add((faction, skill));
        return null;
    }

    /// <summary>Makes the helpers asked for since the last look. From the game's tick only.</summary>
    public static void MakeWanted()
    {
        if (wanted.Count == 0) return;
        foreach ((Faction faction, SkillDef skill) in wanted.ToList())
        {
            if (!faction.defeated && HelpersFor(skill) is { } helpers && MakePerson(faction, skill) is { } helper) helpers[faction] = helper;
        }
        wanted.Clear();
    }

    /// <summary>
    /// A person of the faction's own kind, kept in the world: with the helper's skill at the faction's level when <paramref name="skill"/> is
    /// given (up to three tries for one able to do it), or as they come (a radio friend, Radio 0.29.0). From the game's tick only.
    /// </summary>
    public static Pawn? MakePerson(Faction faction, SkillDef? skill)
    {
        PawnKindDef? kind = faction.def.basicMemberKind;
        int level = LevelOf(faction);
        if (kind == null || level <= 0) return null;
        for (int attempt = 0; attempt < 3; attempt++)
        {
            Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, faction, PawnGenerationContext.NonPlayer, forceGenerateNewPawn: true));
            if (skill != null)
            {
                if (pawn.skills?.GetSkill(skill) is not { TotallyDisabled: false } record)
                {
                    Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);
                    continue;
                }
                record.Level = level;
            }
            Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.KeepForever);
            return pawn;
        }
        return null;
    }

    // ---- Reach ----

    /// <summary>The powered stations' ends on a map, as the start of a search: the tallest aerial first.</summary>
    public static List<RelayNode> StationEnds(Map map)
    {
        var ends = new List<RelayNode>();
        foreach (CompRadio station in RadioNet.For(map).Stations)
        {
            if (!Phobos.Radio.Services.RadioFlare.Works(station.parent)) continue;
            foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
                ends.Add(new RelayNode(end, map.Tile, map.Parent.LabelCap, map, SiteMetres: RelayNode.SiteOf(map.Tile)));
        }
        ends.Sort((a, b) => b.End.AntennaHeightMetres.CompareTo(a.End.AntennaHeightMetres));
        return ends;
    }

    /// <summary>
    /// The settlement of a faction that would help now that this place reaches by radio, allies first, or null. <paramref name="origin"/> is
    /// the map or convoy searched for, kept a while; <paramref name="froms"/> its radio's ends, tried in turn until one reaches.
    /// </summary>
    public static FactionDoctorLink? Reach(object origin, PlanetTile tile, System.Func<IReadOnlyList<RelayNode>> froms) =>
        On ? ReachFor(origin, tile, froms, null, forHelp: true, digital: false) : null;

    /// <summary>
    /// The settlement of a faction that is not hostile and has radio, that this place reaches, to talk with (Radio 0.29.0: a radio friend),
    /// allies first; or of <paramref name="only"/> that faction. Kept a while, as the doctors' search is.
    /// </summary>
    /// <para>Radio 0.89.0: with <paramref name="digital"/>, a settlement no voice reaches may still be reached directly by weak-signal digital
    /// (short requests and the logbook only, never talk); the link's mode then says so.</para>
    public static FactionDoctorLink? ReachToTalk(object origin, PlanetTile tile, System.Func<IReadOnlyList<RelayNode>> froms, Faction? only = null,
        bool digital = false) =>
        ReachFor(origin, tile, froms, only, forHelp: false, digital);

    /// <summary>Whether a faction would talk now: not hostile, not hidden or defeated, keeping a radio (its settlements' kit, Radio 0.77.0).</summary>
    public static bool Talks(Faction faction) =>
        !faction.IsPlayer && !faction.Hidden && !faction.defeated && SettlementRadios.HasRadio(faction) && StandingOf(faction) != FactionStanding.Hostile;

    private static FactionDoctorLink? ReachFor(object origin, PlanetTile tile, System.Func<IReadOnlyList<RelayNode>> froms, Faction? only, bool forHelp,
        bool digital)
    {
        var rules = RadioRulesDef.Current;
        var key = (origin, only, forHelp, digital);
        if (reach.TryGet(key, out FactionDoctorLink? held, rules.factionReachKeepTicks))
            return held != null && (forHelp ? TermsOf(held.Faction) != FactionTerms.Refused : Talks(held.Faction)) ? held : null;
        IReadOnlyList<RelayNode> ends = froms();
        FactionDoctorLink? found = ends.Count == 0 ? null : Search(origin, tile, ends, rules, only, forHelp);
        if (found == null && digital && ends.Count > 0) found = SearchDigital(tile, ends, rules, only);
        reach.Set(key, found);
        return found;
    }

    private static FactionDoctorLink? Search(object origin, PlanetTile tile, IReadOnlyList<RelayNode> froms, RadioRulesDef rules, Faction? only, bool forHelp)
    {
        var allies = new List<RelayNode>();
        var others = new List<RelayNode>();
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
        {
            if (settlement.Faction is not { } faction || (only != null && faction != only) || !Talks(faction)) continue;
            if (SpacePath.GroundTilesApart(tile, settlement.Tile, rules) > rules.factionSearchTiles) continue;
            if (forHelp && TermsOf(faction) == FactionTerms.Refused) continue;
            if (EndOf(settlement) is not { } end) continue;
            (StandingOf(faction) == FactionStanding.Ally ? allies : others).Add(end);
        }
        if (allies.Count == 0 && others.Count == 0) return null;
        List<RelayNode> relays = RelayNodes.All().ToList();
        object holder = (origin, forHelp ? "PhobosRadioFactionDoctor" : "PhobosRadioTalk");
        foreach (List<RelayNode> targets in new[] { allies, others })
        {
            if (targets.Count == 0) continue;
            foreach (RelayNode from in froms)
            {
                if (RelayNodes.BestChain(from, targets, relays, leaseHolder: holder) is not { } chain) continue;
                RelayNode reached = chain.nodes[chain.chain.Path[chain.chain.Path.Count - 1]];
                if (reached.Owner is Settlement settlement && settlement.Faction is { } faction)
                {
                    // The first hop's band and mode, for the QSL card (Radio 0.62.0): one more look at a hop the search just weighed, once
                    // a search, which is kept the rules' while.
                    LinkEvaluation? first = chain.chain.Path.Count > 1
                        ? LinkBudgetService.EvaluateWorld(chain.nodes[chain.chain.Path[0]], chain.nodes[chain.chain.Path[1]], rules)
                        : null;
                    // Radio 0.94.0: and where relays carry it, the last hop, for what the settlement hears of the call (its card's report):
                    // one more look, once a search.
                    int hops = chain.chain.Path.Count;
                    LinkEvaluation? last = hops > 2
                        ? LinkBudgetService.EvaluateWorld(chain.nodes[chain.chain.Path[hops - 2]], chain.nodes[chain.chain.Path[hops - 1]], rules)
                        : null;
                    return new FactionDoctorLink(faction, settlement, chain.chain.WorstMarginDb, first?.Band, first?.Mode, chain.chain.Relays)
                        .WithOurEnd(first).WithTheirEnd(last);
                }
            }
        }
        return null;
    }

    /// <summary>
    /// A settlement of a faction that talks, reached directly by weak-signal digital from an end that can send it (Radio 0.89.0;
    /// docs/development/radio-hf-upgrades.md): allies first, then the best margin. A settlement's HF set decodes digital (an agent default:
    /// any settlement radio with an HF band). No relays carry it. Asked only when voice found none, for requests.
    /// </summary>
    private static FactionDoctorLink? SearchDigital(PlanetTile tile, IReadOnlyList<RelayNode> froms, RadioRulesDef rules, Faction? only)
    {
        if (RadioDigital.Mode is not { } digital) return null;
        // Radio 0.95.0: asked of the end, so a vehicle's HF set answers for itself and its VHF radio is never taken for a modem.
        var senders = froms.Where(from => RadioDigital.Can(from.End)).ToList();
        if (senders.Count == 0) return null;
        FactionDoctorLink? best = null;
        bool bestAlly = false;
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
        {
            if (settlement.Faction is not { } faction || (only != null && faction != only) || !Talks(faction)) continue;
            if (SpacePath.GroundTilesApart(tile, settlement.Tile, rules) > rules.factionSearchTiles) continue;
            if (EndOf(settlement) is not { } end || !end.End.Bands.Any(band => band.path == BandPath.Hf)) continue;
            bool ally = StandingOf(faction) == FactionStanding.Ally;
            if (bestAlly && !ally) continue;
            foreach (RelayNode from in senders)
            {
                if (LinkBudgetService.EvaluateWorld(from, end, rules, digital) is not { InTouch: true } link) continue;
                if (best != null && ally == bestAlly && link.MarginDb <= best.MarginDb) continue;
                best = new FactionDoctorLink(faction, settlement, link.MarginDb, link.Band, digital, 0).WithOurEnd(link);
                bestAlly = ally;
            }
        }
        if (best != null && Seen.Wants("radio.digital-faction", null))
            Seen.Note("radio.digital-faction", null, best.Faction.Name + ", " + best.MarginDb.ToString("0") + " dB by digital");
        return best;
    }

    /// <summary>The rules' settlement radio as a far end on no settlement (Radio 0.70.0: a rare station's).</summary>
    public static RadioEndpoint? RemoteEnd() => SettlementRadios.EndFor(RadioAdviceDefOf.PhobosRadio_SettlementRadio);

    /// <summary>A settlement's radio as the end of a search: its faction's kit on its tile (Radio 0.77.0), or null when it keeps none.</summary>
    internal static RelayNode? EndOf(Settlement settlement) => SettlementRadios.EndOf(settlement);
}
