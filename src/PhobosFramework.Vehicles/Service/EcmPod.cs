using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Jamming the radars that aim at one aircraft: the self-protection jamming pod (Framework 0.226.0; owner, 22 Nov 2026: "self-protection pod"; docs/development/ea6b-prowler.md, step 3): a
/// fitting for any aircraft that deceives fire-control radars aimed at it. A personal bubble, not a field: on a map, an automated turret's
/// shot at the aircraft misses by the rules' chance (AirborneEvasion adds it to any dodge the aircraft has); on the world map, an air
/// defence hits it less often and takes longer to lock on (AirCombat's factors). Manned guns, aimed by eye, are not fooled. It works while its
/// pylon stands and its load has power (Framework 0.334.0, the fittings audit: before, it jammed on a flat battery or with its load shed);
/// the load draws only in the air. An aircraft with radar jammers of her own (the stat Phobos_RadarJammers, Framework 0.1010.0; the AC-130U's two from
/// new) has the same protection without a pod, and a pod adds nothing while they work.
/// </summary>
public static class EcmPod
{
    public const string Ability = "EcmPod";

    /// <summary>The load an aircraft's loadout names for radar jammers of her own.</summary>
    public const string BuiltInLoad = "radarJammers";

    /// <summary>The part they sit in, by role, and how sound it must be: the avionics' own working share.</summary>
    const string BuiltInRole = "Avionics";

    static PhobosAirCombatRulesDef Rules => PhobosAirCombatRulesDef.Current<PhobosAirCombatRulesDef>();

    /// <summary>Whether this aircraft jams now: her own jammers work, or her pod does (fitted, its pylon standing). Either needs its load's power
    /// (another faction's aircraft, or one ticked at less than full detail, is never refused for that: LoadPowers).</summary>
    public static bool Works(VehiclePawn? vehicle) =>
        AirCombat.Systems(vehicle) is { Usable: true } systems && (OwnWork(systems) || systems.Fittings.GrantsPowered(Ability));

    static bool OwnWork(CompPhobosVehicleSystems systems) =>
        HasOwn(systems.Vehicle) && systems.PartEfficiency(BuiltInRole, 1f) >= AirCombat.WorkingFrom && systems.LoadPowers(BuiltInLoad);

    static bool HasOwn(VehiclePawn vehicle) => vehicle.GetStatValue(AircraftUpgradeDefOf.Phobos_RadarJammers) > 0f;

    /// <summary>The chance her jamming makes this shot miss: only a turret that aims by itself (no one mans it).</summary>
    public static float ChanceAgainst(VehiclePawn vehicle, Thing? launcher)
    {
        if (launcher is not Building_Turret turret || turret.GetComp<CompMannable>() != null) return 0f;
        if (!Works(vehicle))
        {
            // Seen in play (Framework 0.334.0, row 649): a pod on its pylon, or jammers of her own, silent for want of power.
            if (Seen.Wants("aircraft.ecm-pod", vehicle, "unpowered") && AirCombat.Systems(vehicle) is { Usable: true } systems
                && (systems.Fittings.Grants(Ability) || HasOwn(vehicle)))
                Seen.Note("aircraft.ecm-pod", vehicle, turret.LabelShort, "unpowered");
            return 0f;
        }
        // Her own jammers are a case apart from a pod's (Framework 0.1010.0, row 3827).
        string how = Seen.On && AirCombat.Systems(vehicle) is { } jamming && OwnWork(jamming) ? "own-jammed" : "jammed";
        if (Seen.Wants("aircraft.ecm-pod", vehicle, how)) Seen.Note("aircraft.ecm-pod", vehicle, turret.LabelShort, how);
        return Rules.ecmPodMissChance;
    }
}
