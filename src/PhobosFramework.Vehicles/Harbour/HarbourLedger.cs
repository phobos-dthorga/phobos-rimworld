using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The harbourmaster's ledger (working boats WB59; Framework 0.592.0; docs/development/working-boats.md): a book of the colony's harbour days, written
/// from what really happened, never invented. A boat that came in and moored, or left her berth; boats left on a far shore, alone or in a town's care;
/// cargo taken aboard and delivered; a gale a harbour board warned of; a boat lost. Each entry keeps her name and port as they were (WB58), the date,
/// the place, and the sea that day. One book for the colony, saved with the game, kept to the logbook's cap.
/// <para>Cost: a look every 250 ticks over the colony's boats on maps with a mooring post or a harbour board; each boat's last berth is saved on her,
/// so an entry is written only when she comes in or leaves, never per look, and a loaded game writes nothing again.</para>
/// </summary>
public sealed class GameComponent_PhobosHarbourLedger : GameComponent
{
    /// <summary>How often the harbours are looked over, in ticks: the game's rare tick [A].</summary>
    const int LookTicks = 250;
    /// <summary>A gale warned of within this many ticks of the last on the same map is the same gale, not a new entry [A]: half a day.</summary>
    const int SameGaleTicks = GenDate.TicksPerDay / 2;

    Logbook book = new();
    Dictionary<int, int> galeSeen = new();
    List<int>? galeKeys;
    List<int>? galeValues;

    public GameComponent_PhobosHarbourLedger(Game game) { }

    public static GameComponent_PhobosHarbourLedger? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosHarbourLedger>();

    public Logbook Book => book;

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % LookTicks != 17) return;
        List<Map> maps = Find.Maps;
        for (int i = 0; i < maps.Count; i++) Look(maps[i]);
    }

    void Look(Map map)
    {
        IReadOnlyList<CompPhobosMooringPost> posts = CompPhobosMooringPost.On(map);
        IReadOnlyList<CompPhobosHarbourBoard> boards = CompPhobosHarbourBoard.On(map);
        if (posts.Count == 0 && boards.Count == 0) return;
        foreach (VehiclePawn boat in HarbourBoats.On(map))
        {
            if (BoatRegistry.Of(boat) is not { } registry) continue;
            int now = Moorings.PostOf(boat)?.parent.thingIDNumber ?? -1;
            int before = registry.MooredAt;
            if (now == before) continue;
            registry.MooredAt = now;
            if (before >= 0) HarbourLedger.Write(HarbourLedger.Sailed, map.Tile, boat);
            if (now >= 0) HarbourLedger.Write(HarbourLedger.CameIn, map.Tile, boat);
        }
        for (int i = 0; i < boards.Count; i++)
        {
            if (!boards[i].GaleAhead(out SeaHour gale)) continue;
            int tick = Find.TickManager.TicksGame;
            bool known = galeSeen.TryGetValue(map.uniqueID, out int last) && tick - last < SameGaleTicks;
            galeSeen[map.uniqueID] = tick;
            if (!known) HarbourLedger.Gale(map.Tile, gale);
            break;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        book.ExposeData("phobosHarbourLedger");
        Scribe_Collections.Look(ref galeSeen, "phobosGaleSeen", LookMode.Value, LookMode.Value, ref galeKeys, ref galeValues);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) galeSeen ??= new Dictionary<int, int>();
    }
}

/// <summary>Writes the ledger's entries, from the events that already happen (WB59). One call per event; nothing is written per look.</summary>
[StaticConstructorOnStartup]
public static class HarbourLedger
{
    public const string CameIn = "PhobosLedger_CameIn", Sailed = "PhobosLedger_Sailed", Ashore = "PhobosLedger_Ashore", Watched = "PhobosLedger_Watched",
        TookAboard = "PhobosLedger_TookAboard", Delivered = "PhobosLedger_Delivered", GaleWarned = "PhobosLedger_Gale", Lost = "PhobosLedger_Lost",
        Called = "PhobosLedger_Called", Traded = "PhobosLedger_Traded", CallerSailed = "PhobosLedger_CallerSailed", TurnedBack = "PhobosLedger_TurnedBack";

    /// <summary>The Ledger page's key.</summary>
    public const string PageKey = "harbour";

    static Vector2 pageScroll;

    static HarbourLedger()
    {
        LedgerPages.Register(new LedgerPage(PageKey, () => "PhobosLedger_HarbourPage".Translate().Resolve(), () => "PhobosLedger_HarbourPageTip".Translate().Resolve(),
            rect => ITab_PhobosLogbook.Draw(rect, Book, ref pageScroll), () => Book is { Entries.Count: > 0 }));
    }

    public static Logbook? Book => GameComponent_PhobosHarbourLedger.Current?.Book;

    /// <summary>One or more boats as the ledger names them: "Audeamus, out of Amber Eyrie".</summary>
    static string Names(IEnumerable<VehiclePawn> boats) => string.Join("; ", boats.Select(BoatRegistry.Called));

    /// <summary>The sea at a tile now, in words, as written into an entry: it stays as it was that day.</summary>
    public static string SeaWords(PlanetTile tile)
    {
        if (!tile.Valid || TileSea.Now(tile) is not { } sea) return "PhobosLedger_NoSea".Translate().Resolve();
        return "PhobosLedger_Sea".Translate(HarbourWords.State(sea.State).Named("STATE"), sea.Waves.ToString("0.0").Named("WAVES"), sea.Force.Named("FORCE")).Resolve();
    }

    static void Add(string kind, PlanetTile tile, string subject, string who, string detail)
    {
        if (Book is not { } book || DefDatabase<PhobosLogEntryDef>.GetNamedSilentFail(kind) is not { } def) return;
        book.Add(def, tile, who: who, subject: subject, detail: detail);
        if (Seen.Wants("vehicles.harbour-ledger.entry", null, kind)) Seen.Note("vehicles.harbour-ledger.entry", null, subject, kind);
    }

    /// <summary>A boat of the colony came in or left her berth, at home.</summary>
    public static void Write(string kind, PlanetTile tile, VehiclePawn boat) => Add(kind, tile, BoatRegistry.Called(boat), "", SeaWords(tile));

    /// <summary>Boats left on a far shore: alone, or in a town's care.</summary>
    public static void LeftAshore(IReadOnlyList<VehiclePawn> boats, PlanetTile tile, Settlement? town)
    {
        if (boats.Count == 0) return;
        Add(town != null ? Watched : Ashore, tile, Names(boats), town?.LabelCap ?? "", SeaWords(tile));
    }

    /// <summary>Cargo by sea (WB19) taken aboard at the selling town, or brought to the asking town.</summary>
    public static void Cargo(bool delivered, Caravan caravan, string goods)
    {
        if (caravan is not VehicleCaravan convoy) return;
        List<VehiclePawn> boats = convoy.VehiclesListForReading.Where(Moorings.IsBoat).ToList();
        if (boats.Count == 0) return;
        Add(delivered ? Delivered : TookAboard, caravan.Tile, Names(boats), goods, SeaWords(caravan.Tile));
    }

    /// <summary>A harbour board warned its map of a gale.</summary>
    public static void Gale(PlanetTile tile, SeaHour gale)
    {
        int inHours = Mathf.Max(0, Mathf.RoundToInt((float)(gale.Hour - TileSea.HourNow)));
        Add(GaleWarned, tile, "", "", "PhobosLedger_GaleDetail".Translate(gale.Force.Named("FORCE"), gale.Waves.ToString("0.0").Named("WAVES"),
            inHours.Named("IN")).Resolve());
    }

    /// <summary>A boat of the colony was lost.</summary>
    public static void BoatLost(VehiclePawn boat, PlanetTile tile) => Add(Lost, tile, BoatRegistry.Called(boat), "", SeaWords(tile));

    /// <summary>A friend's boat called and tied up (WB48).</summary>
    public static void CallerTiedUp(VehiclePawn boat) => Add(Called, boat.Map.Tile, BoatRegistry.Called(boat), "", SeaWords(boat.Map.Tile));

    /// <summary>A friend's boat sailed for home: with what her skipper took in silver, when he took any.</summary>
    public static void CallerLeft(VehiclePawn boat, int silver)
    {
        if (silver != 0) Add(Traded, boat.Map.Tile, BoatRegistry.Called(boat), silver.ToString("+#;-#"), SeaWords(boat.Map.Tile));
        else Add(CallerSailed, boat.Map.Tile, BoatRegistry.Called(boat), "", SeaWords(boat.Map.Tile));
    }

    /// <summary>A friend's boat set out to call and turned back, and why.</summary>
    public static void TurnedBackFrom(PlanetTile tile, string boat, string why) => Add(TurnedBack, tile, boat, why, SeaWords(tile));
}

/// <summary>The harbourmaster's ledger opened from a harbour board (WB59): kept open while playing, as the forecast is. Presentation only.</summary>
public sealed class Window_PhobosHarbourLedger : KitPanel
{
    Vector2 scroll;

    protected override string? Title => "PhobosLedger_HarbourTitle".Translate().Resolve();

    protected override Vector2 WantedSize => new(640f, 640f);

    protected override void DrawBody(Rect body, Rect whole) => ITab_PhobosLogbook.Draw(body, HarbourLedger.Book, ref scroll);
}
