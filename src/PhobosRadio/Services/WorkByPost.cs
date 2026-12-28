using System.Globalization;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Work offered by post (Radio 0.320.0; docs/development/radio-mail-answers.md, MA57): now and then a friendly town that talks, within a vehicle contract's own reach of a home,
/// writes to hire the colony's vehicles. The offer is D'thorga Framework's own contract quest (<c>PhobosVehicleContract</c>, docs/development/vehicle-contracts.md), made for
/// that town when the letter is written, so its terms are real: a haul or work on site, its time and its pay. <b>Yes</b> accepts the quest, as the Quests tab would;
/// <b>No</b> dismisses it. With no vehicle that can do any contract, the contracts' setting at 0%, or the vehicles part not loaded, the quest cannot be made and no letter
/// comes. The quest is the Framework's; the letter only brings it.
/// <para>Cost: once a game day, a chance; when it falls, a look over the world's towns for one near a home, and one quest tried (the contract's own pick over the fleet).</para>
/// </summary>
public static class WorkByPost
{
    /// <summary>The contract quest's name, as D'thorga Framework's vehicles part defines it; absent without that part.</summary>
    const string ContractQuest = "PhobosVehicleContract";

    /// <summary>The chance a day, the days between offers, and the reach in tiles (the contract quest's own) [A].</summary>
    public const float DailyChance = 1f / 15f, EveryDays = 10f, ReachTiles = 32f;

    const string FactTown = "workTown", FactQuest = "workQuest";
    const string DoneAnswer = "workAnswer";

    static readonly LetterPace Pace = new(static () => WorkByPostDefOf.PhobosRadio_WorkOffer, EveryDays, DailyChance);

    internal static void Daily()
    {
        // The contract quest wants a town whose faction has a leader.
        if (!Pace.Due() || DefDatabase<QuestScriptDef>.GetNamedSilentFail(ContractQuest) is not { } script
            || FriendlyTowns.InReach(ReachTiles, onSurface: true, static (town, _) => town.Faction.leader != null) is not (var town, var near) || !Pace.Room(near)) return;
        string discovered = "PhobosRadioWork_Discovered".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (TownLeads.MakeOf(new[] { script }, near, town, discovered, slate =>
            {
                slate.Set("settlement", town);
                slate.Set("canCaravan", true);
            }) is not { } quest) return;
        Pace.Sent();
        string data = MailFactsRule.Set("", FactTown, new[] { town.ID.ToString(CultureInfo.InvariantCulture) });
        data = MailFactsRule.Set(data, FactQuest, new[] { quest.id.ToString(CultureInfo.InvariantCulture) });
        string words = "PhobosRadioWork_Words".Translate(town.LabelCap.Named("TOWN"), quest.description.Resolve().Named("TERMS"),
            System.Math.Max(0, quest.TicksUntilExpiry).ToStringTicksToPeriod().Named("TIME")).Resolve();
        var letter = new PhobosMessage(WorkByPostDefOf.PhobosRadio_WorkOffer, MailGrade.Priority, quest.name, words) { signed = town.LabelCap, data = data }.From(town).To(near.Parent);
        // Where their letters are thrown away or the box is full, the game tells of the quest as it would any other.
        if (!MailBudget.Deliver(letter) && !quest.hidden && quest.root is { sendAvailableLetter: true }) QuestUtility.SendLetterQuestAvailable(quest, discovered);
        if (Seen.Wants("radio.work-by-post", null, "offered")) Seen.Note("radio.work-by-post", null, town.LabelCap + ": " + quest.name, "offered");
    }

    public static Settlement? TownOf(PhobosMessage letter) => FriendlyTowns.OfLetter(letter, WorkByPostDefOf.PhobosRadio_WorkOffer, FactTown);

    /// <summary>The offer's quest, while the game still keeps it.</summary>
    public static Quest? QuestOf(PhobosMessage letter) => MailFactsRule.Numbers(letter.data, FactQuest).FirstOrDefault() is > 0 and var id
        ? Find.QuestManager.QuestsListForReading.Find(quest => quest.id == id) : null;

    /// <summary>Why the letter can no longer be answered: answered already, or the offer is no longer open.</summary>
    public static string? Refusal(PhobosMessage letter) =>
        MailAnswers.Done(letter, DoneAnswer) ? "PhobosRadioWork_Answered".Translate().Resolve()
        : QuestOf(letter) is not { State: QuestState.NotYetAccepted, dismissed: false } ? "PhobosRadioWork_Gone".Translate().Resolve()
        : null;

    /// <summary>Why Yes cannot be said by letter: the quest wants somebody named to accept it, which only its own window can ask.</summary>
    public static string? YesRefusal(PhobosMessage letter) =>
        Refusal(letter) ?? (QuestOf(letter) is { RequiresAccepter: true } ? "PhobosRadioWork_NeedsAccepter".Translate().Resolve() : null);

    /// <summary>Yes: the contract is accepted, as the Quests tab would.</summary>
    public static void Accept(PhobosMessage letter)
    {
        if (YesRefusal(letter) != null || QuestOf(letter) is not { } quest) return;
        quest.Accept(null);
        MailAnswers.MarkDone(letter, DoneAnswer);
        if (Seen.Wants("radio.work-by-post", null, "accepted")) Seen.Note("radio.work-by-post", null, quest.name, "accepted");
    }

    /// <summary>No: the offer is dismissed, as the Quests tab's own button does, and runs out by itself.</summary>
    public static void Decline(PhobosMessage letter)
    {
        if (Refusal(letter) != null || QuestOf(letter) is not { } quest) return;
        quest.dismissed = true;
        MailAnswers.MarkDone(letter, DoneAnswer);
        if (Seen.Wants("radio.work-by-post", null, "declined")) Seen.Note("radio.work-by-post", null, quest.name, "declined");
    }
}

[DefOf]
public static class WorkByPostDefOf
{
    public static PhobosMailKindDef PhobosRadio_WorkOffer = null!;

    static WorkByPostDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(WorkByPostDefOf));
}
