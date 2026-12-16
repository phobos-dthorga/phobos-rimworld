using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Runs;

/// <summary>
/// The round-trip run (rooms that close, step 5; RL8 and SB6 in docs/development/rooms-that-close.md and strategic-submarine.md): on a
/// copy of the player's save, every place a <c>trip</c> line selects is put away and brought back the number of times it asks, as a
/// player's orders would, with a print of the place before each closing and after each opening written to <c>trips.jsonl</c>.
/// The tools (phobos-modkit's place-trips, through game-runs) compare them; this only takes them. The game stays paused, so no hours
/// pass and opening settles nothing: a difference is the round trip's own.
/// </summary>
public static class RunTrips
{
    /// <summary>The file the prints go to, one JSON a line.</summary>
    public const string TripsFile = "trips.jsonl";

    /// <summary>Frames waited after each closing and opening, so anything the game does at the next frame (a map's first draw) is done.</summary>
    const int SettleFrames = 2;

    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Runs");

    /// <summary>Makes every trip line's round trips and writes their prints to <paramref name="folder"/>/trips.jsonl.</summary>
    public static IEnumerator Take(IEnumerable<RunTrip> trips, string folder)
    {
        string path = Path.Combine(folder, TripsFile);
        File.Delete(path);
        using var writer = new StreamWriter(path, append: false) { NewLine = "\n" };
        foreach (RunTrip trip in trips)
        {
            List<IPhobosRoomTrip> places;
            try
            {
                places = RoomTrips.Matching(trip.Select);
            }
            catch (Exception e)
            {
                Logger.Error("The round trip " + trip.Key + " could not find its places: " + e.Message);
                continue;
            }
            Logger.Info("The round trip " + trip.Key + " found " + places.Count + " place(s) for select=" + trip.Select + ".");
            foreach (IPhobosRoomTrip place in places)
            {
                string name = trip.Key + ": " + place.Name;
                if (place.OpenMap == null)
                {
                    // A place closed on the save is opened first, so every trip starts from an open place; this opening is no trip.
                    place.Open(out _);
                    for (int f = 0; f < SettleFrames; f++) yield return null;
                }
                for (int number = 1; number <= trip.Times; number++)
                {
                    Map? map = place.OpenMap;
                    if (map == null)
                    {
                        writer.WriteLine(RoomRoundTripRule.PrintLine(name, number, RoomRoundTripRule.Before, Now(), null, "it was not open"));
                        continue;
                    }
                    writer.WriteLine(RoomRoundTripRule.PrintLine(name, number, RoomRoundTripRule.Before, Now(), RoomLedgers.Print(map)));
                    string? why = Guard(place.Close);
                    if (why != null)
                    {
                        writer.WriteLine(RoomRoundTripRule.PrintLine(name, number, RoomRoundTripRule.After, Now(), null, "it would not close: " + why));
                        continue;
                    }
                    for (int f = 0; f < SettleFrames; f++) yield return null;
                    string? openWhy = null;
                    Map? back = null;
                    try
                    {
                        back = place.Open(out openWhy);
                    }
                    catch (Exception e)
                    {
                        openWhy = "opening threw " + e.GetType().Name + ": " + e.Message;
                    }
                    for (int f = 0; f < SettleFrames; f++) yield return null;
                    writer.WriteLine(back == null
                        ? RoomRoundTripRule.PrintLine(name, number, RoomRoundTripRule.After, Now(), null, "it would not open: " + (openWhy ?? "no reason given"))
                        : RoomRoundTripRule.PrintLine(name, number, RoomRoundTripRule.After, Now(), RoomLedgers.Print(back)));
                }
                writer.Flush();
            }
        }
    }

    static string? Guard(Func<string?> close)
    {
        try
        {
            return close();
        }
        catch (Exception e)
        {
            return "closing threw " + e.GetType().Name + ": " + e.Message;
        }
    }

    static int Now() => GameNow.Ticks();
}
