using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// An aircraft gliding between places with every engine out (Framework 0.979.0; AM1 in docs/development/airmanship.md), kept as what it does when it
/// arrives, so Vehicle Framework saves it with the flight and its own flying carries it there. It holds where the glide was last pointed from and how
/// high it was there; its height at any moment follows from how far it has come (<see cref="MetresNow"/>), so nothing is counted down.
/// </summary>
public class ArrivalAction_PhobosGlide : VehicleArrivalAction
{
    /// <summary>Where it was last pointed from: its height over the sea, metres, and its place on the globe.</summary>
    internal float fromMetres;
    internal Vector3 fromAt;
    /// <summary>The tile it was over when its last engine stopped: the side it comes in over a map from.</summary>
    internal PlanetTile begunOver = PlanetTile.Invalid;
    /// <summary>How far it glides, metres for each metre down, holes counted; and how far it comes for each metre on this way, which is less only where it comes
    /// down short of its reach because there is nowhere to land.</summary>
    internal float figure, slope;
    /// <summary>How fast it moves over the ground, metres a second.</summary>
    internal float pace;
    internal EngineStop stop;
    /// <summary>Whose air defence knocked its engines out, or null.</summary>
    internal Faction? by;
    internal PlanetTile to = PlanetTile.Invalid;
    internal GlidePlace place;
    /// <summary>Why it cannot land where it comes down, in words; null while it can.</summary>
    internal string? nowhere;
    /// <summary>The fuel it had left as it began for want of any: more than this and its engines have something to burn again.</summary>
    internal float dregs;
    /// <summary>Gliding for want of fuel, it has some again (Framework 0.989.0): its engines may be relit.</summary>
    internal bool fuelBack;

    public ArrivalAction_PhobosGlide()
    {
    }

    public ArrivalAction_PhobosGlide(VehiclePawn vehicle) : base(vehicle)
    {
    }

    /// <summary>The place it is making for.</summary>
    public PlanetTile To => to;

    public GlidePlace Place => place;

    /// <summary>Whether it comes down where it cannot land.</summary>
    public bool Crashes => nowhere != null;

    /// <summary>Whether it glides for want of fuel, and has none yet.</summary>
    public bool OutOfFuel => stop == EngineStop.Dry && !fuelBack;

    public EngineStop Stop => stop;

    public Faction? By => by;

    /// <summary>The tile it was over when its last engine stopped.</summary>
    public PlanetTile BegunOver => begunOver;

    /// <summary>How fast it moves over the ground, metres a second.</summary>
    public float MetresPerSecond => pace;

    /// <summary>How far it glides for each metre down, holes counted.</summary>
    public float Figure => figure;

    /// <summary>Its height over the sea now, metres.</summary>
    public double MetresNow(AerialVehicleInFlight flight) => MetresAt(flight.DrawPos);

    internal double MetresAt(Vector3 at) => GlideRule.HeightAfter(fromMetres, WorldGlide.TilesBetween(fromAt, at), slope);

    public override void Arrived(GlobalTargetInfo target)
    {
        AerialVehicleInFlight flight = AerialVehicle;
        if (nowhere != null) WorldGlide.Crash(flight, this);
        else WorldGlide.Land(flight, vehicle, this);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref fromMetres, "PhobosGlide_FromMetres");
        Scribe_Values.Look(ref fromAt, "PhobosGlide_FromAt");
        Scribe_Values.Look(ref begunOver, "PhobosGlide_BegunOver", PlanetTile.Invalid);
        Scribe_Values.Look(ref figure, "PhobosGlide_Figure");
        Scribe_Values.Look(ref slope, "PhobosGlide_Slope");
        Scribe_Values.Look(ref pace, "PhobosGlide_Pace");
        Scribe_Values.Look(ref stop, "PhobosGlide_Stop");
        Scribe_References.Look(ref by, "PhobosGlide_By");
        Scribe_Values.Look(ref to, "PhobosGlide_To", PlanetTile.Invalid);
        Scribe_Values.Look(ref place, "PhobosGlide_Place");
        Scribe_Values.Look(ref nowhere, "PhobosGlide_Nowhere");
        Scribe_Values.Look(ref dregs, "PhobosGlide_Dregs");
        Scribe_Values.Look(ref fuelBack, "PhobosGlide_FuelBack");
    }
}

/// <summary>
/// The glide between places (Framework 0.979.0; AM1 and AM2 in docs/development/airmanship.md): an aircraft of the player's with every engine out makes for
/// the best place it can reach, the player may send it to another, and it lands there with no engine, over the map where there is one, or on open land that
/// costs it by how rough it is (<see cref="RoughGrounds"/>). An enemy's ground is the last choice (the owner, 29 Dec 2026). With nowhere in reach
/// it comes down where it is and crashes through Vehicle Framework's own crash. It took the place of the landing on the tile beneath (0.360.0), and
/// since 0.979.0 an aircraft whose fuel runs out glides too, as does one whose engines another side's air defence knocked out while it can still be steered.
/// <para>With the player's "Fuel and oil faults stop aircraft engines" off, or the mods only showing figures, none of this happens: Vehicle Framework's own
/// crash on an empty tank stands. Only the player's aircraft: other sides' stand still in their systems off a map.</para>
/// <para>Vehicle Framework's crash is never skipped, since other mods note a crash as it is asked for and would then hold the aircraft still. The glide
/// begins on the last drops of fuel instead, so it is never asked for one. Nor does a crash happen inside a flight's own tick, which Vehicle Framework
/// goes on with afterwards: it waits for the world's (<see cref="CrashDue"/>).</para>
/// <para>Its engines may be relit on the way down (Framework 0.989.0; <see cref="EngineRelights"/>), and it then takes up its journey again where it can
/// (<see cref="HeldJourneys"/>).</para>
/// <para>Cost: a flight with its engines running, two field reads and a comparison a tick; one gliding, a distance on the globe where it will crash.
/// Choosing the place looks at the tiles in reach once, a hundred or two.</para>
/// </summary>
public static class WorldGlide
{
    /// <summary>Whether engines that stop bring an aircraft down gliding: the player's setting, and not figures only.</summary>
    public static bool On => VehicleSystemsMod.Settings.aircraftEngineFaults && !VehicleSystemsMod.Settings.showOnly;

    /// <summary>The glide this flight is on, or null.</summary>
    public static ArrivalAction_PhobosGlide? Of(AerialVehicleInFlight? flight) =>
        flight?.flightPath?.ArrivalAction is ArrivalAction_PhobosGlide glide && flight.Vehicle != null && flight.Flying ? glide : null;

    /// <summary>The glide this aircraft is on between places, or null.</summary>
    public static ArrivalAction_PhobosGlide? Of(VehiclePawn? vehicle) => vehicle?.ParentHolder is AerialVehicleInFlight flight ? Of(flight) : null;

    /// <summary>How many tiles lie between two points of the globe.</summary>
    public static float TilesBetween(Vector3 a, Vector3 b) => WorldPlaces.TilesOfAngle(Vector3.Angle(a, b) * Mathf.Deg2Rad);

    internal static float TilesTo(AerialVehicleInFlight flight, PlanetTile tile) => TilesBetween(flight.DrawPos, Find.WorldGrid.GetTileCenter(tile));

    static PlanetTile Under(AerialVehicleInFlight flight) => FlightPlace.TileUnder(flight) is { Valid: true } under ? under : flight.Tile;

    // ---- What this aircraft glides like ----

    /// <summary>How far it glides for each metre down, holes counted. Its loadout's own figure between places, else its flight's (<c>glideFigure</c>), else a
    /// transport's on wings or a helicopter's on rotors.</summary>
    static double FigureOf(VehiclePawn vehicle) =>
        GlideRule.Figure(Cruise(vehicle) is { } own && !float.IsNaN(own.glideFigure) ? own.glideFigure
            : vehicle.GetComp<CompPhobosFlight>()?.Props.GlideFigure ?? (OnRotors(vehicle) ? GlideRule.RotorFigure : GlideRule.WingFigure),
            vehicle.GetStatValue(VehicleStatDefOf.BodyIntegrity));

    /// <summary>How fast it glides, metres a second, from the same places.</summary>
    static double SpeedOf(VehiclePawn vehicle) =>
        Cruise(vehicle) is { } own && !float.IsNaN(own.glideMetresPerSecond) ? own.glideMetresPerSecond
        : vehicle.GetComp<CompPhobosFlight>()?.Props.GlideMetresPerSecond ?? (OnRotors(vehicle) ? GlideRule.RotorMetresPerSecond : GlideRule.WingMetresPerSecond);

    /// <summary>How often the relight of one gliding is worked on, ticks: a glide passes the last of its height in fewer than the flight's looks are apart.</summary>
    const int RelightTicks = 25;

    /// <summary>Its figures between places, whether or not the player's setting has it cruise by them.</summary>
    static CruiseSpec? Cruise(VehiclePawn vehicle) => AirCombat.Systems(vehicle)?.Props.loadout?.Cruise;

    internal static bool OnRotors(VehiclePawn vehicle) => Cruise(vehicle)?.lift == CruiseLift.Rotor;

    // ---- Every tick, and every look ----

    /// <summary>
    /// Every tick of a flight of the player's: one running dry begins to glide on its last drops, and one gliding keeps them (a leak would drain them, and an
    /// empty tank is a crash). <paramref name="dryBelow"/> is what counts as the last drops, worked out at each look, or not a number before the first.
    /// </summary>
    public static void Tick(AerialVehicleInFlight flight, CompPhobosVehicleSystems comp, ref float dryBelow)
    {
        VehiclePawn vehicle = comp.Vehicle;
        CompFueledTravel? fuel = vehicle.CompFueledTravel;
        if (Of(flight) is { } glide)
        {
            if (fuel != null && fuel.Fuel < (float)GlideRule.UnusableFuel) fuel.Refuel((float)GlideRule.UnusableFuel - fuel.Fuel);
            if (glide.Crashes && AboutToTouch(flight, glide)) due.Add(flight);
            // Framework 0.989.0 (AM7): the way down is the time its engines have to be relit in.
            if (comp.Relights.Any && (Find.TickManager.TicksGame + flight.ID) % RelightTicks == 0 && comp.Relights.Update()) LookAgain(flight, comp, glide);
            return;
        }
        if (fuel == null || !On) return;
        if (float.IsNaN(dryBelow)) dryBelow = LastDropsOf(vehicle, fuel);
        if (fuel.Fuel <= dryBelow) Begin(flight, comp, EngineStop.Dry, null);
    }

    /// <summary>The fuel that would be gone within a few ticks at the rate it burns now.</summary>
    public static float LastDropsOf(VehiclePawn vehicle, CompFueledTravel fuel) =>
        (float)GlideRule.LastDrops(fuel.ConsumptionRatePerTick * (vehicle.CompVehicleLauncher?.FuelConsumptionWorldMultiplier ?? 1f));

    /// <summary>
    /// The flight's look, every 250 ticks: every engine out, it begins to glide; gliding, its place is looked at again. True while it glides, so nothing else
    /// gives it another way.
    /// </summary>
    public static bool Look(AerialVehicleInFlight flight, CompPhobosVehicleSystems comp)
    {
        if (Of(flight) is { } glide)
        {
            LookAgain(flight, comp, glide);
            return true;
        }
        if (!On || comp.Powertrain is not { } train) return false;
        EngineStop stop = EngineStops.All(comp, train);
        if (stop == EngineStop.None) return false;
        Begin(flight, comp, stop, null);
        return true;
    }

    static void LookAgain(AerialVehicleInFlight flight, CompPhobosVehicleSystems comp, ArrivalAction_PhobosGlide glide)
    {
        VehiclePawn vehicle = comp.Vehicle;
        // One that ran dry needs more than the drops it glides on.
        glide.fuelBack = glide.stop == EngineStop.Dry && vehicle.CompFueledTravel?.Fuel > glide.dregs * 2f;
        if (RunsAgain(comp, glide))
        {
            FlyOn(flight, comp, glide);
            return;
        }
        double figure = FigureOf(vehicle);
        bool less = Math.Abs(figure - glide.figure) > 0.01;
        bool spoilt = !glide.Crashes && (GroundRefusal(vehicle, glide.to) != null || glide.place != GlidePlace.Hostile && KindOf(glide.to) == GlidePlace.Hostile);
        if (!less && !spoilt) return;
        PlanetTile was = glide.to;
        From(flight, glide, figure);
        PlanetTile under = Under(flight);
        if (!glide.Crashes && !spoilt && InReach(flight, under, glide, was) == null)
        {
            // Holed, it still gets there, lower.
            Send(flight, vehicle, glide, under);
            return;
        }
        Choose(flight, vehicle, glide, under);
        Send(flight, vehicle, glide, under);
        if (glide.to == was && !glide.Crashes) return;
        Messages.Message((glide.Crashes ? "PhobosGlide_MsgNowhereNow" : "PhobosGlide_MsgElsewhere").Translate(vehicle.LabelShort.Named("VEHICLE"),
            PlaceWords(glide).Named("PLACE")).Resolve(), new GlobalTargetInfo(flight), MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>Whether an engine runs again.</summary>
    static bool RunsAgain(CompPhobosVehicleSystems comp, ArrivalAction_PhobosGlide glide)
    {
        if (comp.Powertrain is not { } train) return glide.fuelBack;
        for (int i = 0; i < train.EngineRoles.Count; i++) if (EngineStops.Why(comp, train, i) == EngineStop.None) return true;
        return false;
    }

    // ---- It begins ----

    static readonly ConditionalWeakTable<AerialVehicleInFlight, StrongBox<int>> begun = new();

    /// <summary>Every engine is out: it makes for the best place it can reach, and the player is told (AM2).</summary>
    public static void Begin(AerialVehicleInFlight flight, CompPhobosVehicleSystems comp, EngineStop stop, Faction? by)
    {
        VehiclePawn vehicle = comp.Vehicle;
        PlanetTile under = Under(flight);
        var glide = new ArrivalAction_PhobosGlide(vehicle) { stop = stop, by = by, begunOver = under, dregs = vehicle.CompFueledTravel?.Fuel ?? 0f };
        // The leg it was flying is read before it is given another.
        double height = TileAir.ElevationMetres(under) + AirCombat.MetresOverGround(vehicle, under);
        glide.fromMetres = (float)height;
        glide.fromAt = flight.DrawPos;
        glide.figure = glide.slope = (float)FigureOf(vehicle);
        LeaveFormation(vehicle);
        // Framework 0.989.0 (AM8): what it was doing is kept, to be taken up again.
        HeldJourneys.Hold(flight);
        Choose(flight, vehicle, glide, under);
        Send(flight, vehicle, glide, under);
        comp.Relights.Update();
        VehicleSystemsMod.Logger.Debug(vehicle.LabelShort + " (" + vehicle.ThingID + ") glides from " + under + " at " + height.ToString("0") + " m, " + stop + ", to " + glide.to
            + (glide.Crashes ? ", where it cannot land" : " (" + glide.place + ")"));
        NoteBegun(flight, vehicle, glide, under);
        VehicleStory.Log(comp, WorldGlideDefOf.PhobosLog_EnginesStopped, subject: CauseWords(glide), tile: under);
        Tell(flight, vehicle, glide, under);
    }

    static void NoteBegun(AerialVehicleInFlight flight, VehiclePawn vehicle, ArrivalAction_PhobosGlide glide, PlanetTile under)
    {
        string how = glide.Crashes ? "nowhere" : glide.place.ToString();
        if (!Seen.Wants("aircraft.glide", vehicle, how)) return;
        Seen.Note("aircraft.glide", vehicle, glide.stop + (glide.by != null ? " by air defence" : "") + ", from " + under + " to " + glide.to, how, new List<KeyValuePair<string, double>>
        {
            new("metres", glide.fromMetres), new("figure", glide.figure), new("reach", GlideRule.ReachTiles(glide.fromMetres, TileAir.ElevationMetres(glide.to), glide.figure)),
            new("tiles", TilesTo(flight, glide.to)), new("speed", vehicle.CompVehicleLauncher.FlightSpeed),
        });
    }

    /// <summary>A letter the first time in a flight, a message after: engines that run again and stop again are not a new story each time.</summary>
    static void Tell(AerialVehicleInFlight flight, VehiclePawn vehicle, ArrivalAction_PhobosGlide glide, PlanetTile under)
    {
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE"), why = CauseWords(glide).Named("WHY");
        // Framework 0.982.0 (AM3): its call for help, and what came of it, in the same letter.
        string? called = AircraftDistress.Mayday(flight, vehicle, new MaydayNews(CauseWords(glide), glide.to, glide.Crashes));
        if (begun.GetOrCreateValue(flight).Value++ > 0)
        {
            string again = "PhobosGlide_MsgAgain".Translate(who, why, WayWords(flight, glide).Named("WHERE")).Resolve();
            Messages.Message(called == null ? again : again + " " + called.Replace("\n\n", " "), new GlobalTargetInfo(flight), MessageTypeDefOf.ThreatBig);
            return;
        }
        double over = Math.Max(0, glide.fromMetres - TileAir.ElevationMetres(under));
        string text = "PhobosGlide_Letter".Translate(who, why, Metres(over).Named("HEIGHT"),
            WorldPlaces.DistanceText((float)GlideRule.ReachTiles(glide.fromMetres, TileAir.ElevationMetres(under), glide.figure)).Named("REACH"),
            LetterWords(flight, vehicle, glide).Named("WHERE")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosGlide_LetterLabel".Translate(who), called == null ? text : text + "\n\n" + called, LetterDefOf.ThreatBig, new GlobalTargetInfo(flight));
    }

    /// <summary>Where it is taking itself, why it goes nowhere better, and what the ground there will cost it.</summary>
    static string LetterWords(AerialVehicleInFlight flight, VehiclePawn vehicle, ArrivalAction_PhobosGlide glide)
    {
        string words = WayWords(flight, glide);
        if (glide.Crashes) return words;
        if (glide.place >= GlidePlace.Harsh) words += " " + "PhobosGlide_NothingBetter".Translate().Resolve();
        return CostWords(vehicle, glide.to) is { } cost ? words + " " + cost : words;
    }

    /// <summary>What the ground there will cost it, or null: over a map of the player's own the landing has its own harm and its own words.</summary>
    public static string? CostWords(VehiclePawn vehicle, PlanetTile tile) => MapToEnter(vehicle, tile) != null ? null : RoughGrounds.CostWords(vehicle, tile);

    // ---- Where to ----

    /// <summary>Gives the glide its place: the best it can reach, or the tile beneath with why it cannot land there.</summary>
    static void Choose(AerialVehicleInFlight flight, VehiclePawn vehicle, ArrivalAction_PhobosGlide glide, PlanetTile under)
    {
        var spots = new List<(PlanetTile Tile, GlideSpot Spot)>();
        foreach (PlanetTile tile in Around(under, MostRings(glide)))
            if (GroundRefusal(vehicle, tile) == null) spots.Add((tile, new GlideSpot(KindOf(tile), TilesTo(flight, tile), RoughGrounds.Of(vehicle, tile))));
        spots.Sort((a, b) => GlideRule.Compare(a.Spot, b.Spot));
        foreach ((PlanetTile tile, GlideSpot spot) in spots)
        {
            if (InReach(flight, under, glide, tile) != null) continue;
            glide.to = tile;
            glide.place = spot.Kind;
            glide.nowhere = null;
            return;
        }
        glide.to = under;
        glide.place = GlidePlace.Open;
        glide.nowhere = GroundRefusal(vehicle, under) ?? "PhobosGlide_CannotReach".Translate().Resolve();
    }

    /// <summary>What a tile is to its crew.</summary>
    internal static GlidePlace KindOf(PlanetTile tile)
    {
        if (PlayersAt(tile)) return GlidePlace.Home;
        if (CargoRefuel.HostileAt(tile) != null) return GlidePlace.Hostile;
        if (Find.WorldObjects.SettlementAt(tile) is { } town && TownTrade.Friendly(town)) return GlidePlace.Friend;
        return Find.WorldGrid[tile].PrimaryBiome is { isExtremeBiome: true } ? GlidePlace.Harsh : GlidePlace.Open;
    }

    /// <summary>Whether a map of the player's own is there.</summary>
    internal static bool PlayersAt(PlanetTile tile)
    {
        foreach (Map map in Find.Maps) if (map.Tile == tile && WorldPlaces.PlayersPlace(map)) return true;
        return false;
    }

    /// <summary>How many rings of tiles round it hold every tile it could reach.</summary>
    static int MostRings(ArrivalAction_PhobosGlide glide) => (int)Math.Ceiling(GlideRule.ReachTiles(glide.fromMetres, 0, glide.figure)) + 1;

    /// <summary>The tiles round the one beneath, that one first, ring by ring; none off the planet's surface.</summary>
    internal static IEnumerable<PlanetTile> Around(PlanetTile under, int rings)
    {
        if (!WorldPlaces.OnSurface(under)) yield break;
        var seen = new HashSet<PlanetTile> { under };
        var ring = new List<PlanetTile> { under };
        var next = new List<PlanetTile>();
        var beside = new List<PlanetTile>();
        for (int step = 0; step <= rings; step++)
        {
            foreach (PlanetTile tile in ring) yield return tile;
            next.Clear();
            foreach (PlanetTile tile in ring)
            {
                Find.WorldGrid.GetTileNeighbors(tile, beside);
                foreach (PlanetTile one in beside) if (seen.Add(one)) next.Add(one);
            }
            (ring, next) = (next, ring);
        }
    }

    /// <summary>Why it could not land at this tile with no engine, whoever holds it, in words, or null. One that flies on our flight comes in over a map of
    /// the player's own, whatever its tile is made of.</summary>
    internal static string? GroundRefusal(VehiclePawn vehicle, PlanetTile tile) =>
        MapToEnter(vehicle, tile) != null && WorldPlaces.OnSurface(tile) ? null : CargoRefuel.NoGroundReason(tile);

    /// <summary>The player's own map it would come down over at this tile, or null: it lands there as a convoy instead.</summary>
    static Map? MapToEnter(VehiclePawn vehicle, PlanetTile tile) =>
        FlightArrival.Flies(vehicle) && CompPhobosFlight.Emergencies && Find.WorldObjects.MapParentAt(tile)?.Map is { } map && WorldPlaces.PlayersPlace(map) ? map : null;

    static readonly List<double> grounds = new();

    /// <summary>Why it cannot glide as far as this tile, in words, or null: it is too far, or ground on the way stands higher than it would be there.</summary>
    static string? InReach(AerialVehicleInFlight flight, PlanetTile under, ArrivalAction_PhobosGlide glide, PlanetTile tile)
    {
        double height = glide.MetresNow(flight), ground = TileAir.ElevationMetres(tile), tiles = TilesTo(flight, tile);
        if (!GlideRule.Reaches(height, ground, glide.figure, tiles))
        {
            return "PhobosGlide_TooFar".Translate(WorldPlaces.DistanceText((float)tiles).Named("DISTANCE"),
                WorldPlaces.DistanceText((float)GlideRule.ReachTiles(height, ground, glide.figure)).Named("REACH")).Resolve();
        }
        if (TileAir.KeptLeg(under, tile) is not { } way) return under == tile ? null : "PhobosGlide_NoWay".Translate().Resolve();
        grounds.Clear();
        foreach (PlanetTile over in way) grounds.Add(TileAir.ElevationMetres(over));
        int blocked = GlideRule.Blocked(height, glide.figure, tiles, grounds);
        return blocked < 0 ? null : "PhobosGlide_HighGround".Translate(Metres(grounds[blocked]).Named("GROUND")).Resolve();
    }

    /// <summary>Takes where it is now as the start of the way still to come.</summary>
    static void From(AerialVehicleInFlight flight, ArrivalAction_PhobosGlide glide, double figure)
    {
        glide.fromMetres = (float)glide.MetresNow(flight);
        glide.fromAt = flight.DrawPos;
        glide.figure = (float)figure;
        glide.slope = (float)figure;
    }

    /// <summary>Sends it to the glide's place: straight there when it can land, or down where it is over as long as its glide would have lasted.</summary>
    static void Send(AerialVehicleInFlight flight, VehiclePawn vehicle, ArrivalAction_PhobosGlide glide, PlanetTile under)
    {
        glide.slope = glide.figure;
        glide.pace = (float)SpeedOf(vehicle);
        if (glide.Crashes)
        {
            double ground = TileAir.ElevationMetres(under), tiles = TilesTo(flight, glide.to);
            glide.slope = (float)GlideRule.FigureTo(glide.fromMetres, ground, tiles);
            glide.pace = (float)GlideRule.Pace(glide.fromMetres, ground, glide.figure, tiles, glide.pace);
        }
        flight.OrderFlyToTiles(new List<FlightNode> { new(glide.to) }, glide);
    }

    // ---- Down ----

    static readonly List<AerialVehicleInFlight> due = new();

    /// <summary>Whether the next tick or two bring it down.</summary>
    static bool AboutToTouch(AerialVehicleInFlight flight, ArrivalAction_PhobosGlide glide) =>
        TilesTo(flight, glide.to) <= 2 * WorldFlightSpeedRule.TilesPerTickPerSpeed * GlideRule.FlightSpeed(glide.pace);

    /// <summary>The crashes this tick brought, once the flights have had theirs. Called from a world component's tick.</summary>
    public static void CrashDue()
    {
        if (due.Count == 0 && lost.Count == 0) return;
        // One of another game's, from a save loaded in between, is no longer in this world.
        foreach (AerialVehicleInFlight flight in due.ToList()) if (Find.WorldObjects.Contains(flight) && Of(flight) is { } glide) Crash(flight, glide);
        due.Clear();
        foreach ((AerialVehicleInFlight flight, string why) in lost.ToList())
            if (Find.WorldObjects.Contains(flight) && flight.Vehicle != null && flight.Flying) flight.InitiateCrashEvent(null, why);
        lost.Clear();
    }

    static readonly List<(AerialVehicleInFlight Flight, string Why)> lost = new();

    /// <summary>It can no longer be flown at all: it crashes where it is before the tick is out.</summary>
    public static void Lose(AerialVehicleInFlight flight, string why)
    {
        if (!Lost(flight)) lost.Add((flight, why));
    }

    /// <summary>Whether it crashes before this tick is out.</summary>
    public static bool Lost(AerialVehicleInFlight flight)
    {
        for (int i = 0; i < lost.Count; i++) if (lost[i].Flight == flight) return true;
        return false;
    }

    /// <summary>It comes down where it cannot land: Vehicle Framework's own crash, with its letter.</summary>
    internal static void Crash(AerialVehicleInFlight flight, ArrivalAction_PhobosGlide glide)
    {
        string why = "PhobosGlide_Crash".Translate(CauseWords(glide).Named("CAUSE"), glide.nowhere.Named("WHY")).Resolve();
        if (Seen.Wants("aircraft.dead-stick", flight.Vehicle, "crash")) Seen.Note("aircraft.dead-stick", flight.Vehicle, glide.nowhere, "crash");
        flight.InitiateCrashEvent(null, why);
    }

    /// <summary>
    /// It lands with no engine: over the edge of the player's own map, still coming down, where it flies on our flight; else as a convoy at the place. Called
    /// as it arrives, the last thing in the flight's tick.
    /// </summary>
    internal static void Land(AerialVehicleInFlight flight, VehiclePawn vehicle, ArrivalAction_PhobosGlide glide)
    {
        PlanetTile at = flight.Tile;
        double metres = glide.MetresAt(Find.WorldGrid.GetTileCenter(at));
        Map? map = MapToEnter(vehicle, at);
        if (map == null)
        {
            flight.SwitchToCaravan();
        }
        else
        {
            flight.ClearAndDestroy();
            if (!FlightArrival.EnterGliding(vehicle, map, glide.begunOver, metres, "PhobosGlide_WhyOverMap".Translate(CauseWords(glide).Named("WHY")).Resolve()))
            {
                map = null;
                CaravanHelper.MakeVehicleCaravan(new Pawn[] { vehicle }, vehicle.Faction, at, addToWorldPawnsIfNotAlready: true);
            }
        }
        double rough = map != null ? 0 : RoughGrounds.Touch(vehicle, at);
        string how = map != null ? "map" : "landing";
        if (Seen.Wants("aircraft.dead-stick", vehicle, how))
        {
            Seen.Note("aircraft.dead-stick", vehicle, glide.place + " " + at, how, new List<KeyValuePair<string, double>>
            {
                new("metresLeft", metres - TileAir.ElevationMetres(at)), new("wasTold", at == glide.to ? 1 : 0),
            });
        }
        if (vehicle.GetComp<CompPhobosVehicleSystems>() is { } comp) VehicleStory.Log(comp, WorldGlideDefOf.PhobosLog_DeadStick, tile: at);
        // Over a map its own letter says where it puts down, and how to send it elsewhere.
        if (map != null) return;
        string landed = "PhobosGlide_MsgLanded".Translate(vehicle.LabelShort.Named("VEHICLE"), WorldPlaces.Describe(at).Named("PLACE")).Resolve();
        string? harm = RoughGrounds.HarmWords(vehicle, at, rough);
        Messages.Message(harm == null ? landed : landed + " " + harm, new GlobalTargetInfo(at), harm == null ? MessageTypeDefOf.NeutralEvent : MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>
    /// An engine runs again while it is still in the air (<see cref="EngineRelights"/>): it takes up its journey where it can (<see cref="HeldJourneys"/>). Else it
    /// flies on to the same place and lands there as any aircraft does, or, where it had nowhere or only an enemy's ground, to the nearest land it could set down on.
    /// </summary>
    static void FlyOn(AerialVehicleInFlight flight, CompPhobosVehicleSystems comp, ArrivalAction_PhobosGlide glide)
    {
        VehiclePawn vehicle = comp.Vehicle;
        PlanetTile under = Under(flight);
        PlanetTile to = !glide.Crashes && glide.place != GlidePlace.Hostile ? glide.to
            : Around(under, MostRingsPowered).FirstOrFallback(tile => GroundRefusal(vehicle, tile) == null && KindOf(tile) != GlidePlace.Hostile, PlanetTile.Invalid);
        if (!to.Valid) to = flight.Tile;
        VehicleStory.Log(comp, WorldGlideDefOf.PhobosLog_EngineRunsAgain, tile: under);
        bool journey = HeldJourneys.TakeUp(flight, comp, to, out PlanetTile end, out string? why);
        if (journey) to = end;
        else flight.OrderFlyToTiles(new List<FlightNode> { new(to) }, LandingAt(vehicle, to));
        if (Seen.Wants("aircraft.glide-ended", vehicle)) Seen.Note("aircraft.glide-ended", vehicle, glide.stop + ", on to " + to);
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE"), place = WorldPlaces.Describe(to).Named("PLACE");
        string runs = (journey ? "PhobosRelight_MsgRunsAgainJourney".Translate(who, place) : "PhobosGlide_MsgRunsAgain".Translate(who, place)).Resolve();
        if (why != null) runs += " " + "PhobosRelight_NoJourney".Translate(why.Named("WHY")).Resolve();
        string? off = AircraftDistress.CalledOff(flight, vehicle);
        Messages.Message(off == null ? runs : runs + " " + off, new GlobalTargetInfo(flight), MessageTypeDefOf.PositiveEvent);
    }

    /// <summary>What an aircraft with its engines running does as it arrives at a place to land there: on the player's own map, on its usual spot; else as a convoy.</summary>
    internal static IArrivalAction LandingAt(VehiclePawn vehicle, PlanetTile to) =>
        Find.WorldObjects.MapParentAt(to) is { HasMap: true } home && WorldPlaces.PlayersPlace(home.Map)
            ? ReturnFlight.Landing(vehicle, home, IntVec3.Invalid, Rot4.North) : new ArrivalAction_LandToCaravan(vehicle);

    /// <summary>How far out land is looked for by one with an engine running, tiles (authored: farther than any sea on the planet is wide is not needed, since it then
    /// goes back to the last place it passed).</summary>
    internal const int MostRingsPowered = 40;

    // ---- The player's say ----

    /// <summary>Why it cannot be sent to this tile, or null.</summary>
    public static string? PointRefusal(AerialVehicleInFlight flight, PlanetTile tile)
    {
        if (Of(flight) is not { } glide) return "PhobosGlide_NotGliding".Translate().Resolve();
        PlanetTile under = Under(flight);
        if (!tile.Valid || !WorldPlaces.SameLayer(under, tile)) return CargoRefuel.NoLandingReason(PlanetTile.Invalid);
        return InReach(flight, under, glide, tile) ?? GroundRefusal(flight.Vehicle, tile);
    }

    /// <summary>The player sends it to another place it can reach; false, saying why, when it cannot go there.</summary>
    public static bool Point(AerialVehicleInFlight flight, PlanetTile tile)
    {
        NamedArgument who = flight.Vehicle.LabelShort.Named("VEHICLE");
        if (PointRefusal(flight, tile) is { } refused)
        {
            Messages.Message("PhobosGlide_RefusePoint".Translate(who, refused.Named("WHY")).Resolve(), MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        ArrivalAction_PhobosGlide glide = Of(flight)!;
        // Framework 0.989.0: the player's word stands, whatever its engines do after it.
        HeldJourneys.Drop(flight);
        From(flight, glide, FigureOf(flight.Vehicle));
        glide.to = tile;
        glide.nowhere = null;
        glide.place = KindOf(tile);
        Send(flight, flight.Vehicle, glide, Under(flight));
        if (Seen.Wants("aircraft.glide-pointed", flight.Vehicle)) Seen.Note("aircraft.glide-pointed", flight.Vehicle, glide.place + " " + tile);
        Messages.Message("PhobosGlide_MsgPointed".Translate(who, WayWords(flight, glide).Named("WHERE")).Resolve(), new GlobalTargetInfo(flight), MessageTypeDefOf.SilentInput,
            historical: false);
        return true;
    }

    // ---- Words ----

    /// <summary>What to know of a place before sending it there: an enemy's ground, or country where little lives; null for neither.</summary>
    public static string? Warning(PlanetTile tile) => KindOf(tile) switch
    {
        GlidePlace.Harsh => "PhobosGlide_WarnHarsh".Translate().Resolve(),
        GlidePlace.Hostile => "PhobosGlide_WarnHostile".Translate(CargoRefuel.HostileAt(tile)!.Faction.Name.Named("FACTION")).Resolve(),
        _ => null,
    };

    static string Metres(double metres) => metres.ToString("N0");

    /// <summary>What stopped its engines, as words that finish "every engine has stopped:".</summary>
    public static string CauseWords(ArrivalAction_PhobosGlide glide)
    {
        if (glide.by != null) return "PhobosGlide_WhyShot".Translate(glide.by.Name.Named("FACTION")).Resolve();
        return glide.stop switch
        {
            EngineStop.Wrecked => "PhobosGlide_WhyWrecked".Translate().Resolve(),
            EngineStop.SideTank => "PhobosGlide_WhySideTanks".Translate().Resolve(),
            EngineStop.Frozen => "PhobosGlide_WhyFrozen".Translate().Resolve(),
            EngineStop.Filter => "PhobosGlide_WhyFilter".Translate().Resolve(),
            EngineStop.Pump => "PhobosGlide_WhyPumps".Translate().Resolve(),
            EngineStop.Dry => "PhobosGlide_WhyDry".Translate().Resolve(),
            EngineStop.Relight => "PhobosRelight_Why".Translate().Resolve(),
            _ => "PhobosGlide_WhySeveral".Translate().Resolve(),
        };
    }

    /// <summary>The place it makes for, by name: "Amber Anchorage", "near Amber Anchorage", "in the tundra".</summary>
    static string PlaceWords(ArrivalAction_PhobosGlide glide) => WorldPlaces.Describe(glide.to);

    /// <summary>Where it is taking itself, how far that is and when it is down.</summary>
    static string WayWords(AerialVehicleInFlight flight, ArrivalAction_PhobosGlide glide)
    {
        float tiles = TilesTo(flight, glide.to);
        NamedArgument place = PlaceWords(glide).Named("PLACE"), distance = WorldPlaces.DistanceText(tiles).Named("DISTANCE"),
            time = TicksLeft(flight, glide).ToStringTicksToPeriod().Named("TIME");
        if (glide.Crashes) return "PhobosGlide_ToNowhere".Translate(glide.nowhere.Named("WHY"), time).Resolve();
        return glide.place switch
        {
            GlidePlace.Home => "PhobosGlide_ToHome".Translate(place, distance, time).Resolve(),
            GlidePlace.Friend => "PhobosGlide_ToFriend".Translate(place, distance, time).Resolve(),
            GlidePlace.Harsh => "PhobosGlide_ToHarsh".Translate(place, distance, time).Resolve(),
            GlidePlace.Hostile when CargoRefuel.HostileAt(glide.to) is { } enemy => "PhobosGlide_ToHostile".Translate(enemy.Faction.Name.Named("FACTION"), place, distance, time).Resolve(),
            _ => "PhobosGlide_ToOpen".Translate(place, distance, time).Resolve(),
        };
    }

    static int TicksLeft(AerialVehicleInFlight flight, ArrivalAction_PhobosGlide glide) =>
        Math.Max(1, (int)Math.Round(GlideRule.TicksFor(TilesTo(flight, glide.to), glide.pace)));

    /// <summary>The lines its inspect text adds while it glides, or null.</summary>
    public static string? Inspect(AerialVehicleInFlight flight)
    {
        if (Of(flight) is not { } glide) return null;
        double over = Math.Max(0, glide.MetresNow(flight) - TileAir.ElevationMetres(Under(flight)));
        return "PhobosGlide_Inspect".Translate(Metres(over).Named("HEIGHT"), WayWords(flight, glide).Named("WHERE")).Resolve();
    }

    // ---- Another mod's formations ----

    static MethodInfo? formationsNow, detach;
    static bool formationsLooked;

    /// <summary>
    /// Takes it out of a formation VTOL Vehicle flies on the world map, which would otherwise go on moving it with the others. By name, as that mod's own
    /// crash does it (its <c>VtolWorldFormations.Current</c> and <c>Detach</c>, read 29 Dec 2026); nothing without the mod.
    /// </summary>
    internal static void LeaveFormation(VehiclePawn vehicle)
    {
        if (!formationsLooked)
        {
            formationsLooked = true;
            formationsNow = AccessTools.PropertyGetter("VTOLVehicle.VtolWorldFormations:Current");
            detach = AccessTools.Method("VTOLVehicle.VtolWorldFormations:Detach");
        }
        if (formationsNow == null || detach == null || !detach.GetParameters()[0].ParameterType.IsInstanceOfType(vehicle)) return;
        try
        {
            if (formationsNow.Invoke(null, null) is { } formations) detach.Invoke(formations, new object[] { vehicle });
        }
        catch (Exception e)
        {
            VehicleSystemsMod.Logger.ErrorOnce("A gliding aircraft could not be taken out of its formation: " + e);
        }
    }
}

[DefOf]
public static class WorldGlideDefOf
{
    public static Phobos.Framework.Persistence.PhobosLogEntryDef PhobosLog_EnginesStopped = null!;
    public static Phobos.Framework.Persistence.PhobosLogEntryDef PhobosLog_DeadStick = null!;
    public static Phobos.Framework.Persistence.PhobosLogEntryDef PhobosLog_EngineRunsAgain = null!;
}
