using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Debug;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Dev actions for the arming kit (Framework 0.929.0, slice f35-s3.2): stations for any aircraft on our flight, and the things that hang on them, so the
/// load screen, the arming, the releases and the weights can be tried before an aircraft ships with stations of its own (Stores_Test.xml).
/// </summary>
public static class StoresDebugActions
{
    const string TestPrefix = "PhobosTestHung_";
    /// <summary>How many of each kind are laid out: enough for both sides, and a second flight.</summary>
    const int EachKind = 4;

    static List<CompPhobosStores> Selected() =>
        Find.Selector.SelectedObjects.OfType<VehiclePawn>().Select(static v => v.GetComp<CompPhobosStores>()).Where(static s => s != null).ToList();

    [DebugAction(DebugCategory.Name, "Aircraft: give or take test stations", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void TestStations()
    {
        List<CompPhobosStores> stores = Selected().Where(static s => s.MayTakeTestStations).ToList();
        if (stores.Count == 0)
        {
            Messages.Message("Select an aircraft on our flight that has no stations of its own.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        foreach (CompPhobosStores each in stores) each.SetTestStations(!each.TestStations);
        Messages.Message(stores[0].TestStations ? "Test stations given to " + stores.Count + " aircraft. Its Stores button is on its bar; \"Aircraft: lay out test stores\" gives it things to hang."
            : "Test stations taken off " + stores.Count + " aircraft, with all that hung there.", MessageTypeDefOf.NeutralEvent, historical: false);
    }

    [DebugAction(DebugCategory.Name, "Aircraft: lay out test stores", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void LayOut()
    {
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading.Where(static d => d.defName.StartsWith(TestPrefix)))
        {
            for (int i = 0; i < EachKind; i++) GenPlace.TryPlaceThing(ThingMaker.MakeThing(def), UI.MouseCell(), Find.CurrentMap, ThingPlaceMode.Near);
        }
    }

    [DebugAction(DebugCategory.Name, "Aircraft: hang what is ordered at once", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void HangAtOnce()
    {
        List<CompPhobosStores> stores = Selected().Where(static s => s.HasStations).ToList();
        foreach (CompPhobosStores each in stores) each.HangAtOnce();
        Messages.Message(stores.Count == 0 ? "Select an aircraft with stations." : "Armed as ordered at once: " + stores.Count + " aircraft.", MessageTypeDefOf.NeutralEvent, historical: false);
    }

    [DebugAction(DebugCategory.Name, "Aircraft: hit what hangs on it", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void Hit()
    {
        foreach (CompPhobosStores each in Selected()) each.HitOne();
    }
}
