using System;
using System.Collections.Generic;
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

/// <summary>What an aircraft does in this flight to keep its fuel from freezing (Framework 0.988.0): how low it keeps, whether it is pushed faster, whether it
/// has turned for land, and what the player has been told. Saved with the flight; null on one whose fuel never came near freezing.</summary>
public sealed class ColdFlight : IExposable
{
    /// <summary>What the player is told once for each stretch.</summary>
    [Flags]
    public enum Said
    {
        Nothing = 0,
        Lower = 1,
        Short = 2,
        Holds = 4,
        Back = 8,
        Nowhere = 16,
    }

    float metres = float.NaN;
    bool faster;
    PlanetTile toldFor = PlanetTile.Invalid;
    Said said;
    /// <summary>It has given up its journey for a place to land: never twice in one flight.</summary>
    internal bool turned;
    /// <summary>When it may look for a place to land again, having found none.</summary>
    internal int lookAgainAt;

    /// <summary>The height it keeps down to, metres over the sea; not a number while it flies as high as ever.</summary>
    public double Metres => metres;

    /// <summary>Whether it is pushed past its cruising speed.</summary>
    public bool Faster => faster;

    public bool Acting => !float.IsNaN(metres) || faster;

    internal ColdFlight()
    {
    }

    internal ColdFlight(ColdChoice choice, double usualMetres) => Take(choice, usualMetres);

    internal void Take(ColdChoice choice, double usualMetres)
    {
        metres = choice.Metres < usualMetres - 1 ? (float)choice.Metres : float.NaN;
        faster = choice.Faster;
    }

    internal void Rest()
    {
        metres = float.NaN;
        faster = false;
    }

    /// <summary>Whether this is still to be told on the way to this place, and marks it told.</summary>
    internal bool Tells(PlanetTile onWayTo, Said what)
    {
        if (toldFor != onWayTo)
        {
            toldFor = onWayTo;
            said = Said.Nothing;
        }
        if ((said & what) != 0) return false;
        said |= what;
        return true;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref metres, "PhobosCold_Metres", float.NaN);
        Scribe_Values.Look(ref faster, "PhobosCold_Faster");
        Scribe_Values.Look(ref toldFor, "PhobosCold_ToldFor", PlanetTile.Invalid);
        Scribe_Values.Look(ref said, "PhobosCold_Said");
        Scribe_Values.Look(ref turned, "PhobosCold_Turned");
        Scribe_Values.Look(ref lookAgainAt, "PhobosCold_LookAgainAt");
    }
}

/// <summary>
/// An aircraft of the player's whose fuel is near freezing (Framework 0.988.0; AM5 and AM6 in docs/development/airmanship.md): it goes down to warmer air, then
/// flies faster, and only where neither will do turns for the best place it can land. One that lacks the fuel to fly lower does not, and says so. The destination
/// picker foresees all of it. The sums are <see cref="ColdFuelRule"/>'s; <see cref="CruiseHeight"/> flies the height.
/// <para>Under the player's "Fuel and oil faults stop aircraft engines", since frozen fuel stops nothing without it, and only on a leg flown at a cruising
/// height: anywhere else the fuel meets the ground's own air (<see cref="Input_FuelAir"/>).</para>
/// <para>Cost: a comparison each look (250 ticks) until the fuel is near freezing; then the air over each tile of the next hour's flying, a few heights deep.</para>
/// </summary>
public static class ColdFuel
{
    /// <summary>The most friendly towns weighed as a place to turn for, the nearest first (authored).</summary>
    const int MostTowns = 12;

    /// <summary>How long until a place to land is looked for again where there was none, ticks (authored: an hour).</summary>
    const int LookAgainTicks = GenDate.TicksPerHour;

    /// <summary>Whether crews act on cold fuel: only where frozen fuel stops engines.</summary>
    public static bool On => WorldGlide.On;

    /// <summary>What this flight does for its fuel, or null.</summary>
    public static ColdFlight? Of(AerialVehicleInFlight? flight) => flight?.GetComponent<WorldObjectComp_PhobosFlightSystems>()?.Cold;

    // ---- The way still to fly ----

    /// <summary>One stretch between two places: its tiles in order, and how long it is, in tiles.</summary>
    readonly struct Stretch
    {
        public readonly IReadOnlyList<PlanetTile> Tiles;
        public readonly float Length;

        public Stretch(IReadOnlyList<PlanetTile> tiles, float length)
        {
            Tiles = tiles;
            Length = length;
        }
    }

    /// <summary>The stretches from the tile beneath it to the end of its way; null where one cannot be walked.</summary>
    static List<Stretch>? WayOf(AerialVehicleInFlight flight, PlanetTile under)
    {
        var way = new List<Stretch>();
        PlanetTile from = under;
        Vector3 at = flight.DrawPos;
        foreach (FlightNode node in flight.flightPath.Path)
        {
            Vector3 there = Find.WorldGrid.GetTileCenter(node.Tile);
            // The first starts somewhere new at every look, so it is walked and not kept.
            IReadOnlyList<PlanetTile>? tiles = way.Count == 0 ? Walked(from, node.Tile) : TileAir.KeptLeg(from, node.Tile);
            if (tiles == null) return null;
            way.Add(new Stretch(tiles, WorldGlide.TilesBetween(at, there)));
            from = node.Tile;
            at = there;
        }
        return way.Count == 0 ? null : way;
    }

    static List<PlanetTile>? Walked(PlanetTile from, PlanetTile to)
    {
        var tiles = new List<PlanetTile>();
        return TileAir.WalkLeg(from, to, tiles) ? tiles : null;
    }

    /// <summary>The air at the ground of each tile, and how high it stands.</summary>
    static List<ColdTile> AirOver(IReadOnlyList<PlanetTile> tiles)
    {
        var air = new List<ColdTile>(tiles.Count);
        foreach (PlanetTile tile in tiles) air.Add(new ColdTile(GenTemperature.GetTemperatureAtTile(tile), TileAir.ElevationMetres(tile)));
        return air;
    }

    /// <summary>The tiles an hour it flies at a stretch's own speed.</summary>
    static double TilesAnHour(VehiclePawn vehicle, double speedFactor) =>
        Math.Max(0.01, WorldFlightSpeedRule.TilesPerTickPerSpeed * CruiseHeight.PlainSpeed(vehicle) * speedFactor * WorldFlightSpeedRule.TicksPerHour);

    /// <summary>How this aircraft flies, as far as its fuel's warmth goes; null where the cruising rule or the fuel system does not run for it.</summary>
    static ColdFlyer? Flyer(VehiclePawn vehicle, CompPhobosVehicleSystems comp)
    {
        if (CruiseHeight.Spec(vehicle, out _) is not { } spec || comp.EngineFeeds.FuelFigures is not { } fuel) return null;
        return new ColdFlyer(spec.lift, spec.designMetres, fuel.Mach * CompPhobosFlight.DashSpeedOf(vehicle), spec.FastShare, fuel.FollowPerHour);
    }

    /// <summary>The fuel a way takes flown so, units; not a number where a stretch of it cannot be flown.</summary>
    static double FuelFor(VehiclePawn vehicle, IReadOnlyList<Stretch> way, ColdFlight? cold)
    {
        double units = 0;
        foreach (Stretch stretch in way)
        {
            if (CruiseHeight.LegOver(vehicle, stretch.Tiles, cold) is not { Flyable: true } leg) return double.NaN;
            units += CruiseHeight.PlainFuel(vehicle, stretch.Length) * leg.FuelPerDistance;
        }
        return units;
    }

    /// <summary>The fuel it can burn before it lands, units: the tank's, and what it carries aboard where it may set down and pour it in.</summary>
    static double FuelToBurn(VehiclePawn vehicle, CompPhobosVehicleSystems comp) =>
        (vehicle.CompFueledTravel?.Fuel ?? 0f) + (comp.RefuelFromCargo ? CargoRefuel.CarriedAboard(vehicle) : 0);

    /// <summary>The air the fuel meets over each tile of a way flown so, °C, and the hours each takes.</summary>
    static (List<double> Met, List<double> Hours) Meets(VehiclePawn vehicle, IReadOnlyList<Stretch> way, ColdFlyer flyer, ColdFlight? cold)
    {
        var met = new List<double>();
        var hours = new List<double>();
        foreach (Stretch stretch in way)
        {
            if (CruiseHeight.LegOver(vehicle, stretch.Tiles, cold) is not { } leg) continue;
            double mach = ColdFuelRule.Mach(flyer, leg.HeightMetres, cold is { Faster: true });
            double each = stretch.Length / Math.Max(1, stretch.Tiles.Count) / TilesAnHour(vehicle, leg.SpeedFactor);
            foreach (ColdTile tile in AirOver(stretch.Tiles))
            {
                met.Add(ColdFuelRule.AirMet(tile, leg.HeightMetres, mach));
                hours.Add(each);
            }
        }
        return (met, hours);
    }

    /// <summary>What a way flown so does to the fuel.</summary>
    static ColdForecast Foresee(VehiclePawn vehicle, IReadOnlyList<Stretch> way, ColdFlyer flyer, double fuelCelsius, ColdFlight? cold)
    {
        (List<double> met, List<double> hours) = Meets(vehicle, way, flyer, cold);
        return ColdFuelRule.Forecast(fuelCelsius, met, hours, flyer.FollowPerHour);
    }

    // ---- The look ----

    /// <summary>
    /// The flight's look, every 250 ticks: near freezing, it flies lower or faster if the air ahead asks for it, and back up once the air there is warm again.
    /// True when it ended a hold, after which the flight may be gone.
    /// </summary>
    public static bool Look(AerialVehicleInFlight flight, CompPhobosVehicleSystems comp, ref ColdFlight? cold)
    {
        float fuel = comp.EngineFeeds.FuelCelsius;
        if (!(fuel <= ColdFuelRule.NearFreezingCelsius) && cold is not { Acting: true }) return false;
        VehiclePawn vehicle = comp.Vehicle;
        if (CruiseHeight.Current(vehicle) is not { } flown || flown.Limit is CruiseLimit.Low or CruiseLimit.Refused) return false;
        PlanetTile under = FlightPlace.TileUnder(flight);
        if (!under.Valid || WayOf(flight, under) is not { } way) return false;
        if (!On)
        {
            // The player has switched the faults off: it flies as high as ever.
            if (cold is not { Acting: true }) return false;
            cold.Rest();
            Fly(flight, vehicle, way[0], cold);
            return false;
        }
        if (Flyer(vehicle, comp) is not { } flyer) return false;

        bool holding = HoldStation.Holding(flight);
        double pace = TilesAnHour(vehicle, 1), left = 0, hours = 0;
        var ahead = new List<PlanetTile>();
        foreach (Stretch stretch in way)
        {
            if (hours < ColdFuelRule.LookAheadHours || ahead.Count == 0)
            {
                ahead.AddRange(stretch.Tiles);
                hours += stretch.Length / pace;
            }
            left += stretch.Length / pace;
        }
        if (!holding && left < ColdFuelRule.LeastHoursLeft) return false;
        if (CruiseHeight.LegOver(vehicle, ahead, null) is not { Flyable: true } usual) return false;

        double kept = cold is { Acting: true } && !double.IsNaN(cold.Metres) ? Math.Min(cold.Metres, usual.HeightMetres) : usual.HeightMetres;
        List<ColdTile> air = AirOver(ahead);
        var now = new ColdChoice(Math.Max(kept, usual.FloorMetres), cold is { Faster: true }, double.NaN);
        ColdChoice next = ColdFuelRule.Next(air, flyer, usual.HeightMetres, usual.FloorMetres, now);
        // Holding, it goes round and round, and its fuel turns it for home by itself (HoldStation.Look).
        if (!holding && Costlier(next, now) && !Affords(vehicle, comp, way, usual.HeightMetres, ref next, now, air, flyer))
        {
            TellShort(flight, vehicle, cold ??= new ColdFlight(), fuel);
            return false;
        }

        cold ??= new ColdFlight();
        PlanetTile onWayTo = holding ? HoldStation.Of(flight)!.Centre : flight.flightPath.First.Tile;
        bool changed = Math.Abs(next.Metres - now.Metres) > 1 || next.Faster != now.Faster;
        double before = FuelFor(vehicle, way, cold);
        float met = comp.EngineFeeds.FuelAir;
        cold.Take(next, usual.HeightMetres);
        if (!changed)
        {
            // After a load, or as a new leg begins, the leg is worked out over ground it has passed already.
            if (cold.Acting && CruiseHeight.LegOver(vehicle, way[0].Tiles, cold) is { Flyable: true } asked && Math.Abs(asked.HeightMetres - flown.HeightMetres) > 1)
                CruiseHeight.Refly(flight, vehicle, asked);
        }
        else
        {
            Fly(flight, vehicle, way[0], cold);
        }

        bool holds = true;
        if (!next.Warm)
        {
            if (holding)
            {
                if (next.ColdestCelsius <= ColdFuelRule.StopsCelsius)
                {
                    EndHold(flight, vehicle, fuel);
                    return true;
                }
            }
            else if (Foresee(vehicle, way, flyer, fuel, cold) is { Stops: true } bad)
            {
                holds = false;
                if (Turn(flight, vehicle, comp, flyer, cold, way, bad, fuel, under)) return false;
            }
        }
        if (changed)
        {
            double after = FuelFor(vehicle, way, cold);
            NoteChanged(vehicle, comp, flown.HeightMetres, now, next, fuel, met, More(before, after));
            TellChanged(flight, vehicle, cold, onWayTo, now, next, fuel, More(before, after), holds);
        }
        else if (!next.Warm && holds && cold.Tells(onWayTo, ColdFlight.Said.Holds))
        {
            TellHolds(flight, vehicle, fuel);
        }
        return false;
    }

    /// <summary>How much more fuel the rest of the way now takes, as a share; 0 where it cannot be worked out.</summary>
    static double More(double before, double after) => before > 0 && after > 0 ? after / before - 1 : 0;

    /// <summary>Whether it goes lower or faster.</summary>
    static bool Costlier(ColdChoice next, ColdChoice now) => next.Metres < now.Metres - 1 || (next.Faster && !now.Faster);

    /// <summary>Whether it has the fuel to fly the rest of its way so; without the speed, where that alone is too dear.</summary>
    static bool Affords(VehiclePawn vehicle, CompPhobosVehicleSystems comp, List<Stretch> way, double usualMetres, ref ColdChoice next, ColdChoice now, List<ColdTile> air, ColdFlyer flyer)
    {
        double have = FuelToBurn(vehicle, comp);
        if (Enough(next)) return true;
        if (!next.Faster || now.Faster) return false;
        var slower = new ColdChoice(next.Metres, false, ColdFuelRule.Coldest(air, flyer, next.Metres, false));
        if (Costlier(slower, now) && !Enough(slower)) return false;
        next = slower;
        return true;

        // A way with ground on it that it cannot climb over is short for another reason, which it is told of elsewhere.
        bool Enough(ColdChoice choice) => !(FuelFor(vehicle, way, new ColdFlight(choice, usualMetres)) * ColdFuelRule.FuelMargin > have);
    }

    /// <summary>Flies the leg it is on from here as <paramref name="cold"/> has it.</summary>
    static void Fly(AerialVehicleInFlight flight, VehiclePawn vehicle, Stretch stretch, ColdFlight cold)
    {
        if (CruiseHeight.LegOver(vehicle, stretch.Tiles, cold) is { Flyable: true } leg) CruiseHeight.Refly(flight, vehicle, leg);
    }

    /// <summary>No height it can hold at is warm enough: it leaves its station.</summary>
    static void EndHold(AerialVehicleInFlight flight, VehiclePawn vehicle, float fuel)
    {
        Messages.Message("PhobosColdFuel_MsgHoldEnds".Translate(vehicle.LabelShort.Named("VEHICLE"), Degrees(fuel).Named("TEMPERATURE")).Resolve(), new GlobalTargetInfo(flight),
            MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("aircraft.cold-fuel", vehicle, "hold")) Seen.Note("aircraft.cold-fuel", vehicle, "left its station", "hold", Figures(("fuel", fuel)));
        HoldStation.Of(flight)!.EndHold(flight);
    }

    // ---- Turning for land ----

    /// <summary>A place it could land, and what the way there does to its fuel.</summary>
    readonly struct Refuge
    {
        public readonly PlanetTile Tile;
        public readonly GlidePlace Kind;
        public readonly float Length;
        public readonly bool InTime;
        /// <summary>How the way there is flown, and how high it would be without the cold.</summary>
        public readonly ColdChoice Choice;
        public readonly double UsualMetres;
        public readonly CruiseLeg Leg;

        public Refuge(PlanetTile tile, GlidePlace kind, float length, bool inTime, ColdChoice choice, double usualMetres, CruiseLeg leg)
        {
            Tile = tile;
            Kind = kind;
            Length = length;
            InTime = inTime;
            Choice = choice;
            UsualMetres = usualMetres;
            Leg = leg;
        }

        public (bool, GlidePlace, double) Worth => (InTime, Kind, Length);
    }

    /// <summary>
    /// Its fuel would freeze before it arrives, at any height it can fly: it gives up its journey once in a flight for the best place it can land. True when it
    /// turned; it flies on where no place is nearer than the end of its own way.
    /// </summary>
    static bool Turn(AerialVehicleInFlight flight, VehiclePawn vehicle, CompPhobosVehicleSystems comp, ColdFlyer flyer, ColdFlight cold, List<Stretch> way, ColdForecast ahead,
        float fuel, PlanetTile under)
    {
        int now = Find.TickManager.TicksGame;
        if (cold.turned || now < cold.lookAgainAt) return false;
        float left = 0f;
        foreach (Stretch stretch in way) left += stretch.Length;
        PlanetTile end = flight.flightPath.Last.Tile;
        Refuge? best = null;
        foreach (PlanetTile tile in Refuges(flight, vehicle, under))
        {
            if (tile == end || Weigh(flight, vehicle, comp, flyer, fuel, under, tile) is not { } one) continue;
            if (best is not { } so || ColdFuelRule.Compare(one.Worth, so.Worth) < 0) best = one;
        }
        string hours = Hours(ahead.HoursToStop);
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE"), warmth = Degrees(fuel).Named("TEMPERATURE");
        if (best is not { } to || (!to.InTime && to.Length >= left))
        {
            cold.lookAgainAt = now + LookAgainTicks;
            if (!cold.Tells(flight.flightPath.First.Tile, ColdFlight.Said.Nowhere)) return false;
            Messages.Message("PhobosColdFuel_MsgNowhere".Translate(who, warmth, hours.Named("TIME")).Resolve(), new GlobalTargetInfo(flight), MessageTypeDefOf.ThreatSmall);
            if (Seen.Wants("aircraft.cold-fuel", vehicle, "nowhere"))
                Seen.Note("aircraft.cold-fuel", vehicle, "no place to land sooner", "nowhere", Figures(("fuel", fuel), ("hours", ahead.HoursToStop)));
            return false;
        }
        cold.turned = true;
        cold.Take(to.Choice, to.UsualMetres);
        if (HoldStation.Of(flight) is { Escorting: true }) EscortWatch.Forget(vehicle);
        WorldGlide.LeaveFormation(vehicle);
        flight.OrderFlyToTiles(new List<FlightNode> { new(to.Tile) }, WorldGlide.LandingAt(vehicle, to.Tile));
        CruiseHeight.Refly(flight, vehicle, to.Leg);
        VehicleSystemsMod.Logger.Debug(vehicle.LabelShort + " (" + vehicle.ThingID + ") turns for " + to.Tile + " (" + to.Kind + "), its fuel at " + fuel.ToString("0") + " C");
        VehicleStory.Log(comp, ColdFuelDefOf.PhobosLog_ColdFuelTurned, tile: to.Tile);
        if (Seen.Wants("aircraft.cold-fuel", vehicle, "turned"))
        {
            Seen.Note("aircraft.cold-fuel", vehicle, to.Kind + " " + to.Tile, "turned", Figures(("fuel", fuel), ("tiles", to.Length), ("left", left), ("inTime", to.InTime ? 1 : 0),
                ("metres", to.Leg.HeightMetres)));
        }
        string text = "PhobosColdFuel_Letter".Translate(who, warmth, hours.Named("TIME"), WorldPlaces.Describe(to.Tile).Named("PLACE"),
            WorldPlaces.DistanceText(to.Length).Named("DISTANCE")).Resolve();
        text += "\n\n" + (to.InTime ? "PhobosColdFuel_LetterInTime" : "PhobosColdFuel_LetterTooLate").Translate().Resolve();
        Find.LetterStack.ReceiveLetter("PhobosColdFuel_LetterLabel".Translate(who), text, LetterDefOf.NegativeEvent, new GlobalTargetInfo(flight));
        return true;
    }

    /// <summary>The places worth weighing: every home, the nearest friendly towns, and the nearest open land.</summary>
    static IEnumerable<PlanetTile> Refuges(AerialVehicleInFlight flight, VehiclePawn vehicle, PlanetTile under)
    {
        var given = new HashSet<PlanetTile>();
        foreach (Map map in Find.Maps)
            if (WorldPlaces.PlayersPlace(map) && WorldPlaces.SameLayer(under, map.Tile) && given.Add(map.Tile)) yield return map.Tile;
        var towns = new List<(PlanetTile Tile, float Away)>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (WorldPlaces.SameLayer(under, town.Tile) && TownTrade.Friendly(town)) towns.Add((town.Tile, WorldGlide.TilesTo(flight, town.Tile)));
        towns.Sort(static (a, b) => a.Away.CompareTo(b.Away));
        for (int i = 0; i < towns.Count && i < MostTowns; i++) if (given.Add(towns[i].Tile)) yield return towns[i].Tile;
        PlanetTile barren = PlanetTile.Invalid;
        foreach (PlanetTile tile in WorldGlide.Around(under, WorldGlide.MostRingsPowered))
        {
            if (WorldGlide.GroundRefusal(vehicle, tile) != null) continue;
            GlidePlace kind = WorldGlide.KindOf(tile);
            if (kind == GlidePlace.Harsh && !barren.Valid) barren = tile;
            if (kind != GlidePlace.Open) continue;
            yield return tile;
            break;
        }
        if (barren.Valid) yield return barren;
    }

    /// <summary>What turning for a place comes to, or null: it cannot land there, or has not the fuel to get there.</summary>
    static Refuge? Weigh(AerialVehicleInFlight flight, VehiclePawn vehicle, CompPhobosVehicleSystems comp, ColdFlyer flyer, float fuel, PlanetTile under, PlanetTile tile)
    {
        GlidePlace kind = WorldGlide.KindOf(tile);
        if (kind == GlidePlace.Hostile || WorldGlide.GroundRefusal(vehicle, tile) != null || Walked(under, tile) is not { } tiles) return null;
        if (CruiseHeight.LegOver(vehicle, tiles, null) is not { Flyable: true } usual) return null;
        ColdChoice choice = ColdFuelRule.Choose(AirOver(tiles), flyer, usual.HeightMetres, usual.FloorMetres);
        var flown = new ColdFlight(choice, usual.HeightMetres);
        if (CruiseHeight.LegOver(vehicle, tiles, flown) is not { Flyable: true } leg) return null;
        var way = new[] { new Stretch(tiles, WorldGlide.TilesTo(flight, tile)) };
        if (!(CruiseHeight.PlainFuel(vehicle, way[0].Length) * leg.FuelPerDistance <= FuelToBurn(vehicle, comp))) return null;
        return new Refuge(tile, kind, way[0].Length, !Foresee(vehicle, way, flyer, fuel, flown).Stops, choice, usual.HeightMetres, leg);
    }

    // ---- What the player is told ----

    /// <summary>For the test list: what it did, and whether the air its fuel meets, read back from the game, is warmer for it.</summary>
    static void NoteChanged(VehiclePawn vehicle, CompPhobosVehicleSystems comp, double wasMetres, ColdChoice now, ColdChoice next, float fuel, float met, double more)
    {
        bool costlier = Costlier(next, now);
        string how = !costlier ? "back" : next.Faster ? "faster" : "lower";
        bool warmer = !costlier || comp.EngineFeeds.FuelAir > met;
        if (Seen.WantsResult("aircraft.cold-fuel-warmer", warmer, vehicle, how))
            Seen.Result("aircraft.cold-fuel-warmer", warmer, vehicle, null, how, Figures(("met", met), ("meets", comp.EngineFeeds.FuelAir)));
        double metres = CruiseHeight.Current(vehicle)?.HeightMetres ?? next.Metres;
        if (!Seen.Wants("aircraft.cold-fuel", vehicle, how)) return;
        Seen.Note("aircraft.cold-fuel", vehicle, "from " + wasMetres.ToString("0") + " to " + metres.ToString("0") + " m", how, Figures(("fuel", fuel), ("was", wasMetres),
            ("metres", metres), ("coldest", next.ColdestCelsius), ("more", more), ("burn", CruiseHeight.FuelFactor(vehicle)), ("speed", CruiseHeight.SpeedFactor(vehicle))));
    }

    static void TellChanged(AerialVehicleInFlight flight, VehiclePawn vehicle, ColdFlight cold, PlanetTile onWayTo, ColdChoice now, ColdChoice next, float fuel, double more, bool holds)
    {
        bool costlier = Costlier(next, now);
        if (!cold.Tells(onWayTo, costlier ? ColdFlight.Said.Lower : ColdFlight.Said.Back)) return;
        double metres = CruiseHeight.Current(vehicle)?.HeightMetres ?? next.Metres;
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE"), height = Metres(metres).Named("METRES"), warmth = Degrees(fuel).Named("TEMPERATURE");
        if (!costlier)
        {
            Messages.Message((cold.Acting ? "PhobosColdFuel_MsgHigher" : "PhobosColdFuel_MsgBack").Translate(who, height).Resolve(), new GlobalTargetInfo(flight),
                MessageTypeDefOf.SilentInput, historical: false);
            return;
        }
        string text = !next.Faster ? "PhobosColdFuel_MsgLower".Translate(who, warmth, height).Resolve()
            : next.Metres < now.Metres - 1 ? "PhobosColdFuel_MsgLowerFaster".Translate(who, warmth, height).Resolve()
            : "PhobosColdFuel_MsgFaster".Translate(who, warmth).Resolve();
        if (more > 0.005) text += " " + "PhobosColdFuel_More".Translate(((float)more).ToStringPercent("F0").Named("SHARE")).Resolve();
        if (!next.Warm && holds && cold.Tells(onWayTo, ColdFlight.Said.Holds)) text += " " + "PhobosColdFuel_StillFlows".Translate().Resolve();
        Messages.Message(text, new GlobalTargetInfo(flight), MessageTypeDefOf.CautionInput);
    }

    static void TellHolds(AerialVehicleInFlight flight, VehiclePawn vehicle, float fuel)
    {
        Messages.Message("PhobosColdFuel_MsgHolds".Translate(vehicle.LabelShort.Named("VEHICLE"), Degrees(fuel).Named("TEMPERATURE")).Resolve(), new GlobalTargetInfo(flight),
            MessageTypeDefOf.CautionInput);
        if (Seen.Wants("aircraft.cold-fuel", vehicle, "holds")) Seen.Note("aircraft.cold-fuel", vehicle, "still flows as it arrives", "holds", Figures(("fuel", fuel)));
    }

    static void TellShort(AerialVehicleInFlight flight, VehiclePawn vehicle, ColdFlight cold, float fuel)
    {
        if (!cold.Tells(flight.flightPath.First.Tile, ColdFlight.Said.Short)) return;
        Messages.Message("PhobosColdFuel_MsgShort".Translate(vehicle.LabelShort.Named("VEHICLE"), Degrees(fuel).Named("TEMPERATURE")).Resolve(), new GlobalTargetInfo(flight),
            MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("aircraft.cold-fuel", vehicle, "short"))
            Seen.Note("aircraft.cold-fuel", vehicle, "too little fuel to fly lower", "short", Figures(("fuel", fuel), ("units", vehicle.CompFueledTravel?.Fuel ?? 0)));
    }

    /// <summary>The line its inspect text adds while it flies lower or faster for its fuel, or null.</summary>
    public static string? Inspect(AerialVehicleInFlight flight, CompPhobosVehicleSystems comp)
    {
        if (Of(flight) is not { Acting: true } cold || CruiseHeight.Current(comp.Vehicle) is not { } leg) return null;
        NamedArgument height = Metres(leg.HeightMetres).Named("METRES"), warmth = Degrees(comp.EngineFeeds.FuelCelsius).Named("TEMPERATURE");
        return cold.Faster ? "PhobosColdFuel_InspectFaster".Translate(height, warmth).Resolve() : "PhobosColdFuel_Inspect".Translate(height, warmth).Resolve();
    }

    static string Metres(double metres) => metres.ToString("N0");

    static string Degrees(float celsius) => celsius.ToStringTemperature("F0");

    static string Hours(double hours) => ((int)Math.Round(Math.Max(0, Math.Min(hours, 1000)) * GenDate.TicksPerHour)).ToStringTicksToPeriod();

    static List<KeyValuePair<string, double>> Figures(params (string Name, double Value)[] figures)
    {
        var list = new List<KeyValuePair<string, double>>(figures.Length);
        foreach ((string name, double value) in figures) list.Add(new KeyValuePair<string, double>(name, value));
        return list;
    }

    // ---- Foreseen in the destination picker (AM6) ----

    static readonly List<(PlanetTile From, PlanetTile To)> foreseenFor = new();
    static VehiclePawn? foreseenBy;
    static int foreseenAt = -1;
    static string? foreseen;

    /// <summary>
    /// What the journey being picked would do to its fuel, or null while it stays warm enough: where it comes near freezing, what flying lower would then cost, or
    /// that it would freeze. The same rules over the same tiles as the flight's own look, from the fuel as it is now. Kept until the journey changes or
    /// 250 ticks have gone, since the picker asks every frame.
    /// </summary>
    public static string? Warning(VehiclePawn vehicle, IReadOnlyList<(PlanetTile From, PlanetTile To)> route)
    {
        if (!On || route.Count == 0) return null;
        int now = Find.TickManager.TicksGame / GenTicks.TickRareInterval;
        if (foreseenBy == vehicle && foreseenAt == now && Same(route)) return foreseen;
        foreseenBy = vehicle;
        foreseenAt = now;
        foreseenFor.Clear();
        foreseenFor.AddRange(route);
        return foreseen = Foreseen(vehicle, route);
    }

    static bool Same(IReadOnlyList<(PlanetTile From, PlanetTile To)> route)
    {
        if (route.Count != foreseenFor.Count) return false;
        for (int i = 0; i < route.Count; i++) if (route[i] != foreseenFor[i]) return false;
        return true;
    }

    static string? Foreseen(VehiclePawn vehicle, IReadOnlyList<(PlanetTile From, PlanetTile To)> route)
    {
        if (AirCombat.Systems(vehicle) is not { Usable: true } comp || Flyer(vehicle, comp) is not { } flyer) return null;
        float fuel = comp.EngineFeeds.FuelCelsius;
        if (float.IsNaN(fuel)) return null;
        var way = new List<Stretch>(route.Count);
        foreach ((PlanetTile from, PlanetTile to) in route)
        {
            if (TileAir.KeptLeg(from, to) is not { } leg) return null;
            way.Add(new Stretch(leg, WorldGlide.TilesBetween(Find.WorldGrid.GetTileCenter(from), Find.WorldGrid.GetTileCenter(to))));
        }
        double usualFuel = FuelFor(vehicle, way, null);
        if (double.IsNaN(usualFuel)) return null;
        (List<double> met, List<double> hours) = Meets(vehicle, way, flyer, null);
        ColdForecast plain = ColdFuelRule.Forecast(fuel, met, hours, flyer.FollowPerHour);
        if (plain.NearAt < 0) return null;

        // From the tile where it comes near freezing it flies as low as the coldest of what is left asks: one height, where the flight itself takes each stretch as it comes.
        int nearAt = plain.NearAt;
        var tiles = new List<PlanetTile>();
        foreach (Stretch stretch in way) tiles.AddRange(stretch.Tiles);
        List<PlanetTile> tail = tiles.GetRange(nearAt, tiles.Count - nearAt);
        if (CruiseHeight.LegOver(vehicle, tail, null) is not { } usual) return null;
        ColdChoice choice = ColdFuelRule.Choose(AirOver(tail), flyer, usual.HeightMetres, usual.FloorMetres);
        var cold = new ColdFlight(choice, usual.HeightMetres);
        (List<double> coldMet, List<double> coldHours) = Meets(vehicle, way, flyer, cold);
        for (int i = 0; i < nearAt; i++) (coldMet[i], coldHours[i]) = (met[i], hours[i]);
        ColdForecast acted = ColdFuelRule.Forecast(fuel, coldMet, coldHours, flyer.FollowPerHour);
        double coldFuel = FuelLowerFrom(vehicle, way, nearAt, cold);
        string near = WorldPlaces.Describe(tiles[nearAt]);
        bool enough = coldFuel * ColdFuelRule.FuelMargin <= FuelToBurn(vehicle, comp);
        string kind = acted.Stops ? "freezes" : !cold.Acting ? "near" : enough ? "lower" : "short";
        if (Seen.Wants("aircraft.cold-fuel-foreseen", vehicle, kind))
        {
            Seen.Note("aircraft.cold-fuel-foreseen", vehicle, near, kind, Figures(("fuel", fuel), ("coldest", plain.ColdestCelsius), ("metres", choice.Metres),
                ("usual", usual.HeightMetres), ("more", usualFuel > 0 ? coldFuel / usualFuel - 1 : 0)));
        }
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE"), place = near.Named("PLACE"), height = Metres(choice.Metres).Named("METRES");
        return kind switch
        {
            "freezes" => "PhobosColdFuel_PickFreezes".Translate(who, WorldPlaces.Describe(tiles[acted.StopsAt]).Named("PLACE")).Resolve(),
            "near" => "PhobosColdFuel_PickNear".Translate(who, place).Resolve(),
            "short" => "PhobosColdFuel_PickShort".Translate(who, place).Resolve(),
            _ => "PhobosColdFuel_PickLower".Translate(who, place, height, ((float)Math.Max(0, coldFuel / Math.Max(0.001, usualFuel) - 1)).ToStringPercent("F0").Named("SHARE")).Resolve(),
        };
    }

    /// <summary>The fuel of a way flown as usual to its <paramref name="from"/>th tile and lower from there on.</summary>
    static double FuelLowerFrom(VehiclePawn vehicle, List<Stretch> way, int from, ColdFlight cold)
    {
        double units = 0;
        foreach (Stretch stretch in way)
        {
            double usually = Math.Min(1, Math.Max(0, (double)from / stretch.Tiles.Count));
            var one = new[] { stretch };
            if (usually > 0) units += usually * FuelFor(vehicle, one, null);
            if (usually < 1) units += (1 - usually) * FuelFor(vehicle, one, cold);
            from -= stretch.Tiles.Count;
        }
        return units;
    }
}

[DefOf]
public static class ColdFuelDefOf
{
    public static Phobos.Framework.Persistence.PhobosLogEntryDef PhobosLog_ColdFuelTurned = null!;
}
