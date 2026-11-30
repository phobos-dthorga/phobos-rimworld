using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The regional net (Radio 0.121.0; docs/development/radio-life-on-the-air.md, RN25): our station as a hub between two neighbours who cannot
/// hear each other. Now and then one of them asks our station to pass traffic on to the other; a colonist good with people spends half an
/// hour on it, and both factions think better of us, and of each other.
/// <para>It is a neighbour's call with a second faction (<see cref="RadioNeighbours.Accept"/>): the same letter, the same standing order
/// (answer neighbours), the same job and its channel, and the same setting (neighbours' calls). Only who asks, who is asked for and what
/// is earned differ.</para>
/// <para>Cost (the record's, stated before building): one chance roll a game hour. On a hit, for one home map with a station: the reach list
/// (<see cref="RadioDiplomacy.InReach"/>, kept an hour), then one world link sum for each pair of the first
/// <see cref="RadioRulesDef.regionalSettlementsLooked"/> settlements (28 for eight), and one look over the colonists for the best at Social.
/// Nothing is saved here; an accepted call is saved with the neighbours' calls.</para>
/// </summary>
public static class RadioRegionalNet
{
    /// <summary>The kinds of traffic passed on, by text key (flavour, agent-authored): a call for help, a trade request, news.</summary>
    private static readonly string[] WhatKeys = { "PhobosRadioRegional_WhatHelp", "PhobosRadioRegional_WhatTrade", "PhobosRadioRegional_WhatNews" };

    /// <summary>Once a game hour: by chance (the rules' days on average), a neighbour asks us to pass traffic on.</summary>
    public static void Hourly()
    {
        var rules = RadioRulesDef.Current;
        if (!RadioNeighbours.On || rules.regionalMtbDays <= 0f || !Rand.MTBEventOccurs(rules.regionalMtbDays, GenDate.TicksPerDay, GenDate.TicksPerHour)) return;
        TryRelay(forced: false);
    }

    /// <summary>A pair of settlements in our reach, of two factions not hostile to each other, that do not hear each other.</summary>
    public readonly record struct Pair(FactionDoctorLink From, FactionDoctorLink To);

    /// <summary>
    /// The pairs this map's stations could pass traffic between now: of the settlements in reach (one a faction, the first the rules' count),
    /// each two of different factions not hostile to each other whose own kits have no contact between them.
    /// </summary>
    public static List<Pair> PairsFor(Map map, RadioRulesDef rules)
    {
        var pairs = new List<Pair>();
        List<FactionDoctorLink> links = RadioDiplomacy.InReach(map).Take(System.Math.Max(2, rules.regionalSettlementsLooked)).ToList();
        for (int i = 0; i < links.Count; i++)
        {
            for (int j = i + 1; j < links.Count; j++)
            {
                FactionDoctorLink a = links[i], b = links[j];
                if (a.Faction == b.Faction || a.Faction.HostileTo(b.Faction)) continue;
                if (FactionDoctors.EndOf(a.Settlement) is not { } endA || FactionDoctors.EndOf(b.Settlement) is not { } endB) continue;
                // Their own kits, settlement to settlement, as any two ends between tiles: a contact means they need no hub.
                if (LinkBudgetService.EvaluateWorld(endA, endB, rules) is { InTouch: true }) continue;
                pairs.Add(Rand.Bool ? new Pair(a, b) : new Pair(b, a));
            }
        }
        return pairs;
    }

    /// <summary>
    /// A neighbour asks now, if one can: a home map whose stations reach two neighbours who cannot hear each other, a colonist free to take
    /// it, and someone listening. False when nobody could be asked.
    /// </summary>
    public static bool TryRelay(bool forced)
    {
        var rules = RadioRulesDef.Current;
        foreach (Map map in Find.Maps.Where(m => m.IsPlayerHome && RadioNet.For(m).Stations.Count > 0).InRandomOrder())
        {
            List<Pair> pairs = PairsFor(map, rules);
            if (pairs.Count == 0) continue;
            Pawn? best = BestAtSocial(map);
            if (best == null) continue;
            Pair pair = pairs.RandomElement();
            string what = WhatKeys.RandomElement().Translate(pair.To.Faction.Name.Named("TO")).Resolve();
            // Every call needs a listener (RN4); one nobody hears is missed and logged, and not tried again.
            if (RadioWatch.Hear(map, pair.From.Faction.Name, what, "regional") is not { } listener)
            {
                if (forced) Messages.Message("PhobosRadioWatch_NobodyHeard".Translate(pair.From.Faction.Name.Named("CALLER")).Resolve(),
                    MessageTypeDefOf.RejectInput, historical: false);
                return false;
            }
            if (RadioStandingOrders.AnswersNeighbours(map) && RadioNeighbours.Free(best) && FactionDoctors.Talks(pair.From.Faction)
                && FactionDoctors.Talks(pair.To.Faction))
            {
                RadioNeighbours.Accept(pair.From.Faction, pair.From.Settlement, best, SkillDefOf.Social, pair.To.Faction);
                if (RadioNeighbours.CallOf(best) != null) RadioStandingOrders.AnsweredNeighbour(listener, best, pair.From.Faction);
                return true;
            }
            var letter = (ChoiceLetter_PhobosNeighbourCall)LetterMaker.MakeLetter(RadioNeighbourDefOf.PhobosRadio_NeighbourCall);
            letter.SetRelay(pair.From.Faction, pair.From.Settlement, best, pair.To.Faction, pair.To.Settlement, what,
                Find.TickManager.TicksGame + rules.neighbourExpiryTicks);
            Find.LetterStack.ReceiveLetter(letter);
            return true;
        }
        if (forced) Messages.Message("PhobosRadioRegional_NonePossible".Translate().Resolve(), MessageTypeDefOf.RejectInput, historical: false);
        return false;
    }

    /// <summary>The colonist best at Social who is free to take a call, or null.</summary>
    private static Pawn? BestAtSocial(Map map)
    {
        Pawn? best = null;
        int bestLevel = -1;
        foreach (Pawn colonist in map.mapPawns.FreeColonistsSpawned)
        {
            if (!RadioNeighbours.Free(colonist) || colonist.skills?.GetSkill(SkillDefOf.Social) is not { TotallyDisabled: false } record) continue;
            if (record.Level <= bestLevel) continue;
            best = colonist;
            bestLevel = record.Level;
        }
        return best;
    }

    /// <summary>
    /// The call passed on in full: goodwill with each faction, and between the two (the hub brings them closer, where the game lets their
    /// goodwill move). From <see cref="RadioNeighbours.Ended"/>.
    /// </summary>
    public static void Done(Pawn colonist, Faction from, Faction to)
    {
        var rules = RadioRulesDef.Current;
        int goodwill = rules.regionalGoodwill;
        foreach (Faction faction in new[] { from, to })
        {
            if (!FactionDoctors.Talks(faction)) continue;
            faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: true, canSendHostilityLetter: false,
                reason: RadioNeighbourDefOf.PhobosRadio_HelpedByRadio);
        }
        bool closer = rules.regionalBetweenGoodwill > 0 && from.CanChangeGoodwillFor(to, rules.regionalBetweenGoodwill)
            && from.TryAffectGoodwillWith(to, rules.regionalBetweenGoodwill, canSendMessage: false, canSendHostilityLetter: false);
        RadioLog.Add(RadioLogKind.Neighbour, (closer ? "PhobosRadioRegional_DoneCloser" : "PhobosRadioRegional_Done").Translate(
            colonist.LabelShort.Named("COLONIST"), from.Name.Named("FROM"), to.Name.Named("TO"), goodwill.Named("GOODWILL")).Resolve());
        if (Seen.Wants("radio.regional-net", colonist, closer ? "closer" : "goodwill"))
            Seen.Note("radio.regional-net", colonist, from.Name + " to " + to.Name, closer ? "closer" : "goodwill",
                new[] { new KeyValuePair<string, double>("goodwill", goodwill) });
    }
}
