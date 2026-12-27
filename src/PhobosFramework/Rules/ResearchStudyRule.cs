using System;

namespace Phobos.Framework.Rules;

/// <summary>A research helped by having one of the things to study (docs/development/vehicle-f35b-keeping.md, JK21). Game-free.</summary>
public static class ResearchStudyRule
{
    /// <summary>How many times as fast it goes: the figure asked for with one to study, however many there are; never slower than without.</summary>
    public static float Factor(bool hasOne, float faster) => hasOne && !float.IsNaN(faster) ? Math.Max(1f, faster) : 1f;
}
