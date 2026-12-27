using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Debug;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A dev action for the sensor kit (Framework 0.939.0, slice f35-s5): the F-35B's own sensors for any aircraft, so what each sees, hears and gives away can
/// be tried before she ships. In memory only: a load takes them off.
/// </summary>
public static class SensorDebugActions
{
    [DebugAction(DebugCategory.Name, "Aircraft: give or take test sensors", allowedGameStates = AllowedGameStates.Playing)]
    static void TestSensors()
    {
        List<VehiclePawn> aircraft = Find.Selector.SelectedObjects.OfType<VehiclePawn>().Where(static v => AirCombat.Systems(v) is { Usable: true }).ToList();
        if (aircraft.Count == 0)
        {
            Messages.Message("Select an aircraft of ours on a map.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        bool given = false;
        foreach (VehiclePawn each in aircraft) given = AircraftSensors.GiveOrTakeTest(each);
        Messages.Message(given ? "Test sensors given to " + aircraft.Count + " aircraft: a radar with a quiet mode, a heat warning, listening gear, a camera and two data links, until the save is loaded again."
            : "Test sensors taken off " + aircraft.Count + " aircraft.", MessageTypeDefOf.NeutralEvent, historical: false);
    }

    [DebugAction(DebugCategory.Name, "Aircraft: give or take a test helmet display", allowedGameStates = AllowedGameStates.Playing)]
    static void TestDisplay()
    {
        int given = 0, taken = 0;
        foreach (VehiclePawn each in Find.Selector.SelectedObjects.OfType<VehiclePawn>())
        {
            if (AircraftSensors.GiveOrTakeTestDisplay(each) is not { } has) continue;
            if (has) given++;
            else taken++;
        }
        Messages.Message(given + taken == 0 ? "Select an aircraft that has the test sensors." : "Test helmet display: given to " + given + ", taken off " + taken + ".",
            given + taken == 0 ? MessageTypeDefOf.RejectInput : MessageTypeDefOf.NeutralEvent, historical: false);
    }
}
