using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using Phobos.Framework.Identity;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>
/// Client states (Radio 0.408.0; docs/development/client-states-wars-diplomacy.md, slice 1: CS1, CS2, CS4 to CS6, CS8, CS10, CS13, CS14): founding one
/// with real people and goods, what may be asked of it and how it comes, its loyalty summed each day, its growth each quadrum, its tiers, and its end.
/// UI asks here; nothing here draws. <b>No dice</b>: generated names and people are the only chance (the owner's rule).
/// </summary>
[StaticConstructorOnStartup]
public static class ClientStates
{
    /// <summary>The research that opens client states (the owner's card of 12 Dec 2026: medieval, 1,200).</summary>
    public const string ResearchName = "PhobosRadio_Statecraft";

    /// <summary>The client faction types, lowest tier first: a tribe, a realm, a state, a commonwealth, a federation.</summary>
    static readonly string[] TierDefNames =
    {
        "PhobosRadio_ClientTribe", "PhobosRadio_ClientRealm", "PhobosRadio_ClientState", "PhobosRadio_ClientCommonwealth", "PhobosRadio_ClientFederation",
    };

    static readonly AccessTools.FieldRef<Settlement, Material> CachedMat = AccessTools.FieldRefAccess<Settlement, Material>("cachedMat");

    static ClientStates()
    {
        TownKinds.PeopleCounted = static town => Store?.PeopleOf(town);
        // Radio 0.526.0: how a town is doing, for the Framework's parts without the living economy (the yards that build factions' vessels).
        TownFortunes.VerdictFrom = static town => Verdict(town);
        // Radio 0.487.0: a client state keeps the colony's flights on its lists, so its air defences never take the colony's aircraft for strangers.
        Phobos.Framework.Skies.FlightLists.Register(static faction => Of(faction) != null);
        // Radio 0.622.0: people a client lent go home one day, so what is given to colonists for good asks about them first.
        Phobos.Framework.Health.PeopleStaying.Register(IsLent);
    }

    /// <summary>Whether this person is one a client state lent the colony.</summary>
    static bool IsLent(Pawn pawn)
    {
        if (Store is not { } store) return false;
        for (int c = 0; c < store.Clients.Count; c++)
        {
            List<ClientLent> lent = store.Clients[c].lent;
            for (int i = 0; i < lent.Count; i++)
            {
                if (lent[i].pawn == pawn) return true;
            }
        }
        return false;
    }

    /// <summary>The world map draws a town in its owner's colour, kept once worked out: forgotten after its owner changes, so it is drawn again.</summary>
    internal static void Recolour(Settlement town) => CachedMat(town) = null!;

    /// <summary>The colony's client nearest a town, by its nearest town, or null with none that holds a town.</summary>
    public static ClientState? NearestClient(Settlement town) => Store?.Clients.Where(static c => c.faction is { defeated: false } && c.Towns.Any())
        .OrderBy(c => TilesTo(c, town)).FirstOrDefault();

    internal static ClientFigures F => RadioRulesDef.Current.clients;

    /// <summary>Whether client states are on (the owner's setting).</summary>
    public static bool Enabled => RadioMod.Settings.clientStates;

    static GameComponent_PhobosClients? Store => Enabled ? GameComponent_PhobosClients.Current : null;

    static bool? rimPacts;

    /// <summary>Whether RimPacts is installed: its own client states hold the towns it takes, so ours stand down from taking (CS4) while it is.</summary>
    public static bool RimPactsActive => rimPacts ??= OptionalMods.TypeNamed("RimPacts.WorldComponent_RimPacts") != null;

    public static bool Researched => DefDatabase<ResearchProjectDef>.GetNamedSilentFail(ResearchName) is { IsFinished: true };

    /// <summary>Why nothing can be founded yet: the research, by its name.</summary>
    public static string ResearchRefusal => "PhobosRadioClients_NeedsResearch".Translate(
        (DefDatabase<ResearchProjectDef>.GetNamedSilentFail(ResearchName)?.LabelCap.Resolve() ?? ResearchName).Named("RESEARCH")).Resolve();

    public static FactionDef? TierDef(int tier) => DefDatabase<FactionDef>.GetNamedSilentFail(TierDefNames[Mathf.Clamp(tier, 0, TierDefNames.Length - 1)]);

    public static int TierCount => TierDefNames.Length;

    /// <summary>The client a faction is, or null.</summary>
    public static ClientState? Of(Faction? faction) => Store?.Of(faction);

    public static IReadOnlyList<ClientState> All => Store?.Clients ?? (IReadOnlyList<ClientState>)System.Array.Empty<ClientState>();

    public static IReadOnlyList<ClientPlan> Plans => Store?.Plans ?? (IReadOnlyList<ClientPlan>)System.Array.Empty<ClientPlan>();

    public static int Version => Store?.Version ?? 0;

    internal static int YearNow => GenDate.Year(Find.TickManager.TicksAbs, 0f);

    // ---- What a client holds and makes ----

    /// <summary>All the people of a client's towns, with fractions (lent people not counted: they are with the colony).</summary>
    public static double PeopleOf(ClientState client) => Store is { } store ? client.Towns.Sum(town => store.PeopleExact(town)) : 0.0;

    public static int PeopleOf(Settlement town) => Store?.PeopleOf(town) ?? 0;

    /// <summary>A person's year of work, in silver: what the economy counts them as making in four quadrums.</summary>
    static double PersonYear => (LivingEconomy.F.basePerPerson + LivingEconomy.F.harvestPerPerson) * 4.0;

    /// <summary>What a client's towns made in the last year, in silver: their last four outputs where the living economy measures them, else what their
    /// people would make at the economy's figures.</summary>
    public static double OutputYear(ClientState client)
    {
        double sum = 0;
        foreach (Settlement town in client.Towns)
        {
            double made = LivingEconomy.Of(town) is { outputs.Count: > 0 } place
                ? place.outputs.Skip(System.Math.Max(0, place.outputs.Count - 4)).Sum() * 4.0 / System.Math.Min(4, place.outputs.Count)
                : PeopleOf(town) * PersonYear;
            // Radio 0.411.0 (CS9): a workshop there makes its output count for more.
            sum += made * (1.0 + ClientWorks.OutputShare(town));
        }
        return sum;
    }

    /// <summary>What was asked of it this year in goods, in silver.</summary>
    public static double AskedGoods(ClientState client) => client.askedYear == YearNow ? client.askedSilver : 0.0;

    /// <summary>What fighting in the colony's wars cost it this year, in silver (WA11, Radio 0.480.0).</summary>
    public static double WarCost(ClientState client) => client.warYear == YearNow ? client.warSilver : 0.0;

    /// <summary>A quadrum of fighting in the colony's war, counted towards this year's burden (WA11, card S9).</summary>
    internal static void AddWarCost(ClientState client, double silver)
    {
        if (client.warYear != YearNow) (client.warYear, client.warSilver) = (YearNow, 0.0);
        client.warSilver += System.Math.Max(0.0, silver);
    }

    /// <summary>The whole burden of the year: goods asked, the work of those lent, for as long as they are away, and its wars beside the colony (WA11).</summary>
    public static double Burden(ClientState client) => AskedGoods(client) + client.lent.Count * PersonYear + WarCost(client);

    /// <summary>Goods it will still give this year, in silver: less what was asked, and what its own works cost it (CS9).</summary>
    public static double GoodsLeft(ClientState client) => ClientStateRule.GoodsLeft(client.loyalty, OutputYear(client), AskedGoods(client) + ClientWorks.Spent(client), F);

    /// <summary>How many more of its people it will lend now.</summary>
    public static int PeopleLendable(ClientState client) => ClientStateRule.PeopleLendable(client.loyalty, PeopleOf(client) + client.lent.Count, client.lent.Count, F, ClientWorks.LendExtra(client));

    /// <summary>The economy's last verdict for a town: 1 a boom, 0 ordinary or unmeasured, -1 hard times.</summary>
    internal static int VerdictOf(Settlement town) => Verdict(town);

    static int Verdict(Settlement town) => LivingEconomy.Of(town)?.run.Verdict switch
    {
        EconomyVerdict.Boom => 1,
        EconomyVerdict.Recession => -1,
        _ => 0,
    };

    /// <summary>A client's loyalty by its parts, from what the game holds now (CS6).</summary>
    public static LoyaltyParts PartsOf(ClientState client)
    {
        List<Settlement> towns = client.Towns.ToList();
        int boom = towns.Count(town => Verdict(town) > 0), hard = towns.Count(town => Verdict(town) < 0);
        Faction? faction = client.faction;
        bool sameIdeo = faction?.ideos?.PrimaryIdeo is { } ideo && ideo == Faction.OfPlayer.ideos?.PrimaryIdeo;
        int? social = client.governor is { Dead: false } governor ? governor.skills?.GetSkill(SkillDefOf.Social)?.Level : null;
        int goodwill = faction?.GoodwillWith(Faction.OfPlayer) ?? 0;
        int since = Find.TickManager.TicksGame - 2 * GenDate.TicksPerYear;
        int razed = Store?.Razed.Count(tick => tick >= since) ?? 0;
        double years = client.founded < 0 ? 0 : (Find.TickManager.TicksGame - client.founded) / (double)GenDate.TicksPerYear;
        (double answered, double ignored) = ClientCalls.Protection(client);
        var facts = new LoyaltyFacts(Burden(client), OutputYear(client), towns.Count, boom, hard, sameIdeo, social, goodwill, razed, years, answered, ignored);
        return ClientStateRule.Parts(facts, F);
    }

    // ---- Founding (CS2) ----

    /// <summary>Food in these things, in the game's nutrition: what people can eat.</summary>
    public static float FoodIn(IEnumerable<Thing> things) => things.Where(IsFood).Sum(static t => t.GetStatValue(StatDefOf.Nutrition) * t.stackCount);

    /// <summary>Building stuff in these things, in pieces: anything the game builds a wall of.</summary>
    public static int MaterialIn(IEnumerable<Thing> things) => things.Where(IsMaterial).Sum(static t => t.stackCount);

    static bool IsFood(Thing thing) => IsFoodDef(thing.def);

    /// <summary>Whether people can eat a kind of thing as food: not a drug.</summary>
    internal static bool IsFoodDef(ThingDef def) => def.IsNutritionGivingIngestible && def.ingestible.HumanEdible && !def.IsDrug;

    static HashSet<ThingDef>? wallStuff;

    static bool IsMaterial(Thing thing) => (wallStuff ??= new HashSet<ThingDef>(GenStuff.AllowedStuffsFor(ThingDefOf.Wall))).Contains(thing.def);

    /// <summary>Who of these may stay to found a town: the colony's own people, grown or not, nobody's captive, wanted by no quest.</summary>
    public static bool MayFound(Pawn pawn) => pawn is { Dead: false, RaceProps.Humanlike: true } && pawn.IsColonist && !pawn.IsPrisoner
        && !QuestUtility.IsReservedByQuestOrQuestBeingGenerated(pawn);

    /// <summary>Who may govern: a grown colonist of the colony's, free, nobody's captive.</summary>
    public static bool MayGovern(Pawn pawn) => MayFound(pawn) && pawn.IsFreeColonist && pawn.DevelopmentalStage.Adult();

    static readonly StringBuilder why = new();

    /// <summary>Why a tile cannot take a new town, or null where it can.</summary>
    public static string? TileRefusal(PlanetTile tile)
    {
        why.Length = 0;
        return TileFinder.IsValidTileForNewSettlement(tile, why) ? null : why.ToString();
    }

    /// <summary>Why a founding cannot go ahead (the setting, the research, the tile, who stays and governs, what they carry), or null where it can.</summary>
    public static string? Refusal(PlanetTile tile, IReadOnlyCollection<Pawn> staying, Pawn? governor, float food, int material, Faction? joins)
    {
        if (!Enabled) return "PhobosRadioClients_Off".Translate().Resolve();
        if (!Researched) return ResearchRefusal;
        if (TileRefusal(tile) is { } tileWhy) return tileWhy;
        if (governor != null && staying.Contains(governor)) return "PhobosRadioClients_GovernorStays".Translate(governor.LabelShort.Named("PAWN")).Resolve();
        if (joins != null && Of(joins) == null) return "PhobosRadioClients_NoSuchClient".Translate(joins.Name.Named("CLIENT")).Resolve();
        FoundingShort shortOf = ClientStateRule.Short(staying.Count, food, material, F);
        if (shortOf == FoundingShort.None) return null;
        var lacks = new List<string>();
        if ((shortOf & FoundingShort.People) != 0) lacks.Add("PhobosRadioClients_ShortPeople".Translate(F.foundingPeopleLeast.Named("COUNT")).Resolve());
        if ((shortOf & FoundingShort.Food) != 0)
            lacks.Add("PhobosRadioClients_ShortFood".Translate(ClientStateRule.FoodNeeded(System.Math.Max(staying.Count, F.foundingPeopleLeast), F).ToString("0").Named("NEEDED"),
                food.ToString("0").Named("HAVE"), F.foundingFoodDays.ToString("0").Named("DAYS")).Resolve());
        if ((shortOf & FoundingShort.Material) != 0)
            lacks.Add("PhobosRadioClients_ShortMaterial".Translate(F.foundingMaterialLeast.Named("NEEDED"), material.Named("HAVE")).Resolve());
        return "PhobosRadioClients_Short".Translate(string.Join("; ", lacks).Named("LACKS")).Resolve();
    }

    /// <summary>A name for a new client, as the game names a faction of its tier.</summary>
    public static string NewClientName() => TierDef(0) is { factionNameMaker: { } maker }
        ? NameGenerator.GenerateName(maker, Find.FactionManager.AllFactionsListForReading.Select(static f => f.Name))
        : "PhobosRadioClients_UnnamedClient".Translate().Resolve();

    /// <summary>
    /// A caravan's party founds a town on the tile it stands on (CS2): those who stay leave the colony for the client's faction, the governor stays as
    /// the colony's own, and the food and building stuff for them are used up there. Joins a client of the colony's, or makes a new one. Returns the
    /// town, or null with nothing changed where the founding is refused.
    /// </summary>
    public static Settlement? Found(Caravan caravan, List<Pawn> staying, Pawn? governor, Faction? joins, string townName, string clientName)
    {
        if (Store is not { } store) return null;
        List<Thing> goods = CaravanInventoryUtility.AllInventoryItems(caravan);
        if (Refusal(caravan.Tile, staying, governor, FoodIn(goods), MaterialIn(goods), joins) is { } refused)
        {
            Messages.Message(refused, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return null;
        }
        ClientState? client = Of(joins);
        bool isNew = client == null;
        Faction faction = joins ?? NewClient(clientName);
        if (client == null)
        {
            client = new ClientState { faction = faction, founded = Find.TickManager.TicksGame };
            store.ClientsList.Add(client);
        }
        // The kit is used up: the food eaten until the first harvest, the stuff built into the first houses.
        Take(caravan, IsFood, static t => t.GetStatValue(StatDefOf.Nutrition), ClientStateRule.FoodNeeded(staying.Count, F));
        Take(caravan, IsMaterial, static _ => 1f, F.foundingMaterialLeast);
        var town = (Settlement)WorldObjectMaker.MakeWorldObject(caravan.Tile.LayerDef.SettlementWorldObjectDef);
        town.Tile = caravan.Tile;
        town.SetFaction(faction);
        town.Name = townName.NullOrEmpty() ? SettlementNameGenerator.GenerateSettlementName(town) : townName;
        Find.WorldObjects.Add(town);
        var leaving = new List<Pawn>(staying);
        if (governor != null) leaving.Add(governor);
        foreach (Pawn pawn in staying)
        {
            CaravanInventoryUtility.MoveAllInventoryToSomeoneElse(pawn, caravan.PawnsListForReading, leaving);
            caravan.RemovePawn(pawn);
            pawn.SetFaction(faction);
            client.founders.Add(pawn.LabelShort);
        }
        if (governor != null && client.governor == null) SetGovernor(client, governor, caravan);
        store.SetPeople(town, staying.Count);
        // SetGovernor destroys a caravan it empties: destroyed twice, the game logs an error.
        if (!caravan.Destroyed && caravan.PawnsListForReading.Count == 0) caravan.Destroy();
        string names = string.Join(", ", staying.Select(static p => p.LabelShort));
        TaggedString text = isNew
            ? "PhobosRadioClients_FoundedNewText".Translate(town.LabelCap.Named("TOWN"), faction.Name.Named("CLIENT"), names.Named("NAMES"),
                (client.governor?.LabelShort ?? "PhobosRadioClients_LocalLeader".Translate((faction.leader?.LabelShort ?? "?").Named("LEADER")).Resolve()).Named("GOVERNOR"))
            : "PhobosRadioClients_FoundedJoinText".Translate(town.LabelCap.Named("TOWN"), faction.Name.Named("CLIENT"), names.Named("NAMES"));
        Find.LetterStack.ReceiveLetter("PhobosRadioClients_FoundedLabel".Translate(town.LabelCap.Named("TOWN")), text, LetterDefOf.PositiveEvent, town, faction);
        client.loyalty = ClientStateRule.Loyalty(client.parts = PartsOf(client), F);
        store.Changed();
        if (Seen.Wants("radio.client-founded", null, isNew ? "new" : "joined"))
            Seen.Note("radio.client-founded", null, town.LabelCap + " (" + faction.Name + ")", isNew ? "new" : "joined",
                new[] { new KeyValuePair<string, double>("people", staying.Count), new KeyValuePair<string, double>("loyalty", client.loyalty) });
        return town;
    }

    /// <summary>Takes so much of what matches from a caravan's goods, each piece counted by <paramref name="per"/>.</summary>
    static void Take(Caravan caravan, System.Func<Thing, bool> which, System.Func<Thing, float> per, float needed)
    {
        foreach (Thing thing in CaravanInventoryUtility.AllInventoryItems(caravan).Where(which).ToList())
        {
            if (needed <= 0f) break;
            float each = per(thing);
            if (each <= 0f) continue;
            int count = Mathf.Min(thing.stackCount, Mathf.CeilToInt(needed / each));
            needed -= count * each;
            thing.SplitOff(count).Destroy();
        }
    }

    /// <summary>A new client faction of the lowest tier, of the colony's own ideology, a friend of the colony's and at peace with everyone else.</summary>
    static Faction NewClient(string name)
    {
        FactionDef def = TierDef(0)!;
        var faction = new Faction { def = def, loadID = Find.UniqueIDsManager.GetNextFactionID() };
        faction.colorFromSpectrum = FactionGenerator.NewRandomColorFromSpectrum(faction);
        faction.hidden = false;
        faction.ideos = new FactionIdeosTracker(faction);
        if (Faction.OfPlayer.ideos?.PrimaryIdeo is { } ideo) faction.ideos.SetPrimary(ideo);
        else faction.ideos.ChooseOrGenerateIdeo(new IdeoGenerationParms(def));
        faction.Name = name.NullOrEmpty() ? NewClientName() : name;
        foreach (Faction other in Find.FactionManager.AllFactionsListForReading) faction.TryMakeInitialRelationsWith(other);
        Find.FactionManager.Add(faction);
        faction.TryGenerateNewLeader();
        faction.TryAffectGoodwillWith(Faction.OfPlayer, 100 - faction.GoodwillWith(Faction.OfPlayer), canSendMessage: false, canSendHostilityLetter: false);
        return faction;
    }

    /// <summary>
    /// An existing faction made a client state of ours (Radio 0.446.0; the move off RimPacts, MV2 and MV3): its type set to ours for its tier, its towns
    /// recoloured and their people counted as the town's kind draws them, a colonist governor kept in the world as the colony's own, its age taken from its
    /// oldest town (so time's part of loyalty is honest), and its loyalty measured from its parts as any client's is. Null where client states are off,
    /// or the faction is already a client.
    /// </summary>
    internal static ClientState? Adopt(Faction faction, int tier, Pawn? governor, int settlers = 0)
    {
        if (Store is not { } store || store.Of(faction) != null || TierDef(tier) is not { } def) return null;
        List<Settlement> towns = Find.WorldObjects.Settlements.Where(t => t.Faction == faction).ToList();
        var people = towns.ToDictionary(static t => t, static t => TownKinds.Of(t)?.People ?? 0);
        faction.def = def;
        int founded = towns.Count > 0 ? towns.Min(static t => t.creationGameTicks) : Find.TickManager.TicksGame;
        var client = new ClientState { faction = faction, founded = System.Math.Max(0, founded), tier = Mathf.Clamp(tier, 0, TierCount - 1) };
        store.ClientsList.Add(client);
        foreach (Settlement town in towns)
        {
            store.SetPeople(town, people[town]);
            Recolour(town);
        }
        // Settlers trained and waiting (RimPacts keeps only their number) join the people of its largest town [A].
        if (settlers > 0 && towns.OrderByDescending(t => people[t]).FirstOrDefault() is { } largest) store.SetPeople(largest, people[largest] + settlers);
        if (governor is { Dead: false })
        {
            Find.WorldPawns.ForcefullyKeptPawns.Add(governor);
            client.governor = governor;
        }
        if (faction.leader == null || faction.leader.Faction != faction) faction.TryGenerateNewLeader();
        client.loyalty = ClientStateRule.Loyalty(client.parts = PartsOf(client), F);
        store.Changed();
        return client;
    }

    /// <summary>A finished work in a client's town, as if its people had built it (the move off RimPacts, MV3). False where one is there already.</summary>
    internal static bool AddFinishedWork(Settlement town, PhobosClientWorkDef def)
    {
        if (Store is not { } store || store.Works.Any(w => w.town == town.ID && w.def == def)) return false;
        store.Works.Add(new ClientWork { town = town.ID, def = def, done = def.labour, finished = true });
        store.Changed();
        return true;
    }

    /// <summary>A colonist stays to govern a client (CS5): out of the caravan, kept in the world as the colony's own while they govern.</summary>
    public static void SetGovernor(ClientState client, Pawn pawn, Caravan caravan)
    {
        CaravanInventoryUtility.MoveAllInventoryToSomeoneElse(pawn, caravan.PawnsListForReading, new List<Pawn> { pawn });
        caravan.RemovePawn(pawn);
        Find.WorldPawns.ForcefullyKeptPawns.Add(pawn);
        client.governor = pawn;
        Store?.Changed();
        if (caravan.PawnsListForReading.Count == 0) caravan.Destroy();
    }

    /// <summary>Why a governor cannot come home now, or null.</summary>
    public static string? RecallRefusal(ClientState client) => client.governor is not { Dead: false } ? "PhobosRadioClients_NoGovernor".Translate().Resolve()
        : HomeMap(PlanetTile.Invalid) == null ? "PhobosRadioClients_NoHome".Translate().Resolve() : null;

    /// <summary>The governor comes home to the colony (CS5); the client is led by its own leader from then on.</summary>
    public static bool Recall(ClientState client)
    {
        if (RecallRefusal(client) != null || client.governor is not { } governor || HomeMap(PlanetTile.Invalid) is not { } home) return false;
        Find.WorldPawns.ForcefullyKeptPawns.Remove(governor);
        if (!ComesHere.ToStay(governor, home))
        {
            Find.WorldPawns.ForcefullyKeptPawns.Add(governor);
            Messages.Message("PhobosRadioClients_NoWayIn".Translate(governor.LabelShort.Named("PAWN")), MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        client.governor = null;
        Messages.Message("PhobosRadioClients_GovernorHome".Translate(governor.LabelShort.Named("PAWN"), client.Name.Named("CLIENT")), governor, MessageTypeDefOf.NeutralEvent);
        Store?.Changed();
        return true;
    }

    // ---- Plans: the Ledger's way to found (CS2) ----

    /// <summary>Why a founding cannot be planned, or null: what can be told before the party sets out (the food and stuff are checked at the tile).</summary>
    public static string? PlanRefusal(PlanetTile tile, IReadOnlyCollection<Pawn> founders, Pawn? governor, Faction? joins) =>
        Refusal(tile, founders, governor, float.MaxValue, int.MaxValue, joins);

    /// <summary>A founding is planned: kept until a caravan holding the party stands on the tile, or the player calls it off.</summary>
    public static ClientPlan? Plan(PlanetTile tile, List<Pawn> founders, Pawn? governor, Faction? joins, string townName, string clientName)
    {
        if (Store is not { } store || PlanRefusal(tile, founders, governor, joins) != null) return null;
        var plan = new ClientPlan { tile = tile, founders = new List<Pawn>(founders), governor = governor, joins = joins, townName = townName, clientName = clientName };
        store.PlansList.Add(plan);
        store.Changed();
        Messages.Message("PhobosRadioClients_Planned".Translate(founders.Count.Named("COUNT")), new GlobalTargetInfo(tile), MessageTypeDefOf.TaskCompletion, historical: false);
        return plan;
    }

    public static void CallOff(ClientPlan plan)
    {
        if (Store is not { } store) return;
        store.PlansList.Remove(plan);
        store.Changed();
    }

    /// <summary>A plan's party is at its tile: the caravan of the colony's standing there that holds every one of them, or null.</summary>
    static Caravan? PartyAt(ClientPlan plan) => Find.WorldObjects.Caravans.FirstOrDefault(caravan => caravan.IsPlayerControlled && caravan.Tile == plan.tile
        && !caravan.pather.Moving && plan.founders.All(caravan.ContainsPawn) && (plan.governor == null || caravan.ContainsPawn(plan.governor)));

    // ---- Asks (CS10) ----

    /// <summary>The home a delivery goes to: the one at a tile, else the colony's first home.</summary>
    internal static Map? HomeMap(PlanetTile tile) => Find.Maps.FirstOrDefault(m => m.IsPlayerHome && m.Tile == tile) ?? Find.Maps.FirstOrDefault(static m => m.IsPlayerHome);

    /// <summary>The client's town nearest a tile, the one goods and people come from.</summary>
    public static Settlement? NearestTown(ClientState client, PlanetTile to) => client.Towns
        .OrderBy(town => to.Valid ? WorldPlaces.TilesApart(town.Tile, to) : 0f).FirstOrDefault();

    /// <summary>Why nothing can be asked of a client now, or null.</summary>
    public static string? AskRefusal(ClientState client, bool goods)
    {
        if (!Enabled) return "PhobosRadioClients_Off".Translate().Resolve();
        if (!client.Towns.Any()) return "PhobosRadioClients_NoTowns".Translate().Resolve();
        if (client.loyalty <= F.asksLoyaltyLeast) return "PhobosRadioClients_TooDisloyal".Translate(client.loyalty.ToString("0").Named("LOYALTY")).Resolve();
        if (goods ? GoodsLeft(client) < 1.0 : PeopleLendable(client) < 1) return (goods ? "PhobosRadioClients_NoMoreGoods" : "PhobosRadioClients_NoMorePeople").Translate().Resolve();
        return null;
    }

    /// <summary>
    /// Goods worth so much, or so many people, are asked of a client (CS10): set aside at its town nearest the colony for a caravan to collect, or brought
    /// to the colony's home by its own caravan. Counted against the year's asks at once (the burden part of loyalty).
    /// </summary>
    public static bool Ask(ClientState client, double goods, int people, bool bring)
    {
        if (Store is not { } store || AskRefusal(client, goods > 0) != null) return false;
        goods = System.Math.Min(goods, GoodsLeft(client));
        people = System.Math.Min(people, PeopleLendable(client));
        if (goods < 1.0 && people < 1) return false;
        Map? home = HomeMap(PlanetTile.Invalid);
        // With no home to bring it to, it is set aside for collection instead (it was counted and never came before); the message says which.
        if (home == null) bring = false;
        if (NearestTown(client, home?.Tile ?? PlanetTile.Invalid) is not { } town) return false;
        if (client.askedYear != YearNow) (client.askedYear, client.askedSilver) = (YearNow, 0.0);
        client.askedSilver += goods;
        if (people > 0) store.SetPeople(town, store.PeopleExact(town) - people);
        var ask = new ClientAsk { town = town.ID, goods = goods, people = people, bring = bring };
        if (bring && home != null)
        {
            ask.home = home.Tile;
            ask.arrives = Find.TickManager.TicksGame + Mathf.CeilToInt(SpacePath.Apart(town.Tile, home.Tile) * F.bringTicksPerTile * ClientWorks.TravelFactor(town));
        }
        client.asks.Add(ask);
        client.loyalty = ClientStateRule.Loyalty(client.parts = PartsOf(client), F);
        store.Changed();
        string what = AskText(ask);
        Messages.Message(bring
            ? "PhobosRadioClients_AskedBring".Translate(client.Name.Named("CLIENT"), what.Named("WHAT"), town.LabelCap.Named("TOWN"),
                ((ask.arrives - Find.TickManager.TicksGame) / (float)GenDate.TicksPerDay).ToString("0.#").Named("DAYS"))
            : "PhobosRadioClients_AskedCollect".Translate(client.Name.Named("CLIENT"), what.Named("WHAT"), town.LabelCap.Named("TOWN")), town, MessageTypeDefOf.TaskCompletion);
        if (Seen.Wants("radio.client-ask", null, bring ? "bring" : "collect"))
            Seen.Note("radio.client-ask", null, client.Name + ": " + what, bring ? "bring" : "collect",
                new[] { new KeyValuePair<string, double>("goods", goods), new KeyValuePair<string, double>("people", people), new KeyValuePair<string, double>("loyalty", client.loyalty) });
        return true;
    }

    /// <summary>What an ask holds, in words.</summary>
    public static string AskText(ClientAsk ask) =>
        ask.goods >= 1.0 && ask.people > 0 ? "PhobosRadioClients_WhatBoth".Translate(ask.goods.ToString("0").Named("SILVER"), ask.people.Named("COUNT")).Resolve()
        : ask.people > 0 ? "PhobosRadioClients_WhatPeople".Translate(ask.people.Named("COUNT")).Resolve()
        : "PhobosRadioClients_WhatGoods".Translate(ask.goods.ToString("0").Named("SILVER")).Resolve();

    /// <summary>The goods a worth buys at a client's tier: shared evenly by value between the kinds it makes (<see cref="ClientStateRule.Split"/>).</summary>
    static List<Thing> Goods(ClientState client, double worth)
    {
        var defs = F.goods.Where(g => g.fromTier <= client.tier).Select(static g => DefDatabase<ThingDef>.GetNamedSilentFail(g.thing)).OfType<ThingDef>().ToList();
        int[] counts = ClientStateRule.Split(worth, defs.Select(static d => d.BaseMarketValue).ToList());
        var things = new List<Thing>();
        for (int i = 0; i < defs.Count; i++)
            for (int left = counts[i]; left > 0;)
            {
                Thing thing = ThingMaker.MakeThing(defs[i], GenStuff.DefaultStuffFor(defs[i]));
                thing.stackCount = Mathf.Min(left, defs[i].stackLimit);
                left -= thing.stackCount;
                things.Add(thing);
            }
        return things;
    }

    /// <summary>One of a client's people, as the game makes a member of its faction.</summary>
    internal static Pawn Person(ClientState client) => PawnGenerator.GeneratePawn(new PawnGenerationRequest(client.faction!.def.basicMemberKind ?? PawnKindDefOf.Villager,
        client.faction, PawnGenerationContext.NonPlayer, forceGenerateNewPawn: true, developmentalStages: DevelopmentalStage.Adult));

    /// <summary>What is set aside at a town for a caravan to collect (CS10).</summary>
    public static IEnumerable<ClientAsk> WaitingAt(Settlement town) => Of(town.Faction) is { } client
        ? client.asks.Where(a => !a.bring && a.town == town.ID) : Enumerable.Empty<ClientAsk>();

    /// <summary>A caravan of the colony's at a client town takes what was set aside there: the goods into its packs, the people into its ranks.</summary>
    public static void Collect(Caravan caravan, Settlement town)
    {
        if (Store is not { } store || Of(town.Faction) is not { } client) return;
        List<ClientAsk> waiting = WaitingAt(town).ToList();
        if (waiting.Count == 0) return;
        var said = new List<string>();
        foreach (ClientAsk ask in waiting)
        {
            foreach (Thing thing in Goods(client, ask.goods)) CaravanInventoryUtility.GiveThing(caravan, thing);
            for (int i = 0; i < ask.people; i++)
            {
                Pawn pawn = Person(client);
                pawn.SetFaction(Faction.OfPlayer);
                Find.WorldPawns.PassToWorld(pawn);
                caravan.AddPawn(pawn, addCarriedPawnToWorldPawnsIfAny: true);
                client.lent.Add(new ClientLent { pawn = pawn, town = town.ID });
            }
            said.Add(AskText(ask));
            client.asks.Remove(ask);
        }
        store.Changed();
        Messages.Message("PhobosRadioClients_Collected".Translate(caravan.LabelCap.Named("CARAVAN"), string.Join(", ", said).Named("WHAT"), town.LabelCap.Named("TOWN")),
            caravan, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.client-handed", null, "collected")) Seen.Note("radio.client-handed", null, client.Name + ": " + string.Join(", ", said), "collected");
    }

    /// <summary>What a client brings reaches the colony's home: a visitor of theirs carrying the goods, who hands them over and goes home, and the people
    /// lent, who join. False where nobody can come in just now (tried again the next hour).</summary>
    static bool Arrive(ClientState client, ClientAsk ask)
    {
        if (HomeMap(ask.home) is not { } home) return false;
        if (ask.goods >= 1.0)
        {
            Pawn carrier = Person(client);
            Find.WorldPawns.PassToWorld(carrier);
            if (!ComesHere.ToVisit(carrier, home, F.bringVisitTicks, Goods(client, ask.goods)))
            {
                ComesHere.LetGo(carrier);
                return false;
            }
            ask.goods = 0;
        }
        while (ask.people > 0)
        {
            Pawn pawn = Person(client);
            Find.WorldPawns.PassToWorld(pawn);
            if (!ComesHere.ToStay(pawn, home))
            {
                ComesHere.LetGo(pawn);
                return false;
            }
            client.lent.Add(new ClientLent { pawn = pawn, town = ask.town });
            ask.people--;
        }
        Messages.Message("PhobosRadioClients_Arrived".Translate(client.Name.Named("CLIENT")), new TargetInfo(home.Center, home), MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.client-handed", null, "brought")) Seen.Note("radio.client-handed", null, client.Name, "brought");
        return true;
    }

    /// <summary>Why one of the people lent cannot go home now, or null.</summary>
    public static string? HomeRefusal(ClientLent lent) => lent.pawn switch
    {
        null or { Dead: true } => "PhobosRadioClients_LentGone".Translate().Resolve(),
        { Spawned: true, Downed: true } or { Spawned: true, InMentalState: true } => "PhobosRadioClients_LentNotNow".Translate(lent.pawn.LabelShort.Named("PAWN")).Resolve(),
        { Spawned: true } => null,
        _ when lent.pawn.GetCaravan() is { } caravan && Find.WorldObjects.SettlementAt(caravan.Tile) is { } town && Of(town.Faction) is not null => null,
        _ => "PhobosRadioClients_LentFarAway".Translate(lent.pawn.LabelShort.Named("PAWN")).Resolve(),
    };

    /// <summary>One of the people lent goes home (CS10): off the map on foot, or staying at a client town their caravan stands at. Counted at their
    /// town again at once.</summary>
    public static bool SendHome(ClientState client, ClientLent lent)
    {
        if (Store is not { } store || HomeRefusal(lent) != null || lent.pawn is not { } pawn) return false;
        Settlement? town = Find.WorldObjects.Settlements.FirstOrDefault(s => s.ID == lent.town && s.Faction == client.faction)
            ?? NearestTown(client, pawn.Tile);
        if (pawn.Spawned)
        {
            Map map = pawn.Map;
            pawn.SetFaction(client.faction);
            LordMaker.MakeNewLord(client.faction, new LordJob_ExitMapBest(LocomotionUrgency.Walk, canDig: false), map, new[] { pawn });
        }
        else if (pawn.GetCaravan() is { } caravan)
        {
            CaravanInventoryUtility.MoveAllInventoryToSomeoneElse(pawn, caravan.PawnsListForReading, new List<Pawn> { pawn });
            caravan.RemovePawn(pawn);
            pawn.SetFaction(client.faction);
            if (caravan.PawnsListForReading.Count == 0) caravan.Destroy();
        }
        if (town != null) store.SetPeople(town, store.PeopleExact(town) + 1);
        client.lent.Remove(lent);
        store.Changed();
        Messages.Message("PhobosRadioClients_WentHome".Translate(pawn.LabelShort.Named("PAWN"), client.Name.Named("CLIENT")), MessageTypeDefOf.NeutralEvent, historical: false);
        return true;
    }

    // ---- Taken in battle (CS4) ----

    // While the player's "Raze it" runs the game's own razing, the prefix stands aside.
    static bool razing;

    /// <summary>
    /// A town the colony has just beaten, with a client that could take it (CS4): the player is asked, each time, which client takes it or whether it is
    /// razed as the game does (the owner's answer of 12 Dec 2026 on Companion's Decisions page, "Ask each time"). Until the letter is answered the game's
    /// razing waits. Only with the setting on and RimPacts absent. With no client to take it, the game razes it, and a town razed by the colony is counted
    /// against the colony's name (CS6). True while the razing is to be skipped.
    /// </summary>
    internal static bool TryTake(Settlement town)
    {
        // The cheap tests first (fault-read of 16 Dec 2026, E1): this runs for every settlement's defeat check, and almost no town has a map.
        if (razing || town.Map is not { } map || town.Faction is not { IsPlayer: false } old || Store is not { } store || RimPactsActive || !SettlementDefeatUtility.IsDefeated(map, old)) return false;
        // A town the colony holds for its side in a World War of ours (WW5) is kept, not razed.
        if (Asked(town) || TownHolders.OccupierOf(town) is { IsPlayer: true }) return true;
        // A town of one of the colony's own clients (one just given it, with none of its people on the map yet) is never razed by the game's check.
        if (Of(old) != null && !old.HostileTo(Faction.OfPlayer)) return true;
        List<ClientState> takers = Takers(town);
        if (takers.Count == 0 && !WorldWarKeeper.MayHold(town))
        {
            store.Razed.Add(Find.TickManager.TicksGame);
            return false;
        }
        var letter = (ChoiceLetter_PhobosBeatenTown)LetterMaker.MakeLetter(ClientStatesDefOf.PhobosRadio_ClientBeatenTown);
        letter.Set(town, "PhobosRadioClients_BeatenLabel".Translate(town.LabelCap.Named("TOWN")), takers.Count == 0
            ? "PhobosRadioWar_BeatenText".Translate(town.LabelCap.Named("TOWN"), old.Name.Named("OLD"), WorldWarKeeper.HoldSide(town).Named("SIDE")).Resolve()
            : "PhobosRadioClients_BeatenText".Translate(town.LabelCap.Named("TOWN"), old.Name.Named("OLD"), takers[0].Name.Named("CLIENT")).Resolve());
        Find.LetterStack.ReceiveLetter(letter);
        if (Seen.Wants("radio.client-beaten-asked", null))
            Seen.Note("radio.client-beaten-asked", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("clients", takers.Count) });
        return true;
    }

    /// <summary>Whether the player is already being asked about <paramref name="town"/>.</summary>
    static bool Asked(Settlement town) => Find.LetterStack.LettersListForReading.Any(l => l is ChoiceLetter_PhobosBeatenTown asked && asked.Town == town);

    /// <summary>The clients that could take a beaten town, nearest first: none for a client's own town, or a faction of no people.</summary>
    public static List<ClientState> Takers(Settlement town) => Store is { } store && town.Faction is { } old && Of(old) == null && old.def.humanlikeFaction
        ? store.Clients.Where(static c => c.faction != null && c.Towns.Any()).OrderBy(c => TilesTo(c, town)).ToList()
        : new List<ClientState>();

    /// <summary>How far a client's nearest town is from <paramref name="town"/>, in tiles.</summary>
    public static float TilesTo(ClientState client, Settlement town) => client.Towns.Min(t => WorldPlaces.TilesApart(t.Tile, town.Tile));

    /// <summary>Whether a beaten town is still waiting for the player's answer: not razed, not taken, and its map still open.</summary>
    public static bool StillBeaten(Settlement? town) => Enabled && town is { Destroyed: false, Map: { } map } && town.Faction is { IsPlayer: false } old
        && Of(old) == null && SettlementDefeatUtility.IsDefeated(map, old) && TownHolders.OccupierOf(town) is not { IsPlayer: true };

    /// <summary>Why <paramref name="client"/> cannot take the beaten <paramref name="town"/>, or null.</summary>
    public static string? GiveRefusal(Settlement? town, ClientState client) => !StillBeaten(town) ? "PhobosRadioClients_BeatenGone".Translate().Resolve()
        : client.faction == null || !client.Towns.Any() ? "PhobosRadioClients_BeatenNoClient".Translate(client.Name.Named("CLIENT")).Resolve()
        : null;

    /// <summary>The player's "Raze it": the game's own razing, run now, and counted against the colony's name (CS6).</summary>
    public static void Raze(Settlement town)
    {
        if (Store is not { } store || !StillBeaten(town)) return;
        store.Razed.Add(Find.TickManager.TicksGame);
        razing = true;
        try
        {
            SettlementDefeatUtility.CheckDefeated(town);
        }
        finally
        {
            razing = false;
        }
        if (Seen.Wants("radio.client-beaten-asked", null, "razed")) Seen.Note("radio.client-beaten-asked", null, town.LabelCap, "razed");
    }

    /// <summary>
    /// The player's choice of client takes the beaten town, as the game would raze it: the colony's side gets the same thanks from the town's enemies,
    /// and its faction is beaten if it was its last. True where it was taken.
    /// </summary>
    public static bool Give(Settlement town, ClientState taker)
    {
        if (Store is not { } store || GiveRefusal(town, taker) != null || town.Faction is not { } old || town.Map is not { } map || taker.faction is not { } faction) return false;
        IdeoUtility.Notify_PlayerRaidedSomeone(map.mapPawns.FreeColonistsSpawned);
        int people = TownKinds.Of(town)?.People ?? F.foundingPeopleLeast;
        bool lastTown = !Find.WorldObjects.Settlements.Any(s => s != town && s.Faction == old);
        town.SetFaction(faction);
        foreach (Thing thing in map.listerThings.AllThings.Where(t => t.Faction == old && t is not Pawn).ToList()) thing.SetFaction(faction);
        CachedMat(town) = null!;
        store.SetPeople(town, people);
        var text = new StringBuilder("PhobosRadioClients_TakenText".Translate(town.LabelCap.Named("TOWN"), old.Name.Named("OLD"), faction.Name.Named("CLIENT"), people.Named("PEOPLE")).Resolve());
        if (lastTown)
        {
            old.defeated = true;
            text.AppendLine().AppendLine().Append("LetterFactionBaseDefeated_FactionDestroyed".Translate(old.Name));
        }
        // The game's own thanks from the town's enemies for a beaten town (as SettlementDefeatUtility.CheckDefeated gives them).
        foreach (Faction other in Find.FactionManager.AllFactions)
        {
            if (other.Hidden || other.IsPlayer || other == old || other == faction || !other.HostileTo(old)) continue;
            FactionRelationKind was = other.PlayerRelationKind;
            Faction.OfPlayer.TryAffectGoodwillWith(other, 20, canSendMessage: false, canSendHostilityLetter: false, HistoryEventDefOf.DestroyedEnemyBase);
            text.AppendLine().AppendLine().Append("RelationsWith".Translate(other.Name) + ": " + 20.ToStringWithSign());
            other.TryAppendRelationKindChangedInfo(text, was, other.PlayerRelationKind);
        }
        Find.LetterStack.ReceiveLetter("PhobosRadioClients_TakenLabel".Translate(town.LabelCap.Named("TOWN")), text.ToString(), LetterDefOf.PositiveEvent, town, faction);
        store.Changed();
        if (Seen.Wants("radio.client-taken", null)) Seen.Note("radio.client-taken", null, town.LabelCap + " to " + faction.Name, null, new[] { new KeyValuePair<string, double>("people", people) });
        return true;
    }

    /// <summary>Why a town cannot be handed to another client, or null.</summary>
    public static string? HandOnRefusal(Settlement town, ClientState to) => Of(town.Faction) is not { } from ? "PhobosRadioClients_NotAClientTown".Translate().Resolve()
        : from == to ? "PhobosRadioClients_SameClient".Translate().Resolve()
        : town.Map != null ? "PhobosRadioClients_TownHasMap".Translate(town.LabelCap.Named("TOWN")).Resolve()
        : null;

    /// <summary>A client town is handed to another of the colony's clients, its people with it.</summary>
    public static bool HandOn(Settlement town, ClientState to)
    {
        if (Store is not { } store || HandOnRefusal(town, to) != null || to.faction == null || Of(town.Faction) is not { } from) return false;
        MoveTownsAsks(town, from, to);
        town.SetFaction(to.faction);
        CachedMat(town) = null!;
        store.Changed();
        Messages.Message("PhobosRadioClients_HandedOn".Translate(town.LabelCap.Named("TOWN"), to.Name.Named("CLIENT")), town, MessageTypeDefOf.NeutralEvent);
        return true;
    }

    /// <summary>
    /// Radio 0.475.3 (the owner's card bh-handon-calls, "They go with the town"): a town handed on takes its open calls and the goods set aside
    /// there for collection to its new client, and those goods count against the new client's year, not the old one's. Goods already on their way
    /// by the old client's own caravan stay with it.
    /// </summary>
    static void MoveTownsAsks(Settlement town, ClientState from, ClientState to)
    {
        foreach (ClientCall call in from.calls.Where(c => !c.done && c.town == town.ID).ToList())
        {
            from.calls.Remove(call);
            to.calls.Add(call);
        }
        foreach (ClientAsk ask in from.asks.Where(a => !a.bring && a.town == town.ID).ToList())
        {
            from.asks.Remove(ask);
            to.asks.Add(ask);
            if (from.askedYear == YearNow) from.askedSilver = System.Math.Max(0.0, from.askedSilver - ask.goods);
            if (to.askedYear != YearNow) (to.askedYear, to.askedSilver) = (YearNow, 0.0);
            to.askedSilver += ask.goods;
        }
    }

    /// <summary>Somebody lives in another body now: a governor, a person lent and the founders of a planned town are the same people there.</summary>
    internal static void Follow(PersonMove move)
    {
        if (Store is not { } store) return;
        foreach (ClientState client in store.Clients)
        {
            Pawn? before = client.governor, now = Persons.After(move, before);
            if (now != before)
            {
                Find.WorldPawns.ForcefullyKeptPawns.Remove(before);
                client.governor = now;
                if (now is { Spawned: false }) Find.WorldPawns.ForcefullyKeptPawns.Add(now);
            }
            foreach (ClientLent lent in client.lent) lent.pawn = Persons.After(move, lent.pawn);
        }
        foreach (ClientPlan plan in store.Plans)
        {
            Persons.Change(plan.founders, move);
            plan.governor = Persons.After(move, plan.governor);
        }
        store.Changed();
    }

    // ---- The store's rounds ----

    /// <summary>Once an hour: what is brought arrives, a planned party at its tile founds its town, the people lent who died are let go.</summary>
    internal static void Hourly(GameComponent_PhobosClients store)
    {
        int now = Find.TickManager.TicksGame;
        // Radio 0.411.0: riders arrive with orders (CS12); calls are heard, carriers come and time runs out (CS11).
        ClientOrders.Hourly(store);
        ClientCalls.Hourly(store);
        foreach (ClientState client in store.Clients)
        {
            for (int i = client.asks.Count - 1; i >= 0; i--)
                if (client.asks[i] is { bring: true } ask && ask.arrives >= 0 && ask.arrives <= now && Arrive(client, ask))
                {
                    client.asks.RemoveAt(i);
                    store.Changed();
                }
            if (client.lent.RemoveAll(static l => l.pawn is null || l.pawn.Dead && !Persons.Outlives(l.pawn)) > 0) store.Changed();
        }
        foreach (ClientPlan plan in store.Plans.ToList())
        {
            if (plan.founders.Any(static p => p.Dead)) continue;
            if (PartyAt(plan) is not { } caravan)
            {
                plan.told = -1;
                continue;
            }
            List<Thing> goods = CaravanInventoryUtility.AllInventoryItems(caravan);
            if (Refusal(plan.tile, plan.founders, plan.governor, FoodIn(goods), MaterialIn(goods), plan.joins) is { } refused)
            {
                if (plan.told >= 0) continue;
                plan.told = now;
                Messages.Message("PhobosRadioClients_PlanWaits".Translate(refused.Named("WHY")), caravan, MessageTypeDefOf.RejectInput);
                continue;
            }
            store.PlansList.Remove(plan);
            if (Found(caravan, plan.founders, plan.governor, plan.joins, plan.townName, plan.clientName) is { } town && Seen.Wants("radio.client-plan-founded", null))
                Seen.Note("radio.client-plan-founded", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("people", plan.founders.Count) });
        }
    }

    /// <summary>Once a day, for each client: its towns' people noted, the governor's teaching, its loyalty summed, its tier, and its end.</summary>
    internal static void Daily(GameComponent_PhobosClients store)
    {
        int since = Find.TickManager.TicksGame - 2 * GenDate.TicksPerYear;
        store.Razed.RemoveAll(tick => tick < since);
        // Radio 0.411.0: works are built (CS9); towns in hard times call (CS11).
        ClientWorks.Daily(store);
        ClientCalls.Daily(store);
        foreach (ClientState client in store.Clients.ToList())
        {
            List<Settlement> towns = client.Towns.ToList();
            if (towns.Count == 0)
            {
                // Radio 0.475.3 (card bh-occupied-client): a client occupied everywhere waits for the peace that hands its towns back; it ends
                // only once none of its settlements is left at all.
                if (!client.StandsAnywhere) End(store, client);
                continue;
            }
            foreach (Settlement town in towns)
                if (store.PeopleOf(town) == null) store.SetPeople(town, TownKinds.Of(town)?.People ?? F.foundingPeopleLeast);
            // One whose mind is kept governs nothing meanwhile, and has their place back when they wake.
            if (client.governor is { Dead: true } dead && !Persons.Outlives(dead))
            {
                Find.WorldPawns.ForcefullyKeptPawns.Remove(dead);
                client.governor = null;
                Find.LetterStack.ReceiveLetter("PhobosRadioClients_GovernorDiedLabel".Translate(), "PhobosRadioClients_GovernorDiedText".Translate(dead.LabelShort.Named("PAWN"),
                    client.Name.Named("CLIENT")), LetterDefOf.NegativeEvent, (LookTargets?)null, client.faction);
            }
            if (client.governor is { Dead: false } governor)
                client.taught += ClientStateRule.TeachPerDay(governor.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0, F);
            client.loyalty = ClientStateRule.Loyalty(client.parts = PartsOf(client), F);
            Rise(store, client, towns);
        }
        store.Changed();
    }

    /// <summary>A client climbs to the tier its towns, people, teaching and the colony's research meet (CS8): its faction takes that tier's type.</summary>
    static void Rise(GameComponent_PhobosClients store, ClientState client, List<Settlement> towns)
    {
        int reached = Mathf.Min(TierCount - 1, ClientStateRule.TierReached(client.tier, towns.Count, PeopleOf(client), client.taught,
            static name => DefDatabase<ResearchProjectDef>.GetNamedSilentFail(name) is not { } project || project.IsFinished, F));
        if (reached <= client.tier || client.faction == null || TierDef(reached) is not { } def) return;
        string was = client.faction.def.label;
        client.tier = reached;
        client.faction.def = def;
        foreach (Settlement town in towns) CachedMat(town) = null!;
        Find.LetterStack.ReceiveLetter("PhobosRadioClients_RoseLabel".Translate(client.Name.Named("CLIENT")),
            "PhobosRadioClients_RoseText".Translate(client.Name.Named("CLIENT"), was.Named("WAS"), def.label.Named("NOW")), LetterDefOf.PositiveEvent, towns[0], client.faction);
        if (Seen.Wants("radio.client-rose", null, def.defName)) Seen.Note("radio.client-rose", null, client.Name, def.defName, new[] { new KeyValuePair<string, double>("tier", reached) });
    }

    /// <summary>A client with no towns left ends (CS14): it is gone from the colony's list, and its governor comes home.</summary>
    static void End(GameComponent_PhobosClients store, ClientState client)
    {
        if (client.governor is { Dead: false } governor && HomeMap(PlanetTile.Invalid) is { } home)
        {
            Find.WorldPawns.ForcefullyKeptPawns.Remove(governor);
            if (!ComesHere.ToStay(governor, home))
            {
                Find.WorldPawns.ForcefullyKeptPawns.Add(governor);
                return;
            }
            Messages.Message("PhobosRadioClients_GovernorHome".Translate(governor.LabelShort.Named("PAWN"), client.Name.Named("CLIENT")), governor, MessageTypeDefOf.NeutralEvent);
        }
        else if (client.governor is { Dead: false }) return;
        store.ClientsList.Remove(client);
        Find.LetterStack.ReceiveLetter("PhobosRadioClients_EndedLabel".Translate(client.Name.Named("CLIENT")),
            "PhobosRadioClients_EndedText".Translate(client.Name.Named("CLIENT")), LetterDefOf.NegativeEvent, client.governor);
        if (Seen.Wants("radio.client-ended", null)) Seen.Note("radio.client-ended", null, client.Name);
    }

    /// <summary>Once a quadrum: each client town's people grow by the economy's verdict for it (CS8), and each client's loyalty is kept for its graph.</summary>
    internal static void Turn(GameComponent_PhobosClients store)
    {
        foreach (ClientState client in store.Clients)
        {
            foreach (Settlement town in client.Towns) store.SetPeople(town, ClientStateRule.Grown(store.PeopleExact(town), Verdict(town), F, ClientWorks.GrowthAdd(town)));
            client.history.Add(client.loyalty);
            if (client.history.Count > GameComponent_PhobosClients.HistoryKept) client.history.RemoveAt(0);
        }
        store.Changed();
        if (Seen.Wants("radio.client-grew", null) && store.Clients.Count > 0) Seen.Note("radio.client-grew", null, store.Clients[0].Name);
    }
}

/// <summary>
/// Which client takes a beaten town, or whether it is razed as the game does (CS4; the owner's answer "Ask each time", 12 Dec 2026). Each client that
/// could take it is an answer, nearest first; the question stands while the town is beaten and its map open, and the game's razing waits for it.
/// It cannot be dismissed with a right click, since a dismissed question would only be asked again. Presentation only: the work is
/// <see cref="ClientStates.Give"/> and <see cref="ClientStates.Raze"/>.
/// </summary>
public class ChoiceLetter_PhobosBeatenTown : ChoiceLetter_PhobosOffer
{
    Settlement? town;

    public Settlement? Town => town;

    public void Set(Settlement beaten, string label, string text)
    {
        town = beaten;
        relatedFaction = beaten.Faction;
        lookTargets = new LookTargets(new GlobalTargetInfo(beaten));
        Label = label;
        Text = text;
    }

    public override bool CanDismissWithRightClick => false;

    // The letter stack asks whether the town is still beaten every frame, and that scans the town's map for its people, who change only as the
    // game runs: so the answer is kept for the tick (fault-read of 16 Dec 2026, E4). A cache, never saved; a town gone is seen at once.
    int askedAt = -1;
    bool open;

    protected override bool StillOpen
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now != askedAt || town is not { Destroyed: false }) (askedAt, open) = (now, ClientStates.StillBeaten(town));
            return open;
        }
    }

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            if (town == null) yield break;
            if (WorldWarKeeper.MayHold(town))
                yield return Answer("PhobosRadioWar_BeatenHold".Translate(WorldWarKeeper.HoldSide(town).Named("SIDE")).Resolve(), () => WorldWarKeeper.Hold(town));
            foreach (ClientState client in ClientStates.Takers(town))
                yield return Answer("PhobosRadioClients_BeatenGive".Translate(client.Name.Named("CLIENT"), ClientStates.TilesTo(client, town).ToString("0").Named("TILES")),
                    () => ClientStates.Give(town, client), ClientStates.GiveRefusal(town, client));
            yield return Answer("PhobosRadioClients_BeatenRaze".Translate(), () => ClientStates.Raze(town));
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref town, "PhobosClientBeatenTown");
    }
}

[DefOf]
public static class ClientStatesDefOf
{
    public static LetterDef PhobosRadio_ClientBeatenTown = null!;

    static ClientStatesDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ClientStatesDefOf));
}

/// <summary>
/// A beaten town goes to a client of the colony's instead of being razed (CS4). The game razes it in <see cref="SettlementDefeatUtility.CheckDefeated"/>
/// and has no extension point there, so a prefix that skips it, recorded reason: the town is not to be razed but kept, as RimPacts does with its own.
/// Stands down by itself with the setting off, with RimPacts installed (its own patch takes the town), or with no client to take it and no World War of ours to hold it for (WW5).
/// </summary>
[HarmonyPatch(typeof(SettlementDefeatUtility), nameof(SettlementDefeatUtility.CheckDefeated))]
static class ClientTakesBeatenTown
{
    static bool Prefix(Settlement factionBase) => !ClientStates.TryTake(factionBase);
}
