using UnityEngine;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// What a motor burns, and so how its flame and smoke look (Framework 0.651.0; docs/development/launch-kit.md, "Propellants"; the owner's card of
/// 13 Dec 2026: "Propellant chemistry"). A look that names one takes its colours from it, so the colours follow the chemistry rather than being chosen
/// look by look. The colours are drawn from how each kind is seen to burn; the figures themselves, and how strongly humid air thickens a smoke, are
/// authored [authored].
/// <para>The chemistry, in short [textbook]: an ammonium perchlorate and aluminium solid burns white-hot, and its exhaust carries aluminium oxide
/// dust and hydrogen chloride, which draws water from the air into a white acid mist, thicker the wetter the air. Kerosene and liquid oxygen burn
/// orange from glowing soot, with little smoke of their own, and a kerosene engine is lit by a pyrophoric igniter that flashes green. Hydrogen and
/// liquid oxygen burn almost unseen, faintly blue, and leave only steam, which condenses to white cloud in wet air. Hypergolic hydrazine fuels and
/// nitrogen tetroxide light on touch, and the oxidiser's nitrogen dioxide throws a reddish-brown puff as they start.</para>
/// </summary>
public class PhobosPropellantDef : Def
{
    public Color coreColour = new(1f, 0.97f, 0.85f, 1f);
    public Color flameColour = new(1f, 0.62f, 0.22f, 0.9f);
    /// <summary>The smoke column's and ground cloud's colour, its alpha how dense it is.</summary>
    public Color puffColour = new(0.78f, 0.78f, 0.76f, 0.55f);
    /// <summary>The warm glow laid with the puffs near the flame.</summary>
    public Color litColour = new(1f, 0.75f, 0.45f, 0.6f);
    /// <summary>The ground cloud's and first puffs' colour as the motor starts, fading to <see cref="puffColour"/> over <see cref="ignitionTicks"/>; clear: none.</summary>
    public Color ignitionColour = Color.clear;
    public int ignitionTicks = 30;
    /// <summary>A short flash of this colour at ignition, as an igniter's; clear: none.</summary>
    public Color ignitionFlashColour = Color.clear;
    /// <summary>How much humid air thickens the smoke: its puffs grow by up to this share, and grow denser by half of it, in saturated air.</summary>
    public float humidThickens;
    /// <summary>
    /// The coldest air, in °C, a launch on it goes in (Framework 0.663.0), for a launcher that holds for the weather; far below anything a map
    /// has by default: no limit. Each kind's figure, and why, is beside its Def.
    /// </summary>
    public float coldestCelsius = -273f;
}
