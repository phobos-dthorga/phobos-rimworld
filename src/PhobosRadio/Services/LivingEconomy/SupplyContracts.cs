using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.Soil;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Supply contracts (Radio 0.392.0; docs/development/living-economy-next.md, CC1 to CC5; the owner's answers of 10 Dec 2026). After a hard quadrum, a town the
/// colony has heard of asks by letter for what its measured troubles call for (<see cref="SupplyContractRule"/>): medicine and lime after strikes, fertiliser
/// after a poor harvest, fuel at war. The letter answers back; yes makes a promise by mail (<see cref="MailPromises"/>), kept when goods that do the job come
/// to the town by any way the colony already has (a caravan's trade or gift, trade by radio, a drop pod, an airdrop). Goods are matched by what they do:
/// the game's medicine, anything the Framework's soil goods say sweetens (lime) or feeds (fertiliser) a field, anything the game's chemfuel generator burns.
/// Kept, the town pays its price (less what it already paid for those goods in trade) to the caravan there, or into the colony's account with its people,
/// or owes it until one of those can take it. Fuel is a war good: supplying one side of a war costs a little goodwill with each faction at war with it,
/// said before accepting (CC5). <b>The storyteller rule</b>: a contract sells goods; it never starts, lengthens or ends a war.
/// <para>Cost: once a quadrum, a few sums a town the colony has heard of; on a trade or gift to a town with an open contract, one pass over what came. Saved:
/// the promise (with the mail's), and what each town still owes, as one line.</para>
/// </summary>
public static class SupplyContracts
{
    /// <summary>The most asks a quadrum, nearest the colony's homes first [A]: letters, not a flood.</summary>
    public const int AsksAQuadrum = 3;

    public const string FactNeed = "need", FactWorth = "worth", FactPrice = "price", FactGot = "got", FactTrade = "trade";

    static EconomyFigures F => LivingEconomy.F;

    /// <summary>Whether supply contracts are on: the economy and their setting both.</summary>
    public static bool On => RadioMod.Settings.livingEconomy && RadioMod.Settings.supplyContracts;

    // ---- What does the job ----

    static ThingDef? fuelBurner;

    /// <summary>Whether a good does what a need asks for (CC1, "matched by what they do").</summary>
    public static bool Meets(ThingDef thing, SupplyNeed need) => need switch
    {
        SupplyNeed.Medicine => thing.IsMedicine,
        SupplyNeed.Lime => SoilGoods.Of(thing) is { Sweetens: true },
        SupplyNeed.Fertiliser => SoilGoods.Of(thing) is { Feeds: true },
        SupplyNeed.Fuel => Burns(thing),
        _ => false,
    };

    /// <summary>Whether the game's chemfuel generator burns it: chemfuel, and whatever another mod lets it burn.</summary>
    static bool Burns(ThingDef thing)
    {
        fuelBurner ??= DefDatabase<ThingDef>.GetNamedSilentFail("ChemfuelPoweredGenerator");
        return thing == ThingDefOf.Chemfuel || fuelBurner?.GetCompProperties<CompProperties_Refuelable>()?.fuelFilter?.Allows(thing) == true;
    }

    static readonly Dictionary<SupplyNeed, string> examples = new();

    /// <summary>A few goods that would do, by their names in this game, for the letter: those the game and its mods have, the cheapest first.</summary>
    public static string ExamplesOf(SupplyNeed need)
    {
        if (examples.TryGetValue(need, out string? said)) return said;
        List<string> some = DefDatabase<ThingDef>.AllDefsListForReading.Where(def => def.category == ThingCategory.Item && def.tradeability != Tradeability.None && Meets(def, need))
            .OrderBy(static def => def.BaseMarketValue).Take(4).Select(static def => def.label).ToList();
        return examples[need] = some.Count > 0 ? some.ToCommaList(useAnd: false) : NeedLabel(need);
    }

    public static string NeedLabel(SupplyNeed need) => need switch
    {
        SupplyNeed.Medicine => "PhobosSupply_NeedMedicine".Translate().Resolve(),
        SupplyNeed.Lime => "PhobosSupply_NeedLime".Translate().Resolve(),
        SupplyNeed.Fertiliser => "PhobosSupply_NeedFertiliser".Translate().Resolve(),
        _ => "PhobosSupply_NeedFuel".Translate().Resolve(),
    };

    // ---- Asks (CC1, CC2) ----

    /// <summary>
    /// A town's quadrum is closing: its needs are read from what it measured, before the turn clears it. Kept for <see cref="Ask"/>, which picks the
    /// nearest few once every town is judged.
    /// </summary>
    internal static void Note(Settlement town, EconomyPlace place, int people, List<(Settlement Town, SupplyNeed Need, double Worth)> asks)
    {
        if (!On || !LivingEconomy.Known(town) || town.Faction.HostileTo(Faction.OfPlayer) || Open(town) != null) return;
        float share = place.now.days > 0 ? place.now.HarvestShare(F) : 1f;
        if (SupplyContractRule.Ask(SupplyContractRule.Needs(place.now, share, people, F), F) is { } ask) asks.Add((town, ask.Need, ask.Worth));
    }

    /// <summary>The quadrum's asks, the nearest towns to a home first, at most <see cref="AsksAQuadrum"/>: each a letter that answers back.</summary>
    internal static void Ask(List<(Settlement Town, SupplyNeed Need, double Worth)> asks)
    {
        if (asks.Count == 0) return;
        List<Map> homes = Find.Maps.Where(static map => map.IsPlayerHome).ToList();
        if (homes.Count == 0) return;
        foreach (var (town, need, worth) in asks.OrderBy(each => homes.Min(home => Find.WorldGrid.ApproxDistanceInTiles(home.Tile, each.Town.Tile))).Take(AsksAQuadrum))
        {
            int price = Mathf.RoundToInt((float)SupplyContractRule.Price(worth, LivingEconomy.Hardship(town), F));
            int days = Mathf.Max(1, Mathf.RoundToInt(F.supplyDays));
            var letter = (ChoiceLetter_PhobosSupplyOffer)LetterMaker.MakeLetter(SupplyDefOf.PhobosRadio_SupplyOffer);
            letter.Set(town, need, Mathf.RoundToInt((float)worth), price, Find.TickManager.TicksGame + days * GenDate.TicksPerDay);
            Find.LetterStack.ReceiveLetter(letter);
            if (Seen.Wants("radio.supply-contract", null, "asked"))
                Seen.Note("radio.supply-contract", null, town.LabelCap + ": " + need, "asked", new[] { new KeyValuePair<string, double>("worth", worth), new KeyValuePair<string, double>("price", price) });
        }
    }

    /// <summary>The factions at war with a town's people, where another mod lists wars: whom a war good to it would anger (CC5).</summary>
    public static List<Faction> Enemies(Settlement town) => TownHolders.OfOthers(town) is not { } faction || !FactionWars.Listed ? new List<Faction>()
        : Find.FactionManager.AllFactionsListForReading.Where(other => other != faction && !other.IsPlayer && !other.defeated && FactionWars.AtWar(faction, other)).ToList();

    /// <summary>Why the colony cannot take an ask now; null when it can.</summary>
    public static string? AcceptRefusal(Settlement? town) =>
        town is not { Destroyed: false } ? "PhobosSupply_TownGone".Translate().Resolve()
        : town.Faction.HostileTo(Faction.OfPlayer) ? "PhobosSupply_TownHostile".Translate(town.LabelCap.Named("TOWN")).Resolve()
        : Find.AnyPlayerHomeMap == null ? "PhobosSupply_NoHome".Translate().Resolve()
        : null;

    /// <summary>Yes: a promise to the town, due when the ask ends.</summary>
    public static void Accept(Settlement town, SupplyNeed need, int worth, int price, int until)
    {
        if (AcceptRefusal(town) != null || Find.AnyPlayerHomeMap?.Parent is not { } home) return;
        string data = MailFactsRule.Set(MailFactsRule.Set(MailFactsRule.Set("", FactNeed, new[] { ((int)need).ToString(CultureInfo.InvariantCulture) }),
            FactWorth, new[] { worth.ToString(CultureInfo.InvariantCulture) }), FactPrice, new[] { price.ToString(CultureInfo.InvariantCulture) });
        float days = Mathf.Max(0.5f, (until - Find.TickManager.TicksGame) / (float)GenDate.TicksPerDay);
        MailPromise promise = MailPromises.Make(SupplyDefOf.PhobosRadio_PromiseSupply, home, town,
            "PhobosSupply_What".Translate(NeedLabel(need).Named("NEED"), worth.Named("WORTH")).Resolve(), days, data);
        MailPromises.Read(promise);
        Messages.Message("PhobosSupply_Accepted".Translate(town.LabelCap.Named("TOWN"), NeedLabel(need).Named("NEED"), worth.Named("WORTH"), price.Named("PRICE"),
            Mathf.RoundToInt(days).Named("DAYS")).Resolve(), new LookTargets(town), MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.supply-contract", null, "taken")) Seen.Note("radio.supply-contract", null, town.LabelCap + ": " + need, "taken");
    }

    /// <summary>The open contract with a town, if any.</summary>
    public static MailPromise? Open(Settlement town) =>
        MailPromises.All.FirstOrDefault(promise => promise.Open && promise.to == town && promise.def == SupplyDefOf.PhobosRadio_PromiseSupply);

    static int Number(MailPromise promise, string fact) => MailFactsRule.Numbers(promise.data, fact).FirstOrDefault();

    static void SetNumber(MailPromise promise, string fact, int value) =>
        promise.data = MailFactsRule.Set(promise.data, fact, new[] { value.ToString(CultureInfo.InvariantCulture) });

    // ---- Delivery (CC3, CC4, CC5) ----

    /// <summary>
    /// What a trade or a gift brought a town, thing by thing (TownSavings.WithoutSets, beside the promises by mail): the goods that do the job count
    /// towards its contract, and their worth helps it recover. Met, the contract is kept and paid.
    /// </summary>
    internal static void Came(Settlement town, IEnumerable<(ThingDef Thing, int Count, float Worth)> came, bool gift)
    {
        if (Open(town) is not { } promise) return;
        SupplyNeed need = (SupplyNeed)Mathf.Clamp(Number(promise, FactNeed), 0, (int)SupplyNeed.Fuel);
        int value = Mathf.RoundToInt(came.Where(each => Meets(each.Thing, need)).Sum(static each => each.Count * each.Worth));
        if (value <= 0) return;
        int worth = Number(promise, FactWorth), got = Number(promise, FactGot);
        // Its recovery counts only up to the ask's worth: goods beyond it are ordinary trade.
        if (LivingEconomy.Of(town) is { } place) place.now.supplied += SupplyContractRule.Recovery(Mathf.Min(value, Mathf.Max(0, worth - got)), worth, F);
        SetNumber(promise, FactGot, got + value);
        if (!gift) SetNumber(promise, FactTrade, Number(promise, FactTrade) + value);
        if (got + value < worth)
        {
            Messages.Message("PhobosSupply_Part".Translate(town.LabelCap.Named("TOWN"), (got + value).Named("GOT"), worth.Named("WORTH")).Resolve(), new LookTargets(town),
                MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        MailPromises.Keep(promise);
        int owed = Mathf.RoundToInt((float)SupplyContractRule.StillOwed(Number(promise, FactPrice), Number(promise, FactTrade)));
        string paid = Pay(town, owed);
        string text = "PhobosSupply_Met".Translate(town.LabelCap.Named("TOWN"), NeedLabel(need).Named("NEED"), paid.Named("PAID")).Resolve();
        if (SupplyContractRule.WarGood(need) && Enemies(town) is { Count: > 0 } enemies)
        {
            foreach (Faction enemy in enemies)
                enemy.TryAffectGoodwillWith(Faction.OfPlayer, -F.supplyWarGoodwill, canSendMessage: false, canSendHostilityLetter: true);
            text += " " + "PhobosSupply_EnemiesNoticed".Translate(enemies.Select(static each => each.Name).ToCommaList(useAnd: true).Named("ENEMIES"),
                F.supplyWarGoodwill.Named("GOODWILL")).Resolve();
        }
        Find.LetterStack.ReceiveLetter("PhobosSupply_MetLabel".Translate(town.LabelCap.Named("TOWN")), text, LetterDefOf.PositiveEvent, new LookTargets(town), town.Faction);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.supply-contract", null, "met"))
            Seen.Note("radio.supply-contract", null, town.LabelCap + ": " + need, "met", new[] { new KeyValuePair<string, double>("worth", worth), new KeyValuePair<string, double>("owed", owed) });
    }

    /// <summary>The town pays what it owes: to the colony's caravan there, else into the colony's account with its people, else it owes it. Returns the words.</summary>
    internal static string Pay(Settlement town, int owed)
    {
        if (owed <= 0) return "PhobosSupply_PaidInTrade".Translate().Resolve();
        if (CreditUnion.CaravanAt(town) is { } caravan)
        {
            Give(caravan, owed);
            return "PhobosSupply_PaidCaravan".Translate(owed.Named("SILVER")).Resolve();
        }
        if ((CreditUnion.Of(town) ?? CreditUnion.Accounts.FirstOrDefault(each => each.faction == town.Faction)) is { } account)
        {
            CreditUnion.Change(account, owed, CreditUnionEntry.Supplied);
            return "PhobosSupply_PaidAccount".Translate(owed.Named("SILVER"), account.townName.Named("BANK")).Resolve();
        }
        GameComponent_PhobosEconomy.Current?.Owe(town.ID, owed);
        return "PhobosSupply_Owed".Translate(owed.Named("SILVER")).Resolve();
    }

    static void Give(Caravan caravan, int amount)
    {
        while (amount > 0)
        {
            Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
            silver.stackCount = Mathf.Min(amount, ThingDefOf.Silver.stackLimit);
            amount -= silver.stackCount;
            CaravanInventoryUtility.GiveThing(caravan, silver);
        }
    }

    /// <summary>Once a day: what towns owe for met contracts is paid once a caravan of the colony's is there, or an account with their people opens.</summary>
    internal static void Daily(GameComponent_PhobosEconomy store)
    {
        foreach (KeyValuePair<int, int> each in store.SupplyOwed.ToList())
        {
            if (Find.WorldObjects.Settlements.FirstOrDefault(town => town.ID == each.Key) is not { Destroyed: false } town || town.Faction.HostileTo(Faction.OfPlayer))
            {
                store.Owe(each.Key, -each.Value);
                continue;
            }
            if (CreditUnion.CaravanAt(town) == null && CreditUnion.Of(town) == null && !CreditUnion.Accounts.Any(account => account.faction == town.Faction)) continue;
            store.Owe(each.Key, -each.Value);
            string paid = Pay(town, each.Value);
            Messages.Message("PhobosSupply_PaidLater".Translate(town.LabelCap.Named("TOWN"), paid.Named("PAID")).Resolve(), new LookTargets(town), MessageTypeDefOf.PositiveEvent);
        }
    }
}

/// <summary>A town's ask for supplies (CC2): yes makes a promise by mail; no costs nothing. Its terms are in its words, war goods' goodwill included.</summary>
public class ChoiceLetter_PhobosSupplyOffer : ChoiceLetter_PhobosOffer
{
    Settlement? town;
    int need, worth, price, until;

    public void Set(Settlement from, SupplyNeed asked, int worthOf, int priceOf, int ends)
    {
        (town, need, worth, price, until) = (from, (int)asked, worthOf, priceOf, ends);
        EndsAt(ends);
        relatedFaction = from.Faction;
        lookTargets = new LookTargets(new GlobalTargetInfo(from));
        Label = "PhobosSupply_AskLabel".Translate(from.LabelCap.Named("TOWN"));
        List<Faction> enemies = SupplyContracts.Enemies(from);
        string war = SupplyContractRule.WarGood(asked) && enemies.Count > 0
            ? "\n\n" + "PhobosSupply_AskWarGood".Translate(enemies.Select(static each => each.Name).ToCommaList(useAnd: true).Named("ENEMIES"),
                LivingEconomy.F.supplyWarGoodwill.Named("GOODWILL")).Resolve()
            : "";
        Text = "PhobosSupply_Ask".Translate(from.LabelCap.Named("TOWN"), SupplyContracts.NeedLabel(asked).Named("NEED"), worthOf.Named("WORTH"), priceOf.Named("PRICE"),
            Mathf.RoundToInt((ends - Find.TickManager.TicksGame) / (float)GenDate.TicksPerDay).Named("DAYS"), SupplyContracts.ExamplesOf(asked).Named("EXAMPLES")).Resolve() + war;
    }

    protected override bool StillOpen => town is { Destroyed: false } && SupplyContracts.Open(town) == null;

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            yield return Answer("PhobosSupply_Yes".Translate(), () => SupplyContracts.Accept(town!, (SupplyNeed)need, worth, price, until), SupplyContracts.AcceptRefusal(town));
            yield return Answer("PhobosSupply_No".Translate(), () =>
            {
                if (Seen.Wants("radio.supply-contract", null, "declined")) Seen.Note("radio.supply-contract", null, town?.LabelCap ?? "?", "declined");
            });
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref town, "PhobosSupplyTown");
        Scribe_Values.Look(ref need, "PhobosSupplyNeed");
        Scribe_Values.Look(ref worth, "PhobosSupplyWorth");
        Scribe_Values.Look(ref price, "PhobosSupplyPrice");
        Scribe_Values.Look(ref until, "PhobosSupplyUntil");
    }
}

[DefOf]
public static class SupplyDefOf
{
    public static LetterDef PhobosRadio_SupplyOffer = null!;
    public static PhobosMailPromiseDef PhobosRadio_PromiseSupply = null!;

    static SupplyDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SupplyDefOf));
}
