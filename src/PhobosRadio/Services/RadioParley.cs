using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>
/// Calls to hostile factions (Radio 0.138.0; docs/development/radio-hf-planet.md, HP4, the owner's card of 2 Dec 2026, "Call hostile factions"):
/// ask for peace, pay raiders on the map to go home, or, with its own setting, dare them to attack. Silver is paid only when they agree, by pod
/// from near a powered orbital trade beacon as the game's own trades are. Peace is the game's: their goodwill comes up to nought, and it can
/// fall again. Raiders paid off leave as the game's do. A faction that is everyone's enemy for good makes no peace, but takes silver to leave.
/// <para>Cost: nothing on its own. A hostile faction's reach is searched when a call menu opens, and kept as any other's is.</para>
/// </summary>
public static class RadioParley
{
    static Dictionary<Faction, int> nextPeace = new();
    static Dictionary<Faction, int> nextPayoff = new();
    static Dictionary<Faction, int> nextDare = new();
    static List<Faction>? peaceKeys, payoffKeys, dareKeys;
    static List<int>? peaceValues, payoffValues, dareValues;

    public static void Clear()
    {
        nextPeace = new Dictionary<Faction, int>();
        nextPayoff = new Dictionary<Faction, int>();
        nextDare = new Dictionary<Faction, int>();
    }

    /// <summary>Saved: when each faction may next be asked for each thing.</summary>
    public static void ExposeData()
    {
        Scribe_Collections.Look(ref nextPeace, "PhobosRadio_NextPeace", LookMode.Reference, LookMode.Value, ref peaceKeys, ref peaceValues);
        Scribe_Collections.Look(ref nextPayoff, "PhobosRadio_NextPayoff", LookMode.Reference, LookMode.Value, ref payoffKeys, ref payoffValues);
        Scribe_Collections.Look(ref nextDare, "PhobosRadio_NextDare", LookMode.Reference, LookMode.Value, ref dareKeys, ref dareValues);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        (nextPeace ??= new Dictionary<Faction, int>()).RemoveAll(entry => entry.Key == null);
        (nextPayoff ??= new Dictionary<Faction, int>()).RemoveAll(entry => entry.Key == null);
        (nextDare ??= new Dictionary<Faction, int>()).RemoveAll(entry => entry.Key == null);
    }

    /// <summary>Whether a hostile faction can be called at all: the setting on, and one that keeps a radio and can be talked to.</summary>
    public static bool Answers(Faction faction) =>
        RadioMod.Settings.callHostiles && !faction.IsPlayer && !faction.Hidden && !faction.defeated && !faction.temporary
        && SettlementRadios.HasRadio(faction) && FactionDoctors.StandingOf(faction) == FactionStanding.Hostile;

    /// <summary>The chance they agree, for this negotiator.</summary>
    public static float Chance(Pawn negotiator)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        return (float)ParleyRule.Chance(negotiator.GetStatValue(StatDefOf.NegotiationAbility), rules.parleyBaseChance, rules.parleyChancePerNegotiation);
    }

    // ---- Peace ----

    public static int PeacePrice(Faction faction) =>
        ParleyRule.Price(-faction.PlayerGoodwill, RadioRulesDef.Current.peaceSilverPerGoodwill, RadioRulesDef.Current.peaceLeastSilver);

    /// <summary>Why peace cannot be asked for now, in the player's words, or null.</summary>
    public static string? PeaceRefusal(Map map, Faction faction)
    {
        if (!faction.CanChangeGoodwillFor(Faction.OfPlayer, 1)) return "PhobosRadioParley_NeverPeace".Translate(faction.Name.Named("FACTION")).Resolve();
        if (DaredRaidComing(faction)) return "PhobosRadioParley_OnTheirWay".Translate().Resolve();
        return Wait(nextPeace, faction) ?? Silver(map, PeacePrice(faction));
    }

    /// <summary>Asks for peace: their answer, the silver paid if it is yes.</summary>
    public static string AskPeace(Pawn negotiator, Map map, Faction faction, FactionDoctorLink link)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        if (PeaceRefusal(map, faction) is { } refused) return refused;
        int price = PeacePrice(faction);
        RadioDiplomacy.Called(negotiator, faction, link, "peace");
        if (RadioDiplomacy.Misheard(link)) return "PhobosRadioParley_Misheard".Translate(faction.Name.Named("FACTION")).Resolve();
        nextPeace[faction] = Find.TickManager.TicksGame + Mathf.RoundToInt(rules.parleyWaitDays * GenDate.TicksPerDay);
        if (!Rand.Chance(Chance(negotiator))) return Refused(negotiator, faction, "peace refused");
        // Each step of goodwill is the game's own, with its pull toward the faction's natural level; a few make sure it comes up to nought.
        for (int tries = 0; tries < 4 && faction.HostileTo(Faction.OfPlayer); tries++)
            faction.TryAffectGoodwillWith(Faction.OfPlayer, Mathf.Max(1, -faction.PlayerGoodwill), canSendMessage: false, canSendHostilityLetter: true,
                RadioParleyDefOf.PhobosRadio_PeaceByRadio);
        if (faction.HostileTo(Faction.OfPlayer)) return "PhobosRadioParley_StillHostile".Translate(faction.Name.Named("FACTION")).Resolve();
        TradeUtility.LaunchSilver(map, price);
        return Agreed(negotiator, faction, "PhobosRadioParley_Peace", price, "peace");
    }

    // ---- Paying raiders to leave ----

    /// <summary>Their raiders on this map who can walk away: up, free, and theirs.</summary>
    public static List<Pawn> Raiders(Map map, Faction faction) =>
        map.mapPawns.SpawnedPawnsInFaction(faction).Where(pawn => !pawn.Downed && !pawn.Dead && !pawn.IsPrisoner && pawn.GetLord() is { } lord
            && lord.LordJob is not LordJob_ExitMapBest).ToList();

    public static int PayoffPrice(List<Pawn> raiders) =>
        ParleyRule.Price(raiders.Sum(pawn => pawn.kindDef?.combatPower ?? 0f), RadioRulesDef.Current.payoffSilverPerPoint, RadioRulesDef.Current.payoffLeastSilver);

    /// <summary>Why they cannot be paid to leave now, or null.</summary>
    public static string? PayoffRefusal(Map map, Faction faction, List<Pawn> raiders)
    {
        if (raiders.Count == 0) return "PhobosRadioParley_NobodyHere".Translate().Resolve();
        return Wait(nextPayoff, faction) ?? Silver(map, PayoffPrice(raiders));
    }

    /// <summary>Offers them silver to go home: their answer. They leave by the nearest way out, and fight back if they are shot at.</summary>
    public static string PayOff(Pawn negotiator, Map map, Faction faction, FactionDoctorLink link)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        // Asked for again: the fight goes on until the window is open, and some may have fallen since the menu was drawn.
        List<Pawn> raiders = Raiders(map, faction);
        if (PayoffRefusal(map, faction, raiders) is { } refused) return refused;
        int price = PayoffPrice(raiders);
        RadioDiplomacy.Called(negotiator, faction, link, "payoff");
        if (RadioDiplomacy.Misheard(link)) return "PhobosRadioParley_Misheard".Translate(faction.Name.Named("FACTION")).Resolve();
        nextPayoff[faction] = Find.TickManager.TicksGame + Mathf.RoundToInt(rules.payoffWaitHours * GenDate.TicksPerHour);
        if (!Rand.Chance(Chance(negotiator))) return Refused(negotiator, faction, "payoff refused");
        TradeUtility.LaunchSilver(map, price);
        foreach (Pawn pawn in raiders)
        {
            pawn.GetLord()?.Notify_PawnLost(pawn, PawnLostCondition.ForcedToJoinOtherLord);
            pawn.jobs?.StopAll();
        }
        LordMaker.MakeNewLord(faction, new LordJob_ExitMapBest(LocomotionUrgency.Jog, canDig: false, canDefendSelf: true), map, raiders);
        return Agreed(negotiator, faction, "PhobosRadioParley_Leaving", price, "payoff");
    }

    // ---- Daring them ----

    /// <summary>Whether daring them is offered at all: its own setting, off until turned on.</summary>
    public static bool DareOn => RadioMod.Settings.dareHostiles;

    /// <summary>Whether a raid they were dared to make is still to come. Peace waits for it: the game gives a raid whose faction is no longer hostile
    /// to another faction instead.</summary>
    static bool DaredRaidComing(Faction faction)
    {
        if (Wait(nextDare, faction) == null) return false;
        foreach (QueuedIncident queued in Find.Storyteller.incidentQueue)
            if (queued.FiringIncident is { } incident && incident.def == IncidentDefOf.RaidEnemy && incident.parms?.faction == faction) return true;
        return false;
    }

    public static string? DareRefusal(Faction faction)
    {
        if (!Find.Storyteller.difficulty.allowBigThreats) return "PhobosRadioParley_NoRaids".Translate().Resolve();
        return Wait(nextDare, faction);
    }

    /// <summary>Dares them to attack: a raid of theirs, of the strength the colony would meet now, within the rules' hours.</summary>
    public static string Dare(Pawn negotiator, Map map, Faction faction, FactionDoctorLink link)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        RadioDiplomacy.Called(negotiator, faction, link, "dare");
        nextDare[faction] = Find.TickManager.TicksGame + Mathf.RoundToInt(rules.parleyWaitDays * GenDate.TicksPerDay);
        int hours = rules.dareHours.RandomInRange;
        IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, map);
        parms.faction = faction;
        parms.forced = true;
        Find.Storyteller.incidentQueue.Add(IncidentDefOf.RaidEnemy, Find.TickManager.TicksGame + hours * GenDate.TicksPerHour, parms, GenDate.TicksPerDay);
        negotiator.skills?.Learn(SkillDefOf.Social, rules.radioCheckInSocialXp);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioParley_LogDare".Translate(negotiator.LabelShort.Named("COLONIST"), faction.Name.Named("FACTION")).Resolve());
        Note(negotiator, faction, "dare");
        return "PhobosRadioParley_Dared".Translate(faction.Name.Named("FACTION"), rules.dareHours.max.Named("HOURS")).Resolve();
    }

    // ---- The pieces ----

    static string? Wait(Dictionary<Faction, int> next, Faction faction)
    {
        int wait = next.TryGetValue(faction, out int tick) ? tick - Find.TickManager.TicksGame : 0;
        return wait > 0 ? "WaitTime".Translate(wait.ToStringTicksToPeriod()).Resolve() : null;
    }

    /// <summary>Why a home cannot pay this now, as anything paid for by radio is, or null.</summary>
    internal static string? Silver(Map map, int price) =>
        TradeUtility.ColonyHasEnoughSilver(map, price) ? null : "PhobosRadioParley_NotEnoughSilver".Translate(price.Named("SILVER")).Resolve();

    static string Refused(Pawn negotiator, Faction faction, string what)
    {
        negotiator.skills?.Learn(SkillDefOf.Social, RadioRulesDef.Current.radioCheckInSocialXp);
        Note(negotiator, faction, what);
        return "PhobosRadioParley_Refused".Translate(faction.Name.Named("FACTION")).Resolve();
    }

    static string Agreed(Pawn negotiator, Faction faction, string key, int price, string what)
    {
        negotiator.skills?.Learn(SkillDefOf.Social, 2f * RadioRulesDef.Current.radioCheckInSocialXp);
        string text = key.Translate(faction.Name.Named("FACTION"), price.Named("SILVER")).Resolve();
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        Note(negotiator, faction, what);
        return text;
    }

    static void Note(Pawn negotiator, Faction faction, string what)
    {
        if (Seen.Wants("radio.parley", negotiator, what)) Seen.Note("radio.parley", negotiator, faction.Name, what);
    }
}

[DefOf]
public static class RadioParleyDefOf
{
    public static HistoryEventDef PhobosRadio_PeaceByRadio = null!;

    static RadioParleyDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioParleyDefOf));
}
