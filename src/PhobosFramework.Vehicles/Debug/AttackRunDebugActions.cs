using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Emitters;
using Phobos.Framework.Persistence;
using Phobos.Framework.Skies;
using RimWorld;
using UnityEngine;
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

    /// <summary>Things made to transmit for a test, as an enemy's radar would. Not saved: forgotten at a load or a new game (Framework 0.959.0:
    /// before, only when the game closed, so the set kept the last game's things in memory, and one of them could read as standing on the
    /// next game's map of the same number: a radar nobody built).</summary>
    static readonly HashSet<Thing> transmitters = new();
    static readonly PerGame game = new(static () => transmitters.Clear());

    static IEnumerable<Emitter> TestTransmitters(Map map)
    {
        if (transmitters.Count == 0) yield break;
        game.Check();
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
        game.Check();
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
    /// <summary>Sets a very large test bomb off where the next press lands, above the ground or on it (Framework 0.961.0, slice rb-s1), so its burst can be
    /// seen before an aircraft carries one. No aircraft lets it go, so it counts as the colony's.</summary>
    [DebugAction(DebugCategory.Name, "Aircraft: burst a very large bomb...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void BurstLarge()
    {
        var options = new List<DebugMenuOption>();
        foreach (ThingDef each in DefDatabase<ThingDef>.AllDefs.Where(d => PhobosLargeBurst.Of(d) != null).OrderBy(d => PhobosLargeBurst.Of(d)!.flattenedCells))
        {
            ThingDef bomb = each;
            for (int i = 0; i < 2; i++)
            {
                bool onGround = i == 1;
                options.Add(new DebugMenuOption(bomb.label + (onGround ? ", on the ground" : ", above the ground"), DebugMenuOptionMode.Tool, () =>
                {
                    IntVec3 cell = UI.MouseCell();
                    if (cell.InBounds(Find.CurrentMap)) LargeBursts.Burst(Find.CurrentMap, cell, PhobosLargeBurst.Of(bomb)!, onGround, null, bomb);
                }));
            }
        }
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
    }

    /// <summary>Hurts the selected aircraft in one way, or mends it, so each way down can be seen without waiting to be shot at (Framework 0.923.0).</summary>
    [DebugAction(DebugCategory.Name, "Aircraft: hurt it, or bring it down...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void Hurt()
    {
        List<CompPhobosFlight> flights = Selected();
        if (flights.Count == 0)
        {
            Messages.Message("Select an aircraft that flies over the map first.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        var options = new List<FloatMenuOption>();
        void Add(string label, Action<VehiclePawn, CompPhobosVehicleSystems> act) => options.Add(new FloatMenuOption(label, () =>
        {
            foreach (CompPhobosFlight flight in flights)
            {
                if (CompPhobosVehicleSystems.Of(flight.Vehicle) is { } comp) act(flight.Vehicle, comp);
            }
        }));
        Add("One engine out", (_, comp) =>
        {
            if (comp.PartsOf("Engine").FirstOrDefault(p => p.Health > 0f) is { } engine) comp.BreakPart(engine);
        });
        Add("Every engine out", (_, comp) =>
        {
            foreach (VehicleComponent engine in comp.PartsOf("Engine").ToList()) comp.BreakPart(engine);
        });
        Add("Flight controls at 60%", (v, comp) => SetControls(v, comp, 0.6f));
        Add("Flight controls gone", (v, comp) => SetControls(v, comp, 0f));
        Add("Airframe failed", (v, comp) =>
        {
            HashSet<VehicleComponent> kept = comp.PartsOf("Engine").Concat(Controls(v)).ToHashSet();
            foreach (VehicleComponent part in v.statHandler.components.Where(p => !kept.Contains(p)).ToList()) comp.BreakPart(part, Mathf.Max(0f, part.HealthPercent - 0.05f));
        });
        // Under what it keeps in hand for a landing, so it goes first on a busy strip (PF13), with enough left to come down.
        Add("Fuel for 75 seconds of flight left", (v, _) =>
        {
            if (v.CompFueledTravel is { } fuel && v.GetComp<CompPhobosFlight>() is { } flight) fuel.ConsumeFuel(Mathf.Max(0f, fuel.Fuel - flight.FuelFor(75)));
        });
        // Nobody can fly it, so it falls; and nobody of its own is fit to wreck it once it is down (AR47).
        Add("Everyone aboard asleep", (v, _) =>
        {
            foreach (Pawn pawn in v.AllPawnsAboard.ToList()) HealthUtility.TryAnesthetize(pawn);
        });
        Add("Every part mended", (v, comp) =>
        {
            foreach (VehicleComponent part in v.statHandler.components.ToList()) comp.RestorePart(part, 1f);
        });
        Find.WindowStack.Add(new FloatMenu(options));
    }

    static IEnumerable<VehicleComponent> Controls(VehiclePawn v) =>
        v.statHandler.components.Where(p => p.props.categories?.Contains(VehicleStatDefOf.FlightControl) == true);

    static void SetControls(VehiclePawn v, CompPhobosVehicleSystems comp, float share)
    {
        foreach (VehicleComponent part in Controls(v).ToList()) comp.BreakPart(part, Mathf.Max(0f, part.HealthPercent - share));
    }
}
