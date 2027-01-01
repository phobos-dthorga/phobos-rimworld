using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Phobos.Framework.Sounds;
using RimWorld;
using Vehicles;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>One named sound of a vehicle's work, for <see cref="PhobosVehicleSoundsExtension"/>. With <c>node</c>, it plays only while that
/// upgrade is fitted; list such takes before the plain one, as the first that applies is played (the tipper's rock body, the rig's
/// hammer bit).</summary>
public class VehicleWorkSound
{
    public string key = "";
    public SoundDef? sound;
    public string? node;
}

/// <summary>
/// The sounds of a vehicle's own work (docs/development/sound-catalogue.md, phase 2): setting up, pumping, tipping, drilling, surveying,
/// diving. Named in XML by key on the VehicleDef; our comps ask for a key when the moment comes, and a vehicle whose Def names no sound for
/// it stays silent. Keys the comps use: SetUp, PackUp (falls back to SetUp), Work, WorkElectric, Portion, Spent, Console, Array, Dish, Find,
/// Hoses, Pump, Relief, Leak, Purge, Rams, Slide, Tailgate, Dive, Surface, Settle, LiftOff (falls back to Settle), Creak, Scrubber, Lab,
/// Contact; Ballast, as a hull leaves the surface, Quiet, while it is under and rigged for quiet, and MissileHatch, as a tube opens to fire
/// (Framework 0.1071.0); and from our own flight (Framework 0.169.0) Landing, as a descent begins, and FastRope, as each person starts down a rope. For other modders too: any vehicle with these comps may carry it.
/// A digging machine (Framework 0.882.0; CompPhobosDigRun.Sounds.cs) asks for Dig with its tool's purpose (DigBreaking, DigRipping) and then plain
/// Dig, Gather while it lifts loose things, Slew while its house turns, Grab with the purpose and then plain Grab as it lifts one, and Coupler.
/// Hydraulics is the pump under the vehicle's hydraulic work (S110), played by <see cref="VehicleWorkSounds"/> itself, as below.
/// </summary>
public class PhobosVehicleSoundsExtension : DefModExtension
{
    public List<VehicleWorkSound> sounds = new();

    /// <summary>The work loops (by slot: Rams, Work) its hydraulics drive: while any of them plays, the Hydraulics sound loops quietly under
    /// them (S110; the owner's answer of 5 Dec 2026, "Quietly under every hydraulic job").</summary>
    public List<string> hydraulicLoops = new();

    /// <summary>How long the Hydraulics sound runs when it sets up or packs up, in seconds (a mast raised, a boom swung out); 0 for none.</summary>
    public float hydraulicSetUpSeconds;

    /// <summary>The sound this vehicle plays for a key now, or null.</summary>
    public SoundDef? For(VehiclePawn vehicle, string key)
    {
        foreach (VehicleWorkSound entry in sounds)
        {
            if (entry.key == key && entry.sound != null && (entry.node == null || VehicleUpgrades.Unlocked(vehicle, entry.node))) return entry.sound;
        }
        return null;
    }
}

/// <summary>Whether a vehicle has an upgrade fitted, by its node's key.</summary>
public static class VehicleUpgrades
{
    public static bool Unlocked(VehiclePawn vehicle, string key) => vehicle.CompUpgradeTree is { } tree && Unlocked(tree, key);

    public static bool Unlocked(CompUpgradeTree tree, string key)
    {
        UpgradeNode? node = tree.Props.def.GetNode(key);
        return node != null && tree.NodeUnlocked(node);
    }
}

/// <summary>Plays a vehicle's work sounds by key. Presentation only: nothing here changes what a vehicle does, and nothing is saved; a loop
/// is set again from the vehicle's state at its comp's next look after a load.</summary>
public static class VehicleWorkSounds
{
    static readonly ConditionalWeakTable<VehiclePawn, Dictionary<string, SustainedSound>> Loops = new();
    /// <summary>The hydraulic jobs under way on each vehicle (its hydraulic loops' slots, and SetUp while it sets up), for the pump.</summary>
    static readonly ConditionalWeakTable<VehiclePawn, HashSet<string>> HydraulicJobs = new();
    const string PumpSlot = "Hydraulics";
    static readonly string[] PumpKeys = { PumpSlot };
    /// <summary>The hydraulic job a set-up or a pack-up is, for <see cref="Hydraulics"/>.</summary>
    public const string SetUpJob = "SetUp";

    /// <summary>The first of these keys this vehicle has a sound for now, or null.</summary>
    public static SoundDef? Find(VehiclePawn vehicle, params string[] keys)
    {
        if (vehicle.def.GetModExtension<PhobosVehicleSoundsExtension>() is not { } sounds) return null;
        foreach (string key in keys)
        {
            if (sounds.For(vehicle, key) is { } sound) return sound;
        }
        return null;
    }

    /// <summary>Plays the first of these keys this vehicle has a sound for, once, at the vehicle.</summary>
    public static void Play(VehiclePawn vehicle, params string[] keys)
    {
        if (!vehicle.Spawned) return;
        PlayAt(vehicle, vehicle.Position, keys);
    }

    /// <summary>Plays the first of these keys this vehicle has a sound for, once, at a cell of its map (the foot of an aircraft's ropes).</summary>
    public static void PlayAt(VehiclePawn vehicle, IntVec3 cell, params string[] keys)
    {
        if (!vehicle.Spawned || Find(vehicle, keys) is not { } sound) return;
        sound.PlayOneShot(new TargetInfo(cell.ClampInsideMap(vehicle.Map), vehicle.Map));
        Seen.Note("vehicles.work-sound", vehicle, variant: sound.defName);
    }

    /// <summary>Keeps one loop of the vehicle's playing while on holds, from the first of these keys it has a sound for (the slot's own
    /// name when none are given). A change of sound, such as the rig going over to shore power, starts the new one in its place.</summary>
    public static void Loop(VehiclePawn vehicle, string slot, bool on, params string[] keys)
    {
        SetLoop(vehicle, slot, on, keys.Length == 0 ? new[] { slot } : keys);
        if (vehicle.def.GetModExtension<PhobosVehicleSoundsExtension>() is { } sounds && sounds.hydraulicLoops.Contains(slot)) Hydraulics(vehicle, slot, on);
    }

    static void SetLoop(VehiclePawn vehicle, string slot, bool on, string[] keys)
    {
        Dictionary<string, SustainedSound> loops = Loops.GetOrCreateValue(vehicle);
        if (!loops.TryGetValue(slot, out SustainedSound? loop))
        {
            if (!on) return;
            loops[slot] = loop = new SustainedSound();
        }
        loop.Set(on ? Find(vehicle, keys) : null, on, vehicle);
    }

    /// <summary>Notes a hydraulic job starting or ending, and keeps the pump's loop (the Hydraulics key) playing while any is under way.
    /// A vehicle whose Def names no Hydraulics sound stays silent.</summary>
    public static void Hydraulics(VehiclePawn vehicle, string job, bool on)
    {
        HashSet<string> jobs = HydraulicJobs.GetOrCreateValue(vehicle);
        if (!(on ? jobs.Add(job) : jobs.Remove(job))) return;
        SetLoop(vehicle, PumpSlot, jobs.Count > 0, PumpKeys);
    }

    /// <summary>Ends every work loop of this vehicle's, when it leaves the map.</summary>
    public static void EndAll(VehiclePawn vehicle)
    {
        if (HydraulicJobs.TryGetValue(vehicle, out HashSet<string>? jobs)) jobs.Clear();
        if (!Loops.TryGetValue(vehicle, out Dictionary<string, SustainedSound>? loops)) return;
        foreach (SustainedSound loop in loops.Values) loop.End();
    }
}

[DefOf]
public static class VehicleWorkEffecterDefOf
{
    public static EffecterDef PhobosVehicleSystems_DrillDust = null!;

    static VehicleWorkEffecterDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(VehicleWorkEffecterDefOf));
}
