using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Phobos.Framework.Buildings;

/// <summary>
/// Whatever on a Def lists stages of a build on a map (Framework 0.934.0): a frame's <see cref="PhobosStagedBuildExtension"/>, or a comp's properties
/// where the last stages are worked round a vehicle. Read through <see cref="StageLists.Of"/>, so a bill or a list of what a build takes need not know which.
/// </summary>
public interface IPhobosStages
{
    IReadOnlyList<PhobosMapStage> BuildStages { get; }
}

/// <summary>The stages a Def lists, and a whole build's from its first frame to the last work round what it became.</summary>
public static class StageLists
{
    /// <summary>The Def's own stages, or null where it lists none.</summary>
    public static IReadOnlyList<PhobosMapStage>? Of(ThingDef? def)
    {
        if (def == null) return null;
        if (def.modExtensions?.OfType<IPhobosStages>().FirstOrDefault() is { } extension) return extension.BuildStages;
        return def.comps?.OfType<IPhobosStages>().FirstOrDefault()?.BuildStages;
    }

    /// <summary>Every stage of a build that begins with this frame: its own, then those of what it becomes.</summary>
    public static List<PhobosMapStage> OfWhole(ThingDef frame)
    {
        var all = new List<PhobosMapStage>(Of(frame) ?? []);
        if (Of(frame.GetModExtension<PhobosStagedBuildExtension>()?.becomes) is { } after) all.AddRange(after);
        return all;
    }
}
