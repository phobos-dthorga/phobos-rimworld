using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Forecasts;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Frost forecasts as a trade (WF2 to WF6; docs/development/living-economy-next.md, Radio 0.381.0). Each evening a home whose weather station reads
/// temperatures tells each town that takes its forecasts whether a frost comes before the town's next day: a frost it sees inside its horizon
/// (<see cref="ForecastTradeRule.Sees"/>), else a calm night, or nothing when the radio cannot reach the town. The living economy's day then
/// holds the word to what came: a warned frost costs the town half, and the silver it saved is measured at the quadrum's turn. A town the
/// colony's free warnings saved (MA33's, measured now in place of a roll) may write to ask for them every evening, for a flat fee a year.
/// Needs the living economy on: without it no harvest is measured, so nothing is saved or paid.
/// <para>Cost: an evening pass over the subscribers (a handful) at each home with a station; a dictionary look at each town's daily sample.</para>
/// </summary>
public static class ForecastTrade
{
    /// <summary>Silver a point of goodwill stands for, when a town pays its fee in goodwill (the agent's figure), and the most it gives.</summary>
    const int SilverPerGoodwill = 20, MostGoodwill = 8;

    static GameComponent_PhobosEconomy? Store => RadioMod.Settings.livingEconomy ? GameComponent_PhobosEconomy.Current : null;

    public static ForecastSubscription? Of(Settlement town) => Store?.Forecasts.FirstOrDefault(sub => sub.town == town.ID);

    static Settlement? TownOf(int id) => Find.WorldObjects.Settlements.FirstOrDefault(town => town.ID == id && !town.Destroyed);

    // ---- The evening's word (WF2, WF3, WF6) ----

    /// <summary>A home's evening look: every town that takes its forecasts is told of the night before its next day.</summary>
    internal static void Evening(Map map)
    {
        if (Store is not { } store || store.Forecasts.Count == 0 || !map.IsPlayerHome || map.GetComponent<MapComponent_PhobosForecast>() is not { } station) return;
        double[] skills = Forecast.SkillsOf(station);
        List<RelayNode> ends = FactionDoctors.StationEnds(map);
        foreach (ForecastSubscription sub in store.Forecasts.ToList())
            if (TownOf(sub.town) is { } town) Tell(store, town, map, skills, ends, subscribed: true);
    }

    /// <summary>
    /// The free word a home sends on to a town downwind when it foresees a frost of its own (MA33): a frost warning only, and only if the station sees
    /// that town's frost and reaches it. Whether it saved anything is measured by the economy, not rolled. Whether it was sent.
    /// </summary>
    internal static bool SendOn(Settlement town, Map map)
    {
        if (Store is not { } store || map.GetComponent<MapComponent_PhobosForecast>() is not { } station) return false;
        return Tell(store, town, map, Forecast.SkillsOf(station), FactionDoctors.StationEnds(map), subscribed: false) == ForecastTold.Frost;
    }

    static ForecastTold Tell(GameComponent_PhobosEconomy store, Settlement town, Map home, double[] skills, List<RelayNode> ends, bool subscribed)
    {
        // The town's next day is sampled at its own hour (LivingEconomy.Hourly): the word covers the night before it.
        int hourNow = Find.TickManager.TicksGame / GenDate.TicksPerHour % GenDate.HoursPerDay;
        int hoursAhead = (town.ID % GenDate.HoursPerDay - hourNow + GenDate.HoursPerDay) % GenDate.HoursPerDay;
        if (hoursAhead == 0) hoursAhead = GenDate.HoursPerDay;
        int at = Find.TickManager.TicksAbs - Find.TickManager.TicksGame % GenDate.TicksPerHour + hoursAhead * GenDate.TicksPerHour;
        RadioRulesDef rules = RadioRulesDef.Current;
        bool reached = SettlementRadios.EndOf(town) is { } end && ends.Exists(station => LinkBudgetService.EvaluateWorld(station, end, rules) is { Outcome: >= LinkOutcome.Marginal });
        ForecastTold told;
        if (!reached) told = ForecastTold.Silent;
        else
        {
            // The truth for that day, as the economy will measure it, with the world's conditions as they are tonight: one that starts after is the
            // forecast's honest miss (WF, "a promised calm night that froze").
            float offset = Find.World.gameConditionManager.ActiveConditions.Sum(static condition => condition.TemperatureOffset());
            float real = GenTemperature.GetTemperatureFromSeasonAtTile(at, town.Tile) + Find.World.tileTemperatures.OffsetFromDailyRandomVariation(town.Tile, at) + offset;
            bool frost = EconomyRule.FrostKill(real, LivingEconomy.F) > 0f;
            told = frost && ForecastTradeRule.Sees(skills, hoursAhead, WorldPlaces.TilesApart(home.Tile, town.Tile)) ? ForecastTold.Frost : ForecastTold.Calm;
        }
        if (!subscribed && told != ForecastTold.Frost) return told;
        store.Told[town.ID] = (at, told);
        if (told == ForecastTold.Frost)
        {
            RadioLog.Add(RadioLogKind.World, "PhobosForecastTrade_Warned".Translate(home.Parent.LabelCap.Named("HOME"), town.LabelCap.Named("TOWN")).Resolve());
            if (Seen.Wants("radio.forecast-warned", null, subscribed ? "subscriber" : "free"))
                Seen.Note("radio.forecast-warned", null, town.LabelCap, subscribed ? "subscriber" : "free", new[] { new KeyValuePair<string, double>("hours", hoursAhead) });
        }
        return told;
    }

    /// <summary>The word a town had for the day being sampled now, taken once (the economy's daily sample asks).</summary>
    internal static ForecastTold TakeTold(GameComponent_PhobosEconomy store, Settlement town, int abs)
    {
        if (store.Told.Count == 0 || !store.Told.TryGetValue(town.ID, out var word)) return ForecastTold.None;
        if (abs < word.At - GenDate.TicksPerHour) return ForecastTold.None;
        store.Told.Remove(town.ID);
        return abs - word.At < GenDate.TicksPerHour ? word.Told : ForecastTold.None;
    }

    /// <summary>A subscriber's day held to its word (WF5).</summary>
    internal static void Came(GameComponent_PhobosEconomy store, Settlement town, ForecastTold told, bool frosted)
    {
        if (store.Forecasts.FirstOrDefault(sub => sub.town == town.ID) is not { } sub) return;
        int before = sub.misses;
        ForecastTradeRule.Record(sub, told, frosted);
        if (sub.misses > before && Seen.Wants("radio.forecast-missed", null)) Seen.Note("radio.forecast-missed", null, town.LabelCap, told.ToString());
    }

    // ---- What it saved, and the letter it brings (WF3, WF2) ----

    /// <summary>
    /// The quadrum's turn measured what the warnings saved a town, in silver of output: a subscriber counts it towards its year; a town the free
    /// warnings saved remembers it, is the warmer for it, and, if it was not asked this year, writes to ask for the forecasts every evening.
    /// </summary>
    internal static void Saved(GameComponent_PhobosEconomy store, Settlement town, double silver)
    {
        if (silver <= 0) return;
        if (store.Forecasts.FirstOrDefault(sub => sub.town == town.ID) is { } sub)
        {
            sub.savedNow += silver;
            if (Seen.Wants("radio.forecast-saved", null, "subscriber"))
                Seen.Note("radio.forecast-saved", null, town.LabelCap, "subscriber", new[] { new KeyValuePair<string, double>("silver", silver) });
            return;
        }
        TownHappenings.Happen(town, WeatherDefOf.PhobosRadio_PastPlayFrostSaved);
        town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, WeatherByRadio.FrostGoodwill, canSendMessage: false, canSendHostilityLetter: false);
        MailTies.Closer(town, null, PhobosMailTieStagesDef.Only.promisePoints);
        string text = "PhobosRadioWeather_FrostSaved".Translate(town.LabelCap.Named("TOWN"), ((int)silver).Named("SILVER"), WeatherByRadio.FrostGoodwill.Named("GOODWILL")).Resolve();
        Messages.Message(text, town, MessageTypeDefOf.PositiveEvent);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.frost-sent-on", null, "saved"))
            Seen.Note("radio.frost-sent-on", null, town.LabelCap, "saved", new[] { new KeyValuePair<string, double>("silver", silver) });
        int year = GameComponent_PhobosEconomy.YearOf(store.Quadrum);
        if (store.Asked.TryGetValue(town.ID, out int asked) && asked >= year || town.Faction.HostileTo(Faction.OfPlayer)) return;
        store.Asked[town.ID] = year;
        Ask(town, silver);
    }

    static void Ask(Settlement town, double silver)
    {
        int fee = FeeOf(town);
        var letter = (ChoiceLetter_PhobosForecastAsk)LetterMaker.MakeLetter(ForecastTradeDefOf.PhobosRadio_ForecastAsk);
        letter.Set(town, "PhobosForecastTrade_AskLabel".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            "PhobosForecastTrade_AskText".Translate(town.LabelCap.Named("TOWN"), ((int)silver).Named("SILVER"), PayText(town, fee).Named("FEE")).Resolve());
        letter.EndsAt(Find.TickManager.TicksGame + GenDate.TicksPerDay * 7);
        Find.LetterStack.ReceiveLetter(letter);
        if (Seen.Wants("radio.forecast-asked", null)) Seen.Note("radio.forecast-asked", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("fee", fee) });
    }

    /// <summary>Why the colony cannot take a town on now, or null.</summary>
    public static string? AcceptRefusal(Settlement? town) =>
        town is not { Destroyed: false } ? "PhobosForecastTrade_TownGone".Translate().Resolve()
        : Store is not { } store ? "PhobosForecastTrade_NoEconomy".Translate().Resolve()
        : store.Forecasts.Any(sub => sub.town == town.ID) ? "PhobosForecastTrade_Already".Translate(town.LabelCap.Named("TOWN")).Resolve()
        : null;

    /// <summary>The colony says yes: the town takes the forecasts from tonight and pays its first year's fee now.</summary>
    public static void Accept(Settlement town)
    {
        if (AcceptRefusal(town) != null || Store is not { } store) return;
        int year = GameComponent_PhobosEconomy.YearOf(GameComponent_PhobosEconomy.QuadrumNow);
        var sub = new ForecastSubscription { town = town.ID, since = year };
        ForecastTradeRule.NewYear(sub, year, FeeOf(town));
        store.Forecasts.Add(sub);
        store.Changed();
        string text = "PhobosForecastTrade_Taken".Translate(town.LabelCap.Named("TOWN"), Pay(town, sub.fee).Named("PAID")).Resolve();
        Messages.Message(text, town, MessageTypeDefOf.PositiveEvent);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.forecast-taken", null)) Seen.Note("radio.forecast-taken", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("fee", sub.fee) });
    }

    /// <summary>The colony says no; the town does not ask again this year.</summary>
    public static void Decline(Settlement town) =>
        Messages.Message("PhobosForecastTrade_Declined".Translate(town.LabelCap.Named("TOWN")).Resolve(), town, MessageTypeDefOf.NeutralEvent, historical: false);

    // ---- The year's turn (WF4, WF5) ----

    /// <summary>
    /// The year turns: each subscription that ends says why (too many misses, or nothing saved in two years); each that goes on pays its fee for the
    /// new year. A town that has fallen is let go quietly.
    /// </summary>
    internal static void YearTurned(GameComponent_PhobosEconomy store, int closedYear)
    {
        foreach (ForecastSubscription sub in store.Forecasts.ToList())
        {
            if (TownOf(sub.town) is not { } town)
            {
                store.Forecasts.Remove(sub);
                continue;
            }
            string text;
            if (ForecastTradeRule.Ends(sub, closedYear) is { } why)
            {
                store.Forecasts.Remove(sub);
                text = (why == "misses" ? "PhobosForecastTrade_EndedMisses" : "PhobosForecastTrade_EndedNothing")
                    .Translate(town.LabelCap.Named("TOWN"), sub.hits.Named("HITS"), sub.misses.Named("MISSES")).Resolve();
                Messages.Message(text, town, MessageTypeDefOf.NegativeEvent);
                if (Seen.Wants("radio.forecast-ended", null, why)) Seen.Note("radio.forecast-ended", null, town.LabelCap, why);
            }
            else
            {
                int saved = (int)sub.savedNow;
                ForecastTradeRule.NewYear(sub, closedYear + 1, FeeOf(town));
                text = "PhobosForecastTrade_Renewed".Translate(town.LabelCap.Named("TOWN"), saved.Named("SAVED"), Pay(town, sub.fee).Named("PAID")).Resolve();
                Messages.Message(text, town, MessageTypeDefOf.PositiveEvent, historical: false);
                if (Seen.Wants("radio.forecast-renewed", null)) Seen.Note("radio.forecast-renewed", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("fee", sub.fee) });
            }
            RadioLog.Add(RadioLogKind.Diplomacy, text);
        }
        store.Changed();
    }

    // ---- The fee ----

    /// <summary>The town's fee for a year, from its people and what it has put by (a town whose savings are not kept pays by its people).</summary>
    internal static int FeeOf(Settlement town)
    {
        int people = TownKinds.Of(town) != null ? LivingEconomy.PeopleOf(town) : 0;
        double savings = TownRadios.HeldOf(town) is { } held ? TownSavings.Now(town, held) : double.MaxValue;
        return ForecastTradeRule.Fee(people, savings);
    }

    internal static string PayText(Settlement town, int fee) => fee > 0 && Account(town) != null
        ? "PhobosForecastTrade_FeeSilver".Translate(fee.Named("FEE")).Resolve()
        : "PhobosForecastTrade_FeeGoodwill".Translate(GoodwillFor(fee).Named("GOODWILL")).Resolve();

    static CreditUnionAccount? Account(Settlement town) => CreditUnion.Of(town) ?? CreditUnion.Accounts.FirstOrDefault(each => each.faction == town.Faction);

    static int GoodwillFor(int fee) => System.Math.Clamp(fee / SilverPerGoodwill, 1, MostGoodwill);

    /// <summary>
    /// A fee paid: from the town's savings into the colony's account at its credit union (or at another town of its faction); where the colony has
    /// none there, or the town has too little put by, in goodwill instead. What was paid, in words.
    /// </summary>
    internal static string Pay(Settlement town, int fee)
    {
        if (fee > 0 && Account(town) is { } account)
        {
            if (TownRadios.HeldOf(town) is { } held) TownSavings.Put(town, held, -fee, ours: false);
            CreditUnion.Change(account, fee, CreditUnionEntry.PaidIn);
            return "PhobosForecastTrade_FeeSilver".Translate(fee.Named("FEE")).Resolve();
        }
        int goodwill = GoodwillFor(fee);
        town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: false, canSendHostilityLetter: false);
        return "PhobosForecastTrade_FeeGoodwill".Translate(goodwill.Named("GOODWILL")).Resolve();
    }

    /// <summary>The town's line on the Ledger's Economy page, or null for a town that does not take the forecasts.</summary>
    public static string? LedgerLine(Settlement town) => Of(town) is not { } sub ? null
        : "PhobosForecastTrade_Ledger".Translate(sub.fee.Named("FEE"), ((int)sub.savedNow).Named("SAVED"), sub.hits.Named("HITS"), sub.misses.Named("MISSES")).Resolve();
}

[DefOf]
public static class ForecastTradeDefOf
{
    public static LetterDef PhobosRadio_ForecastAsk = null!;

    static ForecastTradeDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ForecastTradeDefOf));
}

/// <summary>A town asks for the colony's frost forecasts every evening (WF2), or a port for its sea forecasts at every sending (LR52): yes, from now,
/// for its fee; or no, which costs nothing.</summary>
public class ChoiceLetter_PhobosForecastAsk : ChoiceLetter_PhobosOffer
{
    Settlement? town;
    /// <summary>LR52: a port asking for the sea forecasts, not a town for the frost ones.</summary>
    bool sea;

    public void Set(Settlement from, string label, string text, bool sea = false)
    {
        town = from;
        this.sea = sea;
        relatedFaction = from.Faction;
        lookTargets = new LookTargets(new GlobalTargetInfo(from));
        Label = label;
        Text = text;
    }

    protected override bool StillOpen => town is { Destroyed: false } && (sea ? SeaForecasts.Of(town) : ForecastTrade.Of(town)) == null;

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            if (sea) yield return Answer("PhobosForecastTrade_Yes".Translate(), () => SeaForecasts.Accept(town!), SeaForecasts.AcceptRefusal(town));
            else yield return Answer("PhobosForecastTrade_Yes".Translate(), () => ForecastTrade.Accept(town!), ForecastTrade.AcceptRefusal(town));
            yield return Answer("PhobosForecastTrade_No".Translate(), () => ForecastTrade.Decline(town!));
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref town, "PhobosForecastAskTown");
        Scribe_Values.Look(ref sea, "PhobosForecastAskSea");
    }
}
