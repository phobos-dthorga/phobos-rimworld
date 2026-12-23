using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Incidents;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What trust with a town's voice gives (Radio 0.268.0; docs/development/radio-mail-answers.md, MA14, the owner's card of 7 Dec 2026: "all that was offered and better prices too"),
/// stage by stage, as <c>PhobosMail_TieStages</c> words them: known, answers a fifth sooner; familiar, news sent unasked; trusted, word of a raid setting out from near them, and
/// they hold the colony's mail whatever their faction's goodwill; close, a small favour in that town's prices. A stage is read from the Framework's ties (<see cref="MailTies"/>),
/// faded by silence when read. A town's voice is its own: a town that changes hands keeps the tie with whoever now speaks for it.
/// <para>Cost: answer time, holding and prices ask one stage, a look along a short list. Once a game day, a pass over the ties for news unasked.</para>
/// </summary>
public static class TownPost
{
    /// <summary>The stages, by number, at which each gift begins [A].</summary>
    public const int SoonerFrom = 1, NewsFrom = 2, WarnsFrom = 3, HoldsFrom = 3, PricesFrom = 4;

    /// <summary>Days between news a town sends unasked [A].</summary>
    public const float NewsEveryDays = 15f;

    /// <summary>The close town's price favour, beside the game's own 2% for any settlement [A]: both buying and selling, at that town only.</summary>
    public const float PriceFavour = 0.03f;

    const string FactNewsAt = "newsAt";

    /// <summary>The stage the colony stands at with a town; nought for a place of the colony's own or none.</summary>
    public static int Stage(WorldObject? place) => place is Settlement { Faction.IsPlayer: false } town ? MailTies.Stage(town) : 0;

    /// <summary>How much of the usual answer time a town takes: a fifth less once it knows the colony (MA14), and by its size (MA19, Radio 0.269.0).</summary>
    public static float AnswerShare(MapParent far) => MailTieRule.AnswerShare(Stage(far) >= SoonerFrom ? 1 : 0) * SizeAnswerShare(far);

    /// <summary>A town's answer time by its size (MA19) [A]: a city within hours, a village when it can. One for a place that is no town.</summary>
    public static float SizeAnswerShare(MapParent far) => far is Settlement town && TownKinds.Of(town) is { } kind ? kind.Size switch
    {
        TownSize.Village => 1.4f,
        TownSize.LargeTown => 0.8f,
        TownSize.City => 0.6f,
        _ => 1f,
    } : 1f;

    /// <summary>How many levels a town's doctor and counsellor gain or lose by its size (Radio 0.273.0, MA19) [A]: a city has the best of them, a village whoever it has.</summary>
    public static int SizeLevels(MapParent far) => far is Settlement town && TownKinds.Of(town) is { } kind ? kind.Size switch
    {
        TownSize.Village => -1,
        TownSize.LargeTown => 1,
        TownSize.City => 3,
        _ => 0,
    } : 0;

    /// <summary>How much a gift counts for in a town by its size (MA19) [A]: twice in a village, half in a city, the same gift being a larger share of a small town's savings.</summary>
    public static float GiftShare(Settlement town) => TownKinds.Of(town)?.Size switch
    {
        TownSize.Village => 2f,
        TownSize.LargeTown => 0.75f,
        TownSize.City => 0.5f,
        _ => 1f,
    };

    /// <summary>How far from a town raiders may set out for it to see them go, in tiles [A].</summary>
    public const float WarnTiles = 30f;

    /// <summary>
    /// Holds a fresh storyteller raid back and warns of it, when a town the colony is trusted by lives near a town of the raiders' (MA14, trusted). The raid, its size and its way in stay
    /// the storyteller's: it is only held for the warning, as an ally's is. True when it was held (the caller skips it).
    /// </summary>
    public static bool TryHold(FiringIncident fi)
    {
        if (fi?.def == null || fi.parms == null || RaidHolds.Releasing || MailTies.All.Count == 0) return false;
        if (fi.def.Worker is not IncidentWorker_RaidEnemy || fi.parms.forced || fi.parms.quest != null) return false;
        if (fi.parms.target is not Map map || !map.IsPlayerHome) return false;
        if (!fi.def.Worker.CanFireNow(fi.parms)) return false;
        if (fi.parms.faction is not { IsPlayer: false } raiders || Warner(raiders) is not { } town) return false;
        RaidWarnings.Hold(fi, map, Word(map, raiders, town, RadioRulesDef.Current.radioRaidWarningHours, passing: false));
        return true;
    }

    /// <summary>A trusted town's word of a raid (Radio 0.546.0: shared with <see cref="RaidWarnings"/>). <paramref name="passing"/>: they saw the raiders go by.</summary>
    internal static RaidWarned Word(Map map, Faction raiders, Settlement town, float hours, bool passing) =>
        new("friend by letter", hours, RaidTells.Whose, "PhobosRadioTrust_RaidWarningLabel".Translate(),
            time => (passing ? "PhobosRadioTrust_RaidWarningPassing".Translate(town.LabelCap.Named("TOWN"), raiders.Name.Named("FACTION"), map.Parent.LabelCap.Named("COLONY"), time)
                : "PhobosRadioTrust_RaidWarning".Translate(town.LabelCap.Named("TOWN"), raiders.Name.Named("FACTION"), map.Parent.LabelCap.Named("COLONY"), time)).Resolve())
        {
            Noted = time =>
            {
                if (Seen.Wants("radio.trust-raid-warning", null)) Seen.Note("radio.trust-raid-warning", null, town.LabelCap + ", " + raiders.Name + ", " + time);
            },
        };

    /// <summary>A town that trusts the colony, of another faction than the raiders' and not at war with it, within <see cref="WarnTiles"/> of one of the raiders' towns.</summary>
    static Settlement? Warner(Faction raiders)
    {
        List<Settlement> theirs = TownsOf(raiders);
        return theirs.Count == 0 ? null : Trusted(raiders).FirstOrDefault(town => SeesThemGo(town, theirs));
    }

    internal static List<Settlement> TownsOf(Faction faction) => Find.WorldObjects.Settlements.Where(each => each.Faction == faction).ToList();

    /// <summary>Whether a town is near enough one of the raiders' towns to see them set out.</summary>
    internal static bool SeesThemGo(Settlement town, List<Settlement> theirs) => theirs.Any(each => WorldPlaces.TilesApart(each.Tile, town.Tile) <= WarnTiles);

    /// <summary>The towns that would warn the colony of these raiders: they trust it by letter, are not the raiders' own, and are not at war with it.</summary>
    internal static IEnumerable<Settlement> Trusted(Faction raiders)
    {
        foreach (MailTie tie in MailTies.All)
        {
            if (tie.b != null || tie.a is not Settlement { Destroyed: false, Faction: { IsPlayer: false } faction } town || faction == raiders || faction.HostileTo(Faction.OfPlayer)) continue;
            if (MailTies.Stage(tie) < WarnsFrom || !FactionDoctors.Talks(faction)) continue;
            yield return town;
        }
    }

    /// <summary>Whether a town holds the colony's mail whatever its faction's goodwill (MA14, trusted).</summary>
    public static bool Holds(Settlement town) => Stage(town) >= HoldsFrom || SatellitePasses.Holds(town);

    /// <summary>An answered exchange with a town, or the town's answer to a reply: one exchange's points, shown under <paramref name="letter"/> when a stage is reached.</summary>
    public static void Exchanged(Settlement town, PhobosMessage? letter = null) =>
        MailTies.Closer(town, null, PhobosMailTieStagesDef.Only.exchangePoints, letter);

    /// <summary>Once a game day: a familiar town sends its news unasked now and then, to the home nearest it with a station.</summary>
    internal static void Daily()
    {
        long now = Find.TickManager.TicksAbs;
        foreach (MailTie tie in MailTies.All.ToList())
        {
            if (tie.b != null || tie.a is not Settlement { Destroyed: false, Faction: { IsPlayer: false } faction } town || MailTies.Stage(tie) < NewsFrom || !FactionDoctors.Talks(faction)) continue;
            long last = MailFactsRule.Get(tie.data, FactNewsAt).FirstOrDefault() is { } text && long.TryParse(text, out long at) ? at : tie.lastAt;
            if (now - last < NewsEveryDays * GenDate.TicksPerDay) continue;
            if (Nearest(town) is not { } home) continue;
            tie.data = MailFactsRule.Set(tie.data, FactNewsAt, new[] { now.ToString(System.Globalization.CultureInfo.InvariantCulture) });
            TownNews.Unasked(town, home);
        }
        // Radio 0.272.0: towns' own promises to the colony.
        TownPromises.Daily();
        SatellitePasses.Daily();
        TownRadarReports.Daily();
        // Radio 0.282.0: soil readings sent to towns, and their harvests.
        SoilByPost.Daily();
        // Radio 0.303.0: a home with nobody to tend its sick asks another for a doctor (MA46).
        PersonRequests.Daily();
        // Radio 0.304.0: once a season, a letter round all the colony's homes (MA54).
        RoundLetters.Daily();
        // Radio 0.314.0 (MA52): a radar's day, and a jammer's week.
        MachineMail.Daily();
        // Radio 0.317.0 (MA48): towns offer to teach, or ask to send a youngster; apprentices learn.
        Apprentices.Daily();
        // Radio 0.318.0 (MA55): a town's notice to all in reach, and thanks when it is answered.
        Notices.Daily();
        WorkByPost.Daily();
        Prisoners.Daily();
        Referrals.Daily();
    }

    /// <summary>The colony's home nearest a town that has a station, or null.</summary>
    internal static Map? Nearest(Settlement town) => Find.Maps.Where(static map => map.IsPlayerHome && SatelliteMail.HasStation(map))
        .OrderBy(map => SpacePath.Apart(map.Tile, town.Tile)).FirstOrDefault();

    /// <summary>The trust stage's line on a town's card, with what it gives, or null for none.</summary>
    public static string? CardLine(Settlement town)
    {
        if (Stage(town) is not (> 0 and var stage)) return null;
        PhobosMailTieStagesDef stages = PhobosMailTieStagesDef.Only;
        return "PhobosRadioTrust_Card".Translate(stages.LabelOf(stage).Named("STAGE"), stages.stages[stage - 1].gives.Named("GIVES")).Resolve();
    }
}

/// <summary>
/// A close town's price favour (Radio 0.268.0, MA14): a postfix on <see cref="Settlement.TradePriceImprovementOffsetForPlayer"/>, the game's own 2% for trading with any settlement,
/// adding <see cref="TownPost.PriceFavour"/> at a town the colony is close with. The trade window, trade by radio and gifts all read it, so it shows as the game shows its own.
/// No other mod in the owner's list patches it (query-patches, 7 Dec 2026).
/// </summary>
[HarmonyPatch(typeof(Settlement), nameof(Settlement.TradePriceImprovementOffsetForPlayer), MethodType.Getter)]
internal static class Patch_Settlement_TradePriceFavour
{
    static void Postfix(Settlement __instance, ref float __result)
    {
        if (TownPost.Stage(__instance) >= TownPost.PricesFrom) __result += TownPost.PriceFavour;
        // Radio 0.271.0: a town holding its prices for the colony, after "Hold this for us" (MailAnswers).
        if (MailAnswers.Held(__instance)) __result += MailAnswers.HoldFavour;
    }
}
