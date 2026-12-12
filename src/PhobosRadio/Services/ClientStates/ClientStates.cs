using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// One client state (Radio 0.408.0; docs/development/client-states-wars-diplomacy.md, slice 1): its faction, when it was founded, its tier and what its
/// governor has taught, the governor, its loyalty and that loyalty's history, what was asked of it this year, the people it lent and what it still owes.
/// Its towns are the world's: every settlement of its faction. Their people are the store's (<see cref="GameComponent_PhobosClients.PeopleOf"/>).
/// </summary>
public sealed class ClientState : IExposable
{
    public Faction? faction;
    public int founded = -1;
    public int tier;
    /// <summary>Days of teaching a colonist governor has given (CS8), at one point a day for an Intellectual of 0.</summary>
    public float taught;
    /// <summary>The colony's own person sent to govern it (CS5), kept in the world while they are there; null for a local leader.</summary>
    public Pawn? governor;
    public float loyalty = 50f;
    /// <summary>Loyalty at each quadrum's turn, oldest first, for its graph (at most <see cref="GameComponent_PhobosClients.HistoryKept"/>).</summary>
    public List<float> history = new();
    /// <summary>The game year its asks are counted against, and what was asked in it, in silver.</summary>
    public int askedYear = -1;
    public double askedSilver;
    /// <summary>The names of those who founded it, for its page.</summary>
    public List<string> founders = new();
    public List<ClientLent> lent = new();
    public List<ClientAsk> asks = new();

    /// <summary>Its loyalty's parts at the last daily sum. Never saved: summed again the next day, and on its page when it opens.</summary>
    public LoyaltyParts parts;

    public string Name => faction?.Name ?? "?";

    /// <summary>Its towns: every settlement of its faction still standing.</summary>
    public IEnumerable<Settlement> Towns => faction == null ? Enumerable.Empty<Settlement>()
        : Find.WorldObjects.Settlements.Where(town => town.Faction == faction && !town.Destroyed);

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "PhobosClient_Faction");
        Scribe_Values.Look(ref founded, "PhobosClient_Founded", -1);
        Scribe_Values.Look(ref tier, "PhobosClient_Tier");
        Scribe_Values.Look(ref taught, "PhobosClient_Taught");
        Scribe_References.Look(ref governor, "PhobosClient_Governor", saveDestroyedThings: true);
        Scribe_Values.Look(ref loyalty, "PhobosClient_Loyalty", 50f);
        Scribe_Collections.Look(ref history!, "PhobosClient_History", LookMode.Value);
        Scribe_Values.Look(ref askedYear, "PhobosClient_AskedYear", -1);
        Scribe_Values.Look(ref askedSilver, "PhobosClient_AskedSilver");
        Scribe_Collections.Look(ref founders!, "PhobosClient_Founders", LookMode.Value);
        Scribe_Collections.Look(ref lent!, "PhobosClient_Lent", LookMode.Deep);
        Scribe_Collections.Look(ref asks!, "PhobosClient_Asks", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            history ??= new List<float>();
            founders ??= new List<string>();
            lent ??= new List<ClientLent>();
            asks ??= new List<ClientAsk>();
            lent.RemoveAll(static l => l.pawn == null);
        }
    }
}

/// <summary>One of a client's people lent to the colony (CS10), and the town they came from.</summary>
public sealed class ClientLent : IExposable
{
    public Pawn? pawn;
    public int town = -1;

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "PhobosClientLent_Pawn", saveDestroyedThings: true);
        Scribe_Values.Look(ref town, "PhobosClientLent_Town", -1);
    }
}

/// <summary>
/// Something asked of a client and not yet handed over (CS10): goods worth so much and so many people, from one of its towns. Either set aside there for a
/// caravan of the colony's to collect, or on its way to one of the colony's homes by the client's own caravan, due at a tick.
/// </summary>
public sealed class ClientAsk : IExposable
{
    public int town = -1;
    public double goods;
    public int people;
    public bool bring;
    public int arrives = -1;
    /// <summary>The home it is brought to, by its tile.</summary>
    public PlanetTile home = PlanetTile.Invalid;

    public void ExposeData()
    {
        Scribe_Values.Look(ref town, "PhobosClientAsk_Town", -1);
        Scribe_Values.Look(ref goods, "PhobosClientAsk_Goods");
        Scribe_Values.Look(ref people, "PhobosClientAsk_People");
        Scribe_Values.Look(ref bring, "PhobosClientAsk_Bring");
        Scribe_Values.Look(ref arrives, "PhobosClientAsk_Arrives", -1);
        Scribe_Values.Look(ref home, "PhobosClientAsk_Home", PlanetTile.Invalid);
    }
}

/// <summary>
/// A founding planned from the Ledger (CS2, the owner's second way): the tile, who goes to stay, who governs and which client the town joins (none for a
/// new one). The party is formed as a caravan by the game's own window; when a caravan of the colony's holding them stands still on the tile, the town is
/// founded by itself, or the colony is told once what is still missing.
/// </summary>
public sealed class ClientPlan : IExposable
{
    public PlanetTile tile = PlanetTile.Invalid;
    public List<Pawn> founders = new();
    public Pawn? governor;
    public Faction? joins;
    public string townName = "", clientName = "";
    /// <summary>The tick it was last told what was missing at the tile, so it is told once an arrival.</summary>
    public int told = -1;

    public void ExposeData()
    {
        Scribe_Values.Look(ref tile, "PhobosClientPlan_Tile", PlanetTile.Invalid);
        Scribe_Collections.Look(ref founders!, "PhobosClientPlan_Founders", LookMode.Reference);
        Scribe_References.Look(ref governor, "PhobosClientPlan_Governor");
        Scribe_References.Look(ref joins, "PhobosClientPlan_Joins");
        Scribe_Values.Look(ref townName, "PhobosClientPlan_TownName", "");
        Scribe_Values.Look(ref clientName, "PhobosClientPlan_ClientName", "");
        Scribe_Values.Look(ref told, "PhobosClientPlan_Told", -1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            founders ??= new List<Pawn>();
            founders.RemoveAll(static p => p == null);
        }
    }
}

/// <summary>
/// The client states' store (Radio 0.408.0; slice 1): every client of the colony, its towns' people, the plans for foundings, and the towns the colony
/// razed lately (for the colony's name, CS6). <b>No dice</b>: loyalty, growth and tiers follow from what happened (<see cref="ClientStateRule"/>).
/// <para>Cost: nothing per tick. Once a game hour, a look at the plans and at what is on its way (a few at most). Once a day, one sum per client over its
/// towns (a handful). Once a quadrum, each client town's people grow. Saved: a few lines a client.</para>
/// </summary>
public sealed class GameComponent_PhobosClients : GameComponent
{
    /// <summary>Loyalty points kept for each client's graph: five years of quadrums.</summary>
    public const int HistoryKept = 20;

    List<ClientState> clients = new();
    List<ClientPlan> plans = new();
    // Each client town's people, by town id, with fractions. Saved as one line.
    readonly Dictionary<int, double> people = new();
    string peopleLine = "";
    // The ticks the colony razed a town at, for the colony's name (CS6).
    List<int> razed = new();
    int quadrum = -1;

    /// <summary>Raised whenever what a window shows changes, so it rebuilds only then. Not saved.</summary>
    public int Version { get; private set; }

    public GameComponent_PhobosClients(Game game)
    {
    }

    /// <summary>Keeps our client faction types out of VEF's "New faction" window, before it looks (<see cref="ClientDiscovery"/>).</summary>
    public override void FinalizeInit() => ClientDiscovery.Hide();

    public static GameComponent_PhobosClients? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosClients>();

    public IReadOnlyList<ClientState> Clients => clients;

    public IReadOnlyList<ClientPlan> Plans => plans;

    internal List<ClientState> ClientsList => clients;

    internal List<ClientPlan> PlansList => plans;

    internal List<int> Razed => razed;

    internal void Changed() => Version++;

    /// <summary>The client a faction is, or null.</summary>
    public ClientState? Of(Faction? faction) => faction == null ? null : clients.FirstOrDefault(c => c.faction == faction);

    /// <summary>A client town's people, or null for a town that is not one of a client's.</summary>
    public int? PeopleOf(Settlement town) =>
        people.TryGetValue(town.ID, out double held) && Of(town.Faction) != null ? System.Math.Max(0, (int)System.Math.Round(held)) : null;

    internal double PeopleExact(Settlement town) => people.TryGetValue(town.ID, out double held) ? held : 0.0;

    internal void SetPeople(Settlement town, double count)
    {
        people[town.ID] = System.Math.Max(0.0, count);
        Changed();
    }

    internal void ForgetPeople(int town) => people.Remove(town);

    public override void GameComponentTick()
    {
        int ticks = Find.TickManager.TicksGame;
        if (ticks % GenDate.TicksPerHour != 31 || !RadioMod.Settings.clientStates) return;
        ClientStates.Hourly(this);
        if (ticks / GenDate.TicksPerHour % GenDate.HoursPerDay == 6) ClientStates.Daily(this);
        int now = GameComponent_PhobosEconomy.QuadrumNow;
        if (quadrum < 0) quadrum = now;
        else if (now != quadrum)
        {
            ClientStates.Turn(this);
            quadrum = now;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref clients!, "PhobosClients_Clients", LookMode.Deep);
        Scribe_Collections.Look(ref plans!, "PhobosClients_Plans", LookMode.Deep);
        Scribe_Collections.Look(ref razed!, "PhobosClients_Razed", LookMode.Value);
        Scribe_Values.Look(ref quadrum, "PhobosClients_Quadrum", -1);
        if (Scribe.mode == LoadSaveMode.Saving)
            peopleLine = string.Join(";", people.Select(static p => p.Key.ToString(CultureInfo.InvariantCulture) + "=" + p.Value.ToString("0.###", CultureInfo.InvariantCulture)));
        Scribe_Values.Look(ref peopleLine, "PhobosClients_People", "");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            clients ??= new List<ClientState>();
            clients.RemoveAll(static c => c.faction == null);
            plans ??= new List<ClientPlan>();
            razed ??= new List<int>();
            people.Clear();
            foreach (string pair in (peopleLine ?? "").Split(';'))
                if (pair.Split('=') is [{ } town, { } count] && int.TryParse(town, out int id)
                    && double.TryParse(count, NumberStyles.Float, CultureInfo.InvariantCulture, out double held)) people[id] = held;
            // A governor stays in the world while they govern (the game would otherwise let an idle world person go in time).
            foreach (ClientState client in clients)
                if (client.governor is { Dead: false } governor && !governor.Spawned) Find.WorldPawns.ForcefullyKeptPawns.Add(governor);
        }
        if (Scribe.mode is LoadSaveMode.Saving or LoadSaveMode.PostLoadInit) peopleLine = "";
    }
}
