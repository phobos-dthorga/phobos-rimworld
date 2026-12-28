using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Framework.Rooms;

/// <summary>
/// The hosts of rooms in the game now, by load ID (RL1, RL10 in docs/development/rooms-that-close.md). A host registers itself when its comp
/// loads or spawns, and leaves when it is destroyed. Never saved: worked out again as hosts load.
/// </summary>
public static class RoomHosts
{
    static readonly Dictionary<string, IPhobosRoomHost> hosts = new();
    static Game? hostsOf;

    static Dictionary<string, IPhobosRoomHost> Live()
    {
        if (hostsOf != Current.Game)
        {
            hosts.Clear();
            hostsOf = Current.Game;
        }
        return hosts;
    }

    /// <summary>Every host of rooms in the game now (Framework 0.835.0, for shared air): a host's own mod picks out its kind.</summary>
    public static IEnumerable<IPhobosRoomHost> All => Live().Values;

    /// <summary>A host is in the game: its rooms' ledgers learn who holds them.</summary>
    public static void Register(IPhobosRoomHost host)
    {
        if (host.RoomHost == null) return;
        Live()[host.RoomHost.GetUniqueLoadID()] = host;
        GameComponent_PhobosRooms.Current?.Attach(host);
    }

    /// <summary>A host has left the game for good.</summary>
    public static void Unregister(IPhobosRoomHost host)
    {
        if (host.RoomHost != null) Live().Remove(host.RoomHost.GetUniqueLoadID());
    }

    public static IPhobosRoomHost? Of(string hostId) => Live().TryGetValue(hostId, out IPhobosRoomHost? host) ? host : null;

    /// <summary>For a host's <see cref="IThingHolder.GetChildHolders"/>: its rooms' ledgers, so the game reaches the people and things they hold.</summary>
    /// <para>Cost (fault-read 16 Dec 2026, A7): the game asks on every count of a map's people, so this builds no string and no iterator. A
    /// ledger is matched to its host by reference once it knows it; only one not yet attached (early in a load) is matched by load ID. A ledger
    /// holding nothing is left out, as it has nothing for the game to reach.</para>
    public static void AppendRooms(IPhobosRoomHost host, List<IThingHolder> outChildren)
    {
        if (GameComponent_PhobosRooms.Current is not { } rooms || host.RoomHost == null) return;
        IReadOnlyList<PhobosRoomLedger> ledgers = rooms.Ledgers;
        string? hostId = null;
        for (int index = 0; index < ledgers.Count; index++)
        {
            PhobosRoomLedger ledger = ledgers[index];
            if (!ledger.HoldsAnything) continue;
            if (ledger.host == host || (ledger.host == null && ledger.hostId == (hostId ??= host.RoomHost.GetUniqueLoadID()))) outChildren.Add(ledger);
        }
    }
}

/// <summary>
/// Every room's ledger in the game (RL1, RL10): the Framework's own, never the host's, so a host whose mod has gone still leaves its people
/// to be set ashore. Since Framework 0.954.0 (slice fh-s2.2) it lives in the vehicle part, so that holds while Vehicle Framework is
/// installed and no longer once it is removed, where the ledgers are lost with the vehicles (docs/development/framework-homes.md). Nothing ticks: at a game's start it looks once for ledgers whose host is not
/// in the game, and empties them onto the player's home. Its names are not promised to modders yet.
/// </summary>
public sealed class GameComponent_PhobosRooms : GameComponent
{
    List<PhobosRoomLedger> ledgers = new();

    /// <summary>The game's component, kept once found: a cache, not saved.</summary>
    static GameComponent_PhobosRooms? kept;
    static Game? keptFor;

    public GameComponent_PhobosRooms(Game game) { }

    public static GameComponent_PhobosRooms? Current
    {
        get
        {
            Game? game = Verse.Current.Game;
            if (game == null) return null;
            if (game != keptFor || kept == null)
            {
                kept = game.GetComponent<GameComponent_PhobosRooms>();
                keptFor = game;
            }
            return kept;
        }
    }

    public IReadOnlyList<PhobosRoomLedger> Ledgers => ledgers;

    public IEnumerable<PhobosRoomLedger> LedgersOf(string hostId)
    {
        foreach (PhobosRoomLedger ledger in ledgers)
            if (ledger.hostId == hostId) yield return ledger;
    }

    /// <summary>A host's room by its key, made on first ask (a host holds a list of rooms from its first save).</summary>
    public PhobosRoomLedger Room(IPhobosRoomHost host, string roomKey)
    {
        string hostId = host.RoomHost.GetUniqueLoadID();
        foreach (PhobosRoomLedger ledger in ledgers)
            if (ledger.hostId == hostId && ledger.roomKey == roomKey)
            {
                ledger.host = host;
                return ledger;
            }
        var made = new PhobosRoomLedger(hostId, roomKey) { host = host };
        ledgers.Add(made);
        return made;
    }

    /// <summary>A host's rooms, every key it names, in its order.</summary>
    public List<PhobosRoomLedger> RoomsOf(IPhobosRoomHost host) => host.RoomKeys.Select(key => Room(host, key)).ToList();

    internal void Attach(IPhobosRoomHost host)
    {
        string hostId = host.RoomHost.GetUniqueLoadID();
        foreach (PhobosRoomLedger ledger in ledgers)
            if (ledger.hostId == hostId) ledger.host = host;
    }

    /// <summary>Forgets a room that holds nothing and is not open (a host gone for good, its rooms emptied).</summary>
    public void Forget(PhobosRoomLedger ledger)
    {
        if (!ledger.HoldsAnything && !ledger.IsOpen) ledgers.Remove(ledger);
    }

    public override void FinalizeInit()
    {
        base.FinalizeInit();
        foreach (PhobosRoomLedger ledger in ledgers)
            if (RoomHosts.Of(ledger.hostId) is { } host) ledger.host = host;
        // A game's start: a closed room whose host never loaded has lost its mod (or its host was lost without being destroyed). Its people and
        // goods are set down at home, after the maps exist (RL10).
        // Open or closed (fault-read 16 Dec 2026, A6): an open room still holds what did not fit when it opened (RL7). One with no host that holds
        // nothing, is not closed and stands open as no map is forgotten.
        if (ledgers.Any(static ledger => ledger.host == null && !ledger.IsOpen && (ledger.HoldsAnything || !ledger.closed)))
            LongEventHandler.ExecuteWhenFinished(EmptyOrphans);
    }

    void EmptyOrphans()
    {
        foreach (PhobosRoomLedger ledger in ledgers.ToList())
        {
            if (ledger.host != null || ledger.IsOpen) continue;
            if (!ledger.HoldsAnything)
            {
                if (!ledger.closed) Forget(ledger);
                continue;
            }
            if (Find.AnyPlayerHomeMap is not { } home) return;
            RoomLedgers.SetAshore(ledger, home, home.Center, "PhobosRooms_HostGone".Translate().Resolve());
            Forget(ledger);
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref ledgers, "PhobosRooms_Ledgers", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        ledgers ??= new List<PhobosRoomLedger>();
        ledgers.RemoveAll(static ledger => ledger == null);
    }
}
