using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Defs;
using Phobos.Framework.Emitters;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The warning receiver by the sum (slice 23 of the 6 Dec 2026 round; FDP3 in docs/development/vehicle-fittings-depth.md, RD16 in
/// docs/development/radar-and-air-defence.md). A radar's pulse crosses the one-way loss once and its echo twice, so a player's aircraft in
/// flight with a working warning receiver hears a radar well before that radar sees it: another faction's radar station or missile site
/// (<see cref="SkySight.HeardAloft"/>, the horizon and the high ground deciding), and the radar aboard another faction's aircraft in flight
/// (<see cref="RadarRule.HeardRangeMetres"/> from its own watts, gain and frequency, cut at the horizon between the two). Each is told once,
/// with its compass bearing and what it is, until it is out of hearing again; the radar never knows it was heard.
/// <para>Before this the receiver heard only a site that already tracked the aircraft, and The Dead Man's Switch – Expedition's events; both
/// are still told as they were (<see cref="AirCombat.Heard"/>).</para>
/// <para>Not built: other factions' aircraft hearing ours and turning away or going low (RD16's other half), which needs enemy sorties the
/// skies do not have; owed in the record.</para>
/// <para>Cost: nothing for an aircraft without a working receiver. Otherwise, once a second for each of the player's aircraft in flight,
/// one distance to each hostile site and the high ground only for one within hearing; the other aircraft's radars are read once every
/// <see cref="AboardTicks"/> for every flight together.</para>
/// </summary>
public static class WarningReceiver
{
    /// <summary>How often the radars aboard other aircraft are read again, in ticks, for every flight together.</summary>
    const int AboardTicks = 250;

    static readonly List<Emitter> aboard = new();
    static readonly List<Emitter> read = new();
    static int aboardTick = -AboardTicks;

    /// <summary>Whether there is anything to hear: sites in the skies, or radars that fly.</summary>
    public static bool On => WorldComponent_PhobosSkies.InUse || EmitterList.AnyOverhead;

    static PhobosAirCombatRulesDef Rules => PhobosRulesDef.Current<PhobosAirCombatRulesDef>();

    /// <summary>Listens where the aircraft is now; <paramref name="sites"/> and <paramref name="others"/> hold what it hears, so each is told once.</summary>
    public static void Look(AerialVehicleInFlight flight, VehiclePawn vehicle, List<int> sites, List<int> others)
    {
        if (vehicle.Faction != Faction.OfPlayer || !AirCombat.Works(vehicle, AirCombat.WarningQuantity) || FlightPlace.TileUnder(flight) is not { Valid: true } here) return;
        SkyTraveller traveller = EnemySkies.Traveller(vehicle);
        double metres = traveller.Metres;
        if (WorldComponent_PhobosSkies.InUse && WorldComponent_PhobosSkies.Current is { } skies) Sites(flight, vehicle, skies, here, traveller, sites);
        Others(flight, vehicle, here, metres, others);
    }

    static void Sites(AerialVehicleInFlight flight, VehiclePawn vehicle, WorldComponent_PhobosSkies skies, PlanetTile here, SkyTraveller traveller, List<int> heard)
    {
        IReadOnlyList<SkySite> all = skies.Sites;
        for (int i = 0; i < all.Count; i++)
        {
            SkySite site = all[i];
            double listens = System.Math.Max(site.Def.radarTiles, site.Def.warnsTiles);
            if (listens <= 0.0 || site.Faction is not { } faction || faction.IsPlayer || !faction.HostileTo(Faction.OfPlayer)) continue;
            float tiles = WorldPlaces.TilesApart(site.Tile, here);
            bool hears = tiles <= SkyRule.HeardTiles(listens, traveller.Metres) && SkySight.HeardAloft(site.Tile, listens, here, tiles, traveller.Metres);
            int at = heard.IndexOf(site.Key);
            if (!hears)
            {
                if (at >= 0) heard.RemoveAt(at);
                continue;
            }
            if (at >= 0) continue;
            heard.Add(site.Key);
            bool seen = site.Def.radarTiles > 0f && SkySight.Sees(site.Tile, site.Def.radarTiles, here, tiles, traveller);
            string direction = WorldPlaces.Compass(Find.WorldGrid.GetHeadingFromTo(here, site.Tile));
            if (Seen.Wants("aircraft.warning-receiver-heard", vehicle))
                Seen.Note("aircraft.warning-receiver-heard", vehicle, site.Says + ", " + tiles.ToString("0.0") + " tiles, " + direction, seen ? "seen" : "unseen",
                    new[] { new KeyValuePair<string, double>("tiles", tiles), new KeyValuePair<string, double>("metres", traveller.Metres) });
            Messages.Message((seen ? "PhobosAirCombat_WarnHeardSeen" : "PhobosAirCombat_WarnHeard").Translate(vehicle.LabelShort.Named("VEHICLE"),
                direction.Named("DIRECTION"), site.Says.Named("WHAT")).Resolve(), new GlobalTargetInfo(flight), MessageTypeDefOf.CautionInput, historical: false);
        }
    }

    static void Others(AerialVehicleInFlight flight, VehiclePawn vehicle, PlanetTile here, double metres, List<int> heard)
    {
        int now = Find.TickManager.TicksGame;
        if (now - aboardTick >= AboardTicks || now < aboardTick)
        {
            aboardTick = now;
            aboard.Clear();
            read.Clear();
            EmitterList.Overhead(read);
            foreach (Emitter emitter in read)
                if (emitter.on && (emitter.use & EmitterUse.Radar) != 0 && emitter.tile.Valid && emitter.faction is { } owner && !owner.IsPlayer && owner.HostileTo(Faction.OfPlayer))
                    aboard.Add(emitter);
            read.Clear();
        }
        if (aboard.Count == 0 && heard.Count == 0) return;
        PhobosAirCombatRulesDef rules = Rules;
        for (int i = heard.Count - 1; i >= 0; i--)
            if (!aboard.Exists(e => e.source?.thingIDNumber == heard[i])) heard.RemoveAt(i);
        foreach (Emitter emitter in aboard)
        {
            if (emitter.source is not { } source || source == vehicle) continue;
            float tiles = WorldPlaces.TilesApart(emitter.tile, here);
            if (float.IsInfinity(tiles)) continue;
            double apart = tiles * WorldScaleRule.KilometresPerTile * 1000.0;
            double megahertz = emitter.mhz is { Count: > 0 } bands ? bands[0].Average : 9400.0;
            double reach = System.Math.Min(RadarRule.HeardRangeMetres(RadarRule.Dbm(emitter.watts), emitter.gainDbi, megahertz, rules.warningReceiverGainDbi, rules.warningReceiverFloorDbm),
                PathLossRule.RadioHorizonMetres(emitter.heightMetres, metres));
            bool hears = apart <= reach && SkySight.Clear(emitter.tile, emitter.heightMetres, here, metres, tiles);
            int at = heard.IndexOf(source.thingIDNumber);
            if (!hears)
            {
                if (at >= 0) heard.RemoveAt(at);
                continue;
            }
            if (at >= 0) continue;
            heard.Add(source.thingIDNumber);
            string direction = WorldPlaces.Compass(Find.WorldGrid.GetHeadingFromTo(here, emitter.tile));
            if (Seen.Wants("aircraft.warning-receiver-heard", vehicle))
                Seen.Note("aircraft.warning-receiver-heard", vehicle, source.LabelShort + ", " + tiles.ToString("0.0") + " tiles, " + direction, "aboard",
                    new[] { new KeyValuePair<string, double>("tiles", tiles), new KeyValuePair<string, double>("metres", metres) });
            Messages.Message("PhobosAirCombat_WarnHeardAboard".Translate(vehicle.LabelShort.Named("VEHICLE"), source.Faction.Name.Named("FACTION"),
                source.LabelShort.Named("THING"), direction.Named("DIRECTION")).Resolve(), new GlobalTargetInfo(flight), MessageTypeDefOf.CautionInput, historical: false);
        }
    }
}
