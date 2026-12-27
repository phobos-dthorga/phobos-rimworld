using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Emitters;
using Phobos.Framework.Skies;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Dev actions for attack runs (Framework 0.876.0, slice ar-s1): a practice gun for any aircraft on our flight, so the run kit can be flown
/// before an aircraft has a forward gun of its own. The gun is held by the aircraft's flight, not as a Vehicle Framework turret (which that
/// framework removes on load when the vehicle's Def does not list it), and its rounds cost nothing.
/// </summary>
public static class AttackRunDebugActions
{
    /// <summary>The rounds a practice gun is fitted with: ten full passes of the practice kind.</summary>
    const int PracticeRounds = 1200;

    static List<CompPhobosFlight> Selected() =>
        Find.Selector.SelectedObjects.OfType<VehiclePawn>().Select(v => v.GetComp<CompPhobosFlight>()).Where(c => c is { Active: true }).ToList();

    [DebugAction(DebugCategory.Name, "Aircraft: fit a practice gun for attack runs", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void FitPracticeGun()
    {
        List<CompPhobosFlight> flights = Selected();
        if (flights.Count == 0)
        {
            Messages.Message("Select an aircraft that flies on our flight first.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (AttackRunWeapons.PracticeGun == null)
        {
            Messages.Message("The practice gun's Def (" + AttackRunWeapons.PracticeGunDefName + ") did not load.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        foreach (CompPhobosFlight flight in flights) flight.FitPracticeGun(PracticeRounds);
        Messages.Message("Practice gun fitted with " + PracticeRounds + " rounds on " + flights.Count + " aircraft. Its run button is on the aircraft's bar.",
            MessageTypeDefOf.NeutralEvent, historical: false);
    }

    [DebugAction(DebugCategory.Name, "Aircraft: take the practice gun off", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void RemovePracticeGun()
    {
        List<CompPhobosFlight> flights = Selected();
        foreach (CompPhobosFlight flight in flights) flight.FitPracticeGun(0);
        Messages.Message("Practice gun taken off " + flights.Count + " aircraft.", MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>The test loads' names begin so (AttackRuns_Stores.xml).</summary>
    const string TestStorePrefix = "PhobosTestStore_";
    /// <summary>How many of a kind are hung for each a pass may let go: three passes' worth.</summary>
    const int TestPasses = 3;

    static IEnumerable<ThingDef> TestStores() =>
        DefDatabase<ThingDef>.AllDefs.Where(d => d.defName.StartsWith(TestStorePrefix) && PhobosStoreExtension.Of(d)?.kind != null).OrderBy(d => d.label);

    /// <summary>Bombs, rockets and missiles for any aircraft on our flight (Framework 0.919.0, slice ar-s2), so each kind of run can be flown before
    /// an aircraft carries its own. Nothing is taken from the colony, and they weigh nothing.</summary>
    [DebugAction(DebugCategory.Name, "Aircraft: fit a test load...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void FitTestLoad()
    {
        List<CompPhobosFlight> flights = Selected();
        if (flights.Count == 0)
        {
            Messages.Message("Select an aircraft that flies on our flight first.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        var options = new List<DebugMenuOption>();
        foreach (ThingDef store in TestStores())
        {
            ThingDef def = store;
            int count = PhobosStoreExtension.Of(def)!.kind!.storesAPass * TestPasses;
            options.Add(new DebugMenuOption(def.label + ", " + count, DebugMenuOptionMode.Action, () =>
            {
                foreach (CompPhobosFlight flight in flights) flight.FitTestStores(def, count);
                Messages.Message(count + " " + def.label + " hung on " + flights.Count + " aircraft. Their run button is on the aircraft's bar.",
                    MessageTypeDefOf.NeutralEvent, historical: false);
            }));
        }
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
    }

    [DebugAction(DebugCategory.Name, "Aircraft: take the test loads off", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void RemoveTestLoads()
    {
        List<CompPhobosFlight> flights = Selected();
        foreach (CompPhobosFlight flight in flights) flight.TakeOffTestStores();
        Messages.Message("Test loads taken off " + flights.Count + " aircraft.", MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Cuts the navigation signal over every map, or gives it back, until the game closes: what a satellite-guided bomb does without it.</summary>
    [DebugAction(DebugCategory.Name, "Aircraft: cut or restore the navigation signal", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void CutNavigationSignal()
    {
        NavigationSignal.CutForTesting = !NavigationSignal.CutForTesting;
        Messages.Message(NavigationSignal.CutForTesting ? "The navigation signal is cut, until you give it back or close the game." : "The navigation signal is back.",
            MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Things made to transmit for a test, as an enemy's radar would. Not saved: forgotten when the game closes.</summary>
    static readonly HashSet<Thing> transmitters = new();

    static IEnumerable<Emitter> TestTransmitters(Map map)
    {
        foreach (Thing thing in transmitters)
        {
            if (thing.Spawned && thing.Map == map)
                yield return new Emitter(thing.DrawPos, RimWorld.Planet.PlanetTile.Invalid, 0.0, null, thing, EmitterUse.Radar, 0f, 0f, null, 0f, on: true);
        }
    }

    /// <summary>Makes a building or a vehicle transmit as an enemy's radar, or silences it: something for an anti-radar missile to follow, and to lose.</summary>
    [DebugAction(DebugCategory.Name, "Aircraft: make a thing transmit, or silence it", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void ToggleTransmitter()
    {
        EmitterList.Register(TestTransmitters);
        Thing? thing = UI.MouseCell().GetThingList(Find.CurrentMap).FirstOrDefault(t => t is Building or VehiclePawn);
        if (thing == null)
        {
            Messages.Message("Press on a building or a vehicle.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        bool on = transmitters.Add(thing);
        if (!on) transmitters.Remove(thing);
        Messages.Message(thing.LabelShortCap + (on ? " transmits, as an enemy's radar would, within a second." : " is silent, within a second."), thing, MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Says which hostile radars and jammers are transmitting on this map, so there is something to send an anti-radar missile at.</summary>
    [DebugAction(DebugCategory.Name, "Aircraft: list what an anti-radar missile can find", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void ListEmitters()
    {
        Map map = Find.CurrentMap;
        List<string> found = map.listerThings.AllThings.Where(t => GroundSeekers.Finds(map, Faction.OfPlayer, t)).Select(t => t.LabelShort + " at " + t.Position).ToList();
        Messages.Message(found.Count == 0 ? "Nothing hostile on this map is transmitting." : "Transmitting now: " + found.ToCommaList() + ".",
            MessageTypeDefOf.NeutralEvent, historical: false);
    }
}
