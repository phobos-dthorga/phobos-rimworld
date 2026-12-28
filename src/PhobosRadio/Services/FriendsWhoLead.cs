using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Mail;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The friend by letter who comes to lead their people (Radio 0.588.0; docs/development/research-letters-and-payback.md, RW50): with a year of letters between somebody here and somebody there, the
/// first letter from the new leader is from somebody the colony knows. A rival by letter may rise as well.
/// <para>
/// <b>Who leads is chosen by the game, from people nobody has met</b>, so left alone this would almost never happen. When a people of one of the ordinary kinds has lost its leader, and one of those the
/// colony has written with for a year is better with people than the one the game found, they lead instead [A]. Peoples whose leaders come by birth or from a list of their own are left alone.
/// </para>
/// <para>Cost: one look at the pairs who write when a people has a new leader, which is rare. Nothing is saved: the letters themselves are what waits.</para>
/// </summary>
public static class FriendsWhoLead
{
    /// <summary>Those of a people's who have written with somebody here for a year or more, and are there to be asked.</summary>
    static IEnumerable<PhobosCorrespondence> Lasting(Faction faction) => Correspondences.All.Where(pair =>
        pair is { ours: { Dead: false }, other: { Dead: false, Destroyed: false } other, def: { Worker: PenPalWorker worker } } && other.Faction == faction
        && LongAffairRule.Lasting((Find.TickManager.TicksAbs - pair.begunAt) / (double)GenDate.TicksPerDay, pair.exchanges, pair.Stage, worker.AreFriends));

    static int Social(Pawn pawn) => pawn.skills?.GetSkill(SkillDefOf.Social) is { TotallyDisabled: false } skill ? skill.Level : 0;

    /// <summary>Whether they could: grown up, of the gender their people's faith would have lead, and at home, with nobody holding them and no quest about them.</summary>
    static bool Could(Pawn pawn, Faction faction) => pawn.ageTracker?.Adult == true && Find.WorldPawns.GetSituation(pawn) == WorldPawnSituation.Free
        && (faction.ideos?.PrimaryIdeo?.SupremeGender ?? Gender.None) is var gender && (gender == Gender.None || pawn.gender == gender);

    /// <summary>A people has a new leader of the game's choosing: where one of these is better with people, they lead instead.</summary>
    internal static void Choose(Faction faction)
    {
        if (Current.ProgramState != ProgramState.Playing || faction.IsPlayer || faction.Hidden || faction.temporary || faction.leader is not { } made
            || faction.def.generateNewLeaderFromMapMembersOnly || faction.def.leaderForceGenerateNewPawn || !faction.def.fixedLeaderKinds.NullOrEmpty()) return;
        List<Pawn> known = Lasting(faction).Select(static pair => pair.other!).Where(pawn => Could(pawn, faction)).Distinct().ToList();
        if (known.Count == 0 || known.Contains(made)) return;
        int found = LongAffairRule.Rises(known.Select(Social).ToList(), Social(made));
        if (found < 0) return;
        faction.leader = known[found];
        // The one the game had found was to be kept for ever as a leader; now it may go when nobody needs it.
        if (Find.WorldPawns.GetSituation(made) == WorldPawnSituation.Free) Find.WorldPawns.ForcefullyKeptPawns.Remove(made);
        if (Seen.Wants("radio.friend-leads", null, "chosen"))
            Seen.Note("radio.friend-leads", null, known[found].LabelShort + ", " + faction.Name, "chosen",
                new[] { new KeyValuePair<string, double>("social", Social(known[found])), new KeyValuePair<string, double>("other", Social(made)) });
    }

    /// <summary>A people has a new leader: whether it is somebody the colony writes with, who then writes to say so in place of a town of theirs.</summary>
    internal static bool Rose(Faction faction, Pawn leader, string old)
    {
        if (Lasting(faction).FirstOrDefault(pair => pair.other == leader) is not { } pair) return false;
        WorldPost.Happened(LongDefOf.PhobosRadio_FriendLeads, pair.ours is { Spawned: true, Map: { IsPlayerHome: true } map } ? map.Parent : null, faction, pair.id + "|" + old);
        return true;
    }

    /// <summary>For testing: whoever of the colony's writers abroad is best with people leads their people now. Who, in words.</summary>
    internal static string RiseNow()
    {
        foreach (PhobosCorrespondence pair in Correspondences.All.Where(static pair => pair is { def.Worker: PenPalWorker, other: { Dead: false, Faction: { IsPlayer: false, Hidden: false, temporary: false } } }).OrderByDescending(static pair => Social(pair.other!)))
        {
            Pawn friend = pair.other!;
            Faction faction = friend.Faction!;
            string old = faction.leader?.LabelShort ?? "?";
            pair.begunAt = Math.Min(pair.begunAt, Find.TickManager.TicksAbs - (LongAffairRule.YearDays + 1L) * GenDate.TicksPerDay);
            (pair.exchanges, pair.trust) = (Math.Max(pair.exchanges, LongAffairRule.FriendLetters), 1f);
            faction.leader = friend;
            return friend.LabelShort + " leads " + faction.Name + " after " + old + ", and writes in a day or two";
        }
        return "nobody here writes with anybody of another people's";
    }
}

/// <summary>Changes nothing but who leads: runs after the game has found a new leader for a people, and only looks where somebody the colony writes with is of that people.</summary>
[HarmonyPatch(typeof(Faction), nameof(Faction.TryGenerateNewLeader))]
public static class FriendsWhoLeadPatch
{
    public static void Postfix(Faction __instance, bool __result)
    {
        if (__result) FriendsWhoLead.Choose(__instance);
    }
}

/// <summary>The new leader's first letter, to whoever here has written to them all along.</summary>
public class WorldLetterFriendLeads : WorldLetterWorker
{
    /// <summary>What it does to goodwill where the two are rivals by letter [authored]; between friends it is the Def's.</summary>
    const int RivalLeads = -8;

    public override bool Minds => false;

    public override bool Begin(WorldAffair affair)
    {
        if (affair.say.GetValueOrDefault("word")?.Split('|') is not [{ } id, { } old] || !int.TryParse(id, out int number) || Correspondences.WithId(number) is not { ours: { Dead: false } ours, other: { Dead: false } friend } pair
            || friend.Faction?.leader != friend) return false;
        (affair.pawn, affair.dear, affair.writer, affair.sender, affair.about) = (friend, ours, friend.LabelShortCap, WorldPost.KeyOf(friend), pair.id);
        (affair.topic, affair.firstAt) = (pair.def?.Worker is PenPalWorker { AreFriends: false } ? "rival" : "friend", pair.begunAt);
        Say(affair, "old", old);
        Say(affair, "reader", ours.LabelShort);
        Say(affair, "letters", pair.exchanges.ToString());
        return true;
    }

    public override string GoesBack(WorldAffair affair) =>
        "PhobosRadioLong_GoesBackLetters".Translate((affair.dear?.LabelShortCap ?? "?").Named("OURS"), affair.writer.Named("WRITER"), LongAffairs.DayOf(affair.firstAt, affair.home).Named("DAY")).Resolve();

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        bool friends = affair.topic != "rival";
        int goodwill = friends ? Def.goodwill : RivalLeads;
        WorldPost.Goodwill(affair.town?.Faction, goodwill);
        if ((friends ? Def.gladThought : Def.sorryThought) is { } thought) affair.dear?.needs?.mood?.thoughts?.memories?.TryGainMemory(thought);
        message.note = GoodwillText(affair, goodwill);
        if (Seen.Wants("radio.friend-leads", affair.dear, affair.topic)) Seen.Note("radio.friend-leads", affair.dear, affair.writer + " leads " + affair.town?.Faction?.Name, affair.topic, new[] { new KeyValuePair<string, double>("goodwill", goodwill) });
    }
}
