using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Sea lanes between ports (Framework 0.612.0; docs/development/living-region.md, LR40): a search over water tiles from one port's water to the
/// other's, open sea cheaper than the shore and the shallows (<see cref="SeaLaneRule"/>), so a lane keeps to open water and comes in at the port.
/// Worked out once for each pair of ports and kept for the session, as <see cref="RoadRoutes"/> keeps a way by road; never saved (derived state).
/// A pair with no lane, or one longer than <see cref="SeaLaneRule.MostWaterTiles"/>, has no coaster.
/// <para>Cost: one search when a pair is first asked for, of at most <see cref="SeaLaneRule.MostLooked"/> water tiles looked at; nothing after.</para>
/// </summary>
public static class SeaLanes
{
    static readonly Dictionary<(int, int), List<PlanetTile>?> kept = new();
    static World? keptFor;

    /// <summary>The lane from one port to another: the port's own tile, the water between, and the other port's tile; null where there is none.</summary>
    public static List<PlanetTile>? Between(Settlement from, Settlement to)
    {
        if (from == to || !WorldPlaces.SameLayer(from.Tile, to.Tile)) return null;
        if (keptFor != Find.World)
        {
            kept.Clear();
            keptFor = Find.World;
        }
        var key = (from.ID, to.ID);
        if (kept.TryGetValue(key, out List<PlanetTile>? lane)) return lane;
        return kept[key] = Search(from.Tile, to.Tile);
    }

    static List<PlanetTile>? Search(PlanetTile fromPort, PlanetTile toPort)
    {
        PlanetTile start = TileSea.WaterFor(fromPort), end = TileSea.WaterFor(toPort);
        if (!start.Valid || !end.Valid) return null;
        PlanetLayer layer = start.Layer;
        WorldGrid grid = Find.WorldGrid;
        var beside = new List<PlanetTile>();
        bool Water(int id) => grid[new PlanetTile(id, layer)] is { WaterCovered: true };
        IEnumerable<int> Beside(int id)
        {
            layer.GetTileNeighbors(new PlanetTile(id, layer), beside);
            return beside.Select(static tile => tile.tileId).Where(Water).ToArray();
        }
        double Enter(int id)
        {
            var tile = new PlanetTile(id, layer);
            layer.GetTileNeighbors(tile, beside);
            int land = beside.Count(next => grid[next] is { WaterCovered: false });
            return SeaLaneRule.EnterCost(land, -(grid[tile]?.elevation ?? 0f));
        }
        // Every step costs at least 1, so the straight distance never overestimates.
        List<int>? water = TileRouteRule.Find(start.tileId, end.tileId, Beside, Enter, id => 0.9 * WorldPlaces.TilesApart(new PlanetTile(id, layer), end), SeaLaneRule.MostLooked);
        if (water == null || !SeaLaneRule.Sailable(water.Count)) return null;
        var lane = new List<PlanetTile>(water.Count + 2);
        if (fromPort != start) lane.Add(fromPort);
        lane.AddRange(water.Select(id => new PlanetTile(id, layer)));
        if (toPort != end) lane.Add(toPort);
        return lane;
    }
}

/// <summary>Ships at sea between ports (Framework 0.612.0; LR39): what a mod that sends them is told of them.</summary>
public static class SeaTravellers
{
    /// <summary>Told when a ship reaches the port at the end of her lane, after <see cref="SeaTrade.Arrived"/> and before she leaves the map; one that
    /// turned back (<see cref="WorldObject_PhobosShip.Homeward"/>) is home again, and raised nothing.</summary>
    public static Action<WorldObject_PhobosShip>? Arrived { get; set; }

    /// <summary>Told when the sea changes a ship's plans (Framework 0.614.0, LR42): one of the ship's <c>Log*</c> keys (weatherbound, sailed,
    /// turned back, ran on).</summary>
    public static Action<WorldObject_PhobosShip, string>? Weathered { get; set; }

    /// <summary>The highest waves a ship of this side is made for, in metres, from its typical boat (set by the vehicles' assembly); null, or a
    /// null answer, takes <see cref="SeaVoyageRule.FallbackLimitMetres"/>.</summary>
    public static Func<Faction?, double?>? WaveLimit { get; set; }

    /// <summary>LR52: how many hours ahead the sea forecast she heard in port reads, or 0 for none (set by the radio's coast stations). Without
    /// it she sees only <see cref="SeaVoyageRule.OwnLookHours"/>.</summary>
    public static Func<WorldObject_PhobosShip, int>? ForecastHours { get; set; }

    /// <summary>LR52: how far ahead a home's harbour boards read the sea now, in hours, the best of them; 0 for a map with none (set by the
    /// vehicles' assembly, whose boards they are). A coast station sends that forecast.</summary>
    public static Func<Map, int>? BoardHours { get; set; }

    /// <summary>Puts a ship on the world map in her home port, named, at the start of her lane; null where the lane is too short or the Def is no ship's.</summary>
    public static WorldObject_PhobosShip? Send(WorldObjectDef def, Faction faction, Settlement from, Settlement to, List<PlanetTile> lane, float tilesPerDay, string reason)
    {
        if (!typeof(WorldObject_PhobosShip).IsAssignableFrom(def.worldObjectClass)) return null;
        if (RoadTravellers.Put(def, faction, from, to, lane, tilesPerDay, reason) is not WorldObject_PhobosShip ship) return null;
        ship.Named(SeaTravellerDefOf.PhobosSea_ShipNames);
        ship.Log(WorldObject_PhobosShip.LogSailed, from.LabelCap);
        // LR42: before she sails, the sea ahead decides whether she waits in port.
        ship.LookAtSea();
        RoadTravellers.SetOut?.Invoke(ship);
        return ship;
    }
}

/// <summary>A line of a ship's logbook: when, what (a saved key), and where.</summary>
public sealed class ShipLogLine : IExposable
{
    public int tick;
    public string what = "", place = "";

    public void ExposeData()
    {
        Scribe_Values.Look(ref tick, "PhobosSea_Tick");
        Scribe_Values.Look(ref what, "PhobosSea_What", "");
        Scribe_Values.Look(ref place, "PhobosSea_Place", "");
    }
}

/// <summary>
/// A coaster between two ports (Framework 0.612.0; docs/development/living-region.md, LR39; the owner's card <c>st4-object</c>: a ship class built
/// on the road traveller). She shares the traveller's panel, found-out code and saved form, and adds a ship's own parts: <b>her name</b> and
/// <b>her home port</b> (the town she sailed from), and <b>her logbook</b>. Her way is a sea lane (<see cref="SeaLanes"/>); reaching the far
/// port she raises <see cref="SeaTrade.Arrived"/> between the two towns, so the living economy counts it as trade by sea (LR43). No town vehicle
/// rides with her, and until meeting at sea is built (LR44) a caravan of the player's on her tile can do nothing with her. Since Framework 0.614.0
/// (LR42) the sea decides whether she sails, waits in port or turns back (<see cref="LookAtSea"/>); since 0.650.0 (LR46) she may be in trouble at sea,
/// in the part of her in <c>SeaDistress.cs</c>.
/// <para>Cost: the traveller's own, a few sums every 250 ticks. Saved: her own keys, <c>PhobosSea_*</c>, after the traveller's.</para>
/// </summary>
public partial class WorldObject_PhobosShip : WorldObject_PhobosRoadTraveller
{
    /// <summary>The logbook's kinds of line, as saved keys.</summary>
    public const string LogSailed = "sailed", LogArrived = "arrived", LogWeatherbound = "weatherbound", LogTurnedBack = "turned back", LogCameHome = "came home",
        LogRanOn = "ran on", LogBoarded = "boarded", LogCalled = "called", LogWarned = "warned";

    /// <summary>The longest she may be away calling at a jetty before she goes on by herself (LR45; authored [A]: a stay is a day or so).</summary>
    public const int CallingMostDays = 10;

    /// <summary>The most lines a logbook keeps; the oldest go first (authored [A]: a trip's worth and the last few before it).</summary>
    public const int MostLogLines = 12;

    string shipName = "";
    List<ShipLogLine> logbook = new();
    /// <summary>LR42: waiting in her home port for the sea to go down; turned back for it; when she next reads the sea.</summary>
    bool weatherbound, homeward;
    /// <summary>When her wait in port for the weather began, in ticks; -1 when she is not waiting, or her wait began before Framework 0.673.0.</summary>
    int weatherboundSince = -1;
    /// <summary>LR52: out in a sea above her limit on this voyage, already counted against her port's cargo.</summary>
    bool caughtOut;
    int nextSeaLook;
    /// <summary>LR66: warned by a coast station's weather radar on this voyage (once a voyage); turned back by that warning, and when.
    /// <c>warning</c> is only while she acts on it, never saved.</summary>
    bool warned, warnedBack, warning;
    int warnedBackAt = -1;
    /// <summary>LR44: boarded and emptied, sailing home with nothing; LR45: away calling at a colony's jetty as a boat, since when.</summary>
    bool plundered, calling;
    int callingSince;
    /// <summary>The last reading that was too rough, and her limit there, for her panel and the radio's words.</summary>
    float roughWaves, roughLimit;

    /// <summary>Her name, as painted on her bow.</summary>
    public string ShipName => shipName;

    /// <summary>Her logbook, oldest first.</summary>
    public IReadOnlyList<ShipLogLine> Logbook => logbook;

    /// <summary>Her home port: the town she sailed from.</summary>
    public Settlement? HomePort => from;

    protected override bool TakesVehicle => false;

    protected override bool Holding => weatherbound || calling || InTrouble;

    /// <summary>Not drawn while she is away calling at a jetty (LR45): she is a boat on the colony's map then.</summary>
    public override bool Shown => !calling && base.Shown;

    /// <summary>Boarded and emptied (LR44): she brings her port nothing.</summary>
    public bool Plundered => plundered;

    /// <summary>Away calling at a colony's jetty as a boat (LR45).</summary>
    public bool Calling => calling;

    /// <summary>LR44: boarded from a caravan, her hold taken; she turns for home empty, and her arrival there raises nothing.</summary>
    internal void Boarded(string by)
    {
        plundered = true;
        EndWait();
        Log(LogBoarded, by);
        if (!homeward && Step > 0)
        {
            var back = new List<int>();
            for (int i = Step; i >= 0; i--) back.Add(Way[i]);
            Reroute(back);
        }
        homeward = true;
    }

    /// <summary>LR45: she leaves her lane to call at a colony's jetty, as a boat there; held and hidden here until <see cref="EndCall"/>.</summary>
    public void BeginCall(string colony)
    {
        calling = true;
        callingSince = Find.TickManager.TicksGame;
        Log(LogCalled, colony);
    }

    /// <summary>LR45: her call is over. Sailed away, she goes on along her lane from where she was; lost (her boat taken, sunk or kept), she is gone.</summary>
    public void EndCall(bool lost)
    {
        if (!calling) return;
        calling = false;
        if (lost && !Destroyed) Destroy();
    }

    /// <summary>Waiting in her home port for the sea to go down (LR42).</summary>
    public bool Weatherbound => weatherbound;

    /// <summary>Turned back for the sea, making for her home port (LR42).</summary>
    public bool Homeward => homeward;

    /// <summary>In her home port, not yet sailed (LR52): where she hears a coast station's sea forecast.</summary>
    public bool InPort => Step == 0 && !homeward && !calling;

    /// <summary>The waves that held her or turned her back, and her limit there, in metres; 0 before any did.</summary>
    public (float Waves, float Limit) Rough => (roughWaves, roughLimit);

    /// <summary>The highest waves she was made for, in metres.</summary>
    public double WaveLimit => SeaTravellers.WaveLimit?.Invoke(Faction) ?? SeaVoyageRule.FallbackLimitMetres;

    protected override void TickInterval(int delta)
    {
        if (Find.TickManager.TicksGame >= nextSeaLook) LookAtSea();
        // LR46: in tow she goes where the towing convoy goes.
        if (!Destroyed) FollowTow();
        if (!Destroyed) base.TickInterval(delta);
    }

    /// <summary>
    /// The sea decides (LR42): the worst waves ahead on her lane, read at a few places for the hours left of her trip, against her limit, raised in a
    /// sheltered harbour's own waters. In port she waits; caught out she makes for the nearer port. A turn back is ST3's "stormbound" for
    /// her home port (<see cref="SeaTrade.TurnedBack"/>). Cost: at most <see cref="SeaVoyageRule.MostReadings"/> sea readings, every 6 hours in port
    /// and once a day at sea.
    /// </summary>
    internal void LookAtSea()
    {
        if (InTrouble)
        {
            nextSeaLook = Find.TickManager.TicksGame + SeaDistressRule.LookHours * GenDate.TicksPerHour;
            LookInTrouble();
            return;
        }
        if (calling)
        {
            // A call that was never ended (its run forgotten): after CallingMostDays she goes on by herself.
            nextSeaLook = Find.TickManager.TicksGame + SeaVoyageRule.AtSeaLookHours * GenDate.TicksPerHour;
            if (Find.TickManager.TicksGame - callingSince > CallingMostDays * GenDate.TicksPerDay) EndCall(lost: false);
            return;
        }
        bool inPort = Step == 0 && !homeward;
        nextSeaLook = Find.TickManager.TicksGame + (inPort ? SeaVoyageRule.WaitingLookHours : SeaVoyageRule.AtSeaLookHours) * GenDate.TicksPerHour;
        // Her port gone (razed, or loaded as null once destroyed): she waits for it no longer, or she held there for good, taking a place at sea.
        if (from == null && weatherbound) (weatherbound, weatherboundSince) = (false, -1);
        if (homeward || Way.Count < 2 || from == null) return;
        // LR52: by herself she sees OwnLookHours; a forecast heard in port reads further. Her own look is read first only where a forecast could
        // change her mind, so a wait it caused is told apart from one her own eyes would have called.
        int look = SeaVoyageRule.LookHours(inPort ? SeaTravellers.ForecastHours?.Invoke(this) ?? 0 : 0);
        bool roughOwn = look > SeaVoyageRule.OwnLookHours && !weatherbound && TooRough(SeaVoyageRule.OwnLookHours);
        bool rough = roughOwn || TooRough(look);
        bool held = SeaVoyageRule.ForecastHeld(inPort && look > SeaVoyageRule.OwnLookHours && !weatherbound, roughOwn, rough);
        switch (SeaVoyageRule.Decide(inPort, rough, ShareDone))
        {
            case SeaChoice.Sail when weatherbound:
                EndWait();
                Told(LogSailed, fromName);
                break;
            case SeaChoice.Wait when !weatherbound:
                // A wait costs her port by its hours, told when it ends (EndWait); a turn back costs the trip.
                weatherbound = true;
                weatherboundSince = Find.TickManager.TicksGame;
                Told(LogWeatherbound, fromName);
                if (held)
                {
                    SeaTrade.ForecastHeld?.Invoke(this);
                    if (Seen.Wants("sea.forecast-held", null))
                        Seen.Note("sea.forecast-held", null, shipName + ": held " + look + " h ahead", null, new[]
                        {
                            new KeyValuePair<string, double>("look", look), new KeyValuePair<string, double>("waves", roughWaves), new KeyValuePair<string, double>("limit", roughLimit),
                        });
                }
                break;
            case SeaChoice.TurnBack:
                var back = new List<int>();
                for (int i = Step; i >= 0; i--) back.Add(Way[i]);
                homeward = true;
                Reroute(back);
                Told(LogTurnedBack, fromName);
                // LR66 (the owner's card A, "Cost by hours lost"): turned back by a radar warning, she costs her port by her hours back, told when
                // she is home (ReachedEnd); any other turn back costs the trip.
                if (warning)
                {
                    warnedBack = true;
                    warnedBackAt = Find.TickManager.TicksGame;
                }
                else SeaTrade.TurnedBack?.Invoke(from, Tile, SeaTrade.TooRough);
                break;
            case SeaChoice.PressOn:
                Told(LogRanOn, toName);
                break;
        }
    }

    /// <summary>Her wait in port for the weather is over: her port is told how many hours it lasted (none known for one begun before
    /// Framework 0.673.0).</summary>
    void EndWait()
    {
        if (!weatherbound) return;
        weatherbound = false;
        double hours = weatherboundSince >= 0 ? (double)(Find.TickManager.TicksGame - weatherboundSince) / GenDate.TicksPerHour : 0;
        weatherboundSince = -1;
        if (hours > 0) SeaTrade.HeldInPort?.Invoke(this, hours);
    }

    void Told(string what, string place)
    {
        Log(what, place);
        SeaTravellers.Weathered?.Invoke(this, what);
        if (Seen.Wants("sea.weather", null, what)) Seen.Note("sea.weather", null, shipName + ": " + what + ", " + roughWaves.ToString("0.0") + " m of " + roughLimit.ToString("0.0"), what,
            new[] { new KeyValuePair<string, double>("waves", roughWaves), new KeyValuePair<string, double>("limit", roughLimit) });
    }

    /// <summary>
    /// LR52: whether a forecast reading <paramref name="hours"/> ahead would hold her in port where her own look would sail her: the coast station
    /// asks it of a ship in port before it sends a free gale warning. At most twice <see cref="SeaVoyageRule.MostReadings"/> sea readings; it keeps
    /// her last rough reading as it was.
    /// </summary>
    public bool ForecastWouldHold(int hours)
    {
        if (homeward || calling || InTrouble || Step != 0 || Way.Count < 2 || from == null || SeaVoyageRule.LookHours(hours) <= SeaVoyageRule.OwnLookHours) return false;
        (float waves, float limit) = (roughWaves, roughLimit);
        bool holds = !TooRough(SeaVoyageRule.OwnLookHours) && TooRough(SeaVoyageRule.LookHours(hours));
        (roughWaves, roughLimit) = (waves, limit);
        return holds;
    }

    /// <summary>
    /// LR52: once an hour (the radio's sea traffic asks), whether she is out in a sea above what she was made for. The first time on a voyage her port
    /// loses a share of her cargo (<see cref="SeaTrade.CaughtOut"/>). One sea reading, at her own tile.
    /// </summary>
    public void LookCaughtOut()
    {
        if (caughtOut || Step <= 0 || SeaNow() is not { } sea || sea.Waves <= sea.Limit) return;
        caughtOut = true;
        SeaTrade.CaughtOut?.Invoke(this);
        if (Seen.Wants("sea.caught-out", null))
            Seen.Note("sea.caught-out", null, shipName + ": " + sea.Waves.ToString("0.0") + " m of " + sea.Limit.ToString("0.0"), null, new[]
            {
                new KeyValuePair<string, double>("waves", sea.Waves), new KeyValuePair<string, double>("limit", sea.Limit),
            });
    }

    /// <summary>Whether she has been out in a sea above her limit on this voyage (LR52).</summary>
    public bool CaughtOut => caughtOut;

    /// <summary>Whether a coast station's weather radar has warned her on this voyage (LR66).</summary>
    public bool Warned => warned;

    /// <summary>
    /// LR66: whether a weather radar that sees the tiles <paramref name="inReach"/> finds the sea on her lane ahead within them above her limit in
    /// the next <see cref="SeaVoyageRule.WarningAheadHours"/>: asked once an hour of a ship at sea and outward, not yet warned on this voyage. At
    /// most <see cref="SeaVoyageRule.MostReadings"/> sea readings; her last rough reading is kept as it was unless the radar sees one.
    /// </summary>
    public bool RadarSees(Func<PlanetTile, bool> inReach)
    {
        if (warned || calling || InTrouble || Way.Count < 2 || from == null) return false;
        bool atSeaOutward = Step > 0 && !homeward;
        if (!atSeaOutward) return false;
        (float waves, float limit) = (roughWaves, roughLimit);
        bool sees = TooRough(SeaVoyageRule.WarningAheadHours, inReach);
        if (!sees) (roughWaves, roughLimit) = (waves, limit);
        return SeaVoyageRule.RadarWarns(inPort: false, homeward, sees);
    }

    /// <summary>
    /// LR66: a coast station of <paramref name="station"/> warned her of the sea ahead. She looks now, in place of her next daily look (the owner's
    /// card B, "look first"), and makes for the nearer port: back home before halfway, on past it. What she did, as a logbook key.
    /// </summary>
    public string Warn(string station)
    {
        warned = true;
        Log(LogWarned, station);
        warning = true;
        try
        {
            LookAtSea();
        }
        finally
        {
            warning = false;
        }
        return homeward ? LogTurnedBack : LogRanOn;
    }

    /// <summary>Whether any reading ahead, as far as she can see (<paramref name="lookHours"/>), is above her limit there; the worst such is kept
    /// for the words. With <paramref name="onlyAt"/>, only the readings at tiles it allows (LR66: a radar's reach).</summary>
    bool TooRough(int lookHours, Func<PlanetTile, bool>? onlyAt = null)
    {
        double limit = WaveLimit;
        bool shelteredFrom = from != null && Ports.Sheltered(from), shelteredTo = to != null && Ports.Sheltered(to);
        int hours = SeaVoyageRule.HoursAhead(TicksLeft / (double)GenDate.TicksPerHour, lookHours);
        bool rough = false;
        double worstOver = 0;
        foreach (int index in SeaVoyageRule.Readings(Way.Count, Step))
        {
            var at = new PlanetTile(Way[index], Tile.Layer);
            if (onlyAt != null && !onlyAt(at)) continue;
            if (TileSea.WorstAhead(at, hours, SeaVoyageRule.HoursStep) is not { } sea) continue;
            bool sheltered = (index <= 1 && shelteredFrom) || (index >= Way.Count - 2 && shelteredTo);
            double there = SeaVoyageRule.LimitAt(limit, sheltered);
            if (sea.Waves <= there || sea.Waves - there <= worstOver && rough) continue;
            rough = true;
            worstOver = sea.Waves - there;
            (roughWaves, roughLimit) = ((float)sea.Waves, (float)there);
        }
        return rough;
    }

    internal void Named(RulePackDef? names)
    {
        if (names != null) shipName = NameGenerator.GenerateName(names);
    }

    /// <summary>Writes a line in her logbook: what happened (one of the <c>Log*</c> keys) and where.</summary>
    public void Log(string what, string place)
    {
        logbook.Add(new ShipLogLine { tick = Find.TickManager.TicksGame, what = what, place = place });
        if (logbook.Count > MostLogLines) logbook.RemoveRange(0, logbook.Count - MostLogLines);
    }

    protected override void ReachedEnd()
    {
        if (homeward)
        {
            // LR42: home again; her turning back was raised when she turned, unless a radar warning turned her (LR66): then by her hours back.
            Log(LogCameHome, fromName);
            if (warnedBack && warnedBackAt >= 0)
                SeaTrade.WarnedHome?.Invoke(this, (double)(Find.TickManager.TicksGame - warnedBackAt) / GenDate.TicksPerHour);
            SeaTravellers.Arrived?.Invoke(this);
            return;
        }
        Log(LogArrived, toName);
        // LR49: the silver she says she carried is her hold's, since Framework 0.652.0; one with no figures cannot say (0).
        if (from != null && to != null) SeaTrade.Arrived?.Invoke(from, to, Tile, CargoNow is { Empty: false } hold ? hold.Total : 0);
        SeaTravellers.Arrived?.Invoke(this);
    }

    /// <summary>Meeting her (LR44): trade anywhere, board out on the water.</summary>
    protected override IEnumerable<Gizmo> MeetingGizmos(Caravan caravan) => SeaMeetings.Gizmos(this, caravan);

    public override string Label => shipName.Length == 0 || Faction == null ? base.Label
        : "PhobosSea_ShipLabel".Translate(shipName.Named("NAME"), Faction.Name.Named("FACTION")).Resolve();

    public override string GetInspectString()
    {
        string text = "PhobosSea_ShipPort".Translate(fromName.Named("PORT")).Resolve() + "\n";
        if (InTrouble)
        {
            text += TroubleText();
            if (logbook.Count > 0 && LogText(logbook[logbook.Count - 1]) is { Length: > 0 } lastLine) text += "\n" + "PhobosSea_ShipLastLog".Translate(lastLine.Named("LINE")).Resolve();
            return text;
        }
        NamedArgument waves = roughWaves.ToString("0.0").Named("WAVES"), limit = roughLimit.ToString("0.0").Named("LIMIT");
        if (homeward)
        {
            text += plundered
                ? "PhobosSea_ShipPlundered".Translate(fromName.Named("PORT"), ShareDone.ToStringPercent().Named("DONE"), TicksLeft.ToStringTicksToPeriod().Named("LEFT")).Resolve()
                : "PhobosSea_ShipHomeward".Translate(fromName.Named("PORT"), ShareDone.ToStringPercent().Named("DONE"), TicksLeft.ToStringTicksToPeriod().Named("LEFT"),
                    waves, limit).Resolve();
            if (Panel?.Invoke(this) is { Length: > 0 } more) text += "\n" + more;
        }
        else
        {
            text += base.GetInspectString();
            if (weatherbound) text += "\n" + "PhobosSea_ShipWeatherbound".Translate(fromName.Named("PORT"), waves, limit).Resolve();
            if (CargoText() is { Length: > 0 } hold) text += "\n" + hold;
        }
        if (logbook.Count > 0 && LogText(logbook[logbook.Count - 1]) is { Length: > 0 } last) text += "\n" + "PhobosSea_ShipLastLog".Translate(last.Named("LINE")).Resolve();
        return text;
    }

    /// <summary>A logbook line in words, with how long ago.</summary>
    public static string LogText(ShipLogLine line)
    {
        NamedArgument place = line.place.Named("PLACE"), ago = (Find.TickManager.TicksGame - line.tick).ToStringTicksToPeriod().Named("AGO");
        return line.what switch
        {
            LogSailed => "PhobosSea_LogSailed".Translate(place, ago).Resolve(),
            LogArrived => "PhobosSea_LogArrived".Translate(place, ago).Resolve(),
            LogWeatherbound => "PhobosSea_LogWeatherbound".Translate(place, ago).Resolve(),
            LogTurnedBack => "PhobosSea_LogTurnedBack".Translate(place, ago).Resolve(),
            LogCameHome => "PhobosSea_LogCameHome".Translate(place, ago).Resolve(),
            LogRanOn => "PhobosSea_LogRanOn".Translate(place, ago).Resolve(),
            LogBoarded => "PhobosSea_LogBoarded".Translate(place, ago).Resolve(),
            LogCalled => "PhobosSea_LogCalled".Translate(place, ago).Resolve(),
            LogWarned => "PhobosSea_LogWarned".Translate(place, ago).Resolve(),
            LogInTrouble => "PhobosSea_LogInTrouble".Translate(place, ago).Resolve(),
            LogMayday => "PhobosSea_LogMayday".Translate(place, ago).Resolve(),
            LogCrewTakenOff => "PhobosSea_LogCrewTakenOff".Translate(place, ago).Resolve(),
            LogStoodBy => "PhobosSea_LogStoodBy".Translate(place, ago).Resolve(),
            LogTaken => "PhobosSea_LogTaken".Translate(place, ago).Resolve(),
            LogLineParted => "PhobosSea_LogLineParted".Translate(place, ago).Resolve(),
            LogRodeOut => "PhobosSea_LogRodeOut".Translate(place, ago).Resolve(),
            _ => "",
        };
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref shipName, "PhobosSea_Name", "");
        Scribe_Collections.Look(ref logbook, "PhobosSea_Logbook", LookMode.Deep);
        Scribe_Values.Look(ref weatherbound, "PhobosSea_Weatherbound");
        Scribe_Values.Look(ref weatherboundSince, "PhobosSea_WeatherboundSince", -1);
        Scribe_Values.Look(ref homeward, "PhobosSea_Homeward");
        Scribe_Values.Look(ref caughtOut, "PhobosSea_CaughtOut");
        Scribe_Values.Look(ref nextSeaLook, "PhobosSea_NextSeaLook");
        Scribe_Values.Look(ref warned, "PhobosSea_Warned");
        Scribe_Values.Look(ref warnedBack, "PhobosSea_WarnedBack");
        Scribe_Values.Look(ref warnedBackAt, "PhobosSea_WarnedBackAt", -1);
        Scribe_Values.Look(ref roughWaves, "PhobosSea_RoughWaves");
        Scribe_Values.Look(ref roughLimit, "PhobosSea_RoughLimit");
        Scribe_Values.Look(ref plundered, "PhobosSea_Plundered");
        Scribe_Values.Look(ref calling, "PhobosSea_Calling");
        Scribe_Values.Look(ref callingSince, "PhobosSea_CallingSince");
        ExposeTrouble();
        ExposeCargo();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) logbook ??= new List<ShipLogLine>();
    }
}

[DefOf]
public static class SeaTravellerDefOf
{
    public static RulePackDef PhobosSea_ShipNames = null!;
    public static HistoryEventDef PhobosSea_SavedCrew = null!;
    public static HistoryEventDef PhobosSea_StoodBy = null!;
    public static HistoryEventDef PhobosSea_PassedBy = null!;

    static SeaTravellerDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SeaTravellerDefOf));
}
