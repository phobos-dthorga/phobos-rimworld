using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Trade;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What towns put by towards their next radio, and what the colony gives them (Radio 0.208.0; docs/development/living-region.md, LR4 and LR29; the owner, 4 Dec 2026: "Maybe trade or gifts can affect
/// the outcome too?"). A little of every trade goes there, a gift whole, and a town's own trade adds a very little. With enough, it buys what it lacks most, or what the colony's gifts were for. A
/// radio of the colony's own, given or sold, goes up at once, in a town of tribespeople too.
/// <para>Cost: one sum when a trade or a gift ends. Once a day, one sum for a fifth of the towns looked at so far, and a look at what it lacks only for one that could pay for something.</para>
/// </summary>
public static class TownSavings
{
    static PhobosTownRadioRulesDef Rules => PhobosTownRadioRulesDef.Only;

    /// <summary>What a town has put by, today.</summary>
    internal static double Now(Settlement town, TownRadio held) => held.savedOn < 0 ? 0.0
        : TownChangeRule.Saved(held.saved, held.savedOn, TownRadios.Today, TownKinds.Of(town)?.People ?? 0,
            SettlementRadios.KitOf(town) == null || RadioMod.Settings.townChanges == TownChanging.Never ? 0.0 : Rules.ownPerPersonYear);

    internal static void Put(Settlement town, TownRadio held, double silver, bool ours)
    {
        held.saved = System.Math.Max(0.0, Now(town, held) + silver);
        held.savedOn = TownRadios.Today;
        if (ours) held.helped += silver;
        held.helped = System.Math.Min(held.helped, held.saved);
        TownRadios.Changed();
    }

    /// <summary>Whether a town could have radios by the colony's doing: one whose radios may change, or one of a faction that keeps none.</summary>
    static bool CouldHave(Settlement town) => TownRadios.MayChange(town)
        || town is { Destroyed: false, Faction: { IsPlayer: false, defeated: false } } && TownKinds.Of(town) != null && SettlementRadios.KitOf(town) == null && Rules.givenKit != null;

    /// <summary>What a town could have on the air and has not.</summary>
    static List<PhobosTownRadioPartDef> Lacks(Settlement town)
    {
        List<PhobosTownRadioPartDef> has = TownRadios.OwnedBy(town);
        bool near = has.Exists(static part => part.Near), coast = WorldPlaces.OnSurface(town.Tile) && Find.World.CoastDirectionAt(town.Tile).IsValid;
        return PhobosTownRadioPartDef.InOrder.Where(part => part.price > 0f && !part.receiveOnly && !has.Contains(part) && (coast || !part.needsCoast) && (near || !part.NeedsNear)).ToList();
    }

    /// <summary>What a town buys next: what the colony's gifts are for, once there were any, else what towns like it most often have. Null with nothing it wants.</summary>
    internal static PhobosTownRadioPartDef? Next(Settlement town, TownRadio? held)
    {
        List<PhobosTownRadioPartDef> lacks = Lacks(town);
        if (held is { wish: { } wish, helped: > 0.0 } && lacks.Contains(wish)) return wish;
        // Where nobody keeps radio, nobody saves for one by themselves.
        if (lacks.Count == 0 || SettlementRadios.KitOf(town) == null) return null;
        TownRadios.Land land = TownRadios.LandOf(town);
        int people = TownKinds.Of(town)?.People ?? 0;
        int next = TownChangeRule.Next(lacks.ConvertAll(part => (TownRadios.ChanceOf(part, town, people, land, TownMixing.Mixed), (double)part.price)));
        return next < 0 ? null : lacks[next];
    }

    /// <summary>Once a day: whoever has enough buys something. Those the colony helped are looked at every day, the rest every fifth.</summary>
    internal static void Daily(Dictionary<int, TownRadio> towns)
    {
        int today = TownRadios.Today;
        float least = PhobosTownRadioPartDef.InOrder.Where(static part => part.price > 0f).Select(static part => part.price).DefaultIfEmpty(float.MaxValue).Min();
        foreach (Settlement town in Find.WorldObjects.Settlements.ToList())
        {
            if (!towns.TryGetValue(town.ID, out TownRadio? held)) continue;
            if (held.savedOn < 0)
            {
                // It has been looked at for the first time: it saves from here on.
                if (held.drawn || held.whole) held.savedOn = today;
                continue;
            }
            if (held.helped <= 0.0 && town.ID % 5 != today % 5) continue;
            double now = Now(town, held);
            if (now < least || !CouldHave(town) || Next(town, held) is not { } next || now < next.price) continue;
            Buy(town, next);
        }
    }

    /// <summary>A town buys a part, and puts it up.</summary>
    internal static void Buy(Settlement town, PhobosTownRadioPartDef part)
    {
        TownRadio held = TownRadios.Held(town);
        bool helped = held.helped >= part.price * 0.25;
        double left = Now(town, held) - part.price;
        PutUp(town, new List<PhobosTownRadioPartDef> { part });
        (held.saved, held.savedOn, held.helped) = (System.Math.Max(0.0, left), TownRadios.Today, System.Math.Max(0.0, held.helped - part.price));
        PhobosTownEventDef how = helped ? TownHappeningDefOf.PhobosRadio_PastPlayWithYourHelp : TownHappeningDefOf.PhobosRadio_PastPlayBought;
        TownEvent happened = TownPast.Add(town, held, how, part.defName, told: false);
        Announce(town, held, part, happened, helped);
        TownYears.Note(held, helped ? TownDid.Helped : TownDid.Bought, part.defName, happened.told);
    }

    static void PutUp(Settlement town, List<PhobosTownRadioPartDef> parts)
    {
        bool first = SettlementRadios.KitOf(town) == null;
        TownRadio held = first ? TownRadios.Held(town) : TownRadios.ToChange(town);
        // What was told of its past so far stays as it was told.
        TownPast.Keep(town, held);
        if (first) (held.given, held.drawn, held.whole, held.parts) = (true, true, false, new List<PhobosTownRadioPartDef>());
        held.parts = PhobosTownRadioPartDef.InOrder.Where(part => !part.receiveOnly && (held.parts.Contains(part) || parts.Contains(part))).ToList();
        TownYears.Over(held, held.down.Where(each => parts.Contains(each.part)));
        held.down.RemoveAll(each => parts.Contains(each.part));
        if (held.wish != null && parts.Contains(held.wish)) held.wish = null;
        TownRadios.Changed(held);
    }

    /// <summary>They call the colony first on the new set, where it reaches and somebody listens. Else word comes of one the colony helped with, and any other is there to be found.</summary>
    static void Announce(Settlement town, TownRadio held, PhobosTownRadioPartDef part, TownEvent happened, bool helped)
    {
        bool calls = !town.Faction.HostileTo(Faction.OfPlayer) && part.bands.Count > 0 && Hears(town, part);
        if (!calls && !helped)
        {
            // There is something to find out again.
            held.told = false;
            TownRadios.Changed();
            return;
        }
        happened.told = true;
        if (!held.heard.Contains(part)) held.heard.Add(part);
        TownRadios.Changed();
        string words = happened.Words(town);
        TownRadios.Say((calls ? "PhobosRadioTown_CallsFirst".Translate(town.LabelCap.Named("TOWN"), part.SetLabel.Named("SET"), words.Named("WHAT"))
            : "PhobosRadioTown_WordOfSet".Translate(town.LabelCap.Named("TOWN"), words.Named("WHAT"))).Resolve(), town, MessageTypeDefOf.PositiveEvent);
        string how = calls ? "called" : "word";
        if (Seen.Wants("radio.town-new-set", null, how)) Seen.Note("radio.town-new-set", null, town.LabelCap + ", " + part.label, how);
    }

    static bool Hears(Settlement town, PhobosTownRadioPartDef part)
    {
        if (SettlementRadios.KitOf(town) is not { radio: { } set } || TownRadios.Make(set, new List<PhobosTownRadioPartDef> { part }, TownKinds.Of(town)?.People ?? 0) is not { } end) return false;
        return TownOwners.HomeHearing(new RelayNode(end, town.Tile, town.LabelCap, town, SiteMetres: RelayNode.SiteOf(town.Tile))) != null;
    }

    /// <summary>A town lost people to a beaten raid (Radio 0.233.0; docs/development/location-matters-lessons.md, LM3, heard through the Framework's
    /// <see cref="TownLosses.Lost"/>): it takes from its savings to arm and keep the next, so its radios grow more slowly. Never below nothing.</summary>
    internal static void Lost(Settlement town, int people)
    {
        if (people <= 0 || !TownRadios.MayChange(town) || TownRadios.HeldOf(town) is not { savedOn: >= 0 } held) return;
        double before = Now(town, held), silver = System.Math.Min(before, people * (double)Rules.lossSilver);
        if (silver < 0.5) return;
        Put(town, held, -silver, ours: false);
        if (Seen.Wants("radio.town-savings-lost", null)) Seen.Note("radio.town-savings-lost", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("silver", silver) });
    }

    // ---- Trade and gifts ----

    /// <summary>A trade with a town ended, with this much changing hands either way; <paramref name="bySea"/> with the skipper of one of its ships; not <paramref name="seen"/>, with nobody of the colony's there.</summary>
    internal static void Traded(Settlement town, double value, bool away, bool bySea = false, bool seen = true)
    {
        // Radio 0.367.0 (EC1): the trade counts for the town's economy, whatever its radios; by sea, it is marked so (ST2).
        LivingEconomy.Traded(town, value, bySea, seen);
        double silver = value * (away ? Rules.tradeShare : Rules.visitorShare);
        if (silver < 0.5 || !TownRadios.MayChange(town)) return;
        Put(town, TownRadios.Held(town), silver, ours: true);
        TownYears.Note(TownRadios.Held(town), TownDid.Trade, silver);
        string how = away ? "in the town" : "with visitors";
        if (Seen.Wants("radio.town-savings", null, how)) Seen.Note("radio.town-savings", null, town.LabelCap, how, new[] { new KeyValuePair<string, double>("silver", silver) });
    }

    /// <summary>A gift reached a town. It goes to what is broken first, and then to what they save for.</summary>
    internal static void Given(Settlement town, double value)
    {
        // Radio 0.269.0 (MA19): the same gift counts for more in a village and less in a city.
        value *= TownPost.GiftShare(town);
        if (value < 0.5 || !CouldHave(town)) return;
        TownRadio held = TownRadios.Held(town);
        TownYears.Note(held, TownDid.Gift, value);
        var said = new List<string>();
        if (TownHappenings.PaidFor(town, held, ref value) is { } mending) said.Add(mending);
        // Where nobody keeps radio a gift is for one only if the player says so.
        if (value >= 0.5 && (SettlementRadios.KitOf(town) != null || held.wish != null))
        {
            Put(town, held, value, ours: true);
            if (Next(town, held) is { } next)
                said.Add("PhobosRadioTown_GiftSaved".Translate(town.LabelCap.Named("TOWN"), next.SetLabel.Named("SET"), AlongText(Now(town, held), next.price).Named("ALONG")).Resolve());
            if (Seen.Wants("radio.town-savings", null, "a gift")) Seen.Note("radio.town-savings", null, town.LabelCap, "a gift", new[] { new KeyValuePair<string, double>("silver", value) });
        }
        if (said.Count > 0) TownRadios.Say(string.Join(" ", said), town, MessageTypeDefOf.PositiveEvent);
    }

    /// <summary>One of the colony's own sets came to a town: what it lacks of what the set does is on the air there at once, and what was silent works again. False for anything they have no use for.</summary>
    internal static bool SetCame(Settlement town, ThingDef thing)
    {
        if (!PhobosTownRadioPartDef.InOrder.Exists(part => part.sets.Contains(thing)) || !CouldHave(town)) return false;
        TownRadio held = TownRadios.Held(town);
        List<PhobosTownRadioPartDef> lacks = Lacks(town);
        List<PhobosTownRadioPartDef> parts = PhobosTownRadioPartDef.InOrder.Where(part => part.sets.Contains(thing) && (lacks.Contains(part) || held.down.Exists(each => each.part == part))).ToList();
        if (parts.Count == 0) return false;
        bool first = SettlementRadios.KitOf(town) == null;
        PutUp(town, parts);
        foreach (PhobosTownRadioPartDef part in parts)
            if (!held.heard.Contains(part)) held.heard.Add(part);
        TownEvent happened = TownPast.Add(town, held, TownHappeningDefOf.PhobosRadio_PastPlayGiven, parts[0].defName, told: true);
        foreach (PhobosTownRadioPartDef part in parts) TownYears.Note(held, TownDid.Given, part.defName);
        TownRadios.Say((first ? "PhobosRadioTown_FirstSet".Translate(town.LabelCap.Named("TOWN"), TownRadios.NamesOf(parts).Named("PARTS"))
            : "PhobosRadioTown_SetUp".Translate(happened.Words(town).Named("WHAT"), town.LabelCap.Named("TOWN"), TownRadios.NamesOf(parts).Named("PARTS"))).Resolve(), town, MessageTypeDefOf.PositiveEvent);
        string how = first ? "their first" : "another";
        if (Seen.Wants("radio.town-given", null, how)) Seen.Note("radio.town-given", null, town.LabelCap + ": " + TownRadios.NamesOf(parts), how);
        return true;
    }

    /// <summary>What came to a town, thing by thing: one of each kind of set it can use goes up, and the rest counts for what it is worth.</summary>
    internal static double WithoutSets(Settlement town, IEnumerable<(ThingDef Thing, int Count, float Worth)> things, bool gift)
    {
        List<(ThingDef Thing, int Count, float Worth)> came = things.ToList();
        SkyCrossfire.Came(town, came);
        // Radio 0.268.0 (MA13): goods promised to it by letter are counted against the promise.
        RadioPromises.Came(town, came);
        // Radio 0.392.0 (CC3): goods that do what its supply contract asks count towards it, paid for in trade or given.
        SupplyContracts.Came(town, came, gift);
        // Radio 0.411.0 (CS11): given to a client town, it counts towards what the town called for.
        ClientCalls.Came(town, came, gift);
        double value = 0;
        foreach ((ThingDef thing, int count, float worth) in came) value += worth * (SetCame(town, thing) ? count - 1 : count);
        return value;
    }

    /// <summary>A client's own radio station was built at a town (Radio 0.411.0, CS9): what it lacks, up to a set that talks, goes up at once. False where
    /// it lacks nothing it could use.</summary>
    internal static bool StationBuilt(Settlement town)
    {
        if (!CouldHave(town)) return false;
        var parts = new List<PhobosTownRadioPartDef>();
        foreach (PhobosTownRadioPartDef part in Lacks(town))
        {
            parts.Add(part);
            if (!part.receiveOnly && part.bands.Count > 0) break;
        }
        if (parts.Count == 0) return false;
        TownRadio held = TownRadios.Held(town);
        PutUp(town, parts);
        TownEvent happened = TownPast.Add(town, held, TownHappeningDefOf.PhobosRadio_PastPlayBought, parts[parts.Count - 1].defName, told: false);
        Announce(town, held, parts[parts.Count - 1], happened, helped: true);
        return true;
    }

    internal static ThingDef KindOf(Thing thing) => (thing.GetInnerIfMinified() ?? thing).def;

    /// <summary>
    /// The town a trade is with: the one traded in, by hand or by radio, or whose shop, mine or farm it is; the home port of a ship's skipper who called (ST2, by sea); or the nearest of a
    /// visiting trader's, who carries it home. Null for a ship in orbit, or the player's own.
    /// </summary>
    internal static (Settlement Town, bool Away, bool BySea)? TownOf(ITrader trader)
    {
        Settlement? town = trader switch
        {
            Settlement there => there,
            // By radio; and since Radio 0.567.0 a shop of the town's, or its mine or farm out on its land: the town's trade.
            ITownPricedTrader { PricesOf: { } its } => its,
            _ => null,
        };
        if (town != null) return town.Faction is { IsPlayer: false } ? (town, true, false) : null;
        if (trader is not Pawn { Faction: { IsPlayer: false } faction, MapHeld: { } map } pawn) return null;
        if (SeaTrade.HomePortOf?.Invoke(pawn) is { Destroyed: false, Faction: { IsPlayer: false } } port) return (port, false, true);
        Settlement? nearest = Find.WorldObjects.Settlements.Where(each => each.Faction == faction).OrderBy(each => SpacePath.Apart(map.Tile, each.Tile)).FirstOrDefault();
        return nearest == null ? null : (nearest, false, false);
    }

    /// <summary>A gift's worth, however it came: silver towards a radio, and a share of it to the town's purse for works (Radio 0.543.0).</summary>
    internal static void Gifted(Settlement town, double value)
    {
        Given(town, value);
        GameComponent_PhobosWorksPurses.Current?.Gift(town, value);
    }

    /// <summary>A gift by drop pod, airdrop or supply run, before the game takes it.</summary>
    internal static void FromGift(List<ActiveTransporterInfo> pods, Settlement town)
    {
        List<(ThingDef, int, float)> goods = pods.SelectMany(static pod => pod.innerContainer).Where(static thing => thing is not Pawn)
            .Select(static thing => (KindOf(thing), thing.stackCount, thing.MarketValue)).ToList();
        // Radio 0.567.0 (YD27): what came counts in the town's goods.
        ColonyTrade.Record(town, new List<(ThingDef, int, float)>(), goods);
        Gifted(town, WithoutSets(town, goods, gift: true));
    }

    // ---- What its card says, and what gifts are for ----

    internal static string AlongText(double saved, double price) => (TownChangeRule.Along(saved, price) switch
    {
        0 => "PhobosRadioTown_Along0".Translate(),
        1 => "PhobosRadioTown_Along1".Translate(),
        2 => "PhobosRadioTown_Along2".Translate(),
        3 => "PhobosRadioTown_Along3".Translate(),
        _ => "PhobosRadioTown_Along4".Translate(),
    }).Resolve();

    /// <summary>What a town saves for and how far along it is, once the colony knows the town a little; null with nothing to say. Enemies do not tell.</summary>
    internal static string? CardLine(Settlement town) => Along(town) is not var (next, saved) ? null
        : "PhobosRadioTown_Saving".Translate(next.SetLabel.Named("SET"), AlongText(saved, next.price).Named("ALONG")).Resolve();

    /// <summary>The same as a part and the silver put by for it.</summary>
    internal static (PhobosTownRadioPartDef Next, double Saved)? Along(Settlement town)
    {
        TownRadio? held = TownRadios.HeldOf(town);
        if (!CouldHave(town) || town.Faction.HostileTo(Faction.OfPlayer)) return null;
        if (!TownRadios.AllKnown(town) && held is not ({ heard.Count: > 0 } or { helped: > 0.0 }) || Next(town, held) is not { } next) return null;
        return (next, held == null ? 0.0 : Now(town, held));
    }

    /// <summary>What the colony's gifts to a town could be for; empty where they change nothing on the air.</summary>
    public static List<PhobosTownRadioPartDef> Purposes(Settlement town) => CouldHave(town) && !town.Faction.HostileTo(Faction.OfPlayer) ? Lacks(town) : new List<PhobosTownRadioPartDef>();

    public static PhobosTownRadioPartDef? PurposeOf(Settlement town) => TownRadios.HeldOf(town)?.wish;

    /// <summary>The player says what gifts to a town are for; null for whatever they choose.</summary>
    public static void SetPurpose(Settlement town, PhobosTownRadioPartDef? part)
    {
        TownRadios.Held(town).wish = part;
        TownRadios.Changed();
        if (Seen.Wants("radio.town-purpose", null)) Seen.Note("radio.town-purpose", null, town.LabelCap + ": " + (part?.label ?? "-"));
    }
}

/// <summary>Hears of a town's losses to a beaten raid from the Framework, once, at start-up (Radio 0.233.0, LM3).</summary>
[StaticConstructorOnStartup]
public static class TownSavingsLosses
{
    static TownSavingsLosses() => TownLosses.Lost += TownSavings.Lost;
}

/// <summary>
/// Counts what a trade or a gift was worth once it is done (Radio 0.208.0, LR29), whoever the trader is. The game has one call for both. What was agreed is read before, since the game clears it, and
/// counted after, only if the trade was made. Nothing of the trade itself is changed. Cost: one pass over the window's lines when the player accepts.
/// </summary>
[HarmonyPatch(typeof(TradeDeal), nameof(TradeDeal.TryExecute))]
public static class TownTradePatch
{
    public sealed record Agreed(Settlement Town, bool Away, bool Gift, List<(ThingDef Thing, int Count, float Worth)> ToThem, List<(ThingDef Thing, int Count, float Worth)> FromThem, bool BySea)
    {
        public double ToUs => FromThem.Sum(static each => (double)each.Count * each.Worth);
    }

    public static void Prefix(TradeDeal __instance, out Agreed? __state)
    {
        __state = null;
        if (TradeSession.trader is not { } trader || TownSavings.TownOf(trader) is not { } place) return;
        List<(ThingDef, int, float)> toThem = new(), fromThem = new();
        foreach (Tradeable each in __instance.AllTradeables)
        {
            if (each.ActionToDo == TradeAction.None || !each.HasAnyThing || each.AnyThing is Pawn || each.IsCurrency && !TradeSession.giftMode) continue;
            int count = System.Math.Abs(each.CountToTransfer);
            (each.ActionToDo == TradeAction.PlayerSells ? toThem : fromThem).Add((TownSavings.KindOf(each.AnyThing), count, each.BaseMarketValue));
        }
        if (toThem.Count > 0 || fromThem.Count > 0) __state = new Agreed(place.Town, place.Away, TradeSession.giftMode, toThem, fromThem, place.BySea);
    }

    public static void Postfix(bool __result, Agreed? __state)
    {
        if (!__result || __state is not { Town.Destroyed: false } deal) return;
        // Radio 0.567.0 (YD27): what the colony took and brought moves the town's prices, by family of goods.
        ColonyTrade.Record(deal.Town, deal.FromThem, deal.ToThem);
        // A set sold to a visitor is their trade goods; one brought to a town goes up there.
        double value = deal.Away ? TownSavings.WithoutSets(deal.Town, deal.ToThem, deal.Gift) : deal.ToThem.Sum(static each => (double)each.Count * each.Worth);
        if (deal.Gift) TownSavings.Gifted(deal.Town, value);
        else TownSavings.Traded(deal.Town, value + deal.ToUs, deal.Away, deal.BySea);
    }
}
