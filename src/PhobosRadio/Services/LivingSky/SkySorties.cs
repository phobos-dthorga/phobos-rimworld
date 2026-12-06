using System;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Aircraft another faction sends to look (Radio 0.259.0; RMV9 in docs/development/radar-on-the-move.md, owed from slice 11): a flight of the
/// sky's own kind (<see cref="SkyFlight"/>, saved, no world object), from one of its places out to a spot and home again, seen on the colony's
/// radars as any flight is. When it is over the spot, whoever sent it is told (<see cref="Looking"/>). It only looks: it attacks nothing and
/// lands nowhere (LR16, and the storyteller's choices stay the storyteller's).
/// <para>Cost: one flight for each sent, which the sky already looks at every 60 ticks; one call when it is over the spot.</para>
/// </summary>
public static class SkySorties
{
    const string DefName = "PhobosRadio_SkyLooking";

    /// <summary>Told when a flight sent to look is over its spot, with the flight. The vehicles tie-in listens.</summary>
    public static event Action<SkyFlight>? Looking;

    /// <summary>
    /// Sends one of <paramref name="faction"/>'s aircraft from <paramref name="from"/> out to <paramref name="spot"/> and home again, setting
    /// out within half an hour; null where it has no sky, flies no such aircraft, or no way there is known.
    /// </summary>
    public static SkyFlight? Send(Faction faction, PlanetTile from, string fromName, Vector3 spot)
    {
        if (GameComponent_PhobosSky.Current is not { } sky || DefDatabase<PhobosSkyTrafficDef>.GetNamedSilentFail(DefName) is not { } def || !def.Fits(faction)) return null;
        SkyCraft craft = SkyCrafts.Pick(def, faction);
        var way = new SkyWay(new SkyTraveller(faction, craft.Metres, craft.SquareMetres), from, from, new GlobePoint(spot.x, spot.y, spot.z).Unit);
        if (!way.Known) return null;
        int now = Find.TickManager.TicksGame;
        var flight = new SkyFlight(sky.NextId(), def, faction, craft, way, fromName, fromName, now + Rand.Range(GenDate.TicksPerHour / 4, GenDate.TicksPerHour / 2));
        // Out and home again by the same way, so it is over the spot halfway.
        flight.lookAt = flight.start + (flight.end - flight.start) / 2;
        return sky.Add(flight);
    }

    internal static void Over(SkyFlight flight) => Looking?.Invoke(flight);
}
