using Phobos.Framework.Knowledge;
using Phobos.Framework.WorldMap;
using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>
/// Guests and prisoners on the radio (Radio 0.123.0; docs/development/radio-life-on-the-air.md, RN31). A guest of the colony whose faction
/// talks and is in reach calls home from a station's desk in the evening: a little goodwill, and a better mood. A prisoner who gets hold of a
/// hand-held calls their people, only where physics allows it: their set must reach a home station of ours with a repeater, and that
/// repeater's chain a settlement of theirs. Then their people know where they are held, and it is a cause to come (<see cref="AttackReasonWorker_Prisoner"/>): no raid is made,
/// timed or sized here (Radio 0.616.0; docs/development/world/storyteller-timers.md, ST3; until then we queued one).
/// <para>Cost (the record's, stated before building): guests once a game day a home map, at the rules' hour: a walk over the map's pawns
/// for guests, the reach list (kept an hour), the nearest free desk. Prisoners once a game hour a home map, only with their setting on: a
/// walk over the prisoners; for one holding a set and not yet heard, one link sum to each repeater station's ends and, where one hears them,
/// a look-only relay search to each of their faction's nearest settlements (at most three), once per prisoner.</para>
/// </summary>
public static class RadioGuests
{
    /// <summary>When each faction's guests last called home (not saved [A]: a load may let one more call that day).</summary>
    private static readonly Dictionary<Faction, int> lastCall = new();
    /// <summary>The prisoners who have called their people, never twice. Saved.</summary>
    private static HashSet<Pawn> prisonersCalled = new();

    public static void Clear()
    {
        lastCall.Clear();
        prisonersCalled = new HashSet<Pawn>();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref prisonersCalled, "PhobosRadioPrisonersCalled", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            prisonersCalled ??= new HashSet<Pawn>();
            prisonersCalled.RemoveWhere(pawn => pawn == null);
        }
    }

    /// <summary>
    /// Somebody lives in another body now: what their people knew was of the old one, which nobody holds any more, so it is forgotten, and whoever is still a
    /// prisoner may call once from the new one. The same as the hourly look makes of an old body.
    /// </summary>
    internal static void Follow(PersonMove move) =>
        prisonersCalled.RemoveWhere(held => (held == move.To ? move.Displaced != PersonTable.Nobody : Persons.SettledOf(held) == move.Person) && Over(held));

    /// <summary>Once a game hour: guests at each home map's hour; prisoners on every home map, with their setting on.</summary>
    public static void Hourly()
    {
        var rules = RadioRulesDef.Current;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map) || RadioNet.For(map).Stations.Count == 0) continue;
            if (GenLocalDate.HourOfDay(map) == rules.guestCallHour) GuestsCallHome(map, rules);
            if (RadioMod.Settings.prisonerCalls) PrisonersLook(map, rules);
        }
        if (prisonersCalled.Count > 0) prisonersCalled.RemoveWhere(static pawn => (pawn.Dead || pawn.Destroyed || !pawn.IsPrisoner) && Over(pawn));
    }

    // ---- Guests ----

    /// <summary>Whether this pawn is a guest of the colony from another faction that talks on the radio, able to make a call now.</summary>
    public static bool GuestWhoMayCall(Pawn pawn) =>
        pawn.guest is { GuestStatus: GuestStatus.Guest } && pawn.HostFaction == Faction.OfPlayer && pawn.Faction is { IsPlayer: false } faction
        && FactionDoctors.Talks(faction) && RadioUsers.Able(pawn) && !pawn.Drafted;

    /// <summary>One guest of each faction in reach goes to a free desk and calls home. Returns how many went.</summary>
    public static int GuestsCallHome(Map map, RadioRulesDef rules)
    {
        int now = Find.TickManager.TicksGame;
        int went = 0;
        var net = RadioNet.For(map);
        foreach (Pawn guest in map.mapPawns.AllPawnsSpawned.ToList())
        {
            if (!GuestWhoMayCall(guest) || guest.Faction is not { } faction) continue;
            if (lastCall.TryGetValue(faction, out int at) && now - at < GenDate.TicksPerDay / 2) continue;
            if (guest.jobs?.curDriver is Work.JobDriver_PhobosGuestCall) continue;
            if (RadioDiplomacy.Reach(map, faction) is not { } link) continue;
            if (RadioAdvice.NearestDesk(guest, net) is not { } desk) continue;
            Job job = JobMaker.MakeJob(RadioGuestsDefOf.PhobosRadio_GuestCallHome, desk);
            job.count = rules.guestCallTicks;
            if (guest.jobs == null) continue;
            guest.jobs.StartJob(job, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false);
            if (guest.CurJob != job) continue;
            lastCall[faction] = now;
            went++;
            RadioLog.Add(RadioLogKind.Talk, "PhobosRadioGuest_Going".Translate(guest.LabelShort.Named("GUEST"), faction.Name.Named("FACTION"),
                link.Settlement.LabelCap.Named("SETTLEMENT")).Resolve());
        }
        return went;
    }

    /// <summary>The guest's call has ended: done in full, their faction's goodwill rises and the guest is glad of it.</summary>
    public static void GuestCallEnded(Pawn guest, bool done)
    {
        if (!done || guest.Faction is not { IsPlayer: false } faction) return;
        int goodwill = RadioRulesDef.Current.guestCallGoodwill;
        if (FactionDoctors.Talks(faction))
            faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: true, canSendHostilityLetter: false,
                reason: RadioGuestsDefOf.PhobosRadio_GuestCalledHome);
        guest.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioGuestsDefOf.PhobosRadio_CalledHome);
        RadioLog.Add(RadioLogKind.Talk, "PhobosRadioGuest_Called".Translate(guest.LabelShort.Named("GUEST"), faction.Name.Named("FACTION"),
            goodwill.Named("GOODWILL")).Resolve());
        if (Seen.Wants("radio.guest-call", guest)) Seen.Note("radio.guest-call", guest, faction.Name, null,
            new[] { new KeyValuePair<string, double>("goodwill", goodwill) });
    }

    // ---- Prisoners ----

    /// <summary>The hand-held this prisoner could use: one they wear or carry, else one left loose in their room; null for none.</summary>
    public static CompRadio? PrisonerSet(Pawn prisoner)
    {
        if (PawnHandhelds.First(prisoner) is { } own) return own;
        if (prisoner.GetRoom() is not { PsychologicallyOutdoors: false } room) return null;
        foreach (Thing thing in room.ContainedAndAdjacentThings)
        {
            if (thing.GetRoom() != room) continue;
            if (thing.TryGetComp<CompRadio>() is { Props.isStation: false } radio) return radio;
        }
        return null;
    }

    private static void PrisonersLook(Map map, RadioRulesDef rules)
    {
        foreach (Pawn prisoner in map.mapPawns.PrisonersOfColonySpawned.ToList())
        {
            if (prisonersCalled.Contains(prisoner) || prisoner.Faction is not { } faction || !faction.HostileTo(Faction.OfPlayer)) continue;
            if (!SettlementRadios.HasRadio(faction) || !RadioUsers.Able(prisoner, hear: false)) continue;
            if (!prisoner.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)) continue;
            if (PrisonerSet(prisoner) is not { } set) continue;
            TryCall(prisoner, set, faction, map, rules);
        }
    }

    /// <summary>
    /// The prisoner's call, if physics carries it: their set to a home station of ours with a repeater, then that repeater's chain to one of
    /// their faction's nearest settlements. Why it did not go, or null when it did (their people know).
    /// </summary>
    public static string? TryCall(Pawn prisoner, CompRadio set, Faction faction, Map map, RadioRulesDef rules)
    {
        // Their set is tried once, whatever comes of it: a prisoner's chance is the moment they get hold of a radio.
        prisonersCalled.Add(prisoner);
        var net = RadioNet.For(map);
        float metresPerCell = RadioMod.Settings.metresPerCell;
        var setEnd = RadioEndpoint.BuiltIn(set.parent, prisoner.Position, set);
        RelayNode? repeater = null;
        double best = double.NegativeInfinity;
        foreach (CompRadio station in net.Stations)
        {
            if (RadioUpgrades.Figure(station.parent, RadioUpgrades.Repeater, 0f) < 1f || !RadioFlare.Works(station.parent)) continue;
            foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, metresPerCell))
            {
                if (LinkBudgetService.Evaluate(map, setEnd, end, net.Noise, rules, metresPerCell) is not { } link || link.Outcome == LinkOutcome.NoContact) continue;
                if (link.MarginDb <= best) continue;
                best = link.MarginDb;
                repeater = new RelayNode(end, map.Tile, map.Parent.LabelCap, station.parent, Repeater: true, SiteMetres: RelayNode.SiteOf(map.Tile));
            }
        }
        if (repeater == null) return "no repeater of ours hears their set";
        List<RelayNode> relays = RelayNodes.All().ToList();
        foreach (Settlement settlement in Find.WorldObjects.Settlements.Where(s => s.Faction == faction)
            .OrderBy(s => WorldPlaces.TilesApart(s.Tile, map.Tile)).Take(3))
        {
            if (SpacePath.GroundTilesApart(map.Tile, settlement.Tile, rules) > rules.factionSearchTiles) break;
            if (FactionDoctors.EndOf(settlement) is not { } end) continue;
            if (RelayNodes.OnwardMargin(repeater, new[] { end }, relays, rules.maxRelayHops, rules) is not { } margin
                || rules.MarginBands.Classify(margin) == LinkOutcome.NoContact) continue;
            Heard(prisoner, faction, settlement, map);
            return null;
        }
        return "the repeater's chain reaches no settlement of theirs";
    }

    /// <summary>
    /// Their people know from now on where the prisoner is held (Radio 0.616.0). It is a cause for a raid or a plan of theirs while the prisoner is held; when one comes, and
    /// whether, is the storyteller's. Only a colonist listening hears the call, and then the player is told.
    /// </summary>
    private static void Heard(Pawn prisoner, Faction faction, Settlement settlement, Map map)
    {
        GameComponent_PhobosKnowledge? kit = GameComponent_PhobosKnowledge.Current;
        kit?.Note(Known.Of(faction), Known.Of(prisoner), RadioGuestsDefOf.PhobosRadio_WayPrisonerCalled, Find.TickManager.TicksGame);
        if (RadioWatch.Of(map, fresh: true).FirstListener is { } listener)
        {
            RadioLog.Add(RadioLogKind.Urgent, "PhobosRadioPrisoner_Overheard".Translate(listener.LabelShort.Named("LISTENER"), prisoner.LabelShort.Named("PRISONER"),
                faction.Name.Named("FACTION")).Resolve());
            Find.LetterStack.ReceiveLetter("PhobosRadioPrisoner_Label".Translate(prisoner.LabelShort.Named("PRISONER")),
                "PhobosRadioPrisoner_Text".Translate(listener.LabelShort.Named("LISTENER"), prisoner.LabelShort.Named("PRISONER"), faction.Name.Named("FACTION"),
                    settlement.LabelCap.Named("SETTLEMENT")),
                LetterDefOf.NegativeEvent, new LookTargets(prisoner), faction);
        }
        if (Seen.Wants("radio.prisoner-call", prisoner))
            Seen.Note("radio.prisoner-call", prisoner, faction.Name + " from " + settlement.LabelCap, null,
                new[] { new KeyValuePair<string, double>("known", kit != null && kit.Knows(Known.Of(faction), Known.Of(prisoner), RadioGuestsDefOf.PhobosRadio_WayPrisonerCalled) ? 1 : 0) });
    }

    /// <summary>No longer a prisoner: their people have nobody to come for. Always true, so it can stand in a removal's test.</summary>
    private static bool Over(Pawn prisoner)
    {
        GameComponent_PhobosKnowledge.Current?.Forget(Known.Of(prisoner), RadioGuestsDefOf.PhobosRadio_WayPrisonerCalled);
        return true;
    }

    /// <summary>Dev action: the selected prisoner calls now, with their set (or one given to them); why not, or null.</summary>
    public static string? PrisonerCallNow(Pawn prisoner)
    {
        if (!prisoner.IsPrisonerOfColony || !prisoner.Spawned) return "not a prisoner of the colony on a map";
        if (prisoner.Faction is not { } faction || !faction.HostileTo(Faction.OfPlayer)) return "their faction is not hostile";
        if (PrisonerSet(prisoner) is not { } set) return "no hand-held on them or loose in their room";
        prisonersCalled.Remove(prisoner);
        return TryCall(prisoner, set, faction, prisoner.Map, RadioRulesDef.Current);
    }
}

[DefOf]
public static class RadioGuestsDefOf
{
    public static JobDef PhobosRadio_GuestCallHome = null!;
    public static ThoughtDef PhobosRadio_CalledHome = null!;
    public static HistoryEventDef PhobosRadio_GuestCalledHome = null!;
    /// <summary>One of theirs, a prisoner of the colony's, called them (Radio 0.616.0).</summary>
    public static PhobosWayOfLearningDef PhobosRadio_WayPrisonerCalled = null!;

    static RadioGuestsDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioGuestsDefOf));
}
