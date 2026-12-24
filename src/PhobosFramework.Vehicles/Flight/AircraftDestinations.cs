using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools.Targeting;
using Vehicles;
using Vehicles.Compatibility;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The world map's destinations for an aircraft whose author closed all ground to it, and a reason wherever an aircraft has none
/// (Framework 0.582.0; the owner's report of 10 Dec 2026: the C-17 refused every town and open tile with only a sound; the owner's card the
/// same day, "Add the choices"). The decision is <see cref="AircraftDestinationRule"/>; this reads the game for it. Record:
/// docs/development/aircraft-destinations.md.
/// </summary>
public static class AircraftDestinations
{
    /// <summary>
    /// What the target is: a tile with nothing on it, a town, a place with a map, or a mark with none (the owner's report of 14 Dec 2026: the
    /// C-17 could not land at a relay mast). As Vehicle Framework sorts them: what is not a map's place is landed on as its tile, unless it is
    /// in space, where Vehicle Framework offers nothing; a map's place with no map yet that Vehicle Framework will not land in (the owner's
    /// report of 16 Dec 2026: Medieval 2's travelling merchant's guild) is a place with no way in.
    /// </summary>
    public static DestinationKind Kind(GlobalTargetInfo target) => target.WorldObject switch
    {
        null => DestinationKind.OpenTile,
        Settlement => DestinationKind.Town,
        { } mark when mark.def.GetModExtension<SpaceObjectDefModExtension>() != null => DestinationKind.OtherPlace,
        MapParent { HasMap: false } place when !AerialVehicleCompatibility.CanLandIn(place) => DestinationKind.PlaceNoWayIn,
        MapParent => DestinationKind.OtherPlace,
        _ => DestinationKind.MarkOnTile,
    };

    /// <summary>Whether the world's own ground is open at the tile: not mountains or water, and not in orbit.</summary>
    public static bool WorldGroundOpen(PlanetTile tile) =>
        tile.Valid && tile.LayerDef is { isSpace: false } && !Find.World.Impassable(tile);

    /// <summary>Whether a place was left too lately to go back in yet (the game's own entry cooldown).</summary>
    public static bool TooSoon(GlobalTargetInfo target) => target.WorldObject is MapParent parent && parent.EnterCooldownBlocksEntering();

    /// <summary>The destinations this aircraft is given at the target on top of Vehicle Framework's own, if any.</summary>
    public static IEnumerable<ArrivalOption> Extra(VehiclePawn vehicle, GlobalTargetInfo target)
    {
        if (vehicle.Faction != Faction.OfPlayer || !target.IsValid) yield break;
        DestinationKind kind = Kind(target);
        var parent = target.WorldObject as MapParent;
        var town = target.WorldObject as Settlement;
        DestinationAdd add = AircraftDestinationRule.Add(
            VehicleSystemsMod.Settings.aircraftLandAnywhere,
            kind,
            hasMap: parent is { HasMap: true },
            aircraftGroundOpen: WorldVehiclePathGrid.Instance.Passable(target.Tile, vehicle.VehicleDef),
            worldGroundOpen: WorldGroundOpen(target.Tile),
            attackable: town is { Spawned: true, Attackable: true },
            tooSoon: TooSoon(target));
        switch (add)
        {
            case DestinationAdd.AttackTown:
                NamedArgument place = town!.LabelCap.Named("PLACE");
                if (vehicle.CompVehicleLauncher.ControlInFlight)
                    yield return new ArrivalOption("PhobosVehicleSystems_DestinationAttackPick".Translate(place),
                        new ArrivalAction_AttackSettlement(vehicle, AerialVehicleArrivalModeDefOf.TargetedLanding));
                yield return new ArrivalOption("PhobosVehicleSystems_DestinationAttackEdge".Translate(place),
                    new ArrivalAction_AttackSettlement(vehicle, AerialVehicleArrivalModeDefOf.EdgeDrop));
                yield return new ArrivalOption("PhobosVehicleSystems_DestinationAttackCentre".Translate(place),
                    new ArrivalAction_AttackSettlement(vehicle, AerialVehicleArrivalModeDefOf.CenterDrop));
                Seen.Note("aircraft.destination-added", vehicle, variant: "attack");
                break;
            case DestinationAdd.LandBeside:
                yield return new ArrivalOption("PhobosVehicleSystems_DestinationLandBeside".Translate(target.WorldObject!.LabelCap.Named("PLACE")),
                    new ArrivalAction_LandToCaravan(vehicle));
                Seen.Note("aircraft.destination-added", vehicle, variant: "beside");
                break;
            case DestinationAdd.LandHere:
                yield return new ArrivalOption("PhobosVehicleSystems_DestinationLandHere".Translate(), new ArrivalAction_LandToCaravan(vehicle));
                Seen.Note("aircraft.destination-added", vehicle, variant: "land");
                break;
        }
    }

    /// <summary>The words for an aircraft that has nothing it can do at the target.</summary>
    public static string RefusalText(VehiclePawn vehicle, GlobalTargetInfo target)
    {
        NamedArgument who = vehicle.LabelShortCap.Named("VEHICLE");
        string placeLabel = target.WorldObject?.LabelCap ?? "";
        return AircraftDestinationRule.Refusal(Kind(target), WorldGroundOpen(target.Tile), TooSoon(target)) switch
        {
            DestinationRefusal.Ground => "PhobosVehicleSystems_DestinationNoGround".Translate(who).Resolve(),
            DestinationRefusal.TooSoon => "PhobosVehicleSystems_DestinationTooSoon".Translate(who, placeLabel.Named("PLACE")).Resolve(),
            DestinationRefusal.OpenGround => "PhobosVehicleSystems_DestinationNoOpenGround".Translate(who).Resolve(),
            _ => "PhobosVehicleSystems_DestinationNothing".Translate(who, placeLabel.Named("PLACE")).Resolve(),
        };
    }
}

/// <summary>
/// Adds the attack and the landing Vehicle Framework leaves out for an aircraft whose own rule closes every tile (a postfix on its arrival
/// choices, which no launch protocol overrides). Ahead of the other postfixes (priority High), so an author's mode that replaces the whole list
/// (the C-17's Airdrop mode) still replaces ours, and a fixed-wing filter judges ours as it judges Vehicle Framework's.
/// </summary>
[HarmonyPatch(typeof(LaunchProtocol), nameof(LaunchProtocol.GetArrivalOptions), typeof(GlobalTargetInfo))]
[HarmonyPriority(Priority.High)]
public static class Patch_GetArrivalOptions_AircraftDestinations
{
    public static void Postfix(LaunchProtocol __instance, GlobalTargetInfo target, ref IEnumerable<ArrivalOption> __result)
    {
        if (__instance.Vehicle is not { } vehicle || __result == null) return;
        List<ArrivalOption> extra = AircraftDestinations.Extra(vehicle, target).ToList();
        if (extra.Count > 0) __result = __result.Concat(extra).ToList();
    }
}

/// <summary>
/// Never a silent refusal on the world map (the shared rule, Framework 0.582.0). Vehicle Framework's destination check passes a target it has
/// no choice for, with no words, and its click then refuses with only a sound. Here such a target fails with the reason instead, shown beside
/// the mouse. Its check leaves no words only when it has no choice (one choice gives its label, more give "click to see"), so the choices are
/// counted again only then.
/// </summary>
[HarmonyPatch(typeof(CompVehicleLauncher), nameof(CompVehicleLauncher.CanTarget))]
public static class Patch_CanTarget_SayWhy
{
    public static void Postfix(CompVehicleLauncher __instance, GlobalTargetInfo target, ref TargetValidation __result)
    {
        if (!__result.isValid && target.IsValid && Seen.On) NoteWords(__instance.Vehicle, __result);
        if (!__result.isValid || !__result.Tooltip.NullOrEmpty() || !target.IsValid) return;
        if (__instance.Vehicle is not { } vehicle || vehicle.Faction != Faction.OfPlayer) return;
        if (__instance.OptionsAt(target).Any()) return;
        __result = TargetValidation.Failed with { Tooltip = AircraftDestinations.RefusalText(vehicle, target) };
        if (Seen.Wants("aircraft.destination-refused-why", vehicle)) Seen.Note("aircraft.destination-refused-why", vehicle, variant: AircraftDestinations.Kind(target).ToString());
        if (Seen.On) NoteWords(vehicle, __result);
    }

    /// <summary>Test row 2202: every place refused, by Vehicle Framework or here, shows a reason in words.</summary>
    static void NoteWords(VehiclePawn? vehicle, TargetValidation refused)
    {
        if (vehicle?.Faction != Faction.OfPlayer) return;
        bool said = !refused.Tooltip.NullOrEmpty();
        if (Seen.WantsResult("aircraft.refusal-in-words", said, vehicle)) Seen.Result("aircraft.refusal-in-words", said, vehicle, refused.Tooltip);
    }
}
