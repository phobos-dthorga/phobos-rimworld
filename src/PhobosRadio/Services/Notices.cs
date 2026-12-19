using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a notice is about (Radio 0.318.0, MA55).</summary>
public enum NoticeKind
{
    Missing,
    Lost,
    Wanted,
}

/// <summary>
/// A notice (Radio 0.318.0; docs/development/radio-mail-answers.md, MA55): now and then a friendly town that talks posts a notice to all in reach: somebody is missing, something
/// was lost on the road, somebody is wanted. It comes to the colony's home nearest the town, within <see cref="ReachTiles"/>. <b>We will look</b> makes it one of the game's own
/// quests, a place the colony goes to by caravan, vehicle or drop pod as to any other: a downed refugee, an item stash or a bandit camp. When that quest ends well, the town
/// thanks the colony with goodwill. Whether the colony looks is its own choice: no threat is added unasked, and the quest is the game's.
/// <para>Cost: once a game day, a chance, then a look over the world's towns for one near a home; and a pass over the kept notices whose quest is still open (a few).</para>
/// </summary>
public static class Notices
{
    /// <summary>The chance of a notice each day, days between notices, how near a home the town must be in tiles, and the goodwill when it ends well [A].</summary>
    public const float DailyChance = 1f / 12f, EveryDays = 8f, ReachTiles = 20f;
    public const int ThanksGoodwill = 5;

    const string FactTown = "noticeTown", FactKind = "noticeKind", FactQuest = "noticeQuest", FactThanked = "noticeThanked";
    const string DoneLook = "noticeLook";

    static long lastAt;
    static Game? lastGame;

    /// <summary>The game's own quest each kind becomes.</summary>
    static QuestScriptDef? ScriptOf(NoticeKind kind) => DefDatabase<QuestScriptDef>.GetNamedSilentFail(kind switch
    {
        NoticeKind.Missing => "OpportunitySite_DownedRefugee",
        NoticeKind.Lost => "OpportunitySite_ItemStash",
        _ => "OpportunitySite_BanditCamp",
    });

    internal static void Daily()
    {
        Thank();
        if (lastGame != Current.Game) (lastGame, lastAt) = (Current.Game, LastKept());
        long now = Find.TickManager.TicksAbs;
        if (now - lastAt < (long)(EveryDays * GenDate.TicksPerDay) || !Rand.Chance(DailyChance)) return;
        Settlement? town = Find.WorldObjects.Settlements.Where(static town => town.Faction is { IsPlayer: false } faction && !faction.HostileTo(Faction.OfPlayer) && FactionDoctors.Talks(faction)
                && WorldPlaces.OnSurface(town.Tile) && TownPost.Nearest(town) is { } home
                && WorldPlaces.TilesApart(home.Tile, town.Tile) <= ReachTiles).RandomElementWithFallback();
        if (town == null || TownPost.Nearest(town) is not { } near) return;
        var kind = (NoticeKind)Rand.Range(0, 3);
        lastAt = now;
        string data = MailFactsRule.Set("", FactTown, new[] { town.ID.ToString(CultureInfo.InvariantCulture) });
        data = MailFactsRule.Set(data, FactKind, new[] { kind.ToString() });
        (string subject, string words) = kind switch
        {
            NoticeKind.Missing => ("PhobosRadioNotice_SubjectMissing".Translate(town.LabelCap.Named("TOWN")).Resolve(),
                "PhobosRadioNotice_WordsMissing".Translate(town.LabelCap.Named("TOWN"), ThanksGoodwill.Named("GOODWILL")).Resolve()),
            NoticeKind.Lost => ("PhobosRadioNotice_SubjectLost".Translate(town.LabelCap.Named("TOWN")).Resolve(),
                "PhobosRadioNotice_WordsLost".Translate(town.LabelCap.Named("TOWN"), ThanksGoodwill.Named("GOODWILL")).Resolve()),
            _ => ("PhobosRadioNotice_SubjectWanted".Translate(town.LabelCap.Named("TOWN")).Resolve(),
                "PhobosRadioNotice_WordsWanted".Translate(town.LabelCap.Named("TOWN"), ThanksGoodwill.Named("GOODWILL")).Resolve()),
        };
        var letter = new PhobosMessage(NoticeDefOf.PhobosRadio_Notice, MailGrade.Routine, subject, words) { signed = town.LabelCap, data = data }.From(town).To(near.Parent);
        PhobosMail.Deliver(letter);
        if (Seen.Wants("radio.notice", null, "posted")) Seen.Note("radio.notice", null, town.LabelCap + ": " + kind, "posted");
    }

    /// <summary>When the last notice kept in the mail came; 0 with none.</summary>
    static long LastKept()
    {
        foreach (PhobosMessage message in PhobosMail.Messages.Reverse())
            if (message.kind == NoticeDefOf.PhobosRadio_Notice) return message.arrivedAt;
        return 0;
    }

    public static Settlement? TownOf(PhobosMessage letter)
    {
        if (letter.kind != NoticeDefOf.PhobosRadio_Notice) return null;
        int id = MailFactsRule.Numbers(letter.data, FactTown).FirstOrDefault();
        return Find.WorldObjects.Settlements.Find(town => town.ID == id) is { Destroyed: false, Faction: { IsPlayer: false } faction } found && !faction.HostileTo(Faction.OfPlayer) ? found : null;
    }

    public static NoticeKind KindOf(PhobosMessage letter) =>
        System.Enum.TryParse(MailFactsRule.Get(letter.data, FactKind).FirstOrDefault(), out NoticeKind kind) ? kind : NoticeKind.Lost;

    public static string? LookRefusal(PhobosMessage letter) =>
        MailAnswers.Done(letter, DoneLook) ? "PhobosRadioNotice_Looking".Translate().Resolve() : ScriptOf(KindOf(letter)) == null ? "PhobosRadioNotice_NoQuest".Translate().Resolve() : null;

    /// <summary>The colony will look: the notice becomes one of the game's own quests, told of as a lead is.</summary>
    public static void Look(PhobosMessage letter, Map home, Settlement town)
    {
        if (LookRefusal(letter) != null || ScriptOf(KindOf(letter)) is not { } script) return;
        string discovered = "PhobosRadioNotice_Discovered".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (TownLeads.MakeOf(new[] { script }, home, town, discovered) is not { } quest)
        {
            Messages.Message("PhobosRadioNotice_NoPlace".Translate(town.LabelCap.Named("TOWN")), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        MailAnswers.MarkDone(letter, DoneLook);
        letter.data = MailFactsRule.Set(letter.data, FactQuest, new[] { quest.id.ToString(CultureInfo.InvariantCulture) });
        if (!quest.hidden && quest.root is { sendAvailableLetter: true }) QuestUtility.SendLetterQuestAvailable(quest, discovered);
        if (Seen.Wants("radio.notice", null, "looking")) Seen.Note("radio.notice", null, town.LabelCap + ": " + quest.root?.defName, "looking");
    }

    /// <summary>Once a game day: a notice whose quest ended well is thanked for, once.</summary>
    static void Thank()
    {
        foreach (PhobosMessage letter in PhobosMail.Messages)
        {
            if (letter.kind != NoticeDefOf.PhobosRadio_Notice || MailFactsRule.Numbers(letter.data, FactQuest).FirstOrDefault() is not (> 0 and var id)
                || MailFactsRule.Get(letter.data, FactThanked).Count > 0) continue;
            if (Find.QuestManager.QuestsListForReading.Find(quest => quest.id == id) is not { } quest)
            {
                letter.data = MailFactsRule.Set(letter.data, FactThanked, new[] { "gone" });
                continue;
            }
            if (quest.State == QuestState.Ongoing || quest.State == QuestState.NotYetAccepted) continue;
            letter.data = MailFactsRule.Set(letter.data, FactThanked, new[] { quest.State.ToString() });
            if (quest.State != QuestState.EndedSuccess || TownOf(letter) is not { } town) continue;
            town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, ThanksGoodwill, canSendMessage: true, canSendHostilityLetter: false);
            PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, ThanksGoodwill, town.Faction.Name, town));
            TownPost.Exchanged(town, letter);
            if (Seen.Wants("radio.notice", null, "thanked")) Seen.Note("radio.notice", null, town.LabelCap, "thanked");
        }
    }
}

[DefOf]
public static class NoticeDefOf
{
    public static PhobosMailKindDef PhobosRadio_Notice = null!;

    static NoticeDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(NoticeDefOf));
}
