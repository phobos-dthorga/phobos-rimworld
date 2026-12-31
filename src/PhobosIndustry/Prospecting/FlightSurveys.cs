using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Places;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Prospecting;

/// <summary>
/// What aircraft in the air have seen of the ground so far (D'thorga Industry 0.21.0; PR9 in docs/development/world/prospecting.md), told once each is down.
/// <para>Not saved: a flight the game was loaded in the middle of tells of what it saw after that. The ground itself is known either way.</para>
/// </summary>
static class FlightSurveys
{
    /// <summary>How long nothing is heard of a flight before it is down: longer than its own looks lie apart.</summary>
    const int DownAfter = 1000;

    sealed class Flight
    {
        public int Last;
        public string Name = "";
        public readonly List<PlanetTile> Seen = new();
    }

    static readonly Dictionary<int, Flight> flights = new();

    public static void Forget() => flights.Clear();

    public static void Flown(WorldObject aircraft, List<PlanetTile> fresh)
    {
        if (!flights.TryGetValue(aircraft.ID, out Flight? flight)) flights[aircraft.ID] = flight = new Flight();
        (flight.Last, flight.Name) = (Find.TickManager.TicksGame, aircraft.LabelCap);
        flight.Seen.AddRange(fresh);
    }

    /// <summary>Tells of each flight that is down. Every 250 ticks.</summary>
    public static void Settle()
    {
        if (flights.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        foreach (int id in flights.Where(one => now - one.Value.Last > DownAfter).Select(static one => one.Key).ToList())
        {
            Flight flight = flights[id];
            flights.Remove(id);
            if (flight.Seen.Count > 0) SurveyNews.Tell("PhobosProspect_SeenFromAir", flight.Name, flight.Seen);
        }
    }
}

/// <summary>Tells the player what a look over many tiles found, in one message that goes to the best of it.</summary>
static class SurveyNews
{
    /// <summary>The most finds one message names [A].</summary>
    const int Most = 3;

    /// <param name="key">The message: with BY, COUNT and FOUND.</param>
    public static void Tell(string key, string by, IReadOnlyList<PlanetTile> tiles)
    {
        (List<(ProspectResource What, ProspectReading Reading)> best, PlanetTile at) = Best(tiles);
        string found = best.Count == 0 ? "PhobosProspect_NothingRich".Translate().Resolve() : "PhobosProspect_BestSeen".Translate(SurveyWords.Graded(best).Named("FOUND")).Resolve();
        Messages.Message(key.Translate(by.Named("BY"), tiles.Count.Named("COUNT"), found.Named("FOUND")).Resolve(), new GlobalTargetInfo(at), MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("industry.survey-told", null, key)) Seen.Note("industry.survey-told", null, by + ": " + found, key, new[] { new KeyValuePair<string, double>("tiles", tiles.Count) });
    }

    /// <summary>The best of each thing found rich among some tiles, the best first, and where the first of them is.</summary>
    internal static (List<(ProspectResource What, ProspectReading Reading)> Best, PlanetTile At) Best(IReadOnlyList<PlanetTile> tiles)
    {
        var best = new Dictionary<ProspectResource, (ProspectReading Reading, PlanetTile At)>();
        foreach (PlanetTile tile in tiles)
            foreach ((ProspectResource what, ProspectReading reading) in ProspectResource.At(tile))
                if (reading.Grade == GroundGrade.Rich && (!best.TryGetValue(what, out var had) || reading.Ratio > had.Reading.Ratio)) best[what] = (reading, tile);
        var order = best.OrderByDescending(static one => one.Value.Reading.Ratio).Take(Most).ToList();
        return (order.Select(static one => (one.Key, one.Value.Reading)).ToList(), order.Count > 0 ? order[0].Value.At : tiles.Count > 0 ? tiles[0] : PlanetTile.Invalid);
    }
}
