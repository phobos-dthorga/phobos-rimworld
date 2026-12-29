using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Sea;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Vehicles at sea as the finding service's vessels and listeners (Framework 0.729.0; SF17 of docs/development/submarine-finding-and-depth.md).
/// Every vehicle caravan on a sea tile is a vessel, any faction's: a submersible by its own depth and noise, any other boat as a vessel on the
/// surface at <see cref="SeaFinding.SurfaceVesselDb"/>. A vehicle with a listening array and someone awake to hear it is a listener. Read at each look,
/// never saved.
/// </summary>
[StaticConstructorOnStartup]
public static class SeaFindingHosts
{
    static SeaFindingHosts()
    {
        SeaFinding.AddVessels(Vessels);
        SeaFinding.AddVessels(BreakingUp);
        SeaFinding.AddListeners(Listeners);
        SeaFinding.AddHearer(TellCrew);
    }

    static IEnumerable<VehicleCaravan> AtSea()
    {
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan is VehicleCaravan vehicles && vehicles.Tile.Valid && Find.WorldGrid[vehicles.Tile].WaterCovered) yield return vehicles;
        }
    }

    static IEnumerable<SeaVessel> Vessels()
    {
        foreach (VehicleCaravan caravan in AtSea())
        {
            foreach (VehiclePawn vehicle in caravan.VehiclesListForReading)
            {
                CompPhobosSubmersible? boat = Submersibles.CompOf(vehicle);
                double level = boat?.SourceLevelNow ?? SeaFinding.SurfaceVesselDb + SeaFinding.Figures.speedLawDb * System.Math.Log10(caravan.pather.MovingNow ? 1 : SeaFinding.Figures.creepShare);
                yield return new SeaVessel(caravan.Tile, boat?.DepthNow ?? 0, level, vehicle.Faction, Known.Of(vehicle), caravan, vehicle.LabelShort, vehicle, KnownTo(vehicle));
            }
        }
    }

    /// <summary>The side that knows her sound (<see cref="CompPhobosHullRooms.KnowsHerSound"/>), or null: asked once a look of a hull another side built.</summary>
    static Faction? KnownTo(VehiclePawn vehicle)
    {
        if (HullRooms.Of(vehicle) is not { builtBy: { defeated: false } maker } rooms || maker == vehicle.Faction) return null;
        Faction? knows = rooms.KnowsHerSound;
        string how = knows != null ? "known" : rooms.soundChanged ? "changed" : "quietened";
        if (Seen.Wants("vehicles.known-sound", vehicle, how))
            Seen.Note("vehicles.known-sound", vehicle, maker.Name, how, new[]
            {
                new KeyValuePair<string, double>("known", knows != null ? 1 : 0), new KeyValuePair<string, double>("extraQuietDb", vehicle.GetStatValue(HullRoomDefOf.Phobos_HullQuiet)),
            });
        return knows;
    }

    /// <summary>A hull that broke up on her way down, for the hour it is heard (LS3, Framework 0.880.0): the loudest thing at sea.</summary>
    static IEnumerable<SeaVessel> BreakingUp()
    {
        int now = Find.TickManager.TicksGame;
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is PhobosHullWreck wreck && now < wreck.loudUntilTick && wreck.Boat is { } boat)
                yield return new SeaVessel(wreck.Tile, wreck.lostAtMetres, Framework.Rules.FindingRule.LoudMomentDb(Framework.Rules.LoudMoment.BreakingUp, SeaFinding.Figures),
                    boat.Faction, Known.Of(boat), wreck, wreck.shipName);
        }
    }

    static IEnumerable<SeaListener> Listeners()
    {
        foreach (VehicleCaravan caravan in AtSea())
        {
            foreach (VehiclePawn vehicle in caravan.VehiclesListForReading)
            {
                if (vehicle.GetCachedComp<CompPhobosListening>() is not { } ear) continue;
                // Her sonar watch's ears (Framework 0.817.0, PE10): whoever stands sonar now, or closed the mean of her three watches.
                // A worn array hears less (Framework 0.935.0, YD17).
                float hearing = ear.BestHearing() * HerWatch.Ears(vehicle) * HullFaults.Of(vehicle).Ears;
                if (hearing <= 0f) continue;
                double threshold = Framework.Rules.FindingRule.Threshold(ear.Props.thresholdDb, 0, hearing, SeaFinding.Figures);
                double own = Submersibles.CompOf(vehicle)?.SourceLevelNow ?? double.NegativeInfinity;
                // Its own machinery reaches its own array through the hull, far below its noise in the water (authored: 40 dB less).
                yield return new SeaListener(caravan.Tile, Submersibles.CompOf(vehicle)?.DepthNow ?? 0, ear.Props.arrayGainDb, threshold, own - OwnNoiseIsolationDb,
                    vehicle.Faction, Known.Of(vehicle), caravan, vehicle.LabelShort);
            }
        }
    }

    /// <summary>How much less of its own noise reaches its own array, in dB (authored).</summary>
    public const double OwnNoiseIsolationDb = 40;

    /// <summary>The player's crew hears a vessel they had not heard: one message, with the bearing only, since a passive array gives no range
    /// (SF14: only what a crew could know). A side that hears the player's boat tells the player nothing.</summary>
    static void TellCrew(SeaHearing hearing, bool news)
    {
        if (!news || hearing.Listener.Faction != Faction.OfPlayer) return;
        Messages.Message("PhobosSeaFinding_Heard".Translate(hearing.Listener.Label.Named("LISTENER"), WorldPlaces.Compass(hearing.Heading).Named("DIRECTION")).Resolve(),
            hearing.Listener.Target, MessageTypeDefOf.ThreatSmall, historical: false);
    }
}
