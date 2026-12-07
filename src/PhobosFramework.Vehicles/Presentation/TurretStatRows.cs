using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What a vehicle's gun fires, said where players look (the owner's screenshots of 8 Dec 2026: calibres and rates were hidden).
/// Vehicle Framework's info card gives each gun a section whose "Description" and "Firing Modes" rows carry their text only in the
/// hover pane (VehicleTurretDef.SpecialDisplayStats, read in its source of 18 Nov 2026), so the calibre and the rate of fire were never
/// seen at a glance; and an upgrade that adds a gun said only what its author wrote. This reads every turret, any author's: its
/// ammunition (Combat Extended's ammunition set where the turret names one, else the things it is loaded with) and its fastest rate,
/// by Vehicle Framework's own rule for the rate it shows on hover.
/// </summary>
public static class GunFacts
{
    static readonly System.Type? AmmoSetType = AccessTools.TypeByName("CombatExtended.AmmoSetDef");

    /// <summary>What the gun fires, as players read it, with the Defs to link to; null when the turret names nothing.</summary>
    public static string? Ammunition(VehicleTurretDef def, List<Def> links)
    {
        CETurretDataDefModExtension? ce = def.GetModExtension<CETurretDataDefModExtension>();
        Def? set = ce?._ammoSet;
        if (set == null && ce?.ammoSet != null && AmmoSetType != null)
            set = GenDefDatabase.GetDefSilentFail(AmmoSetType, ce.ammoSet, false);
        if (set != null)
        {
            links.Add(set);
            return set.LabelCap;
        }
        List<ThingDef>? things = def.ammunition?.AllowedThingDefs?.ToList();
        if (things.NullOrEmpty()) return null;
        links.AddRange(things!);
        string names = string.Join(", ", things!.Select(t => t.LabelCap.ToString()));
        // Vehicle Framework's generic ammunition: rounds made from a material (steel), not a cartridge of its own.
        return def.genericAmmo ? "PhobosGuns_MadeFrom".Translate(names.Named("MATERIAL")).ToString() : names;
    }

    /// <summary>The fastest of the gun's fire modes, in rounds a minute, rounded as Vehicle Framework rounds it on hover.</summary>
    public static int TopRoundsPerMinute(VehicleTurretDef def)
    {
        int top = 0;
        foreach (FireMode mode in def.fireModes)
        {
            int rpm = mode.shotsPerBurst.TrueMax > 1 ? mode.RoundsPerMinute : Mathf.RoundToInt(60f / (def.warmUpTimer + def.reloadTimer));
            if (rpm > top) top = rpm;
        }
        return VehicleTurretDef.RoundsPerMinuteRounded(top);
    }

    /// <summary>One line for an upgrade that adds this gun: its ammunition, load, reach and rate.</summary>
    public static string UpgradeLine(VehicleTurretDef def)
    {
        string? ammo = Ammunition(def, new List<Def>());
        string rounds = def.magazineCapacity <= 0 ? "∞" : def.magazineCapacity.ToString("N0");
        string range = (def.maxRange <= 0 ? VehicleTurret.DefaultMaxRange : def.maxRange).ToString("F0");
        int rpm = TopRoundsPerMinute(def);
        return ammo != null
            ? "PhobosGuns_UpgradeLine".Translate(def.LabelCap.Named("GUN"), ammo.Named("AMMO"), rounds.Named("ROUNDS"), range.Named("RANGE"), rpm.Named("RPM"))
            : "PhobosGuns_UpgradeLineNoAmmo".Translate(def.LabelCap.Named("GUN"), rounds.Named("ROUNDS"), range.Named("RANGE"), rpm.Named("RPM"));
    }
}

/// <summary>Adds "Ammunition" and "Rate of fire" rows, with values shown, to each gun's section of the vehicle info card.</summary>
[HarmonyPatch(typeof(VehicleTurretDef), nameof(VehicleTurretDef.SpecialDisplayStats), typeof(int))]
public static class TurretStatRowsPatch
{
    /// <summary>Under Vehicle Framework's description (99999) and fire modes (99998), above its rotatable row (9000).</summary>
    const int AmmunitionPriority = 9500, RatePriority = 9400;

    public static IEnumerable<VehicleStatDrawEntry> Postfix(IEnumerable<VehicleStatDrawEntry> __result, VehicleTurretDef __instance, int displayOrder)
    {
        foreach (VehicleStatDrawEntry entry in __result) yield return entry;
        List<Def> links = new();
        if (GunFacts.Ammunition(__instance, links) is { } ammo)
            yield return new VehicleStatDrawEntry(__instance.LabelCap, displayOrder, "PhobosGuns_Ammunition".Translate(), ammo,
                "PhobosGuns_AmmunitionDesc".Translate(), AmmunitionPriority,
                hyperlinks: links.Select(d => new Dialog_InfoCard.Hyperlink(d)));
        if (!__instance.fireModes.NullOrEmpty())
            yield return new VehicleStatDrawEntry(__instance.LabelCap, displayOrder, "PhobosGuns_RateOfFire".Translate(),
                "PhobosGuns_RateOfFireValue".Translate(GunFacts.TopRoundsPerMinute(__instance).Named("RPM")),
                "PhobosGuns_RateOfFireDesc".Translate(), RatePriority);
    }
}

/// <summary>
/// Splits the info card's crew count into crew and passengers (the owner's screenshots of 8 Dec 2026: the Osprey read "Crew 27" for
/// three crew and 24 passengers). Vehicle Framework counts every seat as crew (VehicleDef.SpecialDisplayStats, read in its source of
/// 18 Nov 2026). Here a seat counts as crew when its role works something (a role with handling types: driving, a gun, a cannon) and
/// as a passenger when its role's key names it one ("passenger", "cabin"); every other seat is crew. Its row is found by its translated label, as Vehicle Framework gives it no other name: presentation only.
/// </summary>
[HarmonyPatch(typeof(VehicleDef), nameof(VehicleDef.SpecialDisplayStats), typeof(VehiclePawn))]
public static class CrewAndPassengerRowsPatch
{
    /// <summary>Vehicle Framework's crew row sits at 99995; passengers go just under it.</summary>
    const int CrewPriority = 99995, PassengerPriority = 99994;

    static bool IsPassengerRole(VehicleRole role) =>
        (role.key ?? "").IndexOf("passenger", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
        (role.key ?? "").IndexOf("cabin", System.StringComparison.OrdinalIgnoreCase) >= 0;

    public static IEnumerable<VehicleStatDrawEntry> Postfix(IEnumerable<VehicleStatDrawEntry> __result, VehicleDef __instance, VehiclePawn vehicle)
    {
        string crewLabel = "VF_CrewCount".Translate().CapitalizeFirst();
        foreach (VehicleStatDrawEntry entry in __result)
        {
            if (entry.LabelCap != crewLabel)
            {
                yield return entry;
                continue;
            }
            List<VehicleRole>? roles = vehicle?.handlers?.Select(h => h.role).ToList() ?? __instance.properties?.roles;
            if (roles.NullOrEmpty())
            {
                yield return entry;
                continue;
            }
            int crew = 0, passengers = 0;
            System.Text.StringBuilder crewSeats = new(), passengerSeats = new();
            foreach (VehicleRole role in roles!)
            {
                // A seat working nothing is a passenger only when its role says so: a crew chief or a loadmaster works no handling type
                // until a gun is fitted, yet is crew.
                bool works = role.HandlingTypes != HandlingType.None || !IsPassengerRole(role);
                if (works) crew += role.Slots; else passengers += role.Slots;
                (works ? crewSeats : passengerSeats).AppendLine($"x{role.Slots}  {role.label}");
            }
            yield return new VehicleStatDrawEntry(entry.CategoryLabel, entry.CategoryDisplayOrder, crewLabel, crew.ToString(),
                "PhobosVehicleCard_CrewDesc".Translate() + "\n\n" + crewSeats, CrewPriority);
            if (passengers > 0)
                yield return new VehicleStatDrawEntry(entry.CategoryLabel, entry.CategoryDisplayOrder, "PhobosVehicleCard_Passengers".Translate(),
                    passengers.ToString(), "PhobosVehicleCard_PassengersDesc".Translate() + "\n\n" + passengerSeats, PassengerPriority);
        }
    }
}

/// <summary>
/// Adds each added gun's line to the description of every upgrade that adds a gun, in every author's upgrade tree, once at start-up:
/// Vehicle Framework's upgrade tab, its hover and our fittings window all show an upgrade's description.
/// </summary>
[StaticConstructorOnStartup]
public static class GunUpgradeLines
{
    static GunUpgradeLines()
    {
        foreach (UpgradeTreeDef tree in DefDatabase<UpgradeTreeDef>.AllDefsListForReading)
        {
            if (tree.nodes == null) continue;
            foreach (UpgradeNode node in tree.nodes)
            {
                if (node.upgrades == null) continue;
                List<string> lines = new();
                foreach (Upgrade upgrade in node.upgrades)
                {
                    if (upgrade is not TurretUpgrade { turrets: { } turrets }) continue;
                    foreach (VehicleTurret turret in turrets)
                        if (turret?.def != null) lines.Add(GunFacts.UpgradeLine(turret.def));
                }
                if (lines.Count > 0) node.description = (node.description.NullOrEmpty() ? "" : node.description + "\n\n") + string.Join("\n", lines);
            }
        }
    }
}
