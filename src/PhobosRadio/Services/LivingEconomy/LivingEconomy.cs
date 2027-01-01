using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Forecasts;
using Phobos.Radio.UI;
using Phobos.Framework.Health;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The living economy's store (Radio 0.367.0; docs/development/living-economy.md, slice 1, EC1 to EC7 and EC20): every town measured, a 24th of them
/// each game hour, and once a quadrum every town's output set against its trend, then each faction's and the world's. <b>No dice anywhere</b>: the
/// owner's rule, "Honest data, not dice".
/// <para>Cost: nothing per tick. Once a game hour, a look at every town's id and a sample for the 24th whose hour it is (two temperatures and a few
/// sums each; about 20 in the owner's world). Once a quadrum, one pass over the towns, then their factions. Events (a trade, an arrival, a hit) add a
/// figure where our code already sees them. Saved: one readable line a town, faction and the world (about 100 bytes a town).</para>
/// </summary>
public sealed class GameComponent_PhobosEconomy : GameComponent
{
    public const string WorldKey = "w";

    Dictionary<string, EconomyPlace> places = new();
    List<string> lines = new();
    int quadrum = -1;
    // The almanac (AL1 to AL3): the closed years, newest last, and the year being gathered. Saved as one line a year.
    List<AlmanacYear> almanac = new();
    AlmanacYear? almanacNow;
    List<string> almanacLines = new();
    string almanacNowLine = "";
    // Frost forecasts as a trade (WF2 to WF6): the towns that take them, the word each was last told for its next day (not saved: a day's word is
    // told again the next evening), and the year each town last asked for them.
    readonly List<ForecastSubscription> forecasts = new();
    readonly Dictionary<int, (int At, ForecastTold Told)> told = new();
    readonly Dictionary<int, int> asked = new();
    List<string> forecastLines = new();
    List<int> askedTowns = new(), askedYears = new();
    // Sea forecasts as a trade (LR52): the ports that take them, and the year each last asked. Saved as lines, as the frost ones are.
    readonly List<ForecastSubscription> seaForecasts = new();
    readonly Dictionary<int, int> seaAsked = new();
    List<string> seaForecastLines = new();
    List<int> seaAskedTowns = new(), seaAskedYears = new();
    // People for the colony's door (PL2): each town's share not yet come, with fractions, and how many came in which year. Saved as one line.
    readonly Dictionary<int, double> toColony = new();
    int joinedYear = -1, joinedCount;
    string doorLine = "";
    // Supply contracts (CC): what each town still owes the colony for a contract met, by town id. Saved as one line.
    readonly Dictionary<int, int> supplyOwed = new();
    string owedLine = "";

    /// <summary>Raised whenever figures a window shows change, so it rebuilds only then. Not saved.</summary>
    public int Version { get; private set; }

    /// <summary>The tile of each town measured this session, by id: where a fallen town's neighbours are. Not saved; filled again within a day.</summary>
    internal readonly Dictionary<int, PlanetTile> tiles = new();

    public GameComponent_PhobosEconomy(Game game)
    {
    }

    public static GameComponent_PhobosEconomy? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosEconomy>();

    public IReadOnlyDictionary<string, EconomyPlace> Places => places;

    /// <summary>The quadrum now, counted from the world's start: the economy's quarter, at the game's own quadrum turns.</summary>
    public static int QuadrumNow => Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum;

    public int Quadrum => quadrum;

    internal void Changed() => Version++;

    internal EconomyPlace? Get(string key) => places.TryGetValue(key, out EconomyPlace? place) ? place : null;

    internal EconomyPlace Place(string key)
    {
        if (places.TryGetValue(key, out EconomyPlace? place)) return place;
        place = new EconomyPlace { key = key, firstQuadrum = quadrum };
        places[key] = place;
        return place;
    }

    internal void Forget(string key) => places.Remove(key);

    /// <summary>The towns that take the colony's frost forecasts (WF2).</summary>
    public List<ForecastSubscription> Forecasts => forecasts;

    internal Dictionary<int, (int At, ForecastTold Told)> Told => told;

    internal Dictionary<int, int> Asked => asked;

    /// <summary>The ports that take the colony's sea forecasts (LR52).</summary>
    public List<ForecastSubscription> SeaForecasts => seaForecasts;

    internal Dictionary<int, int> SeaAsked => seaAsked;

    /// <summary>The almanac's closed years, newest last (the owner's answer: the last 20 kept).</summary>
    public IReadOnlyList<AlmanacYear> Almanac => almanac;

    /// <summary>The year being gathered, if a quadrum of it has closed.</summary>
    public AlmanacYear? AlmanacNow => almanacNow is { quadrums: > 0 } ? almanacNow : null;

    /// <summary>The game year a quadrum counted from the world's start falls in.</summary>
    public static int YearOf(int quadrum) => GenDate.Year((long)quadrum * GenDate.TicksPerQuadrum, 0f);

    /// <summary>The almanac's year for a quadrum: the one being gathered, or a new one begun at that quadrum of its year.</summary>
    internal AlmanacYear AlmanacFor(int quadrum)
    {
        int year = YearOf(quadrum);
        if (almanacNow == null || almanacNow.year != year)
        {
            if (almanacNow is { quadrums: > 0 }) AlmanacRule.Keep(almanac, almanacNow, RadioMod.Settings.almanacYears);
            almanacNow = new AlmanacYear { year = year, quadrums = (int)GenDate.Quadrum((long)quadrum * GenDate.TicksPerQuadrum, 0f) };
        }
        return almanacNow;
    }

    /// <summary>A town's people bound for the colony's door (PL2), added to what it already had waiting.</summary>
    internal void ToColony(int town, double people) => toColony[town] = (toColony.TryGetValue(town, out double had) ? had : 0) + people;

    /// <summary>The towns with a whole person or more waiting to come to the colony, most first.</summary>
    internal IEnumerable<int> Waiting() => toColony.Where(static w => w.Value >= 1).OrderByDescending(static w => w.Value).Select(static w => w.Key);

    /// <summary>How many came to the colony's door in a game year.</summary>
    internal int JoinedIn(int year) => joinedYear == year ? joinedCount : 0;

    /// <summary>One came from a town: taken from its waiting share and counted against the year.</summary>
    internal void Joined(int town, int year)
    {
        if (toColony.TryGetValue(town, out double had) && (had -= 1) < 1e-6) toColony.Remove(town);
        else if (had > 0) toColony[town] = had;
        (joinedYear, joinedCount) = (year, JoinedIn(year) + 1);
    }

    /// <summary>What towns still owe the colony for supply contracts met (CC3), by town id.</summary>
    internal IReadOnlyDictionary<int, int> SupplyOwed => supplyOwed;

    /// <summary>A town owes this much more (less, when paid) for a supply contract met.</summary>
    internal void Owe(int town, int silver)
    {
        int now = (supplyOwed.TryGetValue(town, out int had) ? had : 0) + silver;
        if (now > 0) supplyOwed[town] = now;
        else supplyOwed.Remove(town);
    }

    /// <summary>A fallen town's people waiting for the door are forgotten with it.</summary>
    internal void ForgetDoor(int town) => toColony.Remove(town);

    /// <summary>The year is told whole: kept, and a new one gathered from the next quadrum.</summary>
    internal void CloseYear()
    {
        if (almanacNow == null) return;
        AlmanacRule.Keep(almanac, almanacNow, RadioMod.Settings.almanacYears);
        almanacNow = null;
    }

    public override void GameComponentTick()
    {
        if (Verse.Find.TickManager.TicksGame % GenDate.TicksPerHour != 0 || !RadioMod.Settings.livingEconomy) return;
        int now = QuadrumNow;
        if (quadrum < 0) quadrum = now;
        else if (now != quadrum)
        {
            LivingEconomy.Turn(this);
            quadrum = now;
            Changed();
        }
        LivingEconomy.Hourly(this);
        // World industry, watch only (Radio 0.518.0): one step of its quadrum pass an hour, after the turn.
        WorldIndustry.Hourly(this);
        // The weekly market report on the trade net (EC7), at midday of every seventh day.
        if (GenDate.DaysPassed % 7 == 0 && Verse.Find.TickManager.TicksGame / GenDate.TicksPerHour % GenDate.HoursPerDay == 12) LivingEconomy.Weekly();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.Saving) lines = places.Values.Select(static place => place.ToLine()).ToList();
        Scribe_Values.Look(ref quadrum, "PhobosEconomy_Quadrum", -1);
        Scribe_Collections.Look(ref lines!, "PhobosEconomy_Places", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            almanacLines = almanac.Select(static year => year.ToLine()).ToList();
            almanacNowLine = almanacNow?.ToLine() ?? "";
        }
        Scribe_Collections.Look(ref almanacLines!, "PhobosEconomy_Almanac", LookMode.Value);
        Scribe_Values.Look(ref almanacNowLine, "PhobosEconomy_AlmanacNow", "");
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            forecastLines = forecasts.Select(static sub => sub.ToLine()).ToList();
            (askedTowns, askedYears) = (asked.Keys.ToList(), asked.Values.ToList());
            seaForecastLines = seaForecasts.Select(static sub => sub.ToLine()).ToList();
            (seaAskedTowns, seaAskedYears) = (seaAsked.Keys.ToList(), seaAsked.Values.ToList());
        }
        Scribe_Collections.Look(ref forecastLines!, "PhobosEconomy_Forecasts", LookMode.Value);
        Scribe_Collections.Look(ref askedTowns!, "PhobosEconomy_ForecastAskedTowns", LookMode.Value);
        Scribe_Collections.Look(ref askedYears!, "PhobosEconomy_ForecastAskedYears", LookMode.Value);
        Scribe_Collections.Look(ref seaForecastLines!, "PhobosEconomy_SeaForecasts", LookMode.Value);
        Scribe_Collections.Look(ref seaAskedTowns!, "PhobosEconomy_SeaForecastAskedTowns", LookMode.Value);
        Scribe_Collections.Look(ref seaAskedYears!, "PhobosEconomy_SeaForecastAskedYears", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.Saving)
            doorLine = joinedYear + ";" + joinedCount + "|" + string.Join(";", toColony.Select(static w => w.Key + "=" + w.Value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)));
        Scribe_Values.Look(ref doorLine, "PhobosEconomy_Door", "");
        if (Scribe.mode == LoadSaveMode.Saving)
            owedLine = string.Join(";", supplyOwed.Select(static o => o.Key.ToString(System.Globalization.CultureInfo.InvariantCulture) + "=" + o.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        Scribe_Values.Look(ref owedLine, "PhobosEconomy_SupplyOwed", "");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            places = new Dictionary<string, EconomyPlace>();
            foreach (string line in lines ?? new List<string>())
                if (EconomyPlace.Parse(line) is { } place) places[place.key] = place;
            almanac = (almanacLines ?? new List<string>()).Select(AlmanacYear.Parse).OfType<AlmanacYear>().ToList();
            almanacNow = AlmanacYear.Parse(almanacNowLine);
            forecasts.Clear();
            forecasts.AddRange((forecastLines ?? new List<string>()).Select(ForecastSubscription.Parse).OfType<ForecastSubscription>());
            asked.Clear();
            for (int i = 0; i < System.Math.Min(askedTowns?.Count ?? 0, askedYears?.Count ?? 0); i++) asked[askedTowns![i]] = askedYears![i];
            seaForecasts.Clear();
            seaForecasts.AddRange((seaForecastLines ?? new List<string>()).Select(ForecastSubscription.Parse).OfType<ForecastSubscription>());
            seaAsked.Clear();
            for (int i = 0; i < System.Math.Min(seaAskedTowns?.Count ?? 0, seaAskedYears?.Count ?? 0); i++) seaAsked[seaAskedTowns![i]] = seaAskedYears![i];
            ReadDoor(doorLine ?? "");
            supplyOwed.Clear();
            foreach (string pair in (owedLine ?? "").Split(';'))
                if (pair.Split('=') is [{ } town, { } silver] && int.TryParse(town, out int id) && int.TryParse(silver, out int owed) && owed > 0) supplyOwed[id] = owed;
        }
        if (Scribe.mode is LoadSaveMode.Saving or LoadSaveMode.PostLoadInit)
        {
            (lines, almanacLines, almanacNowLine, forecastLines, askedTowns, askedYears, doorLine, owedLine) = (new List<string>(), new List<string>(), "", new List<string>(), new List<int>(), new List<int>(), "", "");
            (seaForecastLines, seaAskedTowns, seaAskedYears) = (new List<string>(), new List<int>(), new List<int>());
        }
    }

    /// <summary>The door's saved line: "year;count|town=people;...".</summary>
    void ReadDoor(string line)
    {
        toColony.Clear();
        (joinedYear, joinedCount) = (-1, 0);
        string[] parts = line.Split('|');
        string[] year = parts[0].Split(';');
        if (year.Length >= 2 && int.TryParse(year[0], out int y) && int.TryParse(year[1], out int c)) (joinedYear, joinedCount) = (y, c);
        if (parts.Length < 2) return;
        foreach (string pair in parts[1].Split(';'))
        {
            int at = pair.IndexOf('=');
            if (at > 0 && int.TryParse(pair.Substring(0, at), out int town)
                && double.TryParse(pair.Substring(at + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double people) && people > 0)
                toColony[town] = people;
        }
    }
}

/// <summary>
/// The living economy's measures and what reads them (Radio 0.367.0, slice 1): the measures (EC1), the quadrum's verdicts (EC2), hardship for the
/// loans (EC3), spill between partners (EC4), besieged (EC5), and what the colony has found out by listening (EC6, EC7: the owner's card 9).
/// </summary>
public static partial class LivingEconomy
{
    internal static EconomyFigures F => RadioRulesDef.Current.economy;

    static GameComponent_PhobosEconomy? Store => RadioMod.Settings.livingEconomy ? GameComponent_PhobosEconomy.Current : null;

    public static string KeyOf(Settlement town) => "t" + town.ID;

    public static string KeyOf(Faction faction) => "f" + faction.loadID;

    /// <summary>Whether a town has an economy of its own here: a people's town on the surface, not the colony's.</summary>
    public static bool Counts(Settlement? town) => town is { Destroyed: false } && town.Faction is { IsPlayer: false, defeated: false } faction
        && faction.def.humanlikeFaction && WorldPlaces.OnSurface(town.Tile);

    public static EconomyPlace? Of(Settlement? town) => town != null && Store is { } store ? store.Get(KeyOf(town)) : null;

    public static EconomyPlace? Of(Faction? faction) => faction != null && Store is { } store ? store.Get(KeyOf(faction)) : null;

    public static EconomyPlace? World => Store?.Get(GameComponent_PhobosEconomy.WorldKey);

    static EconomyPlace? Measured(Settlement? town) => Counts(town) && Store is { } store ? store.Place(KeyOf(town!)) : null;

    // ---- EC1: the measures ----

    static int blightHour = -1;
    static float blight = 1f;
    static readonly Dictionary<Faction, (int Day, bool War)> wars = new();

    /// <summary>The world's blight on crops this hour: toxic fallout halves what grows [A]. A volcanic winter is in the temperatures already.</summary>
    static float Blight()
    {
        int hour = Verse.Find.TickManager.TicksGame / GenDate.TicksPerHour;
        if (hour == blightHour) return blight;
        blightHour = hour;
        blight = Verse.Find.World.gameConditionManager.ConditionIsActive(GameConditionDefOf.ToxicFallout) ? 0.5f : 1f;
        return blight;
    }

    /// <summary>
    /// Whether a faction is at war today, kept for the day. Only where another mod lists real wars (RimPacts): without one, being hostile to raiders
    /// is every faction's lot, so it says nothing of an economy, and war shows in the hits instead.
    /// </summary>
    static bool AtWar(Faction faction)
    {
        int day = GenDate.DaysPassed;
        if (wars.TryGetValue(faction, out var kept) && kept.Day == day) return kept.War;
        bool war = FactionWars.Listed && Verse.Find.FactionManager.AllFactionsListForReading.Any(other => other != faction && !other.IsPlayer && !other.defeated && FactionWars.AtWar(faction, other));
        wars[faction] = (day, war);
        return war;
    }

    /// <summary>The hour's measures: the 24th of the towns whose hour it is gives its day's sample; at the day's first hour, fallen towns are noticed.</summary>
    internal static void Hourly(GameComponent_PhobosEconomy store)
    {
        int hour = Verse.Find.TickManager.TicksGame / GenDate.TicksPerHour % GenDate.HoursPerDay;
        int abs = Verse.Find.TickManager.TicksAbs;
        // World-wide conditions (a volcanic winter) as the game offsets a map's temperature by them; off a map it holds no other weather.
        float offset = Verse.Find.World.gameConditionManager.ActiveConditions.Sum(static condition => condition.TemperatureOffset());
        int sampled = 0;
        foreach (Settlement town in Verse.Find.WorldObjects.Settlements)
        {
            if (town.ID % GenDate.HoursPerDay != hour || !Counts(town)) continue;
            Sample(store, store.Place(KeyOf(town)), town, abs, offset);
            store.tiles[town.ID] = town.Tile;
            sampled++;
        }
        // The colony's own homes, measured as towns are, for its crop insurance (CI1).
        SampleHomes(hour, abs, offset);
        if (hour == 0)
        {
            Fallen(store);
            // Supply contracts met and not yet paid (CC3): paid once a caravan or an account can take it.
            SupplyContracts.Daily(store);
            // What the colony buys for a great work of its own is talked about (Radio 0.567.0, YD29).
            WorkTalk.Daily();
        }
        if (sampled > 0) store.Changed();
    }

    /// <summary>
    /// What else spoils a town's harvest (0.620.0): each says what part of a day's growth it loses, 0 to 1, and the worst counts. The first is the smoke of a pit fire (D'thorga Industry). Added at start-up, once.
    /// </summary>
    public static readonly List<System.Func<Settlement, double>> FieldsHarmed = new();

    /// <summary>
    /// One day of a town: growth in the temperature its tile really had (the game's seasonal curve, its day-to-day variation and the world's conditions)
    /// against growth on the seasonal curve alone; the world's blight, and what fallout on its fields spoils (Radio 0.587.0, WM37 of the strategic submarine's world
    /// record); the tile's pollution; a day at war where wars are listed.
    /// </summary>
    static void Sample(GameComponent_PhobosEconomy store, EconomyPlace place, Settlement town, int abs, float offset)
    {
        PlanetTile tile = town.Tile;
        float ordinary = GenTemperature.GetTemperatureFromSeasonAtTile(abs, tile);
        float real = ordinary + Verse.Find.World.tileTemperatures.OffsetFromDailyRandomVariation(tile, abs) + offset;
        EconomyQuadrum q = place.now;
        // The colony's word for this day, if it gave one (WF3): a warned frost costs half; a subscriber's word is held to what came (WF5).
        ForecastTold word = ForecastTrade.TakeTold(store, town, abs);
        float killed = q.Day(ordinary, real, F, warned: word == ForecastTold.Frost);
        if (word != ForecastTold.None) ForecastTrade.Came(store, town, word, killed > 0f);
        double spoiled = WorldFallout.FarmsLost(tile);
        double harmed = FieldsHarmed.Count == 0 ? 0.0 : FieldsHarmed.Max(each => each(town));
        q.blight += Blight() * (1 - spoiled) * (1 - harmed);
        q.fallout += spoiled;
        if (spoiled > 0 && Seen.Wants("radio.economy-fallout", null))
            Seen.Note("radio.economy-fallout", null, town.Label, null, new[] { new KeyValuePair<string, double>("lost", spoiled), new KeyValuePair<string, double>("microgray-hours", WorldFallout.RateAt(tile) * 1e6) });
        q.pollution = Verse.Find.WorldGrid[tile]?.pollution ?? 0f;
        // Framework 0.635.0 (WW2): the war a town is in is its holder's, where another faction holds it.
        if (TownHolders.OfOthers(town) is { } holder && AtWar(holder)) q.warDays++;
    }

    /// <summary>Towns that are gone since yesterday: their places are forgotten, and their neighbours count one fallen this quadrum.</summary>
    static void Fallen(GameComponent_PhobosEconomy store)
    {
        var standing = new HashSet<int>(Verse.Find.WorldObjects.Settlements.Where(Counts).Select(static town => town.ID));
        foreach (int gone in store.tiles.Keys.Where(id => !standing.Contains(id)).ToList())
        {
            PlanetTile at = store.tiles[gone];
            store.tiles.Remove(gone);
            // The colony's paper (GZ1): a town fallen is news everywhere; it has no name to give any more.
            Gazette.Gone("", at, RadioMod.Settings.economyAllKnown || store.Get("t" + gone) is { heardTo: >= 0 });
            store.Forget("t" + gone);
            Market.Store?.Forget("t" + gone);
            store.ForgetDoor(gone);
            store.AlmanacFor(store.Quadrum < 0 ? GameComponent_PhobosEconomy.QuadrumNow : store.Quadrum).fallen++;
            foreach (Settlement near in Verse.Find.WorldObjects.Settlements)
                if (Counts(near) && WorldPlaces.TilesApart(near.Tile, at) <= F.neighbourTiles) store.Place(KeyOf(near)).now.neighboursFallen++;
        }
    }

    /// <summary>
    /// World industry's deals felt in towns' fortunes (slice 2, piece 6, IN18, IN22; Radio 0.520.0), once a quadrum after its deliveries: each town's
    /// lack or plenty against its usual goes into the quadrum being gathered, and its deal partners count for the spill, both through the rule's own
    /// <see cref="IndustryTownFelt.ApplyTo"/>, which the replay runs too. The one door from the industry pass to a town's fortunes
    /// (tests/test_world_industry_watch_only.py lets it through and nothing else). Cost: once a quadrum, a look-up a town and one a deal.
    /// </summary>
    internal static void Felt(GameComponent_PhobosEconomy store, Dictionary<string, IndustryTownFelt> felt)
    {
        static int? IdOf(string key) => key.Length > 1 && key[0] == 't' && int.TryParse(key.Substring(1), out int id) ? id : null;
        foreach (KeyValuePair<string, IndustryTownFelt> each in felt)
            if (store.Get(each.Key) is { } place) each.Value.ApplyTo(place, IdOf);
        store.Changed();
    }

    /// <summary>
    /// Why its deals moved a town's last quadrum (slice 2, piece 6), for its card on the Ledger: "Short of metals since its deal with Evene broke (war)",
    /// "short of metals: Evene fell short", or "well supplied with metals". Null where goods were not the last quadrum's cause.
    /// </summary>
    public static string? GoodsLine(Settlement town)
    {
        if (Of(town) is not { causes.Count: > 0 } place || place.goodsLastFamily.Length == 0) return null;
        EconomyCause cause = place.causes[place.causes.Count - 1];
        if (cause is not (EconomyCause.GoodsShort or EconomyCause.GoodsPlenty)) return null;
        string goods = WorldIndustry.FamilyLabel(place.goodsLastFamily);
        if (cause == EconomyCause.GoodsPlenty) return "PhobosLedger_EconomyGoodsPlenty".Translate(goods.Named("GOODS")).Resolve();
        string? from = place.goodsLastFrom >= 0 ? Verse.Find.WorldObjects.Settlements.FirstOrDefault(s => s.ID == place.goodsLastFrom)?.LabelCap : null;
        string line = from == null ? "PhobosLedger_EconomyGoodsShort".Translate(goods.Named("GOODS")).Resolve()
            : place.goodsLastBroke >= 0
                ? "PhobosLedger_EconomyGoodsBroken".Translate(goods.Named("GOODS"), from.Named("TOWN"), WorldIndustry.ReasonText((DealBreak)place.goodsLastBroke).Named("REASON")).Resolve()
                : "PhobosLedger_EconomyGoodsFellShort".Translate(goods.Named("GOODS"), from.Named("TOWN")).Resolve();
        if (Seen.Wants("radio.economy-measured", null, "goods")) Seen.Note("radio.economy-measured", null, town.LabelCap, "goods");
        return line;
    }

    /// <summary>A party of a town's reached another (LR32 to LR36): trade for both, and each the other's partner. Since world industry's slice 2, piece 4
    /// (IN19), by what it carried; a party with no load (an older save's, or world industry off) counts an ordinary arrival's silver, as before.</summary>
    internal static void Arrived(WorldObject_PhobosRoadTraveller party)
    {
        if (Measured(party.from) is not { } from || Measured(party.to) is not { } to) return;
        double? carried = GoodsLoads.Worth(party);
        double silver = carried ?? F.arrivalSilver;
        EconomyPlace.Partnered(from, party.from!.ID, to, party.to!.ID, silver, bySea: false);
        to.lastArrival = Verse.Find.TickManager.TicksGame;
        Gazette.Town(party.to, GazetteKind.PartyArrived, silver: silver);
        if (carried is { } worth) GoodsLoads.NoteArrived(party, worth);
        if (Seen.Wants("radio.economy-measured", null, "arrived")) Seen.Note("radio.economy-measured", null, party.fromName + " to " + party.toName, "arrived");
    }

    /// <summary>
    /// A ship of a port traded and sailed on (ST2). To another town: trade for both, each the other's partner by sea, as a road party makes them, so
    /// the spill follows the sea route (fed by the coasters to come, ST4; a caller sails only to the colony). From the colony (<paramref name="to"/>
    /// null): nothing more, as her trade was counted for her port, by sea, when the trade window closed.
    /// </summary>
    internal static void SeaArrived(Settlement from, Settlement? to, PlanetTile at, double silver)
    {
        if (to == null || Measured(from) is not { } port || Measured(to) is not { } other) return;
        double carried = silver > 0 ? silver : F.arrivalSilver;
        EconomyPlace.Partnered(port, from.ID, other, to.ID, carried, bySea: true);
        other.lastArrival = Verse.Find.TickManager.TicksGame;
        // Its own case (Radio 0.397.0): only a coaster between two ports reaches here (LR43), so row 2246's caller trade is never passed by one.
        if (Seen.Wants("radio.economy-measured", null, "partners by sea"))
            Seen.Note("radio.economy-measured", null, from.LabelCap + " to " + to.LabelCap, "partners by sea", new[] { new KeyValuePair<string, double>("silver", carried) });
    }

    /// <summary>A ship of a port turned back because of the sea (ST3): the trip costs its port what it would have brought. Any other reason counts nothing.</summary>
    internal static void SeaTurnedBack(Settlement from, PlanetTile at, string why)
    {
        if (why != SeaTrade.TooRough || Measured(from) is not { } port) return;
        port.now.stormbound++;
        Gazette.Town(from, GazetteKind.Stormbound, silver: -EconomyRule.StormLoss(1, F));
        if (Seen.Wants("radio.economy-measured", null, "stormbound"))
            Seen.Note("radio.economy-measured", null, from.LabelCap, "stormbound", new[] { new KeyValuePair<string, double>("silver", EconomyRule.StormLoss(1, F)) });
    }

    /// <summary>What the sea costs a port when a ship of its own is caught out in it, or what a forecast spared it by holding her (LR52): a share
    /// of what she carries, or of an arrival's silver where she cannot say.</summary>
    static double CargoAtSea(WorldObject_PhobosShip ship) => System.Math.Max(0f, F.seaCaughtOutShare) * Cargo(ship);

    /// <summary>What she carries, or an arrival's silver where she cannot say.</summary>
    static double Cargo(WorldObject_PhobosShip ship) => ship.LossValue is { } hold ? hold : F.arrivalSilver;

    /// <summary>A ship of a port waited in it for the weather (the owner's card of 14 Dec 2026): the wait cost her port by its hours.</summary>
    internal static void SeaHeld(WorldObject_PhobosShip ship, double hours)
    {
        if (ship.HomePort is not { } from || Measured(from) is not { } port) return;
        double lost = EconomyRule.HeldLoss(hours, Cargo(ship), F);
        port.now.seaLost += lost;
        if (Seen.Wants("radio.economy-measured", null, "held"))
            Seen.Note("radio.economy-measured", null, from.LabelCap, "held", new[]
            {
                new KeyValuePair<string, double>("silver", lost), new KeyValuePair<string, double>("hours", hours),
            });
    }

    /// <summary>A ship of a port that a weather radar warning turned back is home (LR66; the owner's card A, "Cost by hours lost"): her hours back
    /// cost her port as a wait would, never more than half her cargo.</summary>
    internal static void SeaWarnedHome(WorldObject_PhobosShip ship, double hours)
    {
        if (ship.HomePort is not { } from || Measured(from) is not { } port) return;
        double lost = EconomyRule.WarnedBackLoss(hours, Cargo(ship), F);
        port.now.seaLost += lost;
        if (Seen.Wants("radio.economy-measured", null, "warned home"))
            Seen.Note("radio.economy-measured", null, from.LabelCap, "warned home", new[]
            {
                new KeyValuePair<string, double>("silver", lost), new KeyValuePair<string, double>("hours", hours),
            });
    }

    /// <summary>A ship of a port was out in a sea above her limit (LR52): the sea cost her port a share of her cargo, once a voyage.</summary>
    internal static void SeaCaughtOut(WorldObject_PhobosShip ship)
    {
        if (ship.HomePort is not { } from || Measured(from) is not { } port) return;
        double lost = CargoAtSea(ship);
        port.now.seaLost += lost;
        if (Seen.Wants("radio.economy-measured", null, "caught out"))
            Seen.Note("radio.economy-measured", null, from.LabelCap, "caught out", new[] { new KeyValuePair<string, double>("silver", lost) });
    }

    /// <summary>A sea forecast held a ship of a port that would have sailed into a sea above her limit (LR52): what it spared her port.</summary>
    internal static void SeaForecastHeld(WorldObject_PhobosShip ship)
    {
        if (ship.HomePort is not { } from || Measured(from) is null || Store is not { } store) return;
        Phobos.Radio.Services.SeaForecasts.Saved(store, from, CargoAtSea(ship));
    }

    /// <summary>A party was robbed on the road (LR37): its town lost what it carried. A ship (Radio 0.440.0, LR50) loses her hold as it really was. Since
    /// world industry's slice 2, piece 4 (IN19), a party loses its load's worth, and a deal's load is missing at its buyer too.</summary>
    internal static void Robbed(WorldObject_PhobosRoadTraveller party)
    {
        GoodsLoads.Lost(party);
        if (Measured(party.from) is not { } from) return;
        // Framework 0.688.4 (card bh-caught-then-founder): a ship the sea caught out this voyage already cost her port a share of her hold.
        double lost = party is WorldObject_PhobosShip { LossValue: { } hold } ship ? EconomyRule.LeftAboard(hold, ship.CaughtOut, F)
            : GoodsLoads.Worth(party) ?? F.arrivalSilver;
        from.now.robbed += lost;
        Gazette.Town(party.from!, GazetteKind.Robbed, silver: -lost);
        if (Seen.Wants("radio.economy-measured", null, "robbed"))
            Seen.Note("radio.economy-measured", null, party.fromName, "robbed", new[] { new KeyValuePair<string, double>("silver", lost) });
    }

    /// <summary>The colony traded with a town, there or with its visiting trader (LR29's figure): trade for the town, and the colony hears how it fares.
    /// <paramref name="bySea"/>: with the skipper of one of its ships, so the same silver is also marked as trade by sea (ST2), never counted twice.
    /// Not <paramref name="seen"/>: a work of the colony's out in the world traded (Radio 0.638.0), so nobody heard how the town fares and the paper has nothing to tell.</summary>
    internal static void Traded(Settlement town, double value, bool bySea = false, bool seen = true)
    {
        if (Measured(town) is not { } place || value <= 0) return;
        place.now.trade += value;
        if (bySea) place.now.bySea += value;
        if (!seen) return;
        Heard(town);
        Gazette.Town(town, GazetteKind.Trade, silver: value);
        if (bySea && Seen.Wants("radio.economy-measured", null, "by sea"))
            Seen.Note("radio.economy-measured", null, town.LabelCap, "by sea", new[] { new KeyValuePair<string, double>("silver", value) });
        if (Seen.Wants("radio.economy-measured", null, "traded")) Seen.Note("radio.economy-measured", null, town.LabelCap, "traded", new[] { new KeyValuePair<string, double>("silver", value) });
    }

    /// <summary>Something came down on a town from the air (LR11).</summary>
    internal static void Hit(Settlement? town)
    {
        if (Measured(town) is not { } place) return;
        place.now.hits++;
        place.lastHit = Verse.Find.TickManager.TicksGame;
        Gazette.Town(town!, GazetteKind.TownHit);
        Market.Heard(town!, EconomyCause.Hit);
    }

    /// <summary>A town is another faction's now (LR30).</summary>
    internal static void NewOwner(Settlement town)
    {
        if (Measured(town) is not { } place) return;
        place.now.newOwner = true;
        Gazette.Town(town, GazetteKind.NewOwner);
        Market.Heard(town, EconomyCause.NewOwner);
    }

    /// <summary>A beaten raid cost a town its people (LM3).</summary>
    internal static void Lost(Settlement town, int people)
    {
        if (Measured(town) is not { } place || people <= 0) return;
        place.now.peopleLost += people;
        Gazette.Town(town, GazetteKind.PeopleLost, lives: people, figure: people);
    }

    /// <summary>A nuclear burst over a tile: a town on it, or next to it, is struck.</summary>
    internal static void Burst(PlanetTile tile, PhobosSkyBlackout sky, string source) => Burst(tile);

    /// <summary>The colony's or another's own warhead bursting low (Radio 0.587.0): it darkens no sky, so the strike itself says so. A high burst's sky already does.</summary>
    internal static void Struck(StrikeAnswer answer)
    {
        if (answer.Missile.Figures is { warhead: WarheadKind.Nuclear }) Burst(answer.Missile.To);
    }

    static void Burst(PlanetTile tile)
    {
        if (Store == null || !tile.Valid) return;
        foreach (Settlement town in Verse.Find.WorldObjects.Settlements)
            if (Counts(town) && WorldPlaces.TilesApart(town.Tile, tile) <= 1f)
            {
                Store.Place(KeyOf(town)).now.nuclear = true;
                Gazette.Town(town, GazetteKind.Nuclear);
                Market.Heard(town, EconomyCause.Nuclear);
            }
    }

    // ---- EC2 and EC4: the quadrum's turn ----

    /// <summary>
    /// The quadrum ends: each town's output is summed and set against its trend, its verdict stepped, and its gap passed to its partners for next
    /// quadrum; then each faction's towns are summed, and the world's. A verdict that changes for a faction or the world is public news.
    /// </summary>
    internal static void Turn(GameComponent_PhobosEconomy store)
    {
        EconomyFigures f = F;
        var spill = new Dictionary<int, double>();
        var factions = new Dictionary<Faction, double>();
        double world = 0, hard = 0, good = 0;
        var told = new List<AlmanacPlace>();
        var judged = new Dictionary<int, Settlement>();
        var asks = new List<(Settlement Town, SupplyNeed Need, double Worth)>();
        // Which quadrum of the year just closed, so each town sets its frost against its usual for the season (WF1).
        int season = (int)GenDate.Quadrum((long)store.Quadrum * GenDate.TicksPerQuadrum, 0f);
        foreach (Settlement town in Verse.Find.WorldObjects.Settlements)
        {
            if (!Counts(town) || store.Get(KeyOf(town)) is not { } place || place.now.days == 0 && place.outputs.Count == 0) continue;
            // The town's own sums are the rule's (EconomyPlace.Turn), which the tuning replay tool runs too.
            // Its people as founded, less those who left and with those it hosts (PL1 to PL3).
            int people = PeopleLeavingRule.People(place, Born(town, f));
            // What its quadrum's troubles ask of the colony (CC1), read before the turn clears them.
            SupplyContracts.Note(town, place, people, asks);
            double output = place.Turn(people, f, spill, season);
            judged[town.ID] = town;
            // An occupied town's output is its holder's (WW2); one the colony holds stays its owner's. The replay tool knows no occupations (its groups are owners).
            Faction holder = TownHolders.OfOthers(town) ?? town.Faction;
            factions[holder] = (factions.TryGetValue(holder, out double sum) ? sum : 0) + output;
            world += output;
            if (place.run.Verdict == EconomyVerdict.Recession) hard += output;
            else if (place.run.Verdict == EconomyVerdict.Boom) good += output;
            told.Add(Told(town, place, f));
            if (place.frostSavedSilver > 0) ForecastTrade.Saved(store, town, place.frostSavedSilver);
            if (place.causes.Count > 0 && place.causes[place.causes.Count - 1] == EconomyCause.Frost && Seen.Wants("radio.economy-frost", null))
                Seen.Note("radio.economy-frost", null, town.LabelCap);
        }
        // A town's loss reaches its partners next quadrum, never back to where it came from in this one.
        foreach (KeyValuePair<int, double> each in spill)
            if (store.Get("t" + each.Key) is { } partner) partner.now.spill += each.Value;
        // Crop insurance (CI1 to CI5): the towns' pools pay and take their premiums, then the colony's policies.
        Insure(store, judged, f, season);
        // Supply contracts (CC2): the nearest towns' asks, each a letter that answers back.
        SupplyContracts.Ask(asks);
        // And one town that could make what the colony's great work still wants offers it (Radio 0.567.0, YD28).
        WorkOffers.Ask();
        // People leave towns in long hard times, and come back to towns out of them (PL1 to PL3).
        PeopleMove(store, f, judged);
        var turned = new List<(string, bool, EconomyVerdict)>();
        foreach (KeyValuePair<Faction, double> each in factions)
            if (Close(store.Place(KeyOf(each.Key)), each.Value, each.Key.Name, f) is { } to) turned.Add((each.Key.Name, true, to));
        // The world also turns by breadth: the shares of its output made in towns in hard times and in a boom.
        if (factions.Count > 0) Close(store.Place(GameComponent_PhobosEconomy.WorldKey), world, null, f, world > 0 ? hard / world : 0, world > 0 ? good / world : 0);
        // The almanac's quadrum (AL1): what it told, kept for the year; the year told whole at its last quadrum's turn.
        if (factions.Count > 0)
        {
            AlmanacYear year = store.AlmanacFor(store.Quadrum);
            AlmanacRule.Note(year, World?.run.Verdict ?? EconomyVerdict.Normal, world, told, turned, 0, World?.Trend(f) ?? 0);
            if (year.quadrums >= AlmanacRule.QuadrumsAYear)
            {
                YearTold(store, year);
                ForecastTrade.YearTurned(store, year.year);
                SeaForecasts.YearTurned(store, year.year);
            }
        }
        // The share market's prices and payouts follow from the turn (Radio 0.630.0, SX2, SX8).
        Market.Turn(store);
        // The colony's own books and its holders (Radio 0.631.0, SX22), then the bets that ask about them (SX28).
        ColonyShares.Turn();
        Betting.Turn(store);
        if (Seen.Wants("radio.economy-quadrum", null))
            Seen.Note("radio.economy-quadrum", null, World?.run.Verdict.ToString() ?? "-", null, new[] { new KeyValuePair<string, double>("factions", factions.Count) });
    }

    /// <summary>A town's quadrum as the almanac hears of it: its gap and the silver above or below its usual, its cause, and how long it has boomed.</summary>
    static AlmanacPlace Told(Settlement town, EconomyPlace place, EconomyFigures f)
    {
        double trend = place.Trend(f);
        int boom = 0;
        for (int i = place.verdicts.Count - 1; i >= 0 && place.verdicts[i] == EconomyVerdict.Boom; i--) boom++;
        return new AlmanacPlace(KeyOf(town), town.LabelCap, Known(town), place.Gap(f), place.Output - trend,
            place.causes.Count > 0 ? place.causes[place.causes.Count - 1] : EconomyCause.None, boom);
    }

    /// <summary>A year's name as the almanac gives it: the player's own, or the rule's from its largest cause.</summary>
    public static string YearName(AlmanacYear year) => year.rename.Length > 0 ? year.rename : year.name switch
    {
        EconomyCause.PoorHarvest => "PhobosAlmanac_NamePoorHarvest".Translate().Resolve(),
        EconomyCause.GoodHarvest => "PhobosAlmanac_NameGoodHarvest".Translate().Resolve(),
        EconomyCause.TradeUp => "PhobosAlmanac_NameTradeUp".Translate().Resolve(),
        EconomyCause.TradeDown => "PhobosAlmanac_NameTradeDown".Translate().Resolve(),
        EconomyCause.Robbed => "PhobosAlmanac_NameRobbed".Translate().Resolve(),
        EconomyCause.Hit => "PhobosAlmanac_NameHit".Translate().Resolve(),
        EconomyCause.NewOwner => "PhobosAlmanac_NameNewOwner".Translate().Resolve(),
        EconomyCause.Nuclear => "PhobosAlmanac_NameNuclear".Translate().Resolve(),
        EconomyCause.PeopleLost => "PhobosAlmanac_NamePeopleLost".Translate().Resolve(),
        EconomyCause.War => "PhobosAlmanac_NameWar".Translate().Resolve(),
        EconomyCause.Spill => "PhobosAlmanac_NameSpill".Translate().Resolve(),
        EconomyCause.Frost => "PhobosAlmanac_NameFrost".Translate().Resolve(),
        EconomyCause.Supplied => "PhobosAlmanac_NameSupplied".Translate().Resolve(),
        EconomyCause.Stormbound => "PhobosAlmanac_NameStormbound".Translate().Resolve(),
        EconomyCause.FedBySea => "PhobosAlmanac_NameFedBySea".Translate().Resolve(),
        EconomyCause.GoodsShort => "PhobosAlmanac_NameGoodsShort".Translate().Resolve(),
        EconomyCause.GoodsPlenty => "PhobosAlmanac_NameGoodsPlenty".Translate().Resolve(),
        EconomyCause.Fallout => "PhobosAlmanac_NameFallout".Translate().Resolve(),
        _ => "PhobosAlmanac_NameQuiet".Translate().Resolve(),
    };

    /// <summary>Closes a faction's or the world's quadrum; the verdict it turned to, when it turned.</summary>
    static EconomyVerdict? Close(EconomyPlace place, double output, string? faction, EconomyFigures f, double hard = -1, double good = -1)
    {
        EconomyVerdict was = place.run.Verdict;
        if (hard >= 0) place.CloseWorld(output, hard, good, f.historyQuadrums, f);
        else place.Close(output, EconomyCause.None, f.historyQuadrums, f);
        if (place.outputs.Count < 2 || place.run.Verdict == was) return null;
        string verdict = VerdictLabel(place.run.Verdict);
        string text = faction == null ? "PhobosEconomy_WorldTurned".Translate(verdict.Named("VERDICT")).Resolve()
            : "PhobosEconomy_FactionTurned".Translate(faction.Named("FACTION"), verdict.Named("VERDICT")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        if (faction == null) Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        return place.run.Verdict;
    }

    // ---- EC3 and EC5: what reads it ----

    /// <summary>The loans' hardship for a town (EC3): 1 until the town has two quadrums measured, or with the economy switched off.</summary>
    public static float Hardship(Settlement? town)
    {
        if (Of(town) is not { outputs.Count: >= 2 } place) return 1f;
        return EconomyRule.Hardship(place.Gap(F), Of(TownHolders.OfOthers(town!))?.run.Verdict ?? EconomyVerdict.Normal, F);
    }

    /// <summary>
    /// Whether a town is besieged (EC5): its faction at war, hit within days, and nothing arrived for as long though a weekly run to it is due (the
    /// ground traffic's runs). A town no run goes to cannot be judged so, and is not.
    /// </summary>
    public static bool Besieged(Settlement? town)
    {
        if (Of(town) is not { } place || TownHolders.OfOthers(town!) is not { } faction) return false;
        int now = Verse.Find.TickManager.TicksGame;
        bool war = Verse.Find.FactionManager.AllFactionsListForReading.Any(other => other != faction && !other.IsPlayer && !other.defeated && FactionWars.AtWar(faction, other));
        bool runs = GameComponent_PhobosGroundTraffic.Current?.Routes.Any(route => route.ended < 0 && route.toTown == town) == true;
        int Days(int tick) => tick < 0 ? -1 : (now - tick) / GenDate.TicksPerDay;
        return EconomyRule.Besieged(war, Days(place.lastHit), Days(place.lastArrival), runs, F);
    }

    // ---- EC6 and EC7: found out by listening ----

    /// <summary>Whether the colony knows a town's figures: heard on its radio, told in a letter or by a trader, or every town by the setting.</summary>
    public static bool Known(Settlement town) => RadioMod.Settings.economyAllKnown || Of(town) is { heardTo: >= 0 };

    /// <summary>Whether the colony has heard how a town fares this quadrum, or knows every town by the setting (Radio 0.617.0): what is so there now is then no news to it.</summary>
    internal static bool HeardNow(Settlement town) => RadioMod.Settings.economyAllKnown || Store is { } store && Of(town) is { } place && place.heardTo == store.Quadrum;

    /// <summary>How many of a town's kept outputs the colony knows: those closed before it last heard, or all by the setting.</summary>
    public static int KnownCount(EconomyPlace place)
    {
        if (RadioMod.Settings.economyAllKnown) return place.outputs.Count;
        if (place.heardTo < 0 || GameComponent_PhobosEconomy.Current is not { } store) return 0;
        return System.Math.Max(0, place.outputs.Count - System.Math.Max(0, store.Quadrum - place.heardTo));
    }

    /// <summary>The colony heard how a town fares, now.</summary>
    internal static void Heard(Settlement town)
    {
        if (Of(town) is not { } place || Store is not { } store || place.heardTo == store.Quadrum) return;
        place.heardTo = store.Quadrum;
        store.Changed();
        if (Seen.Wants("radio.economy-heard", null)) Seen.Note("radio.economy-heard", null, town.LabelCap);
    }

    /// <summary>
    /// The colony saw a town in a recon picture taken then (Radio 0.398.0; docs/development/recon-satellites.md, RS12): it counts as heard of from the
    /// picture's date, never later than it was. The quadrum it fell in is counted back from now by whole quadrums, an approximation at a quadrum's turn.
    /// </summary>
    internal static void SeenAt(Settlement town, int tick)
    {
        if (Of(town) is not { } place || Store is not { } store) return;
        int quadrum = store.Quadrum - System.Math.Max(0, Verse.Find.TickManager.TicksGame - tick) / GenDate.TicksPerQuadrum;
        if (place.heardTo >= quadrum) return;
        place.heardTo = quadrum;
        store.Changed();
        if (Seen.Wants("radio.economy-heard", null, "picture")) Seen.Note("radio.economy-heard", null, town.LabelCap, "picture");
    }

    /// <summary>A news letter's line on how the town fares (EC7), once it has a quadrum measured. The letter's delivery marks it heard.</summary>
    internal static void NewsLines(Settlement town, List<string> lines)
    {
        if (Of(town) is not { outputs.Count: >= 1 } place) return;
        lines.Add("PhobosEconomy_NewsLine".Translate(VerdictLabel(place.run.Verdict).Named("VERDICT"), GapText(place.Gap(F)).Named("GAP"),
            CauseText(place.causes[place.causes.Count - 1]).Named("CAUSE")).Resolve());
    }

    /// <summary>
    /// The weekly market report on the trade net (EC7): each town near a home whose radio a home hears reports how it fares, and the report is a line of
    /// the radio log. A far town is not heard, and its news comes only by letter or trader. Cost: once a week, one link sum a town near a home.
    /// </summary>
    internal static void Weekly()
    {
        if (Store is not { } store) return;
        List<PlanetTile> homes = SkyPlans.Homes();
        if (homes.Count == 0) return;
        var hard = new List<string>();
        var good = new List<string>();
        foreach (Settlement town in Verse.Find.WorldObjects.Settlements)
        {
            if (!Counts(town) || store.Get(KeyOf(town)) is not { outputs.Count: >= 1 } place || town.Faction.HostileTo(Faction.OfPlayer)
                || !homes.Any(home => WorldPlaces.TilesApart(home, town.Tile) <= SkyHearing.FarthestTiles)) continue;
            if (SettlementRadios.EndOf(town) is not { } end || TownOwners.HomeHearing(end) == null) continue;
            Heard(town);
            if (place.run.Verdict == EconomyVerdict.Recession) hard.Add(town.LabelCap);
            else if (place.run.Verdict == EconomyVerdict.Boom) good.Add(town.LabelCap);
        }
        string world = VerdictLabel(World?.run.Verdict ?? EconomyVerdict.Normal);
        string text = hard.Count + good.Count == 0
            ? "PhobosEconomy_ReportQuiet".Translate(world.Named("WORLD")).Resolve()
            : "PhobosEconomy_Report".Translate((hard.Count == 0 ? "PhobosEconomy_ReportNone".Translate().Resolve() : hard.ToCommaList(useAnd: true)).Named("HARD"),
                (good.Count == 0 ? "PhobosEconomy_ReportNone".Translate().Resolve() : good.ToCommaList(useAnd: true)).Named("GOOD"), world.Named("WORLD")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        if (Seen.Wants("radio.economy-report", null))
            Seen.Note("radio.economy-report", null, text, null, new[] { new KeyValuePair<string, double>("hard", hard.Count), new KeyValuePair<string, double>("good", good.Count) });
    }

    // ---- Words ----

    public static string VerdictLabel(EconomyVerdict verdict) => verdict switch
    {
        EconomyVerdict.Boom => "PhobosEconomy_Boom".Translate().Resolve(),
        EconomyVerdict.Recession => "PhobosEconomy_Recession".Translate().Resolve(),
        _ => "PhobosEconomy_Normal".Translate().Resolve(),
    };

    /// <summary>
    /// What the sea means to a town (ST1 to ST3), for its card on the Ledger: a port, sheltered or not; its trade by sea and its partners across the water
    /// this quadrum; the trips the sea turned back. Null for a town that is no port.
    /// </summary>
    public static string? SeaLine(Settlement town)
    {
        if (!Ports.Is(town)) return null;
        var parts = new List<string> { (Ports.Sheltered(town) ? "PhobosLedger_EconomyHarbour" : "PhobosLedger_EconomyPort").Translate().Resolve() };
        if (Of(town) is { } place)
        {
            if (place.now.bySea > 0)
                parts.Add("PhobosLedger_EconomyBySea".Translate(((float)place.now.SeaShare).ToStringPercent().Named("SHARE")).Resolve());
            if (place.seaPartners.Count > 0) parts.Add("PhobosLedger_EconomySeaPartners".Translate(place.seaPartners.Count.Named("COUNT")).Resolve());
            if (place.now.StormLoss(F) >= 1)
                parts.Add("PhobosLedger_EconomyStormbound".Translate(place.now.stormbound.Named("COUNT"), ((int)place.now.StormLoss(F)).Named("SILVER")).Resolve());
        }
        return string.Join(" ", parts);
    }

    public static string GapText(double gap) => (gap >= 0 ? "+" : "") + (gap * 100).ToString("0.#") + "%";

    public static string CauseText(EconomyCause cause) => cause switch
    {
        EconomyCause.PoorHarvest => "PhobosEconomy_CausePoorHarvest".Translate().Resolve(),
        EconomyCause.GoodHarvest => "PhobosEconomy_CauseGoodHarvest".Translate().Resolve(),
        EconomyCause.TradeUp => "PhobosEconomy_CauseTradeUp".Translate().Resolve(),
        EconomyCause.TradeDown => "PhobosEconomy_CauseTradeDown".Translate().Resolve(),
        EconomyCause.Robbed => "PhobosEconomy_CauseRobbed".Translate().Resolve(),
        EconomyCause.Hit => "PhobosEconomy_CauseHit".Translate().Resolve(),
        EconomyCause.NewOwner => "PhobosEconomy_CauseNewOwner".Translate().Resolve(),
        EconomyCause.Nuclear => "PhobosEconomy_CauseNuclear".Translate().Resolve(),
        EconomyCause.PeopleLost => "PhobosEconomy_CausePeopleLost".Translate().Resolve(),
        EconomyCause.War => "PhobosEconomy_CauseWar".Translate().Resolve(),
        EconomyCause.Spill => "PhobosEconomy_CauseSpill".Translate().Resolve(),
        EconomyCause.Frost => "PhobosEconomy_CauseFrost".Translate().Resolve(),
        EconomyCause.Supplied => "PhobosEconomy_CauseSupplied".Translate().Resolve(),
        EconomyCause.Stormbound => "PhobosEconomy_CauseStormbound".Translate().Resolve(),
        EconomyCause.FedBySea => "PhobosEconomy_CauseFedBySea".Translate().Resolve(),
        EconomyCause.GoodsShort => "PhobosEconomy_CauseGoodsShort".Translate().Resolve(),
        EconomyCause.GoodsPlenty => "PhobosEconomy_CauseGoodsPlenty".Translate().Resolve(),
        EconomyCause.Fallout => "PhobosEconomy_CauseFallout".Translate().Resolve(),
        _ => "PhobosEconomy_CauseNone".Translate().Resolve(),
    };
}

/// <summary>Hears of what the economy counts from elsewhere, once at start-up: arrivals on the road, beaten raids' losses, nuclear bursts.</summary>
[StaticConstructorOnStartup]
public static class LivingEconomyStartup
{
    static LivingEconomyStartup()
    {
        RoadTravellers.Arrived += LivingEconomy.Arrived;
        RoadTravellers.LoadFigures = GoodsLoads.LoadFigures;
        // Coastal trade by sea (ST2, ST3): ships that sailed between ports, and trips the sea turned back.
        SeaTrade.Arrived += LivingEconomy.SeaArrived;
        SeaTrade.TurnedBack += LivingEconomy.SeaTurnedBack;
        // LR52: a ship caught out costs her port cargo; one a forecast held spared it.
        SeaTrade.CaughtOut += LivingEconomy.SeaCaughtOut;
        SeaTrade.ForecastHeld += LivingEconomy.SeaForecastHeld;
        SeaTrade.HeldInPort += LivingEconomy.SeaHeld;
        // LR66: a ship a weather radar warning turned back costs her port by her hours back.
        SeaTrade.WarnedHome += LivingEconomy.SeaWarnedHome;
        TownLosses.Lost += LivingEconomy.Lost;
        SkyBlackouts.Happened += LivingEconomy.Burst;
        StrikeBlame.Answered += LivingEconomy.Struck;
        // The planting calendar (PC1, PC2): the colony's frosts measured by the same figures as the towns', and the forecast window's way to the almanac.
        FrostCalendars.FiguresFrom = static () => LivingEconomy.F;
        FrostCalendars.Almanac = new AlmanacLink(MainTabWindow_PhobosLedger.OpenAlmanac, AlmanacDefOf.PhobosRadio_AlmanacBook.uiIcon ?? ThingDefOf.Silver.uiIcon,
            static () => RadioMod.Settings.livingEconomy);
    }
}
