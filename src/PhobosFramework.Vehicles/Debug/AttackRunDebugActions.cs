using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Debug;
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
}
