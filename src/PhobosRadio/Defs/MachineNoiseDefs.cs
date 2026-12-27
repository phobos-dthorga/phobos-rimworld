using System;
using System.Collections.Generic;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// How the radio guesses a machine's noise when no tag of its own gives it (Radio 0.115.0; docs/development/radio-machine-noise.md, rows
/// MN2 and MN8; the owner's four layers of 30 Nov 2026). One Def holds the rules: what a machine does (its comps and class), its
/// Architect group, the stray's low figure, and each kind's noise per watt. Another mod adds a rule or a group with a patch, in XML. The
/// figures are <b>authored</b>; since Radio 0.158.0 they are set from real emission limits (the record's "The levels against real limits").
/// </summary>
public class RadioMachineNoiseDef : Def
{
    /// <summary>What a machine does, first match wins: put a narrower rule before a wider one.</summary>
    public List<MachineNoiseRule> function = new();
    /// <summary>An Architect group's kind, by the group's defName (a name, so a group from a mod not loaded is no error).</summary>
    public List<MachineNoiseGroup> groups = new();
    /// <summary>Each kind's noise per watt and its cap.</summary>
    public List<MachineNoiseFigures> kinds = new();
    /// <summary>A stray: the kind it is given and its own low figures, so a guess about nothing is never loud.</summary>
    public NoiseKind strayKind = NoiseKind.SteadyHash;
    public float strayPerWattDbm = -122f;
    public float strayCapDbm = -97f;
    /// <summary>The watts counted for a machine with no power trader of its own (a battery): a nominal figure. Authored.</summary>
    public float wattsWithoutTrader = 5f;
    /// <summary>Reach from level (Radio 0.158.0): a source is counted to where it falls to this, about a hand-held's own noise in a voice channel,
    /// held between the least and the most cells.</summary>
    public float reachFloorDbm = -125f;
    public int radiusLeastCells = 3;
    public int radiusMostCells = 60;
    /// <summary>The share of its power a machine at rest is counted at (<see cref="NoiseRest"/>; Radio 0.158.0): its standby electronics. Authored.</summary>
    public float restShare = 0.05f;
    /// <summary>A worn machine arcs (Radio 0.158.0, row MN11): louder below this share of its hit points, by up to so many dB at none. Authored.</summary>
    public float wornBelowShare = 0.5f;
    public float wornMostDb = 12f;
    /// <summary>A running petrol engine in a vehicle (Radio 0.564.0, row EW25), in dBm at one metre at the reference frequency: its sparks are clicks. A
    /// diesel, a turbine and an electric motor have no ignition, and make none. Authored: our petrol generator's level, about 6 dB under the EU's limit
    /// of 1972 for vehicles, as this project converts it.</summary>
    public float ignitionDbm = -80f;
    /// <summary>Sources of one kind within a square this many cells across are summed as one (row MN6); under 2 merges nothing.</summary>
    public int mergeBlockCells = 8;
    /// <summary>A level change smaller than this does not redraw the noise picture.</summary>
    public float signatureStepDb = 3f;
    /// <summary>
    /// Noise by band (Radio 0.117.0, row MN5): the frequency the levels are set for (the 2 m band, where the hand-tagged figures were
    /// authored), and the range ITU-R P.372-18's man-made noise slope is stated valid for (§6.1.1: 0.3 to 250 MHz); outside it the slope's
    /// ends are held. Each kind's slope is in <see cref="kinds"/>.
    /// </summary>
    public float slopeReferenceMHz = 146f;
    public float slopeLowMHz = 0.3f;
    public float slopeHighMHz = 250f;
    /// <summary>The share of each slope kept while the setting "Gentler machine noise on HF" is on. Authored (the owner's card: half).</summary>
    public float gentlerSlopeScale = 0.5f;

    /// <summary>Each kind's slope by band, softened while the player chose gentler machine noise on HF.</summary>
    public NoiseSlopes Slopes(bool gentler) => new(slopeReferenceMHz, slopeLowMHz, slopeHighMHz, SlopeOf(NoiseKind.SteadyHash),
        SlopeOf(NoiseKind.Clicks), SlopeOf(NoiseKind.Whistles), gentler ? gentlerSlopeScale : 1f);

    float SlopeOf(NoiseKind kind) => FiguresFor(kind)?.slopeDbPerDecade ?? 0f;

    public MachineNoiseFigures? FiguresFor(NoiseKind kind)
    {
        foreach (MachineNoiseFigures figures in kinds)
            if (figures.kind == kind) return figures;
        return null;
    }

    private static RadioMachineNoiseDef? current;

    /// <summary>The loaded rules, or empty rules (no guessing) when none is loaded.</summary>
    public static RadioMachineNoiseDef Current
    {
        get
        {
            if (current == null)
            {
                var all = DefDatabase<RadioMachineNoiseDef>.AllDefsListForReading;
                current = all.Count > 0 ? all[0] : new RadioMachineNoiseDef { defName = "PhobosRadio_MachineNoiseFallback" };
                if (all.Count == 0) Log.Warning("[PhobosRadio] No RadioMachineNoiseDef loaded; machines are not guessed.");
            }
            return current;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (MachineNoiseRule rule in function)
        {
            if (rule.comp == null && rule.thingClass == null && rule.things == null) yield return "a function rule names no comp, no thingClass and no things";
            if (rule.kind == NoiseKind.Unset) yield return "a function rule has no kind";
        }
        foreach (MachineNoiseGroup group in groups)
            if (group.group.NullOrEmpty() || group.kind == NoiseKind.Unset) yield return "a group rule needs a group and a kind";
    }
}

/// <summary>When a machine that takes power all the time is only standing by, and so hardly heard (Radio 0.158.0).</summary>
public enum NoiseRest
{
    /// <summary>It works whenever it has power.</summary>
    Never,
    /// <summary>Nearly always: a door, whose motor runs for a moment.</summary>
    Mostly,
    /// <summary>Unless somebody is working at it: a workbench.</summary>
    Unattended,
    /// <summary>Unless it has a target: a turret.</summary>
    NoTarget,
}

/// <summary>
/// One rule of what a machine does: a comp it has, or a class it is (each including anything built on them), or, since Radio 0.158.0, its very
/// name, for a machine the rest would judge wrongly. A name from a mod that is not loaded matches nothing and is no error.
/// </summary>
public class MachineNoiseRule
{
    public List<string>? things;
    public Type? comp;
    public Type? thingClass;
    /// <summary>Holds only for a machine that uses or makes no more than this many watts; 0 for any (Radio 0.158.0: a lamp is small, and a
    /// machine with a light on it is no lamp).</summary>
    public float mostWatts;
    /// <summary>When it is only standing by.</summary>
    public NoiseRest rest = NoiseRest.Never;
    /// <summary>Its own gear is shielded, up to the power its Def gives (Radio 0.564.0): only what it uses beyond that is heard, as an amplifier
    /// fitted to a dish.</summary>
    public bool ownPowerShielded;
    /// <summary>Holds only if the machine also has this comp.</summary>
    public Type? with;
    /// <summary>Holds only if the machine lacks this comp.</summary>
    public Type? without;
    /// <summary>Holds only in this Architect group, by defName.</summary>
    public string? group;
    public NoiseKind kind;
    /// <summary>What makes the noise, in a few plain words ("an inverter"), shown on the machine.</summary>
    [MustTranslate] public string why = "";
}

public class MachineNoiseGroup
{
    public string group = "";
    public NoiseKind kind;
    [MustTranslate] public string why = "";
}

public class MachineNoiseFigures
{
    public NoiseKind kind;
    /// <summary>dBm at one metre in 12.5 kHz for one watt. Authored.</summary>
    public float perWattDbm = -92f;
    /// <summary>No machine of this kind is louder than this by its watts alone. Authored.</summary>
    public float capDbm = -50f;
    /// <summary>How much quieter it is a decade higher in frequency, in dB (Radio 0.117.0, row MN5); 0 for the same on every band.</summary>
    public float slopeDbPerDecade;
}
