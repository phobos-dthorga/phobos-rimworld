using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>The searchlight's two buttons (slice 29 of the 6 Dec 2026 round, FDP9): turn it onto a spot or a person, and back ahead. They
/// only ask <see cref="Searchlight"/>, which decides.</summary>
public static class SearchlightButtons
{
    const string Icon = "Phobos/VehicleSystems/Fittings/Searchlight";

    public static IEnumerable<Gizmo> For(CompPhobosVehicleSystems comp)
    {
        Searchlight spot = comp.Spot;
        var aim = new Command_Target
        {
            defaultLabel = "PhobosSearchlight_AimButton".Translate(),
            defaultDesc = "PhobosSearchlight_AimButtonDesc".Translate(),
            icon = SystemIcons.For(Icon),
            targetingParams = new TargetingParameters { canTargetLocations = true, canTargetPawns = true, canTargetBuildings = true, mapObjectTargetsMustBeAutoAttackable = false },
            action = target => spot.AimAt(target),
        };
        if (spot.AimRefusal() is { } why) aim.Disable(why);
        yield return aim.In(BarFamilyDefOf.PhobosBar_Switches, "light.aim");
        if (!spot.Aim.IsValid) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosSearchlight_AheadButton".Translate(),
            defaultDesc = "PhobosSearchlight_AheadButtonDesc".Translate(),
            icon = SystemIcons.For(Icon),
            action = spot.ClearAim,
        }.In(BarFamilyDefOf.PhobosBar_Switches, "light.ahead");
    }
}
