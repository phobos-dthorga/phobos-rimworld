using System.Collections.Generic;
using Phobos.Framework.Defs;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// On the ThingDef of a very large bomb (RB2, RB3; docs/development/ramp-bombs.md; Framework 0.961.0): how far each zone of its burst reaches when it
/// goes off above the ground, cells, and how wide a crater it digs on it. Such a bomb does not use the game's own explosion, which stops at about 56
/// cells and does everything in one tick. Every figure is authored; the first zone of the Framework's own test bombs is the size of the real ones' clearings.
/// </summary>
public class PhobosLargeBurst : DefModExtension
{
    /// <summary>The widest first zone taken: its cells come from the game's own circle table, which ends a little beyond.</summary>
    const float WidestFlattened = 50f;

    /// <summary>Trees are gone and people in the open die or nearly.</summary>
    public float flattenedCells = 15f;
    /// <summary>Wounds, lessening outward, and people thrown down.</summary>
    public float hurtCells = 26f;
    /// <summary>Ringing ears and frightened people.</summary>
    public float heardCells = 39f;
    /// <summary>The crater of one that bursts on the ground.</summary>
    public float craterCells = 3f;

    public static PhobosLargeBurst? Of(Def? def) => def?.GetModExtension<PhobosLargeBurst>();

    /// <summary>How far its zones reach, burst this way. The preview and the burst both ask here.</summary>
    public LargeBurstReach Reach(bool onGround) =>
        LargeBurstReach.For(flattenedCells, hurtCells, heardCells, craterCells, onGround, PhobosLargeBurstRulesDef.Rules.groundShare);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (flattenedCells <= 0f || flattenedCells > WidestFlattened || hurtCells <= flattenedCells || heardCells <= hurtCells)
            yield return "a large burst needs 0 < flattenedCells < hurtCells < heardCells, and flattenedCells at most 50";
        if (craterCells < 0f || craterCells > flattenedCells) yield return "craterCells lies between 0 and flattenedCells";
    }
}

/// <summary>
/// What a very large burst does, to tune in play (RB2 to RB13; Framework 0.961.0): one Def whose first loaded instance wins, so another mod can patch it.
/// Every figure is authored.
/// </summary>
public class PhobosLargeBurstRulesDef : PhobosRulesDef
{
    /// <summary>Burst on the ground: how wide each zone is of what it is above it, and how many times harder walls are struck in the first (RB3).</summary>
    public float groundShare = 0.7f;
    public float groundWallFactor = 3f;

    /// <summary>The harm to a person at the middle and at the first zone's edge, and the most of it dealt in one blow. A person dies at about 150.</summary>
    public float personMiddle = 160f;
    public float personEdge = 70f;
    public float blowMost = 20f;
    /// <summary>The share of it that reaches somebody with a wall between, outside the first zone (RB5).</summary>
    public float wallShare = 0.5f;
    /// <summary>How long people in the second zone lie stunned at its inner edge, seconds; less further out.</summary>
    public float stunSeconds = 6f;

    /// <summary>The hit points a building loses at the middle and at the first zone's edge; an item loses this share of it, a tree beyond the first zone that.</summary>
    public float buildingMiddle = 900f;
    public float buildingEdge = 220f;
    public float itemShare = 0.25f;
    public float treeShare = 0.5f;

    /// <summary>The blast wind on a vehicle at the middle and at the first zone's edge, where 1 wrecks one of 20 tonnes (RB6, PhobosVehicleBlastRulesDef).</summary>
    public float windMiddle = 1.6f;
    public float windEdge = 0.6f;

    /// <summary>The share of a felled tree's wood that is left (RB4), and how few of the first zone's cells catch fire: one in so many (RB8).</summary>
    public float woodShare = 0.25f;
    public int fireOneIn = 50;
    public float fireSize = 0.5f;

    /// <summary>How long ears ring in the first zone, days, and the share of that at the second's edge and the third's (RB10); under a mountain, this share.</summary>
    public float ringingDays = 1f;
    public float ringingAtHurtEdge = 0.6f;
    public float ringingAtHeardEdge = 0.15f;
    public float ringingUnderMountain = 0.5f;

    /// <summary>The sum that decides who runs (RB11): what being nearest is worth, each of their own seen to fall (and the most that count), each whole
    /// point of the game's mental break threshold over the usual, and the line at which they run. How far they see their own fall, cells.</summary>
    public float fearNearness = 0.6f;
    public float fearEachFallen = 0.1f;
    public int fearMostFallen = 5;
    public float fearNerve = 1.5f;
    public float usualBreakThreshold = 0.35f;
    public float fearLine = 0.5f;
    public float fallenSeenCells = 30f;

    FearFigures? fear;

    public static PhobosLargeBurstRulesDef Rules => Current<PhobosLargeBurstRulesDef>();

    public FearFigures Fear => fear ??= new FearFigures(fearNearness, fearEachFallen, fearMostFallen, fearNerve, usualBreakThreshold, fearLine);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (groundShare is <= 0f or > 1f) yield return "groundShare is above 0 and at most 1";
        if (personMiddle < personEdge || buildingMiddle < buildingEdge || windMiddle < windEdge) yield return "a burst strikes hardest at its middle";
        if (blowMost <= 0f) yield return "blowMost is above 0";
    }
}

[DefOf]
public static class LargeBurstDefOf
{
    public static HediffDef PhobosRingingEars = null!;
    public static SoundDef Explosion_GiantBomb = null!;
    public static EffecterDef GiantExplosion = null!;
    public static TerrainAffordanceDef Diggable = null!;

    static LargeBurstDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(LargeBurstDefOf));
}
