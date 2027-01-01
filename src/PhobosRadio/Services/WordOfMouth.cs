using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Incidents;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Skills;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

// Word of mouth, the rest of life on the air's group G (Radio 0.81.0; docs/development/radio-life-on-the-air.md, RN45 to RN49, the owner's
// direction of 29 Nov 2026: what the radio gives, a colony learns more slowly "through traders, word of mouth"). A raid warned of by a group
// on the road, a runner asking for help, pen friends carried by caravans, a caravan asked for in person, and a visiting healer. Each stands
// in for a radio feature, and only where the radio cannot: a faction that keeps no radio, or that no station of the colony's reaches. The
// figures are WorldRule's, authored [A].

/// <summary>
/// Where word of mouth stands in for the radio, and who counts as a visitor to hear it from.
/// <para>Cost: a faction that keeps a radio asks the faction calls' own reach search, kept a while as it is; one that keeps none asks nothing.</para>
/// </summary>
public static class WordOfMouth
{
    /// <summary>Whether word of mouth stands in for the radio with this faction, from this map: it keeps no radio, or the map's stations reach none
    /// of its settlements (through relays and repeaters as any faction call does).</summary>
    public static bool StandsIn(Map map, Faction faction)
    {
        bool keepsRadio = SettlementRadios.HasRadio(faction);
        return WorldRule.ByWordOfMouth(keepsRadio, keepsRadio && RadioDiplomacy.Reach(map, faction) != null);
    }

    /// <summary>Whether a faction is one whose people may bring word: another faction's, not hostile to the colony, still in the world.</summary>
    public static bool Friendly(Faction? faction) => faction is { IsPlayer: false, Hidden: false, defeated: false } && !faction.HostileTo(Faction.OfPlayer);

    /// <summary>Whether a pawn is a visitor on a map: another friendly faction's person in a group there, up and about, not a prisoner.</summary>
    public static bool Visitor(Pawn pawn) =>
        pawn is { Spawned: true, Dead: false, Downed: false } && pawn.RaceProps.Humanlike && Friendly(pawn.Faction) && !pawn.IsPrisoner && pawn.GetLord() != null;
}

/// <summary>
/// The held warning by word of mouth (RN45): when the storyteller sends raiders against a home map and neither a radar nor an ally's radio held
/// them, a friendly group on that map, or a friendly town within the warning distance that the radio does not reach, may have seen them on the
/// road. One time in three the raid is held back the rules' hour and a half, through the same queue and the same one-hold rule
/// (<see cref="RaidHolds.MarkHeld"/>). Behind the setting "Travellers and neighbours warn of raids in person", on by default (a benefit).
/// <para>Cost: nothing until the storyteller fires a raid at a home map; then a walk over the map's groups (a handful) and over the world's
/// settlements, with a reach search (kept a while) only for a radio faction within 8 tiles.</para>
/// </summary>
public static class RadioWordOfMouthWarning
{
    public static bool On => RadioMod.Settings.wordOfMouthRaidWarnings;

    /// <summary>Holds a fresh storyteller raid back and warns of it, when someone on the road saw it. True when it was held (the caller skips it).</summary>
    public static bool TryHold(FiringIncident fi)
    {
        if (!On || fi?.def == null || fi.parms == null) return false;
        // One hold per raid: a raid another hold is letting go is never held again.
        if (RaidHolds.Releasing) return false;
        if (fi.def.Worker is not IncidentWorker_RaidEnemy || fi.parms.forced || fi.parms.quest != null) return false;
        if (fi.parms.target is not Map map || !map.IsPlayerHome) return false;
        if (!fi.def.Worker.CanFireNow(fi.parms)) return false;
        if (Word(map, fi.parms.faction) is not { } word) return false;
        RaidWarnings.Hold(fi, map, word);
        return true;
    }

    /// <summary>Whether somebody on the road saw this raid, one time in three when anybody could have, and what they say (Radio 0.546.0: shared with <see cref="RaidWarnings"/>,
    /// which asks only once nothing else has warned).</summary>
    internal static RaidWarned? Word(Map map, Faction? raiders)
    {
        if (Warner(map, raiders) is not { } warner || !Rand.Chance(WorldRule.WordOfMouthWarnChance)) return null;
        NamedArgument colony = map.Parent.LabelCap.Named("COLONY");
        return new RaidWarned("word of mouth", RadioRulesDef.Current.wordOfMouthRaidHours, RaidTells.None, "PhobosRadioWoM_RaidWarningLabel".Translate(), time => warner.visitor != null
            ? "PhobosRadioWoM_RaidWarningVisitor".Translate(warner.visitor.LabelShort.Named("NAME"), warner.faction.Name.Named("FACTION"), colony, time).Resolve()
            : "PhobosRadioWoM_RaidWarningRunner".Translate(warner.faction.Name.Named("FACTION"), (warner.settlement?.LabelCap ?? "?").Named("SETTLEMENT"),
                colony, time).Resolve())
        {
            Kind = RadioLogKind.World,
            At = warner.visitor != null ? new LookTargets(warner.visitor) : null,
            Noted = time =>
            {
                string variant = warner.visitor != null ? "visitors" : "runner";
                if (Seen.Wants("radio.word-of-mouth-warning", warner.visitor, variant))
                    Seen.Note("radio.word-of-mouth-warning", warner.visitor, warner.faction.Name + ", " + time, variant);
            },
        };
    }

    /// <summary>Who could have seen the raid: a friendly group on the map, else the nearest friendly town within the warning distance; in each
    /// case only of a faction the radio does not reach, and never the raiders' own.</summary>
    private static (Pawn? visitor, Faction faction, Settlement? settlement)? Warner(Map map, Faction? raiders)
    {
        foreach (Lord lord in map.lordManager.lords)
        {
            if (lord.faction is not { } faction || faction == raiders || !WordOfMouth.Friendly(faction)) continue;
            if (lord.ownedPawns.FirstOrDefault(WordOfMouth.Visitor) is not { } visitor || !WordOfMouth.StandsIn(map, faction)) continue;
            return (visitor, faction, null);
        }
        Settlement? nearest = null;
        float best = float.MaxValue;
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
        {
            if (settlement.Faction is not { } faction || faction == raiders || !WordOfMouth.Friendly(faction)) continue;
            float tiles = WorldPlaces.TilesApart(map.Tile, settlement.Tile);
            if (tiles > WorldRule.WarnTiles || tiles >= best || !WordOfMouth.StandsIn(map, faction)) continue;
            best = tiles;
            nearest = settlement;
        }
        return nearest != null ? (null, nearest.Faction, nearest) : null;
    }
}

/// <summary>A runner's request the colony said yes to (RN46): who asked, from where, for what, and when.</summary>
public sealed class RunnerRequest : IExposable
{
    public Faction? faction;
    public Settlement? settlement;
    public SkillDef? skill;
    public int minLevel;
    public int accepted;
    /// <summary>The goodwill an hour on the radio has earned already (Radio 0.159.0), taken off what going in person earns; 0 before.</summary>
    public int paidByRadio;
    /// <summary>The colonist sent to the radio for this request (Radio 0.159.0), until their hour ends.</summary>
    public Pawn? talker;
    /// <summary>Whether coming repays a favour the colony owes this town for help after a Mayday (Radio 0.596.0; <see cref="MaydayFavours"/>): it earns no goodwill,
    /// no hour on the radio answers it, and letting it lapse costs.</summary>
    public bool owed;

    /// <summary>Whether someone is on the radio with them now.</summary>
    public bool Talking => talker != null && RadioNeighbours.OnCall(talker);

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        Scribe_References.Look(ref settlement, "settlement");
        Scribe_Defs.Look(ref skill, "skill");
        Scribe_Values.Look(ref minLevel, "minLevel");
        Scribe_Values.Look(ref accepted, "accepted");
        Scribe_Values.Look(ref paidByRadio, "paidByRadio");
        Scribe_References.Look(ref talker, "talker");
        Scribe_Values.Look(ref owed, "owed");
    }
}

/// <summary>
/// A runner with a request (RN46): a friendly town within 12 tiles that the radio does not reach sends a runner asking for the colony's best
/// doctor or mechanic to come. Since Radio 0.614.0 the storyteller picks when (<see cref="IncidentWorker_PhobosRunnerAsks"/>). Yes gives the
/// colony ten days to bring a colonist with the skill to the town, as a caravan; arriving earns more goodwill than the radio's hour. Follows the
/// setting "Neighbours ask for help".
/// <para>Cost: when a storyteller asks, a walk over the world's settlements; while a request waits, a look a game hour at the colony's caravans
/// (a handful).</para>
/// </summary>
public static class RadioRunners
{
    private static List<RunnerRequest> requests = new();

    public static void Clear() => requests = new List<RunnerRequest>();

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref requests, "PhobosRadioRunnerRequests", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            requests ??= new List<RunnerRequest>();
            requests.RemoveAll(r => r == null || r.faction == null || r.settlement == null || r.skill == null);
        }
    }

    /// <summary>The requests the colony has said yes to and not yet answered.</summary>
    public static IReadOnlyList<RunnerRequest> Waiting => requests;

    /// <summary>Whether a request of this faction is waiting (Radio 0.131.0: one heard on the radio waits as a runner's does).</summary>
    public static bool WaitingFor(Faction faction) => requests.Any(r => r.faction == faction);

    /// <summary>Once a game hour: a caravan at a waiting request's town answers it.</summary>
    public static void Hourly()
    {
        if (requests.Count > 0) LookAtCaravans();
    }

    /// <summary>Who would send a runner to this home now, and the skill they would ask for: a friendly town within the runner's distance, out of the
    /// radio's reach, with no request of its faction waiting, and a skill the colony has someone good at. Null when none could.</summary>
    internal static (Settlement Town, SkillDef Skill)? CouldSend(Map map) =>
        BestSkill(map, RadioRulesDef.Current.neighbourMinSkill) is { } skill && TownFor(map) is { } town ? (town, skill) : null;

    /// <summary>A runner comes to this home now, if one can. False when none could come.</summary>
    internal static bool Send(Map map)
    {
        if (CouldSend(map) is not { } ask) return false;
        var rules = RadioRulesDef.Current;
        var letter = (ChoiceLetter_PhobosRunner)LetterMaker.MakeLetter(WordOfMouthDefOf.PhobosRadio_RunnerRequest);
        letter.Set(ask.Town.Faction, ask.Town, ask.Skill, rules.neighbourMinSkill, Find.TickManager.TicksGame + rules.neighbourExpiryTicks);
        Find.LetterStack.ReceiveLetter(letter);
        return true;
    }

    /// <summary>The dev action's: a runner comes to any home that one can come to, or a message says none can.</summary>
    internal static void SendNow()
    {
        if (!Find.Maps.Where(m => m.IsPlayerHome).InRandomOrder().Any(Send))
            Messages.Message("PhobosRadioWoM_RunnerNoneToSend".Translate().Resolve(), MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>The nearest friendly town within the runner's distance of a map that the radio does not reach, with no request waiting.</summary>
    private static Settlement? TownFor(Map map)
    {
        Settlement? nearest = null;
        float best = float.MaxValue;
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
        {
            if (settlement.Faction is not { } faction || !WordOfMouth.Friendly(faction) || requests.Any(r => r.faction == faction)) continue;
            float tiles = WorldPlaces.TilesApart(map.Tile, settlement.Tile);
            if (tiles > WorldRule.RunnerTiles || tiles >= best || !WordOfMouth.StandsIn(map, faction)) continue;
            best = tiles;
            nearest = settlement;
        }
        return nearest;
    }

    /// <summary>Medicine or Construction, whichever the map's colonists are better at, at the minimum or more; or null.</summary>
    internal static SkillDef? BestSkill(Map map, int minLevel)
    {
        SkillDef? best = null;
        int bestLevel = minLevel - 1;
        foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned)
        {
            foreach (SkillDef skill in new[] { SkillDefOf.Medicine, SkillDefOf.Construction })
            {
                int level = SkillLifts.OwnLevel(colonist, skill);
                if (level <= bestLevel) continue;
                best = skill;
                bestLevel = level;
            }
        }
        return best;
    }

    /// <summary>
    /// Why a town's request can no longer be taken up, or null while it can: the town destroyed, or its faction no longer friendly (the mid-work
    /// review of 20 Dec 2026). The same test the hourly look drops a waiting request by, so a yes is never offered for a request it would drop.
    /// </summary>
    public static string? Gone(Faction faction, Settlement settlement) => settlement.Destroyed || !WordOfMouth.Friendly(faction)
        ? "PhobosRadioWoM_RunnerGone".Translate(settlement.LabelCap.Named("SETTLEMENT"), faction.Name.Named("FACTION")).Resolve()
        : null;

    /// <summary>The player said yes: the request waits ten days for a colonist to arrive. From the letter.</summary>
    public static void Accept(Faction faction, Settlement settlement, SkillDef skill, int minLevel)
    {
        if (Gone(faction, settlement) is { } gone)
        {
            Messages.Message(gone, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        requests.Add(new RunnerRequest { faction = faction, settlement = settlement, skill = skill, minLevel = minLevel, accepted = Find.TickManager.TicksGame });
        RadioLog.Add(RadioLogKind.Neighbour, "PhobosRadioWoM_RunnerAccepted".Translate(faction.Name.Named("FACTION"), settlement.LabelCap.Named("SETTLEMENT"),
            skill.label.Named("SKILL")).Resolve());
        if (Seen.Wants("radio.runner", null, "asked")) Seen.Note("radio.runner", null, faction.Name + ", " + skill.label, "asked");
    }

    /// <summary>The player said yes to a favour asked back (Radio 0.596.0): the request waits as any other does, and coming settles what is owed.</summary>
    public static void AcceptOwed(Faction faction, Settlement settlement, SkillDef skill, int minLevel)
    {
        if (Gone(faction, settlement) is { } gone)
        {
            Messages.Message(gone, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        MaydayFavours.Promised(settlement);
        requests.Add(new RunnerRequest { faction = faction, settlement = settlement, skill = skill, minLevel = minLevel, accepted = Find.TickManager.TicksGame, owed = true });
        RadioLog.Add(RadioLogKind.Neighbour, "PhobosRadioMayday_FavourPromised".Translate(faction.Name.Named("FACTION"), settlement.LabelCap.Named("SETTLEMENT"),
            skill.label.Named("SKILL")).Resolve());
    }

    // ---- By radio (Radio 0.159.0; docs/development/radio-help-and-favours.md, the owner's idea of 3 Dec 2026: a middle way) ----

    /// <summary>
    /// Who could talk this faction's people through it by radio now, or why nobody can, in the player's words: a home whose stations reach the
    /// faction by voice, and its best colonist at the skill who is free to take a call. <paramref name="calling"/> is already on the radio with
    /// them, and may stay on.
    /// </summary>
    public static (Pawn? helper, string? refused) ByRadio(Faction faction, SkillDef skill, int minLevel, Pawn? calling = null)
    {
        bool reached = false;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || RadioNet.For(map).Stations.Count == 0 || RadioDiplomacy.Reach(map, faction) == null) continue;
            reached = true;
            if (RadioNeighbours.BestFree(map, skill, minLevel, calling) is { } helper) return (helper, null);
        }
        return (null, reached
            ? "PhobosRadioWoM_ByRadioNobody".Translate(skill.label.Named("SKILL"), minLevel.Named("LEVEL")).Resolve()
            : "PhobosRadioWoM_ByRadioNoReach".Translate(faction.Name.Named("FACTION")).Resolve());
    }

    /// <summary>The player chose the radio, from the letter: the request waits as after a yes, and someone goes to the radio now.</summary>
    public static void AcceptByRadio(Faction faction, Settlement settlement, SkillDef skill, int minLevel)
    {
        if (Gone(faction, settlement) is { } gone)
        {
            Messages.Message(gone, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        var request = new RunnerRequest { faction = faction, settlement = settlement, skill = skill, minLevel = minLevel, accepted = Find.TickManager.TicksGame };
        requests.Add(request);
        if (Talk(request, null) is { } refused) Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>This faction's request that an hour on the radio could still answer, or null.</summary>
    public static RunnerRequest? OpenToRadio(Faction faction) => requests.FirstOrDefault(r => r.faction == faction && r.paidByRadio == 0 && !r.owed);

    /// <summary>
    /// Sends the best colonist to the radio for a waiting request: why not, in the player's words, or null when the hour has begun. One already
    /// <paramref name="calling"/> them ends that call first, and stays on for the hour.
    /// </summary>
    public static string? Talk(RunnerRequest request, Pawn? calling)
    {
        if (request.faction is not { } faction || request.skill is not { } skill) return null;
        if (request.Talking) return "PhobosRadioWoM_ByRadioAlready".Translate(request.talker!.LabelShort.Named("COLONIST")).Resolve();
        (Pawn? helper, string? refused) = ByRadio(faction, skill, request.minLevel, calling);
        if (helper == null) return refused;
        if (helper == calling) StayOn(helper);
        // Accept says why itself, if the colonist cannot take it after all.
        RadioNeighbours.Accept(faction, request.settlement, helper, skill);
        if (RadioNeighbours.OnCall(helper)) request.talker = helper;
        return null;
    }

    /// <summary>A colonist on a call with them ends it, to take another with them at once.</summary>
    internal static void StayOn(Pawn calling)
    {
        RadioCallsOnTheGo.Release(calling);
        if (calling.jobs?.curDriver is IRadioDeskCall) calling.jobs.EndCurrentJob(JobCondition.Succeeded);
    }

    /// <summary>
    /// A colonist's hour on the radio has ended, earning <paramref name="goodwill"/> (0 cut short): if it was for a request, what is left to earn is
    /// said, and the request waits on for someone to come. From <see cref="RadioNeighbours.Ended"/>.
    /// </summary>
    public static void TalkEnded(Pawn colonist, int goodwill)
    {
        if (requests.FirstOrDefault(r => r.talker == colonist) is not { } request) return;
        request.talker = null;
        if (request.settlement is not { } town || request.skill is not { } skill) return;
        if (goodwill > 0) request.paidByRadio = goodwill;
        string left = Math.Max(0, request.accepted + WorldRule.RunnerTicks - Find.TickManager.TicksGame).ToStringTicksToPeriod();
        string text = (goodwill > 0
            ? "PhobosRadioWoM_ByRadioDone".Translate(colonist.LabelShort.Named("COLONIST"), town.LabelCap.Named("SETTLEMENT"), skill.label.Named("SKILL"),
                request.minLevel.Named("LEVEL"), left.Named("TIME"), FavourRule.StillEarned(goodwill).Named("GOODWILL"))
            : "PhobosRadioWoM_ByRadioCut".Translate(colonist.LabelShort.Named("COLONIST"), town.LabelCap.Named("SETTLEMENT"), left.Named("TIME"))).Resolve();
        Messages.Message(text, new LookTargets(colonist), goodwill > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.Neighbour, text);
        string variant = goodwill > 0 ? "by radio" : "cut short";
        if (Seen.Wants("radio.runner", colonist, variant)) Seen.Note("radio.runner", colonist, request.faction?.Name + ", " + skill.label, variant);
    }

    private static void LookAtCaravans()
    {
        int now = Find.TickManager.TicksGame;
        for (int i = requests.Count - 1; i >= 0; i--)
        {
            RunnerRequest request = requests[i];
            if (request.faction is not { } faction || request.settlement is not { } town || request.skill is not { } skill || town.Destroyed || !WordOfMouth.Friendly(faction))
            {
                requests.RemoveAt(i);
                continue;
            }
            // Radio 0.159.0: an hour on the radio is finished first, so the two together never earn more than going.
            if (request.Talking) continue;
            if (!WorldRule.RunnerStands(request.accepted, now))
            {
                requests.RemoveAt(i);
                // Radio 0.596.0: a favour promised and not repaid costs, and is told by its own letter.
                if (request.owed)
                {
                    MaydayFavours.Lapsed(faction, town);
                    continue;
                }
                // Helped by radio, they were not left waiting.
                if (request.paidByRadio > 0) continue;
                RadioLog.Add(RadioLogKind.Neighbour, "PhobosRadioWoM_RunnerLapsed".Translate(faction.Name.Named("FACTION"), town.LabelCap.Named("SETTLEMENT")).Resolve());
                if (Seen.Wants("radio.runner", null, "lapsed")) Seen.Note("radio.runner", null, faction.Name, "lapsed");
                continue;
            }
            foreach (Caravan caravan in Find.WorldObjects.Caravans)
            {
                if (!caravan.IsPlayerControlled || caravan.Tile != town.Tile) continue;
                Pawn? helper = caravan.PawnsListForReading.Where(p => p.IsColonist && !p.Dead && !p.Downed && SkillLifts.OwnLevel(p, skill) >= request.minLevel)
                    .OrderByDescending(p => SkillLifts.OwnLevel(p, skill)).FirstOrDefault();
                if (helper == null) continue;
                requests.RemoveAt(i);
                Arrived(faction, town, skill, helper, request.paidByRadio, request.owed);
                break;
            }
        }
    }

    private static void Arrived(Faction faction, Settlement town, SkillDef skill, Pawn helper, int paidByRadio, bool owed)
    {
        if (owed)
        {
            // Radio 0.596.0: the favour is repaid; the work is done all the same, and earns nothing more.
            helper.skills?.Learn(skill, WorldRule.RunnerSkillXp, direct: true);
            if (skill == SkillDefOf.Construction) TownHappenings.MendedBy(town, helper);
            MaydayFavours.Repaid(faction, town, helper);
            return;
        }
        int goodwill = FavourRule.StillEarned(paidByRadio);
        RadioFavours.Thank(faction, goodwill, WordOfMouthDefOf.PhobosRadio_HelpedInPerson);
        helper.skills?.Learn(skill, WorldRule.RunnerSkillXp, direct: true);
        // Radio 0.208.0 (LR4): whoever came to build sees to their radio too.
        if (skill == SkillDefOf.Construction) TownHappenings.MendedBy(town, helper);
        string text = "PhobosRadioWoM_RunnerArrived".Translate(helper.LabelShort.Named("COLONIST"), town.LabelCap.Named("SETTLEMENT"),
            faction.Name.Named("FACTION"), goodwill.Named("GOODWILL")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadioWoM_RunnerArrivedLabel".Translate(faction.Name.Named("FACTION")), text, LetterDefOf.PositiveEvent,
            new LookTargets(town));
        RadioLog.Add(RadioLogKind.Neighbour, text);
        string variant = skill == SkillDefOf.Medicine ? "medicine" : "repairs";
        if (Seen.Wants("radio.runner", helper, "arrived")) Seen.Note("radio.runner", helper, faction.Name + ", " + variant, "arrived");
    }
}

/// <summary>A runner's request for a colonist to come (RN46): yes or no, gone after the neighbours' calls' own hours.</summary>
public class ChoiceLetter_PhobosRunner : ChoiceLetter_PhobosOffer
{
    private Faction? faction;
    private Settlement? settlement;
    private SkillDef? skill;
    private int minLevel;
    /// <summary>Radio 0.131.0 (RE9): heard on the radio, not brought by a runner; only the words differ.</summary>
    private bool overheard;
    /// <summary>Radio 0.596.0: the town asks back a favour the colony owes it for help after a Mayday; the words and the answers differ.</summary>
    private bool owed;

    /// <summary>Whether this letter asks back a favour owed to this town.</summary>
    public bool OwedTo(Settlement town) => owed && settlement == town;

    /// <summary>
    /// A town asks back the favour the colony owes it (Radio 0.596.0; <see cref="MaydayFavours"/>): the same request as a runner's, for no goodwill, and a no costs.
    /// </summary>
    public void SetOwed(Faction asking, Settlement from, SkillDef forSkill, int level, int expires, string aircraft)
    {
        Set(asking, from, forSkill, level, expires);
        owed = true;
        string role = (forSkill == SkillDefOf.Medicine ? "PhobosRadioWoM_RunnerHealer" : "PhobosRadioWoM_RunnerBuilder").Translate().Resolve();
        Label = "PhobosRadioMayday_FavourLabel".Translate(asking.Name.Named("FACTION"));
        Text = "PhobosRadioMayday_FavourText".Translate(from.LabelCap.Named("SETTLEMENT"), asking.Name.Named("FACTION"), aircraft.Named("VEHICLE"), role.Named("ROLE"),
            forSkill.label.Named("SKILL"), level.Named("LEVEL"), (WorldRule.RunnerTicks / GenDate.TicksPerDay).Named("DAYS"), MaydayFavours.Cost.Named("COST")).Resolve();
    }

    /// <summary>
    /// A settlement in reach overheard calling its friends for help (Radio 0.131.0, RE9): the same request as a runner's, in other words, the
    /// listener named.
    /// </summary>
    public void SetOverheard(Faction asking, Settlement from, SkillDef forSkill, int level, int expires, Pawn listener, string? what = null)
    {
        Set(asking, from, forSkill, level, expires);
        overheard = true;
        string role = (forSkill == SkillDefOf.Medicine ? "PhobosRadioWoM_RunnerHealer" : "PhobosRadioWoM_RunnerBuilder").Translate().Resolve();
        Label = "PhobosRadioRegion_HelpLabel".Translate(asking.Name.Named("FACTION"));
        // Radio 0.610.0: what befell them, where that is why they call.
        string said = what == null ? "PhobosRadioRegion_HelpGone".Translate(role.Named("ROLE")).Resolve() : "PhobosRadioRegion_HelpWhat".Translate(what.Named("WHAT")).Resolve();
        Text = "PhobosRadioRegion_HelpText".Translate(listener.LabelShort.Named("LISTENER"), asking.Name.Named("FACTION"), from.LabelCap.Named("SETTLEMENT"),
            said.Named("SAID"), forSkill.label.Named("SKILL"), level.Named("LEVEL"), (WorldRule.RunnerTicks / GenDate.TicksPerDay).Named("DAYS"),
            WorldRule.RunnerGoodwill.Named("GOODWILL"), RadioRulesDef.Current.neighbourGoodwill.Named("RADIOGOODWILL")).Resolve()
            + RadioFavours.LetterNote(asking, WorldRule.RunnerGoodwill);
    }

    public void Set(Faction asking, Settlement from, SkillDef forSkill, int level, int expires)
    {
        faction = asking;
        settlement = from;
        skill = forSkill;
        minLevel = level;
        EndsAt(expires);
        relatedFaction = asking;
        lookTargets = new LookTargets(from);
        string role = (forSkill == SkillDefOf.Medicine ? "PhobosRadioWoM_RunnerHealer" : "PhobosRadioWoM_RunnerBuilder").Translate().Resolve();
        Label = "PhobosRadioWoM_RunnerLabel".Translate(asking.Name.Named("FACTION"));
        Text = "PhobosRadioWoM_RunnerText".Translate(asking.Name.Named("FACTION"), from.LabelCap.Named("SETTLEMENT"), role.Named("ROLE"),
            forSkill.label.Named("SKILL"), level.Named("LEVEL"), (WorldRule.RunnerTicks / GenDate.TicksPerDay).Named("DAYS"),
            WorldRule.RunnerGoodwill.Named("GOODWILL")).Resolve() + RadioFavours.LetterNote(asking, WorldRule.RunnerGoodwill);
    }

    protected override bool StillOpen => faction != null && settlement != null && skill != null;

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            // Radio 0.526.1: a town destroyed or turned hostile since the letter came greys both yeses, with the reason.
            string? gone = RadioRunners.Gone(faction!, settlement!);
            if (owed)
            {
                // Radio 0.596.0: a favour is repaid in person, as their help came in person; a no costs, and says so on the button.
                yield return Answer("PhobosRadioWoM_RunnerYes".Translate(), () => RadioRunners.AcceptOwed(faction!, settlement!, skill!, minLevel), gone);
                yield return Answer("PhobosRadioMayday_FavourNo".Translate(MaydayFavours.Cost.Named("COST")), () => MaydayFavours.Refused(faction!, settlement!));
                yield break;
            }
            yield return Answer("PhobosRadioWoM_RunnerYes".Translate(), () => RadioRunners.Accept(faction!, settlement!, skill!, minLevel), gone);
            // Radio 0.159.0: the middle way, for a town that can be talked to; the runner of one with no radio offers only the journey.
            if (!settlement!.Destroyed && SettlementRadios.Talks(settlement!))
            {
                (Pawn? helper, string? refused) = RadioRunners.ByRadio(faction!, skill!, minLevel);
                yield return Answer(UI.RadioCallDialog.TalkThroughLabel(helper), () => RadioRunners.AcceptByRadio(faction!, settlement!, skill!, minLevel), gone ?? refused);
            }
            yield return Answer("PhobosRadioWoM_RunnerNo".Translate());
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref faction, "PhobosRadioRunnerFaction");
        Scribe_References.Look(ref settlement, "PhobosRadioRunnerSettlement");
        Scribe_Defs.Look(ref skill, "PhobosRadioRunnerSkill");
        Scribe_Values.Look(ref minLevel, "PhobosRadioRunnerMinLevel");
        LoadOldEnd("PhobosRadioRunnerExpires");
        Scribe_Values.Look(ref overheard, "PhobosRadioRunnerOverheard");
        Scribe_Values.Look(ref owed, "PhobosRadioRunnerOwed");
    }
}

/// <summary>A colonist's pen friend, met among a visiting group (RN47), kept in the world between their faction's visits.</summary>
public sealed class PenFriendship : IExposable
{
    public Pawn Friend = null!;
    public Faction? Faction;
    /// <summary>Their faction's leader at the last letter, for news of a new one (as a radio friend's).</summary>
    public Pawn? LastLeader;
    /// <summary>Whether the friend was put on the game's list of people kept in the world by us, so it is taken off again when the friendship ends.</summary>
    public bool Kept;
    /// <summary>When a group last brought word from the friend, or -1: at most one a day, as a load makes the groups on the map new again.</summary>
    public int LastWord = -1;
    /// <summary>The friend by number, and by name while they have no body (Radio 0.636.0): their own may be somebody else's by now.</summary>
    int person = PersonTable.Nobody;
    string name = "";

    public int FriendPerson => Persons.NumberOf(Friend, person);
    public string FriendName => Friend?.LabelShort ?? (name.Length > 0 ? name : "?");
    /// <summary>Their mind is kept and they have no body: they send nothing, and nobody has them to mourn.</summary>
    public bool Silent => Persons.StateOf(FriendPerson, Friend) == PersonState.Kept;

    /// <summary>The friend moved, or lost their body to somebody else. Says whether the pawn is another now.</summary>
    internal bool Follow(PersonMove move)
    {
        int number = FriendPerson;
        if (number >= 0 && number == move.Displaced) (person, name, Friend) = (number, move.DisplacedName, null!);
        else if (number == move.Person && Friend != move.To) (person, name, Friend) = (number, "", move.To);
        else return false;
        return true;
    }

    public void ExposeData()
    {
        Persons.LookNumber(ref person, Friend, "PhobosRadioPenFriendPerson");
        Scribe_Values.Look(ref name, "PhobosRadioPenFriendName", "");
        Scribe_Values.Look(ref LastWord, "PhobosRadioPenFriendLastWord", -1);
        Scribe_References.Look(ref Friend, "PhobosRadioPenFriend", saveDestroyedThings: true);
        Scribe_References.Look(ref Faction, "PhobosRadioPenFriendFaction");
        Scribe_References.Look(ref LastLeader, "PhobosRadioPenFriendLastLeader", saveDestroyedThings: true);
        Scribe_Values.Look(ref Kept, "PhobosRadioPenFriendKept");
    }
}

/// <summary>
/// Pen friends by caravan (RN47): a colonist and a visitor of a faction the radio does not reach, who think well of each other, keep up after
/// the visit; each later group of that faction brings a letter (or the friend in person), and word of a friend lost.
/// <para>Cost: once a game hour, while a group of such a faction is on a home map, its members' and the colonists' opinions of each other (the
/// game's kept opinions); on each new group, a look at the pen friendships (a few).</para>
/// </summary>
public static class RadioPenFriends
{
    private static Dictionary<Pawn, PenFriendship> friends = new();
    /// <summary>By number, for whoever has no body now and is kept (Radio 0.623.0).</summary>
    private static Dictionary<int, PenFriendship> aside = new();
    private static List<Pawn>? keys;
    private static List<PenFriendship>? values;

    public static void Clear()
    {
        friends = new Dictionary<Pawn, PenFriendship>();
        aside = new Dictionary<int, PenFriendship>();
    }

    public static void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) PeopleFollow.PutAside(friends, aside);
        Scribe_Collections.Look(ref friends, "PhobosRadioPenFriends", LookMode.Reference, LookMode.Deep, ref keys, ref values);
        PeopleFollow.Look(ref aside, "PhobosRadioPenFriendsAside");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            friends ??= new Dictionary<Pawn, PenFriendship>();
            friends.RemoveAll(pair => pair.Key == null || pair.Value is not { FriendPerson: >= 0 });
            aside.RemoveAll(static pair => pair.Value is not { FriendPerson: >= 0 });
        }
    }

    /// <summary>A colonist's pen friendship, or null.</summary>
    public static PenFriendship? Of(Pawn colonist) => PeopleFollow.Held(friends, aside, colonist);

    /// <summary>Somebody lives in another body now: their pen friend is theirs there, and a pen friend is known in theirs.</summary>
    internal static void Follow(PersonMove move)
    {
        PeopleFollow.Change(friends, aside, move);
        foreach (PenFriendship held in friends.Values.Concat(aside.Values).ToList())
        {
            held.LastLeader = Persons.After(move, held.LastLeader);
            Pawn before = held.Friend;
            if (held.Follow(move)) LetGo(held, before);
        }
    }

    /// <summary>The game need not keep the friend in the world for us any longer.</summary>
    private static void LetGo(PenFriendship held) => LetGo(held, held.Friend);

    private static void LetGo(PenFriendship held, Pawn? body)
    {
        if (held.Kept && body != null) Find.WorldPawns.ForcefullyKeptPawns.Remove(body);
        held.Kept = false;
    }

    /// <summary>Once a game hour: friendships that have ended are let go, friends gone home are kept in the world, and new pen friends are made.</summary>
    public static void Hourly()
    {
        PeopleFollow.SetAside(friends, aside, LetGo);
        if (friends.Count > 0) Prune();
        foreach (PenFriendship held in aside.Values)
            if (held.Friend != null && !held.Silent) Keep(held);
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            foreach (Lord lord in map.lordManager.lords)
            {
                if (lord.faction is not { } faction || !WordOfMouth.Friendly(faction) || !lord.ownedPawns.Any(WordOfMouth.Visitor)) continue;
                if (!WordOfMouth.StandsIn(map, faction)) continue;
                foreach (Pawn visitor in lord.ownedPawns)
                {
                    if (!WordOfMouth.Visitor(visitor) || visitor.relations == null || friends.Values.Concat(aside.Values).Any(f => f.Friend == visitor)) continue;
                    foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned)
                    {
                        if (colonist.relations == null || Of(colonist) != null) continue;
                        if (!WorldRule.PenFriends(colonist.relations.OpinionOf(visitor), visitor.relations.OpinionOf(colonist))) continue;
                        Make(colonist, visitor, faction);
                        break;
                    }
                }
            }
        }
    }

    private static void Make(Pawn colonist, Pawn visitor, Faction faction)
    {
        PeopleFollow.Hold(friends, aside, colonist, new PenFriendship { Friend = visitor, Faction = faction, LastLeader = faction.leader });
        string text = "PhobosRadioWoM_PenFriendMade".Translate(colonist.LabelShort.Named("COLONIST"), visitor.LabelShort.Named("FRIEND"),
            faction.Name.Named("FACTION")).Resolve();
        Messages.Message(text, colonist, MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.Friend, text);
        if (Seen.Wants("radio.pen-friend", colonist, "made")) Seen.Note("radio.pen-friend", colonist, visitor.LabelShort + ", " + faction.Name, "made");
    }

    /// <summary>A new group of a faction has come to a home map: each colonist with a pen friend of that faction hears from them. From word of
    /// mouth's hourly look, once a group.</summary>
    public static void GroupArrived(Lord lord, Faction faction, Map map)
    {
        if (friends.Count == 0 && aside.Count == 0) return;
        foreach ((Pawn colonist, PenFriendship held) in PeopleFollow.Awake(friends, aside))
        {
            if (held.Faction != faction) continue;
            if (held.LastWord >= 0 && Find.TickManager.TicksGame - held.LastWord < GenDate.TicksPerDay) continue;
            Deliver(colonist, held, map, inPerson: lord.ownedPawns.Contains(held.Friend));
        }
    }

    /// <summary>What the group brings a colonist from their pen friend: word of their death, the friend in person, or a letter with news (also the dev
    /// action's).</summary>
    public static void Deliver(Pawn colonist, PenFriendship held, Map map, bool inPerson)
    {
        Pawn friend = held.Friend;
        // One whose mind is kept sends nothing, and nobody has them to mourn.
        if (held.Silent) return;
        if (friend is not { Dead: false })
        {
            End(colonist, held, null);
            colonist.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioFriendDefOf.PhobosRadio_LostRadioFriend);
            string lost = "PhobosRadioWoM_PenFriendDied".Translate(colonist.LabelShort.Named("COLONIST"), held.FriendName.Named("FRIEND")).Resolve();
            Messages.Message(lost, colonist.Spawned ? new LookTargets(colonist) : LookTargets.Invalid, MessageTypeDefOf.NegativeEvent, historical: false);
            RadioLog.Add(RadioLogKind.Friend, lost);
            if (Seen.Wants("radio.pen-friend", colonist, "mourned")) Seen.Note("radio.pen-friend", colonist, held.FriendName, "mourned");
            return;
        }
        if (held.Faction is not { } faction) return;
        held.LastWord = Find.TickManager.TicksGame;
        RadioNewsItem news = RadioFriends.FriendNews(ref held.LastLeader, faction, map.Tile);
        colonist.needs?.mood?.thoughts?.memories?.TryGainMemory(ThoughtMaker.MakeThought(WordOfMouthDefOf.PhobosRadio_PenFriendLetter, inPerson ? 1 : 0));
        string text = (inPerson ? "PhobosRadioWoM_PenFriendVisits" : "PhobosRadioWoM_PenFriendLetter").Translate(colonist.LabelShort.Named("COLONIST"),
            friend.LabelShort.Named("FRIEND"), faction.Name.Named("FACTION"), news.Text.Named("NEWS")).Resolve();
        Messages.Message(text, colonist.Spawned ? new LookTargets(colonist) : LookTargets.Invalid, MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.Friend, text);
        string variant = inPerson ? "visit" : "letter";
        if (Seen.Wants("radio.pen-friend", colonist, variant)) Seen.Note("radio.pen-friend", colonist, friend.LabelShort + ", " + news.Key, variant);
    }

    private static void Prune()
    {
        foreach (var pair in friends.ToList())
        {
            Pawn colonist = pair.Key;
            PenFriendship held = pair.Value;
            Pawn friend = held.Friend;
            if (colonist.Dead || colonist.Destroyed)
            {
                End(colonist, held, null);
                continue;
            }
            // A friend who has died is told of by the next group of their faction, and mourned then. One whose mind is kept is only silent.
            if (friend is not { Dead: false } || held.Silent) continue;
            if (friend.Destroyed || friend.Discarded || held.Faction is not { } faction || !WordOfMouth.Friendly(faction) || friend.Faction != faction)
            {
                End(colonist, held, "PhobosRadioWoM_PenFriendLostTouch".Translate(colonist.LabelShort.Named("COLONIST"), friend.LabelShort.Named("FRIEND")).Resolve());
                continue;
            }
            Keep(held);
        }
    }

    /// <summary>Asks the game to keep a friend in the world while they are away.</summary>
    private static void Keep(PenFriendship held)
    {
        Pawn friend = held.Friend;
        // Gone home with their group: kept among the world's people, as the radio's friends and doctors are, until the friendship ends.
        if (!held.Kept && !friend.Spawned && Find.WorldPawns.Contains(friend))
        {
            Find.WorldPawns.ForcefullyKeptPawns.Add(friend);
            held.Kept = true;
        }
        // Back on a map (a later visit), the game took them off its list: kept again when they leave.
        else if (held.Kept && friend.Spawned) held.Kept = false;
    }

    private static void End(Pawn colonist, PenFriendship held, string? why)
    {
        PeopleFollow.Drop(friends, aside, held);
        LetGo(held);
        if (why == null) return;
        RadioLog.Add(RadioLogKind.Friend, why);
        if (Seen.Wants("radio.pen-friend", colonist, "lost touch")) Seen.Note("radio.pen-friend", colonist, held.Friend?.LabelShort ?? "?", "lost touch");
    }
}

/// <summary>
/// Asking the departing caravan (RN48): a colonist asks a trader of a faction the radio does not reach to have another caravan sent, on the
/// game's own terms (an ally, the season, 15 goodwill, the wait between requests), arriving after the game's own wait for a requested trader.
/// <para>Cost: nothing until the player right-clicks a trader; then the reach a faction call already keeps.</para>
/// </summary>
public static class RadioAskCaravan
{
    /// <summary>Why this faction's trader cannot be asked now, in the player's words, or null: the game's own conditions, as the console's.</summary>
    public static string? Refusal(Map map, Faction faction) => RadioDiplomacy.TraderRefusal(map, faction);

    /// <summary>The kinds of caravan the faction will send when asked, as the game's console offers them.</summary>
    public static IEnumerable<TraderKindDef> Kinds(Faction faction) => faction.def.caravanTraderKinds.Where(kind => kind.requestable);

    /// <summary>The colonist has asked the trader: the goodwill is paid, and the caravan is on its way. From the talk in person.</summary>
    public static void Ask(Pawn colonist, Pawn trader, TraderKindDef kind)
    {
        if (trader.Faction is not { } faction || colonist.Map is not { } map) return;
        if (Refusal(map, faction) is { } why)
        {
            Messages.Message(why, trader, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        // Radio 0.159.0: a caravan they owe us costs nothing.
        bool favour = RadioFavours.Owed(faction) > 0;
        if (favour) RadioFavours.Spend(faction);
        else Faction.OfPlayer.TryAffectGoodwillWith(faction, -RadioDiplomacy.ConsoleTraderGoodwill, canSendMessage: false, canSendHostilityLetter: true,
            HistoryEventDefOf.RequestedTrader);
        faction.lastTraderRequestTick = Find.TickManager.TicksGame;
        int arrive = Find.TickManager.TicksGame + RadioDiplomacy.ConsoleTraderArrivalTicks;
        GameComponent_PhobosRadioDiplomacy.Current?.Order(new RadioTraderOrder(faction, map, kind, arrive, 0, null, trader.LabelShort) { byWord = true, free = favour });
        string time = RadioDiplomacy.ConsoleTraderArrivalTicks.ToStringTicksToPeriod();
        string text = (favour
            ? "PhobosRadioFavour_CaravanAsked".Translate(colonist.LabelShort.Named("COLONIST"), trader.LabelShort.Named("TRADER"),
                faction.Name.Named("FACTION"), kind.label.Named("KIND"), time.Named("TIME"))
            : "PhobosRadioWoM_CaravanAsked".Translate(colonist.LabelShort.Named("COLONIST"), trader.LabelShort.Named("TRADER"),
                faction.Name.Named("FACTION"), kind.label.Named("KIND"), time.Named("TIME"), RadioDiplomacy.ConsoleTraderGoodwill.Named("GOODWILL"))).Resolve();
        Messages.Message(text, trader, MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.ask-caravan", colonist, "asked")) Seen.Note("radio.ask-caravan", colonist, faction.Name + ", " + kind.label, "asked");
    }
}

/// <summary>
/// A visiting healer (RN49): a visitor of a faction the radio does not reach, with Medicine 6 or more, asked by a colonist to stay by and
/// advise the colony's doctors. While they stay, the advice look finds them for a tend or an operation no colonist can help with, on another
/// faction's doctor's terms, in person. Not saved: a load forgets the asking [A], and the colony asks again.
/// <para>Cost: nothing until asked; then one dictionary read for the map in the advice look's search.</para>
/// </summary>
public static class RadioHealers
{
    private static readonly Dictionary<Map, Pawn> asked = new();

    public static void Clear() => asked.Clear();

    /// <summary>The healer asked on this map who is still there and able to help, or null.</summary>
    public static Pawn? On(Map map)
    {
        if (!asked.TryGetValue(map, out Pawn? healer)) return null;
        if (healer.Destroyed || healer.Dead || !healer.Spawned || healer.Map != map || !WordOfMouth.Friendly(healer.Faction))
        {
            asked.Remove(map);
            return null;
        }
        return healer;
    }

    /// <summary>The visitor's Medicine.</summary>
    public static int Level(Pawn healer) => SkillLifts.OwnLevel(healer, SkillDefOf.Medicine);

    /// <summary>Why this visitor cannot be asked now, or null.</summary>
    public static string? Refusal(Pawn healer, Map map)
    {
        if (On(map) == healer) return "PhobosRadioWoM_HealerAlready".Translate(healer.LabelShort.Named("HEALER")).Resolve();
        if (healer.Faction is not { } faction || FactionDoctors.TermsOf(faction) == FactionTerms.Refused)
            return "PhobosRadioWoM_HealerRefused".Translate(healer.LabelShort.Named("HEALER")).Resolve();
        return null;
    }

    /// <summary>The colonist has asked the visitor: they stay by the colony's doctors while they are here. From the talk in person.</summary>
    public static void Ask(Pawn colonist, Pawn healer)
    {
        if (healer.Map is not { } map || healer.Faction is not { } faction) return;
        if (Refusal(healer, map) is { } why)
        {
            Messages.Message(why, healer, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        asked[map] = healer;
        string text = "PhobosRadioWoM_HealerAsked".Translate(colonist.LabelShort.Named("COLONIST"), healer.LabelShort.Named("HEALER"),
            faction.Name.Named("FACTION"), Level(healer).Named("LEVEL")).Resolve();
        Messages.Message(text, healer, MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.FactionHelp, text);
        if (Seen.Wants("radio.visiting-healer", healer, "asked")) Seen.Note("radio.visiting-healer", healer, faction.Name, "asked");
    }
}

/// <summary>
/// A colonist walks to another faction's person to ask them something in person (RN48, RN49): what is asked is kept until they arrive. Not
/// saved [A]: a load in between forgets it, and the player asks again.
/// </summary>
public static class InPersonTalks
{
    private static readonly Dictionary<Pawn, Action> pending = new();

    public static void Clear() => pending.Clear();

    /// <summary>Sends the colonist to the other person, to do <paramref name="then"/> once there.</summary>
    public static void Start(Pawn colonist, Pawn other, Action then)
    {
        pending[colonist] = then;
        colonist.jobs.TryTakeOrderedJob(JobMaker.MakeJob(WordOfMouthDefOf.PhobosRadio_TalkInPerson, other), JobTag.Misc);
    }

    internal static void Arrived(Pawn colonist)
    {
        if (pending.Remove(colonist, out Action? then)) then();
    }
}

/// <summary>Walks to another faction's person, then asks what the colonist was sent to ask (<see cref="InPersonTalks"/>).</summary>
public class JobDriver_PhobosTalkInPerson : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        yield return new Toil { initAction = () => InPersonTalks.Arrived(pawn), defaultCompleteMode = ToilCompleteMode.Instant };
    }
}

/// <summary>The right-click order to ask a visiting healer to advise the colony's doctors (RN49). Says why not when it cannot be done.</summary>
public class FloatMenuOptionProvider_PhobosVisitingHealer : FloatMenuOptionProvider_PhobosColonistOrder
{
    // One colonist does the talking.
    protected override bool Multiselect => false;

    protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
    {
        if (!WordOfMouth.Visitor(clickedPawn) || clickedPawn.Map is not { } map || RadioHealers.Level(clickedPawn) < WorldRule.HealerSkill) return null!;
        if (!WordOfMouth.StandsIn(map, clickedPawn.Faction!)) return null!;
        NamedArgument name = clickedPawn.LabelShort.Named("HEALER");
        if (RadioHealers.Refusal(clickedPawn, map) is { } why) return new FloatMenuOption(why, null);
        Pawn colonist = context.FirstSelectedPawn;
        if (!colonist.CanReach(clickedPawn, PathEndMode.Touch, Danger.Deadly)) return new FloatMenuOption("PhobosRadioWoM_NoPath".Translate(clickedPawn.LabelShort.Named("NAME")), null);
        string label = "PhobosRadioWoM_HealerOption".Translate(name, RadioHealers.Level(clickedPawn).Named("LEVEL"));
        return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label,
            () => InPersonTalks.Start(colonist, clickedPawn, () => RadioHealers.Ask(colonist, clickedPawn))), colonist, clickedPawn);
    }
}

/// <summary>The right-click order to ask a trader to have another caravan sent (RN48). Says why not when it cannot be done.</summary>
public class FloatMenuOptionProvider_PhobosAskCaravan : FloatMenuOptionProvider_PhobosColonistOrder
{
    // One colonist does the talking.
    protected override bool Multiselect => false;

    protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
    {
        if (clickedPawn.TraderKind == null || !WordOfMouth.Visitor(clickedPawn) || clickedPawn.Map is not { } map || clickedPawn.Faction is not { } faction) return null!;
        if (!WordOfMouth.StandsIn(map, faction)) return null!;
        NamedArgument name = clickedPawn.LabelShort.Named("TRADER");
        List<TraderKindDef> kinds = RadioAskCaravan.Kinds(faction).ToList();
        if (kinds.Count == 0) return null!;
        if (RadioAskCaravan.Refusal(map, faction) is { } why) return new FloatMenuOption("PhobosRadioWoM_CaravanRefused".Translate(name, why.Named("WHY")), null);
        Pawn colonist = context.FirstSelectedPawn;
        if (!colonist.CanReach(clickedPawn, PathEndMode.Touch, Danger.Deadly)) return new FloatMenuOption("PhobosRadioWoM_NoPath".Translate(clickedPawn.LabelShort.Named("NAME")), null);
        string label = RadioFavours.Owed(faction) > 0 ? "PhobosRadioFavour_CaravanOption".Translate(name)
            : "PhobosRadioWoM_CaravanOption".Translate(name, RadioDiplomacy.ConsoleTraderGoodwill.Named("GOODWILL"));
        return new FloatMenuOption(label, () =>
        {
            var menu = kinds.Select(kind => new FloatMenuOption(kind.LabelCap,
                () => InPersonTalks.Start(colonist, clickedPawn, () => RadioAskCaravan.Ask(colonist, clickedPawn, kind)))).ToList();
            Find.WindowStack.Add(new FloatMenu(menu));
        });
    }
}

[DefOf]
public static class WordOfMouthDefOf
{
    public static JobDef PhobosRadio_TalkInPerson = null!;
    public static LetterDef PhobosRadio_RunnerRequest = null!;
    public static ThoughtDef PhobosRadio_PenFriendLetter = null!;
    /// <summary>Why a faction's goodwill rose: a colonist came to help them in person.</summary>
    public static HistoryEventDef PhobosRadio_HelpedInPerson = null!;

    static WordOfMouthDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(WordOfMouthDefOf));
}
