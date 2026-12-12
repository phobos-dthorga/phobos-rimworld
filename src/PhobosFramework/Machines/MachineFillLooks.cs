using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// For modders (Framework 0.633.0): a machine that takes parts drawn by how full of them it is, in place of its own picture (the owner's
/// comment on the server rack of 12 Dec 2026). Give the start of the pictures' path and how many steps there are: the pictures are
/// <c>texPath</c> followed by 0 (empty) to <c>steps</c> (every slot filled), each drawn at <c>drawSize</c> and <c>drawOffset</c> as the
/// building's own would be. Which one shows is <see cref="MachineFillRule"/>'s, from the parts fitted and the slots its kit gives. It is
/// printed into the map's mesh with the building, so it costs nothing a frame, and the parts window shows the picture its orders will make.
/// The building's own <c>graphicData</c> stays for its blueprint and its icon: give it the full picture.
/// </summary>
public class PhobosMachineFillLooksExtension : DefModExtension
{
    [NoTranslate] public string texPath = "";
    public int steps;
    public Vector2 drawSize = Vector2.one;
    public Vector3 drawOffset;

    Material?[]? materials;

    /// <summary>The picture for this many parts in this many slots.</summary>
    public int StepFor(int fitted, int slots) => MachineFillRule.Step(fitted, slots, steps);

    /// <summary>The picture of a step, made on first use, on the main thread.</summary>
    public Material MaterialFor(int step)
    {
        materials ??= new Material?[steps + 1];
        step = Mathf.Clamp(step, 0, steps);
        return materials[step] ??= MaterialPool.MatFrom(texPath + step, ShaderDatabase.Cutout);
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (texPath.NullOrEmpty()) yield return "a machine's fill looks need a texPath, the start of their pictures' path";
        if (steps < 1) yield return "a machine's fill looks need at least one step besides the empty picture";
    }
}
