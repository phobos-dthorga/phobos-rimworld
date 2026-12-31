using Phobos.Framework.Defs;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// How a dry dock's water looks as it comes and goes (Framework 0.1051.0; docs/development/boats-and-submarines/dock-looks.md, DL10 to DL17). Every figure is
/// authored, a look to tune by eye; rates are flecks a game hour. The flecks are the game's own, so a mod that restyles those restyles these. The first loaded
/// instance wins; another mod may patch it in XML.
/// </summary>
public class PhobosDockFxRulesDef : PhobosRulesDef
{
    public static PhobosDockFxRulesDef Rules => Current<PhobosDockFxRulesDef>();

    /// <summary>The colour of white water, and of the shallow water that runs ahead of the basin's own.</summary>
    public Color foam = new(1f, 1f, 1f, 0.55f);
    public Color shallows = new(0.13f, 0.2f, 0.24f, 0.6f);
    /// <summary>What a wet floor takes from the floor's own colour.</summary>
    public Color wet = new(0.03f, 0.05f, 0.07f, 0.42f);

    // The line of foam along the water's front, and the puffs that break from it.
    public float edgeWidth = 0.5f;
    public float edgePuffsPerHour = 1600f;
    public float edgePuffScale = 0.7f;

    // White water where the sea comes in at the gate.
    public float gatePuffsPerHour = 2600f;
    public float gatePuffScale = 1.1f;
    public float gateSpeed = 1.6f;
    public float ripplesPerHour = 500f;
    public float rippleScale = 1.6f;

    // The whirls over the pumps' intakes, inside the gate.
    public int whirls = 2;
    public float whirlRadius = 1f;
    /// <summary>Degrees it turns in a tick, and how far its way leans inward.</summary>
    public float whirlTurn = 4f;
    public float whirlInward = 25f;
    public float whirlLineWidth = 0.22f;
}
