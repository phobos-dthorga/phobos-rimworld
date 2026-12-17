using Phobos.Framework.Strikes;
using Verse;

namespace Phobos.MissilePatches.Strike;

/// <summary>
/// Marks a strategic warhead (the missile mod's MissileWarheadDef) as a blast that D'thorga's strike model handles, with its zones
/// in cells. Added to the extinction-class warhead by XML patch; another modder can add it to theirs the same way. Its figures are
/// D'thorga Framework's <see cref="PhobosNuclearBlast"/> since Patches 0.64.0, the class name kept for the XML that names it; the
/// blast's core damage and penetration come from the missile mod's own warhead, not these.
/// </summary>
public class PhobosStrikeExtension : PhobosNuclearBlast
{
}

/// <summary>
/// The strike model's figures to tune in play, one Def whose first loaded instance wins (Mods/IRBM/Defs/Phobos/Strike/Rules.xml). Its
/// shared figures are D'thorga Framework's <see cref="PhobosNuclearStrikeRulesDef"/> since Patches 0.64.0; what stays here is Dubs
/// Rimatomics'. Every figure is authored unless its XML comment names a source. Player preferences are mod settings, never these.
/// </summary>
public class PhobosStrikeRulesDef : PhobosNuclearStrikeRulesDef
{
    public float radiationStrength = 5f;
    public FloatRange falloutDays = new(10f, 30f);
    public IntRange cloudLifespanDays = new(2, 40);

    public static new PhobosStrikeRulesDef Rules => Current<PhobosStrikeRulesDef>();
}
