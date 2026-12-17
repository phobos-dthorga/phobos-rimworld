using System.Collections.Generic;
using Phobos.Framework.Defs;
using Phobos.Framework.Health;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Strikes;

/// <summary>
/// A nuclear warhead's zones in cells, on its Def (Framework 0.757.0; docs/development/strategic-submarine-tubes.md, TB9d): the figures D'thorga's
/// strike (<see cref="NuclearStrikeWork"/>) reads. On a strike missile of ours beside its <c>PhobosLaunchLoadExtension</c>; D'thorga Patches'
/// <c>PhobosStrikeExtension</c> derives from it for InterRim Ballistic Missile's warheads. All radii are gameplay choices (authored, after Dubs
/// Rimatomics' high-yield strike: a fireball of a tenth of its reach): at one metre a cell, a real warhead's fireball would cover the map.
/// </summary>
public class PhobosNuclearBlast : DefModExtension
{
    public float fireballRadius = 25f;
    public float blastRadius = 110f;
    /// <summary>Where the falloff reaches zero.</summary>
    public float reach = 250f;
    public bool fallout = true;
    public bool emp = true;
    public bool pollution = true;
    /// <summary>The strike's dose times this (Patches 0.47.0): more than 1 for an enhanced-radiation warhead, whose small blast carries a
    /// large dose. Authored.</summary>
    public float doseFactor = 1f;
    /// <summary>A warhead of ours: the damage in its fireball and its armour penetration (authored; the missile mod's own defaults). InterRim
    /// Ballistic Missile's warheads take that mod's own figures instead.</summary>
    public float coreDamage = 10000f;
    public float armourPenetration = 200f;
    /// <summary>A warhead of ours: how far, in world tiles, an open map takes its heat and drifting fallout (Framework 0.765.0, the owner's card
    /// tb-nuclear-neighbours). Authored: 1, the tiles beside the target; 0 for none.</summary>
    public float neighbourTiles = 1f;

    public static PhobosNuclearBlast? Of(Def? def) => def?.GetModExtension<PhobosNuclearBlast>();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (fireballRadius <= 0f || blastRadius < fireballRadius || reach < blastRadius)
            yield return "a nuclear blast needs 0 < fireballRadius <= blastRadius <= reach";
    }
}

/// <summary>
/// The strike's figures to tune in play (Framework 0.757.0, moved from D'thorga Patches' PhobosStrikeRulesDef, which now derives from it), one
/// Def whose first loaded instance wins: the Framework's for a warhead of ours (Common/Defs/Phobos/Framework/NuclearStrike.xml), the tie-in's for
/// InterRim Ballistic Missile's. Every figure is authored unless its XML comment names a source. Player preferences are settings, never these.
/// </summary>
public class PhobosNuclearStrikeRulesDef : PhobosRulesDef
{
    public float pawnBlastFactor = 1f;
    public float pawnThermalBlastFactor = 0.3f;
    public float burnFactor = 0.25f;
    public float maxBurnPerHit = 12f;
    public int maxBurnHits = 10;
    /// <summary>The armour penetration of the strike's burns (Patches 0.50.0). Authored: above every heat rating Combat Extended gives armour
    /// (a flak vest 0.27, power armour 0.54), as a flash hot enough to burn skin sets clothing alight; at 0 any armour stopped them all.</summary>
    public float burnArmourPenetration = 1f;
    public float buildingThermalFactor = 1f;
    public float neighbourDistance = 200f;
    public float sparseFireChance = 0.02f;
    public float moderateFireChance = 0.08f;
    public float firestormFireChance = 0.3f;
    public float fireEdgeFactor = 0.15f;
    public float fireSize = 0.5f;
    public float blastAshChance = 0.5f;
    public float blastPollutionChance = 0.35f;
    public float empAmount = 400f;
    /// <summary>With D'thorga Medical's radiation model: the dose at the fireball's edge, in grays, falling with the strike's curve
    /// (Patches 0.35.0; radiation-model.md, RM9). Authored: at one metre a cell, a real warhead's prompt dose would be lethal far further out.</summary>
    public float radiationGraysAtFireballEdge = 10f;
    public float flashBlindChance = 0.6f;
    /// <summary>Our fallout's dose rate in the open an hour after the strike, in grays an hour, falling by the 7:10 rule (Patches 0.50.0; the
    /// owner's choice of 28 Nov 2026, "our own fallout, squeezed"). Authored: about 5 Gy over the first day and 7 over two weeks in the open.</summary>
    public float falloutGraysPerHour = 1.5f;
    /// <summary>A neighbouring map's share of the target's fallout (authored).</summary>
    public float neighbourFalloutShare = 0.3f;
    /// <summary>How our fallout lies on the ground (Patches 0.52.0): round ground zero, whose radius is the warhead's fireball where this names
    /// none, and a plume downwind; D'thorga Framework's default when not written.</summary>
    public PhobosFalloutPattern? falloutPattern;
    public float holdWhiteMaxSeconds = 8f;
    public float whiteScreenBudgetMs = 40f;

    public static PhobosNuclearStrikeRulesDef Rules => Current<PhobosNuclearStrikeRulesDef>();

    public float FireChance(StrikeFireMode mode) => mode switch
    {
        StrikeFireMode.Sparse => sparseFireChance,
        StrikeFireMode.Moderate => moderateFireChance,
        StrikeFireMode.Firestorm => firestormFireChance,
        _ => 0f,
    };
}

/// <summary>
/// The player's choices for one strike (Framework 0.757.0): read by <see cref="NuclearStrikeWork"/>, filled by whoever fires it. D'thorga Patches'
/// InterRim Ballistic Missile tie-in fills them from its settings, and while it is loaded a warhead of ours takes the same choices
/// (<see cref="NuclearStrikes.OptionsSource"/>); otherwise a warhead of ours takes these defaults, the tie-in's own (the owner's choice, card
/// tb-nuclear-settings).
/// </summary>
public sealed class NuclearStrikeOptions
{
    public ShelterMode shelter = ShelterMode.AnyRockRoof;
    public bool rubble;
    public CorpseMode corpses = CorpseMode.Vaporised;
    public FragmentMode fragments = FragmentMode.None;
    public StrikeFireMode fires = StrikeFireMode.Moderate;
    /// <summary>The dose is given at all: true only where something takes it (D'thorga Medical's radiation model, or a tie-in's).</summary>
    public bool radiation;
    /// <summary>Our fallout is laid on the ground.</summary>
    public bool fallout = true;
    public bool emp = true;
    /// <summary>Biotech's polluted ground; ignored without Biotech.</summary>
    public bool pollution = true;
    /// <summary>Vehicles take their own route through the strike, where a mod registered one with <see cref="Phobos.Framework.Environment.LargeBlasts"/>.</summary>
    public bool vehicles = true;
    public bool shadowAndShelter = true;
    public bool holdRoomRebuilds = true;
    public bool messages = true;
    public bool whiteScreenBudget = true;
    public float frameBudgetMs = StrikePaceRule.DefaultFrameBudgetMs;

    /// <summary>The defaults, with the dose on only where D'thorga Medical's radiation model takes it.</summary>
    public static NuclearStrikeOptions Defaults() => new() { radiation = RadiationDoses.Active };
}
