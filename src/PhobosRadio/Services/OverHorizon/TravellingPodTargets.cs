using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Drop pods and shuttles on their way over the world, as every radar meets them (Radio 0.200.0, OH5): the player's own, a quest's, another mod's. The game gives them no height and no size:
/// the radar's own rules do, as for a raid's. Only the player's answer by transponder.
/// <para>Cost: asked only while a radar looks: one pass over the world's travelling pods at most once a tick for every colony that asks.</para>
/// </summary>
public sealed class TravellingPodTargets : IRadarTargetSource
{
    static readonly List<IThingHolder> held = new();

    public void Collect(List<RadarTarget> into)
    {
        if (Find.WorldObjects == null) return;
        var rules = RadioRulesDef.Current;
        foreach (TravellingTransporters flight in Find.WorldObjects.TravellingTransporters)
        {
            PlanetTile tile = RadarTargets.TileUnder(flight, flight.DrawPos, flight.Tile);
            if (!tile.Valid) continue;
            held.Clear();
            flight.GetChildHolders(held);
            int pods = 0;
            bool shuttle = false;
            foreach (IThingHolder holder in held)
            {
                if (holder is not ActiveTransporterInfo pod) continue;
                pods++;
                shuttle |= pod.GetShuttle() != null;
            }
            double size = shuttle ? OverHorizonRulesDef.Current.shuttleSquareMetres : pods * rules.radarDropPodSquareMetres;
            if (size > 0.0) into.Add(new RadarTarget(flight, tile, rules.radarDropCarrierMetres, size, flight.Faction, flight.LabelCap, RadarContactKind.Aircraft, flight.Faction == Faction.OfPlayer));
        }
    }
}
