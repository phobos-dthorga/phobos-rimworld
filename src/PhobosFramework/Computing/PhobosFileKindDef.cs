using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Computing;

/// <summary>
/// For modders: a kind of file a home keeps (Framework 0.1064.0; docs/development/mail-and-data/files-and-sizes.md, DF9). Add one, give it to your <see cref="IDataFile"/> and register an
/// <see cref="IDataFileSource"/>, and the store, its Files window and its notices list your files with the rest.
/// </summary>
public sealed class PhobosFileKindDef : Def
{
    /// <summary>Several of them, with their number: "{COUNT} letters".</summary>
    [MustTranslate] public string counted = "";
    /// <summary>Its colour in the Files window's bar.</summary>
    public Color colour = Color.white;
    /// <summary>Where it stands among the kinds, the lowest first.</summary>
    public int order = 100;

    public string Counted(int count) => count == 1 ? "1 " + label : counted.Replace("{COUNT}", count.ToString(), StringComparison.Ordinal);

    /// <summary>Its name in a note of what was seen in play: a test row asks for "Copy", as it did before kinds were Defs.</summary>
    internal string NoteName => defName.StartsWith("PhobosFile_", StringComparison.Ordinal) ? defName.Substring("PhobosFile_".Length) : defName;

    public static readonly IComparer<PhobosFileKindDef> InOrder = Comparer<PhobosFileKindDef>.Create(static (a, b) =>
        a.order != b.order ? a.order.CompareTo(b.order) : string.CompareOrdinal(a.defName, b.defName));

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (counted.NullOrEmpty() || !counted.Contains("{COUNT}", StringComparison.Ordinal)) yield return "a kind of file needs counted, with {COUNT} in it";
    }
}

[RimWorld.DefOf]
public static class PhobosFileKindDefOf
{
    public static PhobosFileKindDef PhobosFile_Mail = null!;

    static PhobosFileKindDefOf() => RimWorld.DefOfHelper.EnsureInitializedInCtor(typeof(PhobosFileKindDefOf));
}
