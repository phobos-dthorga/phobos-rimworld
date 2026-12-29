using System.Collections.Generic;
using Phobos.Framework.Defs;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// When a holed fuel tank bursts, and what a self-sealing liner closes (Framework 0.977.0; docs/development/aircraft-protection.md, GP12 to
/// GP15). The first loaded instance wins; another mod may patch it in XML. The temperature curve is the owner's (29 Dec 2026); every other
/// figure is authored.
/// </summary>
public class PhobosFuelTankRulesDef : PhobosRulesDef
{
    /// <summary>The health a tank with no fuel in it must lose at once to burst, to a round that explodes or burns: it is full of vapour.</summary>
    public float burstLossEmpty = 15f;
    /// <summary>The same for a full tank, which has no room for vapour.</summary>
    public float burstLossFull = 60f;
    /// <summary>What those two are multiplied by at an outdoor temperature in °C, straight lines between the points: like kerosene, whose
    /// vapour is too thin to burn below about 38 °C (the owner's card of 29 Dec 2026).</summary>
    public SimpleCurve burstLossByTemperature = new()
    {
        new CurvePoint(-20f, 3f), new CurvePoint(20f, 1.75f), new CurvePoint(38f, 1f), new CurvePoint(50f, 0.75f),
    };
    /// <summary>The largest hole a self-sealing liner closes, as the health it cost the tank.</summary>
    public float sealedLoss = 25f;
    /// <summary>The same under Combat Extended, whose rounds take more health from a part.</summary>
    public float sealedLossCombatExtended = 45f;
    /// <summary>The hours before the player is told again that foam or nitrogen held on the same vehicle.</summary>
    public float heldMessageHours = 1f;

    public static PhobosFuelTankRulesDef Rules => Current<PhobosFuelTankRulesDef>();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (burstLossEmpty <= 0f || burstLossFull < burstLossEmpty) yield return "burstLossEmpty must be above 0 and burstLossFull not below it";
        if (burstLossByTemperature.PointsCount == 0) yield return "burstLossByTemperature has no points";
        if (sealedLoss < 0f || sealedLossCombatExtended < 0f) yield return "sealedLoss and sealedLossCombatExtended must not be below 0";
        if (heldMessageHours < 0f) yield return "heldMessageHours must not be below 0";
    }
}
