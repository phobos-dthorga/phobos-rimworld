using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Space;

/// <summary>Whether what a launcher holds is the package a plan wants, and what differs.</summary>
public enum PackageFit { Fits, Empty, OtherItem, OtherParts }

/// <summary>
/// Whether a launcher holds the package a plan wants: the same item with exactly the same parts fitted (LC4 in docs/development/launch-control.md; the
/// owner's card lc-s1-parts-match, "Exactly those parts"). Game-free: items and parts are their Def names.
/// <para><b>Unknown and none are two different things.</b> Wanted parts of null are unknown (a plan from before parts were kept), and any package of
/// the item fits; an empty list wants one with nothing fitted.</para>
/// </summary>
public static class PackageRule
{
    /// <summary>Compares the item held (null: nothing) and its parts with the item and parts wanted. The order of the parts does not matter.</summary>
    public static PackageFit Fit(string? held, IReadOnlyCollection<string>? heldParts, string? wanted, IReadOnlyCollection<string>? wantedParts)
    {
        if (held == null) return PackageFit.Empty;
        if (held != wanted) return PackageFit.OtherItem;
        if (wantedParts == null) return PackageFit.Fits;
        return new HashSet<string>(wantedParts).SetEquals(heldParts ?? new string[0]) ? PackageFit.Fits : PackageFit.OtherParts;
    }

    /// <summary>The parts wanted and not there, and those there and not wanted; both empty while the wanted parts are unknown.</summary>
    public static (List<string> Missing, List<string> Extra) Differences(IReadOnlyCollection<string>? heldParts, IReadOnlyCollection<string>? wantedParts)
    {
        if (wantedParts == null) return (new List<string>(), new List<string>());
        IReadOnlyCollection<string> held = heldParts ?? new string[0];
        return (wantedParts.Except(held).ToList(), held.Except(wantedParts).ToList());
    }
}
