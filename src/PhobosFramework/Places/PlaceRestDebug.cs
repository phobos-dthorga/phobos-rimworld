using LudeonTK;
using RimWorld;
using Phobos.Framework.Debug;
using Verse;

namespace Phobos.Framework.Places;

/// <summary>
/// The measurement of resting and waking (M3 in docs/development/places-that-sleep.md): rests the map in view and wakes it at once, timing each
/// and counting what was on the tick lists before and after. Nothing a player sees changes; it is for a copy of a save.
/// </summary>
public static class PlaceRestDebug
{
    [DebugAction(DebugCategory.Name, "Places: rest and wake this map, timed", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void RestAndWakeTimed()
    {
        Map map = Find.CurrentMap;
        if (OtherModsRest.Owns(map))
        {
            Messages.Message("Another mod rests this map itself; it is left to it.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (PlaceRest.IsResting(map)) PlaceRest.Wake(map, Rules.WakeCause.StoodDown);
        string result = PlaceRest.TimedRoundTrip(map);
        Log.Message("[D'thorga Framework] " + result);
        Messages.Message(result, MessageTypeDefOf.NeutralEvent, historical: false);
    }
}
