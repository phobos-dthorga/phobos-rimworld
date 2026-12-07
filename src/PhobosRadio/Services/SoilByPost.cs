using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.Soil;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Soil and seed by post (Radio 0.282.0; docs/development/radio-mail-answers.md, MA21), only where something keeps soil readings (D'thorga Farming, through D'thorga Framework's
/// <see cref="FieldAdvice"/>). On a town's news, the colony may **send its soil readings and its best grower's advice**: for a season the town's next good harvest is likelier, the
/// better the grower the likelier, and if it comes the town has a good year (its savings grow, its news says so, its letter tells of it) and remembers who helped. A town on rich land
/// may be **asked for its own growers' advice**: for a season the colony's cared-for fields at that home give a little more.
/// Both are kept on the town's tie as facts, so nothing new is saved.
/// <para>Cost: the replies are worked out only when Answer is pressed; once a game day, a look along the short list of ties for those helped; the fields' help, a look in a small
/// table at each harvest, made again from the ties after a load, a day's pass or a new ask.</para>
/// </summary>
public static class SoilByPost
{
    /// <summary>How long help counts, either way: a season of fifteen days [A].</summary>
    public const int SeasonDays = 15;
    /// <summary>The chance the town's good harvest comes within the season: the least, what each level of the grower adds, and the most [A].</summary>
    public const float LeastOdds = 0.25f, OddsPerLevel = 0.03f, MostOdds = 0.85f;
    /// <summary>Goodwill when the good harvest comes, and what a town's advice adds to the colony's cared-for fields' harvest [A].</summary>
    public const int HarvestGoodwill = 3;
    public const float AdviceShare = 0.08f;
    /// <summary>The least closeness by letters at which a town gives its advice: it must know the colony a little.</summary>
    public const int AdviceFrom = 1;

    /// <summary>Kept on the town's tie: when the readings went, their odds, and the letter they answered; when the town's advice ends, and for which home.</summary>
    const string FactSentAt = "soilAt", FactOdds = "soilOdds", FactLetter = "soilLetter", FactAdviceUntil = "adviceUntil", FactAdviceHome = "adviceHome";

    static long Now => Find.TickManager.TicksAbs;
    static long Season => (long)SeasonDays * GenDate.TicksPerDay;

    static long LongOf(MailTie tie, string fact) =>
        MailFactsRule.Get(tie.data, fact).FirstOrDefault() is { } text && long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long at) ? at : 0L;

    static void SetFact(MailTie tie, string fact, string value) => tie.data = MailFactsRule.Set(tie.data, fact, value.Length > 0 ? new[] { value } : System.Array.Empty<string>());

    static string Text(long value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Whether letters can carry the fields at all: something keeps soil readings.</summary>
    public static bool Offered => FieldAdvice.Kept;

    /// <summary>The town a letter came from, if it is one that may be written to about fields: standing, friendly and talking.</summary>
    public static Settlement? TownOf(PhobosMessage letter) =>
        letter.place is Settlement { Destroyed: false, Faction: { IsPlayer: false } faction } town && !faction.HostileTo(Faction.OfPlayer) && FactionDoctors.Talks(faction) ? town : null;

    // ---- Our readings, to them ----

    /// <summary>The chance the town's good harvest comes, by the grower who writes.</summary>
    public static float OddsFor(Pawn? grower) =>
        grower?.skills?.GetSkill(SkillDefOf.Plants) is { } skill ? UnityEngine.Mathf.Clamp(LeastOdds + OddsPerLevel * skill.Level, LeastOdds, MostOdds) : LeastOdds;

    /// <summary>Why the readings cannot go, or null: no field tested lately, nobody to write the advice, or help already on its way this season.</summary>
    public static string? SendRefusal(Settlement town, Map home, out Pawn? grower)
    {
        grower = MailAnswers.BestAt(home, SkillDefOf.Plants);
        if (FieldAdvice.Readings(home) == 0) return "PhobosRadioSoil_NoReadings".Translate(FieldAdvice.ReadingDays.Named("DAYS")).Resolve();
        if (grower == null) return "PhobosRadioSoil_NoGrower".Translate().Resolve();
        if (MailTies.Of(town) is { } tie && Now - LongOf(tie, FactSentAt) < Season) return "PhobosRadioSoil_AlreadySent".Translate(town.LabelCap.Named("TOWN")).Resolve();
        return null;
    }

    /// <summary>The readings and the grower's advice go: for a season, the town's good harvest is likelier.</summary>
    public static void Send(Settlement town, Map home, PhobosMessage letter)
    {
        if (SendRefusal(town, home, out Pawn? grower) != null) return;
        float odds = OddsFor(grower);
        MailTies.Closer(town, null, PhobosMailTieStagesDef.Only.exchangePoints, letter);
        MailTie tie = MailTies.Of(town)!;
        SetFact(tie, FactSentAt, Text(Now));
        SetFact(tie, FactOdds, ((int)(odds * 100f)).ToString(CultureInfo.InvariantCulture));
        SetFact(tie, FactLetter, letter.id.ToString(CultureInfo.InvariantCulture));
        MailAnswers.MarkDone(letter, "soil");
        PhobosMail.AddResult(letter, new MailResult(RadioResultDefOf.PhobosRadioResult_Sent, FieldAdvice.Readings(home),
            "PhobosRadioSoil_SentResult".Translate(town.LabelCap.Named("TOWN"), grower!.LabelShort.Named("WHO")).Resolve(), town));
        if (Seen.Wants("radio.soil-post", null, "sent")) Seen.Note("radio.soil-post", null, town.LabelCap + ": odds " + odds.ToString("0.00", CultureInfo.InvariantCulture), "sent");
    }

    /// <summary>Once a game day: a town helped this season may have its good harvest today, at the day's share of its odds; past the season, the help is spent.</summary>
    internal static void Daily()
    {
        adviceUntil = null;
        foreach (MailTie tie in MailTies.All.ToList())
        {
            long sent = LongOf(tie, FactSentAt);
            if (sent == 0 || tie.b != null) continue;
            if (Now - sent > Season || tie.a is not Settlement { Destroyed: false } town)
            {
                SetFact(tie, FactSentAt, "");
                continue;
            }
            float odds = MailFactsRule.Numbers(tie.data, FactOdds).FirstOrDefault() / 100f;
            if (!Rand.Chance(DailyChanceRule.Daily(odds, SeasonDays))) continue;
            SetFact(tie, FactSentAt, "");
            Harvest(town, MailFactsRule.Numbers(tie.data, FactLetter).FirstOrDefault());
        }
    }

    /// <summary>The good harvest comes: the town's good year, remembered and told; the goodwill and the closeness, shown on the letter that sent the readings.</summary>
    static void Harvest(Settlement town, int letterId)
    {
        TownEvent? happened = TownHappenings.Happen(town, RadioSoilDefOf.PhobosRadio_PastPlaySoilHarvest);
        PhobosMessage? letter = letterId > 0 ? PhobosMail.WithId(letterId) : null;
        if (town.Faction is { } faction && !faction.HostileTo(Faction.OfPlayer))
        {
            faction.TryAffectGoodwillWith(Faction.OfPlayer, HarvestGoodwill, canSendMessage: false, canSendHostilityLetter: false);
            if (letter != null) PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, HarvestGoodwill, faction.Name, town));
        }
        MailTies.Closer(town, null, PhobosMailTieStagesDef.Only.promisePoints, letter);
        if (letter != null)
            PhobosMail.AddResult(letter, new MailResult(RadioSoilDefOf.PhobosRadioResult_Harvest, 1, town.LabelCap, town));
        if (Seen.Wants("radio.soil-post", null, "harvest")) Seen.Note("radio.soil-post", null, town.LabelCap + (happened == null ? " (saves for nothing)" : ""), "harvest");
    }

    // ---- Their advice, to us ----

    /// <summary>Whether a town's land is rich enough that its growers' advice is worth asking for.</summary>
    public static bool RichLand(Settlement town) => LandQuality.Of(town.Tile) is double score && LandQualityRule.Grade(score) >= TownNews.RichGrade;

    /// <summary>Why the town will not advise, or null: it does not know the colony well enough, or its advice is already being followed at this home.</summary>
    public static string? AdviceRefusal(Settlement town, Map home)
    {
        if (TownPost.Stage(town) < AdviceFrom) return "PhobosRadioSoil_NotFamiliar".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (HelpOn(home) > 0f) return "PhobosRadioSoil_AdviceAlready".Translate().Resolve();
        return null;
    }

    /// <summary>The town's growers' advice holds from now: for a season, the colony's cared-for fields at this home give a little more.</summary>
    public static void Ask(Settlement town, Map home, PhobosMessage letter)
    {
        if (AdviceRefusal(town, home) != null || MailTies.Of(town) is not { } tie) return;
        SetFact(tie, FactAdviceUntil, Text(Now + Season));
        SetFact(tie, FactAdviceHome, home.Parent.ID.ToString(CultureInfo.InvariantCulture));
        MailAnswers.MarkDone(letter, "advice");
        adviceUntil = null;
        PhobosMail.AddResult(letter, new MailResult(RadioSoilDefOf.PhobosRadioResult_GrowersAdvice, AdviceShare * 100f, home.Parent.LabelCap, home.Parent, 0, SeasonDays));
        if (Seen.Wants("radio.soil-post", null, "advice")) Seen.Note("radio.soil-post", null, town.LabelCap + " to " + home.Parent.LabelCap, "advice");
    }

    /// <summary>What a town's advice adds to a harvest at this home now, for D'thorga Farming: the best of the towns advising it, while their season lasts.</summary>
    internal static float HelpOn(Map map)
    {
        if (map.Parent == null) return 0f;
        if (adviceUntil == null || adviceGame != Current.Game)
        {
            adviceUntil = new Dictionary<int, long>();
            adviceGame = Current.Game;
            foreach (MailTie tie in MailTies.All)
            {
                long until = tie.b == null ? LongOf(tie, FactAdviceUntil) : 0L;
                int home = until > 0 ? MailFactsRule.Numbers(tie.data, FactAdviceHome).FirstOrDefault() : 0;
                if (home != 0 && (!adviceUntil.TryGetValue(home, out long held) || held < until)) adviceUntil[home] = until;
            }
        }
        return adviceUntil.TryGetValue(map.Parent.ID, out long ends) && ends > Now ? AdviceShare : 0f;
    }

    /// <summary>Each home's advice, until when: read from the ties at the first harvest after a load, a day's pass or a new ask, since a combine asks once a plant.</summary>
    static Dictionary<int, long>? adviceUntil;
    static Game? adviceGame;
}

/// <summary>Registers a town's growers' advice with D'thorga Framework at start-up, for D'thorga Farming's fields (Radio 0.282.0, MA21).</summary>
[StaticConstructorOnStartup]
static class SoilByPostStartup
{
    static SoilByPostStartup() => FieldAdvice.HelpOn = SoilByPost.HelpOn;
}

[DefOf]
public static class RadioSoilDefOf
{
    public static Phobos.Radio.PhobosTownEventDef PhobosRadio_PastPlaySoilHarvest = null!;
    public static PhobosMailResultDef PhobosRadioResult_Harvest = null!;
    public static PhobosMailResultDef PhobosRadioResult_GrowersAdvice = null!;

    static RadioSoilDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioSoilDefOf));
}
