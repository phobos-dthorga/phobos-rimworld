using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Potemkin Villager's own flare dispensers, read by name (Framework 0.480.0; ACM16 and ACM17 in docs/development/aircraft-countermeasures.md;
/// the owner's card of 6 Dec 2026, "One stock: his"). On the Prowler, Hind, Mongoose, Chinook, Caracal and Griffon, and from Framework
/// 0.736.1 the Harrier, A-10 and Su-25, once his suite or
/// dispenser upgrade is fitted, his flares are the aircraft's one stock: our magazine is not offered (its cartridges go back to the cargo), our
/// map button is hidden, his map flares stay his, and our world-map side (he has none) reads and spends his count. Without his suite fitted,
/// ours are offered as before.
/// <para>Each of his four mods carries its own copy of the dispenser, alike in shape: a public int field <c>flares</c>, a bool property
/// <c>Installed</c> (his upgrade node fitted) and a <c>flaresPerSalvo</c> on its properties. Read 6 Dec 2026 from the source shipped in each
/// mod's folder (Mi24HindHelicopter, MongooseAttackHelicopter, EA6BProwler and TransportHelicopters, each <c>CompFlareDispenser</c>); every
/// lookup names its type and member in full, so <c>scripts/check-targets.py</c> checks them. A suite whose members are not found is left
/// alone: the aircraft keeps ours.</para>
/// <para>Cost: one look through an aircraft's comps the first time its Def is asked about, then a dictionary read; reading or spending his
/// count is a field read or write.</para>
/// </summary>
public static class AuthorFlares
{
    sealed class Suite
    {
        public Type Comp = null!;
        public FieldInfo Flares = null!;
        public MethodInfo Installed = null!;
        public FieldInfo PerSalvo = null!;
    }

    static List<Suite>? suites;
    static readonly Dictionary<ThingDef, int> compIndex = new();

    static List<Suite> Suites => suites ??= Find();

    static List<Suite> Find()
    {
        var found = new List<Suite>();
        Add(found, AccessTools.TypeByName("Mi24HindHelicopter.CompFlareDispenser"), AccessTools.Field("Mi24HindHelicopter.CompFlareDispenser:flares"),
            AccessTools.PropertyGetter("Mi24HindHelicopter.CompFlareDispenser:Installed"),
            AccessTools.Field("Mi24HindHelicopter.CompProperties_FlareDispenser:flaresPerSalvo"));
        Add(found, AccessTools.TypeByName("MongooseAttackHelicopter.CompFlareDispenser"), AccessTools.Field("MongooseAttackHelicopter.CompFlareDispenser:flares"),
            AccessTools.PropertyGetter("MongooseAttackHelicopter.CompFlareDispenser:Installed"),
            AccessTools.Field("MongooseAttackHelicopter.CompProperties_FlareDispenser:flaresPerSalvo"));
        Add(found, AccessTools.TypeByName("EA6BProwler.CompFlareDispenser"), AccessTools.Field("EA6BProwler.CompFlareDispenser:flares"),
            AccessTools.PropertyGetter("EA6BProwler.CompFlareDispenser:Installed"),
            AccessTools.Field("EA6BProwler.CompProperties_FlareDispenser:flaresPerSalvo"));
        Add(found, AccessTools.TypeByName("TransportHelicopters.CompFlareDispenser"), AccessTools.Field("TransportHelicopters.CompFlareDispenser:flares"),
            AccessTools.PropertyGetter("TransportHelicopters.CompFlareDispenser:Installed"),
            AccessTools.Field("TransportHelicopters.CompProperties_FlareDispenser:flaresPerSalvo"));
        // The Harrier and the A-10 and Su-25 gained his dispenser on 9 Dec 2026 (read 17 Dec 2026 from the source in each mod's folder,
        // AV8BHarrier/Flares and A10Warthog/Flares): the same shape. Supplemental Framework swaps the A-10's for its own (below) while its
        // flare takeover is on, and leaves the Harrier's alone (its TypeSwap list of 9 Dec 2026).
        Add(found, AccessTools.TypeByName("AV8BHarrier.CompFlareDispenser"), AccessTools.Field("AV8BHarrier.CompFlareDispenser:flares"),
            AccessTools.PropertyGetter("AV8BHarrier.CompFlareDispenser:Installed"),
            AccessTools.Field("AV8BHarrier.CompProperties_FlareDispenser:flaresPerSalvo"));
        Add(found, AccessTools.TypeByName("A10Warthog.CompFlareDispenser"), AccessTools.Field("A10Warthog.CompFlareDispenser:flares"),
            AccessTools.PropertyGetter("A10Warthog.CompFlareDispenser:Installed"),
            AccessTools.Field("A10Warthog.CompProperties_FlareDispenser:flaresPerSalvo"));
        // The C-130 and C-295 carry the C-130 mod's own (Framework 0.737.0; read 17 Dec 2026 from a decompile of its 16 Dec build, the same
        // shape), which Supplemental Framework swaps for its own only while its flare takeover is on.
        Add(found, AccessTools.TypeByName("C130Hercules.CompFlareDispenser"), AccessTools.Field("C130Hercules.CompFlareDispenser:flares"),
            AccessTools.PropertyGetter("C130Hercules.CompFlareDispenser:Installed"),
            AccessTools.Field("C130Hercules.CompProperties_FlareDispenser:flaresPerSalvo"));
        // Supplemental Framework for VTOL Vehicle swaps the four mods' dispensers (and the C-130's) for its own copy at start, while its
        // flare takeover is on (NF1 in docs/development/new-mods-review-2026-12-07.md); the same shape, read 7 Dec 2026.
        Add(found, AccessTools.TypeByName("VTOLSupplemental.Transport.CompFlareDispenser"), AccessTools.Field("VTOLSupplemental.Transport.CompFlareDispenser:flares"),
            AccessTools.PropertyGetter("VTOLSupplemental.Transport.CompFlareDispenser:Installed"),
            AccessTools.Field("VTOLSupplemental.Transport.CompProperties_FlareDispenser:flaresPerSalvo"));
        return found;
    }

    static void Add(List<Suite> found, Type? comp, FieldInfo? flares, MethodInfo? installed, FieldInfo? perSalvo)
    {
        if (comp == null) return;
        if (flares?.FieldType != typeof(int) || installed?.ReturnType != typeof(bool) || perSalvo?.FieldType != typeof(int))
        {
            VehicleSystemsMod.Logger.WarnOnce($"{comp.FullName} has changed: its flares are left to it, and its aircraft keep our dispensers.");
            return;
        }
        found.Add(new Suite { Comp = comp, Flares = flares, Installed = installed, PerSalvo = perSalvo });
    }

    /// <summary>His dispenser on this aircraft and the suite it is, or nulls where it has none (or his mods are not loaded).</summary>
    static (ThingComp? comp, Suite? suite) Of(VehiclePawn? vehicle)
    {
        if (vehicle == null) return (null, null);
        List<Suite> all = Suites;
        if (all.Count == 0) return (null, null);
        if (!compIndex.TryGetValue(vehicle.def, out int index))
        {
            index = -1;
            List<ThingComp> comps = vehicle.AllComps;
            for (int i = 0; i < comps.Count && index < 0; i++)
                foreach (Suite s in all)
                    if (s.Comp.IsInstanceOfType(comps[i])) { index = i; break; }
            compIndex[vehicle.def] = index;
        }
        if (index < 0 || index >= vehicle.AllComps.Count) return (null, null);
        ThingComp comp = vehicle.AllComps[index];
        foreach (Suite s in all)
            if (s.Comp.IsInstanceOfType(comp)) return (comp, s);
        return (null, null);
    }

    /// <summary>Whether his suite is fitted on this aircraft: then his flares are its one stock.</summary>
    public static bool Fitted(VehiclePawn? vehicle)
    {
        (ThingComp? comp, Suite? suite) = Of(vehicle);
        if (comp == null || suite == null) return false;
        try { return suite.Installed.Invoke(comp, null) is true; }
        catch (Exception e)
        {
            VehicleSystemsMod.Logger.WarnOnce($"Could not tell whether {suite.Comp.FullName} is fitted ({e.GetType().Name}); the aircraft keeps our dispensers.");
            return false;
        }
    }

    /// <summary>How many of his flares are loaded; 0 where his suite is not fitted.</summary>
    public static int Count(VehiclePawn? vehicle)
    {
        (ThingComp? comp, Suite? suite) = Of(vehicle);
        return comp != null && suite != null && Fitted(vehicle) ? suite.Flares.GetValue(comp) is int n ? n : 0 : 0;
    }

    /// <summary>His salvo: how many flares one takes.</summary>
    public static int PerSalvo(VehiclePawn? vehicle)
    {
        (ThingComp? comp, Suite? suite) = Of(vehicle);
        return comp != null && suite != null ? Math.Max(1, suite.PerSalvo.GetValue(comp.props) is int n ? n : 1) : 1;
    }

    /// <summary>Spends one of his salvos from his count, as his own button would. False, and nothing spent, when too few are loaded.</summary>
    public static bool Spend(VehiclePawn vehicle)
    {
        (ThingComp? comp, Suite? suite) = Of(vehicle);
        if (comp == null || suite == null || !Fitted(vehicle)) return false;
        int held = suite.Flares.GetValue(comp) is int n ? n : 0;
        int salvo = PerSalvo(vehicle);
        if (held < salvo) return false;
        suite.Flares.SetValue(comp, held - salvo);
        return true;
    }
}
