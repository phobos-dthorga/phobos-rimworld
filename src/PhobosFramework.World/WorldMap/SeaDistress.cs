using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// A coaster in trouble at sea (Framework 0.650.0; docs/development/living-region.md, LR46; the owner's cards of 13 Dec 2026): what a mod that sends
/// coasters is told, and what the vehicles' assembly answers. Which trouble she is in, and how long she lasts, is <see cref="SeaDistressRule"/>'s,
/// from the sea that is really there; when it happens is the storyteller's (the Radio Framework's incident). A convoy of the player's boats on her tile
/// may take off her crew, stand by her, or take her in tow (WB13); bringing her in pays the salvage award (WB14).
/// </summary>
public static class SeaDistress
{
    /// <summary>What was told: one of the <c>Told*</c> kinds, for the radio's words.</summary>
    public const string ToldCall = "call", ToldMayday = "mayday", ToldCrewTakenOff = "crew taken off", ToldStoodBy = "stood by", ToldTaken = "in tow",
        ToldLineParted = "line parted", ToldBroughtIn = "brought in", ToldRodeOut = "rode out", ToldFoundered = "foundered", ToldLost = "lost with all hands",
        ToldPassedBy = "passed by", ToldLanded = "landed";

    /// <summary>Told when something happens to a ship in trouble (one of the <c>Told*</c> kinds), after the game's own message.</summary>
    public static Action<WorldObject_PhobosShip, string>? Told { get; set; }

    /// <summary>Told when a ship founders, before she leaves the map: her cargo is lost to her town.</summary>
    public static Action<WorldObject_PhobosShip>? Foundered { get; set; }

    /// <summary>What a hull of this side's is worth, in silver, from its typical boat (set by the vehicles' assembly); null takes
    /// <see cref="FallbackHullValue"/>.</summary>
    public static Func<Faction?, double?>? HullValue { get; set; }

    /// <summary>The highest waves a caravan of the player's can sail in, from its boats (set by the vehicles' assembly): null for a caravan with no
    /// boat, which cannot help at sea.</summary>
    public static Func<Caravan, double?>? ConvoyLimit { get; set; }

    /// <summary>A hull's worth where no boat of her side's is known (authored [A]: a small coaster).</summary>
    public const double FallbackHullValue = 1500;

    /// <summary>The caravans towing a ship now, by ID: derived from the ships, never saved, for the speed cap.</summary>
    static readonly HashSet<int> towing = new();

    internal static void Towing(int caravanId, bool on)
    {
        if (on) towing.Add(caravanId);
        else towing.Remove(caravanId);
    }

    /// <summary>Works the set out again from the ships, when a game starts or is loaded.</summary>
    internal static void Rebuild()
    {
        towing.Clear();
        foreach (WorldObject_PhobosShip ship in Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosShip>())
            if (ship.TowingCaravan >= 0) towing.Add(ship.TowingCaravan);
    }

    /// <summary>The share of its pace a caravan keeps: <see cref="SeaTowRule.SpeedShare"/> while it tows a ship, all of it otherwise. Cost: a set look-up.</summary>
    public static double PaceShare(Caravan caravan) => towing.Count > 0 && towing.Contains(caravan.ID) ? SeaTowRule.SpeedShare : 1;

    /// <summary>The ships in trouble nearest first: what the Radio Framework's incident looks over.</summary>
    public static double RatioNow(WorldObject_PhobosShip ship) => ship.SeaNow() is { } sea && sea.Limit > 0 ? sea.Waves / sea.Limit : 0;

    internal static Faction? FactionById(int id) => id < 0 ? null : Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => f.loadID == id);

    internal static Caravan? CaravanById(int id) => id < 0 ? null : Find.WorldObjects.Caravans.FirstOrDefault(c => c.ID == id);

    /// <summary>One of a convoy's people (a boat is a pawn too), to know it again once it has gone into a map; -1 where it has none.</summary>
    internal static int PawnOf(Caravan caravan) => caravan.PawnsListForReading.Count > 0 ? caravan.PawnsListForReading[0].thingIDNumber : -1;

    /// <summary>
    /// The colony's home a convoy that is gone went into: where its person (<see cref="PawnOf"/>) now stands, or null. A convoy steps onto its home's tile
    /// and enters the map in the same call, so no look ever finds it standing there; looked at only once, when it is gone.
    /// </summary>
    internal static Settlement? HomeEntered(int pawnId) => pawnId < 0 ? null : Find.Maps.FirstOrDefault(map => map.IsPlayerHome && map.Parent is Settlement
        && map.mapPawns.AllPawnsSpawned.Any(pawn => pawn.thingIDNumber == pawnId))?.Parent as Settlement;

    /// <summary>A settlement a caravan on this tile has brought her into: the colony's own, or a port of a side not hostile to the colony and held by
    /// its owner. Null where none.</summary>
    internal static Settlement? PortAt(PlanetTile tile) => Find.WorldObjects.SettlementAt(tile) is { } town
        && (town.Faction == Faction.OfPlayer || town.Faction is { defeated: false } f && !f.HostileTo(Faction.OfPlayer) && Ports.Is(town) && !TownHolders.Occupied(town))
        ? town : null;

    /// <summary>Silver into a caravan, or onto a home map where it entered one.</summary>
    internal static void Pay(int silver, Caravan? caravan, Map? map)
    {
        if (silver <= 0) return;
        Thing coins = ThingMaker.MakeThing(ThingDefOf.Silver);
        coins.stackCount = silver;
        if (caravan is { Destroyed: false }) CaravanInventoryUtility.GiveThing(caravan, coins);
        else if (map != null) GenPlace.TryPlaceThing(coins, DropCellFinder.TradeDropSpot(map), map, ThingPlaceMode.Near);
        else coins.Destroy();
    }
}

/// <summary>
/// The crews a convoy of the player's took off ships in trouble (LR46), until it lands them: at the colony, or at a town not hostile to the colony.
/// Then their side thinks better of the colony (<see cref="SalvageAwardRule.RescueGoodwill"/>). A convoy lost with them aboard loses them too.
/// <para>Cost: once an hour, a look over the convoys carrying anyone; nothing when nobody is aboard. Saved: <c>PhobosSea_Rescued</c>.</para>
/// </summary>
public sealed class GameComponent_PhobosSeaRescues : GameComponent
{
    sealed class Aboard : IExposable
    {
        public int caravanId = -1, factionId = -1, people, lastTile = -1, pawnId = -1;
        public string shipName = "";

        public void ExposeData()
        {
            Scribe_Values.Look(ref caravanId, "PhobosSea_Caravan", -1);
            Scribe_Values.Look(ref factionId, "PhobosSea_Faction", -1);
            Scribe_Values.Look(ref people, "PhobosSea_People");
            Scribe_Values.Look(ref lastTile, "PhobosSea_LastTile", -1);
            Scribe_Values.Look(ref pawnId, "PhobosSea_Pawn", -1);
            Scribe_Values.Look(ref shipName, "PhobosSea_ShipName", "");
        }
    }

    List<Aboard> aboard = new();

    public GameComponent_PhobosSeaRescues(Game game) { }

    public static GameComponent_PhobosSeaRescues? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosSeaRescues>();

    /// <summary>How many rescued people a caravan carries now.</summary>
    public int AboardOf(Caravan caravan) => aboard.Where(a => a.caravanId == caravan.ID).Sum(static a => a.people);

    internal void Add(Caravan caravan, Faction faction, int people, string shipName)
    {
        if (people <= 0) return;
        aboard.Add(new Aboard { caravanId = caravan.ID, factionId = faction.loadID, people = people, shipName = shipName, lastTile = caravan.Tile.tileId, pawnId = SeaDistress.PawnOf(caravan) });
    }

    public override void GameComponentTick()
    {
        if (aboard.Count == 0 || Find.TickManager.TicksGame % GenDate.TicksPerHour != 0) return;
        for (int i = aboard.Count - 1; i >= 0; i--)
        {
            Aboard crew = aboard[i];
            Caravan? caravan = SeaDistress.CaravanById(crew.caravanId);
            PlanetTile tile = caravan?.Tile ?? TileOf(crew);
            Settlement? town = tile.Valid ? Find.WorldObjects.SettlementAt(tile) : null;
            // A convoy gone into the colony's map left from the tile before it (it steps on and enters at once): it landed them where its people now are.
            if (caravan == null && SeaDistress.HomeEntered(crew.pawnId) is { } entered) town = entered;
            bool home = town != null && town.Faction == Faction.OfPlayer;
            bool friendly = town is { Faction: { } f } && !f.IsPlayer && !f.HostileTo(Faction.OfPlayer);
            if (caravan != null && !home && !friendly)
            {
                crew.lastTile = caravan.Tile.tileId;
                crew.pawnId = SeaDistress.PawnOf(caravan);
                continue;
            }
            aboard.RemoveAt(i);
            // Gone where no town is (lost, or split away): the crew go with it, and nobody is told they were saved.
            if (!home && !friendly) continue;
            if (SeaDistress.FactionById(crew.factionId) is not { defeated: false } side) continue;
            int goodwill = SalvageAwardRule.RescueGoodwill(crew.people);
            side.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: false, canSendHostilityLetter: false, SeaTravellerDefOf.PhobosSea_SavedCrew);
            Messages.Message("PhobosSea_CrewLanded".Translate(crew.people.Named("COUNT"), crew.shipName.Named("SHIP"), town!.LabelCap.Named("PLACE"),
                side.Name.Named("FACTION"), goodwill.Named("GOODWILL")).Resolve(), new LookTargets(town), MessageTypeDefOf.PositiveEvent);
            if (Seen.Wants("sea.rescue", null, "landed")) Seen.Note("sea.rescue", null, crew.shipName + ": " + crew.people + " landed at " + town.Label, "landed",
                new[] { new KeyValuePair<string, double>("people", crew.people), new KeyValuePair<string, double>("goodwill", goodwill) });
        }
    }

    /// <summary>Where a convoy carrying them was last seen: at sea, so on the surface.</summary>
    static PlanetTile TileOf(Aboard crew) => crew.lastTile < 0 ? PlanetTile.Invalid : new PlanetTile(crew.lastTile, Find.WorldGrid.Surface);

    public override void FinalizeInit() => SeaDistress.Rebuild();

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref aboard, "PhobosSea_Rescued", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) aboard ??= new List<Aboard>();
    }
}

public partial class WorldObject_PhobosShip
{
    /// <summary>The logbook's lines for trouble at sea (LR46), as saved keys.</summary>
    public const string LogInTrouble = "in trouble", LogMayday = "mayday", LogCrewTakenOff = "crew taken off", LogStoodBy = "stood by", LogTaken = "in tow",
        LogLineParted = "line parted", LogRodeOut = "rode out";

    int trouble, troubleSince = -1, firstHelp = -1, derelictSince = -1, crewOf, standingBy = -1, towedBy = -1, towPawn = -1;
    float hoursAfloat, worstRatio, troubleWaves, troubleLimit;
    bool crewAboard = true, offLane, passedNear, stoodByOnce;

    /// <summary>Which trouble she is in now (LR46).</summary>
    public SeaTrouble Trouble => (SeaTrouble)trouble;

    /// <summary>Whether she is in trouble at sea: held where she is, or drifting with nobody aboard.</summary>
    public bool InTrouble => trouble != (int)SeaTrouble.None;

    /// <summary>In trouble with her crew taken off: nobody aboard.</summary>
    public bool Abandoned => InTrouble && !crewAboard;

    /// <summary>The hours she has left afloat while sinking.</summary>
    public float HoursAfloat => hoursAfloat;

    /// <summary>The caravan towing her, by ID, or -1.</summary>
    public int TowingCaravan => towedBy;

    /// <summary>Whether this caravan is towing her, or standing by her.</summary>
    public bool TowedBy(Caravan caravan) => towedBy == caravan.ID;

    public bool StoodByBy(Caravan caravan) => standingBy == caravan.ID;

    /// <summary>The sea where she is now against her limit; null in port or where no water lies beside her.</summary>
    public (double Waves, double Limit)? SeaNow()
    {
        if (calling || !Tile.Valid || Find.WorldGrid[Tile] is not { WaterCovered: true } || TileSea.Now(Tile) is not { } sea) return null;
        return (sea.Waves, WaveLimit);
    }

    /// <summary>Whether she could be in trouble now: at sea, not already in it, not calling, and the sea where she is above her limit.</summary>
    public bool CouldBeInTrouble => !Destroyed && !InTrouble && !calling && SeaNow() is { } sea && SeaDistressRule.Trouble(sea.Waves, sea.Limit) != SeaTrouble.None;

    /// <summary>
    /// The storyteller chose trouble for her, and the sea agreed (LR46): she stops where she is and calls for help, Pan-Pan or Mayday by the sea.
    /// False, and nothing changes, where the sea is within her limit after all.
    /// </summary>
    public bool BeginTrouble(int crew)
    {
        if (!CouldBeInTrouble || SeaNow() is not { } sea) return false;
        SeaTrouble kind = SeaDistressRule.Trouble(sea.Waves, sea.Limit);
        trouble = (int)kind;
        troubleSince = Find.TickManager.TicksGame;
        (troubleWaves, troubleLimit) = ((float)sea.Waves, (float)sea.Limit);
        worstRatio = (float)(sea.Waves / sea.Limit);
        hoursAfloat = (float)SeaDistressRule.HoursAfloat(sea.Waves, sea.Limit);
        crewOf = Math.Max(1, crew);
        crewAboard = true;
        weatherbound = false;
        nextSeaLook = Find.TickManager.TicksGame + SeaDistressRule.LookHours * GenDate.TicksPerHour;
        Log(kind == SeaTrouble.Mayday ? LogMayday : LogInTrouble, WorldPlaces.Describe(Tile));
        if (Seen.Wants("sea.distress", null, kind == SeaTrouble.Mayday ? "mayday" : "pan-pan"))
            Seen.Note("sea.distress", null, shipName + ": " + sea.Waves.ToString("0.0") + " m of " + sea.Limit.ToString("0.0"), kind == SeaTrouble.Mayday ? "mayday" : "pan-pan",
                new[] { new KeyValuePair<string, double>("waves", sea.Waves), new KeyValuePair<string, double>("limit", sea.Limit), new KeyValuePair<string, double>("hours", hoursAfloat) });
        return true;
    }

    /// <summary>Why this caravan cannot help her now, or null.</summary>
    public string? WhyNoHelp(Caravan caravan)
    {
        if (caravan.pather.Moving) return "PhobosRoad_PartyMoving".Translate().Resolve();
        if (SeaDistress.ConvoyLimit?.Invoke(caravan) is not { } limit) return "PhobosSea_HelpNoBoat".Translate().Resolve();
        if (TileSea.Now(caravan.Tile) is { } sea && sea.Waves > limit)
            return "PhobosSea_HelpTooRough".Translate(sea.Waves.ToString("0.0").Named("WAVES"), limit.ToString("0.#").Named("LIMIT")).Resolve();
        return null;
    }

    void Helped(Caravan caravan)
    {
        if (firstHelp < 0) firstHelp = Find.TickManager.TicksGame;
    }

    /// <summary>Her crew come aboard the convoy, to be landed (<see cref="GameComponent_PhobosSeaRescues"/>); she is left with nobody aboard.</summary>
    public void TakeOffCrew(Caravan caravan)
    {
        if (!InTrouble || !crewAboard || WhyNoHelp(caravan) != null || Faction == null) return;
        Helped(caravan);
        crewAboard = false;
        derelictSince = Find.TickManager.TicksGame;
        if (standingBy >= 0) standingBy = -1;
        GameComponent_PhobosSeaRescues.Current?.Add(caravan, Faction, crewOf, shipName);
        Log(LogCrewTakenOff, caravan.LabelCap);
        Say("PhobosSea_CrewTakenOff".Translate(caravan.LabelCap.Named("CARAVAN"), crewOf.Named("COUNT"), shipName.Named("SHIP")).Resolve(), caravan, SeaDistress.ToldCrewTakenOff,
            MessageTypeDefOf.PositiveEvent, "crew", crewOf);
    }

    /// <summary>The convoy stays beside her: if she founders, her crew come aboard; if the sea eases, she goes on, and her side is glad of it.</summary>
    public void StandBy(Caravan caravan, bool on)
    {
        if (!InTrouble || !crewAboard) return;
        if (!on)
        {
            if (standingBy == caravan.ID) standingBy = -1;
            return;
        }
        if (WhyNoHelp(caravan) != null) return;
        Helped(caravan);
        standingBy = caravan.ID;
        if (!stoodByOnce) Log(LogStoodBy, caravan.LabelCap);
        stoodByOnce = true;
        Say("PhobosSea_StandingBy".Translate(caravan.LabelCap.Named("CARAVAN"), shipName.Named("SHIP")).Resolve(), caravan, SeaDistress.ToldStoodBy,
            MessageTypeDefOf.NeutralEvent, "stand by", 0);
    }

    /// <summary>The convoy takes her in tow (WB13): she goes where it goes, at <see cref="SeaTowRule.SpeedShare"/> of its pace, until it brings her into a
    /// port or the colony, or the line parts.</summary>
    public void TakeInTow(Caravan caravan, bool on)
    {
        if (!InTrouble) return;
        if (!on)
        {
            if (towedBy == caravan.ID) CastOff();
            return;
        }
        if (WhyNoHelp(caravan) != null) return;
        Helped(caravan);
        towedBy = caravan.ID;
        offLane = true;
        standingBy = -1;
        SeaDistress.Towing(caravan.ID, true);
        Log(LogTaken, caravan.LabelCap);
        Say("PhobosSea_InTow".Translate(caravan.LabelCap.Named("CARAVAN"), shipName.Named("SHIP")).Resolve(), caravan, SeaDistress.ToldTaken,
            MessageTypeDefOf.NeutralEvent, "tow", 0);
    }

    void CastOff()
    {
        if (towedBy >= 0) SeaDistress.Towing(towedBy, false);
        towedBy = -1;
    }

    /// <summary>In tow, she is where the convoy is; a convoy gone into the colony's map has brought her in there.</summary>
    void FollowTow()
    {
        if (towedBy < 0) return;
        if (SeaDistress.CaravanById(towedBy) is { } caravan)
        {
            if (caravan.Tile != Tile) Tile = caravan.Tile;
            towPawn = SeaDistress.PawnOf(caravan);
            return;
        }
        // The convoy is gone: into the colony's map where its people now are (she still lay a tile behind it, so her own tile never told), or where
        // she lies at a home's tile; else lost, and she drifts again where she was.
        if (SeaDistress.HomeEntered(towPawn) is { HasMap: true } entered) BroughtIn(entered, null, entered.Map);
        else if (Find.WorldObjects.SettlementAt(Tile) is { Faction.IsPlayer: true, HasMap: true } home) BroughtIn(home, null, home.Map);
        else CastOff();
    }

    public override Vector3 DrawPos => offLane ? Find.WorldGrid.GetTileCenter(Tile) : base.DrawPos;

    /// <summary>A look every <see cref="SeaDistressRule.LookHours"/> while she is in trouble: the sea, her hours afloat, the tow, and who was near.</summary>
    void LookInTrouble()
    {
        int now = Find.TickManager.TicksGame;
        double limit = WaveLimit;
        double waves = TileSea.Now(Tile) is { } sea ? sea.Waves : 0;
        (troubleWaves, troubleLimit) = ((float)waves, (float)limit);
        if (limit > 0) worstRatio = Mathf.Max(worstRatio, (float)(waves / limit));
        Caravan? tug = SeaDistress.CaravanById(towedBy);
        if (tug != null)
        {
            if (SeaDistress.PortAt(tug.Tile) is { } port)
            {
                BroughtIn(port, tug, null);
                return;
            }
            double towing = SeaDistress.ConvoyLimit?.Invoke(tug) ?? limit;
            if (TileSea.Now(tug.Tile) is { } there && SeaTowRule.Parts(there.Waves, limit, towing))
            {
                CastOff();
                Log(LogLineParted, WorldPlaces.Describe(Tile));
                Say("PhobosSea_LineParted".Translate(shipName.Named("SHIP"), tug.LabelCap.Named("CARAVAN"), there.Waves.ToString("0.0").Named("WAVES"),
                    SeaTowRule.Limit(limit, towing).ToString("0.#").Named("LIMIT")).Resolve(), this, SeaDistress.ToldLineParted, MessageTypeDefOf.NegativeEvent, "parted", 0);
            }
        }
        if (standingBy >= 0 && (SeaDistress.CaravanById(standingBy) is not { } guard || guard.Tile != Tile)) standingBy = -1;
        if (firstHelp < 0 && !passedNear) passedNear = AbleConvoyNear();
        SeaTrouble kind = SeaDistressRule.Trouble(waves, limit);
        if (!crewAboard)
        {
            // Nobody aboard: she founders in a Mayday's sea when her hours run out, in tow or not, or after her days adrift untowed.
            hoursAfloat = (float)SeaDistressRule.HoursLeftAfter(hoursAfloat, SeaDistressRule.LookHours, waves, limit);
            if (kind == SeaTrouble.Mayday && hoursAfloat <= 0 || towedBy < 0 && now - derelictSince > SeaDistressRule.DerelictDays * GenDate.TicksPerDay) Founder();
            return;
        }
        if (kind == SeaTrouble.None)
        {
            RodeOut();
            return;
        }
        if (kind == SeaTrouble.Mayday && trouble != (int)SeaTrouble.Mayday)
        {
            trouble = (int)SeaTrouble.Mayday;
            hoursAfloat = Mathf.Min(hoursAfloat, (float)SeaDistressRule.HoursAfloat(waves, limit));
            Log(LogMayday, WorldPlaces.Describe(Tile));
            SeaDistress.Told?.Invoke(this, SeaDistress.ToldMayday);
        }
        hoursAfloat = (float)SeaDistressRule.HoursLeftAfter(hoursAfloat, SeaDistressRule.LookHours, waves, limit);
        // A tow carries her, but does not keep the water out.
        if (hoursAfloat <= 0) Founder();
    }

    /// <summary>Whether a convoy of the player's boats is within <see cref="SeaDistressRule.NearTiles"/> of her, in a sea it could sail: one that could
    /// have come. Having no boat, or a sea above its own boats' limit, is a reason everyone accepts (WB14).</summary>
    bool AbleConvoyNear()
    {
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (!caravan.IsPlayerControlled || WorldPlaces.TilesApart(caravan.Tile, Tile) > SeaDistressRule.NearTiles) continue;
            if (SeaDistress.ConvoyLimit?.Invoke(caravan) is not { } limit) continue;
            if (TileSea.Now(caravan.Tile) is { } sea && sea.Waves > limit) continue;
            return true;
        }
        return false;
    }

    /// <summary>The sea eased with her crew aboard: she goes on, or, taken off her lane, makes for home by herself. Her side thanks a convoy that stood
    /// by her, and holds it against the colony where one could have come and did not.</summary>
    void RodeOut()
    {
        Faction? side = Faction;
        Caravan? guard = SeaDistress.CaravanById(standingBy);
        trouble = (int)SeaTrouble.None;
        standingBy = -1;
        CastOff();
        Log(LogRodeOut, WorldPlaces.Describe(Tile));
        if (guard != null && side is { defeated: false })
        {
            side.TryAffectGoodwillWith(Faction.OfPlayer, SalvageAwardRule.StoodByGoodwill, canSendMessage: false, canSendHostilityLetter: false, SeaTravellerDefOf.PhobosSea_StoodBy);
            Say("PhobosSea_StoodByThanks".Translate(shipName.Named("SHIP"), guard.LabelCap.Named("CARAVAN"), side.Name.Named("FACTION"),
                SalvageAwardRule.StoodByGoodwill.Named("GOODWILL")).Resolve(), this, SeaDistress.ToldRodeOut, MessageTypeDefOf.PositiveEvent, "stood by", SalvageAwardRule.StoodByGoodwill);
        }
        else
        {
            SeaDistress.Told?.Invoke(this, SeaDistress.ToldRodeOut);
            Blame(side);
        }
        if (offLane && !Destroyed) Destroy();
    }

    /// <summary>A convoy could have come and none did, and her people lived to say so: her side thinks less of the colony.</summary>
    void Blame(Faction? side)
    {
        if (firstHelp >= 0 || !passedNear || side is not { defeated: false } || side.HostileTo(Faction.OfPlayer)) return;
        side.TryAffectGoodwillWith(Faction.OfPlayer, -SalvageAwardRule.PassedByGoodwill, canSendMessage: false, canSendHostilityLetter: true, SeaTravellerDefOf.PhobosSea_PassedBy);
        Say("PhobosSea_PassedBy".Translate(shipName.Named("SHIP"), side.Name.Named("FACTION"), SalvageAwardRule.PassedByGoodwill.Named("GOODWILL")).Resolve(), this,
            SeaDistress.ToldPassedBy, MessageTypeDefOf.NegativeEvent, "passed by", SalvageAwardRule.PassedByGoodwill);
    }

    /// <summary>She goes down. A convoy standing by or towing her takes her crew off first; otherwise, with her crew aboard, they are lost with her.</summary>
    void Founder()
    {
        Faction? side = Faction;
        if (crewAboard && (SeaDistress.CaravanById(standingBy) ?? SeaDistress.CaravanById(towedBy)) is { } guard && side != null)
        {
            GameComponent_PhobosSeaRescues.Current?.Add(guard, side, crewOf, shipName);
            crewAboard = false;
            Say("PhobosSea_FounderedSaved".Translate(shipName.Named("SHIP"), guard.LabelCap.Named("CARAVAN"), crewOf.Named("COUNT")).Resolve(), guard,
                SeaDistress.ToldFoundered, MessageTypeDefOf.NeutralEvent, "foundered, saved", crewOf);
        }
        else if (crewAboard)
            Say("PhobosSea_FounderedLost".Translate(shipName.Named("SHIP"), crewOf.Named("COUNT")).Resolve(), this, SeaDistress.ToldLost,
                MessageTypeDefOf.NegativeEvent, "lost with all hands", crewOf);
        else Say("PhobosSea_FounderedEmpty".Translate(shipName.Named("SHIP")).Resolve(), this, SeaDistress.ToldFoundered, MessageTypeDefOf.NeutralEvent, "foundered, empty", 0);
        SeaDistress.Foundered?.Invoke(this);
        CastOff();
        if (!Destroyed) Destroy();
    }

    /// <summary>
    /// A convoy brought her in (WB14): her side pays the salvage award on what was saved, her hull and her hold, in silver to the convoy (or onto the
    /// colony's map). She is laid up there for her repairs, and leaves the traffic. No useful result, no pay: a ship that sank paid nothing.
    /// </summary>
    void BroughtIn(Settlement port, Caravan? caravan, Map? map)
    {
        Faction? side = Faction;
        double hull = SeaDistress.HullValue?.Invoke(side) ?? SeaDistress.FallbackHullValue;
        double hold = Trader.GetDirectlyHeldThings().Sum(static t => t.MarketValue * t.stackCount);
        double hours = firstHelp < 0 || troubleSince < 0 ? double.MaxValue : (firstHelp - troubleSince) / (double)GenDate.TicksPerHour;
        double share = SalvageAwardRule.Share(worstRatio, hours);
        int award = side is { defeated: false } && !side.HostileTo(Faction.OfPlayer) ? SalvageAwardRule.Award(hull + hold, share) : 0;
        SeaDistress.Pay(award, caravan, map);
        if (crewAboard && side != null && caravan != null) GameComponent_PhobosSeaRescues.Current?.Add(caravan, side, crewOf, shipName);
        else if (crewAboard && side is { defeated: false } && map != null)
            side.TryAffectGoodwillWith(Faction.OfPlayer, SalvageAwardRule.RescueGoodwill(crewOf), canSendMessage: false, canSendHostilityLetter: false, SeaTravellerDefOf.PhobosSea_SavedCrew);
        crewAboard = false;
        string text = award > 0
            ? "PhobosSea_BroughtIn".Translate(shipName.Named("SHIP"), port.LabelCap.Named("PLACE"), (side?.Name ?? "").Named("FACTION"), award.Named("SILVER"),
                ((float)share).ToStringPercent().Named("SHARE"), ((int)(hull + hold)).Named("SAVED")).Resolve()
            : "PhobosSea_BroughtInUnpaid".Translate(shipName.Named("SHIP"), port.LabelCap.Named("PLACE")).Resolve();
        Say(text, port, SeaDistress.ToldBroughtIn, MessageTypeDefOf.PositiveEvent, "brought in", award);
        CastOff();
        trouble = (int)SeaTrouble.None;
        if (!Destroyed) Destroy();
    }

    /// <summary>The game's message, the radio's line, and a seen-in-play note with one figure.</summary>
    void Say(string text, GlobalTargetInfo target, string told, MessageTypeDef type, string variant, double figure)
    {
        Messages.Message(text, new LookTargets(target), type);
        SeaDistress.Told?.Invoke(this, told);
        if (Seen.Wants("sea.rescue", null, variant))
            Seen.Note("sea.rescue", null, shipName + ": " + variant, variant, new[] { new KeyValuePair<string, double>("figure", figure) });
    }

    /// <summary>Her panel while in trouble.</summary>
    string TroubleText()
    {
        NamedArgument waves = troubleWaves.ToString("0.0").Named("WAVES"), limit = troubleLimit.ToString("0.0").Named("LIMIT");
        string text = !crewAboard ? "PhobosSea_ShipAbandoned".Translate(waves, limit).Resolve()
            : Trouble == SeaTrouble.Mayday ? "PhobosSea_ShipMayday".Translate(crewOf.Named("COUNT"), waves, limit,
                ((int)(hoursAfloat * GenDate.TicksPerHour)).ToStringTicksToPeriod().Named("LEFT")).Resolve()
            : "PhobosSea_ShipPanPan".Translate(crewOf.Named("COUNT"), waves, limit).Resolve();
        if (SeaDistress.CaravanById(towedBy) is { } tug) text += "\n" + "PhobosSea_ShipTowed".Translate(tug.LabelCap.Named("CARAVAN")).Resolve();
        else if (SeaDistress.CaravanById(standingBy) is { } guard) text += "\n" + "PhobosSea_ShipGuarded".Translate(guard.LabelCap.Named("CARAVAN")).Resolve();
        return text;
    }

    void ExposeTrouble()
    {
        Scribe_Values.Look(ref trouble, "PhobosSea_Trouble");
        Scribe_Values.Look(ref troubleSince, "PhobosSea_TroubleSince", -1);
        Scribe_Values.Look(ref firstHelp, "PhobosSea_FirstHelp", -1);
        Scribe_Values.Look(ref derelictSince, "PhobosSea_DerelictSince", -1);
        Scribe_Values.Look(ref crewOf, "PhobosSea_Crew");
        Scribe_Values.Look(ref standingBy, "PhobosSea_StandingBy", -1);
        Scribe_Values.Look(ref towedBy, "PhobosSea_TowedBy", -1);
        Scribe_Values.Look(ref towPawn, "PhobosSea_TowPawn", -1);
        Scribe_Values.Look(ref hoursAfloat, "PhobosSea_HoursAfloat");
        Scribe_Values.Look(ref worstRatio, "PhobosSea_WorstRatio");
        Scribe_Values.Look(ref troubleWaves, "PhobosSea_TroubleWaves");
        Scribe_Values.Look(ref troubleLimit, "PhobosSea_TroubleLimit");
        Scribe_Values.Look(ref crewAboard, "PhobosSea_CrewAboard", true);
        Scribe_Values.Look(ref offLane, "PhobosSea_OffLane");
        Scribe_Values.Look(ref passedNear, "PhobosSea_PassedNear");
        Scribe_Values.Look(ref stoodByOnce, "PhobosSea_StoodByOnce");
    }
}
