using System.Collections.Generic;
using LudeonTK;
using Phobos.Framework.Debug;
using RimWorld;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A dev action for aircraft bought whole (Framework 0.925.0): one is flown in now, so the delivery can be watched without the wait, the
/// silver or a friend.</summary>
public static class AircraftSaleDebugActions
{
    [DebugAction(DebugCategory.Name, "Aircraft: one bought is flown in now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void FlyOneIn()
    {
        var options = new List<DebugMenuOption>();
        foreach (PhobosAircraftSaleDef def in DefDatabase<PhobosAircraftSaleDef>.AllDefsListForReading)
        {
            if (def.aircraft == null) continue;
            options.Add(new DebugMenuOption(def.aircraft.LabelCap, DebugMenuOptionMode.Action, () => Messages.Message(
                AircraftSales.SendForTrial(def, Find.CurrentMap) ? "A " + def.aircraft.label + " is sent for: it comes within seconds of unpausing, once nothing threatens the colony and it has somewhere to land."
                    : "Nobody could fly it in: no faction with industry is at peace with you.", MessageTypeDefOf.NeutralEvent, historical: false)));
        }
        if (options.Count == 0) Messages.Message("No aircraft is sold whole: no sale is defined.", MessageTypeDefOf.RejectInput, historical: false);
        else Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
    }
}
