using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using RimWorld;

namespace Phobos.Framework.Incidents;

/// <summary>
/// Whether a faction's raids may come with vehicles under VehicleRaid Framework (Framework 0.534.0; VR2 in
/// docs/development/vehicleraid-tie-in.md, on the owner's word of 8 Dec 2026, as a soft dependency). Its vehicles ride inside the game's own
/// raids, chosen when the raid arrives: a faction it has vehicles set for gets some, at its own chance (its "raid vehicle chance", 35% by
/// default). Our warnings hold a raid before that, so they can say only that this faction may bring them, never that it will.
/// Read by name from its 28 Nov 2026 build (VehicleRaidFramework/VRF_Mod.cs Settings; VRF_ModSettings.cs GetFactionConfig line 79,
/// RaidVehicleSpawnChance line 50; VRF_NaturalRaidFactionConfig.vehicleEntries): nothing references its assembly, and without the mod every
/// lookup is null and this answers false.
/// <para>Cost: one type lookup the first time; then, once per warning, one search of its short list of faction settings.</para>
/// </summary>
public static class RaidVehicles
{
    static bool read;
    static PropertyInfo? settings;
    static MethodInfo? factionConfig;
    static FieldInfo? chance, entries;

    static bool Ready()
    {
        if (!read)
        {
            read = true;
            settings = AccessTools.Property(AccessTools.TypeByName("VehicleRaidFramework.VRF_Mod"), "Settings");
            if (settings != null)
            {
                factionConfig = AccessTools.Method("VehicleRaidFramework.VRF_ModSettings:GetFactionConfig", new[] { typeof(string) });
                chance = AccessTools.Field("VehicleRaidFramework.VRF_ModSettings:RaidVehicleSpawnChance");
                entries = AccessTools.Field("VehicleRaidFramework.VRF_NaturalRaidFactionConfig:vehicleEntries");
                if (factionConfig == null || chance == null || entries == null)
                {
                    FrameworkMod.Logger.WarnOnce("VehicleRaid Framework's raid settings have changed: warnings no longer say a raid may bring vehicles.");
                    settings = null;
                }
            }
        }
        return settings != null;
    }

    /// <summary>Whether this faction's raids may bring vehicles now: VehicleRaid Framework is on, has vehicles set for it, and a chance above nothing.</summary>
    public static bool MayBring(Faction? faction)
    {
        if (faction == null || !Ready()) return false;
        try
        {
            object? all = settings!.GetValue(null);
            if (all == null || chance!.GetValue(all) is not float odds || odds <= 0f) return false;
            object? config = factionConfig!.Invoke(all, new object[] { faction.def.defName });
            return config != null && entries!.GetValue(config) is ICollection { Count: > 0 };
        }
        catch (Exception)
        {
            return false;
        }
    }
}
