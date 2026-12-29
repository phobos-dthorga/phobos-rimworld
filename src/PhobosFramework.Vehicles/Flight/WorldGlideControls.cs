using System;
using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Kit;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The buttons of an aircraft gliding between places (Framework 0.979.0; AM1 in docs/development/airmanship.md): where it sets down may be chosen on the
/// world map, inside a ring as far as it glides; and every order it cannot carry out with no engine stays in view, greyed. Presentation only: each hands
/// the order to <see cref="WorldGlide"/>.
/// </summary>
public static class WorldGlideControls
{
    static Texture2D PointIcon => SystemIcons.For("Phobos/VehicleSystems/Flight/PointDown");

    /// <summary>Choose where it sets down.</summary>
    public static Gizmo Point(AerialVehicleInFlight flight) => new Command_Action
    {
        defaultLabel = "PhobosGlide_Point".Translate().Resolve(),
        defaultDesc = "PhobosGlide_PointDesc".Translate(flight.Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
        icon = PointIcon,
        action = () => Pick(flight),
    };

    static void Pick(AerialVehicleInFlight flight)
    {
        CameraJumper.TryJump(CameraJumper.GetWorldTarget(new GlobalTargetInfo(flight)));
        Find.WorldTargeter.BeginTargeting(target => WorldGlide.Point(flight, target.Tile), canTargetTiles: true, mouseAttachment: PointIcon,
            closeWorldTabWhenFinished: false, onUpdate: () => DrawReach(flight), extraLabelGetter: target => Label(flight, target.Tile));
    }

    /// <summary>What the tile under the mouse would mean: how far it is, whose ground, and what it costs; or why it cannot be.</summary>
    static TaggedString Label(AerialVehicleInFlight flight, PlanetTile tile)
    {
        if (!tile.Valid || flight.Destroyed) return "";
        if (WorldGlide.PointRefusal(flight, tile) is { } refused) return refused.CapitalizeFirst().Colorize(KitColours.Bad);
        string label = "PhobosGlide_PointHere".Translate(WorldPlaces.DistanceText(WorldGlide.TilesBetween(flight.DrawPos, Find.WorldGrid.GetTileCenter(tile))).Named("DISTANCE")).Resolve();
        if (WorldGlide.Warning(tile) is { } warning) label += "\n" + warning.Colorize(KitColours.Caution);
        return WorldGlide.CostWords(flight.Vehicle, tile) is { } cost ? label + "\n" + cost : label;
    }

    /// <summary>A dashed ring as far as it glides now, over ground as high as what lies beneath it.</summary>
    static void DrawReach(AerialVehicleInFlight flight)
    {
        if (WorldGlide.Of(flight) is not { } glide) return;
        double reach = GlideRule.ReachTiles(glide.MetresNow(flight), TileAir.ElevationMetres(FlightPlace.TileUnder(flight)), glide.Figure)
            / Math.Max(1f, WorldPlaces.TilesOfAngle(1f));
        if (reach <= 0) return;
        Vector3 centre = flight.DrawPos.normalized * Find.WorldGrid.Surface.Radius;
        KitGlobe.Loop(centre, Vector3.up, _ => reach, KitGlobe.LineMaterial(KitColours.Caution), 0.6f, KitLinePattern.Dashed);
        KitGlobe.Mark(new KitGlobeMark(typeof(WorldGlideControls), KitGlobe.PointFrom(centre, Vector3.up, 0, reach), PlanetTile.Invalid)
        {
            Shape = KitMarkShape.Beside, Colour = KitColours.Caution, Label = "PhobosGlide_Ring".Translate().Resolve(), LabelShow = KitLabelShow.Always, ReadOnly = true,
        });
    }

    /// <summary>The same buttons, those that need an engine greyed with why while it glides.</summary>
    public static IEnumerable<Gizmo> Greyed(AerialVehicleInFlight flight, IEnumerable<Gizmo> gizmos)
    {
        string? why = Refusal(flight.Vehicle);
        foreach (Gizmo gizmo in gizmos)
        {
            if (why != null) gizmo.Disable(why);
            yield return gizmo;
        }
    }

    /// <summary>Why it takes no order that needs an engine, or null.</summary>
    public static string? Refusal(VehiclePawn? vehicle) =>
        WorldGlide.Of(vehicle) == null ? null : "PhobosGlide_RefuseGliding".Translate(vehicle!.LabelShort.Named("VEHICLE")).Resolve();
}

/// <summary>
/// The speed of an aircraft gliding between places: its own gliding speed, whatever it cruises at, carries or burns (Framework 0.979.0). Vehicle Framework
/// reads it once, as it is sent on its way. Last, so nothing scales it afterwards. A postfix.
/// </summary>
[HarmonyPatch(typeof(CompVehicleLauncher), nameof(CompVehicleLauncher.FlightSpeed), MethodType.Getter)]
[HarmonyPriority(Priority.Last)]
public static class Patch_FlightSpeed_Glide
{
    public static void Postfix(CompVehicleLauncher __instance, ref float __result)
    {
        if (WorldGlide.Of(__instance.Vehicle) is { } glide) __result = (float)GlideRule.FlightSpeed(glide.MetresPerSecond);
    }
}

/// <summary>An engine that has stopped burns nothing (Framework 0.979.0): Vehicle Framework spends this share of its fuel every tick in flight. Last, as above.
/// A postfix.</summary>
[HarmonyPatch(typeof(CompVehicleLauncher), nameof(CompVehicleLauncher.FuelConsumptionWorldMultiplier), MethodType.Getter)]
[HarmonyPriority(Priority.Last)]
public static class Patch_FlightFuel_Glide
{
    public static void Postfix(CompVehicleLauncher __instance, ref float __result)
    {
        if (WorldGlide.Of(__instance.Vehicle) != null) __result = 0f;
    }
}

/// <summary>The Launch button of an aircraft gliding between places, greyed with why (Framework 0.979.0): it would send it off as if its engines ran. Last,
/// so it is the reason shown. A postfix.</summary>
[HarmonyPatch(typeof(CompVehicleLauncher), nameof(CompVehicleLauncher.CanLaunchWithCargoCapacity))]
[HarmonyPriority(Priority.Last)]
public static class Patch_CanLaunch_Glide
{
    public static void Postfix(CompVehicleLauncher __instance, ref bool __result, ref string disableReason)
    {
        if (WorldGlideControls.Refusal(__instance.Vehicle) is not { } why) return;
        __result = false;
        disableReason = why;
    }
}
