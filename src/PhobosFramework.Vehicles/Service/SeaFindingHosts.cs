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
/// surface at <see cref="SurfaceBoatDb"/>. A vehicle with a listening array and someone awake to hear it is a listener. Read at each look,
/// never saved.
/// </summary>
[StaticConstructorOnStartup]
public static class SeaFindingHosts
{
    /// <summary>A boat on the surface that is not a submersible, at its best speed, in dB (authored): louder than a submersible's figure.</summary>
    public const double SurfaceBoatDb = 150;

    static SeaFindingHosts()
    {
        SeaFinding.AddVessels(Vessels);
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
                double level = boat?.SourceLevelNow ?? SurfaceBoatDb + SeaFinding.Figures.speedLawDb * System.Math.Log10(caravan.pather.MovingNow ? 1 : SeaFinding.Figures.creepShare);
                yield return new SeaVessel(caravan.Tile, boat?.DepthNow ?? 0, level, vehicle.Faction, Known.Of(vehicle), caravan, vehicle.LabelShort);
            }
        }
    }

    static IEnumerable<SeaListener> Listeners()
    {
        foreach (VehicleCaravan caravan in AtSea())
        {
            foreach (VehiclePawn vehicle in caravan.VehiclesListForReading)
            {
                if (vehicle.GetCachedComp<CompPhobosListening>() is not { } ear) continue;
                float hearing = ear.BestHearing();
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
