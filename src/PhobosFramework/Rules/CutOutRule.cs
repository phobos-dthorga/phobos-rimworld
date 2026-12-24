namespace Phobos.Framework.Rules;

/// <summary>
/// A protection that cuts a machine off and lets it back (Framework 0.900.0; docs/development/machine-systems.md, slice ms-s8): it trips at one level and
/// comes back only well below it, so it never flickers on and off at the edge. Game-free.
/// </summary>
public static class CutOutRule
{
    /// <summary>Whether it is cut off now: tripped this moment, or tripped before and not yet back below its level.</summary>
    public static bool CutOff(bool was, bool trips, double reading, double backBelow) => trips || was && reading >= backBelow;
}
