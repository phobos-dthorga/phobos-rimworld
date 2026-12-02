using Verse;

namespace Phobos.Radio;

/// <summary>
/// On a stuff or building Def: what one crossing of it costs a signal, in dB. Patched onto the vanilla
/// stuffs and natural rock in Common/Patches; other mods add their own materials the same way.
/// </summary>
public class RadioObstructionExtension : DefModExtension
{
    public float lossDb;
}

public enum NoiseWhen
{
    /// <summary>Only while the building's power trader reports power on (generators, machines).</summary>
    PowerOn,
    /// <summary>While the building is connected to a power net at all (batteries, which have no trader).</summary>
    Connected,
    Always,
}

/// <summary>
/// On a building Def: it raises the local noise floor around it while active. Layer 1 of the owner's four (Radio 0.115.0;
/// docs/development/radio-machine-noise.md): <b>each field left out falls through</b> to what the machine does, then its group
/// (<see cref="RadioMachineNoiseDef"/>), so a tag may give only a kind, or only a level.
/// </summary>
public class RadioNoiseExtension : DefModExtension
{
    /// <summary>
    /// The noise it radiates, as a level at one metre in dBm in a 12.5 kHz channel, whatever its power. Authored. Left out (since Radio
    /// 0.115.0; it was −70 before), the level comes from its kind's noise per watt and the watts it uses or makes at the time.
    /// </summary>
    public float noiseDbmAt1m = float.NaN;
    /// <summary>What kind of noise it makes; left out, what it does or its group decides (Radio 0.115.0).</summary>
    public Physics.NoiseKind kind = Physics.NoiseKind.Unset;
    /// <summary>It makes no radio noise worth counting, whatever the layers below would guess (Radio 0.115.0).</summary>
    public bool silent;
    /// <summary>What makes its noise, in a few plain words, shown on it; left out, the layer below's words (Radio 0.115.0).</summary>
    [MustTranslate] public string? why;
    /// <summary>How far it is counted, in cells; 0, best, means to where its level falls to a quiet receiver's own noise (Radio 0.158.0).</summary>
    public int radiusCells;
    public NoiseWhen noiseWhen = NoiseWhen.PowerOn;
    /// <summary>
    /// A computer's noise, such as the radio terminal's (Radio 0.5.0): counted only while the setting "Radio terminals make radio
    /// noise" is on (the owner's card of 24 Nov 2026: "noisy by default, but enable/disable via a setting").
    /// </summary>
    public bool computerNoise;
}

/// <summary>On a coax Def: its loss per 100 m at a reference frequency, scaled by √(f/fref).</summary>
public class RadioCoaxExtension : DefModExtension
{
    public float lossDbPer100m = 8f;
    public float referenceMHz = 146f;
}
