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

/// <summary>
/// An apprentice (Radio 0.317.0; docs/development/radio-mail-answers.md, MA48). Now and then a town that knows the colony writes, by its size (MA19):
/// <list type="bullet">
/// <item><b>A city or large town offers to teach</b> one of ours a trade for a season. <b>We will send someone</b> promises a caravan there within
/// <see cref="ComeDays"/> days, kept when one stands at the town; then, each day a caravan of ours stays there, its colonist keenest on that trade learns
/// <see cref="DailyXp"/>, for up to <see cref="SeasonDays"/> days, and writes home as anybody on the road does. At the end the town writes that it is done.</item>
/// <item><b>A village asks to send a youngster</b> to learn here. <b>Yes, send them</b> brings the game's own friendly visitors from that village to the home, and the
/// village thinks better of the colony (<see cref="VillageGoodwill"/>).</item>
/// </list>
/// Nobody leaves the game's own places: the apprentice goes by the player's own caravan, and the youngster comes as the game's own visitors [A, a simplification].
/// <para>Cost: once a game day, a pass over the colony's ties with towns (a few dozen at most), and for each apprenticeship under way a look at the player's caravans.</para>
/// </summary>
public static class Apprentices
{
    /// <summary>The chance each day a familiar town writes, days before it writes again, days to come, days of learning, experience a day, and the village's goodwill [A].</summary>
    public const float OfferChance = 1f / 40f, AgainDays = 60f, ComeDays = 20f, SeasonDays = 15f, DailyXp = 1000f;
    public const int VillageGoodwill = 6, FromStage = TownPost.NewsFrom;

    /// <summary>The trades a town teaches [A].</summary>
    static IEnumerable<SkillDef> Trades => new[] { SkillDefOf.Crafting, SkillDefOf.Construction, SkillDefOf.Medicine, SkillDefOf.Cooking, SkillDefOf.Plants, SkillDefOf.Intellectual, SkillDefOf.Artistic };

    const string FactOffered = "apprOffered", FactSkill = "apprSkill", FactUntil = "apprUntil", FactWho = "apprWho", FactDays = "apprDays";
    const string FactTown = "apprTown", FactCity = "apprCity";

    static long Now => Find.TickManager.TicksAbs;

    public static bool Teaches(Settlement town) => TownKinds.Of(town)?.Size is TownSize.City or TownSize.LargeTown;

    internal static void Daily()
    {
        foreach (MailTie tie in MailTies.All.ToList())
        {
            if (tie.b != null || tie.a is not Settlement { Destroyed: false, Faction: { IsPlayer: false } faction } town || faction.HostileTo(Faction.OfPlayer) || !FactionDoctors.Talks(faction))
                continue;
            if (MailFactsRule.Get(tie.data, FactSkill).FirstOrDefault() is { } skillName) Learn(tie, town, skillName);
            else if (MailTies.Stage(tie) >= FromStage && Now - MailFactsRule.Long(tie.data, FactOffered) >= (long)(AgainDays * GenDate.TicksPerDay) && Rand.Chance(OfferChance))
                Write(tie, town);
        }
    }

    static void Write(MailTie tie, Settlement town)
    {
        if (TownPost.Nearest(town) is not { } home) return;
        bool city = Teaches(town);
        SkillDef skill = Trades.RandomElement();
        tie.data = MailFactsRule.SetLong(tie.data, FactOffered, Now);
        string data = MailFactsRule.Set("", FactTown, new[] { town.ID.ToString(CultureInfo.InvariantCulture) });
        data = MailFactsRule.Set(data, FactSkill, new[] { skill.defName });
        if (city) data = MailFactsRule.Set(data, FactCity, new[] { "yes" });
        var letter = new PhobosMessage(ApprenticeDefOf.PhobosRadio_Apprentice, MailGrade.Routine,
            (city ? "PhobosRadioApprentice_OfferSubject" : "PhobosRadioApprentice_AskSubject").Translate(town.LabelCap.Named("TOWN"), skill.label.Named("TRADE")).Resolve(),
            (city ? "PhobosRadioApprentice_OfferWords" : "PhobosRadioApprentice_AskWords").Translate(town.LabelCap.Named("TOWN"), skill.label.Named("TRADE"),
                ((int)SeasonDays).Named("DAYS")).Resolve()) { signed = town.LabelCap, data = data }.From(town).To(home.Parent);
        PhobosMail.Deliver(letter);
        if (Seen.Wants("radio.apprentice", null, city ? "offered" : "asked")) Seen.Note("radio.apprentice", null, town.LabelCap + ": " + skill.defName, city ? "offered" : "asked");
    }

    public static Settlement? TownOf(PhobosMessage letter)
    {
        if (letter.kind != ApprenticeDefOf.PhobosRadio_Apprentice) return null;
        int id = MailFactsRule.Numbers(letter.data, FactTown).FirstOrDefault();
        return Find.WorldObjects.Settlements.Find(town => town.ID == id) is { Destroyed: false, Faction: { IsPlayer: false } faction } found && !faction.HostileTo(Faction.OfPlayer) ? found : null;
    }

    public static bool FromCity(PhobosMessage letter) => MailFactsRule.Get(letter.data, FactCity).Count > 0;

    public static SkillDef? TradeOf(PhobosMessage letter) =>
        MailFactsRule.Get(letter.data, FactSkill).FirstOrDefault() is { } name ? DefDatabase<SkillDef>.GetNamedSilentFail(name) : null;

    // ---- A city teaches one of ours ----

    public static string? SendRefusal(Settlement town) => MailTies.Of(town) is { } tie && MailFactsRule.Get(tie.data, FactSkill).Count > 0
        ? "PhobosRadioApprentice_Already".Translate(town.LabelCap.Named("TOWN")).Resolve() : null;

    public static string PromiseWhat(Settlement town, SkillDef skill) =>
        "PhobosRadioApprentice_PromiseWhat".Translate(town.LabelCap.Named("TOWN"), skill.label.Named("TRADE")).Resolve();

    /// <summary>The colony will send someone: the town holds the place for <see cref="ComeDays"/> days and then for a season after.</summary>
    public static void Accepted(Settlement town, SkillDef skill)
    {
        if (SendRefusal(town) != null || MailTies.Of(town) is not { } tie) return;
        tie.data = MailFactsRule.Set(tie.data, FactSkill, new[] { skill.defName });
        tie.data = MailFactsRule.SetLong(tie.data, FactUntil, Now + (long)((ComeDays + SeasonDays) * GenDate.TicksPerDay));
        tie.data = MailFactsRule.Set(tie.data, FactDays, new[] { "0" });
        if (Seen.Wants("radio.apprentice", null, "accepted")) Seen.Note("radio.apprentice", null, town.LabelCap + ": " + skill.defName, "accepted");
    }

    /// <summary>A caravan of the player's that stands at the town now, or null.</summary>
    public static Caravan? CaravanAt(Settlement town) => Find.WorldObjects.Caravans.FirstOrDefault(caravan =>
        caravan.IsPlayerControlled && caravan.Tile == town.Tile && caravan.pather is not { Moving: true });

    /// <summary>A day at the town: whoever of the caravan there is keenest on the trade learns; at the season's end, or when the time is over, the town writes.</summary>
    static void Learn(MailTie tie, Settlement town, string skillName)
    {
        SkillDef? skill = DefDatabase<SkillDef>.GetNamedSilentFail(skillName);
        int days = MailFactsRule.Numbers(tie.data, FactDays).FirstOrDefault();
        bool over = skill == null || Now > MailFactsRule.Long(tie.data, FactUntil);
        if (!over && skill != null && CaravanAt(town) is { } caravan && Learner(caravan, skill, MailFactsRule.Numbers(tie.data, FactWho).FirstOrDefault()) is { } pawn)
        {
            pawn.skills!.Learn(skill, DailyXp, direct: true);
            tie.data = MailFactsRule.Set(tie.data, FactWho, new[] { pawn.thingIDNumber.ToString(CultureInfo.InvariantCulture) });
            tie.data = MailFactsRule.Set(tie.data, FactDays, new[] { (++days).ToString(CultureInfo.InvariantCulture) });
            if (Seen.Wants("radio.apprentice", pawn, "learned")) Seen.Note("radio.apprentice", pawn, town.LabelCap + ": " + skillName, "learned", new[] { new KeyValuePair<string, double>("xp", DailyXp) });
            over = days >= SeasonDays;
        }
        if (!over) return;
        Finished(town, skill, days, MailFactsRule.Numbers(tie.data, FactWho).FirstOrDefault());
        foreach (string fact in new[] { FactSkill, FactUntil, FactWho, FactDays }) tie.data = MailFactsRule.Set(tie.data, fact, System.Array.Empty<string>());
    }

    /// <summary>Whoever learns: the one who began, while they are in the caravan; else the colonist keenest on the trade, the least able first.</summary>
    static Pawn? Learner(Caravan caravan, SkillDef skill, int began)
    {
        List<Pawn> able = caravan.PawnsListForReading.Where(pawn => pawn.IsFreeColonist && pawn.skills?.GetSkill(skill) is { TotallyDisabled: false }).ToList();
        return able.FirstOrDefault(pawn => pawn.thingIDNumber == began)
            ?? able.OrderByDescending(pawn => (int)pawn.skills!.GetSkill(skill).passion).ThenBy(pawn => pawn.skills!.GetSkill(skill).Level).FirstOrDefault();
    }

    static void Finished(Settlement town, SkillDef? skill, int days, int who)
    {
        if (TownPost.Nearest(town) is not { } home || skill == null) return;
        string name = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists.FirstOrDefault(pawn => pawn.thingIDNumber == who)?.LabelShort
            ?? "PhobosRadioApprentice_Nobody".Translate().Resolve();
        var letter = new PhobosMessage(ApprenticeDefOf.PhobosRadio_Apprentice, MailGrade.Routine, "PhobosRadioApprentice_DoneSubject".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            (days > 0 ? "PhobosRadioApprentice_DoneWords" : "PhobosRadioApprentice_NeverWords").Translate(name.Named("WHO"), skill.label.Named("TRADE"), days.Named("DAYS"),
                town.LabelCap.Named("TOWN")).Resolve()) { signed = town.LabelCap }.From(town).To(home.Parent);
        PhobosMail.Deliver(letter);
        if (days > 0) TownPost.Exchanged(town, letter);
        if (Seen.Wants("radio.apprentice", null, "done")) Seen.Note("radio.apprentice", null, town.LabelCap + ": " + days + " days", "done");
    }

    /// <summary>Kept once a caravan of ours stands at the town.</summary>
    public static bool Arrived(MailPromise promise) => promise.to is Settlement town && CaravanAt(town) != null;

    // ---- A village sends a youngster here ----

    /// <summary>The village's youngster comes with the game's own friendly visitors; the village thinks better of the colony. False where the visit could not be made.</summary>
    public static bool Welcome(Settlement town, Map home, PhobosMessage letter)
    {
        var parms = new IncidentParms { target = home, faction = town.Faction, forced = true, points = StorytellerUtility.DefaultThreatPointsNow(home) };
        if (!IncidentDefOf.VisitorGroup.Worker.TryExecute(parms))
        {
            Messages.Message("PhobosRadioApprentice_NoVisit".Translate(town.LabelCap.Named("TOWN")), MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, VillageGoodwill, canSendMessage: false, canSendHostilityLetter: false);
        PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, VillageGoodwill, town.Faction.Name, town));
        TownPost.Exchanged(town, letter);
        if (Seen.Wants("radio.apprentice", null, "welcomed")) Seen.Note("radio.apprentice", null, town.LabelCap, "welcomed");
        return true;
    }
}

/// <summary>An apprentice promised to a city: kept when a caravan of ours stands there.</summary>
public sealed class RadioPromiseApprentice : PhobosMailPromiseWorker
{
    public override bool Kept(MailPromise promise) => Apprentices.Arrived(promise);
}

[DefOf]
public static class ApprenticeDefOf
{
    public static PhobosMailKindDef PhobosRadio_Apprentice = null!;
    public static PhobosMailPromiseDef PhobosRadio_PromiseApprentice = null!;

    static ApprenticeDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ApprenticeDefOf));
}
