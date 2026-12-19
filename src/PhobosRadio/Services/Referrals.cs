using System.Globalization;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a town's patient has (Radio 0.322.0, MA49): the words of each are keyed.</summary>
public enum ReferralAilment
{
    Fever,
    Wound,
    Infection,
    Lungs,
}

/// <summary>
/// A referral the other way (Radio 0.322.0; docs/development/radio-mail-answers.md, MA49): a patient's readings, turned round. Now and then a friendly town that talks, whose
/// doctor knows clearly less than the best at the colony's home nearest it (<see cref="ReferralRule.Writes"/>; their level is <see cref="MailedAdvice.LevelAt(Settlement)"/>),
/// writes with a patient's readings. <b>Send our advice</b> answers by letter: our doctor learns from the case, and some days later the town writes how the patient fared, at
/// <see cref="ReferralRule.Lives"/>. If they lived, goodwill and a closer tie; if not, a sad letter and nothing taken. The patient is never a pawn of the game's
/// [<b>a simplification</b>]: a letter's worth of a person.
/// <para>Cost: once a game day, a chance; when it falls, a look over the world's towns for one near a home. Then once a day a pass over the kept referrals waiting on news (a few).</para>
/// </summary>
public static class Referrals
{
    /// <summary>The chance a day, the days between letters, the reach in tiles, our doctor's experience from a case, the days until news, and goodwill if they live [A].</summary>
    public const float DailyChance = 1f / 20f, EveryDays = 12f, ReachTiles = 30f, LearnExperience = 800f;
    public const int NewsFirstDay = 3, NewsLastDay = 6, LivedGoodwill = 4;

    const string FactTown = "referTown", FactAilment = "referAilment", FactTheirs = "referTheirs", FactOurs = "referOurs", FactDue = "referDue", FactFate = "referFate";
    const string DoneAdvise = "referAdvise";

    static long lastAt;
    static Game? lastGame;

    internal static void Daily()
    {
        News();
        if (lastGame != Current.Game) (lastGame, lastAt) = (Current.Game, LastKept());
        long now = Find.TickManager.TicksAbs;
        if (now - lastAt < (long)(EveryDays * GenDate.TicksPerDay) || !Rand.Chance(DailyChance)) return;
        Settlement? town = Find.WorldObjects.Settlements.Where(static town => town.Faction is { IsPlayer: false } faction && !faction.HostileTo(Faction.OfPlayer) && FactionDoctors.Talks(faction)
                && TownPost.Nearest(town) is { } home && WorldPlaces.TilesApart(home.Tile, town.Tile) <= ReachTiles
                && MailedAdvice.LevelAt(town) is > 0 and var theirs && ReferralRule.Writes(MailedAdvice.LevelAt(home), theirs)).RandomElementWithFallback();
        if (town == null || TownPost.Nearest(town) is not { } near) return;
        lastAt = now;
        var ailment = (ReferralAilment)Rand.Range(0, 4);
        int theirLevel = MailedAdvice.LevelAt(town);
        string data = MailFactsRule.Set("", FactTown, new[] { town.ID.ToString(CultureInfo.InvariantCulture) });
        data = MailFactsRule.Set(data, FactAilment, new[] { ailment.ToString() });
        data = MailFactsRule.Set(data, FactTheirs, new[] { theirLevel.ToString(CultureInfo.InvariantCulture) });
        var letter = new PhobosMessage(ReferralDefOf.PhobosRadio_Referral, MailGrade.Priority, "PhobosRadioReferral_Subject".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            "PhobosRadioReferral_Words".Translate(town.LabelCap.Named("TOWN"), AilmentText(ailment).Named("AILMENT")).Resolve()) { signed = town.LabelCap, data = data }.From(town).To(near.Parent);
        PhobosMail.Deliver(letter);
        if (Seen.Wants("radio.referral", null, "asked")) Seen.Note("radio.referral", null, town.LabelCap + ": " + ailment, "asked");
    }

    static string AilmentText(ReferralAilment ailment) => ailment switch
    {
        ReferralAilment.Fever => "PhobosRadioReferral_Fever".Translate().Resolve(),
        ReferralAilment.Wound => "PhobosRadioReferral_Wound".Translate().Resolve(),
        ReferralAilment.Infection => "PhobosRadioReferral_Infection".Translate().Resolve(),
        _ => "PhobosRadioReferral_Lungs".Translate().Resolve(),
    };

    static long LastKept()
    {
        foreach (PhobosMessage message in PhobosMail.Messages.Reverse())
            if (message.kind == ReferralDefOf.PhobosRadio_Referral) return message.arrivedAt;
        return 0;
    }

    public static Settlement? TownOf(PhobosMessage letter)
    {
        if (letter.kind != ReferralDefOf.PhobosRadio_Referral) return null;
        int id = MailFactsRule.Numbers(letter.data, FactTown).FirstOrDefault();
        return Find.WorldObjects.Settlements.Find(town => town.ID == id) is { Destroyed: false, Faction: { IsPlayer: false } faction } found && !faction.HostileTo(Faction.OfPlayer) ? found : null;
    }

    static int TheirLevel(PhobosMessage letter) => MailFactsRule.Numbers(letter.data, FactTheirs).FirstOrDefault();

    /// <summary>The chance the patient lives on the advice of this home's best doctor.</summary>
    public static double Chance(PhobosMessage letter, Map home) => ReferralRule.Lives(MailedAdvice.LevelAt(home), TheirLevel(letter));

    public static string? Refusal(PhobosMessage letter, Map home) =>
        MailAnswers.Done(letter, DoneAdvise) ? "PhobosRadioReferral_Answered".Translate().Resolve()
        : MailedAdvice.DoctorAt(home) == null ? "PhobosRadioReferral_NoDoctor".Translate().Resolve()
        : null;

    /// <summary>Our advice has gone: our doctor learns from the case, and the town will write of the patient in a few days.</summary>
    public static void Advise(PhobosMessage letter, Map home)
    {
        if (Refusal(letter, home) != null || MailedAdvice.DoctorAt(home) is not { } doctor) return;
        doctor.skills.Learn(SkillDefOf.Medicine, LearnExperience, direct: true);
        int level = doctor.skills.GetSkill(SkillDefOf.Medicine).Level;
        long due = Find.TickManager.TicksAbs + Rand.RangeInclusive(NewsFirstDay, NewsLastDay) * (long)GenDate.TicksPerDay;
        letter.data = MailFactsRule.Set(letter.data, FactOurs, new[] { level.ToString(CultureInfo.InvariantCulture) });
        letter.data = MailFactsRule.SetLong(letter.data, FactDue, due);
        MailAnswers.MarkDone(letter, DoneAdvise);
        if (Seen.Wants("radio.referral", doctor, "advised"))
            Seen.Note("radio.referral", doctor, doctor.LabelShort + ", level " + level, "advised", new[] { new System.Collections.Generic.KeyValuePair<string, double>("experience", LearnExperience) });
    }

    /// <summary>Once a game day: news of each patient advised on whose days are up.</summary>
    static void News()
    {
        long now = Find.TickManager.TicksAbs;
        foreach (PhobosMessage letter in PhobosMail.Messages.ToList())
        {
            if (letter.kind != ReferralDefOf.PhobosRadio_Referral || MailFactsRule.Long(letter.data, FactDue) is not (> 0 and var due) || due > now
                || MailFactsRule.Get(letter.data, FactFate).Count > 0) continue;
            if (TownOf(letter) is not { } town)
            {
                letter.data = MailFactsRule.Set(letter.data, FactFate, new[] { "gone" });
                continue;
            }
            int ours = MailFactsRule.Numbers(letter.data, FactOurs).FirstOrDefault();
            bool lived = Rand.Chance((float)ReferralRule.Lives(ours, TheirLevel(letter)));
            letter.data = MailFactsRule.Set(letter.data, FactFate, new[] { lived ? "lived" : "died" });
            if ((TownPost.Nearest(town)?.Parent ?? letter.home) is not { } to) continue;
            // A plain letter, so it offers no advice of its own.
            var news = new PhobosMessage(RadioMailDefOf.PhobosRadio_Letter, MailGrade.Routine,
                "PhobosRadioReferral_NewsSubject".Translate(town.LabelCap.Named("TOWN")).Resolve(),
                (lived ? "PhobosRadioReferral_Lived".Translate(town.LabelCap.Named("TOWN"), LivedGoodwill.Named("GOODWILL"))
                    : "PhobosRadioReferral_Died".Translate(town.LabelCap.Named("TOWN"))).Resolve())
                { signed = town.LabelCap }.From(town).To(to);
            PhobosMail.Deliver(news);
            if (lived)
            {
                town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, LivedGoodwill, canSendMessage: true, canSendHostilityLetter: false);
                PhobosMail.AddResult(news, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, LivedGoodwill, town.Faction.Name, town));
                TownPost.Exchanged(town, news);
            }
            if (Seen.Wants("radio.referral", null, lived ? "lived" : "died")) Seen.Note("radio.referral", null, town.LabelCap, lived ? "lived" : "died");
        }
    }
}

[DefOf]
public static class ReferralDefOf
{
    public static PhobosMailKindDef PhobosRadio_Referral = null!;

    static ReferralDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ReferralDefOf));
}
