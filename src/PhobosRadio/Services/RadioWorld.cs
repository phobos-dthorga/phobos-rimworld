using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

// Life on the air, slice 4: the world answers (Radio 0.80.0; docs/development/radio-life-on-the-air.md, RN11, RN12, RN14 and the owner's
// word-of-mouth direction of 29 Nov 2026, RN44 and RN45). News from the game's own world, told at the evening gossip hour by radio and by
// visiting groups in person; broadcast evenings; and the memorial net for a silent key. Figures are WorldRule's, authored [A].

/// <summary>One piece of news: a key so it is told once, and its words.</summary>
public sealed record RadioNewsItem(string Key, string Text);

/// <summary>
/// News from the game's own world (RN11, RN44): a settlement gone, a faction's new leader (both found by comparing with the last look), a
/// quest on offer, another faction's caravan on the road nearby, and an everyday line when nothing else is new.
/// <para>Cost: nothing each tick. A look walks the world's settlements and factions once, and the quests and caravans until one is found; it
/// runs only when news is wanted (a gossip hour, a visiting group), a few times a day. Nothing is saved: after a load the first look finds
/// no change.</para>
/// </summary>
public static class RadioWorldNews
{
    private static readonly Dictionary<Faction, int> settlements = new();
    private static readonly Dictionary<Faction, Pawn?> leaders = new();
    private static readonly List<(RadioNewsItem item, int tick)> changes = new();
    private static readonly Dictionary<string, int> told = new();
    private static bool primed;

    public static void Clear()
    {
        settlements.Clear();
        leaders.Clear();
        changes.Clear();
        told.Clear();
        primed = false;
    }

    /// <summary>
    /// Up to <paramref name="max"/> pieces of news not told in the last two days, newest change first, then a quest on offer and a caravan
    /// near <paramref name="near"/>; each is marked told.
    /// </summary>
    public static List<RadioNewsItem> Fresh(PlanetTile near, int max)
    {
        int now = Find.TickManager.TicksGame;
        Refresh(now);
        var found = new List<RadioNewsItem>();
        foreach ((RadioNewsItem item, int _) in Enumerable.Reverse(changes)) Consider(item, found, max, now);
        if (found.Count < max && Quest() is { } quest) Consider(quest, found, max, now);
        if (found.Count < max && near.Valid && CaravanNear(near) is { } caravan) Consider(caravan, found, max, now);
        return found;
    }

    /// <summary>A line of everyday news, when there is nothing else (agent-authored, in RadioNewsLinesDef).</summary>
    public static RadioNewsItem Everyday()
    {
        List<string> lines = RadioWorldDefOf.PhobosRadio_EverydayNews.lines;
        string text = lines.Count == 0 ? "" : lines.RandomElement();
        return new RadioNewsItem("everyday", text);
    }

    /// <summary>A hostile faction's settlement within the warning distance of <paramref name="near"/>, as news (RN45), or null.</summary>
    public static RadioNewsItem? HostileNear(PlanetTile near)
    {
        if (!near.Valid) return null;
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
        {
            if (settlement.Faction is not { } faction || !faction.HostileTo(Faction.OfPlayer)) continue;
            if (WorldPlaces.TilesApart(near, settlement.Tile) > WorldRule.WarnTiles) continue;
            return new RadioNewsItem("hostile:" + settlement.ID, "PhobosRadioWorld_NewsHostileNear".Translate(faction.Name.Named("FACTION"),
                settlement.LabelCap.Named("SETTLEMENT")).Resolve());
        }
        return null;
    }

    /// <summary>Marks an item told, so it is not told again for two days; false when it was told too recently.</summary>
    public static bool Tell(RadioNewsItem item)
    {
        int now = Find.TickManager.TicksGame;
        if (item.Key != "everyday" && !WorldRule.MayTell(told.TryGetValue(item.Key, out int last) ? last : -1, now)) return false;
        told[item.Key] = now;
        return true;
    }

    private static void Consider(RadioNewsItem item, List<RadioNewsItem> found, int max, int now)
    {
        if (found.Count >= max || found.Any(f => f.Key == item.Key)) return;
        if (!WorldRule.MayTell(told.TryGetValue(item.Key, out int last) ? last : -1, now)) return;
        told[item.Key] = now;
        found.Add(item);
    }

    private static void Refresh(int now)
    {
        var counts = new Dictionary<Faction, int>();
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
            if (settlement.Faction is { IsPlayer: false } owner) counts[owner] = counts.TryGetValue(owner, out int n) ? n + 1 : 1;
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
        {
            if (faction.IsPlayer || faction.Hidden) continue;
            int count = counts.TryGetValue(faction, out int c) ? c : 0;
            if (primed && settlements.TryGetValue(faction, out int before) && count < before)
                changes.Add((new RadioNewsItem($"lost:{faction.loadID}:{count}", "PhobosRadioWorld_NewsSettlementLost".Translate(
                    faction.Name.Named("FACTION")).Resolve()), now));
            settlements[faction] = count;
            if (primed && leaders.TryGetValue(faction, out Pawn? was) && was != null && faction.leader is { } leader && !Persons.Same(leader, was))
                changes.Add((new RadioNewsItem($"leader:{faction.loadID}:{Persons.Of(leader)}", "PhobosRadioWorld_NewsLeader".Translate(
                    faction.Name.Named("FACTION"), leader.LabelShort.Named("LEADER")).Resolve()), now));
            leaders[faction] = faction.leader;
        }
        primed = true;
        changes.RemoveAll(change => now - change.tick > WorldRule.NewsKeepTicks);
    }

    private static RadioNewsItem? Quest()
    {
        foreach (Quest quest in Find.QuestManager.QuestsListForReading)
        {
            if (quest.State != QuestState.NotYetAccepted || quest.hidden) continue;
            return new RadioNewsItem("quest:" + quest.id, "PhobosRadioWorld_NewsQuest".Translate(quest.name.Named("QUEST")).Resolve());
        }
        return null;
    }

    private static RadioNewsItem? CaravanNear(PlanetTile near)
    {
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan.Faction is not { IsPlayer: false } faction || faction.HostileTo(Faction.OfPlayer)) continue;
            if (WorldPlaces.TilesApart(near, caravan.Tile) > WorldRule.NearTiles) continue;
            return new RadioNewsItem("caravan:" + caravan.ID, "PhobosRadioWorld_NewsCaravan".Translate(faction.Name.Named("FACTION")).Resolve());
        }
        return null;
    }
}

/// <summary>
/// The gossip hour (RN11): at the evening's hour, on each home map with a working station and a faction in reach, the air opens for an hour
/// with the day's news; colonists on recreation listen at a station or on a hand-held, and each faction in reach gains a little goodwill,
/// once a quadrum. The memorial net (RN14) is held at the same hour.
/// <para>Cost: one look per home map per game hour from the hourly hub; the news and the reach (kept an hour) once, at the opening.</para>
/// </summary>
public static class RadioGossipHour
{
    private static readonly Dictionary<Map, int> openUntil = new();
    private static Dictionary<Faction, int> goodwillQuadrum = new();
    private static List<Faction>? goodwillKeys;
    private static List<int>? goodwillValues;

    public static void Clear()
    {
        openUntil.Clear();
        goodwillQuadrum = new Dictionary<Faction, int>();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref goodwillQuadrum, "PhobosRadioGossipGoodwill", LookMode.Reference, LookMode.Value, ref goodwillKeys, ref goodwillValues);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            goodwillQuadrum ??= new Dictionary<Faction, int>();
            goodwillQuadrum.RemoveAll(pair => pair.Key == null);
        }
    }

    /// <summary>Whether the gossip hour is on the air on this map now.</summary>
    public static bool Open(Map map) => openUntil.TryGetValue(map, out int until) && Find.TickManager.TicksGame < until;

    /// <summary>Whether a map has a station working now.</summary>
    public static bool HasWorkingStation(Map map) => RadioNet.For(map).Stations.Any(station => RadioFlare.Works(station.parent));

    /// <summary>Once a game hour: at the gossip hour, on each home map, the memorial net and the gossip hour itself.</summary>
    public static void Hourly()
    {
        if (!RadioAir.Live) return;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map) || GenLocalDate.HourOfDay(map) != WorldRule.GossipHour || !HasWorkingStation(map)) continue;
            RadioSilentKey.Memorial(map);
            OpenOn(map);
        }
    }

    /// <summary>Opens the gossip hour on a map now, when a faction is in reach (also the dev action's).</summary>
    public static bool OpenOn(Map map)
    {
        IReadOnlyList<FactionDoctorLink> inReach = RadioDiplomacy.InReach(map);
        if (inReach.Count == 0) return false;
        openUntil[map] = Find.TickManager.TicksGame + WorldRule.GossipTicks;
        List<Faction> factions = inReach.Select(link => link.Faction).Distinct().ToList();
        string names = string.Join(", ", factions.Select(f => f.Name));
        List<RadioNewsItem> news = RadioWorldNews.Fresh(map.Tile, WorldRule.GossipItems);
        if (news.Count == 0) news.Add(RadioWorldNews.Everyday());
        RadioLog.Add(RadioLogKind.World, "PhobosRadioWorld_GossipOpened".Translate(names.Named("FACTIONS")).Resolve());
        foreach (RadioNewsItem item in news)
            if (item.Text.Length > 0) RadioLog.Add(RadioLogKind.World, "PhobosRadioWorld_NewsLine".Translate(item.Text.Named("NEWS")).Resolve());
        Messages.Message("PhobosRadioWorld_GossipMessage".Translate(names.Named("FACTIONS")).Resolve(), MessageTypeDefOf.NeutralEvent, historical: false);
        int quadrum = (int)(Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum);
        foreach (Faction faction in factions)
        {
            if (goodwillQuadrum.TryGetValue(faction, out int last) && last == quadrum) continue;
            goodwillQuadrum[faction] = quadrum;
            faction.TryAffectGoodwillWith(Faction.OfPlayer, 1, canSendMessage: false, canSendHostilityLetter: false,
                reason: RadioWorldDefOf.PhobosRadio_GossipHourGoodwill);
        }
        if (Seen.Wants("radio.gossip-hour")) Seen.Note("radio.gossip-hour", null, names + ", " + news.Count + " items");
        return true;
    }
}

/// <summary>
/// Broadcast evenings (RN12): one colonist a day per map goes on the air for the colony from a station's desk; colonists with a hand-held in
/// touch may listen as recreation, and those in a caravan the stations reach are glad to have heard it when it ends.
/// <para>Cost: the recreation picks read two small tables; the caravans are walked once when a broadcast ends.</para>
/// </summary>
public static class RadioBroadcast
{
    private static readonly Dictionary<Map, Pawn> live = new();
    private static readonly Dictionary<Map, int> lastDay = new();

    public static void Clear()
    {
        live.Clear();
        lastDay.Clear();
    }

    /// <summary>Who is broadcasting on this map now, or null: from the map, or (Radio 0.141.0) from elsewhere through a station on it.</summary>
    public static Pawn? Live(Map map) => live.TryGetValue(map, out Pawn? on) && on.Spawned && !on.Dead
        && (on.Map == map || RadioCallsOnTheGo.Of(on) is BroadcastOnTheGo { carrier: { } station } && station.MapHeld == map) ? on : null;

    /// <summary>Whether this map has had its broadcast today.</summary>
    public static bool DoneToday(Map map) => lastDay.TryGetValue(map, out int day) && day == GenDate.DaysPassed;

    /// <summary>The broadcaster's voice: their better skill of Artistic and Social.</summary>
    public static int Voice(Pawn pawn) =>
        System.Math.Max(pawn.skills?.GetSkill(SkillDefOf.Artistic)?.Level ?? 0, pawn.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0);

    /// <summary>A broadcast begins: on the air for the map whose station carries it.</summary>
    public static void Begin(Pawn pawn, Map? map)
    {
        if (map == null) return;
        live[map] = pawn;
        lastDay[map] = GenDate.DaysPassed;
        string text = "PhobosRadioWorld_BroadcastBegins".Translate(RadioOperators.Name(pawn).Named("NAME")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, pawn, MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>A broadcast going on after a load, when nothing remembers it: live for its map again, with no new Log line.</summary>
    public static void Resume(Pawn pawn, Map? map)
    {
        if (map != null && Live(map) == null) live[map] = pawn;
    }

    /// <summary>A broadcast has ended after <paramref name="ticks"/>: the colony's people away and in reach heard it.</summary>
    public static void End(Pawn pawn, Map? map, int ticks)
    {
        if (map != null && live.TryGetValue(map, out Pawn? on) && on == pawn) live.Remove(map);
        if (map == null || ticks < WorldRule.BroadcastHeardTicks) return;
        int heard = 0;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan.Faction != Faction.OfPlayer) continue;
            foreach (Pawn away in caravan.PawnsListForReading)
            {
                if (!away.IsColonist || away.Dead || !away.health.capacities.CapableOf(PawnCapacityDefOf.Hearing)) continue;
                if (!RemoteReach.Of(away).Any(home => home.Home == map && home.Speech)) continue;
                away.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioWorldDefOf.PhobosRadio_HeardBroadcastAway);
                heard++;
            }
        }
        RadioLog.Add(RadioLogKind.World, "PhobosRadioWorld_BroadcastEnds".Translate(RadioOperators.Name(pawn).Named("NAME"),
            heard.Named("AWAY")).Resolve());
        // Radio 0.407.0 (GZ9): the newest issue of the colony's paper was read on it, for the colony and the towns in reach.
        GazetteTowns.OnAir(pawn, map);
        if (Seen.Wants("radio.broadcast", pawn, heard > 0 ? "heard away" : "home")) Seen.Note("radio.broadcast", pawn, heard + " away", heard > 0 ? "heard away" : "home");
    }
}

/// <summary>
/// Silent key (RN14): when a colonist with a callsign of their own dies, the Log marks them a silent key; at the next gossip hour the memorial
/// net eases the grief of everyone in touch, at home or away, and the factions in reach send their condolences.
/// <para>Cost: once a game hour, a walk over the home maps' free colonists and the caravans' colonists reading their hours on the air (the
/// Framework's practice record), to keep the short list of those with a callsign; then a look at that list for a death not yet marked.</para>
/// </summary>
public static class RadioSilentKey
{
    private static readonly HashSet<Pawn> withCalls = new();
    private static List<Pawn> marked = new();
    private static List<string> waiting = new();
    /// <summary>Whoever had a callsign and is kept with no body (Radio 0.636.0): name and callsign by number, for their body may be forgotten by the time they are lost.</summary>
    private static Dictionary<int, string> keptCalls = new();

    /// <summary>The colonists marked silent keys, oldest first (Radio 0.124.0: a strange signal may carry one's voice, RN43). Read only.</summary>
    public static IReadOnlyList<Pawn> Keys => marked;

    public static void Clear()
    {
        withCalls.Clear();
        marked = new List<Pawn>();
        waiting = new List<string>();
        keptCalls = new Dictionary<int, string>();
    }

    public static void ExposeData()
    {
        if (Scribe.mode != LoadSaveMode.Saving || keptCalls.Count > 0) Scribe_Collections.Look(ref keptCalls, "PhobosRadioSilentKeysKept", LookMode.Value, LookMode.Value);
        keptCalls ??= new Dictionary<int, string>();
        Scribe_Collections.Look(ref marked, "PhobosRadioSilentKeys", LookMode.Reference);
        Scribe_Collections.Look(ref waiting, "PhobosRadioSilentKeysWaiting", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            marked ??= new List<Pawn>();
            waiting ??= new List<string>();
            marked.RemoveAll(pawn => pawn == null);
        }
    }

    /// <summary>Once a game hour: a colonist with a callsign who has died becomes a silent key; the living with callsigns are listed.</summary>
    public static void Hourly()
    {
        foreach (Pawn pawn in withCalls.ToList())
        {
            if (!pawn.Dead)
            {
                if (pawn.Faction != Faction.OfPlayer) withCalls.Remove(pawn);
                continue;
            }
            withCalls.Remove(pawn);
            // Somebody whose mind is kept, or who lives in another body, is no silent key.
            if (Persons.Outlives(pawn))
            {
                if (!Persons.LeftBehind(pawn)) keptCalls[Persons.SettledOf(pawn)] = pawn.LabelShort + "|" + (RadioOperators.CallsignOf(pawn) ?? pawn.LabelShort);
                continue;
            }
            if (marked.Contains(pawn)) continue;
            Mark(pawn);
        }
        if (keptCalls.Count > 0)
        {
            foreach (int person in keptCalls.Keys.Where(static person => !Persons.Kept(person)).ToList())
            {
                string[] of = keptCalls[person].Split('|');
                keptCalls.Remove(person);
                if (Persons.LivingBody(person) == null) Mark(null, of[0], of[of.Length - 1]);
            }
        }
        float hours = RadioRulesDef.Current.operatorCallsignHours;
        foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
            // The body they live in: whoever borrows another for a while has no callsign there.
            if (RadioOperators.Hours(pawn) >= hours && Persons.Home(pawn) is { } home) withCalls.Add(home);
    }

    /// <summary>Somebody lives in another body now: they are looked for there.</summary>
    internal static void Follow(PersonMove move)
    {
        // Whoever lived in that body has lost it: known from now on by number, under the callsign in their own licence.
        if (move.Displaced != PersonTable.Nobody && withCalls.Contains(move.To) && move.DisplacedName.Length > 0)
            keptCalls[move.Displaced] = move.DisplacedName + "|" + (RadioLicences.OfPerson(move.Displaced)?.Call ?? move.DisplacedName);
        Persons.Change(withCalls, move);
    }

    /// <summary>Marks a colonist a silent key (also the dev action's, for any colonist with a callsign).</summary>
    public static void Mark(Pawn pawn) => Mark(pawn, pawn.LabelShort, RadioOperators.CallsignOf(pawn) ?? pawn.LabelShort);

    /// <param name="pawn">Null for somebody of whom no body is left.</param>
    static void Mark(Pawn? pawn, string name, string call)
    {
        if (pawn != null) marked.Add(pawn);
        waiting.Add(name + " (" + call + ")");
        string text = "PhobosRadioWorld_SilentKey".Translate(name.Named("NAME"), call.Named("CALLSIGN")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.silent-key", pawn)) Seen.Note("radio.silent-key", pawn, call);
    }

    /// <summary>At the gossip hour on a map with a working station: the memorial net for any silent key waiting.</summary>
    public static void Memorial(Map map)
    {
        if (waiting.Count == 0) return;
        string names = string.Join(", ", waiting);
        int joined = 0;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (!RadioUsers.OnNet(pawn)) continue;
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioWorldDefOf.PhobosRadio_MemorialNet);
            joined++;
        }
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan.Faction != Faction.OfPlayer) continue;
            foreach (Pawn away in caravan.PawnsListForReading)
            {
                if (!away.IsColonist || away.Dead || !RemoteReach.Of(away).Any(home => home.Home == map)) continue;
                away.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioWorldDefOf.PhobosRadio_MemorialNet);
                joined++;
            }
        }
        RadioLog.Add(RadioLogKind.World, "PhobosRadioWorld_Memorial".Translate(names.Named("NAMES"), joined.Named("COUNT")).Resolve());
        foreach (FactionDoctorLink link in RadioDiplomacy.InReach(map).GroupBy(l => l.Faction).Select(g => g.First()).Take(3))
            RadioLog.Add(RadioLogKind.World, "PhobosRadioWorld_Condolence".Translate(link.Faction.Name.Named("FACTION"), names.Named("NAMES")).Resolve());
        Messages.Message("PhobosRadioWorld_MemorialMessage".Translate(names.Named("NAMES"), joined.Named("COUNT")).Resolve(),
            MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.memorial-net")) Seen.Note("radio.memorial-net", null, names + ", " + joined);
        waiting.Clear();
    }
}

/// <summary>
/// Word of mouth (RN44, RN45; the owner's direction of 29 Nov 2026: what the radio gives, a colony learns more slowly "through traders, word of
/// mouth"): a group of another faction arriving on a home map (traders, visitors, travellers) tells the colony the world's news it carries,
/// and warns of a hostile settlement nearby. No radio needed, on either side; so a tribe's caravan brings what a tribe's radio never could.
/// <para>Cost: once a game hour, a walk over each home map's groups (the game's lords, a handful); each group is heard once.</para>
/// </summary>
public static class RadioWordOfMouth
{
    private static readonly HashSet<int> heard = new();

    public static void Clear() => heard.Clear();

    /// <summary>Once a game hour: each newly arrived group of another faction on a home map tells its news.</summary>
    public static void Hourly()
    {
        if (Find.Maps == null) return;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map)) continue;
            foreach (Verse.AI.Group.Lord lord in map.lordManager.lords)
            {
                if (lord.faction is not { } faction || faction.IsPlayer || faction.HostileTo(Faction.OfPlayer) || !heard.Add(lord.loadID)) continue;
                if (lord.ownedPawns.FirstOrDefault(p => p.Spawned && p.RaceProps.Humanlike) is not { } teller) continue;
                // Radio 0.81.0 (RN47): the group brings pen friends' letters, or the friend in person.
                RadioPenFriends.GroupArrived(lord, faction, map);
                Tell(teller, faction, map);
                TownRadios.Tell(teller, faction, map, "visitors");
            }
        }
    }

    /// <summary>A visitor tells the colony their news (also the dev action's); false when they had none to tell.</summary>
    public static bool Tell(Pawn teller, Faction faction, Map map)
    {
        List<RadioNewsItem> news = RadioWorldNews.Fresh(map.Tile, WorldRule.WordOfMouthItems);
        if (RadioWorldNews.HostileNear(map.Tile) is { } warning && RadioWorldNews.Tell(warning)) news.Add(warning);
        if (news.Count == 0) return false;
        string lines = string.Join("\n", news.Select(item => "  - " + item.Text));
        string text = "PhobosRadioWorld_WordOfMouth".Translate(teller.LabelShort.Named("TELLER"), faction.Name.Named("FACTION"),
            lines.Named("NEWS")).Resolve();
        foreach (RadioNewsItem item in news)
            RadioLog.Add(RadioLogKind.World, "PhobosRadioWorld_WordOfMouthLine".Translate(faction.Name.Named("FACTION"), item.Text.Named("NEWS")).Resolve());
        Messages.Message(text, teller, MessageTypeDefOf.NeutralEvent, historical: false);
        string variant = SettlementRadios.KeepsRadio(faction) ? "radio faction" : "no radio";
        if (Seen.Wants("radio.word-of-mouth", teller, variant)) Seen.Note("radio.word-of-mouth", teller, faction.Name + ", " + news.Count + " items", variant);
        return true;
    }
}
