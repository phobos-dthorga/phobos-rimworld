using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What a run puts on the ground, and how it is laid (AR19 to AR25; docs/development/aircraft-attack-runs.md).</summary>
public enum RunShape
{
    /// <summary>Guns pointing ahead of her walk rounds along a line.</summary>
    GunLine,
    /// <summary>Rockets fired from far out, a pair at a time, each down its own pod's lane.</summary>
    Rockets,
    /// <summary>A stick of bombs centred on a point.</summary>
    Bombs,
    /// <summary>A strip of fire that runs forward along her path.</summary>
    Fire,
    /// <summary>A case that opens in the air and throws bomblets over an oval.</summary>
    Bomblets,
    /// <summary>One guided bomb on each target, let go from anywhere inside its reach.</summary>
    Guided,
    /// <summary>One missile on each target its seeker can find.</summary>
    Seeker,
    /// <summary>One bomb of tonnes from the ramp, falling slowly from its real height through the wind (Framework 0.962.0; docs/development/ramp-bombs.md).</summary>
    Heavy,
}

/// <summary>
/// A kind of attack run (AR18; docs/development/aircraft-attack-runs.md): the figures a run is flown and fired by, as data, so another modder
/// adds a kind in XML. A gun names its kind with <see cref="PhobosAttackRunExtension"/>, a thing she lets go of with
/// <see cref="PhobosStoreExtension"/> (Framework 0.919.0). Every figure is authored, at our map scale.
/// </summary>
public class PhobosAttackRunKindDef : Def
{
    /// <summary>What it puts on the ground, and how the run is laid.</summary>
    public RunShape shape = RunShape.GunLine;
    /// <summary>How long she flies straight on the line before her guns open, cells.</summary>
    public float leadInCells = 14f;
    /// <summary>How far past the line's end her aim point runs before she turns away, cells.</summary>
    public float runOutCells = 12f;
    /// <summary>The height she flies the line at, metres; never above her own flight height.</summary>
    public float heightMetres = 15f;
    /// <summary>Her speed on the run, as a share of her top speed over a map.</summary>
    public float speedShare = 0.8f;
    /// <summary>The limits a weapon fires inside (AR10): degrees off the line's heading, and cells to its side.</summary>
    public float maxDegreesOff = 4f;
    public float maxCellsAside = 1f;
    /// <summary>How far ahead of her the guns point, cells (AR19).</summary>
    public float aimAheadCells = 18f;
    /// <summary>The most rounds one pass fires.</summary>
    public int roundsAPass = 120;
    /// <summary>Rounds to a cell of line: the short, dense choice and the long, thin one.</summary>
    public float denseRoundsPerCell = 6f;
    public float thinRoundsPerCell = 2f;
    /// <summary>The longest line a pass covers, cells; rounds beyond it stay aboard.</summary>
    public float longestCells = 40f;
    /// <summary>How tall a wall stands against her shells, metres: what shades the ground behind it (AR19).</summary>
    public float wallHeightMetres = 3f;
    // ---- Things she lets go of (AR20 to AR25; Framework 0.919.0) ----

    /// <summary>How far short of where it lands it leaves, cells: a rocket's, or a guided weapon's for its first target. 0: worked out from her
    /// speed and the fall from the run's height, as a bomb's is.</summary>
    public float releaseCells;
    /// <summary>How fast it flies by its own motor, cells a second; 0 for one that only falls.</summary>
    public float storeSpeed;
    /// <summary>How many leave at once: 1, or a pair, one from each side. Two from one station leave one after the other, at half the gap (Framework 0.1011.0).</summary>
    public int perRelease = 1;
    /// <summary>The cells between one release and the next along the line, where the player stretched nothing, and the least and most a stretch
    /// makes of them (AR2).</summary>
    public float gapCells = 4f, leastGapCells = 2f, mostGapCells = 16f;
    /// <summary>The most one pass lets go.</summary>
    public int storesAPass = 24;
    /// <summary>What the player may choose a pass lets go, the first being the choice until they do. Empty: one.</summary>
    public List<ReleaseSalvo> salvoes = new();
    /// <summary>Each keeps the lane of the place it hung in, one that leaves alone too (a rocket flies straight from its pod); else one that leaves
    /// alone falls on the centre line.</summary>
    public bool keepLanes;
    /// <summary>For guided kinds: how many targets one run takes, how far off her nose a target may lie as its weapon leaves (degrees), and the
    /// seconds between one leaving and the next.</summary>
    public int maxTargets = 1;
    public float noseDegrees = 60f;
    public float secondsBetween = 1.5f;
    /// <summary>For guided kinds, how far off its target may lie, in any direction, for one to be let go from wherever she flies, with no line and her way
    /// unchanged (Framework 0.1013.0). The player then chooses between that and a run, on the button. 0: on a run only.</summary>
    public float circleReachCells;
    /// <summary>One that glides on wings folded out by its own steering (Framework 0.1013.0): with no navigation signal it is no use as a plain bomb, so it stays
    /// aboard, where another kind's falls.</summary>
    public bool guidedOnly;
    /// <summary>What it fires or lets go of, in the plural, and the word for one that is gone: "rounds" and "fired", "bombs" and "released".</summary>
    [MustTranslate] public string unitsLabel = "rounds";
    [MustTranslate] public string goneLabel = "fired";

    /// <summary>In the dark with no night sight working, how much wider it lands, cells: how far to each side of its line a gun's rounds are spread, and
    /// how far from its mark a thing let go may come down (AR48). 0: the dark makes no difference. A guided one is guided, and strays only where it
    /// falls for want of a signal.</summary>
    public float darkWideCells;
    /// <summary>How far from its mark each may come down in any light, cells: a load pushed out of a hold is not aimed as a bomb is (Framework 0.964.0; RB32 of
    /// docs/development/ramp-bombs.md). The dark comes on top.</summary>
    public float wideCells;

    /// <summary>A heavy bomb's fall (RB15, RB17): how long it takes in reality, seconds, and the share of the wind's speed so heavy a thing takes on. On
    /// the map it takes half the time, as our parachute loads do.</summary>
    public float realFallSeconds = 26f;
    public float windTaken = 0.5f;

    /// <summary>With several aircraft on one run (AR8): the seconds between one leaving the line and the next reaching it.</summary>
    public float gapSeconds = 3f;
    /// <summary>The flight phase her engines are in on the run (AR13), by the flight profile's name for it. A profile that does not list it
    /// flies the run as forward flight.</summary>
    public string fuelPhase = "AttackRun";
    /// <summary>The fuel she keeps back, as seconds of forward flight: a run is refused, and one under way ends, below it (bingo fuel).</summary>
    public float fuelReserveSeconds = 60f;
    /// <summary>The picture on a run button of this kind, a texture path.</summary>
    public string iconPath = "Phobos/VehicleSystems/Flight/GunLine";
    /// <summary>The word for where the weapon leaves, on the preview: "guns open".</summary>
    [MustTranslate] public string leavesLabel = "guns open";

    /// <summary>How long a heavy bomb falls on the map, seconds.</summary>
    public double MapFallSeconds => HeavyDropRule.MapSeconds(realFallSeconds);

    /// <summary>How far past the last release she flies before she turns away, cells: for a heavy bomb never less than the whole of its fall, so that it
    /// bursts well behind her.</summary>
    public double RunOutAt(double cellsPerSecond) => shape == RunShape.Heavy ? Math.Max(runOutCells, cellsPerSecond * MapFallSeconds) : runOutCells;

    /// <summary>Whether it takes targets, one weapon each, and flies no line over them.</summary>
    public bool Targeted => shape is RunShape.Guided or RunShape.Seeker;

    /// <summary>Whether the player may stretch the gap between releases.</summary>
    public bool Stretches => shape is RunShape.Bombs or RunShape.Fire or RunShape.Bomblets && mostGapCells > leastGapCells;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (fuelPhase.NullOrEmpty()) yield return "an attack run kind names its fuel phase (fuelPhase): every flight activity has one";
        if (speedShare <= 0f || speedShare > 1f) yield return "speedShare is a share of her top speed, above 0 and at most 1";
        if (heightMetres <= 0f) yield return "heightMetres is above 0";
        if (leavesLabel.NullOrEmpty()) yield return "leavesLabel says where the weapon leaves (guns open)";
        if (darkWideCells is < 0f or > 20f) yield return "darkWideCells is from 0 to 20 cells";
        if (wideCells is < 0f or > 20f || (wideCells > 0f && shape is RunShape.GunLine or RunShape.Heavy)) yield return "wideCells is from 0 to 20 cells, for things let go; a gun and a heavy bomb have none";
        if (unitsLabel.NullOrEmpty() || goneLabel.NullOrEmpty()) yield return "unitsLabel and goneLabel name what it fires and one that is gone (rounds, fired)";
        if (shape != RunShape.GunLine)
        {
            if (perRelease is < 1 or > 2) yield return "perRelease is 1, or 2 for a pair";
            if (storesAPass < 1) yield return "storesAPass is at least 1";
            if (leastGapCells < 0f || gapCells < leastGapCells || mostGapCells < gapCells) yield return "gapCells lies between leastGapCells and mostGapCells";
            if (Targeted && (releaseCells <= 0f || maxTargets < 1 || secondsBetween <= 0f || noseDegrees <= 0f))
                yield return "a guided kind has releaseCells, maxTargets, noseDegrees and secondsBetween above 0";
            if (circleReachCells < 0f || (circleReachCells > 0f && !Targeted)) yield return "circleReachCells is for a guided kind, and not below 0";
            if (shape is RunShape.Rockets or RunShape.Seeker && (releaseCells <= 0f || storeSpeed <= 0f))
                yield return "a kind that flies by its own motor has releaseCells and storeSpeed above 0";
            if (shape == RunShape.Heavy && (realFallSeconds <= 0f || windTaken is < 0f or > 1f || storesAPass != 1))
                yield return "a heavy bomb run has realFallSeconds above 0, windTaken from 0 to 1, and storesAPass 1";
            yield break;
        }
        if (aimAheadCells <= 0f) yield return "aimAheadCells is above 0";
        if (roundsAPass <= 0 || denseRoundsPerCell <= 0f || thinRoundsPerCell <= 0f || longestCells < 1f)
            yield return "roundsAPass, denseRoundsPerCell and thinRoundsPerCell are above 0, and longestCells at least 1";
        if (denseRoundsPerCell < thinRoundsPerCell) yield return "denseRoundsPerCell is at least thinRoundsPerCell";
    }
}

/// <summary>
/// On a Vehicle Framework turret's Def (AR1, AR18): this gun points ahead of an aircraft and takes an attack run of the kind named. The run
/// reads the Def's own rounds, rate of fire, bullet and sound; while she is on the ground the gun is Vehicle Framework's as ever.
/// </summary>
public class PhobosAttackRunExtension : DefModExtension
{
    public PhobosAttackRunKindDef? kind;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (kind == null) yield return "PhobosAttackRunExtension names no run kind (kind)";
    }
}

/// <summary>What brings a guided bomb onto its target (AR24).</summary>
public enum StoreGuidance
{
    None,
    /// <summary>Something lights the target until it lands, with a clear line to it.</summary>
    Laser,
    /// <summary>A place on the ground, found by the navigation signal.</summary>
    Satellite,
}

/// <summary>
/// On the ThingDef of something an aircraft lets go of over a map (AR18, AR20 to AR25; Framework 0.919.0): its run kind, its burst and what
/// else it does where it lands. Its picture in the air is its own Def's. What holds it aboard is <see cref="IPhobosRunStores"/>. Every
/// figure is authored.
/// </summary>
public class PhobosStoreExtension : DefModExtension
{
    public PhobosAttackRunKindDef? kind;
    /// <summary>Its burst: the damage kind (the game's bomb damage where none is given), how much, and how far, cells. A cluster bomb's is each
    /// bomblet's, a fire bomb's the small burst it opens with.</summary>
    public DamageDef? damage;
    public int damageAmount = 50;
    public float blastRadius = 3.9f;

    /// <summary>A strip of fire (AR22): its length and width on dry ground, how much of it lies short of the impact, how fast its front runs, and
    /// the size a fire starts at.</summary>
    public float stripCells;
    public float stripWidth = 5f;
    public float stripShortCells = 2f;
    public float frontCellsPerSecond = 18f;
    public float fireSize = 0.6f;

    /// <summary>A cluster bomb (AR23): its bomblets, the half length and half width of their oval, and every how many of them is heard.</summary>
    public int bomblets;
    public float spreadAlong = 9f;
    public float spreadAcross = 5f;
    public int soundEvery = 5;
    /// <summary>The share of its bomblets that do not go off, where the player lets them (AR23, off by default), and what one lies as.</summary>
    public float dudShare = 0.05f;
    public ThingDef? dud;

    /// <summary>Guided (AR24, AR25): by what; how far it reaches from where it leaves; how fast it runs long once it is lost.</summary>
    public StoreGuidance guidance = StoreGuidance.None;
    public float reachCells = 60f;
    public float driftCellsPerSecond = 3f;
    /// <summary>What a missile homes on, and how far round its last target it looks for another.</summary>
    public SeekerKind seeker = SeekerKind.None;
    public float seekCells = 12f;

    /// <summary>Whether it leaves a trail of smoke.</summary>
    public bool trail;
    /// <summary>Its sound as it leaves.</summary>
    public SoundDef? releaseSound;
    /// <summary>How long and wide its picture is drawn, cells, pointing the way it flies.</summary>
    public float drawLength = 1.6f, drawWidth = 0.6f;
    /// <summary>Its picture as it falls, where that is not the item's own: a bomb that lies in store as an empty case (Framework 0.963.0). A square one, nose up,
    /// drawn as wide as it is long; drawWidth is then its shadow's.</summary>
    [NoTranslate] public string? fallingPath;

    /// <summary>That picture, or null for the item's own. Asked for only as one is drawn, and kept by the game.</summary>
    public UnityEngine.Material? FallingPicture => fallingPath == null ? null : MaterialPool.MatFrom(fallingPath, ShaderDatabase.Cutout);

    public DamageDef Damage => damage ?? RimWorld.DamageDefOf.Bomb;

    public static PhobosStoreExtension? Of(ThingDef? def) => def?.GetModExtension<PhobosStoreExtension>();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (kind == null)
        {
            yield return "PhobosStoreExtension names no run kind (kind)";
            yield break;
        }
        if (kind.shape == RunShape.GunLine) yield return "PhobosStoreExtension names a gun's run kind; a store takes one that lets things go";
        if (blastRadius < 0f || damageAmount < 0) yield return "blastRadius and damageAmount are not below 0";
        if (kind.shape == RunShape.Fire && (stripCells < 1f || stripWidth < 1f || frontCellsPerSecond <= 0f))
            yield return "a fire bomb's stripCells and stripWidth are at least 1, and frontCellsPerSecond above 0";
        if (kind.shape == RunShape.Bomblets && (bomblets < 1 || spreadAlong <= 0f || spreadAcross <= 0f || soundEvery < 1))
            yield return "a cluster bomb has bomblets, spreadAlong, spreadAcross and soundEvery";
        if (dudShare is < 0f or > 1f) yield return "dudShare is between 0 and 1";
        if (kind.shape == RunShape.Guided && guidance == StoreGuidance.None) yield return "a guided bomb says by what (guidance)";
        if (kind.shape == RunShape.Seeker && seeker != SeekerKind.Emitter) yield return "a missile at the ground homes on something that transmits (seeker: Emitter), the one kind there is so far";
        if (kind.Targeted && reachCells < kind.releaseCells) yield return "reachCells is at least the kind's releaseCells";
    }
}

/// <summary>
/// On anything that can light a target for a laser-guided bomb (AR24; Framework 0.919.0): an aircraft's Def, or something a person wears or
/// holds. It lights whatever its side's bombs are aimed at, while it is inside its reach and nothing hides the target from it.
/// </summary>
public class PhobosTargetLightExtension : DefModExtension
{
    public float reachCells = 60f;
}
