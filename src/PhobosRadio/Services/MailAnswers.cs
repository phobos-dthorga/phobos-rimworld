using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Items;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A town's prices held for the colony until a day (Radio 0.271.0, MA8). Saved.</summary>
public sealed class PriceHold : IExposable
{
    public Settlement? town;
    public long until;

    public void ExposeData()
    {
        Scribe_References.Look(ref town, "PhobosTown");
        Scribe_Values.Look(ref until, "PhobosUntil");
    }
}

/// <summary>
/// What four replies of the mail do (Radio 0.271.0; docs/development/radio-mail-answers.md, MA8 and "Replies by kind"): hold a town's prices, thank a lesson's teacher, tell a
/// counsellor how it went, and send a friend something with the next letter. The replies on the Answer sheet only call these. What each does is added under the letter it answers.
/// </summary>
public static class MailAnswers
{
    /// <summary>How long a town holds its prices, and how much kinder they are while it does [A].</summary>
    public const int HoldDays = 10;
    public const float HoldFavour = 0.03f;
    /// <summary>The trust a counsellor gains from hearing how it went, and a friend from a gift [A]: about one exchange's.</summary>
    public const float ToldTrust = 0.1f, GiftTrust = 0.06f;
    /// <summary>How many of a small thing go with a friend's letter, at most [A].</summary>
    public const int GiftMost = 5;
    /// <summary>A letter's facts: whose lesson it brought, which counsellor's correspondence it came by, and which replies it has had.</summary>
    public const string FactTeacher = "teacher", FactPair = "pair", FactDone = "done";
    /// <summary>A friend's correspondence: what goes with the next letter to them, said in the next letter back.</summary>
    public const string FactGift = "giftSent";

    /// <summary>Small things a friend's letter may carry, the first a home's stores hold [A]. Others' mods' names are left out where they are not loaded.</summary>
    static readonly string[] GiftNames = { "Chocolate", "Beer", "InsectJelly", "SmokeleafJoint", "Ambrosia", "PsychiteTea" };

    static List<PriceHold> holds = new();

    public static void Clear() => holds = new List<PriceHold>();

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref holds, "PhobosPriceHolds", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) (holds ??= new List<PriceHold>()).RemoveAll(static hold => hold?.town == null);
    }

    static long Now => Find.TickManager.TicksAbs;

    // ---- Hold this for us ----

    /// <summary>Whether a town holds its prices for the colony now. Read by the trade price: a short list, no allocation.</summary>
    public static bool Held(Settlement town)
    {
        for (int i = 0; i < holds.Count; i++)
            if (holds[i].town == town && holds[i].until > Now) return true;
        return false;
    }

    /// <summary>The town a prices letter came from, while it stands and trades with the colony; null otherwise.</summary>
    public static Settlement? PricesTown(PhobosMessage message) =>
        message.place is Settlement { Destroyed: false, Faction: { IsPlayer: false } faction } town && !faction.HostileTo(Faction.OfPlayer) ? town : null;

    /// <summary>Why a town cannot hold its prices now, or null.</summary>
    public static string? HoldRefusal(Settlement town) => Held(town) ? "PhobosRadioReply_HoldAlready".Translate(town.LabelCap.Named("TOWN")).Resolve() : null;

    /// <summary>The town holds its prices for <see cref="HoldDays"/>; shown under the letter.</summary>
    public static void Hold(Settlement town, PhobosMessage letter)
    {
        if (HoldRefusal(town) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        holds.RemoveAll(hold => hold.town == town || hold.until <= Now);
        holds.Add(new PriceHold { town = town, until = Now + HoldDays * GenDate.TicksPerDay });
        PhobosMail.AddResult(letter, new MailResult(RadioResultDefOf.PhobosRadioResult_Held, HoldFavour * 100f, town.LabelCap, town, 0, HoldDays));
        if (Seen.Wants("radio.mail-answer", null, "hold")) Seen.Note("radio.mail-answer", null, town.LabelCap, "hold");
    }

    // ---- Thank the teacher ----

    /// <summary>A lesson's teacher, by its id, kept on the letter that brought it.</summary>
    public static void NoteTeacher(PhobosMessage letter, Thing content)
    {
        if (content is RecordedLesson { TeacherId.Length: > 0 } lesson) letter.data = MailFactsRule.Set(letter.data, FactTeacher, new[] { lesson.TeacherId });
    }

    /// <summary>The teacher of the lesson a letter brought, while they live and are the colony's; null otherwise.</summary>
    public static Pawn? TeacherOf(PhobosMessage letter) =>
        MailFactsRule.Get(letter.data, FactTeacher).FirstOrDefault() is { } id
            ? PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction.FirstOrDefault(pawn => pawn.ThingID == id) : null;

    /// <summary>Whether a reply has been sent on this letter already.</summary>
    public static bool Done(PhobosMessage letter, string what) => MailFactsRule.Get(letter.data, FactDone).Contains(what);

    static void MarkDone(PhobosMessage letter, string what) =>
        letter.data = MailFactsRule.Set(letter.data, FactDone, MailFactsRule.Get(letter.data, FactDone).Append(what));

    /// <summary>The teacher hears they were thanked: a mood, shown under the letter.</summary>
    public static void Thank(Pawn teacher, PhobosMessage letter)
    {
        if (Done(letter, "thank")) return;
        MarkDone(letter, "thank");
        ThoughtDef thought = HomeDataDefOf.PhobosRadio_ThankedForLesson;
        teacher.needs?.mood?.thoughts?.memories?.TryGainMemory(thought);
        PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Mood, thought.stages[0].baseMoodEffect, teacher.LabelShortCap, teacher.MapHeld?.Parent, 1, thought.durationDays));
        if (Seen.Wants("radio.mail-answer", teacher, "thank")) Seen.Note("radio.mail-answer", teacher, letter.subject, "thank");
    }

    // ---- Tell them how it went ----

    /// <summary>The counsellor's correspondence a letter came by, kept on it.</summary>
    public static void NotePair(PhobosMessage letter, PhobosCorrespondence pair) =>
        letter.data = MailFactsRule.Set(letter.data, FactPair, new[] { pair.id.ToString(System.Globalization.CultureInfo.InvariantCulture) });

    /// <summary>The correspondence a letter came by, while it lasts; null otherwise.</summary>
    public static PhobosCorrespondence? PairOf(PhobosMessage letter) =>
        MailFactsRule.Numbers(letter.data, FactPair).FirstOrDefault() is > 0 and var id ? Correspondences.WithId(id) : null;

    /// <summary>The counsellor hears how it went: they trust each other more, and the next answer is better for it. Shown under the letter.</summary>
    public static void Told(PhobosCorrespondence pair, PhobosMessage letter)
    {
        if (Done(letter, "told")) return;
        MarkDone(letter, "told");
        int was = pair.Stage;
        Correspondences.Closer(pair, ToldTrust);
        PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Trust, pair.Stage,
            "PhobosRadioReply_ToldResult".Translate((pair.other?.LabelShortCap ?? pair.otherName).Named("WHO"), pair.StageLabel.Named("STAGE")).Resolve(), letter.place));
        if (Seen.Wants("radio.mail-answer", pair.ours, "told")) Seen.Note("radio.mail-answer", pair.ours, "stage " + was + " to " + pair.Stage, "told");
    }

    // ---- Send something with the next one ----

    /// <summary>The small thing a home would send, with how many of it; null when its stores hold none.</summary>
    public static (ThingDef Thing, int Count)? Gift(Map home)
    {
        foreach (string name in GiftNames)
        {
            if (DefDatabase<ThingDef>.GetNamedSilentFail(name) is not { } def) continue;
            int have = Stacks.Count(Stored(home, def));
            if (have > 0) return (def, System.Math.Min(have, GiftMost));
        }
        return null;
    }

    static IEnumerable<Thing> Stored(Map home, ThingDef def) => home.listerThings.ThingsOfDef(def).Where(static thing => thing.IsInAnyStorage());

    /// <summary>Why nothing can go with the next letter now, or null.</summary>
    public static string? GiftRefusal(PhobosCorrespondence pair, Map home) =>
        pair.Fact(FactGift).Length > 0 ? "PhobosRadioReply_GiftWaiting".Translate((pair.other?.LabelShortCap ?? pair.otherName).Named("WHO")).Resolve()
        : Gift(home) == null ? "PhobosRadioReply_GiftNone".Translate(home.Parent.LabelCap.Named("HOME")).Resolve() : null;

    /// <summary>The small thing leaves the stores and goes with the next letter: they come a little closer, and their next letter thanks them for it.</summary>
    public static void SendGift(PhobosCorrespondence pair, Map home, PhobosMessage letter)
    {
        if (GiftRefusal(pair, home) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (Gift(home) is not { } gift) return;
        int sent = Stacks.Spend(Stored(home, gift.Thing).ToList(), gift.Count);
        string amount = WorldPost.Amount(gift.Thing, sent);
        pair.SetFact(FactGift, amount);
        Correspondences.Closer(pair, GiftTrust);
        PhobosMail.AddResult(letter, new MailResult(RadioResultDefOf.PhobosRadioResult_Sent, sent, amount, home.Parent, sent));
        if (Seen.Wants("radio.mail-answer", pair.ours, "gift")) Seen.Note("radio.mail-answer", pair.ours, amount, "gift");
    }

    /// <summary>What their next letter says first, thanking for what came; empty when nothing did. <see cref="Thanked"/> once it has gone.</summary>
    public static string GiftThanks(PhobosCorrespondence pair) =>
        pair.Fact(FactGift) is { Length: > 0 } gift ? "PhobosRadioPen_ThanksForGift".Translate(gift.Named("GIFT")).Resolve() : "";

    /// <summary>The thanks have gone: the next gift may follow.</summary>
    public static void Thanked(PhobosCorrespondence pair) => pair.SetFact(FactGift, "");
}
