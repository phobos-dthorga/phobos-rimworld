using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The weapons a vehicle's info card left out (Framework 0.1058.0; the owner's screenshots of 1 Jan 2027: the Spooky II's card named no munition).
/// Vehicle Framework lists only the guns mounted now (VehicleDef.SpecialDisplayStats, read in its source of 18 Nov 2026), so a vehicle whose guns are all
/// upgrades showed none, and what hangs on an aircraft's stations was never shown. This adds two sections, for any author's vehicles: the guns its
/// upgrades would add and are not on it yet, and its stations with what hangs there and what fits. A gun once fitted has Vehicle Framework's own section.
/// Presentation only; worked out when the card opens.
/// </summary>
[HarmonyPatch(typeof(VehicleDef), nameof(VehicleDef.SpecialDisplayStats), typeof(VehiclePawn))]
public static class WeaponCardRowsPatch
{
    /// <summary>How far under the mounted guns' sections, which Vehicle Framework numbers one by one from its own, these two stand.</summary>
    const int GunsBelow = 200, StationsBelow = 201;
    /// <summary>The first row's place in its section; each later one is one lower, so they keep the design's order.</summary>
    const int FirstRow = 1000;

    public static IEnumerable<VehicleStatDrawEntry> Postfix(IEnumerable<VehicleStatDrawEntry> __result, VehicleDef __instance, VehiclePawn vehicle)
    {
        foreach (VehicleStatDrawEntry entry in __result) yield return entry;
        foreach (VehicleStatDrawEntry entry in GunsToFit(__instance, vehicle)) yield return entry;
        foreach (VehicleStatDrawEntry entry in Stations(__instance, vehicle)) yield return entry;
    }

    static IEnumerable<VehicleStatDrawEntry> GunsToFit(VehicleDef def, VehiclePawn? vehicle)
    {
        CompUpgradeTree? tree = vehicle?.CompUpgradeTree;
        if (def.GetCompProperties<CompProperties_UpgradeTree>()?.def?.nodes is not { } nodes) yield break;
        string section = "PhobosVehicleCard_GunsToFit".Translate();
        int order = VehicleStatCategoryDefOf.VehicleTurrets.displayOrder + GunsBelow, row = FirstRow;
        foreach (UpgradeNode node in nodes)
        {
            if (node.upgrades.NullOrEmpty() || tree?.NodeUnlocked(node) == true) continue;
            List<VehicleTurretDef> guns = node.upgrades.OfType<TurretUpgrade>().Where(static u => u.turrets != null).SelectMany(static u => u.turrets)
                .Select(static t => t?.def).OfType<VehicleTurretDef>().Distinct().ToList();
            foreach (VehicleTurretDef gun in guns)
            {
                var links = new List<Def>();
                string ammunition = GunFacts.Ammunition(gun, links) ?? gun.LabelCap.ToString();
                // An upgrade is known by its own name; one that adds several kinds of gun, by each gun's.
                string label = guns.Count == 1 && !node.label.NullOrEmpty() ? node.label : gun.LabelCap.ToString();
                string how = tree?.NodeUnlocking == node ? "PhobosVehicleCard_BeingFitted".Translate() : "PhobosVehicleCard_NotFitted".Translate();
                yield return new VehicleStatDrawEntry(section, order, label, ammunition, how + "\n\n" + GunFacts.UpgradeLine(gun), row--,
                    hyperlinks: links.Select(static d => new Dialog_InfoCard.Hyperlink(d)).ToList());
            }
        }
    }

    static IEnumerable<VehicleStatDrawEntry> Stations(VehicleDef def, VehiclePawn? vehicle)
    {
        if (def.GetCompProperties<CompProperties_PhobosStores>()?.stations is not { Count: > 0 } all) yield break;
        CompPhobosStores? stores = vehicle?.GetComp<CompPhobosStores>();
        string section = "PhobosVehicleCard_Stations".Translate();
        int order = VehicleStatCategoryDefOf.VehicleTurrets.displayOrder + StationsBelow, row = FirstRow;
        foreach (StationSpec spec in all)
        {
            bool there = stores?.Specs.Contains(spec) ?? spec.needs == null;
            string value = !there ? "PhobosVehicleCard_NeedsUpgrade".Translate().ToString()
                : stores?.Station(spec.key) is { Store: { } hung } station
                    ? "PhobosStoresScreen_HoldsMany".Translate(station.Count.Named("COUNT"), hung.LabelCap.Named("STORE")).ToString()
                    : "PhobosStoresScreen_Empty".Translate().ToString();
            List<(ThingDef Store, int Most)> fits = Fitting(spec);
            var words = new StringBuilder("PhobosVehicleCard_StationHolds".Translate(spec.mostKilograms.ToString("N0").Named("MOST")));
            foreach ((ThingDef store, int most) in fits)
                words.Append("\n  ").Append("PhobosStoresScreen_HoldsMany".Translate(most.Named("COUNT"), store.LabelCap.Named("STORE")));
            yield return new VehicleStatDrawEntry(section, order, spec.label, value, words.ToString(), row--,
                hyperlinks: fits.Select(static f => new Dialog_InfoCard.Hyperlink(f.Store)).ToList());
        }
    }

    /// <summary>Every store that goes on a station, with the most of it, by the load screen's own rule.</summary>
    static List<(ThingDef Store, int Most)> Fitting(StationSpec spec)
    {
        var fits = new List<(ThingDef, int)>();
        foreach (ThingDef store in StoreCatalogue.All)
        {
            (StoreFit fit, int most) = CompPhobosStores.FitOf(spec, store);
            if (fit == StoreFit.Fits && most > 0) fits.Add((store, most));
        }
        return fits;
    }
}
