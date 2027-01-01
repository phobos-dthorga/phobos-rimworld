using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

// A radio friend (Radio 0.29.0; docs/development/radio-friends-school-medevac.md, the owner's card of 27 Nov 2026: "Mood, and a little
// goodwill"). A colonist on recreation chats by radio with a person at a friendly settlement in reach; the friendship grows with the hours,
// each chat leaves a mood lift by how close they are, an hour's chat raises the friend's faction's goodwill a little, and a friendship that
// ends (the friend dies, their faction turns hostile) is mourned. The friend is a person of that faction kept in the world.

/// <summary>A colonist's radio friend and how many hours they have talked.</summary>
public sealed class RadioFriendship : IExposable
{
    public Pawn Friend = null!;
    public float Hours;
    /// <summary>RN24 (Radio 0.80.0): when the friend was first not heard from, after their death; -1 while they are.</summary>
    public int NotHeardSince = -1;
    /// <summary>RN24: their faction's leader when the friend last called, for news of a new one.</summary>
    public Pawn? LastLeader;
    /// <summary>The friend by number, and by name while they have no body (Radio 0.636.0): their own may be somebody else's by now.</summary>
    int person = PersonTable.Nobody;
    string name = "";

    public int FriendPerson => Persons.NumberOf(Friend, person);
    public string FriendName => Friend?.LabelShort ?? (name.Length > 0 ? name : "?");
    /// <summary>Their mind is kept and they have no body: nobody answers, and nobody takes their place.</summary>
    public bool Silent => Persons.StateOf(FriendPerson, Friend) == PersonState.Kept;

    internal void Follow(PersonMove move)
    {
        LastLeader = Persons.After(move, LastLeader);
        int number = FriendPerson;
        if (number >= 0 && number == move.Displaced) (person, name, Friend) = (number, move.DisplacedName, null!);
        else if (number == move.Person) (person, name, Friend) = (number, "", move.To);
    }

    public void ExposeData()
    {
        Scribe_References.Look(ref Friend, "PhobosRadioFriend", saveDestroyedThings: true);
        Persons.LookNumber(ref person, Friend, "PhobosRadioFriendPerson");
        Scribe_Values.Look(ref name, "PhobosRadioFriendName", "");
        Scribe_Values.Look(ref Hours, "PhobosRadioFriendHours");
        Scribe_Values.Look(ref NotHeardSince, "PhobosRadioFriendNotHeardSince", -1);
        Scribe_References.Look(ref LastLeader, "PhobosRadioFriendLastLeader", saveDestroyedThings: true);
    }
}

/// <summary>
/// Radio friends: who each colonist's friend is, the friendship's hours, and what a chat leaves behind.
/// <para>Cost: nothing each tick. The game's recreation asks <see cref="JoyGiver_PhobosRadioChat"/> only when a colonist picks recreation;
/// it reads the radio net's last pass and a reach search kept an hour for the map. Friendships are looked over once a game hour, a few
/// at most.</para>
/// </summary>
public static class RadioFriends
{
    private static Dictionary<Pawn, RadioFriendship> friendships = new();
    /// <summary>By number, for whoever has no body now and is kept (Radio 0.623.0).</summary>
    private static Dictionary<int, RadioFriendship> aside = new();
    private static Dictionary<Faction, int> goodwillQuadrum = new();
    private static Dictionary<Faction, int> goodwillCount = new();
    private static List<Pawn>? friendshipKeys;
    private static List<RadioFriendship>? friendshipValues;
    private static List<Faction>? quadrumKeys, countKeys;
    private static List<int>? quadrumValues, countValues;

    public static void Clear()
    {
        friendships = new Dictionary<Pawn, RadioFriendship>();
        aside = new Dictionary<int, RadioFriendship>();
        goodwillQuadrum = new Dictionary<Faction, int>();
        goodwillCount = new Dictionary<Faction, int>();
    }

    public static void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) PeopleFollow.PutAside(friendships, aside);
        Scribe_Collections.Look(ref friendships, "PhobosRadioFriendships", LookMode.Reference, LookMode.Deep, ref friendshipKeys, ref friendshipValues);
        PeopleFollow.Look(ref aside, "PhobosRadioFriendshipsAside");
        Scribe_Collections.Look(ref goodwillQuadrum, "PhobosRadioFriendGoodwillQuadrum", LookMode.Reference, LookMode.Value, ref quadrumKeys, ref quadrumValues);
        Scribe_Collections.Look(ref goodwillCount, "PhobosRadioFriendGoodwillCount", LookMode.Reference, LookMode.Value, ref countKeys, ref countValues);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            friendships ??= new Dictionary<Pawn, RadioFriendship>();
            goodwillQuadrum ??= new Dictionary<Faction, int>();
            goodwillCount ??= new Dictionary<Faction, int>();
            friendships.RemoveAll(pair => pair.Key == null || pair.Value is not { FriendPerson: >= 0 });
            aside.RemoveAll(static pair => pair.Value is not { FriendPerson: >= 0 });
            goodwillQuadrum.RemoveAll(pair => pair.Key == null);
            goodwillCount.RemoveAll(pair => pair.Key == null);
        }
    }

    /// <summary>The factions the colony has radio friends in.</summary>
    internal static IEnumerable<Faction?> Factions => friendships.Values.Select(static held => held.Friend?.Faction);

    /// <summary>A colonist's friendship, or null.</summary>
    public static RadioFriendship? Of(Pawn colonist) => PeopleFollow.Held(friendships, aside, colonist);

    /// <summary>Somebody lives in another body now: their friendship is theirs there, and a friend is known in theirs.</summary>
    internal static void Follow(PersonMove move)
    {
        PeopleFollow.Change(friendships, aside, move);
        foreach (RadioFriendship held in friendships.Values.Concat(aside.Values)) held.Follow(move);
    }

    /// <summary>The stage of a friendship by its hours: 0 a new friend, 1 a friend, 2 a close friend (the rules' hours).</summary>
    public static int Stage(float hours)
    {
        var rules = RadioRulesDef.Current;
        return hours >= rules.friendCloseHours ? 2 : hours >= rules.friendHours ? 1 : 0;
    }

    /// <summary>
    /// The friend this colonist on <paramref name="map"/> can chat with now, made if they have none: their friend, when the friend's faction
    /// still talks and the map's stations reach one of its settlements; else a new friend at a settlement in reach. Null with nobody in reach.
    /// From the game's tick only (a friend may be made).
    /// </summary>
    public static Pawn? FriendInReach(Pawn colonist, Map map)
    {
        // A friend whose mind is kept is silent: nobody answers, and nobody takes their place.
        if (Of(colonist) is { Silent: true }) return null;
        if (Of(colonist) is { } held && held.Friend is { Dead: false, Destroyed: false } friend && friend.Faction is { } faction)
        {
            if (!FactionDoctors.Talks(faction) || FactionDoctors.ReachToTalk(map, map.Tile, () => FactionDoctors.CallEnds(map), faction) is not { } reached)
                return null;
            // Radio 0.38.0: a chat with a settlement earns its QSL card, the first time.
            RadioQsl.Worked(reached, colonist, map.Tile, QslContact.Friend);
            return friend;
        }
        if (FactionDoctors.ReachToTalk(map, map.Tile, () => FactionDoctors.CallEnds(map)) is not { } link) return null;
        // Radio 0.225.0: somebody of theirs the colonist writes to already is who they talk to, so that there is one friendship and not two.
        if ((PenPals.FriendOf(colonist, link.Faction) ?? FactionDoctors.MakePerson(link.Faction, null)) is not { } made) return null;
        PeopleFollow.Hold(friendships, aside, colonist, new RadioFriendship { Friend = made });
        string madeText = "PhobosRadioFriend_Made".Translate(colonist.LabelShort.Named("COLONIST"), made.LabelShort.Named("FRIEND"),
            link.Faction.Name.Named("FACTION"), link.Settlement.LabelCap.Named("SETTLEMENT")).Resolve();
        Messages.Message(madeText, colonist, MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.Friend, madeText, RadioQsl.ContactOf(link));
        RadioQsl.Worked(link, colonist, map.Tile, QslContact.Friend);
        if (Seen.Wants("radio.friend-made", colonist)) Seen.Note("radio.friend-made", colonist, made.LabelShort + ", " + link.Faction.Name);
        return made;
    }

    /// <summary>They have written to each other (Radio 0.225.0): worth some talking.</summary>
    internal static void Wrote(Pawn colonist, Pawn friend, float hours)
    {
        if (Of(colonist) is { } held && held.Friend == friend) held.Hours += hours;
    }

    /// <summary>A chat tick: the friendship grows by the time spent.</summary>
    public static void Chatting(Pawn colonist, int ticks)
    {
        if (Of(colonist) is { } held) held.Hours += ticks / (float)GenDate.TicksPerHour;
    }

    /// <summary>
    /// A chat has ended after <paramref name="ticks"/>: the colonist's mood lifts by the friendship's stage, and a chat of an hour or more
    /// raises the friend's faction's goodwill a little, at most the rules' times a quadrum for each faction.
    /// </summary>
    public static void Chatted(Pawn colonist, int ticks)
    {
        if (ticks <= 0 || Of(colonist) is not { } held || held.Friend?.Faction is not { } faction) return;
        var rules = RadioRulesDef.Current;
        int stage = Stage(held.Hours);
        colonist.needs?.mood?.thoughts?.memories?.TryGainMemory(ThoughtMaker.MakeThought(RadioFriendDefOf.PhobosRadio_ChattedWithRadioFriend, stage));
        if (Seen.Wants("radio.friend-chat", colonist, stage.ToString()))
            Seen.Note("radio.friend-chat", colonist, held.Friend.LabelShort + ", " + held.Hours.ToString("0.0") + " h", stage.ToString());
        // Radio 0.225.0: the same two may write to each other, and it is one friendship.
        PenPals.Talked(colonist, held.Friend, ticks / (float)GenDate.TicksPerHour);
        // Radio 0.199.0: now and then they speak of a town of theirs, and what it has on the air.
        if (ticks >= GenDate.TicksPerHour && colonist.MapHeld is { } home && Rand.Chance(PhobosTownRadioRulesDef.Only.friendTellsChance)) TownRadios.Tell(held.Friend, faction, home, "friend");
        if (ticks < rules.friendGoodwillChatTicks || rules.friendGoodwillPerQuadrum <= 0 || !FactionDoctors.Talks(faction)) return;
        int quadrum = (int)(Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum);
        if (!goodwillQuadrum.TryGetValue(faction, out var lastQuadrum) || lastQuadrum != quadrum)
        {
            goodwillQuadrum[faction] = quadrum;
            goodwillCount[faction] = 0;
        }
        if (goodwillCount.TryGetValue(faction, out var count) && count >= rules.friendGoodwillPerQuadrum) return;
        goodwillCount[faction] = count + 1;
        faction.TryAffectGoodwillWith(Faction.OfPlayer, rules.friendGoodwill, canSendMessage: true, canSendHostilityLetter: false,
            reason: RadioFriendDefOf.PhobosRadio_RadioFriendship);
        if (Seen.Wants("radio.friend-goodwill", colonist)) Seen.Note("radio.friend-goodwill", colonist, faction.Name);
    }

    /// <summary>
    /// Once a game hour: a friendship whose friend has died or whose faction no longer talks ends, and the colonist mourns it. Since Radio
    /// 0.80.0 (RN24, friends with lives): a friend who has died is first "not heard from", and known lost two days later; a friend whose
    /// faction is defeated may flee to the colony; and once a week, by chance, a friend calls first with news.
    /// </summary>
    public static void LookOver()
    {
        PeopleFollow.SetAside(friendships, aside);
        if (friendships.Count == 0 && aside.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        long hour = Find.TickManager.TicksAbs / GenDate.TicksPerHour;
        foreach ((Pawn colonist, RadioFriendship held) in PeopleFollow.Awake(friendships, aside))
        {
            Pawn friend = held.Friend;
            if (colonist.Dead || colonist.Destroyed)
            {
                PeopleFollow.Drop(friendships, aside, held);
                continue;
            }
            // A friend whose mind is kept is silent, and not lost.
            if (held.Silent) continue;
            if (friend is { Dead: true })
            {
                if (held.NotHeardSince < 0)
                {
                    held.NotHeardSince = now;
                    NotHeard(colonist, friend);
                    continue;
                }
                if (now - held.NotHeardSince < WorldRule.NotHeardTicks) continue;
            }
            else if (friend is { Destroyed: false, Faction: { defeated: true } })
            {
                PeopleFollow.Drop(friendships, aside, held);
                if (!Rand.Chance(WorldRule.FleeChance) || !Flee(colonist, friend)) Lose(colonist, held.FriendName);
                continue;
            }
            bool lost = friend == null || friend.Dead || friend.Destroyed || friend.Faction == null || !FactionDoctors.Talks(friend.Faction);
            if (lost)
            {
                PeopleFollow.Drop(friendships, aside, held);
                Lose(colonist, held.FriendName);
                continue;
            }
            if (WorldRule.WeeklyTurn(hour, colonist.thingIDNumber) && Rand.Chance(WorldRule.FriendCallChance)) CallsFirst(colonist, held);
        }
    }

    private static void Lose(Pawn colonist, string name)
    {
        colonist.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioFriendDefOf.PhobosRadio_LostRadioFriend);
        string lostText = "PhobosRadioFriend_Lost".Translate(colonist.LabelShort.Named("COLONIST"), name.Named("FRIEND")).Resolve();
        Messages.Message(lostText, colonist.Spawned ? new LookTargets(colonist) : LookTargets.Invalid, MessageTypeDefOf.NegativeEvent, historical: false);
        RadioLog.Add(RadioLogKind.Friend, lostText);
        if (Seen.Wants("radio.friend-lost", colonist)) Seen.Note("radio.friend-lost", colonist, name);
    }

    /// <summary>RN24: the friend has died, but nobody has said so yet: they have simply not been heard from.</summary>
    private static void NotHeard(Pawn colonist, Pawn friend)
    {
        string text = "PhobosRadioWorld_FriendNotHeard".Translate(colonist.LabelShort.Named("COLONIST"), friend.LabelShort.Named("FRIEND")).Resolve();
        Messages.Message(text, colonist.Spawned ? new LookTargets(colonist) : LookTargets.Invalid, MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.World, text);
        if (Seen.Wants("radio.friend-life", colonist, "not heard")) Seen.Note("radio.friend-life", colonist, friend.LabelShort, "not heard");
    }

    /// <summary>RN24: the friend's faction has fallen, and they come to the colony, arriving at a home map's edge to join it.</summary>
    private static bool Flee(Pawn colonist, Pawn friend)
    {
        Map? map = colonist.MapHeld is { IsPlayerHome: true } home ? home : Find.AnyPlayerHomeMap;
        if (map == null) return false;
        string was = friend.Faction?.Name ?? "?";
        if (!ComesHere.ToStay(friend, map)) return false;
        Find.LetterStack.ReceiveLetter("PhobosRadioWorld_FriendFleesLabel".Translate(friend.LabelShort.Named("FRIEND")),
            "PhobosRadioWorld_FriendFlees".Translate(friend.LabelShort.Named("FRIEND"), colonist.LabelShort.Named("COLONIST"), was.Named("FACTION")),
            LetterDefOf.PositiveEvent, new LookTargets(friend));
        RadioLog.Add(RadioLogKind.World, "PhobosRadioWorld_FriendFleesLog".Translate(friend.LabelShort.Named("FRIEND"),
            colonist.LabelShort.Named("COLONIST")).Resolve());
        if (Seen.Wants("radio.friend-life", friend, "fled")) Seen.Note("radio.friend-life", friend, colonist.LabelShort, "fled");
        return true;
    }

    /// <summary>
    /// RN24: the friend calls first, with news from their faction's real state. The call reaches only a colonist at home, through the colony's
    /// stations, and needs a listener: the colonist on a hand-held in touch, else whoever is listening, who passes it on. Also the dev
    /// action's.
    /// </summary>
    public static bool CallsFirst(Pawn colonist, RadioFriendship held)
    {
        if (held.Friend is not { Dead: false, Faction: { } faction } friend || !colonist.Spawned || colonist.Map is not { } map) return false;
        if (FactionDoctors.ReachToTalk(map, map.Tile, () => FactionDoctors.CallEnds(map), faction) == null) return false;
        Pawn? heardBy = RadioAdvice.InTouch(colonist) ? colonist
            : RadioWatch.Hear(map, friend.LabelShort, "PhobosRadioWorld_FriendCallWhat".Translate(colonist.LabelShort.Named("COLONIST")).Resolve(), "friend news");
        if (heardBy == null) return false;
        RadioNewsItem news = FriendNews(ref held.LastLeader, faction, map.Tile);
        string text = (heardBy == colonist
            ? "PhobosRadioWorld_FriendCalls".Translate(friend.LabelShort.Named("FRIEND"), colonist.LabelShort.Named("COLONIST"), news.Text.Named("NEWS"))
            : "PhobosRadioWorld_FriendCallsPassedOn".Translate(friend.LabelShort.Named("FRIEND"), colonist.LabelShort.Named("COLONIST"),
                heardBy.LabelShort.Named("LISTENER"), news.Text.Named("NEWS"))).Resolve();
        colonist.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioWorldDefOf.PhobosRadio_FriendNews);
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, colonist, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.friend-life", colonist, news.Key)) Seen.Note("radio.friend-life", colonist, friend.LabelShort, news.Key);
        return true;
    }

    /// <summary>What the friend has to say: a new leader since their last call, a hostile faction close to their nearest town, or everyday news.
    /// Shared with pen friends' letters (Radio 0.81.0, RN47); <paramref name="lastLeader"/> is the leader at the last news, updated.</summary>
    internal static RadioNewsItem FriendNews(ref Pawn? lastLeader, Faction faction, PlanetTile home)
    {
        Pawn? leader = faction.leader;
        Pawn? before = lastLeader;
        lastLeader = leader;
        if (before != null && leader != null && leader != before)
            return new RadioNewsItem("leader", "PhobosRadioWorld_FriendNewsLeader".Translate(leader.LabelShort.Named("LEADER")).Resolve());
        Settlement? theirs = Find.WorldObjects.Settlements.Where(s => s.Faction == faction)
            .OrderBy(s => WorldPlaces.TilesApart(home, s.Tile)).FirstOrDefault();
        if (theirs != null)
        {
            foreach (Settlement other in Find.WorldObjects.Settlements)
            {
                if (other.Faction is not { } enemy || enemy == faction || !enemy.HostileTo(faction)) continue;
                if (WorldPlaces.TilesApart(theirs.Tile, other.Tile) > WorldRule.NearTiles) continue;
                return new RadioNewsItem("troubles", "PhobosRadioWorld_FriendNewsTroubles".Translate(enemy.Name.Named("ENEMY"),
                    theirs.LabelCap.Named("SETTLEMENT")).Resolve());
            }
        }
        return new RadioNewsItem("everyday", RadioWorldNews.Everyday().Text);
    }
}

/// <summary>
/// Recreation: chatting with a radio friend (Radio 0.29.0). On a hand-held in touch with a station, where the colonist stands or in bed, or
/// at a powered station's desk they walk to. Needs a friend in reach.
/// </summary>
public class JoyGiver_PhobosRadioChat : JoyGiver
{
    public override Job? TryGiveJob(Pawn pawn) => Give(pawn, inBed: false);

    public override Job? TryGiveJobWhileInBed(Pawn pawn) => Give(pawn, inBed: true);

    private Job? Give(Pawn pawn, bool inBed)
    {
        if (!pawn.Spawned || !pawn.IsColonist || pawn.Map is not { } map || RadioNet.For(map).Stations.Count == 0) return null;
        if (!RadioUsers.Talks(pawn) || !RadioUsers.Hears(pawn)) return null;
        bool handHeld = RadioAdvice.InTouch(pawn);
        Thing? desk = null;
        if (!handHeld)
        {
            if (inBed) return null;
            if (RadioAdvice.NearestDesk(pawn, RadioNet.For(map)) is not { } found) return null;
            desk = found;
        }
        if (RadioFriends.FriendInReach(pawn, map) == null) return null;
        Job job = JobMaker.MakeJob(def.jobDef, desk == null ? LocalTargetInfo.Invalid : desk, LocalTargetInfo.Invalid,
            inBed && pawn.CurrentBed() is { } bed ? bed : LocalTargetInfo.Invalid);
        return job;
    }
}

[DefOf]
public static class RadioFriendDefOf
{
    public static ThoughtDef PhobosRadio_ChattedWithRadioFriend = null!;
    public static ThoughtDef PhobosRadio_LostRadioFriend = null!;
    public static HistoryEventDef PhobosRadio_RadioFriendship = null!;

    static RadioFriendDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioFriendDefOf));
}
