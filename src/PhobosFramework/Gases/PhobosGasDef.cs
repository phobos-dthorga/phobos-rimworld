using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Gases;

/// <summary>
/// One of the framework's own additive room gases. Other mods add gases in XML. A gas exists in a room only while something
/// adds it; the engine spreads it through open doors and vents, lets it out through gaps in the roof, and fades it at its
/// half-life. Add one only where it earns more than an effect inferred from an existing gas (owner's rule, 4 Nov 2026).
/// </summary>
public class PhobosGasDef : Def
{
    /// <summary>Half-life indoors, in ticks (2500 ticks is one in-game hour). 0 or less: never fades on its own.</summary>
    public float decayHalfLifeTicks = 2500f;
    /// <summary>Half-life of the part of a room that has no roof over it, in ticks.</summary>
    public float openRoofHalfLifeTicks = 600f;
    /// <summary>The thickest a room can get, in the engine's unit (1 = a full room). Sources beyond this are lost.</summary>
    public float maxConcentration = 1f;
    /// <summary>Whether a filter mask (the game's toxic environment resistance, a gas-mask tag) keeps the gas out. Carbon monoxide: no.</summary>
    public bool filteredByMask = true;
    /// <summary>The existing gas kind this one defers to in Automatic source mode, or None when nothing else carries it.</summary>
    public GasKind preferExisting = GasKind.None;
    /// <summary>The owner's pin: this gas is always the framework's, whatever the source mode.</summary>
    public bool alwaysOwn;
    /// <summary>The gas's molar mass, grams a mole, for sources that know their grams (Framework 0.187.0: an engine's exhaust); 0 where none does.</summary>
    public float molarMassGramsPerMole;
    /// <summary>The concentration in ppm that the engine's full (1) stands for, for the same sources; 0 where none does. Authored per gas.</summary>
    public float ppmAtFullConcentration;
    /// <summary>Colour in the dev overlay.</summary>
    public Color overlayColor = new(0.8f, 0.8f, 0.2f, 1f);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (maxConcentration <= 0f) yield return defName + ": maxConcentration must be positive";
    }
}

/// <summary>The engine's starting values, one Def, first loaded wins. Every figure is authored unless its comment names a source.</summary>
public class PhobosGasRulesDef : Defs.PhobosRulesDef
{
    /// <summary>The game's open door: rate 1 every 34 ticks (Core, BuildingProperties.doorTempEqualizeIntervalOpen).</summary>
    public float doorOpenRate = 1f;
    public int doorOpenIntervalTicks = 34;
    /// <summary>The game's closed door: rate 1 every 375 ticks (doorTempEqualizeIntervalClosed).</summary>
    public float doorClosedRate = 1f;
    public int doorClosedIntervalTicks = 375;
    /// <summary>The game's vent: rate 14 every rare tick, 250 ticks (Building_Vent.TickRare).</summary>
    public float ventRate = 14f;
    public int ventIntervalTicks = 250;
    /// <summary>Below this concentration a room's gas is dropped.</summary>
    public float minConcentration = 0.001f;
    /// <summary>A room this far into vacuum holds nothing (0 to 1, the game's room vacuum).</summary>
    public float vacuumClears = 0.5f;
    /// <summary>Without Combat Extended, toxic environment resistance from this up counts as sealed air.</summary>
    public float sealedToxicResistance = 0.999f;
    /// <summary>How enclosed a roofed cell is in a room that counts as outdoors.</summary>
    public float enclosureRoofedButOutdoors = 0.25f;

    /// <summary>Fire smoke on the game's grid, per fire size per pass, as a fraction of a full cell (authored: a size-1 fire fills its cell in about 12 passes, about 18 game minutes; a 60-tick pass is about 1.4 game minutes).</summary>
    public float fireSmokePerSizePerPass = 0.08f;
    public float fireSmokeMaxPerPass = 0.2f;
    /// <summary>Carbon monoxide per fire size per pass, in cells of gas (authored: a size-1 fire fills a 20-cell room in about 50 passes, about 72 game minutes).</summary>
    public float fireCarbonMonoxidePerSizePerPass = 0.4f;
    public float fireCarbonMonoxideMaxPerPass = 1f;
    /// <summary>The framework's carbon monoxide gas, which fires feed. Null if the Def is missing.</summary>
    public PhobosGasDef? fireCarbonMonoxideGas;

    // Framework 0.403.0 (docs/development/fire-smoke-and-bad-air.md); every figure authored.
    /// <summary>Smoke and carbon monoxide, as shares of a full cell or room, from which people keep out by themselves (what their mask lets through counts).</summary>
    public float keepOutSmoke = 0.2f;
    public float keepOutCarbonMonoxide = 0.25f;
    /// <summary>How much thicker it must be than that before someone already there leaves their work and gets out.</summary>
    public float leaveBadAirFactor = 1.25f;
    /// <summary>The share of used-up air (the room's carbon monoxide stands for it) from which fires burn low, and at which there is none left.</summary>
    public float fireStarvesFrom = 0.6f;
    public float fireOutOfAirAt = 1f;

    // Framework 0.405.0, a flare-up when a starved, hot room is opened (Rules/FlareUpRule); every figure authored.
    /// <summary>The share of used-up air from which a room can flare up (0: never), and how hot it must be, in degrees Celsius.</summary>
    public float flareUpFrom = 0.65f;
    public float flareUpHotFrom = 80f;
    /// <summary>The far side of the door feeds it only while less of its own air than this is used up.</summary>
    public float flareUpFreshBelow = 0.4f;
    /// <summary>How long a door must have shown its warning before opening it can burst.</summary>
    public int flareUpWarningTicks = 600;
    /// <summary>The chance on opening, at the share it starts from and with no air left.</summary>
    public float flareUpChanceAtLeast = 0.4f;
    public float flareUpChanceAtMost = 0.9f;
    /// <summary>How far the flame reaches from the doorway, in cells, and the size of room that gives the most.</summary>
    public float flareUpRadiusAtLeast = 1.9f;
    public float flareUpRadiusAtMost = 4.9f;
    public int flareUpCellsForMost = 120;
    /// <summary>The flame damage to each thing reached, at the share it starts from and with no air left.</summary>
    public int flareUpDamageAtLeast = 12;
    public int flareUpDamageAtMost = 24;
    /// <summary>The share of the room's carbon monoxide a burst leaves unburned.</summary>
    public float flareUpLeaves = 0.3f;

    public Rules.FlareUpFigures FlareUp => new(flareUpFrom, flareUpHotFrom, flareUpFreshBelow, flareUpChanceAtLeast, flareUpChanceAtMost,
        flareUpRadiusAtLeast, flareUpRadiusAtMost, flareUpCellsForMost, flareUpDamageAtLeast, flareUpDamageAtMost);

    public float DoorOpenCoefficient => Rules.GasMixRule.OpeningCoefficient(doorOpenRate, doorOpenIntervalTicks);
    public float DoorClosedCoefficient => Rules.GasMixRule.OpeningCoefficient(doorClosedRate, doorClosedIntervalTicks);
    public float VentCoefficient => Rules.GasMixRule.OpeningCoefficient(ventRate, ventIntervalTicks);

    public static PhobosGasRulesDef Current => Current<PhobosGasRulesDef>();
}
