using Phobos.Framework.Interface;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What an aircraft weighs now against the heaviest it is built to take off at, as one row of the Systems tab in Engineer mode (Framework 0.995.0; the
/// owner's card of 30 Dec 2026). It asks for the two figures and no vehicle, so the row can be drawn without the game (tools/Previews).
/// </summary>
public static class AircraftWeightRow
{
    /// <summary>Draws it and moves the caller's y on; yellow while it weighs more than the heaviest.</summary>
    public static void Draw(ref float y, float x, float width, double kilograms, double heaviest)
    {
        Rect row = PhobosWidgets.FigureRow(ref y, x, width, "PhobosVehicleSystems_SysRowWeight".Translate(),
            "PhobosVehicleSystems_SysWeightOf".Translate(kilograms.ToString("N0").Named("MASS"), heaviest.ToString("N0").Named("MOST")).Resolve(),
            colour: kilograms > heaviest ? PhobosWidgets.Caution : null);
        TooltipHandler.TipRegion(row, "PhobosVehicleSystems_SysRowWeightTip".Translate());
    }
}
