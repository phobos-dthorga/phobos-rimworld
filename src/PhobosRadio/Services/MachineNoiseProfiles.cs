using System;
using System.Collections.Generic;
using HarmonyLib;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What the four layers decided for one kind of machine (Radio 0.115.0, row MN2): worked out once per ThingDef and kept.</summary>
public sealed class MachineNoiseProfile
{
    public NoiseLayer Layer;
    public NoiseKind Kind;
    /// <summary>What makes the noise, in a few plain words.</summary>
    public string Why = "";
    /// <summary>A level of its own whatever its power (a named tag's), or NaN for one from its watts.</summary>
    public float FixedDbm = float.NaN;
    public float PerWattDbm;
    public float CapDbm;
    /// <summary>Its own reach, or 0 for one worked out from its level, once merged with its neighbours.</summary>
    public int RadiusCells;
    /// <summary>When it is only standing by (Radio 0.158.0).</summary>
    public NoiseRest Rest;
    /// <summary>The watts of its own that are shielded, and so not heard (Radio 0.564.0); 0 for none.</summary>
    public float ShieldedWatts;
    /// <summary>Its hit points when sound, or 0 where its Def does not settle them (made of one stuff or another).</summary>
    public float SoundHitPoints;
    public NoiseWhen When = NoiseWhen.PowerOn;
    public bool Computer;
    /// <summary>A radar of ours (Radio 0.580.1): counted as noise, it writes a seen-in-play note of its own, read from the Def once.</summary>
    public bool Radar;

    /// <summary>Whether it is only standing by now (Radio 0.158.0). A bench is looked at through the cell its worker stands on, so this costs a
    /// look at one cell for a bench and nothing for most machines.</summary>
    public bool AtRest(Building building) => Rest switch
    {
        NoiseRest.Mostly => true,
        NoiseRest.Unattended => !Attended(building),
        NoiseRest.NoTarget => building is Building_Turret { CurrentTarget.IsValid: false },
        _ => false,
    };

    private static bool Attended(Building bench)
    {
        // A bench nobody stands at (a machine that works alone) is always at work.
        if (!bench.def.hasInteractionCell) return true;
        List<Thing> there = bench.Map.thingGrid.ThingsListAt(bench.InteractionCell);
        for (int i = 0; i < there.Count; i++)
            if (there[i] is Pawn { CurJob: { } job } && job.targetA.Thing == bench) return true;
        return false;
    }

    /// <summary>What its wear adds to its noise now, in dB (Radio 0.158.0, row MN11).</summary>
    public double WornDb(Building building, RadioMachineNoiseDef rules) =>
        SoundHitPoints <= 0 ? 0.0 : MachineNoise.WornDb(building.HitPoints / SoundHitPoints, rules.wornBelowShare, rules.wornMostDb);

    /// <summary>Its level at one metre now, for the watts it uses or makes: standing by or at work, sound or worn. −∞ for none.</summary>
    public double LevelNow(Building building, float watts, bool atRest, RadioMachineNoiseDef rules) =>
        MachineNoise.LevelNow(FixedDbm, PerWattDbm, CapDbm, MachineNoise.HeardWatts(watts, ShieldedWatts), atRest, rules.restShare, WornDb(building, rules));
}

/// <summary>
/// The owner's four layers (Radio 0.115.0; docs/development/radio-machine-noise.md, rows MN2 and MN7): a machine's own tag
/// (<see cref="RadioNoiseExtension"/>), then what it does, then its Architect group (<see cref="RadioMachineNoiseDef"/>), and a stray
/// that nothing knows at a low figure by its power. Each field of a tag left out falls through to the layer below.
/// <para>Cost: one resolution per ThingDef, the first time a machine of it is counted or inspected; a dictionary lookup after that.</para>
/// </summary>
public static class MachineNoiseProfiles
{
    private static readonly Dictionary<ThingDef, MachineNoiseProfile?> profiles = new();
    private static List<ThingDef>? alwaysDefs;

    /// <summary>A machine type's profile, or null for one that makes no radio noise (no power and no tag, quiet, or silent).</summary>
    public static MachineNoiseProfile? For(ThingDef def)
    {
        if (!profiles.TryGetValue(def, out MachineNoiseProfile? profile))
        {
            profile = Resolve(def);
            profiles[def] = profile;
        }
        return profile;
    }

    /// <summary>The tagged types that are noisy without power at all: the snapshot finds these by Def, as no power net holds them.</summary>
    public static List<ThingDef> AlwaysNoisy
    {
        get
        {
            if (alwaysDefs == null)
            {
                alwaysDefs = new List<ThingDef>();
                foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
                    if (def.GetModExtension<RadioNoiseExtension>() is { noiseWhen: NoiseWhen.Always, silent: false }) alwaysDefs.Add(def);
            }
            return alwaysDefs;
        }
    }

    /// <summary>Whether a type uses or makes power: a power trader (machines, generators) or a battery.</summary>
    public static bool IsMachine(ThingDef def)
    {
        if (def.comps == null) return false;
        foreach (CompProperties props in def.comps)
            if (props.compClass != null && (typeof(CompPowerTrader).IsAssignableFrom(props.compClass)
                                            || typeof(CompPowerBattery).IsAssignableFrom(props.compClass)))
                return true;
        return false;
    }

    static MachineNoiseProfile? Resolve(ThingDef def)
    {
        RadioNoiseExtension? tag = def.GetModExtension<RadioNoiseExtension>();
        if (tag is { silent: true }) return null;
        bool machine = IsMachine(def);
        if (!machine && tag == null) return null;

        RadioMachineNoiseDef rules = RadioMachineNoiseDef.Current;
        string? group = def.designationCategory?.defName;
        var profile = new MachineNoiseProfile
        {
            Layer = NoiseLayer.Stray, Kind = rules.strayKind, Why = "PhobosRadio_MachineNoiseStrayWhy".Translate(),
            PerWattDbm = rules.strayPerWattDbm, CapDbm = rules.strayCapDbm,
        };
        if (machine && FirstRule(def, group, rules) is { } rule)
        {
            Guess(profile, NoiseLayer.Function, rule.kind, rule.why, rules);
            profile.Rest = rule.rest;
            if (rule.ownPowerShielded) profile.ShieldedWatts = WattsOf(def);
        }
        else if (machine && group != null && GroupRule(group, rules) is { } byGroup)
            Guess(profile, NoiseLayer.Group, byGroup.kind, byGroup.why, rules);

        if (tag != null)
        {
            profile.Layer = NoiseLayer.Named;
            if (tag.kind != NoiseKind.Unset) Guess(profile, NoiseLayer.Named, tag.kind, profile.Why, rules);
            if (!tag.why.NullOrEmpty()) profile.Why = tag.why!;
            profile.FixedDbm = tag.noiseDbmAt1m;
            profile.RadiusCells = tag.radiusCells;
            profile.When = tag.noiseWhen;
            profile.Computer = tag.computerNoise;
        }
        if (def.useHitPoints && !def.MadeFromStuff) profile.SoundHitPoints = def.GetStatValueAbstract(StatDefOf.MaxHitPoints);
        profile.Radar = HasRadar(def);
        return profile.Kind == NoiseKind.Quiet ? null : profile;
    }

    static bool HasRadar(ThingDef def)
    {
        if (def.comps == null) return false;
        foreach (CompProperties props in def.comps)
            if (props.compClass != null && typeof(Phobos.Radio.CompRadar).IsAssignableFrom(props.compClass)) return true;
        return false;
    }

    static void Guess(MachineNoiseProfile profile, NoiseLayer layer, NoiseKind kind, string why, RadioMachineNoiseDef rules)
    {
        profile.Layer = layer;
        profile.Kind = kind;
        profile.Why = why;
        if (rules.FiguresFor(kind) is { } figures)
        {
            profile.PerWattDbm = figures.perWattDbm;
            profile.CapDbm = figures.capDbm;
        }
    }

    static MachineNoiseRule? FirstRule(ThingDef def, string? group, RadioMachineNoiseDef rules)
    {
        foreach (MachineNoiseRule rule in rules.function)
        {
            if (rule.group != null && rule.group != group) continue;
            if (rule.things != null && !rule.things.Contains(def.defName)) continue;
            if (rule.mostWatts > 0 && WattsOf(def) > rule.mostWatts) continue;
            if (rule.thingClass != null && (def.thingClass == null || !rule.thingClass.IsAssignableFrom(def.thingClass))) continue;
            if (rule.comp != null && !HasComp(def, rule.comp)) continue;
            if (rule.with != null && !HasComp(def, rule.with)) continue;
            if (rule.without != null && HasComp(def, rule.without)) continue;
            return rule;
        }
        return null;
    }

    /// <summary>The watts a type uses or makes at work, from its power comp's own figure.</summary>
    static float WattsOf(ThingDef def)
    {
        foreach (CompProperties props in def.comps) if (props is CompProperties_Power power) return Math.Abs(power.PowerConsumption);
        return 0f;
    }

    static MachineNoiseGroup? GroupRule(string group, RadioMachineNoiseDef rules)
    {
        foreach (MachineNoiseGroup byGroup in rules.groups)
            if (byGroup.group == group) return byGroup;
        return null;
    }

    static bool HasComp(ThingDef def, Type type)
    {
        foreach (CompProperties props in def.comps)
            if (props.compClass != null && type.IsAssignableFrom(props.compClass)) return true;
        return false;
    }

    /// <summary>
    /// The watts a machine uses or makes now, read from its power comp; a battery counts a nominal figure. Never through GetComp: the
    /// snapshot hands the comp it found on the power net.
    /// </summary>
    public static float WattsOf(CompPower? power, RadioMachineNoiseDef rules) => power switch
    {
        CompPowerTrader trader => trader.PowerOn ? Math.Abs(trader.PowerOutput) : 0f,
        CompPowerBattery => rules.wattsWithoutTrader,
        _ => 0f,
    };

    /// <summary>
    /// The machine's line in its inspect pane (row MN7): in plain words, and, in the Operator and Engineer display modes, its level and
    /// which layer decided it. Null for a machine that makes no radio noise, or whose layer the player's setting leaves out.
    /// </summary>
    public static string? InspectLine(Building building)
    {
        if (For(building.def) is not { } profile || !MachineNoise.Allows(RadioMod.Settings.machineNoiseDepth, profile.Layer)) return null;
        if (profile.Computer && !RadioMod.Settings.terminalNoise) return null;
        string kind = ("PhobosRadio_MachineNoiseKind" + profile.Kind).Translate();
        RadioMachineNoiseDef rules = RadioMachineNoiseDef.Current;
        if (profile.ShieldedWatts > 0 && MachineNoise.HeardWatts(WattsOf(building.PowerComp, rules), profile.ShieldedWatts) <= 0) return null;
        if (RadioMod.Settings.displayMode == DisplayMode.Plain)
        {
            string plain = "PhobosRadio_MachineNoisePlain".Translate(kind.Named("KIND"), profile.Why.Named("WHY"));
            return profile.WornDb(building, rules) < 1.0 ? plain : plain + " " + "PhobosRadio_MachineNoiseWornPlain".Translate();
        }
        CompPower? power = building.PowerComp;
        float watts = power is CompPowerBattery || power == null ? rules.wattsWithoutTrader : WattsOf(power, rules);
        bool atRest = building.Spawned && profile.AtRest(building);
        double level = profile.LevelNow(building, watts, atRest, rules);
        string layer = ("PhobosRadio_MachineNoiseLayer" + profile.Layer).Translate();
        string line = double.IsNegativeInfinity(level)
            ? "PhobosRadio_MachineNoiseAtRest".Translate(kind.Named("KIND"), profile.Why.Named("WHY"), layer.Named("LAYER"))
            : (atRest ? "PhobosRadio_MachineNoiseStandby" : "PhobosRadio_MachineNoiseLevel").Translate(kind.Named("KIND"), profile.Why.Named("WHY"),
                level.ToString("0").Named("DBM"), layer.Named("LAYER"), (-10.0 * Math.Log10(Math.Max(rules.restShare, 1e-6f))).ToString("0").Named("MORE"));
        double worn = double.IsNegativeInfinity(level) ? 0.0 : profile.WornDb(building, rules);
        return worn < 1.0 ? line : line + " " + "PhobosRadio_MachineNoiseWorn".Translate(worn.ToString("0").Named("DB"));
    }
}

/// <summary>
/// The machine noise line at the foot of a building's inspect pane (Radio 0.115.0, row MN7). A postfix on the game's low-priority inspect
/// text, which only the selected building is asked for: nothing runs for the rest of the map. No other active mod patches it
/// (scripts/query-patches.py, 30 Nov 2026).
/// </summary>
[HarmonyPatch(typeof(Building), nameof(Building.GetInspectStringLowPriority))]
internal static class Patch_Building_GetInspectStringLowPriority
{
    static void Postfix(Building __instance, ref string __result)
    {
        if (__instance.Faction != Faction.OfPlayer || MachineNoiseProfiles.InspectLine(__instance) is not { } line) return;
        __result = __result.NullOrEmpty() ? line : __result + "\n" + line;
    }
}
