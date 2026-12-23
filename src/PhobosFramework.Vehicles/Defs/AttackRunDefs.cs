using System.Collections.Generic;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A kind of attack run (AR18; docs/development/aircraft-attack-runs.md): the figures a run is flown and fired by, as data, so another modder
/// adds a kind in XML. A weapon names its kind with <see cref="PhobosAttackRunExtension"/>. This slice's kinds are gun lines (AR19); the
/// released kinds of later slices add their own figures. Every figure is authored, at our map scale.
/// </summary>
public class PhobosAttackRunKindDef : Def
{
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
    public string leavesLabel = "guns open";

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (fuelPhase.NullOrEmpty()) yield return "an attack run kind names its fuel phase (fuelPhase): every flight activity has one";
        if (speedShare <= 0f || speedShare > 1f) yield return "speedShare is a share of her top speed, above 0 and at most 1";
        if (aimAheadCells <= 0f || heightMetres <= 0f) yield return "aimAheadCells and heightMetres are above 0";
        if (roundsAPass <= 0 || denseRoundsPerCell <= 0f || thinRoundsPerCell <= 0f || longestCells < 1f)
            yield return "roundsAPass, denseRoundsPerCell and thinRoundsPerCell are above 0, and longestCells at least 1";
        if (denseRoundsPerCell < thinRoundsPerCell) yield return "denseRoundsPerCell is at least thinRoundsPerCell";
        if (leavesLabel.NullOrEmpty()) yield return "leavesLabel says where the weapon leaves (guns open)";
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
